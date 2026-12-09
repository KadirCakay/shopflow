using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Application.Catalog;

public sealed class CategoryService(IAppDbContext db, CatalogCache cache)
{
    /// <summary>Returns the category tree (cached). Categories are few, so one query + in-memory grouping is simplest.</summary>
    public Task<IReadOnlyList<CategoryDto>> GetTreeAsync(CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(CatalogCache.CategoryTreeName, LoadTreeAsync, cancellationToken);

    private async Task<IReadOnlyList<CategoryDto>> LoadTreeAsync(CancellationToken cancellationToken)
    {
        var all = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.Slug, c.ParentId })
            .ToListAsync(cancellationToken);

        var byParent = all.ToLookup(c => c.ParentId);

        IReadOnlyList<CategoryDto> Build(Guid? parentId) =>
            byParent[parentId].Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.ParentId, Build(c.Id))).ToList();

        return Build(null);
    }

    /// <summary>The category itself plus all of its descendants (so filtering "Electronics" includes "Laptops").</summary>
    public async Task<IReadOnlyCollection<Guid>> GetSelfAndDescendantIdsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var all = await db.Categories
            .AsNoTracking()
            .Select(c => new { c.Id, c.ParentId })
            .ToListAsync(cancellationToken);

        var childrenOf = all.ToLookup(c => c.ParentId, c => c.Id);
        var result = new HashSet<Guid>();
        var pending = new Queue<Guid>([categoryId]);
        while (pending.TryDequeue(out var id))
        {
            if (result.Add(id))
            {
                foreach (var childId in childrenOf[id])
                {
                    pending.Enqueue(childId);
                }
            }
        }

        return result;
    }
}
