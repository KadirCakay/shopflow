using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Carts;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class CartController(CartService cart) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<CartDto> GetAsync(CancellationToken cancellationToken) =>
        await cart.GetCartAsync(cancellationToken);

    /// <summary>Adds a product; if it is already in the cart its quantity is increased. Returns the updated cart.</summary>
    [HttpPost("items")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<CartDto> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken) =>
        await cart.AddItemAsync(request, cancellationToken);

    [HttpPut("items/{productId:guid}")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<CartDto> UpdateItemAsync(Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken) =>
        await cart.UpdateItemAsync(productId, request, cancellationToken);

    [HttpDelete("items/{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItemAsync(Guid productId, CancellationToken cancellationToken)
    {
        await cart.RemoveItemAsync(productId, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearAsync(CancellationToken cancellationToken)
    {
        await cart.ClearAsync(cancellationToken);
        return NoContent();
    }
}
