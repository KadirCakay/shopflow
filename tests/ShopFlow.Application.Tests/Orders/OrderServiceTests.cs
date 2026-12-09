using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ShopFlow.Application.Catalog;
using ShopFlow.Contracts;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Orders;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Addresses;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Orders;

public class OrderServiceTests : IAsyncLifetime
{
    private const string SuccessCard = "4111 1111 1111 1111";
    private const string DeclinedCard = "4000000000000002";

    private readonly AppDbContext _db = TestDb.Create();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IPaymentProvider _payments = Substitute.For<IPaymentProvider>();
    private readonly IOrderNumberGenerator _orderNumbers = Substitute.For<IOrderNumberGenerator>();
    private readonly InMemoryCacheService _cacheStore = new();
    private readonly IOutbox _outbox = Substitute.For<IOutbox>();
    private OrderService _sut = null!;
    private Product _mouse = null!;
    private Product _keyboard = null!;
    private Address _address = null!;
    private int _orderSequence;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var category = await _db.AddCategoryAsync("Accessories");
        _mouse = await _db.AddProductAsync(category, "Mouse", price: 100m, stock: 5);
        _keyboard = await _db.AddProductAsync(category, "Keyboard", price: 250m, stock: 3);

        _address = new Address(_userId, "Home", "Ada Lovelace", "05551234567", "Istanbul", "Kadikoy", "Moda Cd. 1", "34710");
        _db.Addresses.Add(_address);
        await _db.SaveChangesAsync(Ct);

        _payments.Name.Returns("TestPay");
        _payments.ChargeAsync(Arg.Any<PaymentRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>().Card.Number == "4000000000000002"
                ? PaymentResult.Failure("Insufficient funds.")
                : PaymentResult.Success("tx_123"));
        _payments.RefundAsync(Arg.Any<string>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>())
            .Returns(PaymentResult.Success("refund_1"));
        _orderNumbers.NextAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(_ => $"SF-20261205-{++_orderSequence:D6}");

        _sut = CreateService(_userId);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private OrderService CreateService(Guid userId)
    {
        var clock = TestDb.Clock();
        return new OrderService(
            _db,
            FakeCurrentUser.For(userId),
            _payments,
            _orderNumbers,
            new CatalogCache(_cacheStore),
            _outbox,
            clock,
            new CreateOrderRequestValidator(clock),
            new OrderListQueryValidator(),
            NullLogger<OrderService>.Instance);
    }

    private Task<long> CatalogVersionAsync() => _cacheStore.GetCounterAsync(CatalogCache.VersionKey, Ct);

    private CreateOrderRequest Request(string card = SuccessCard) =>
        new(_address.Id, new PaymentCardRequest(card, "ADA LOVELACE", 12, 2030, "123"));

    private async Task FillCartAsync(params (Product Product, int Quantity)[] lines)
    {
        var cart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == _userId, Ct);
        if (cart is null)
        {
            cart = new Cart(_userId);
            _db.Carts.Add(cart);
        }

        foreach (var (product, quantity) in lines)
        {
            cart.AddItem(product.Id, quantity);
        }

        await _db.SaveChangesAsync(Ct);
        _db.ChangeTracker.Clear();
    }

    private Task<Product> ReloadAsync(Product product) =>
        _db.Products.AsNoTracking().SingleAsync(p => p.Id == product.Id, Ct);

    private Task<Cart> CartAsync() =>
        _db.Carts.AsNoTracking().Include(c => c.Items).SingleAsync(c => c.UserId == _userId, Ct);

    [Fact]
    public async Task CreateOrderAsync_WhenPaymentSucceeds_ReservesStockClearsCartAndMarksPaid()
    {
        await FillCartAsync((_mouse, 2), (_keyboard, 1));

        var result = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        result.IsReplay.ShouldBeFalse();
        result.Order.Status.ShouldBe(OrderStatus.Paid);
        result.Order.TotalAmount.ShouldBe(450m);
        result.Order.PaidAt.ShouldBe(TestDb.Now);
        result.Order.Payments.ShouldHaveSingleItem().Status.ShouldBe(PaymentStatus.Succeeded);
        result.Order.Payments.Single().CardLast4.ShouldBe("1111");
        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(3);
        (await ReloadAsync(_keyboard)).StockQuantity.ShouldBe(2);
        (await CartAsync()).IsEmpty.ShouldBeTrue();
        (await CatalogVersionAsync()).ShouldBe(1); // stock changed → storefront cache invalidated
    }

    [Fact]
    public async Task CreateOrderAsync_WhenPaymentSucceeds_AddsOrderPlacedEventToOutbox()
    {
        await FillCartAsync((_mouse, 2), (_keyboard, 1));

        var result = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        _outbox.Received(1).Add(
            OrderPlaced.RoutingKey,
            Arg.Is<OrderPlaced>(e =>
                e.OrderId == result.Order.Id &&
                e.OrderNumber == result.Order.OrderNumber &&
                e.CustomerEmail == "ada@test.local" &&
                e.TotalAmount == 450m &&
                e.Lines.Count == 2 &&
                e.PlacedAtUtc == TestDb.Now));
    }

    [Fact]
    public async Task CreateOrderAsync_WhenPaymentFails_DoesNotPublishOrderPlaced()
    {
        await FillCartAsync((_mouse, 1));

        await _sut.CreateOrderAsync(Request(DeclinedCard), "key-1", Ct);

        _outbox.DidNotReceiveWithAnyArgs().Add(Arg.Any<string>(), Arg.Any<OrderPlaced>());
    }

    [Fact]
    public async Task CreateOrderAsync_ReplayWithSameKey_DoesNotPublishAgain()
    {
        await FillCartAsync((_mouse, 1));

        await _sut.CreateOrderAsync(Request(), "key-1", Ct);
        await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        _outbox.Received(1).Add(OrderPlaced.RoutingKey, Arg.Any<OrderPlaced>());
    }

    [Fact]
    public async Task CreateOrderAsync_SnapshotsNameAndPrice_SoLaterPriceChangesDoNotAffectTheOrder()
    {
        await FillCartAsync((_mouse, 1));
        var result = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        var product = await _db.Products.SingleAsync(p => p.Id == _mouse.Id, Ct);
        product.ChangePrice(999m);
        await _db.SaveChangesAsync(Ct);

        var order = await _sut.GetMyOrderAsync(result.Order.Id, Ct);
        order.Items.Single().UnitPrice.ShouldBe(100m);
        order.TotalAmount.ShouldBe(100m);
    }

    [Fact]
    public async Task CreateOrderAsync_WhenPaymentFails_CancelsOrderRestoresStockAndCart()
    {
        await FillCartAsync((_mouse, 2));

        var result = await _sut.CreateOrderAsync(Request(DeclinedCard), "key-1", Ct);

        result.Order.Status.ShouldBe(OrderStatus.Cancelled);
        result.Order.CancelledAt.ShouldNotBeNull();
        var payment = result.Order.Payments.ShouldHaveSingleItem();
        payment.Status.ShouldBe(PaymentStatus.Failed);
        payment.FailureReason.ShouldBe("Insufficient funds.");
        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(5);
        (await CartAsync()).QuantityOf(_mouse.Id).ShouldBe(2);
        (await CatalogVersionAsync()).ShouldBe(2); // reserved, then restored
    }

    [Fact]
    public async Task CreateOrderAsync_WhenProviderThrows_TreatsAsFailedPayment()
    {
        await FillCartAsync((_mouse, 1));
        _payments.ChargeAsync(Arg.Any<PaymentRequest>(), Arg.Any<CancellationToken>())
            .Returns<PaymentResult>(_ => throw new HttpRequestException("gateway down"));

        var result = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        result.Order.Status.ShouldBe(OrderStatus.Cancelled);
        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(5);
    }

    [Fact]
    public async Task CreateOrderAsync_WithSameIdempotencyKeyTwice_ReturnsSameOrderAndChargesOnce()
    {
        await FillCartAsync((_mouse, 1));

        var first = await _sut.CreateOrderAsync(Request(), "same-key", Ct);
        await FillCartAsync((_mouse, 1)); // even with a new cart, the same key must not create a second order
        var second = await _sut.CreateOrderAsync(Request(), "same-key", Ct);

        second.IsReplay.ShouldBeTrue();
        second.Order.Id.ShouldBe(first.Order.Id);
        (await _db.Orders.CountAsync(Ct)).ShouldBe(1);
        await _payments.Received(1).ChargeAsync(Arg.Any<PaymentRequest>(), Arg.Any<CancellationToken>());
        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(4);
    }

    [Fact]
    public async Task CreateOrderAsync_SameKeyFromAnotherUser_CreatesSeparateOrder()
    {
        await FillCartAsync((_mouse, 1));
        await _sut.CreateOrderAsync(Request(), "shared-key", Ct);

        var otherUser = Guid.NewGuid();
        var otherAddress = new Address(otherUser, "Home", "Grace", "05551234567", "Izmir", "Bornova", "Street", "35000");
        var otherCart = new Cart(otherUser);
        otherCart.AddItem(_keyboard.Id, 1);
        _db.AddRange(otherAddress, otherCart);
        await _db.SaveChangesAsync(Ct);

        var result = await CreateService(otherUser).CreateOrderAsync(
            Request() with { AddressId = otherAddress.Id }, "shared-key", Ct);

        result.IsReplay.ShouldBeFalse();
        (await _db.Orders.CountAsync(Ct)).ShouldBe(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has spaces")]
    public async Task CreateOrderAsync_WithMissingOrInvalidIdempotencyKey_ThrowsValidationException(string? key)
    {
        await FillCartAsync((_mouse, 1));

        var ex = await Should.ThrowAsync<ValidationException>(() => _sut.CreateOrderAsync(Request(), key, Ct));

        ex.Errors.ShouldContain(e => e.PropertyName == IdempotencyKey.HeaderName);
    }

    [Fact]
    public async Task CreateOrderAsync_WithInvalidCardNumber_ThrowsValidationExceptionBeforeTouchingStock()
    {
        await FillCartAsync((_mouse, 1));

        await Should.ThrowAsync<ValidationException>(() => _sut.CreateOrderAsync(Request("4111111111111112"), "key-1", Ct));

        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(5);
        await _payments.DidNotReceive().ChargeAsync(Arg.Any<PaymentRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateOrderAsync_WithEmptyCart_ThrowsConflict()
    {
        await Should.ThrowAsync<ConflictException>(() => _sut.CreateOrderAsync(Request(), "key-1", Ct));
    }

    [Fact]
    public async Task CreateOrderAsync_WhenStockIsInsufficient_ThrowsDomainExceptionAndChangesNothing()
    {
        await FillCartAsync((_mouse, 2), (_keyboard, 3));
        var keyboard = await _db.Products.SingleAsync(p => p.Id == _keyboard.Id, Ct);
        keyboard.SetStock(2);
        await _db.SaveChangesAsync(Ct);
        _db.ChangeTracker.Clear();

        await Should.ThrowAsync<DomainException>(() => _sut.CreateOrderAsync(Request(), "key-1", Ct));

        (await _db.Orders.CountAsync(Ct)).ShouldBe(0);
        (await CartAsync()).Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task CreateOrderAsync_WhenCartContainsInactiveProduct_ThrowsConflict()
    {
        await FillCartAsync((_mouse, 1));
        (await _db.Products.SingleAsync(p => p.Id == _mouse.Id, Ct)).Deactivate();
        await _db.SaveChangesAsync(Ct);
        _db.ChangeTracker.Clear();

        var ex = await Should.ThrowAsync<ConflictException>(() => _sut.CreateOrderAsync(Request(), "key-1", Ct));

        ex.Message.ShouldContain("Mouse");
    }

    [Fact]
    public async Task CreateOrderAsync_WithAnotherUsersAddress_ThrowsNotFound()
    {
        await FillCartAsync((_mouse, 1));

        await Should.ThrowAsync<NotFoundException>(() =>
            _sut.CreateOrderAsync(Request() with { AddressId = Guid.NewGuid() }, "key-1", Ct));
    }

    [Fact]
    public async Task CancelOrderAsync_WhenPaid_RefundsAndRestocks()
    {
        await FillCartAsync((_mouse, 2));
        var created = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        var cancelled = await _sut.CancelOrderAsync(created.Order.Id, Ct);

        cancelled.Status.ShouldBe(OrderStatus.Refunded);
        cancelled.Payments.Single().Status.ShouldBe(PaymentStatus.Refunded);
        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(5);
        await _payments.Received(1).RefundAsync("tx_123", 200m, Arg.Any<CancellationToken>());
        (await CatalogVersionAsync()).ShouldBe(2); // reserved, then restored
    }

    [Fact]
    public async Task CancelOrderAsync_WhenShipped_ThrowsConflictAndKeepsStock()
    {
        await FillCartAsync((_mouse, 1));
        var created = await _sut.CreateOrderAsync(Request(), "key-1", Ct);
        var order = await _db.Orders.SingleAsync(o => o.Id == created.Order.Id, Ct);
        order.Ship(TestDb.Now);
        await _db.SaveChangesAsync(Ct);
        _db.ChangeTracker.Clear();

        await Should.ThrowAsync<ConflictException>(() => _sut.CancelOrderAsync(created.Order.Id, Ct));

        (await ReloadAsync(_mouse)).StockQuantity.ShouldBe(4);
        await _payments.DidNotReceive().RefundAsync(Arg.Any<string>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMyOrderAsync_ForAnotherUsersOrder_ThrowsNotFound()
    {
        await FillCartAsync((_mouse, 1));
        var created = await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        await Should.ThrowAsync<NotFoundException>(() => CreateService(Guid.NewGuid()).GetMyOrderAsync(created.Order.Id, Ct));
        await Should.ThrowAsync<NotFoundException>(() => CreateService(Guid.NewGuid()).CancelOrderAsync(created.Order.Id, Ct));
    }

    [Fact]
    public async Task GetMyOrdersAsync_ReturnsOnlyOwnOrders()
    {
        await FillCartAsync((_mouse, 1));
        await _sut.CreateOrderAsync(Request(), "key-1", Ct);

        var mine = await _sut.GetMyOrdersAsync(new OrderListQuery(), Ct);
        var theirs = await CreateService(Guid.NewGuid()).GetMyOrdersAsync(new OrderListQuery(), Ct);

        mine.Items.ShouldHaveSingleItem().ItemCount.ShouldBe(1);
        theirs.Items.ShouldBeEmpty();
    }
}
