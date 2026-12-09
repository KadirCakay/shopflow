using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Favorites;

/// <summary>A product a user saved to their favorites (wish list). A user can save a product only once.</summary>
public sealed class Favorite : Entity
{
    public Favorite(Guid userId, Guid productId, DateTime utcNow)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("User is required.");
        }

        if (productId == Guid.Empty)
        {
            throw new DomainException("Product is required.");
        }

        UserId = userId;
        ProductId = productId;
        CreatedAt = Guard.Utc(utcNow, nameof(CreatedAt));
    }

    // Required by EF Core for materialization.
    private Favorite()
    {
    }

    public Guid UserId { get; private set; }

    public Guid ProductId { get; private set; }

    public DateTime CreatedAt { get; private set; }
}
