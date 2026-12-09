using ShopFlow.Application.Reports;

namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// Aggregate queries for admin reports. They are written in SQL (GROUP BY, date_trunc, SUM) in
/// Infrastructure, because they are database-specific and read many rows but return few.
/// </summary>
public interface IReportQueries
{
    /// <summary>One row per day from <paramref name="firstDay"/> to <paramref name="lastDay"/> (inclusive), zeros for days without sales.</summary>
    Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken);

    Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(int threshold, CancellationToken cancellationToken);
}
