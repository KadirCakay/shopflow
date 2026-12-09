using ShopFlow.Domain.Common;
using ShopFlow.Domain.Favorites;

namespace ShopFlow.Domain.Tests.Favorites;

public class FavoriteTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_WithValidData_CreatesFavorite()
    {
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var favorite = new Favorite(userId, productId, Now);

        favorite.UserId.ShouldBe(userId);
        favorite.ProductId.ShouldBe(productId);
        favorite.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Constructor_WithEmptyUser_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Favorite(Guid.Empty, Guid.NewGuid(), Now));
    }

    [Fact]
    public void Constructor_WithEmptyProduct_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Favorite(Guid.NewGuid(), Guid.Empty, Now));
    }
}
