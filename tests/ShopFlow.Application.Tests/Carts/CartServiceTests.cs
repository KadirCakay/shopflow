using ShopFlow.Application.Carts;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Catalog;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Carts;

public class CartServiceTests : IAsyncLifetime
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Guid _userId = Guid.NewGuid();
    private CartService _sut = null!;
    private Product _mouse = null!;
    private Product _keyboard = null!;
    private Product _inactive = null!;

    public async ValueTask InitializeAsync()
    {
        var category = await _db.AddCategoryAsync("Accessories");
        _mouse = await _db.AddProductAsync(category, "Mouse", price: 100m, stock: 5);
        _keyboard = await _db.AddProductAsync(category, "Keyboard", price: 250.50m, stock: 2);
        _inactive = await _db.AddProductAsync(category, "Old Product", active: false);
        _sut = CreateService(_userId);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private CartService CreateService(Guid userId) =>
        new(_db, FakeCurrentUser.For(userId), new AddCartItemRequestValidator(), new UpdateCartItemRequestValidator());

    [Fact]
    public async Task GetCartAsync_WhenUserHasNoCart_ReturnsEmptyCart()
    {
        var cart = await _sut.GetCartAsync(CancellationToken.None);

        cart.Items.ShouldBeEmpty();
        cart.Subtotal.ShouldBe(0m);
    }

    [Fact]
    public async Task AddItemAsync_ComputesLineTotalsAndSubtotal()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 2), CancellationToken.None);
        var cart = await _sut.AddItemAsync(new AddCartItemRequest(_keyboard.Id, 1), CancellationToken.None);

        cart.TotalQuantity.ShouldBe(3);
        cart.Subtotal.ShouldBe(450.50m);
        cart.Items.Single(i => i.ProductId == _mouse.Id).LineTotal.ShouldBe(200m);
    }

    [Fact]
    public async Task AddItemAsync_WithDiscountedProduct_ReportsSavingsAgainstListPrice()
    {
        var category = _db.Categories.Single();
        var discounted = await _db.AddProductAsync(category, "Headphones", price: 80m, listPrice: 100m);

        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);
        var cart = await _sut.AddItemAsync(new AddCartItemRequest(discounted.Id, 3), CancellationToken.None);

        cart.Savings.ShouldBe(60m);
        cart.Items.Single(i => i.ProductId == discounted.Id).ListPrice.ShouldBe(100m);
        cart.Items.Single(i => i.ProductId == _mouse.Id).ListPrice.ShouldBeNull();
    }

    [Fact]
    public async Task AddItemAsync_SameProductTwice_KeepsSingleLine()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);
        var cart = await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 2), CancellationToken.None);

        cart.Items.ShouldHaveSingleItem().Quantity.ShouldBe(3);
    }

    [Fact]
    public async Task AddItemAsync_InactiveProduct_ThrowsConflict()
    {
        await Should.ThrowAsync<ConflictException>(() =>
            _sut.AddItemAsync(new AddCartItemRequest(_inactive.Id, 1), CancellationToken.None));
    }

    [Fact]
    public async Task AddItemAsync_UnknownProduct_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() =>
            _sut.AddItemAsync(new AddCartItemRequest(Guid.NewGuid(), 1), CancellationToken.None));
    }

    [Fact]
    public async Task AddItemAsync_MoreThanStock_ThrowsConflict()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_keyboard.Id, 2), CancellationToken.None);

        await Should.ThrowAsync<ConflictException>(() =>
            _sut.AddItemAsync(new AddCartItemRequest(_keyboard.Id, 1), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateItemAsync_ItemNotInCart_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() =>
            _sut.UpdateItemAsync(_mouse.Id, new UpdateCartItemRequest(1), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateItemAsync_SetsQuantity()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);

        var cart = await _sut.UpdateItemAsync(_mouse.Id, new UpdateCartItemRequest(4), CancellationToken.None);

        cart.Items.Single().Quantity.ShouldBe(4);
    }

    [Fact]
    public async Task GetCartAsync_WhenProductWasDeactivated_FlagsUnavailableItem()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);
        _db.Products.Single(p => p.Id == _mouse.Id).Deactivate();
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var cart = await _sut.GetCartAsync(CancellationToken.None);

        cart.HasUnavailableItems.ShouldBeTrue();
        cart.Items.Single().IsAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task Carts_AreIsolatedPerUser()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);

        var otherUsersCart = await CreateService(Guid.NewGuid()).GetCartAsync(CancellationToken.None);

        otherUsersCart.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task RemoveItemAndClear_EmptyTheCart()
    {
        await _sut.AddItemAsync(new AddCartItemRequest(_mouse.Id, 1), CancellationToken.None);
        await _sut.AddItemAsync(new AddCartItemRequest(_keyboard.Id, 1), CancellationToken.None);

        await _sut.RemoveItemAsync(_mouse.Id, CancellationToken.None);
        (await _sut.GetCartAsync(CancellationToken.None)).Items.Count.ShouldBe(1);

        await _sut.ClearAsync(CancellationToken.None);
        (await _sut.GetCartAsync(CancellationToken.None)).Items.ShouldBeEmpty();
    }
}
