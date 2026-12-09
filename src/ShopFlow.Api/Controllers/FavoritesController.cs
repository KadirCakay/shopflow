using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Favorites;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class FavoritesController(FavoriteService favorites) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProductListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ProductListItemDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await favorites.GetAllAsync(cancellationToken);

    [HttpGet("ids")]
    [ProducesResponseType<IReadOnlyList<Guid>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<Guid>> GetIdsAsync(CancellationToken cancellationToken) =>
        await favorites.GetIdsAsync(cancellationToken);

    /// <summary>Saves a product to favorites. Idempotent: saving it again changes nothing.</summary>
    [HttpPut("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddAsync(Guid productId, CancellationToken cancellationToken)
    {
        await favorites.AddAsync(productId, cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a product from favorites. Idempotent: removing one that is not saved is not an error.</summary>
    [HttpDelete("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveAsync(Guid productId, CancellationToken cancellationToken)
    {
        await favorites.RemoveAsync(productId, cancellationToken);
        return NoContent();
    }
}
