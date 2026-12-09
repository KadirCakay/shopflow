using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Catalog;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(CategoryService categories) : ControllerBase
{
    /// <summary>Category tree (top-level categories with their children).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CategoryDto>> GetTreeAsync(CancellationToken cancellationToken) =>
        await categories.GetTreeAsync(cancellationToken);
}
