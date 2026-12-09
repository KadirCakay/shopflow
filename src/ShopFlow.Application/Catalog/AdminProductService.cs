using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Catalog;

/// <summary>Product management use cases for administrators. Every change invalidates the storefront cache.</summary>
public sealed class AdminProductService(
    IAppDbContext db,
    CatalogCache cache,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator,
    IValidator<UpdateStockRequest> stockValidator,
    IValidator<AdminProductQuery> queryValidator)
{
    public async Task<PagedResult<AdminProductListItemDto>> GetProductsAsync(AdminProductQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var products = db.Products.AsNoTracking();
        if (!query.IncludeInactive)
        {
            products = products.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
#pragma warning disable CA1862 // ToLower().Contains() is translated to SQL; the StringComparison overload is not.
            products = products.Where(p =>
                p.Name.ToLower().Contains(term) || p.Slug.Contains(term) || (p.Brand != null && p.Brand.ToLower().Contains(term)));
#pragma warning restore CA1862
        }

        return await products
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new AdminProductListItemDto(
                p.Id, p.Name, p.Slug, p.Brand, p.Price, p.ListPrice, p.StockQuantity, p.IsActive, p.Category!.Name, p.UpdatedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<ProductDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(ProductMappings.ToDetail(db.Reviews))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Product", id);

    public async Task<ProductDetailDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        var slug = request.Slug ?? Slug.FromText(request.Name);
        await EnsureSlugIsFreeAsync(slug, excludeProductId: null, cancellationToken);

        var product = new Product(
            request.Name, slug, request.Description, request.Price, request.StockQuantity, request.CategoryId, request.ImageUrl,
            request.Brand, request.ListPrice);
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var product = await FindAsync(id, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        var slug = request.Slug ?? Slug.FromText(request.Name);
        await EnsureSlugIsFreeAsync(slug, product.Id, cancellationToken);

        product.UpdateDetails(request.Name, slug, request.Description, request.CategoryId, request.ImageUrl, request.Brand);
        product.ChangePrice(request.Price, request.ListPrice);
        if (request.IsActive)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto> SetStockAsync(Guid id, UpdateStockRequest request, CancellationToken cancellationToken)
    {
        await stockValidator.ValidateAndThrowAsync(request, cancellationToken);
        var product = await FindAsync(id, cancellationToken);

        product.SetStock(request.StockQuantity);
        await db.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    /// <summary>Soft delete. Orders keep their snapshot of the product, so nothing is lost.</summary>
    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await FindAsync(id, cancellationToken);
        product.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken);
    }

    private async Task<Product> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
        ?? throw new NotFoundException("Product", id);

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            throw new ValidationException([new ValidationFailure("CategoryId", "Category does not exist.")]);
        }
    }

    private async Task EnsureSlugIsFreeAsync(string slug, Guid? excludeProductId, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(p => p.Slug == slug && p.Id != excludeProductId, cancellationToken))
        {
            throw new ConflictException($"A product with slug '{slug}' already exists.");
        }
    }
}
