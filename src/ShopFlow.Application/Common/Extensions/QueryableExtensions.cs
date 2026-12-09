using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Models;

namespace ShopFlow.Application.Common.Extensions;

public static class QueryableExtensions
{
    /// <summary>Runs a COUNT query and a page query (OFFSET/LIMIT) against the same filtered source.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> source,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await source.CountAsync(cancellationToken);
        var items = await source
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }
}
