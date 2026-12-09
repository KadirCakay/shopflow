using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Carts;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Orders;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OrderTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(ShopperClient Shopper, Guid AddressId)> NewShopperAsync()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        return (shopper, await shopper.AddAddressAsync(Ct));
    }

    private async Task<ProductDetailDto> CreateProductAsync(int stock, decimal price = 100m)
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var response = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest($"Order Test {Guid.NewGuid():N}", null, "Integration test product", price, stock, tree![0].Id, null),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!;
    }

    private async Task<int> GetStockAsync(Guid productId)
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        return (await admin.GetFromJsonAsync<ProductDetailDto>($"/api/admin/products/{productId}", Ct))!.StockQuantity;
    }

    [Fact]
    public async Task HappyPath_RegisterAddToCartOrderAndViewOrder()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 10, price: 149.90m);
        await shopper.AddToCartAsync(product.Id, 2, Ct);

        var response = await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldNotBeNull();
        var order = await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        order!.Status.ShouldBe(OrderStatus.Paid);
        order.TotalAmount.ShouldBe(299.80m);
        order.OrderNumber.ShouldMatch(@"^SF-\d{8}-\d{6}$");
        order.Payments.Single().CardLast4.ShouldBe("1111");
        order.ShippingAddress.City.ShouldBe("Istanbul");

        var fetched = await shopper.Http.GetFromJsonAsync<OrderDto>(response.Headers.Location, TestJson.Options, Ct);
        fetched!.Id.ShouldBe(order.Id);
        var list = await shopper.Http.GetFromJsonAsync<PagedResult<OrderSummaryDto>>("/api/orders", TestJson.Options, Ct);
        list!.Items.ShouldHaveSingleItem().Id.ShouldBe(order.Id);
        (await shopper.Http.GetFromJsonAsync<CartDto>("/api/cart", Ct))!.Items.ShouldBeEmpty();
        (await GetStockAsync(product.Id)).ShouldBe(8);
    }

    [Fact]
    public async Task PlaceOrder_WithSameIdempotencyKeyTwice_ReturnsSameOrderWith200()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 10);
        await shopper.AddToCartAsync(product.Id, 1, Ct);
        var key = Guid.NewGuid().ToString();

        var first = await shopper.PlaceOrderAsync(addressId, key, Ct);
        var second = await shopper.PlaceOrderAsync(addressId, key, Ct);

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.Headers.GetValues("Idempotent-Replayed").ShouldBe(["true"]);
        var firstOrder = await first.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        var secondOrder = await second.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        secondOrder!.Id.ShouldBe(firstOrder!.Id);
        (await GetStockAsync(product.Id)).ShouldBe(9);
    }

    [Fact]
    public async Task PlaceOrder_WithoutIdempotencyKey_Returns400()
    {
        var (shopper, addressId) = await NewShopperAsync();

        var response = await shopper.PlaceOrderAsync(addressId, idempotencyKey: null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.ShouldContainKey("idempotency-Key");
    }

    [Fact]
    public async Task PlaceOrder_WithMissingJsonProperty_Returns400WithCamelCaseFieldKey()
    {
        var (shopper, addressId) = await NewShopperAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            // cardHolderName is missing: rejected by model binding before FluentValidation runs.
            Content = JsonContent.Create(new { addressId, card = new { cardNumber = ShopperClient.SuccessCard, expiryMonth = 12, expiryYear = 2099, cvv = "123" } }),
        };
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());

        var response = await shopper.Http.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.ShouldContainKey("card.cardHolderName");
    }

    [Fact]
    public async Task PlaceOrder_WithCardFailingLuhn_Returns400()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 5);
        await shopper.AddToCartAsync(product.Id, 1, Ct);

        var response = await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct, card: "4111 1111 1111 1112");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetStockAsync(product.Id)).ShouldBe(5);
    }

    [Fact]
    public async Task PlaceOrder_WithDeclinedCard_CancelsOrderAndRestoresStock()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 5);
        await shopper.AddToCartAsync(product.Id, 2, Ct);

        var response = await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct, card: ShopperClient.DeclinedCard);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        order!.Status.ShouldBe(OrderStatus.Cancelled);
        order.Payments.Single().Status.ShouldBe(PaymentStatus.Failed);
        order.Payments.Single().FailureReason.ShouldBe("Insufficient funds.");
        (await GetStockAsync(product.Id)).ShouldBe(5);
        (await shopper.Http.GetFromJsonAsync<CartDto>("/api/cart", Ct))!.TotalQuantity.ShouldBe(2);
    }

    [Fact]
    public async Task PlaceOrder_WithEmptyCart_Returns409()
    {
        var (shopper, addressId) = await NewShopperAsync();

        var response = await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetOrder_OfAnotherCustomer_Returns404()
    {
        var (owner, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 5);
        await owner.AddToCartAsync(product.Id, 1, Ct);
        var order = await (await owner.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct))
            .Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        var (intruder, _) = await NewShopperAsync();

        var read = await intruder.Http.GetAsync(new Uri($"/api/orders/{order!.Id}", UriKind.Relative), Ct);
        var cancel = await intruder.Http.PostAsync(new Uri($"/api/orders/{order.Id}/cancel", UriKind.Relative), null, Ct);

        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        cancel.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cancel_PaidOrder_RefundsAndRestoresStock()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 5);
        await shopper.AddToCartAsync(product.Id, 3, Ct);
        var order = await (await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct))
            .Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);

        var response = await shopper.Http.PostAsync(new Uri($"/api/orders/{order!.Id}/cancel", UriKind.Relative), null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cancelled = await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        cancelled!.Status.ShouldBe(OrderStatus.Refunded);
        cancelled.Payments.Single().Status.ShouldBe(PaymentStatus.Refunded);
        (await GetStockAsync(product.Id)).ShouldBe(5);
    }

    [Fact]
    public async Task AdminShipAndDeliver_ThenCustomerCancel_Returns409()
    {
        var (shopper, addressId) = await NewShopperAsync();
        var product = await CreateProductAsync(stock: 5);
        await shopper.AddToCartAsync(product.Id, 1, Ct);
        var order = await (await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct))
            .Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        var admin = await factory.CreateAdminClientAsync(Ct);

        var shipped = await admin.PostAsync(new Uri($"/api/admin/orders/{order!.Id}/ship", UriKind.Relative), null, Ct);
        var shipAgain = await admin.PostAsync(new Uri($"/api/admin/orders/{order.Id}/ship", UriKind.Relative), null, Ct);
        var cancel = await shopper.Http.PostAsync(new Uri($"/api/orders/{order.Id}/cancel", UriKind.Relative), null, Ct);
        var delivered = await admin.PostAsync(new Uri($"/api/admin/orders/{order.Id}/deliver", UriKind.Relative), null, Ct);

        shipped.StatusCode.ShouldBe(HttpStatusCode.OK);
        shipAgain.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        cancel.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        delivered.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await delivered.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct))!.Status.ShouldBe(OrderStatus.Delivered);
    }

    [Fact]
    public async Task AdminOrders_FilterByStatus_ReturnsOnlyThatStatus()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);

        var page = await admin.GetFromJsonAsync<PagedResult<OrderSummaryDto>>(
            "/api/admin/orders?status=Paid&pageSize=100", TestJson.Options, Ct);

        page!.Items.ShouldAllBe(o => o.Status == OrderStatus.Paid);
    }

    [Fact]
    public async Task AdminOrders_AsCustomer_Returns403()
    {
        var (shopper, _) = await NewShopperAsync();

        var response = await shopper.Http.GetAsync(new Uri("/api/admin/orders", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
