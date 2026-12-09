using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Common.Security;
using ShopFlow.Application.Reports;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/admin/reports")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminReportsController(ReportService reports) : ControllerBase
{
    /// <summary>Daily sales (paid, shipped and delivered orders) between two UTC dates, both inclusive. Defaults to the last 30 days.</summary>
    [HttpGet("sales")]
    [ProducesResponseType<SalesReportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<SalesReportDto> GetSalesAsync([FromQuery] SalesReportQuery query, CancellationToken cancellationToken) =>
        await reports.GetSalesAsync(query, cancellationToken);

    /// <summary>Best-selling products by units sold.</summary>
    [HttpGet("top-products")]
    [ProducesResponseType<IReadOnlyList<TopProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync([FromQuery] TopProductsQuery query, CancellationToken cancellationToken) =>
        await reports.GetTopProductsAsync(query, cancellationToken);

    /// <summary>Active products whose stock is at or below the threshold, lowest first.</summary>
    [HttpGet("low-stock")]
    [ProducesResponseType<IReadOnlyList<LowStockProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync([FromQuery] LowStockQuery query, CancellationToken cancellationToken) =>
        await reports.GetLowStockAsync(query, cancellationToken);
}
