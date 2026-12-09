namespace ShopFlow.Application.Catalog;

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    int StockQuantity,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName);

public sealed record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int StockQuantity,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CategoryDto(Guid Id, string Name, string Slug, Guid? ParentId, IReadOnlyList<CategoryDto> Children);
