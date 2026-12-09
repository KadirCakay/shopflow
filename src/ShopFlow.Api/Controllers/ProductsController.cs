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

    /// <summary>Brands of the active products matching a category and search, with product counts (for filters).</summary>
    [HttpGet("~/api/brands")]
    [ProducesResponseType<IReadOnlyList<BrandFacetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IReadOnlyList<BrandFacetDto>> GetBrandsAsync(
        [FromQuery] Guid? categoryId,
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        await products.GetBrandsAsync(categoryId, search, cancellationToken);

    [HttpGet("{slug}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductDetailDto> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        await products.GetBySlugAsync(slug, cancellationToken);
}
