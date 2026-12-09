namespace ShopFlow.Application.Reports;

public sealed record DailySalesDto(DateOnly Date, int OrderCount, decimal Revenue);

/// <summary>Daily sales between two dates (inclusive). Days without sales are included with zeros.</summary>
public sealed record SalesReportDto(
    DateOnly From,
    DateOnly To,
    int TotalOrders,
    decimal TotalRevenue,
    IReadOnlyList<DailySalesDto> Days);

public sealed record TopProductDto(Guid ProductId, string Name, string Slug, int UnitsSold, decimal Revenue);

public sealed record LowStockProductDto(Guid ProductId, string Name, string Slug, int StockQuantity);
