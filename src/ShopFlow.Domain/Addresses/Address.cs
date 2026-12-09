using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Addresses;

/// <summary>A saved shipping address of a user. Orders copy it, so editing it later never changes past orders.</summary>
public sealed class Address : Entity
{
    public const int TitleMaxLength = 50;
    public const int FullNameMaxLength = 100;
    public const int PhoneMaxLength = 20;
    public const int CityMaxLength = 50;
    public const int DistrictMaxLength = 50;
    public const int LineMaxLength = 250;
    public const int PostalCodeMaxLength = 10;

    public Address(
        Guid userId,
        string title,
        string fullName,
        string phone,
        string city,
        string district,
        string line,
        string postalCode)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("User is required.");
        }

        UserId = userId;
        Update(title, fullName, phone, city, district, line, postalCode);
    }

    // Required by EF Core for materialization.
    private Address()
    {
    }

    public Guid UserId { get; private set; }

    public string Title { get; private set; } = null!;

    public string FullName { get; private set; } = null!;

    public string Phone { get; private set; } = null!;

    public string City { get; private set; } = null!;

    public string District { get; private set; } = null!;

    public string Line { get; private set; } = null!;

    public string PostalCode { get; private set; } = null!;

    public void Update(string title, string fullName, string phone, string city, string district, string line, string postalCode)
    {
        Title = Guard.NotEmpty(title, nameof(Title), TitleMaxLength);
        FullName = Guard.NotEmpty(fullName, nameof(FullName), FullNameMaxLength);
        Phone = Guard.NotEmpty(phone, nameof(Phone), PhoneMaxLength);
        City = Guard.NotEmpty(city, nameof(City), CityMaxLength);
        District = Guard.NotEmpty(district, nameof(District), DistrictMaxLength);
        Line = Guard.NotEmpty(line, nameof(Line), LineMaxLength);
        PostalCode = Guard.NotEmpty(postalCode, nameof(PostalCode), PostalCodeMaxLength);
    }
}
