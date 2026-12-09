using ShopFlow.Domain.Addresses;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Addresses;

public class AddressTests
{
    [Fact]
    public void Constructor_TrimsValues()
    {
        var address = new Address(Guid.NewGuid(), " Home ", "Ada", "05551234567", "Istanbul", "Kadikoy", "Street 1", "34710");

        address.Title.ShouldBe("Home");
    }

    [Fact]
    public void Constructor_WithMissingCity_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            new Address(Guid.NewGuid(), "Home", "Ada", "05551234567", "", "Kadikoy", "Street 1", "34710"));
    }
}
