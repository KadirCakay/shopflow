using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Models;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ProductService products) : ControllerBase
{
    /// <summary>Search, filter, sort and page active products.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResult<ProductListItemDto>> GetProductsAsync(
        [FromQuery] ProductQuery query,
        CancellationToken cancellationToken) =>
        await products.GetProductsAsync(query, cancellationToken);

    [HttpGet("{slug}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductDetailDto> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        await products.GetBySlugAsync(slug, cancellationToken);
}
