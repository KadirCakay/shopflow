using System.Globalization;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Application.Catalog;

/// <summary>
/// Cache for storefront catalog reads (category tree, product list pages, product details).
/// <para>
/// Invalidation uses a version number instead of deleting keys: every key contains the current
/// catalog version ("catalog:s2:v7:product:clean-code"). Any change to products increments the version,
/// so all old entries become unreachable at once and simply expire by their TTL. Deleting keys one by
/// one would need to know every list page and filter combination that contains the changed product.
/// </para>
/// <para>
/// The version is read <b>before</b> the database. If a product changes while a request is reading,
/// the request may store old data, but under the old version that no one reads any more.
/// </para>
/// </summary>
public sealed class CatalogCache(ICacheService cache)
{
    internal const string VersionKey = "catalog:version";

    /// <summary>
    /// Part of every key. Bump it when a cached DTO changes shape, so a deployment never reads
    /// entries written by the previous version of the code.
    /// </summary>
    private const int SchemaVersion = 2;

    /// <summary>Upper bound for staleness if an invalidation is lost (for example while Redis was down).</summary>
    public static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(5);

    public async Task<T> GetOrCreateAsync<T>(
        string name,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken)
        where T : class
    {
        var version = await cache.GetCounterAsync(VersionKey, cancellationToken);
        var key = string.Create(CultureInfo.InvariantCulture, $"catalog:s{SchemaVersion}:v{version}:{name}");

        if (await cache.GetAsync<T>(key, cancellationToken) is { } cached)
        {
            return cached;
        }

        var value = await factory(cancellationToken);
        await cache.SetAsync(key, value, TimeToLive, cancellationToken);
        return value;
    }

    /// <summary>Call after a committed change to product data (details, price, stock, active flag).</summary>
    public Task InvalidateAsync(CancellationToken cancellationToken) =>
        cache.IncrementCounterAsync(VersionKey, cancellationToken);

    internal static string ProductListName(ProductQuery query) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"products:{Normalize(query.Search)}|{query.CategoryId}|{query.MinPrice}|{query.MaxPrice}|{Brands(query.Brand)}|{query.MinRating}|{query.InStock}|{query.OnSale}|{query.Sort?.ToLowerInvariant()}|{query.Page}|{query.PageSize}");

    internal static string ProductDetailName(string slug) => $"product:{slug}";

    internal static string BrandsName(Guid? categoryId, string? search) =>
        string.Create(CultureInfo.InvariantCulture, $"brands:{categoryId}|{Normalize(search)}");

    private static string? Normalize(string? search) => search?.Trim().ToLowerInvariant();

    // Same brands in a different order are the same query.
    private static string Brands(string[]? brands) =>
        brands is null ? string.Empty : string.Join(',', brands.Select(b => b.Trim()).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));

    internal const string CategoryTreeName = "categories";
}
