using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Application.Orders;

internal static class OrderMappings
{
    public static OrderDto ToDto(this Order order, IEnumerable<Payment> payments) => new(
        order.Id,
        order.OrderNumber,
        order.Status,
        order.TotalAmount,
        new ShippingAddressDto(
            order.ShippingAddress.FullName,
            order.ShippingAddress.Phone,
            order.ShippingAddress.City,
            order.ShippingAddress.District,
            order.ShippingAddress.Line,
            order.ShippingAddress.PostalCode),
        order.Items
            .OrderBy(i => i.ProductName, StringComparer.Ordinal)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
            .ToList(),
        payments
            .OrderBy(p => p.CreatedAt)
            .Select(p => new PaymentDto(p.Status, p.Amount, p.Provider, p.CardLast4, p.FailureReason, p.CreatedAt))
            .ToList(),
        order.CreatedAt,
        order.PaidAt,
        order.ShippedAt,
        order.DeliveredAt,
        order.CancelledAt);
}
