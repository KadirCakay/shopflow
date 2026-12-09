using ShopFlow.Contracts;

namespace ShopFlow.Worker.Tests;

public class OrderConfirmationEmailTests
{
    private static readonly OrderPlaced Order = new(
        Guid.NewGuid(),
        "SF-20261209-000042",
        Guid.NewGuid(),
        "ada@test.local",
        "Ada Lovelace",
        1349m,
        new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc),
        [new OrderPlacedLine("Clean Code", 1, 649m, 649m), new OrderPlacedLine("Wireless Mouse", 2, 350m, 700m)]);

    [Fact]
    public void From_AddressesTheCustomerAndNamesTheOrder()
    {
        var email = OrderConfirmationEmail.From(Order);

        email.To.ShouldBe("ada@test.local");
        email.Subject.ShouldBe("Your ShopFlow order SF-20261209-000042");
        email.Body.ShouldStartWith("Hi Ada Lovelace,");
    }

    [Fact]
    public void From_ListsEveryLineAndTheTotal()
    {
        var email = OrderConfirmationEmail.From(Order);

        email.Body.ShouldContain("1 x Clean Code");
        email.Body.ShouldContain("2 x Wireless Mouse");
        email.Body.ShouldContain("Total: 1,349.00 TRY");
    }
}
