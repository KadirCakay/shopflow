using System.Net;
using System.Net.Http.Json;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AdminProductTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AdminEndpoint_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/admin/products", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoint_AsCustomer_Returns403()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/admin/products", NewProduct(Guid.NewGuid()), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_AsAdmin_Returns201WithLocationAndIsVisibleInCatalog()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var categoryId = await GetCategoryIdAsync(admin, "books");

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(categoryId), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldNotBeNull();
        var created = await response.Content.ReadFromJsonAsync<ProductDetailDto>(Ct);
        var publicView = await factory.CreateClient().GetFromJsonAsync<ProductDetailDto>($"/api/products/{created!.Slug}", Ct);
        publicView!.Id.ShouldBe(created.Id);
    }

    [Fact]
    public async Task Create_WithDuplicateSlug_Returns409()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var categoryId = await GetCategoryIdAsync(admin, "books");

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(categoryId) with { Slug = "clean-code" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_WithNegativePriceAndUnknownCategory_Returns400()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);

        var response = await admin.PostAsJsonAsync("/api/admin/products", NewProduct(Guid.NewGuid()) with { Price = -5m }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateStockAndDelete_AsAdmin_UpdateStockThenHideProduct()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var categoryId = await GetCategoryIdAsync(admin, "books");
        var created = await (await admin.PostAsJsonAsync("/api/admin/products", NewProduct(categoryId), Ct))
            .Content.ReadFromJsonAsync<ProductDetailDto>(Ct);

        var update = await admin.PutAsJsonAsync(
            $"/api/admin/products/{created!.Id}",
            new UpdateProductRequest("Renamed Book", null, "New description", 99.90m, categoryId, null, true),
            Ct);
        var stock = await admin.PatchAsJsonAsync($"/api/admin/products/{created.Id}/stock", new UpdateStockRequest(42), Ct);
        var delete = await admin.DeleteAsync(new Uri($"/api/admin/products/{created.Id}", UriKind.Relative), Ct);

        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await update.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!.Slug.ShouldBe("renamed-book");
        (await stock.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!.StockQuantity.ShouldBe(42);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var publicResponse = await factory.CreateClient().GetAsync(new Uri("/api/products/renamed-book", UriKind.Relative), Ct);
        publicResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var adminView = await admin.GetFromJsonAsync<ProductDetailDto>($"/api/admin/products/{created.Id}", Ct);
        adminView!.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task List_AsAdmin_IncludesInactiveProducts()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);

        var page = await admin.GetFromJsonAsync<PagedResult<AdminProductListItemDto>>("/api/admin/products?pageSize=100", Ct);

        page!.TotalCount.ShouldBeGreaterThanOrEqualTo(40);
    }

    private static CreateProductRequest NewProduct(Guid categoryId) =>
        new($"Test Product {Guid.NewGuid():N}", null, "Created by an integration test", 129.90m, 5, categoryId, null);

    private static async Task<Guid> GetCategoryIdAsync(HttpClient client, string slug)
    {
        var tree = await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        return tree!.Single(c => c.Slug == slug).Id;
    }
}
