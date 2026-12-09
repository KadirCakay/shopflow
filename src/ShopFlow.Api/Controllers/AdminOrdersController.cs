using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Common.Security;
using ShopFlow.Application.Orders;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/admin/orders")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminOrdersController(AdminOrderService orders) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<PagedResult<OrderSummaryDto>> GetOrdersAsync([FromQuery] OrderListQuery query, CancellationToken cancellationToken) =>
        await orders.GetOrdersAsync(query, cancellationToken);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<OrderDto> GetOrderAsync(Guid id, CancellationToken cancellationToken) =>
        await orders.GetOrderAsync(id, cancellationToken);

    [HttpPost("{id:guid}/ship")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<OrderDto> ShipAsync(Guid id, CancellationToken cancellationToken) =>
        await orders.ShipAsync(id, cancellationToken);

    [HttpPost("{id:guid}/deliver")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<OrderDto> DeliverAsync(Guid id, CancellationToken cancellationToken) =>
        await orders.DeliverAsync(id, cancellationToken);
}
