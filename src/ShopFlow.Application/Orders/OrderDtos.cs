using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Application.Orders;

public sealed record PaymentCardRequest(string CardNumber, string CardHolderName, int ExpiryMonth, int ExpiryYear, string Cvv)
{
    public override string ToString() => "PaymentCardRequest { *** }";
}

public sealed record CreateOrderRequest(Guid AddressId, PaymentCardRequest Card);

public sealed record OrderItemDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record ShippingAddressDto(string FullName, string Phone, string City, string District, string Line, string PostalCode);

public sealed record PaymentDto(PaymentStatus Status, decimal Amount, string Provider, string CardLast4, string? FailureReason, DateTime CreatedAt);

public sealed record OrderDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    ShippingAddressDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<PaymentDto> Payments,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ShippedAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt);

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    int ItemCount,
    string CustomerName,
    DateTime CreatedAt);

/// <summary>Result of POST /api/orders. IsReplay is true when the Idempotency-Key was already used.</summary>
public sealed record CreateOrderResult(OrderDto Order, bool IsReplay);

public sealed record OrderListQuery
{
    public OrderStatus? Status { get; init; }

    public int Page { get; init; } = Common.Models.Paging.DefaultPage;

    public int PageSize { get; init; } = Common.Models.Paging.DefaultPageSize;
}
