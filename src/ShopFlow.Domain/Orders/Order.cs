using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Orders;

/// <summary>
/// An order and its lifecycle. The status can only change through the methods below, which
/// implement this state machine:
/// <code>
/// Pending ──pay──► Paid ──ship──► Shipped ──deliver──► Delivered
///    │               │
///    └─cancel─► Cancelled   └─refund─► Refunded
/// </code>
/// Any other transition throws a <see cref="DomainException"/> (→ 409 Conflict).
/// </summary>
public sealed class Order : Entity
{
    public const int OrderNumberMaxLength = 30;
    public const int IdempotencyKeyMaxLength = 100;

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Shipped, OrderStatus.Refunded],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = [],
        [OrderStatus.Refunded] = [],
    };

    private readonly List<OrderItem> _items = [];

    // Required by EF Core for materialization.
    private Order()
    {
    }

    public string OrderNumber { get; private set; } = null!;

    public Guid UserId { get; private set; }

    public OrderStatus Status { get; private set; }

    public decimal TotalAmount { get; private set; }

    public ShippingAddress ShippingAddress { get; private set; } = null!;

    public string IdempotencyKey { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime? PaidAt { get; private set; }

    public DateTime? ShippedAt { get; private set; }

    public DateTime? DeliveredAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    /// <summary>Optimistic concurrency token (PostgreSQL xmin): two admins cannot ship/cancel the same order at once.</summary>
    public uint Version { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items;

    /// <summary>A customer may cancel only before shipping: Pending is cancelled, Paid is refunded.</summary>
    public bool CanBeCancelledByCustomer => Status is OrderStatus.Pending or OrderStatus.Paid;

    public static Order Create(
        Guid userId,
        string orderNumber,
        ShippingAddress shippingAddress,
        string idempotencyKey,
        IReadOnlyCollection<OrderLine> lines,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(shippingAddress);
        ArgumentNullException.ThrowIfNull(lines);

        if (userId == Guid.Empty)
        {
            throw new DomainException("User is required.");
        }

        if (lines.Count == 0)
        {
            throw new DomainException("An order must contain at least one item.");
        }

        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            throw new DomainException("An order cannot contain the same product twice.");
        }

        var order = new Order
        {
            UserId = userId,
            OrderNumber = Guard.NotEmpty(orderNumber, nameof(OrderNumber), OrderNumberMaxLength),
            ShippingAddress = shippingAddress,
            IdempotencyKey = Guard.NotEmpty(idempotencyKey, nameof(IdempotencyKey), IdempotencyKeyMaxLength),
            Status = OrderStatus.Pending,
            CreatedAt = Guard.Utc(utcNow, nameof(CreatedAt)),
        };

        foreach (var line in lines)
        {
            order._items.Add(new OrderItem(order.Id, line));
        }

        order.TotalAmount = order._items.Sum(i => i.LineTotal);
        return order;
    }

    public bool CanTransitionTo(OrderStatus target) => AllowedTransitions[Status].Contains(target);

    public void MarkAsPaid(DateTime utcNow)
    {
        TransitionTo(OrderStatus.Paid);
        PaidAt = Guard.Utc(utcNow, nameof(PaidAt));
    }

    public void Ship(DateTime utcNow)
    {
        TransitionTo(OrderStatus.Shipped);
        ShippedAt = Guard.Utc(utcNow, nameof(ShippedAt));
    }

    public void Deliver(DateTime utcNow)
    {
        TransitionTo(OrderStatus.Delivered);
        DeliveredAt = Guard.Utc(utcNow, nameof(DeliveredAt));
    }

    /// <summary>Cancels an unpaid order (customer request or failed payment).</summary>
    public void Cancel(DateTime utcNow)
    {
        TransitionTo(OrderStatus.Cancelled);
        CancelledAt = Guard.Utc(utcNow, nameof(CancelledAt));
    }

    /// <summary>Cancels a paid order; the payment is refunded.</summary>
    public void Refund(DateTime utcNow)
    {
        TransitionTo(OrderStatus.Refunded);
        CancelledAt = Guard.Utc(utcNow, nameof(CancelledAt));
    }

    private void TransitionTo(OrderStatus target)
    {
        if (!CanTransitionTo(target))
        {
            throw new DomainException($"Order {OrderNumber} cannot move from {Status} to {target}.");
        }

        Status = target;
    }
}
