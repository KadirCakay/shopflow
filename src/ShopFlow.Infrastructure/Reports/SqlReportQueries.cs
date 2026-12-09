using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Reports;
using ShopFlow.Domain.Orders;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Reports;

/// <summary>
/// Report queries in plain PostgreSQL. <c>SqlQuery</c> takes an interpolated string but sends every
/// <c>{value}</c> as a SQL parameter, never as text, so there is no SQL injection.
/// Column aliases are snake_case because the naming convention maps result properties the same way as entities.
/// </summary>
internal sealed class SqlReportQueries(AppDbContext db) : IReportQueries
{
    // Statuses are stored as text ("Paid"); the array becomes a text[] parameter for "= ANY(...)".
    private static readonly string[] SoldStatuses = OrderStatuses.Sold.Select(s => s.ToString()).ToArray();

    public async Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        var fromUtc = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // generate_series produces every day of the range, so days without sales appear as 0 in the chart.
        // The inner query groups paid orders by UTC day: date_trunc cuts the time part off.
        var rows = await db.Database.SqlQuery<DailySalesRow>($"""
            SELECT d.day::date                     AS date,
                   COALESCE(s.order_count, 0)::int AS order_count,
                   COALESCE(s.revenue, 0)          AS revenue
            FROM generate_series({firstDay}::date, {lastDay}::date, interval '1 day') AS d(day)
            LEFT JOIN (
                SELECT date_trunc('day', o.paid_at AT TIME ZONE 'UTC') AS day,
                       count(*)                                         AS order_count,
                       sum(o.total_amount)                              AS revenue
                FROM orders o
                WHERE o.paid_at >= {fromUtc}
                  AND o.paid_at < {toExclusiveUtc}
                  AND o.status = ANY({SoldStatuses})
                GROUP BY 1
            ) s ON s.day = d.day
            ORDER BY d.day
            """).ToListAsync(cancellationToken);

        return rows.Select(r => new DailySalesDto(r.Date, r.OrderCount, r.Revenue)).ToList();
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(int limit, CancellationToken cancellationToken)
    {
        // Units come from order lines (the snapshot), the name from the current product.
        var rows = await db.Database.SqlQuery<TopProductRow>($"""
            SELECT p.id                    AS product_id,
                   p.name                  AS name,
                   p.slug                  AS slug,
                   sum(oi.quantity)::int   AS units_sold,
                   sum(oi.line_total)      AS revenue
            FROM order_items oi
            JOIN orders o   ON o.id = oi.order_id
            JOIN products p ON p.id = oi.product_id
            WHERE o.status = ANY({SoldStatuses})
            GROUP BY p.id, p.name, p.slug
            ORDER BY units_sold DESC, revenue DESC, p.name
            LIMIT {limit}
            """).ToListAsync(cancellationToken);

        return rows.Select(r => new TopProductDto(r.ProductId, r.Name, r.Slug, r.UnitsSold, r.Revenue)).ToList();
    }

    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(int threshold, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<LowStockRow>($"""
            SELECT p.id             AS product_id,
                   p.name           AS name,
                   p.slug           AS slug,
                   p.stock_quantity AS stock_quantity
            FROM products p
            WHERE p.is_active AND p.stock_quantity <= {threshold}
            ORDER BY p.stock_quantity, p.name
            """).ToListAsync(cancellationToken);

        return rows.Select(r => new LowStockProductDto(r.ProductId, r.Name, r.Slug, r.StockQuantity)).ToList();
    }

    // Result shapes for SqlQuery. They are separate from the DTOs so the API contract does not depend on SQL column names.
    private sealed record DailySalesRow(DateOnly Date, int OrderCount, decimal Revenue);

    private sealed record TopProductRow(Guid ProductId, string Name, string Slug, int UnitsSold, decimal Revenue);

    private sealed record LowStockRow(Guid ProductId, string Name, string Slug, int StockQuantity);
}
