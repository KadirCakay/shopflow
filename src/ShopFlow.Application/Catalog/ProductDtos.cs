namespace ShopFlow.Application.Catalog;

/// <summary>A product card in lists. <c>RatingAverage</c> is 0 when there are no reviews yet.</summary>
public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? Brand,
    decimal Price,
    decimal? ListPrice,
    int StockQuantity,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName,
    double RatingAverage,
    int ReviewCount);

public sealed record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Brand,
    string Description,
    decimal Price,
    decimal? ListPrice,
    int StockQuantity,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    bool IsActive,
    double RatingAverage,
    int ReviewCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CategoryDto(Guid Id, string Name, string Slug, Guid? ParentId, IReadOnlyList<CategoryDto> Children);

/// <summary>A brand and how many matching products it has: the brand filter of the storefront sidebar.</summary>
public sealed record BrandFacetDto(string Name, int ProductCount);
