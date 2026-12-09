namespace ShopFlow.Domain.Orders;

public enum OrderStatus
{
    Pending = 0,
    Paid = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4,
    Refunded = 5,
}

public static class OrderStatuses
{
    /// <summary>
    /// Orders that count as sales: the money was received and kept. Pending orders are not paid yet,
    /// Cancelled ones were never paid and Refunded ones gave the money back.
    /// </summary>
    public static readonly IReadOnlyList<OrderStatus> Sold = [OrderStatus.Paid, OrderStatus.Shipped, OrderStatus.Delivered];
}
