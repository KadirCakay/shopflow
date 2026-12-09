namespace ShopFlow.Application.Catalog;

public sealed record CreateProductRequest(
    string Name,
    string? Slug,
    string Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId,
    string? ImageUrl,
    string? Brand = null,
    decimal? ListPrice = null);

public sealed record UpdateProductRequest(
    string Name,
    string? Slug,
    string Description,
    decimal Price,
    Guid CategoryId,
    string? ImageUrl,
    bool IsActive,
    string? Brand = null,
    decimal? ListPrice = null);

public sealed record UpdateStockRequest(int StockQuantity);

/// <summary>Admin product list: unlike the storefront it can include inactive products.</summary>
public sealed record AdminProductQuery
{
    public string? Search { get; init; }

    public bool IncludeInactive { get; init; } = true;

    public int Page { get; init; } = Common.Models.Paging.DefaultPage;

    public int PageSize { get; init; } = Common.Models.Paging.DefaultPageSize;
}

public sealed record AdminProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? Brand,
    decimal Price,
    decimal? ListPrice,
    int StockQuantity,
    bool IsActive,
    string CategoryName,
    DateTime UpdatedAt);
