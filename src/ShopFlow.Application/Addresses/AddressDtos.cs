using FluentValidation;
using ShopFlow.Domain.Addresses;

namespace ShopFlow.Application.Addresses;

public sealed record AddressDto(
    Guid Id,
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string Line,
    string PostalCode);

public sealed record SaveAddressRequest(
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string Line,
    string PostalCode);

internal sealed class SaveAddressRequestValidator : AbstractValidator<SaveAddressRequest>
{
    public SaveAddressRequestValidator()
    {
        RuleFor(r => r.Title).NotEmpty().MaximumLength(Address.TitleMaxLength);
        RuleFor(r => r.FullName).NotEmpty().MaximumLength(Address.FullNameMaxLength);
        RuleFor(r => r.Phone)
            .NotEmpty()
            .MaximumLength(Address.PhoneMaxLength)
            .Matches(@"^\+?[0-9 ()\-]{10,20}$").WithMessage("Phone must contain 10-20 digits, spaces, dashes or parentheses.");
        RuleFor(r => r.City).NotEmpty().MaximumLength(Address.CityMaxLength);
        RuleFor(r => r.District).NotEmpty().MaximumLength(Address.DistrictMaxLength);
        RuleFor(r => r.Line).NotEmpty().MaximumLength(Address.LineMaxLength);
        RuleFor(r => r.PostalCode)
            .NotEmpty()
            .Matches("^[0-9]{5}$").WithMessage("Postal code must be 5 digits.");
    }
}

internal static class AddressMappings
{
    public static AddressDto ToDto(this Address a) =>
        new(a.Id, a.Title, a.FullName, a.Phone, a.City, a.District, a.Line, a.PostalCode);
}
