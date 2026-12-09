using FluentValidation;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Application.Orders;

internal sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.AddressId).NotEmpty();
        RuleFor(r => r.Card).NotNull().SetValidator(new PaymentCardRequestValidator(timeProvider));
    }
}

internal sealed class PaymentCardRequestValidator : AbstractValidator<PaymentCardRequest>
{
    public PaymentCardRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.CardNumber)
            .NotEmpty()
            .Must(number => CardNumber.IsValidLuhn(CardNumber.Normalize(number)))
            .WithMessage("Card number is invalid.");
        RuleFor(c => c.CardHolderName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.ExpiryMonth).InclusiveBetween(1, 12);
        RuleFor(c => c.ExpiryYear).InclusiveBetween(2000, 2100);
        RuleFor(c => c)
            .Must(c => !IsExpired(c, timeProvider.GetUtcNow().UtcDateTime))
            .When(c => c.ExpiryMonth is >= 1 and <= 12 && c.ExpiryYear is >= 2000 and <= 2100)
            .WithName("Expiry")
            .WithMessage("Card has expired.");
        RuleFor(c => c.Cvv).NotEmpty().Matches("^[0-9]{3,4}$").WithMessage("CVV must be 3 or 4 digits.");
    }

    // A card is valid through the last day of its expiry month.
    private static bool IsExpired(PaymentCardRequest card, DateTime utcNow) =>
        new DateTime(card.ExpiryYear, card.ExpiryMonth, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1) <= utcNow;
}

internal sealed class OrderListQueryValidator : AbstractValidator<OrderListQuery>
{
    public OrderListQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
        RuleFor(q => q.Status).IsInEnum();
    }
}

/// <summary>Rules for the Idempotency-Key header (a client-generated id, typically a UUID).</summary>
public static class IdempotencyKey
{
    public const string HeaderName = "Idempotency-Key";

    public static string? Validate(string? key) =>
        string.IsNullOrWhiteSpace(key) ? $"The {HeaderName} header is required."
        : key.Length > Order.IdempotencyKeyMaxLength ? $"The {HeaderName} header must be at most {Order.IdempotencyKeyMaxLength} characters."
        : !key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? $"The {HeaderName} header may contain only letters, digits, '-' and '_'."
        : null;
}
