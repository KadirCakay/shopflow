using ShopFlow.Application.Catalog;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Catalog;

/// <summary>Storefront filters and sorts added with the storefront redesign: brand, rating, stock, discount.</summary>
public class ProductFilterTests : IAsyncLifetime
{
    private readonly AppDbContext _db = TestDb.Create();
    private ProductService _sut = null!;

    public async ValueTask InitializeAsync()
    {
        var electronics = await _db.AddCategoryAsync("Electronics");
        var books = await _db.AddCategoryAsync("Books");

        var mouse = await _db.AddProductAsync(electronics, "Wireless Mouse", price: 400m, brand: "Voltix", listPrice: 500m);
        var keyboard = await _db.AddProductAsync(electronics, "Keyboard", price: 900m, brand: "Voltix");
        var monitor = await _db.AddProductAsync(electronics, "Monitor", price: 9_000m, stock: 0, brand: "Lumio", listPrice: 18_000m);
        await _db.AddProductAsync(books, "Clean Code", price: 650m, brand: "Prentice Hall");
        await _db.AddProductAsync(books, "Hidden Book", price: 10m, active: false, brand: "Prentice Hall");

        await _db.AddReviewAsync(mouse, 5);
        await _db.AddReviewAsync(mouse, 4);
        await _db.AddReviewAsync(keyboard, 3);
        await _db.AddReviewAsync(monitor, 5);

        var cache = new CatalogCache(new InMemoryCacheService());
        _sut = new ProductService(_db, new CategoryService(_db, cache), cache, new ProductQueryValidator());
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task GetProductsAsync_ReturnsRatingAverageAndCount()
    {
        var result = await Query(new ProductQuery());

        var mouse = result.Single(p => p.Name == "Wireless Mouse");
        mouse.RatingAverage.ShouldBe(4.5);
        mouse.ReviewCount.ShouldBe(2);
        result.Single(p => p.Name == "Clean Code").ReviewCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetProductsAsync_WithBrands_ReturnsOnlyThoseBrands()
    {
        var result = await Query(new ProductQuery { Brand = ["Voltix", "Prentice Hall"] });

        result.Select(p => p.Name).ShouldBe(["Wireless Mouse", "Keyboard", "Clean Code"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetProductsAsync_WithMinRating_ExcludesLowerAndUnratedProducts()
    {
        var result = await Query(new ProductQuery { MinRating = 4 });

        result.Select(p => p.Name).ShouldBe(["Wireless Mouse", "Monitor"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetProductsAsync_InStockOnly_ExcludesSoldOutProducts()
    {
        var result = await Query(new ProductQuery { InStock = true });

        result.ShouldNotContain(p => p.Name == "Monitor");
        result.Count.ShouldBe(3);
    }

    [Fact]
    public async Task GetProductsAsync_OnSaleOnly_ReturnsDiscountedProducts()
    {
        var result = await Query(new ProductQuery { OnSale = true });

        result.Select(p => p.Name).ShouldBe(["Wireless Mouse", "Monitor"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetProductsAsync_SortedByRating_ReturnsBestRatedFirst()
    {
        var result = await Query(new ProductQuery { Sort = ProductSort.Rating });

        // Monitor (5.0, 1 review) before Mouse (4.5) before Keyboard (3.0); unrated last.
        result.Select(p => p.Name).ShouldBe(["Monitor", "Wireless Mouse", "Keyboard", "Clean Code"]);
    }

    [Fact]
    public async Task GetProductsAsync_SortedByDiscount_ReturnsBiggestDiscountFirst()
    {
        var result = await Query(new ProductQuery { Sort = ProductSort.Discount });

        // Monitor is 50% off, the mouse 20%; products without a discount follow.
        result.Take(2).Select(p => p.Name).ShouldBe(["Monitor", "Wireless Mouse"]);
    }

    [Fact]
    public async Task GetBrandsAsync_CountsActiveProductsPerBrand()
    {
        var brands = await _sut.GetBrandsAsync(categoryId: null, search: null, CancellationToken.None);

        brands.ShouldBe(
            [new BrandFacetDto("Lumio", 1), new BrandFacetDto("Prentice Hall", 1), new BrandFacetDto("Voltix", 2)],
            ignoreOrder: true);
    }

    [Fact]
    public async Task GetBrandsAsync_WithCategory_ReturnsOnlyBrandsInThatCategory()
    {
        var books = _db.Categories.Single(c => c.Slug == "books");

        var brands = await _sut.GetBrandsAsync(books.Id, search: null, CancellationToken.None);

        brands.ShouldHaveSingleItem().ShouldBe(new BrandFacetDto("Prentice Hall", 1));
    }

    [Fact]
    public async Task GetProductsAsync_SearchMatchesBrand()
    {
        var result = await Query(new ProductQuery { Search = "lumio" });

        result.ShouldHaveSingleItem().Name.ShouldBe("Monitor");
    }

    private async Task<IReadOnlyList<ProductListItemDto>> Query(ProductQuery query) =>
        (await _sut.GetProductsAsync(query, CancellationToken.None)).Items;
}
