using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Payments;

/// <summary>
/// A payment attempt for an order. The card number is never stored: only its last four digits.
/// </summary>
public sealed class Payment : Entity
{
    public const int ProviderMaxLength = 50;
    public const int TransactionIdMaxLength = 100;
    public const int FailureReasonMaxLength = 200;

    // Required by EF Core for materialization.
    private Payment()
    {
    }

    public Guid OrderId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string Provider { get; private set; } = null!;

    public string? ProviderTransactionId { get; private set; }

    public string? FailureReason { get; private set; }

    public string CardLast4 { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public static Payment Start(Guid orderId, decimal amount, string provider, string cardLast4, DateTime utcNow)
    {
        if (cardLast4 is not { Length: 4 } || !cardLast4.All(char.IsAsciiDigit))
        {
            throw new DomainException("Only the last four digits of the card may be stored.");
        }

        return new Payment
        {
            OrderId = orderId,
            Amount = Guard.NotNegative(amount, nameof(Amount)),
            Provider = Guard.NotEmpty(provider, nameof(Provider), ProviderMaxLength),
            CardLast4 = cardLast4,
            Status = PaymentStatus.Pending,
            CreatedAt = Guard.Utc(utcNow, nameof(CreatedAt)),
        };
    }

    public void MarkSucceeded(string providerTransactionId)
    {
        EnsureStatus(PaymentStatus.Pending);
        ProviderTransactionId = Guard.NotEmpty(providerTransactionId, nameof(ProviderTransactionId), TransactionIdMaxLength);
        Status = PaymentStatus.Succeeded;
    }

    public void MarkFailed(string reason)
    {
        EnsureStatus(PaymentStatus.Pending);
        FailureReason = Guard.NotEmpty(reason, nameof(FailureReason), FailureReasonMaxLength);
        Status = PaymentStatus.Failed;
    }

    public void MarkRefunded()
    {
        EnsureStatus(PaymentStatus.Succeeded);
        Status = PaymentStatus.Refunded;
    }

    private void EnsureStatus(PaymentStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException($"Payment is {Status}; expected {expected}.");
        }
    }
}
