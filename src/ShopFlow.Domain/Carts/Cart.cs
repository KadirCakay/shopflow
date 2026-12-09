using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Carts;

/// <summary>
/// A user's shopping cart (one per user). The cart is the aggregate root: items are only
/// changed through the cart, so rules such as "one line per product" always hold.
/// Prices are not stored here; they are read live from the catalog.
/// </summary>
public sealed class Cart : Entity, IHasTimestamps
{
    public const int MaxQuantityPerItem = 100;
    public const int MaxDistinctItems = 50;

    private readonly List<CartItem> _items = [];

    public Cart(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("User is required.");
        }

        UserId = userId;
    }

    // Required by EF Core for materialization.
    private Cart()
    {
    }

    public Guid UserId { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items;

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public bool IsEmpty => _items.Count == 0;

    public int QuantityOf(Guid productId) => Find(productId)?.Quantity ?? 0;

    /// <summary>Adds a product. Adding a product that is already in the cart increases its quantity.</summary>
    public CartItem AddItem(Guid productId, int quantity)
    {
        Guard.Positive(quantity, "Quantity");

        var existing = Find(productId);
        if (existing is not null)
        {
            existing.SetQuantity(EnsureWithinLimit(existing.Quantity + quantity));
            return existing;
        }

        if (_items.Count >= MaxDistinctItems)
        {
            throw new DomainException($"A cart can contain at most {MaxDistinctItems} different products.");
        }

        var item = new CartItem(Id, productId, EnsureWithinLimit(quantity));
        _items.Add(item);
        return item;
    }

    public void UpdateQuantity(Guid productId, int quantity)
    {
        Guard.Positive(quantity, "Quantity");
        var item = Find(productId) ?? throw new DomainException("The product is not in the cart.");
        item.SetQuantity(EnsureWithinLimit(quantity));
    }

    public bool RemoveItem(Guid productId)
    {
        var item = Find(productId);
        return item is not null && _items.Remove(item);
    }

    public void Clear() => _items.Clear();

    private CartItem? Find(Guid productId) => _items.Find(i => i.ProductId == productId);

    private static int EnsureWithinLimit(int quantity) =>
        quantity > MaxQuantityPerItem
            ? throw new DomainException($"At most {MaxQuantityPerItem} units of a product can be added to the cart.")
            : quantity;
}
