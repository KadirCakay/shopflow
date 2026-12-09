using ShopFlow.Application.Auth;

namespace ShopFlow.Application.Tests.Auth;

public class AuthValidatorTests
{
    [Theory]
    [InlineData("user@test.com", "Passw0rd", "Name", true)]
    [InlineData("not-an-email", "Passw0rd", "Name", false)]
    [InlineData("user@test.com", "password1", "Name", false)] // no uppercase
    [InlineData("user@test.com", "PASSWORD1", "Name", false)] // no lowercase
    [InlineData("user@test.com", "Password", "Name", false)]  // no digit
    [InlineData("user@test.com", "Pa1", "Name", false)]       // too short
    [InlineData("user@test.com", "Passw0rd", "", false)]
    public void RegisterValidator_ValidatesInput(string email, string password, string fullName, bool expected)
    {
        new RegisterRequestValidator().Validate(new RegisterRequest(email, password, fullName)).IsValid.ShouldBe(expected);
    }

    [Fact]
    public void LoginValidator_WithEmptyPassword_IsInvalid()
    {
        new LoginRequestValidator().Validate(new LoginRequest("user@test.com", "")).IsValid.ShouldBeFalse();
    }
}
