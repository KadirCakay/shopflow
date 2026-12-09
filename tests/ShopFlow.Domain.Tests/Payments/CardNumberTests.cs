using ShopFlow.Domain.Payments;

namespace ShopFlow.Domain.Tests.Payments;

public class CardNumberTests
{
    [Theory]
    [InlineData("4111111111111111")] // Visa test card
    [InlineData("4000000000000002")] // "insufficient funds" test card
    [InlineData("5555555555554444")] // Mastercard test card
    [InlineData("378282246310005")]  // Amex test card (15 digits)
    [InlineData("79927398713")]      // classic Luhn example is 11 digits: too short for a card
    public void IsValidLuhn_WithKnownNumbers(string number)
    {
        var expected = number.Length >= CardNumber.MinLength;

        CardNumber.IsValidLuhn(number).ShouldBe(expected);
    }

    [Theory]
    [InlineData("4111111111111112")] // last digit changed
    [InlineData("4111111111111121")] // neighbours swapped
    [InlineData("411111111111111a")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("41111111111111111111")] // 20 digits
    public void IsValidLuhn_WithInvalidNumbers_ReturnsFalse(string? number)
    {
        CardNumber.IsValidLuhn(number).ShouldBeFalse();
    }

    [Fact]
    public void Normalize_RemovesSpacesAndDashes()
    {
        CardNumber.Normalize("4111 1111-1111 1111").ShouldBe("4111111111111111");
    }

    [Fact]
    public void Last4_ReturnsLastFourDigits()
    {
        CardNumber.Last4("4111111111111234").ShouldBe("1234");
    }
}
