using ShopFlow.Domain.Common;
using ShopFlow.Domain.Orders;

namespace ShopFlow.Domain.Tests.Orders;

public class OrderTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);
    private static readonly ShippingAddress Address = new("Ada Lovelace", "05551234567", "Istanbul", "Kadikoy", "Moda Cd. 1", "34710");

    private static Order CreateOrder(params OrderLine[] lines) =>
        Order.Create(
            Guid.NewGuid(),
            "SF-20261205-000001",
            Address,
            "key-1",
            lines.Length > 0 ? lines : [new OrderLine(Guid.NewGuid(), "Mouse", 100m, 2)],
            Now);

    private static Order OrderIn(OrderStatus status)
    {
        var order = CreateOrder();
        if (status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Refunded)
        {
            order.MarkAsPaid(Now);
        }

        if (status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            order.Ship(Now);
        }

        if (status == OrderStatus.Delivered)
        {
            order.Deliver(Now);
        }

        if (status == OrderStatus.Cancelled)
        {
            order.Cancel(Now);
        }

        if (status == OrderStatus.Refunded)
        {
            order.Refund(Now);
        }

        return order;
    }

    [Fact]
    public void Create_CalculatesTotalFromSnapshotLines()
    {
        var order = CreateOrder(
            new OrderLine(Guid.NewGuid(), "Mouse", 100.50m, 2),
            new OrderLine(Guid.NewGuid(), "Keyboard", 49.99m, 1));

        order.Status.ShouldBe(OrderStatus.Pending);
        order.TotalAmount.ShouldBe(250.99m);
        order.Items.Single(i => i.ProductName == "Mouse").LineTotal.ShouldBe(201.00m);
        order.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Create_WithoutItems_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            Order.Create(Guid.NewGuid(), "SF-1", Address, "key", [], Now));
    }

    [Fact]
    public void Create_WithDuplicateProduct_ThrowsDomainException()
    {
        var productId = Guid.NewGuid();

        Should.Throw<DomainException>(() => CreateOrder(
            new OrderLine(productId, "Mouse", 10m, 1),
            new OrderLine(productId, "Mouse", 10m, 1)));
    }

    [Fact]
    public void Create_WithLocalTime_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create(
            Guid.NewGuid(), "SF-1", Address, "key", [new OrderLine(Guid.NewGuid(), "Mouse", 1m, 1)], DateTime.SpecifyKind(Now, DateTimeKind.Local)));
    }

    [Fact]
    public void HappyPath_PendingToPaidToShippedToDelivered_SetsTimestamps()
    {
        var order = CreateOrder();
        var paidAt = Now.AddMinutes(1);
        var shippedAt = Now.AddDays(1);
        var deliveredAt = Now.AddDays(2);

        order.MarkAsPaid(paidAt);
        order.Ship(shippedAt);
        order.Deliver(deliveredAt);

        order.Status.ShouldBe(OrderStatus.Delivered);
        order.PaidAt.ShouldBe(paidAt);
        order.ShippedAt.ShouldBe(shippedAt);
        order.DeliveredAt.ShouldBe(deliveredAt);
    }

    [Fact]
    public void Cancel_WhenPending_SetsCancelled()
    {
        var order = CreateOrder();

        order.Cancel(Now);

        order.Status.ShouldBe(OrderStatus.Cancelled);
        order.CancelledAt.ShouldBe(Now);
    }

    [Fact]
    public void Refund_WhenPaid_SetsRefunded()
    {
        var order = OrderIn(OrderStatus.Paid);

        order.Refund(Now);

        order.Status.ShouldBe(OrderStatus.Refunded);
    }

    public static TheoryData<OrderStatus, OrderStatus> InvalidTransitions => new()
    {
        { OrderStatus.Pending, OrderStatus.Shipped },
        { OrderStatus.Pending, OrderStatus.Delivered },
        { OrderStatus.Pending, OrderStatus.Refunded },
        { OrderStatus.Paid, OrderStatus.Paid },
        { OrderStatus.Paid, OrderStatus.Cancelled },
        { OrderStatus.Paid, OrderStatus.Delivered },
        { OrderStatus.Shipped, OrderStatus.Cancelled },
        { OrderStatus.Shipped, OrderStatus.Refunded },
        { OrderStatus.Delivered, OrderStatus.Cancelled },
        { OrderStatus.Delivered, OrderStatus.Refunded },
        { OrderStatus.Cancelled, OrderStatus.Paid },
        { OrderStatus.Refunded, OrderStatus.Shipped },
    };

    [Theory]
    [MemberData(nameof(InvalidTransitions))]
    public void Transition_WhenNotAllowed_ThrowsDomainExceptionAndKeepsStatus(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);

        Action transition = to switch
        {
            OrderStatus.Paid => () => order.MarkAsPaid(Now),
            OrderStatus.Shipped => () => order.Ship(Now),
            OrderStatus.Delivered => () => order.Deliver(Now),
            OrderStatus.Cancelled => () => order.Cancel(Now),
            OrderStatus.Refunded => () => order.Refund(Now),
            _ => throw new ArgumentOutOfRangeException(nameof(to)),
        };

        Should.Throw<DomainException>(transition);
        order.Status.ShouldBe(from);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, true)]
    [InlineData(OrderStatus.Paid, true)]
    [InlineData(OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void CanBeCancelledByCustomer_OnlyBeforeShipping(OrderStatus status, bool expected)
    {
        OrderIn(status).CanBeCancelledByCustomer.ShouldBe(expected);
    }

    [Fact]
    public void ShippingAddress_IsACopy_NotAReference()
    {
        var saved = new ShopFlow.Domain.Addresses.Address(Guid.NewGuid(), "Home", "Ada", "05551234567", "Istanbul", "Kadikoy", "Old Street", "34710");
        var snapshot = ShippingAddress.From(saved);

        saved.Update("Home", "Ada", "05551234567", "Ankara", "Cankaya", "New Street", "06100");

        snapshot.City.ShouldBe("Istanbul");
        snapshot.Line.ShouldBe("Old Street");
    }
}
