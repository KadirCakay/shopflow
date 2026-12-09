using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Orders;

/// <summary>
/// SF-yyyyMMdd-NNNNNN. The number comes from a PostgreSQL sequence: nextval() is atomic, so two
/// parallel checkouts can never get the same number (unlike "SELECT MAX(...) + 1").
/// </summary>
internal sealed class OrderNumberGenerator(AppDbContext db) : IOrderNumberGenerator
{
    public const string SequenceName = "order_number_seq";

    public async Task<string> NextAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        var next = await db.Database
            .SqlQuery<long>($"SELECT nextval('order_number_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);

        return $"SF-{utcNow:yyyyMMdd}-{next % 1_000_000:D6}";
    }
}
