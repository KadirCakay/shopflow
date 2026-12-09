using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Common.Models;
using ShopFlow.Contracts;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Application.Orders;

/// <summary>
/// Customer order use cases: checkout (stock reservation + payment), listing and cancellation.
/// </summary>
public sealed partial class OrderService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IPaymentProvider paymentProvider,
    IOrderNumberGenerator orderNumbers,
    CatalogCache catalogCache,
    IOutbox outbox,
    TimeProvider timeProvider,
    IValidator<CreateOrderRequest> createValidator,
    IValidator<OrderListQuery> listValidator,
    ILogger<OrderService> logger)
{
    private const string StockChangedMessage =
        "The stock of a product in your cart changed while the order was being placed. Please try again.";

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Places an order from the user's cart and charges the card.
    /// <list type="number">
    /// <item>Idempotency: if this key was already used by the user, the existing order is returned.</item>
    /// <item>One DB transaction: check and decrease stock, create the order with price snapshots, clear the cart.</item>
    /// <item>Optimistic concurrency: if another order changed the same products first, retry (max 3 times).</item>
    /// <item>Payment (outside the transaction, it is a remote call): success → Paid; failure → Cancelled, stock and cart restored.</item>
    /// </list>
    /// </summary>
    public async Task<CreateOrderResult> CreateOrderAsync(
        CreateOrderRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (IdempotencyKey.Validate(idempotencyKey) is { } keyError)
        {
            throw new ValidationException([new ValidationFailure(IdempotencyKey.HeaderName, keyError)]);
        }

        var key = idempotencyKey!;
        var userId = currentUser.RequiredUserId;

        if (await FindOrderIdByIdempotencyKeyAsync(userId, key, cancellationToken) is { } existingId)
        {
            return new CreateOrderResult(await GetOrderDtoAsync(existingId, cancellationToken), IsReplay: true);
        }

        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var address = await db.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.AddressId && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Address", request.AddressId);

        Guid orderId;
        try
        {
            orderId = await ConcurrencyRetry.ExecuteAsync(
                () => ReserveStockAndCreateOrderAsync(userId, ShippingAddress.From(address), key, cancellationToken),
                db.ChangeTracker.Clear,
                StockChangedMessage);
        }
        catch (DbUpdateException) when (!cancellationToken.IsCancellationRequested)
        {
            // Two requests with the same key raced past the first check; the unique index on
            // (user_id, idempotency_key) let only one of them insert. Return the winner's order.
            db.ChangeTracker.Clear();
            var winnerId = await FindOrderIdByIdempotencyKeyAsync(userId, key, cancellationToken);
            if (winnerId is null)
            {
                throw;
            }

            return new CreateOrderResult(await GetOrderDtoAsync(winnerId.Value, cancellationToken), IsReplay: true);
        }

        await catalogCache.InvalidateAsync(cancellationToken); // stock changed

        await ProcessPaymentAsync(orderId, request.Card, cancellationToken);

        return new CreateOrderResult(await GetOrderDtoAsync(orderId, cancellationToken), IsReplay: false);
    }

    public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(OrderListQuery query, CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = currentUser.RequiredUserId;

        return await OrderQueries.Summaries(db.Orders.Where(o => o.UserId == userId), query.Status)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<OrderDto> GetMyOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        if (!await db.Orders.AnyAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken))
        {
            throw new NotFoundException("Order", orderId);
        }

        return await GetOrderDtoAsync(orderId, cancellationToken);
    }

    /// <summary>
    /// Customer cancellation: a Pending order is cancelled, a Paid order is refunded.
    /// In both cases the reserved stock is put back.
    /// </summary>
    public async Task<OrderDto> CancelOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        var order = await db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Order", orderId);

        if (!order.CanBeCancelledByCustomer)
        {
            throw new ConflictException($"Order {order.OrderNumber} is {order.Status} and can no longer be cancelled.");
        }

        if (order.Status == OrderStatus.Paid)
        {
            var payment = await db.Payments.AsNoTracking()
                .FirstAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.Succeeded, cancellationToken);
            var refund = await paymentProvider.RefundAsync(payment.ProviderTransactionId!, payment.Amount, cancellationToken);
            if (!refund.Succeeded)
            {
                throw new ConflictException($"The refund could not be completed: {refund.FailureReason}");
            }
        }

        await ConcurrencyRetry.ExecuteAsync(
            async () =>
            {
                var tracked = await LoadOrderWithItemsAsync(orderId, cancellationToken);
                if (tracked.Status == OrderStatus.Paid)
                {
                    tracked.Refund(Now);
                    var payment = await db.Payments.FirstAsync(
                        p => p.OrderId == orderId && p.Status == PaymentStatus.Succeeded, cancellationToken);
                    payment.MarkRefunded();
                }
                else
                {
                    tracked.Cancel(Now); // throws (→ 409) if the status changed in the meantime
                }

                await RestockAsync(tracked, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            },
            db.ChangeTracker.Clear,
            StockChangedMessage);
        await catalogCache.InvalidateAsync(cancellationToken); // stock restored

        return await GetOrderDtoAsync(orderId, cancellationToken);
    }

    internal async Task<OrderDto> GetOrderDtoAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstAsync(o => o.Id == orderId, cancellationToken);
        var payments = await db.Payments.AsNoTracking().Where(p => p.OrderId == orderId).ToListAsync(cancellationToken);
        return order.ToDto(payments);
    }

    private async Task<Guid> ReserveStockAndCreateOrderAsync(
        Guid userId,
        ShippingAddress shippingAddress,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        // Everything below commits together or not at all. If any step throws, disposing the
        // transaction without commit rolls it back: no stock is lost and the cart stays intact.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var cart = await db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (cart is null || cart.IsEmpty)
        {
            throw new ConflictException("Your cart is empty.");
        }

        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var lines = new List<OrderLine>(cart.Items.Count);
        foreach (var item in cart.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product) || !product.IsActive)
            {
                var name = product?.Name ?? "A product";
                throw new ConflictException($"'{name}' in your cart is no longer available. Please remove it and try again.");
            }

            product.DecreaseStock(item.Quantity); // DomainException (→ 409) when stock is insufficient
            lines.Add(new OrderLine(product.Id, product.Name, product.Price, item.Quantity)); // price snapshot
        }

        var now = Now;
        var orderNumber = await orderNumbers.NextAsync(now, cancellationToken);
        var order = Order.Create(userId, orderNumber, shippingAddress, idempotencyKey, lines, now);
        db.Orders.Add(order);
        cart.Clear();

        // EF adds "WHERE xmin = <value we read>" to each product UPDATE. If another transaction
        // updated the product after we read it, this throws DbUpdateConcurrencyException → retry.
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return order.Id;
    }

    private async Task ProcessPaymentAsync(Guid orderId, PaymentCardRequest card, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == orderId, cancellationToken);
        var cardNumber = CardNumber.Normalize(card.CardNumber);

        var payment = Payment.Start(order.Id, order.TotalAmount, paymentProvider.Name, CardNumber.Last4(cardNumber), Now);
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        PaymentResult result;
        try
        {
            result = await paymentProvider.ChargeAsync(
                new PaymentRequest(
                    order.Id,
                    order.OrderNumber,
                    order.TotalAmount,
                    new CardDetails(cardNumber, card.CardHolderName, card.ExpiryMonth, card.ExpiryYear, card.Cvv)),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPaymentProviderError(logger, ex, order.OrderNumber);
            result = PaymentResult.Failure("The payment could not be processed. Please try again.");
        }

        db.ChangeTracker.Clear();
        await ConcurrencyRetry.ExecuteAsync(
            async () =>
            {
                var tracked = await LoadOrderWithItemsAsync(orderId, cancellationToken);
                var trackedPayment = await db.Payments.FirstAsync(p => p.Id == payment.Id, cancellationToken);

                if (result.Succeeded)
                {
                    trackedPayment.MarkSucceeded(result.TransactionId!);
                    tracked.MarkAsPaid(Now);

                    // Saved by the SaveChanges below, in the same transaction as the Paid status.
                    outbox.Add(OrderPlaced.RoutingKey, ToOrderPlacedEvent(tracked));
                }
                else
                {
                    trackedPayment.MarkFailed(result.FailureReason ?? "Payment was declined.");
                    tracked.Cancel(Now);
                    await RestockAsync(tracked, cancellationToken);
                    await RestoreCartAsync(tracked, cancellationToken);
                }

                await db.SaveChangesAsync(cancellationToken);
            },
            db.ChangeTracker.Clear,
            StockChangedMessage);

        if (!result.Succeeded)
        {
            await catalogCache.InvalidateAsync(cancellationToken); // stock restored
        }

        LogPaymentCompleted(logger, order.OrderNumber, result.Succeeded);
    }

    private OrderPlaced ToOrderPlacedEvent(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.UserId,
            currentUser.Email ?? string.Empty,
            currentUser.FullName ?? order.ShippingAddress.FullName,
            order.TotalAmount,
            order.PaidAt!.Value,
            order.Items.Select(i => new OrderPlacedLine(i.ProductName, i.Quantity, i.UnitPrice, i.LineTotal)).ToList());

    private async Task<Order> LoadOrderWithItemsAsync(Guid orderId, CancellationToken cancellationToken) =>
        await db.Orders.Include(o => o.Items).FirstAsync(o => o.Id == orderId, cancellationToken);

    private async Task RestockAsync(Order order, CancellationToken cancellationToken)
    {
        var productIds = order.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
        foreach (var item in order.Items)
        {
            products[item.ProductId].IncreaseStock(item.Quantity);
        }
    }

    /// <summary>After a failed payment the items go back into the cart so the customer can simply retry.</summary>
    private async Task RestoreCartAsync(Order order, CancellationToken cancellationToken)
    {
        var cart = await db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == order.UserId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart(order.UserId);
            db.Carts.Add(cart);
        }

        foreach (var item in order.Items)
        {
            var room = Cart.MaxQuantityPerItem - cart.QuantityOf(item.ProductId);
            var isNewLine = cart.QuantityOf(item.ProductId) == 0;
            if (room > 0 && (!isNewLine || cart.Items.Count < Cart.MaxDistinctItems))
            {
                cart.AddItem(item.ProductId, Math.Min(room, item.Quantity));
            }
        }
    }

    private Task<Guid?> FindOrderIdByIdempotencyKeyAsync(Guid userId, string key, CancellationToken cancellationToken) =>
        db.Orders
            .Where(o => o.UserId == userId && o.IdempotencyKey == key)
            .Select(o => (Guid?)o.Id)
            .FirstOrDefaultAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Error, Message = "Payment provider failed for order {OrderNumber}")]
    private static partial void LogPaymentProviderError(ILogger logger, Exception exception, string orderNumber);

    [LoggerMessage(Level = LogLevel.Information, Message = "Payment for order {OrderNumber} completed. Succeeded: {Succeeded}")]
    private static partial void LogPaymentCompleted(ILogger logger, string orderNumber, bool succeeded);
}
