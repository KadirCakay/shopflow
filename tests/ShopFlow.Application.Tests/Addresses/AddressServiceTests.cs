using FluentValidation;
using ShopFlow.Application.Addresses;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Addresses;

public class AddressServiceTests : IAsyncDisposable
{
    private static readonly SaveAddressRequest ValidRequest =
        new("Home", "Ada Lovelace", "+90 555 123 45 67", "Istanbul", "Kadikoy", "Moda Cd. No: 1", "34710");

    private readonly AppDbContext _db = TestDb.Create();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private AddressService ServiceFor(Guid userId) =>
        new(_db, FakeCurrentUser.For(userId), new SaveAddressRequestValidator());

    [Fact]
    public async Task CreateAsync_ThenGetAll_ReturnsOwnAddress()
    {
        var sut = ServiceFor(Guid.NewGuid());

        var created = await sut.CreateAsync(ValidRequest, CancellationToken.None);

        (await sut.GetAllAsync(CancellationToken.None)).ShouldHaveSingleItem().Id.ShouldBe(created.Id);
    }

    [Fact]
    public async Task GetAsync_OtherUsersAddress_ThrowsNotFound()
    {
        var created = await ServiceFor(Guid.NewGuid()).CreateAsync(ValidRequest, CancellationToken.None);

        await Should.ThrowAsync<NotFoundException>(() =>
            ServiceFor(Guid.NewGuid()).GetAsync(created.Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("123", "34710")]
    [InlineData("+90 555 123 45 67", "ABCDE")]
    public async Task CreateAsync_WithInvalidPhoneOrPostalCode_ThrowsValidationException(string phone, string postalCode)
    {
        await Should.ThrowAsync<ValidationException>(() =>
            ServiceFor(Guid.NewGuid()).CreateAsync(ValidRequest with { Phone = phone, PostalCode = postalCode }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAndDelete_ChangeOwnAddress()
    {
        var sut = ServiceFor(Guid.NewGuid());
        var created = await sut.CreateAsync(ValidRequest, CancellationToken.None);

        var updated = await sut.UpdateAsync(created.Id, ValidRequest with { Title = "Work" }, CancellationToken.None);
        await sut.DeleteAsync(created.Id, CancellationToken.None);

        updated.Title.ShouldBe("Work");
        (await sut.GetAllAsync(CancellationToken.None)).ShouldBeEmpty();
    }
}
