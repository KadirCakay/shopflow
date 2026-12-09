namespace ShopFlow.Domain.Orders;

/// <summary>Input for <see cref="Order.Create"/>: what is being bought, at which price.</summary>
public sealed record OrderLine(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);
