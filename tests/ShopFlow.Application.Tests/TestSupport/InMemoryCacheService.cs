using System.Text.Json;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Application.Tests.TestSupport;

/// <summary>
/// Test double for Redis. Values go through JSON like in Redis, so a test fails if a cached DTO
/// cannot be serialized and read back. TTLs are ignored.
/// </summary>
internal sealed class InMemoryCacheService : ICacheService
{
    private readonly Dictionary<string, string> _values = [];
    private readonly Dictionary<string, long> _counters = [];

    public int Hits { get; private set; }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
        where T : class
    {
        if (!_values.TryGetValue(key, out var json))
        {
            return Task.FromResult<T?>(null);
        }

        Hits++;
        return Task.FromResult(JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web));
    }

    public Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken)
        where T : class
    {
        _values[key] = JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
        return Task.CompletedTask;
    }

    public Task<long> GetCounterAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult(_counters.GetValueOrDefault(key));

    public Task IncrementCounterAsync(string key, CancellationToken cancellationToken)
    {
        _counters[key] = _counters.GetValueOrDefault(key) + 1;
        return Task.CompletedTask;
    }
}
