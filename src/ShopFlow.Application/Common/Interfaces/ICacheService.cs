namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// A cache shared by all API instances (Redis in production).
/// Implementations treat cache failures as misses: a cache outage makes requests slower, never broken.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
        where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken)
        where T : class;

    /// <summary>Reads an integer counter; a missing counter is 0.</summary>
    Task<long> GetCounterAsync(string key, CancellationToken cancellationToken);

    /// <summary>Atomically adds one to a counter, even when several API instances do it at the same time.</summary>
    Task IncrementCounterAsync(string key, CancellationToken cancellationToken);
}
