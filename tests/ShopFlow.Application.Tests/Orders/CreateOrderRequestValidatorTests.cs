using ShopFlow.Application.Orders;
using ShopFlow.Application.Tests.TestSupport;

namespace ShopFlow.Application.Tests.Orders;

public class CreateOrderRequestValidatorTests
{
    private readonly CreateOrderRequestValidator _validator = new(TestDb.Clock(new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc)));

    private static CreateOrderRequest Request(
        string number = "4111111111111111",
        int month = 12,
        int year = 2026,
        string cvv = "123") =>
        new(Guid.NewGuid(), new PaymentCardRequest(number, "ADA", month, year, cvv));

    [Fact]
    public void Validate_WithValidCard_IsValid()
    {
        _validator.Validate(Request()).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("4111111111111112")]
    [InlineData("1234")]
    [InlineData("")]
    public void Validate_WithInvalidCardNumber_IsInvalid(string number)
    {
        _validator.Validate(Request(number)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validate_WithCardThatExpiredLastMonth_IsInvalid()
    {
        _validator.Validate(Request(month: 11, year: 2026)).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData("12")]
    [InlineData("12345")]
    [InlineData("abc")]
    public void Validate_WithInvalidCvv_IsInvalid(string cvv)
    {
        _validator.Validate(Request(cvv: cvv)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void PaymentCardRequest_ToString_DoesNotRevealCardData()
    {
        var card = Request().Card;

        card.ToString().ShouldNotContain("4111");
        card.ToString().ShouldNotContain("123");
    }
}
