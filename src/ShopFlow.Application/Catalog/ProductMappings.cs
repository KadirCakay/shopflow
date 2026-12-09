using System.Linq.Expressions;
using ShopFlow.Domain.Catalog;

namespace ShopFlow.Application.Catalog;

/// <summary>
/// Hand-written mappings (no AutoMapper). They are expressions, so EF Core translates them
/// into a SELECT of only the needed columns instead of loading whole entities.
/// </summary>
public static class ProductMappings
{
    public static readonly Expression<Func<Product, ProductListItemDto>> ToListItem = p => new ProductListItemDto(
        p.Id,
        p.Name,
        p.Slug,
        p.Price,
        p.StockQuantity,
        p.ImageUrl,
        p.CategoryId,
        p.Category!.Name);

    public static readonly Expression<Func<Product, ProductDetailDto>> ToDetail = p => new ProductDetailDto(
        p.Id,
        p.Name,
        p.Slug,
        p.Description,
        p.Price,
        p.StockQuantity,
        p.ImageUrl,
        p.CategoryId,
        p.Category!.Name,
        p.Category.Slug,
        p.IsActive,
        p.CreatedAt,
        p.UpdatedAt);
}
