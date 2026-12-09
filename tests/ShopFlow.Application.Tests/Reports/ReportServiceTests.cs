using FluentValidation;
using NSubstitute;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Reports;
using ShopFlow.Application.Tests.TestSupport;

namespace ShopFlow.Application.Tests.Reports;

public class ReportServiceTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(TestDb.Now);

    private readonly IReportQueries _queries = Substitute.For<IReportQueries>();
    private readonly ReportService _sut;

    public ReportServiceTests()
    {
        _queries.GetDailySalesAsync(Arg.Any<DateOnly>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns([new DailySalesDto(Today.AddDays(-1), 2, 300m), new DailySalesDto(Today, 1, 49.90m)]);

        _sut = new ReportService(
            _queries,
            TestDb.Clock(),
            new SalesReportQueryValidator(),
            new TopProductsQueryValidator(),
            new LowStockQueryValidator());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSalesAsync_WithoutDates_UsesTheLast30DaysIncludingToday()
    {
        var report = await _sut.GetSalesAsync(new SalesReportQuery(), Ct);

        report.To.ShouldBe(Today);
        report.From.ShouldBe(Today.AddDays(-29));
        await _queries.Received(1).GetDailySalesAsync(Today.AddDays(-29), Today, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSalesAsync_AddsUpTotals()
    {
        var report = await _sut.GetSalesAsync(new SalesReportQuery(), Ct);

        report.TotalOrders.ShouldBe(3);
        report.TotalRevenue.ShouldBe(349.90m);
    }

    [Fact]
    public async Task GetSalesAsync_WhenFromIsAfterTo_ThrowsValidationException()
    {
        var query = new SalesReportQuery { From = Today, To = Today.AddDays(-1) };

        await Should.ThrowAsync<ValidationException>(() => _sut.GetSalesAsync(query, Ct));
    }

    [Fact]
    public async Task GetSalesAsync_WhenOnlyFromIsFarInThePast_RejectsTheResolvedRange()
    {
        var query = new SalesReportQuery { From = Today.AddYears(-3) };

        await Should.ThrowAsync<ValidationException>(() => _sut.GetSalesAsync(query, Ct));
    }

    [Fact]
    public async Task GetSalesAsync_WithFullYear_IsAllowed()
    {
        var query = new SalesReportQuery { From = Today.AddDays(-(ReportLimits.MaxSalesDays - 1)), To = Today };

        await Should.NotThrowAsync(() => _sut.GetSalesAsync(query, Ct));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ReportLimits.MaxTopProducts + 1)]
    public async Task GetTopProductsAsync_WithLimitOutOfRange_ThrowsValidationException(int limit)
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.GetTopProductsAsync(new TopProductsQuery { Limit = limit }, Ct));
    }

    [Fact]
    public async Task GetLowStockAsync_WithNegativeThreshold_ThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.GetLowStockAsync(new LowStockQuery { Threshold = -1 }, Ct));
    }

    [Fact]
    public async Task GetLowStockAsync_PassesTheThresholdThrough()
    {
        await _sut.GetLowStockAsync(new LowStockQuery { Threshold = 3 }, Ct);

        await _queries.Received(1).GetLowStockProductsAsync(3, Arg.Any<CancellationToken>());
    }
}
