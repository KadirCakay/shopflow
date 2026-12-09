using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ShopFlow.Application.Common.Interfaces;
using StackExchange.Redis;

namespace ShopFlow.Infrastructure.Caching;

/// <summary>
/// Redis-backed cache. Values are stored as JSON strings with a TTL. Every Redis error is logged
/// and treated as a miss, so the API keeps working (from the database) while Redis is down.
/// </summary>
internal sealed partial class RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private IDatabase Database => redis.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var value = await Database.StringGetAsync(key);
            return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<T>(value.ToString(), JsonOptions);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            LogCacheFailure(logger, ex, "GET", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await Database.StringSetAsync(key, JsonSerializer.Serialize(value, JsonOptions), timeToLive);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            LogCacheFailure(logger, ex, "SET", key);
        }
    }

    public async Task<long> GetCounterAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var value = await Database.StringGetAsync(key);
            return value.TryParse(out long counter) ? counter : 0;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            LogCacheFailure(logger, ex, "GET", key);
            return 0;
        }
    }

    public async Task IncrementCounterAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await Database.StringIncrementAsync(key); // Redis INCR is atomic
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            LogCacheFailure(logger, ex, "INCR", key);
        }
    }

    // RedisTimeoutException derives from TimeoutException, not RedisException. A JsonException means an
    // entry written by an older version of a DTO; treating it as a miss lets the new value replace it.
    private static bool IsCacheFailure(Exception ex) => ex is RedisException or TimeoutException or JsonException;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache {Operation} failed for key {Key}; continuing without cache")]
    private static partial void LogCacheFailure(ILogger logger, Exception exception, string operation, string key);
}
