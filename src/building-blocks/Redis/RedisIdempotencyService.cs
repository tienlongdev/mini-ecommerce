using BuildingBlocks.Idempotency;
using StackExchange.Redis;

namespace BuildingBlocks.Redis;

/// <summary>
/// Redis-backed implementation of <see cref="IIdempotencyService"/>.
/// Uses a simple SET with EX to record processed keys.
/// Thread-safe: IDatabase is obtained per call from the shared multiplexer.
/// </summary>
public sealed class RedisIdempotencyService : IIdempotencyService
{
    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromHours(24);

    private readonly IConnectionMultiplexer _redis;

    public RedisIdempotencyService(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<bool> HasBeenProcessedAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        return await db.KeyExistsAsync(key);
    }

    public async Task MarkAsProcessedAsync(
        string key,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var ttl = expiry ?? DefaultExpiry;
        await db.StringSetAsync(key, "1", ttl);
    }
}
