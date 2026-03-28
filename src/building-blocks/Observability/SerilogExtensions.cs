using Microsoft.Extensions.Hosting;
using Serilog;

namespace BuildingBlocks.Observability;

public static class SerilogExtensions
{
    /// <summary>
    /// Configures Serilog with structured logging and LogContext enrichment.
    /// Call on builder.Host in each service's Program.cs.
    ///
    /// Log output includes CorrelationId (pushed by CorrelationIdMiddleware)
    /// and the service name so logs are easy to filter in a multi-service setup.
    ///
    /// Configuration can be overridden via appsettings.json (Serilog section).
    /// </summary>
    public static IHostBuilder UseStructuredLogging(this IHostBuilder builder)
        => builder.UseSerilog((ctx, services, config) =>
        {
            config
                .ReadFrom.Configuration(ctx.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("ServiceName", ctx.HostingEnvironment.ApplicationName)
                .WriteTo.Console(
                    outputTemplate:
                        "[{Timestamp:HH:mm:ss} {Level:u3}] [{ServiceName}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}");
        });
}
