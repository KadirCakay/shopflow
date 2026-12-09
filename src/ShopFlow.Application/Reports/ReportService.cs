using FluentValidation;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Application.Reports;

/// <summary>Admin reports: validates the parameters, fills in defaults and adds totals.</summary>
public sealed class ReportService(
    IReportQueries queries,
    TimeProvider timeProvider,
    IValidator<SalesReportQuery> salesValidator,
    IValidator<TopProductsQuery> topProductsValidator,
    IValidator<LowStockQuery> lowStockValidator)
{
    public async Task<SalesReportDto> GetSalesAsync(SalesReportQuery query, CancellationToken cancellationToken)
    {
        // Missing ends get defaults: "to" is today (UTC), "from" is 30 days before "to".
        // The rules are checked on the resolved range, so "?from=2020-01-01" alone is also limited.
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var to = query.To ?? today;
        var from = query.From ?? to.AddDays(-(ReportLimits.DefaultSalesDays - 1));
        await salesValidator.ValidateAndThrowAsync(new SalesReportQuery { From = from, To = to }, cancellationToken);

        var days = await queries.GetDailySalesAsync(from, to, cancellationToken);
        return new SalesReportDto(from, to, days.Sum(d => d.OrderCount), days.Sum(d => d.Revenue), days);
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(TopProductsQuery query, CancellationToken cancellationToken)
    {
        await topProductsValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await queries.GetTopProductsAsync(query.Limit, cancellationToken);
    }

    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync(LowStockQuery query, CancellationToken cancellationToken)
    {
        await lowStockValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await queries.GetLowStockProductsAsync(query.Threshold, cancellationToken);
    }
}
