using ShopFlow.Domain.Orders;

namespace ShopFlow.Application.Orders;

internal static class OrderQueries
{
    /// <summary>Newest first, projected to the list DTO in SQL (no entities are loaded).</summary>
    public static IQueryable<OrderSummaryDto> Summaries(IQueryable<Order> orders, OrderStatus? status)
    {
        if (status is { } s)
        {
            orders = orders.Where(o => o.Status == s);
        }

        return orders
            .OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.OrderNumber,
                o.Status,
                o.TotalAmount,
                o.Items.Sum(i => i.Quantity),
                o.ShippingAddress.FullName,
                o.CreatedAt));
    }
}
