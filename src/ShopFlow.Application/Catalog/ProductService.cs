using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Catalog;

namespace ShopFlow.Application.Catalog;

/// <summary>Public (storefront) catalog queries. Results are cached; see <see cref="CatalogCache"/>.</summary>
public sealed class ProductService(
    IAppDbContext db,
    CategoryService categories,
    CatalogCache cache,
    IValidator<ProductQuery> queryValidator)
{
    public async Task<PagedResult<ProductListItemDto>> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        return await cache.GetOrCreateAsync(
            CatalogCache.ProductListName(query),
            ct => QueryProductsAsync(query, ct),
            cancellationToken);
    }

    public Task<ProductDetailDto> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            CatalogCache.ProductDetailName(slug),
            async ct => await db.Products
                    .AsNoTracking()
                    .Where(p => p.Slug == slug && p.IsActive)
                    .Select(ProductMappings.ToDetail)
                    .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Product", slug),
            cancellationToken);

    private async Task<PagedResult<ProductListItemDto>> QueryProductsAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        var products = db.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();

            // EF Core translates ToLower().Contains() to SQL "lower(name) LIKE '%term%'".
            // The StringComparison overload suggested by CA1862 cannot be translated to SQL.
#pragma warning disable CA1862
            products = products.Where(p =>
                p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
#pragma warning restore CA1862
        }

        if (query.CategoryId is { } categoryId)
        {
            var categoryIds = await categories.GetSelfAndDescendantIdsAsync(categoryId, cancellationToken);
            products = products.Where(p => categoryIds.Contains(p.CategoryId));
        }

        if (query.MinPrice is { } min)
        {
            products = products.Where(p => p.Price >= min);
        }

        if (query.MaxPrice is { } max)
        {
            products = products.Where(p => p.Price <= max);
        }

        return await ApplySort(products, query.Sort)
            .Select(ProductMappings.ToListItem)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    // Every ordering ends with Id so paging is deterministic even when prices or names are equal.
    private static IQueryable<Product> ApplySort(IQueryable<Product> products, string? sort) =>
        sort?.ToLowerInvariant() switch
        {
            ProductSort.PriceAsc => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSort.PriceDesc => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSort.NameAsc => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
            ProductSort.NameDesc => products.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
            _ => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id),
        };
}
