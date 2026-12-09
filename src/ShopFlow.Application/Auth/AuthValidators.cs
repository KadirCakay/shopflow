using FluentValidation;

namespace ShopFlow.Application.Auth;

public static class AuthConstraints
{
    public const int PasswordMinLength = 8;
    public const int FullNameMaxLength = 100;
    public const int EmailMaxLength = 256;
}

internal sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress().MaximumLength(AuthConstraints.EmailMaxLength);
        RuleFor(r => r.FullName).NotEmpty().MaximumLength(AuthConstraints.FullNameMaxLength);
        RuleFor(r => r.Password)
            .NotEmpty()
            .MinimumLength(AuthConstraints.PasswordMinLength)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
    }
}

internal sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
        RuleFor(r => r.Password).NotEmpty();
    }
}

internal sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() => RuleFor(r => r.RefreshToken).NotEmpty();
}
