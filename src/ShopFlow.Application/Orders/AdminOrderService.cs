using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Orders;

namespace ShopFlow.Application.Orders;

/// <summary>Order management for administrators: list every order, ship and deliver.</summary>
public sealed class AdminOrderService(
    IAppDbContext db,
    OrderService orders,
    TimeProvider timeProvider,
    IValidator<OrderListQuery> listValidator)
{
    public async Task<PagedResult<OrderSummaryDto>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await OrderQueries.Summaries(db.Orders, query.Status)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<OrderDto> GetOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        await EnsureExistsAsync(orderId, cancellationToken);
        return await orders.GetOrderDtoAsync(orderId, cancellationToken);
    }

    public Task<OrderDto> ShipAsync(Guid orderId, CancellationToken cancellationToken) =>
        TransitionAsync(orderId, (order, now) => order.Ship(now), cancellationToken);

    public Task<OrderDto> DeliverAsync(Guid orderId, CancellationToken cancellationToken) =>
        TransitionAsync(orderId, (order, now) => order.Deliver(now), cancellationToken);

    // An invalid transition throws DomainException (→ 409); a concurrent change of the same
    // order fails the xmin check with DbUpdateConcurrencyException (→ 409).
    private async Task<OrderDto> TransitionAsync(Guid orderId, Action<Order, DateTime> transition, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("Order", orderId);

        transition(order, timeProvider.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);

        return await orders.GetOrderDtoAsync(orderId, cancellationToken);
    }

    private async Task EnsureExistsAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (!await db.Orders.AnyAsync(o => o.Id == orderId, cancellationToken))
        {
            throw new NotFoundException("Order", orderId);
        }
    }
}
