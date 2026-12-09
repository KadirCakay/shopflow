namespace ShopFlow.Contracts;

/// <summary>
/// Integration event: an order was placed and paid. Published through the transactional outbox,
/// so it is delivered at least once; consumers must tolerate duplicates.
/// It carries everything a consumer needs (e-mail, lines) so consumers do not query the shop database.
/// </summary>
public sealed record OrderPlaced(
    Guid OrderId,
    string OrderNumber,
    Guid UserId,
    string CustomerEmail,
    string CustomerName,
    decimal TotalAmount,
    DateTime PlacedAtUtc,
    IReadOnlyList<OrderPlacedLine> Lines)
{
    public const string RoutingKey = "order.placed";
}

public sealed record OrderPlacedLine(string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
