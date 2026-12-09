using System.Linq.Expressions;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Reviews;

namespace ShopFlow.Application.Catalog;

/// <summary>
/// Hand-written mappings (no AutoMapper). They are expressions, so EF Core translates them
/// into a SELECT of only the needed columns instead of loading whole entities.
/// <para>
/// The rating is not stored on the product: it is computed from the reviews table with a correlated
/// subquery, so there is a single source of truth and adding a review never updates (and locks) the
/// product row that checkout also updates. The catalog cache keeps the cost of the subquery low.
/// </para>
/// </summary>
public static class ProductMappings
{
    public static Expression<Func<Product, ProductListItemDto>> ToListItem(IQueryable<Review> reviews) => p => new ProductListItemDto(
        p.Id,
        p.Name,
        p.Slug,
        p.Brand,
        p.Price,
        p.ListPrice,
        p.StockQuantity,
        p.ImageUrl,
        p.CategoryId,
        p.Category!.Name,
        reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Rating) ?? 0,
        reviews.Count(r => r.ProductId == p.Id));

    public static Expression<Func<Product, ProductDetailDto>> ToDetail(IQueryable<Review> reviews) => p => new ProductDetailDto(
        p.Id,
        p.Name,
        p.Slug,
        p.Brand,
        p.Description,
        p.Price,
        p.ListPrice,
        p.StockQuantity,
        p.ImageUrl,
        p.CategoryId,
        p.Category!.Name,
        p.Category.Slug,
        p.IsActive,
        reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Rating) ?? 0,
        reviews.Count(r => r.ProductId == p.Id),
        p.CreatedAt,
        p.UpdatedAt);
}
