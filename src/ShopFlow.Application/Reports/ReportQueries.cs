using FluentValidation;

namespace ShopFlow.Application.Reports;

public static class ReportLimits
{
    public const int DefaultSalesDays = 30;
    public const int MaxSalesDays = 366;
    public const int DefaultTopProducts = 10;
    public const int MaxTopProducts = 50;
    public const int DefaultLowStockThreshold = 5;
    public const int MaxLowStockThreshold = 1000;
}

/// <summary>GET /api/admin/reports/sales. Dates are UTC calendar days; both ends are inclusive.</summary>
public sealed record SalesReportQuery
{
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }
}

public sealed record TopProductsQuery
{
    public int Limit { get; init; } = ReportLimits.DefaultTopProducts;
}

public sealed record LowStockQuery
{
    public int Threshold { get; init; } = ReportLimits.DefaultLowStockThreshold;
}

internal sealed class SalesReportQueryValidator : AbstractValidator<SalesReportQuery>
{
    public SalesReportQueryValidator()
    {
        RuleFor(q => q)
            .Must(q => q.From is null || q.To is null || q.From <= q.To)
            .WithName("from")
            .WithMessage("'from' must be on or before 'to'.");

        RuleFor(q => q)
            .Must(q => q.From is null || q.To is null || q.To.Value.DayNumber - q.From.Value.DayNumber < ReportLimits.MaxSalesDays)
            .WithName("to")
            .WithMessage($"The date range can be at most {ReportLimits.MaxSalesDays} days.");
    }
}

internal sealed class TopProductsQueryValidator : AbstractValidator<TopProductsQuery>
{
    public TopProductsQueryValidator() =>
        RuleFor(q => q.Limit).InclusiveBetween(1, ReportLimits.MaxTopProducts);
}

internal sealed class LowStockQueryValidator : AbstractValidator<LowStockQuery>
{
    public LowStockQueryValidator() =>
        RuleFor(q => q.Threshold).InclusiveBetween(0, ReportLimits.MaxLowStockThreshold);
}
