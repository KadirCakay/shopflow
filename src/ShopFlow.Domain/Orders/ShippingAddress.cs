using ShopFlow.Domain.Addresses;

namespace ShopFlow.Domain.Orders;

/// <summary>
/// Value object: a copy of the delivery address taken when the order is placed. It has no identity
/// and is stored in the orders table (EF Core owned type), so later edits to the user's address book
/// never change where an existing order was shipped.
/// </summary>
public sealed record ShippingAddress(
    string FullName,
    string Phone,
    string City,
    string District,
    string Line,
    string PostalCode)
{
    public static ShippingAddress From(Address address) =>
        new(address.FullName, address.Phone, address.City, address.District, address.Line, address.PostalCode);
}
