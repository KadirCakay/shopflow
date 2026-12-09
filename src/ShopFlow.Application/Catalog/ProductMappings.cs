using System.Linq.Expressions;
using ShopFlow.Domain.Catalog;

namespace ShopFlow.Application.Catalog;

/// <summary>
/// Hand-written mappings (no AutoMapper). The expression versions are translated by EF Core
/// into a SELECT of only the needed columns; the extension methods are for objects already in memory.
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

    private static readonly Func<Product, ProductDetailDto> ToDetailCompiled = ToDetail.Compile();

    public static ProductDetailDto ToDetailDto(this Product product) => ToDetailCompiled(product);
}
