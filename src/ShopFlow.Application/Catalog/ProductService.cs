using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Reviews;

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
                    .Select(ProductMappings.ToDetail(db.Reviews))
                    .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Product", slug),
            cancellationToken);

    /// <summary>
    /// Brands (with product counts) among the active products of a category and/or search, for the brand filter.
    /// The brand filter itself is not applied, so selecting one brand still shows the others as options.
    /// </summary>
    public async Task<IReadOnlyList<BrandFacetDto>> GetBrandsAsync(Guid? categoryId, string? search, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(new ProductQuery { CategoryId = categoryId, Search = search }, cancellationToken);

        return await cache.GetOrCreateAsync<IReadOnlyList<BrandFacetDto>>(
            CatalogCache.BrandsName(categoryId, search),
            async ct =>
            {
                var products = await FilterAsync(db.Products.AsNoTracking().Where(p => p.IsActive), search, categoryId, ct);
                return await products
                    .Where(p => p.Brand != null)
                    .GroupBy(p => p.Brand!)
                    .OrderBy(g => g.Key)
                    .Select(g => new BrandFacetDto(g.Key, g.Count()))
                    .ToListAsync(ct);
            },
            cancellationToken);
    }

    private async Task<PagedResult<ProductListItemDto>> QueryProductsAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        var products = await FilterAsync(db.Products.AsNoTracking().Where(p => p.IsActive), query.Search, query.CategoryId, cancellationToken);
        var reviews = db.Reviews;

        if (query.MinPrice is { } min)
        {
            products = products.Where(p => p.Price >= min);
        }

        if (query.MaxPrice is { } max)
        {
            products = products.Where(p => p.Price <= max);
        }

        if (query.Brand is { Length: > 0 } brands)
        {
            products = products.Where(p => p.Brand != null && brands.Contains(p.Brand));
        }

        if (query.MinRating is { } minRating)
        {
            products = products.Where(p => (reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Rating) ?? 0) >= minRating);
        }

        if (query.InStock == true)
        {
            products = products.Where(p => p.StockQuantity > 0);
        }

        if (query.OnSale == true)
        {
            products = products.Where(p => p.ListPrice != null);
        }

        return await ApplySort(products, query.Sort, reviews)
            .Select(ProductMappings.ToListItem(reviews))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    /// <summary>The filters shared by the product list and the brand list: search text and category (with sub-categories).</summary>
    private async Task<IQueryable<Product>> FilterAsync(
        IQueryable<Product> products,
        string? search,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();

            // EF Core translates ToLower().Contains() to SQL "lower(name) LIKE '%term%'".
            // The StringComparison overload suggested by CA1862 cannot be translated to SQL.
#pragma warning disable CA1862
            products = products.Where(p =>
                p.Name.ToLower().Contains(term)
                || p.Description.ToLower().Contains(term)
                || (p.Brand != null && p.Brand.ToLower().Contains(term)));
#pragma warning restore CA1862
        }

        if (categoryId is { } id)
        {
            var categoryIds = await categories.GetSelfAndDescendantIdsAsync(id, cancellationToken);
            products = products.Where(p => categoryIds.Contains(p.CategoryId));
        }

        return products;
    }

    // Every ordering ends with Id so paging is deterministic even when prices or names are equal.
    private static IQueryable<Product> ApplySort(IQueryable<Product> products, string? sort, IQueryable<Review> reviews) =>
        sort?.ToLowerInvariant() switch
        {
            ProductSort.PriceAsc => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSort.PriceDesc => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSort.NameAsc => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
            ProductSort.NameDesc => products.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
            ProductSort.Rating => products
                .OrderByDescending(p => reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Rating) ?? 0)
                .ThenByDescending(p => reviews.Count(r => r.ProductId == p.Id))
                .ThenBy(p => p.Id),
            ProductSort.Discount => products
                .OrderByDescending(p => p.ListPrice == null ? 0m : (p.ListPrice.Value - p.Price) / p.ListPrice.Value)
                .ThenBy(p => p.Id),
            _ => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id),
        };
}
