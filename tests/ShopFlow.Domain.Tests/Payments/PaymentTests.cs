using ShopFlow.Domain.Common;
using ShopFlow.Domain.Payments;

namespace ShopFlow.Domain.Tests.Payments;

public class PaymentTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Payment Start() => Payment.Start(Guid.NewGuid(), 100m, "FakePay", "1111", Now);

    [Fact]
    public void Start_CreatesPendingPayment()
    {
        Start().Status.ShouldBe(PaymentStatus.Pending);
    }

    [Theory]
    [InlineData("4111111111111111")]
    [InlineData("12a4")]
    [InlineData("123")]
    public void Start_WithAnythingButLastFourDigits_ThrowsDomainException(string cardLast4)
    {
        Should.Throw<DomainException>(() => Payment.Start(Guid.NewGuid(), 100m, "FakePay", cardLast4, Now));
    }

    [Fact]
    public void MarkSucceeded_ThenRefund_Works()
    {
        var payment = Start();

        payment.MarkSucceeded("tx_1");
        payment.MarkRefunded();

        payment.Status.ShouldBe(PaymentStatus.Refunded);
        payment.ProviderTransactionId.ShouldBe("tx_1");
    }

    [Fact]
    public void MarkRefunded_WhenNotSucceeded_ThrowsDomainException()
    {
        var payment = Start();
        payment.MarkFailed("Insufficient funds.");

        Should.Throw<DomainException>(payment.MarkRefunded);
        payment.FailureReason.ShouldBe("Insufficient funds.");
    }
}
