using FluentValidation;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Catalog;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Catalog;

public class AdminProductServiceTests : IAsyncLifetime
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly AdminProductService _sut;
    private Category _books = null!;

    public AdminProductServiceTests()
    {
        _sut = new AdminProductService(
            _db,
            new CreateProductRequestValidator(),
            new UpdateProductRequestValidator(),
            new UpdateStockRequestValidator(),
            new AdminProductQueryValidator());
    }

    public async ValueTask InitializeAsync()
    {
        _books = await _db.AddCategoryAsync("Books");
        await _db.AddProductAsync(_books, "Clean Code");
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task CreateAsync_WithoutSlug_GeneratesSlugFromName()
    {
        var product = await _sut.CreateAsync(
            new CreateProductRequest("Refactoring 2nd Edition", null, "Book", 500m, 3, _books.Id, null),
            CancellationToken.None);

        product.Slug.ShouldBe("refactoring-2nd-edition");
    }

    [Fact]
    public async Task CreateAsync_WithExistingSlug_ThrowsConflict()
    {
        await Should.ThrowAsync<ConflictException>(() => _sut.CreateAsync(
            new CreateProductRequest("Another", "clean-code", "Book", 10m, 1, _books.Id, null),
            CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_WithUnknownCategory_ThrowsValidationException()
    {
        var ex = await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(
            new CreateProductRequest("Orphan", null, "Book", 10m, 1, Guid.NewGuid(), null),
            CancellationToken.None));

        ex.Errors.ShouldContain(e => e.PropertyName == "CategoryId");
    }

    [Theory]
    [InlineData("", 10, 1)]
    [InlineData("Name", -1, 1)]
    [InlineData("Name", 10, -1)]
    public async Task CreateAsync_WithInvalidInput_ThrowsValidationException(string name, decimal price, int stock)
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(
            new CreateProductRequest(name, null, "Book", price, stock, _books.Id, null),
            CancellationToken.None));
    }

    [Fact]
    public async Task DeactivateAsync_WhenProductMissing_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => _sut.DeactivateAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ChangesPriceWithoutTouchingStock()
    {
        var product = _db.Products.Single();

        var updated = await _sut.UpdateAsync(
            product.Id,
            new UpdateProductRequest("Clean Code", null, "Updated", 42.50m, _books.Id, null, true),
            CancellationToken.None);

        updated.Price.ShouldBe(42.50m);
        updated.StockQuantity.ShouldBe(10);
    }
}
