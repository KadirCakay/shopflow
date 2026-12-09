using System.Net;
using System.Net.Http.Json;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Orders;
using ShopFlow.Domain.Orders;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>
/// The "last item" race: ten customers try to buy the only unit of a product at the same moment.
/// Optimistic concurrency (xmin) + retry must let exactly one of them win, and stock must never go negative.
/// </summary>
[Collection(ApiCollection.Name)]
public class OrderConcurrencyTests(ShopFlowApiFactory factory)
{
    private const int Customers = 10;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PlaceOrder_TenParallelRequestsForLastUnit_ExactlyOneSucceeds()
    {
        // Arrange: a product with stock 1, and 10 customers who each have it in their cart.
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var product = await (await admin.PostAsJsonAsync(
                "/api/admin/products",
                new CreateProductRequest($"Last Unit {Guid.NewGuid():N}", null, "Only one left", 500m, 1, tree![0].Id, null),
                Ct))
            .Content.ReadFromJsonAsync<ProductDetailDto>(Ct);

        var shoppers = new List<(ShopperClient Shopper, Guid AddressId)>();
        for (var i = 0; i < Customers; i++)
        {
            var (client, _) = await factory.CreateCustomerClientAsync(Ct);
            var shopper = new ShopperClient(client);
            var addressId = await shopper.AddAddressAsync(Ct);
            await shopper.AddToCartAsync(product!.Id, 1, Ct);
            shoppers.Add((shopper, addressId));
        }

        // Act: fire all checkouts at once.
        using var start = new SemaphoreSlim(0);
        var tasks = shoppers.Select(async s =>
        {
            await start.WaitAsync(Ct);
            return await s.Shopper.PlaceOrderAsync(s.AddressId, Guid.NewGuid().ToString(), Ct);
        }).ToList();
        start.Release(Customers);
        var responses = await Task.WhenAll(tasks);

        // Assert
        var statuses = responses.Select(r => r.StatusCode).ToList();
        statuses.Count(s => s == HttpStatusCode.Created).ShouldBe(1);
        statuses.Count(s => s == HttpStatusCode.Conflict).ShouldBe(Customers - 1);

        var winner = await responses.Single(r => r.StatusCode == HttpStatusCode.Created)
            .Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct);
        winner!.Status.ShouldBe(OrderStatus.Paid);

        var stock = (await admin.GetFromJsonAsync<ProductDetailDto>($"/api/admin/products/{product!.Id}", Ct))!.StockQuantity;
        stock.ShouldBe(0);

        var paidOrders = await admin.GetFromJsonAsync<PagedResult<OrderSummaryDto>>(
            "/api/admin/orders?pageSize=100", TestJson.Options, Ct);
        var ordersForProduct = 0;
        foreach (var summary in paidOrders!.Items)
        {
            var detail = await admin.GetFromJsonAsync<OrderDto>($"/api/admin/orders/{summary.Id}", TestJson.Options, Ct);
            ordersForProduct += detail!.Items.Count(i => i.ProductId == product.Id);
        }

        ordersForProduct.ShouldBe(1);
    }
}
