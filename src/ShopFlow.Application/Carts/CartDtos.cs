using FluentValidation;
using ShopFlow.Domain.Carts;

namespace ShopFlow.Application.Carts;

public sealed record CartItemDto(
    Guid ProductId,
    string Name,
    string Slug,
    string? ImageUrl,
    decimal UnitPrice,
    decimal? ListPrice,
    int Quantity,
    decimal LineTotal,
    int StockQuantity,
    bool IsAvailable);

/// <summary>
/// The cart with totals computed from current catalog prices. <see cref="Savings"/> is how much less the
/// customer pays than the list prices of discounted items.
/// </summary>
public sealed record CartDto(IReadOnlyList<CartItemDto> Items, int TotalQuantity, decimal Subtotal, decimal Savings, bool HasUnavailableItems)
{
    public static readonly CartDto Empty = new([], 0, 0m, 0m, false);
}

public sealed record AddCartItemRequest(Guid ProductId, int Quantity);

public sealed record UpdateCartItemRequest(int Quantity);

internal sealed class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(r => r.ProductId).NotEmpty();
        RuleFor(r => r.Quantity).InclusiveBetween(1, Cart.MaxQuantityPerItem);
    }
}

internal sealed class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator() =>
        RuleFor(r => r.Quantity).InclusiveBetween(1, Cart.MaxQuantityPerItem);
}
