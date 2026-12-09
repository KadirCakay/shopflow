namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// Strategy pattern: the order service charges cards through this interface and does not know
/// which provider is behind it (FakePaymentProvider today, a real gateway such as iyzico tomorrow).
/// </summary>
public interface IPaymentProvider
{
    string Name { get; }

    Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken);

    Task<PaymentResult> RefundAsync(string providerTransactionId, decimal amount, CancellationToken cancellationToken);
}

public sealed record PaymentRequest(Guid OrderId, string OrderNumber, decimal Amount, CardDetails Card);

/// <summary>Raw card data. It only lives in memory for the duration of the request.</summary>
public sealed record CardDetails(string Number, string HolderName, int ExpiryMonth, int ExpiryYear, string Cvv)
{
    // Records print every property in ToString(); override it so card data can never end up in a log.
    public override string ToString() => $"Card ****{(Number.Length >= 4 ? Number[^4..] : "????")}";
}

public sealed record PaymentResult(bool Succeeded, string? TransactionId, string? FailureReason)
{
    public static PaymentResult Success(string transactionId) => new(true, transactionId, null);

    public static PaymentResult Failure(string reason) => new(false, null, reason);
}
