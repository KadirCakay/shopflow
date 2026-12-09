using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Catalog;

namespace ShopFlow.Application.Carts;

/// <summary>Cart use cases. Every method works on the signed-in user's own cart only.</summary>
public sealed class CartService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IValidator<AddCartItemRequest> addValidator,
    IValidator<UpdateCartItemRequest> updateValidator)
{
    public async Task<CartDto> GetCartAsync(CancellationToken cancellationToken)
    {
        var cart = await FindCartAsync(asNoTracking: true, cancellationToken);
        return cart is null ? CartDto.Empty : await ToDtoAsync(cart, cancellationToken);
    }

    public async Task<CartDto> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken)
    {
        await addValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await FindAvailableProductAsync(request.ProductId, cancellationToken);
        var cart = await FindCartAsync(asNoTracking: false, cancellationToken);
        if (cart is null)
        {
            cart = new Cart(currentUser.RequiredUserId);
            db.Carts.Add(cart);
        }

        EnsureStock(product, cart.QuantityOf(product.Id) + request.Quantity);
        cart.AddItem(product.Id, request.Quantity);
        await db.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(cart, cancellationToken);
    }

    public async Task<CartDto> UpdateItemAsync(Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var cart = await FindCartAsync(asNoTracking: false, cancellationToken);
        if (cart is null || cart.QuantityOf(productId) == 0)
        {
            throw new NotFoundException("Cart item", productId);
        }

        var product = await FindAvailableProductAsync(productId, cancellationToken);
        EnsureStock(product, request.Quantity);
        cart.UpdateQuantity(productId, request.Quantity);
        await db.SaveChangesAsync(cancellationToken);

        return await ToDtoAsync(cart, cancellationToken);
    }

    public async Task RemoveItemAsync(Guid productId, CancellationToken cancellationToken)
    {
        var cart = await FindCartAsync(asNoTracking: false, cancellationToken);
        if (cart is null || !cart.RemoveItem(productId))
        {
            throw new NotFoundException("Cart item", productId);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ClearAsync(CancellationToken cancellationToken)
    {
        var cart = await FindCartAsync(asNoTracking: false, cancellationToken);
        if (cart is null || cart.IsEmpty)
        {
            return;
        }

        cart.Clear();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Cart?> FindCartAsync(bool asNoTracking, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        var carts = asNoTracking ? db.Carts.AsNoTracking() : db.Carts;
        return await carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
    }

    private async Task<Product> FindAvailableProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            ?? throw new NotFoundException("Product", productId);

        return product.IsActive
            ? product
            : throw new ConflictException($"'{product.Name}' is no longer available.");
    }

    private static void EnsureStock(Product product, int requestedQuantity)
    {
        if (requestedQuantity > product.StockQuantity)
        {
            throw new ConflictException(
                $"Only {product.StockQuantity} unit(s) of '{product.Name}' are in stock.");
        }
    }

    private async Task<CartDto> ToDtoAsync(Cart cart, CancellationToken cancellationToken)
    {
        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var items = cart.Items
            .Where(i => products.ContainsKey(i.ProductId))
            .Select(i =>
            {
                var p = products[i.ProductId];
                var available = p.IsActive && p.StockQuantity >= i.Quantity;
                return new CartItemDto(
                    p.Id, p.Name, p.Slug, p.ImageUrl, p.Price, p.ListPrice, i.Quantity, p.Price * i.Quantity, p.StockQuantity, available);
            })
            .OrderBy(i => i.Name, StringComparer.Ordinal)
            .ToList();

        return new CartDto(
            items,
            items.Sum(i => i.Quantity),
            items.Sum(i => i.LineTotal),
            items.Sum(i => i.ListPrice is { } listPrice ? (listPrice - i.UnitPrice) * i.Quantity : 0m),
            items.Any(i => !i.IsAvailable));
    }
}
