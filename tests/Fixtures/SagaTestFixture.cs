using BuildingBlocks.Idempotency;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderService.Consumers;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using OrderService.Saga;

namespace OrderSagaTests.Fixtures;

/// <summary>
/// Per-test fixture that wires up:
///   - EF Core InMemory database (isolated by dbName)
///   - MassTransit InMemory test harness with all 5 Order Service consumers
///   - In-memory timeline repository and no-op idempotency service
///   - OrderSagaOrchestrator bound to the test bus
///
/// Lifetime: InitializeAsync/DisposeAsync via xUnit IAsyncLifetime on test classes
/// means each test method gets a fresh fixture and a clean state.
/// </summary>
public sealed class SagaTestFixture : IAsyncDisposable
{
    private ServiceProvider _provider = null!;
    private readonly string _dbName;

    public SagaTestFixture(string dbName) => _dbName = dbName;

    /// <summary>DI container — use CreateScope() to resolve scoped services in tests.</summary>
    public IServiceProvider Provider => _provider;

    /// <summary>MassTransit test harness — use for publish assertions and consumer harnesses.</summary>
    public ITestHarness Harness => _provider.GetRequiredService<ITestHarness>();

    /// <summary>In-memory timeline store — use for timeline assertions.</summary>
    public InMemoryOrderTimelineRepository Timeline =>
        (InMemoryOrderTimelineRepository)_provider.GetRequiredService<IOrderTimelineRepository>();

    public async Task StartAsync()
    {
        var services = new ServiceCollection();

        // Logging (warning level to keep test output clean)
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));

        // EF Core — each test gets its own isolated in-memory database
        services.AddDbContext<OrderDbContext>(opts =>
            opts.UseInMemoryDatabase(_dbName));

        // Test doubles
        services.AddSingleton<IIdempotencyService, NoOpIdempotencyService>();
        services.AddSingleton<IOrderTimelineRepository, InMemoryOrderTimelineRepository>();

        // Saga orchestrator (scoped — uses IPublishEndpoint from MassTransit test harness)
        services.AddScoped<OrderSagaOrchestrator>();

        // MassTransit InMemory test harness with all Order Service consumers
        services.AddMassTransitTestHarness(x =>
        {
            x.AddConsumer<InventoryReservedConsumer>();
            x.AddConsumer<InventoryReservationFailedConsumer>();
            x.AddConsumer<PaymentCompletedConsumer>();
            x.AddConsumer<PaymentFailedConsumer>();
            x.AddConsumer<InventoryReleasedConsumer>();
        });

        _provider = services.BuildServiceProvider();

        // Start the in-memory MassTransit bus before tests run
        await Harness.Start();
    }

    public async ValueTask DisposeAsync()
    {
        await Harness.Stop();
        await _provider.DisposeAsync();
    }
}
