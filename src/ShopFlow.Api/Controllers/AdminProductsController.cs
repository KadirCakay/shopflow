using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.Common.Security;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/admin/products")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminProductsController(AdminProductService products) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<AdminProductListItemDto>>(StatusCodes.Status200OK)]
    public async Task<PagedResult<AdminProductListItemDto>> GetProductsAsync(
        [FromQuery] AdminProductQuery query,
        CancellationToken cancellationToken) =>
        await products.GetProductsAsync(query, cancellationToken);

    [HttpGet("{id:guid}", Name = "GetAdminProduct")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await products.GetByIdAsync(id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDetailDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await products.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetAdminProduct", new { id = product.Id }, product);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ProductDetailDto> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken) =>
        await products.UpdateAsync(id, request, cancellationToken);

    [HttpPatch("{id:guid}/stock")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductDetailDto> SetStockAsync(Guid id, UpdateStockRequest request, CancellationToken cancellationToken) =>
        await products.SetStockAsync(id, request, cancellationToken);

    /// <summary>Soft delete: the product is deactivated, not removed.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        await products.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }
}
