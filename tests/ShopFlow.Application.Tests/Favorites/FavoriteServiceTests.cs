using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Favorites;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Favorites;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Favorites;

public class FavoriteServiceTests : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly AppDbContext _db = TestDb.Create();
    private Category _category = null!;
    private Product _mouse = null!;
    private Product _keyboard = null!;
    private FavoriteService _sut = null!;

    public async ValueTask InitializeAsync()
    {
        _category = await _db.AddCategoryAsync("Electronics");
        _mouse = await _db.AddProductAsync(_category, "Wireless Mouse");
        _keyboard = await _db.AddProductAsync(_category, "Keyboard");
        _sut = new FavoriteService(_db, FakeCurrentUser.For(_userId), TestDb.Clock());
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task AddAsync_TwiceForSameProduct_SavesItOnce()
    {
        await _sut.AddAsync(_mouse.Id, CancellationToken.None);
        await _sut.AddAsync(_mouse.Id, CancellationToken.None);

        (await _sut.GetIdsAsync(CancellationToken.None)).ShouldBe([_mouse.Id]);
    }

    [Fact]
    public async Task AddAsync_ForInactiveProduct_ThrowsNotFound()
    {
        var hidden = await _db.AddProductAsync(_category, "Hidden", active: false);

        await Should.ThrowAsync<NotFoundException>(() => _sut.AddAsync(hidden.Id, CancellationToken.None));
    }

    [Fact]
    public async Task AddAsync_WhenLimitReached_ThrowsConflict()
    {
        for (var i = 0; i < FavoriteService.MaxFavorites; i++)
        {
            _db.Favorites.Add(new Favorite(_userId, Guid.NewGuid(), TestDb.Now));
        }

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await Should.ThrowAsync<ConflictException>(() => _sut.AddAsync(_mouse.Id, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveAsync_WhenNotSaved_DoesNothing()
    {
        await _sut.RemoveAsync(_mouse.Id, CancellationToken.None);

        (await _sut.GetIdsAsync(CancellationToken.None)).ShouldBeEmpty();
    }

    [Fact]
    public async Task RemoveAsync_RemovesOnlyThatProduct()
    {
        await _sut.AddAsync(_mouse.Id, CancellationToken.None);
        await _sut.AddAsync(_keyboard.Id, CancellationToken.None);

        await _sut.RemoveAsync(_mouse.Id, CancellationToken.None);

        (await _sut.GetIdsAsync(CancellationToken.None)).ShouldBe([_keyboard.Id]);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyOwnActiveFavorites()
    {
        await _sut.AddAsync(_mouse.Id, CancellationToken.None);
        await _sut.AddAsync(_keyboard.Id, CancellationToken.None);
        _db.Favorites.Add(new Favorite(Guid.NewGuid(), _mouse.Id, TestDb.Now)); // someone else's
        _keyboard.Deactivate();
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var favorites = await _sut.GetAllAsync(CancellationToken.None);

        favorites.ShouldHaveSingleItem().Id.ShouldBe(_mouse.Id);
    }
}
