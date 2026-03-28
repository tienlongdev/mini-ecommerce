using BuildingBlocks.Idempotency;
using BuildingBlocks.Observability;
using BuildingBlocks.Redis;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace BuildingBlocks.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers IConnectionMultiplexer (singleton) and IIdempotencyService (scoped)
    /// backed by Redis. Call once per service in Program.cs.
    /// </summary>
    public static IServiceCollection AddRedisIdempotency(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton<IConnectionMultiplexer>(
            _ => ConnectionMultiplexer.Connect(connectionString));

        services.AddScoped<IIdempotencyService, RedisIdempotencyService>();

        return services;
    }
}

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds the CorrelationId middleware to the pipeline.
    /// Must be called early — before routing, logging enrichment, etc.
    /// </summary>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();
}
