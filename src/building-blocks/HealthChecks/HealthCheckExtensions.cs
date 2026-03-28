using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace BuildingBlocks.HealthChecks;

/// <summary>
/// Extension helpers for registering infrastructure health checks.
/// Each service calls only the checks relevant to its dependencies.
/// </summary>
public static class HealthCheckExtensions
{
    /// <summary>
    /// Adds a Redis health check that PINGs the already-registered
    /// IConnectionMultiplexer. Requires AddRedisIdempotency() to have been
    /// called first so IConnectionMultiplexer is in the DI container.
    /// </summary>
    public static IHealthChecksBuilder AddRedisHealthCheck(
        this IHealthChecksBuilder builder,
        string name = "redis")
        => builder.AddCheck<RedisHealthCheck>(name);
}

/// <summary>
/// IHealthCheck implementation for Redis.
/// Resolves IConnectionMultiplexer from DI and issues a PING.
/// </summary>
internal sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _redis;

    public RedisHealthCheck(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            await db.PingAsync();
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(ex.Message);
        }
    }
}
