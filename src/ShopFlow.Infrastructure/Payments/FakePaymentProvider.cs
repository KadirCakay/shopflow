using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Infrastructure.Payments;

/// <summary>
/// Simulated payment gateway for development and demos.
/// <list type="bullet">
/// <item>4000 0000 0000 0002 → declined with "Insufficient funds".</item>
/// <item>Any other number that passes the Luhn check (e.g. 4111 1111 1111 1111) → approved.</item>
/// </list>
/// It never logs or stores the card number.
/// </summary>
internal sealed class FakePaymentProvider : IPaymentProvider
{
    public const string SuccessCard = "4111111111111111";
    public const string InsufficientFundsCard = "4000000000000002";

    public string Name => "FakePay";

    public Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var number = CardNumber.Normalize(request.Card.Number);
        var result = number switch
        {
            _ when !CardNumber.IsValidLuhn(number) => PaymentResult.Failure("Invalid card number."),
            InsufficientFundsCard => PaymentResult.Failure("Insufficient funds."),
            _ => PaymentResult.Success($"fake_{Guid.NewGuid():N}"),
        };

        return Task.FromResult(result);
    }

    public Task<PaymentResult> RefundAsync(string providerTransactionId, decimal amount, CancellationToken cancellationToken) =>
        Task.FromResult(PaymentResult.Success($"fake_refund_{Guid.NewGuid():N}"));
}
