using System.Net.Http.Json;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>Storefront reads are cached in (real) Redis; every change must be visible right away.</summary>
[Collection(ApiCollection.Name)]
public class CatalogCacheTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(HttpClient Admin, ProductDetailDto Product)> CreateProductAsync(int stock = 10)
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var response = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest($"Cache Test {Guid.NewGuid():N}", null, "Cache test product", 100m, stock, tree![0].Id, null),
            Ct);
        response.EnsureSuccessStatusCode();
        return (admin, (await response.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!);
    }

    [Fact]
    public async Task ProductDetail_AfterAdminChangesPrice_ShowsNewPrice()
    {
        var (admin, product) = await CreateProductAsync();
        var anonymous = factory.CreateClient();
        (await anonymous.GetFromJsonAsync<ProductDetailDto>($"/api/products/{product.Slug}", Ct))!.Price.ShouldBe(100m); // now cached

        var update = new UpdateProductRequest(product.Name, product.Slug, product.Description, 80m, product.CategoryId, null, true);
        (await admin.PutAsJsonAsync($"/api/admin/products/{product.Id}", update, Ct)).EnsureSuccessStatusCode();

        (await anonymous.GetFromJsonAsync<ProductDetailDto>($"/api/products/{product.Slug}", Ct))!.Price.ShouldBe(80m);
    }

    [Fact]
    public async Task ProductDetail_AfterOrderIsPlaced_ShowsReducedStock()
    {
        var (_, product) = await CreateProductAsync(stock: 10);
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        (await shopper.GetProductAsync(product.Slug, Ct)).StockQuantity.ShouldBe(10); // now cached

        await shopper.AddToCartAsync(product.Id, 3, Ct);
        var addressId = await shopper.AddAddressAsync(Ct);
        (await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct)).EnsureSuccessStatusCode();

        (await shopper.GetProductAsync(product.Slug, Ct)).StockQuantity.ShouldBe(7);
    }

    [Fact]
    public async Task ProductList_AfterProductIsDeactivated_NoLongerContainsIt()
    {
        var (admin, product) = await CreateProductAsync();
        var anonymous = factory.CreateClient();
        var url = $"/api/products?search={product.Name}";
        (await anonymous.GetFromJsonAsync<ListPage>(url, Ct))!.TotalCount.ShouldBe(1); // now cached

        (await admin.DeleteAsync($"/api/admin/products/{product.Id}", Ct)).EnsureSuccessStatusCode();

        (await anonymous.GetFromJsonAsync<ListPage>(url, Ct))!.TotalCount.ShouldBe(0);
    }

    private sealed record ListPage(int TotalCount);
}
