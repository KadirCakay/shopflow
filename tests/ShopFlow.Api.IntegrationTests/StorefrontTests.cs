using System.Net;
using System.Net.Http.Json;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Reviews;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>Reviews, favorites and the richer catalog filters, against a real PostgreSQL database.</summary>
[Collection(ApiCollection.Name)]
public class StorefrontTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<ProductDetailDto> CreateProductAsync(string? brand = null)
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var response = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest(
                $"Storefront Test {Guid.NewGuid():N}", null, "Integration test product", 100m, 10, tree![0].Id,
                "/images/products/wireless-mouse-m2.jpg", brand, ListPrice: 125m),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!;
    }

    [Fact]
    public async Task Review_OnlyBuyersCanReviewOnce_AndRatingShowsOnProduct()
    {
        var product = await CreateProductAsync();
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        var reviewsUrl = $"/api/products/{product.Slug}/reviews";
        var review = new CreateReviewRequest(4, "Nice", "Comfortable and the battery lasts long.");

        var eligibility = await client.GetFromJsonAsync<ReviewEligibilityDto>($"{reviewsUrl}/eligibility", Ct);
        eligibility.ShouldBe(new ReviewEligibilityDto(false, ReviewEligibilityReasons.NotPurchased));
        (await client.PostAsJsonAsync(reviewsUrl, review, Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var addressId = await shopper.AddAddressAsync(Ct);
        await shopper.AddToCartAsync(product.Id, 1, Ct);
        (await shopper.PlaceOrderAsync(addressId, Guid.NewGuid().ToString(), Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await client.GetFromJsonAsync<ReviewEligibilityDto>($"{reviewsUrl}/eligibility", Ct))!.CanReview.ShouldBeTrue();
        var created = await client.PostAsJsonAsync(reviewsUrl, review, Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        created.Headers.Location.ShouldNotBeNull();
        (await client.PostAsJsonAsync(reviewsUrl, review, Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var reviews = await factory.CreateClient().GetFromJsonAsync<ProductReviewsDto>(reviewsUrl, Ct);
        reviews!.Summary.Count.ShouldBe(1);
        reviews.Summary.Distribution.ShouldBe([0, 0, 0, 1, 0]);
        reviews.Reviews.Items.ShouldHaveSingleItem().Comment.ShouldBe(review.Comment);

        // The catalog cache was invalidated, so the product shows the new rating right away.
        var detail = await shopper.GetProductAsync(product.Slug, Ct);
        detail.ReviewCount.ShouldBe(1);
        detail.RatingAverage.ShouldBe(4);
    }

    [Fact]
    public async Task Review_WithoutSignIn_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/products/clean-code/reviews", new CreateReviewRequest(5, null, "A great book for every developer."), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Review_WithInvalidRating_Returns400()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        var response = await client.PostAsJsonAsync(
            "/api/products/clean-code/reviews", new CreateReviewRequest(6, null, "A great book for every developer."), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Favorites_AddTwiceListAndRemove()
    {
        var product = await CreateProductAsync();
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        (await client.PutAsync($"/api/favorites/{product.Id}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PutAsync($"/api/favorites/{product.Id}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetFromJsonAsync<List<Guid>>("/api/favorites/ids", Ct)).ShouldBe([product.Id]);
        var favorites = await client.GetFromJsonAsync<List<ProductListItemDto>>("/api/favorites", Ct);
        favorites.ShouldHaveSingleItem().ListPrice.ShouldBe(125m);

        (await client.DeleteAsync($"/api/favorites/{product.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<List<Guid>>("/api/favorites/ids", Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Favorites_ForUnknownProduct_Returns404()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        (await client.PutAsync($"/api/favorites/{Guid.NewGuid()}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Favorites_WithoutSignIn_Returns401()
    {
        (await factory.CreateClient().GetAsync("/api/favorites", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Products_FilteredByBrands_ReturnOnlyThoseBrands()
    {
        var page = await factory.CreateClient().GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?brand=Voltix&brand=Sonora&pageSize=50", Ct);

        page!.Items.ShouldNotBeEmpty();
        page.Items.ShouldAllBe(p => p.Brand == "Voltix" || p.Brand == "Sonora");
    }

    [Fact]
    public async Task Products_WithMinRatingAndSortedByRating_UseSeededReviews()
    {
        var page = await factory.CreateClient().GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?minRating=4&sort=rating&pageSize=50", Ct);

        page!.Items.ShouldNotBeEmpty();
        page.Items.ShouldAllBe(p => p.RatingAverage >= 4 && p.ReviewCount > 0);
        page.Items.Select(p => p.RatingAverage).ShouldBeInOrder(SortDirection.Descending);
    }

    [Fact]
    public async Task Products_OnSale_ReturnOnlyDiscountedProducts()
    {
        var page = await factory.CreateClient().GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?onSale=true&sort=discount&pageSize=50", Ct);

        page!.Items.ShouldNotBeEmpty();
        page.Items.ShouldAllBe(p => p.ListPrice > p.Price);
    }

    [Fact]
    public async Task Brands_ReturnsSeededBrandsWithCounts()
    {
        var brands = await factory.CreateClient().GetFromJsonAsync<List<BrandFacetDto>>("/api/brands", Ct);

        brands!.ShouldContain(b => b.Name == "Voltix" && b.ProductCount >= 3);
    }

    [Fact]
    public async Task SeededProducts_HaveLocalImages()
    {
        var product = await factory.CreateClient().GetFromJsonAsync<ProductDetailDto>("/api/products/clean-code", Ct);

        product!.ImageUrl.ShouldBe("/images/products/clean-code.jpg");
        product.Brand.ShouldBe("Prentice Hall");
    }

    [Fact]
    public async Task SeededProducts_EveryImageFileExistsInTheWebApp()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "ShopFlow.sln")))
        {
            root = root.Parent;
        }

        root.ShouldNotBeNull();
        var page = await factory.CreateClient().GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?pageSize=100", Ct);

        var missing = page!.Items
            .Where(p => p.ImageUrl is not null && p.ImageUrl.StartsWith("/images/", StringComparison.Ordinal))
            .Select(p => p.ImageUrl!)
            .Where(url => !File.Exists(Path.Combine(root.FullName, "web", "public", url.TrimStart('/'))))
            .ToList();
        missing.ShouldBeEmpty();
    }

    [Fact]
    public async Task AdminCreateProduct_WithListPriceNotAbovePrice_Returns400()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);

        var response = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest("Bad Discount", null, "Test", 100m, 1, tree![0].Id, null, ListPrice: 100m),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
