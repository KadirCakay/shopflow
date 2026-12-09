using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Orders;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class OrdersController(OrderService orders) : ControllerBase
{
    public const string ReplayedHeader = "Idempotent-Replayed";

    /// <summary>
    /// Places an order from the cart and pays for it. Send a unique Idempotency-Key header per
    /// checkout attempt: repeating the request with the same key returns the original order (200)
    /// instead of creating a second one.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDto>> CreateAsync(
        CreateOrderRequest request,
        [FromHeader(Name = IdempotencyKey.HeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await orders.CreateOrderAsync(request, idempotencyKey, cancellationToken);
        if (result.IsReplay)
        {
            Response.Headers[ReplayedHeader] = "true";
            return Ok(result.Order);
        }

        return CreatedAtRoute("GetOrder", new { id = result.Order.Id }, result.Order);
    }

    [HttpGet]
    [ProducesResponseType<PagedResult<OrderSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync([FromQuery] OrderListQuery query, CancellationToken cancellationToken) =>
        await orders.GetMyOrdersAsync(query, cancellationToken);

    [HttpGet("{id:guid}", Name = "GetOrder")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<OrderDto> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await orders.GetMyOrderAsync(id, cancellationToken);

    /// <summary>Cancels a Pending order or refunds a Paid one. Stock is returned.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<OrderDto> CancelAsync(Guid id, CancellationToken cancellationToken) =>
        await orders.CancelOrderAsync(id, cancellationToken);
}
