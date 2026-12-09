using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class CatalogTests(ShopFlowApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetCategories_ReturnsSeededTree()
    {
        var tree = await _client.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);

        tree.ShouldNotBeNull();
        tree.Count.ShouldBeGreaterThanOrEqualTo(5);
        tree.Single(c => c.Slug == "electronics").Children.ShouldContain(c => c.Slug == "laptops");
    }

    [Fact]
    public async Task GetProducts_WithDefaultQuery_ReturnsFirstPageOfSeededProducts()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", Ct);

        page.ShouldNotBeNull();
        page.TotalCount.ShouldBeGreaterThanOrEqualTo(40);
        page.Items.Count.ShouldBe(20);
        page.Page.ShouldBe(1);
    }

    [Fact]
    public async Task GetProducts_WithSearchAndSort_ReturnsMatchingProductsInOrder()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?search=laptop&sort=price_asc", Ct);

        page.ShouldNotBeNull();
        page.Items.ShouldNotBeEmpty();
        // Search also looks at descriptions: the charger "powers a laptop".
        page.Items.ShouldAllBe(p => p.Name.Contains("Laptop", StringComparison.OrdinalIgnoreCase)
            || p.CategoryName == "Laptops"
            || p.Slug == "65w-usb-c-gan-charger");
        page.Items.Select(p => p.Price).ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public async Task GetProducts_WithPriceRange_ReturnsOnlyProductsInRange()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?minPrice=1000&maxPrice=2000&pageSize=100", Ct);

        page.ShouldNotBeNull();
        page.Items.ShouldNotBeEmpty();
        page.Items.ShouldAllBe(p => p.Price >= 1000m && p.Price <= 2000m);
    }

    [Fact]
    public async Task GetProducts_WithInvalidPageSize_Returns400WithFieldErrors()
    {
        var response = await _client.GetAsync(new Uri("/api/products?pageSize=1000", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.ShouldContainKey("pageSize");
    }

    [Fact]
    public async Task GetProductBySlug_WhenExists_ReturnsDetail()
    {
        var product = await _client.GetFromJsonAsync<ProductDetailDto>("/api/products/clean-code", Ct);

        product.ShouldNotBeNull();
        product.Name.ShouldBe("Clean Code");
        product.Price.ShouldBe(649.00m);
    }

    [Fact]
    public async Task GetProductBySlug_WhenMissing_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync(new Uri("/api/products/no-such-product", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }
}
