using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Catalog;

public class ProductServiceTests : IAsyncLifetime
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly InMemoryCacheService _cacheStore = new();
    private CatalogCache _cache = null!;
    private ProductService _sut = null!;

    public async ValueTask InitializeAsync()
    {
        var electronics = await _db.AddCategoryAsync("Electronics");
        var laptops = await _db.AddCategoryAsync("Laptops", electronics.Id);
        var books = await _db.AddCategoryAsync("Books");

        await _db.AddProductAsync(laptops, "Gaming Laptop", price: 50_000m);
        await _db.AddProductAsync(electronics, "Wireless Mouse", price: 500m);
        await _db.AddProductAsync(books, "Clean Code", price: 650m);
        await _db.AddProductAsync(books, "Hidden Book", price: 10m, active: false);

        _cache = new CatalogCache(_cacheStore);
        _sut = new ProductService(_db, new CategoryService(_db, _cache), _cache, new ProductQueryValidator());
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task GetProductsAsync_ExcludesInactiveProducts()
    {
        var result = await _sut.GetProductsAsync(new ProductQuery(), CancellationToken.None);

        result.TotalCount.ShouldBe(3);
        result.Items.ShouldNotContain(p => p.Name == "Hidden Book");
    }

    [Fact]
    public async Task GetProductsAsync_WithSearch_MatchesNameCaseInsensitively()
    {
        var result = await _sut.GetProductsAsync(new ProductQuery { Search = "LAPTOP" }, CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Name.ShouldBe("Gaming Laptop");
    }

    [Fact]
    public async Task GetProductsAsync_WithParentCategory_IncludesSubCategoryProducts()
    {
        var electronics = _db.Categories.Single(c => c.Slug == "electronics");

        var result = await _sut.GetProductsAsync(new ProductQuery { CategoryId = electronics.Id }, CancellationToken.None);

        result.Items.Select(p => p.Name).ShouldBe(["Gaming Laptop", "Wireless Mouse"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetProductsAsync_WithPriceRange_FiltersByPrice()
    {
        var result = await _sut.GetProductsAsync(
            new ProductQuery { MinPrice = 400m, MaxPrice = 700m },
            CancellationToken.None);

        result.Items.Select(p => p.Name).ShouldBe(["Wireless Mouse", "Clean Code"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetProductsAsync_SortedByPriceAscending_ReturnsCheapestFirst()
    {
        var result = await _sut.GetProductsAsync(new ProductQuery { Sort = ProductSort.PriceAsc }, CancellationToken.None);

        result.Items.Select(p => p.Price).ShouldBe([500m, 650m, 50_000m]);
    }

    [Fact]
    public async Task GetProductsAsync_WithPaging_ReturnsRequestedPage()
    {
        var result = await _sut.GetProductsAsync(
            new ProductQuery { Sort = ProductSort.NameAsc, Page = 2, PageSize = 2 },
            CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Name.ShouldBe("Wireless Mouse");
        result.TotalCount.ShouldBe(3);
        result.TotalPages.ShouldBe(2);
        result.HasNextPage.ShouldBeFalse();
        result.HasPreviousPage.ShouldBeTrue();
    }

    [Fact]
    public async Task GetProductsAsync_WithInvalidQuery_ThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.GetProductsAsync(new ProductQuery { PageSize = 0 }, CancellationToken.None));
    }

    [Fact]
    public async Task GetBySlugAsync_WhenProductExists_ReturnsDetail()
    {
        var product = await _sut.GetBySlugAsync("clean-code", CancellationToken.None);

        product.Name.ShouldBe("Clean Code");
        product.CategorySlug.ShouldBe("books");
        product.CreatedAt.ShouldBe(TestDb.Now);
    }

    [Theory]
    [InlineData("does-not-exist")]
    [InlineData("hidden-book")]
    public async Task GetBySlugAsync_WhenMissingOrInactive_ThrowsNotFound(string slug)
    {
        await Should.ThrowAsync<NotFoundException>(() => _sut.GetBySlugAsync(slug, CancellationToken.None));
    }

    [Fact]
    public async Task GetBySlugAsync_SecondCall_IsServedFromCache()
    {
        await _sut.GetBySlugAsync("clean-code", CancellationToken.None);
        await RenameAsync("clean-code", "Clean Code 2nd Edition");

        var second = await _sut.GetBySlugAsync("clean-code", CancellationToken.None);

        second.Name.ShouldBe("Clean Code"); // the change bypassed the services, so the cache was not invalidated
        _cacheStore.Hits.ShouldBe(1);
    }

    [Fact]
    public async Task GetBySlugAsync_AfterInvalidate_ReadsFreshData()
    {
        await _sut.GetBySlugAsync("clean-code", CancellationToken.None);
        await RenameAsync("clean-code", "Clean Code 2nd Edition");

        await _cache.InvalidateAsync(CancellationToken.None);
        var fresh = await _sut.GetBySlugAsync("clean-code", CancellationToken.None);

        fresh.Name.ShouldBe("Clean Code 2nd Edition");
    }

    [Fact]
    public async Task GetProductsAsync_DifferentQueries_AreCachedSeparately()
    {
        var all = await _sut.GetProductsAsync(new ProductQuery(), CancellationToken.None);
        var cheap = await _sut.GetProductsAsync(new ProductQuery { MaxPrice = 600m }, CancellationToken.None);
        var allAgain = await _sut.GetProductsAsync(new ProductQuery(), CancellationToken.None);

        all.TotalCount.ShouldBe(3);
        cheap.TotalCount.ShouldBe(1);
        allAgain.TotalCount.ShouldBe(3);
        _cacheStore.Hits.ShouldBe(1);
    }

    [Fact]
    public async Task GetBySlugAsync_WhenMissing_DoesNotCacheTheFailure()
    {
        await Should.ThrowAsync<NotFoundException>(() => _sut.GetBySlugAsync("no-such-product", CancellationToken.None));
        await Should.ThrowAsync<NotFoundException>(() => _sut.GetBySlugAsync("no-such-product", CancellationToken.None));

        _cacheStore.Hits.ShouldBe(0);
    }

    private async Task RenameAsync(string slug, string newName)
    {
        var product = await _db.Products.SingleAsync(p => p.Slug == slug);
        product.UpdateDetails(newName, product.Slug, product.Description, product.CategoryId, product.ImageUrl, product.Brand);
        await _db.SaveChangesAsync();
    }
}
