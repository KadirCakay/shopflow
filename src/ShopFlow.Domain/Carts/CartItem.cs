using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Carts;

public sealed class CartItem : Entity
{
    internal CartItem(Guid cartId, Guid productId, int quantity)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("Product is required.");
        }

        CartId = cartId;
        ProductId = productId;
        Quantity = Guard.Positive(quantity, nameof(Quantity));
    }

    // Required by EF Core for materialization.
    private CartItem()
    {
    }

    public Guid CartId { get; private set; }

    public Guid ProductId { get; private set; }

    public int Quantity { get; private set; }

    internal void SetQuantity(int quantity) => Quantity = Guard.Positive(quantity, nameof(Quantity));
}
