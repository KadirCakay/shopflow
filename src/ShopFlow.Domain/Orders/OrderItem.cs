using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Orders;

/// <summary>
/// A line of an order. Product name and unit price are snapshots taken at order time, so changing
/// the product's price later does not change what the customer paid.
/// </summary>
public sealed class OrderItem : Entity
{
    internal OrderItem(Guid orderId, OrderLine line)
    {
        if (line.ProductId == Guid.Empty)
        {
            throw new DomainException("Product is required.");
        }

        OrderId = orderId;
        ProductId = line.ProductId;
        ProductName = Guard.NotEmpty(line.ProductName, nameof(ProductName), 200);
        UnitPrice = Guard.NotNegative(line.UnitPrice, nameof(UnitPrice));
        Quantity = Guard.Positive(line.Quantity, nameof(Quantity));
        LineTotal = UnitPrice * Quantity;
    }

    // Required by EF Core for materialization.
    private OrderItem()
    {
    }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal { get; private set; }
}
