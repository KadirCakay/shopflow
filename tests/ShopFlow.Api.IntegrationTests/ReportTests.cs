using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Orders;
using ShopFlow.Application.Reports;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>
/// The report SQL runs against real PostgreSQL. Tests in the collection run one after another, so
/// "before/after" differences are exact even though other tests also place orders.
/// </summary>
[Collection(ApiCollection.Name)]
public class ReportTests(ShopFlowApiFactory factory)
{
    private static readonly string Today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<ProductDetailDto> CreateProductAsync(HttpClient admin, decimal price, int stock)
    {
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var response = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest($"Report Test {Guid.NewGuid():N}", null, "Report test product", price, stock, tree![0].Id, null),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!;
    }

    private async Task<(OrderDto Order, HttpClient Customer)> BuyAsync(Guid productId, int quantity, string card = ShopperClient.SuccessCard)
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        await shopper.AddToCartAsync(productId, quantity, Ct);
        var response = await shopper.PlaceOrderAsync(await shopper.AddAddressAsync(Ct), Guid.NewGuid().ToString(), Ct, card);
        response.EnsureSuccessStatusCode();
        return ((await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct))!, client);
    }

    [Fact]
    public async Task Sales_CountsPaidOrdersButNotFailedOrRefundedOnes()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var product = await CreateProductAsync(admin, price: 25m, stock: 50);
        var url = $"/api/admin/reports/sales?from={Today}&to={Today}";
        var before = (await admin.GetFromJsonAsync<SalesReportDto>(url, Ct))!;

        await BuyAsync(product.Id, 2);                                   // paid: counts (50)
        await BuyAsync(product.Id, 1, ShopperClient.DeclinedCard);       // payment failed: cancelled
        var (refunded, customer) = await BuyAsync(product.Id, 4);        // paid, then refunded
        (await customer.PostAsync($"/api/orders/{refunded.Id}/cancel", null, Ct)).EnsureSuccessStatusCode();

        var after = (await admin.GetFromJsonAsync<SalesReportDto>(url, Ct))!;
        (after.TotalOrders - before.TotalOrders).ShouldBe(1);
        (after.TotalRevenue - before.TotalRevenue).ShouldBe(50m);
        after.Days.ShouldHaveSingleItem().Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture).ShouldBe(Today);
    }

    [Fact]
    public async Task Sales_IncludesDaysWithoutSalesAsZero()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);

        var report = (await admin.GetFromJsonAsync<SalesReportDto>("/api/admin/reports/sales?from=2020-01-01&to=2020-01-07", Ct))!;

        report.Days.Count.ShouldBe(7);
        report.Days.ShouldAllBe(d => d.OrderCount == 0 && d.Revenue == 0m);
        report.TotalRevenue.ShouldBe(0m);
    }

    [Fact]
    public async Task Sales_WithFromAfterTo_Returns400()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);

        var response = await admin.GetAsync("/api/admin/reports/sales?from=2026-02-01&to=2026-01-01", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors.ShouldContainKey("from");
    }

    [Fact]
    public async Task TopProducts_RanksByUnitsSold()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var bestseller = await CreateProductAsync(admin, price: 1m, stock: 100);
        await BuyAsync(bestseller.Id, 90);

        var top = (await admin.GetFromJsonAsync<List<TopProductDto>>("/api/admin/reports/top-products?limit=3", Ct))!;

        top.Count.ShouldBeLessThanOrEqualTo(3);
        var first = top[0];
        first.ProductId.ShouldBe(bestseller.Id);
        first.UnitsSold.ShouldBe(90);
        first.Revenue.ShouldBe(90m);
    }

    [Fact]
    public async Task LowStock_ListsActiveProductsAtOrBelowThreshold()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var low = await CreateProductAsync(admin, price: 10m, stock: 2);
        var plenty = await CreateProductAsync(admin, price: 10m, stock: 50);
        var inactive = await CreateProductAsync(admin, price: 10m, stock: 0);
        (await admin.DeleteAsync($"/api/admin/products/{inactive.Id}", Ct)).EnsureSuccessStatusCode();

        var items = (await admin.GetFromJsonAsync<List<LowStockProductDto>>("/api/admin/reports/low-stock?threshold=5", Ct))!;

        items.ShouldContain(i => i.ProductId == low.Id && i.StockQuantity == 2);
        items.ShouldNotContain(i => i.ProductId == plenty.Id);
        items.ShouldNotContain(i => i.ProductId == inactive.Id);
        items.Select(i => i.StockQuantity).ShouldBeInOrder();
    }

    [Fact]
    public async Task Reports_AsCustomer_Return403()
    {
        var (customer, _) = await factory.CreateCustomerClientAsync(Ct);

        var response = await customer.GetAsync("/api/admin/reports/sales", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
