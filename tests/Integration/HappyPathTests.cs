using FluentAssertions;
using InventoryService.Contracts;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Consumers;
using OrderService.Domain;
using OrderService.Persistence;
using OrderService.Saga;
using OrderSagaTests.Fixtures;
using PaymentService.Contracts;

namespace OrderSagaTests.Integration;

/// <summary>
/// Happy path: order created → inventory reserved → payment completed → order confirmed.
///
/// Saga state transitions:
///   (Create) → InventoryReservationPending
///   InventoryReservationPending + InventoryReserved  → PaymentPending
///   PaymentPending + PaymentCompleted                → Completed
///
/// Expected final states:
///   SagaStatus     = Completed
///   BusinessStatus = Confirmed
/// </summary>
public sealed class HappyPathTests : IAsyncLifetime
{
    private SagaTestFixture _fixture = null!;

    public async Task InitializeAsync()
    {
        _fixture = new SagaTestFixture($"{nameof(HappyPathTests)}-{Guid.NewGuid()}");
        await _fixture.StartAsync();
    }

    public async Task DisposeAsync() => await _fixture.DisposeAsync();

    [Fact]
    public async Task CreateOrder_InventoryReserved_PaymentCompleted_OrderIsConfirmedAndCompleted()
    {
        var harness = _fixture.Harness;

        // ── Arrange: create and persist an order ─────────────────────────────
        using var scope = _fixture.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<OrderSagaOrchestrator>();

        var order = Order.Create(
            customerId: Guid.NewGuid(),
            items: [(Guid.NewGuid(), "Widget A", 10.00m, 2)],
            scenario: OrderService.Domain.PaymentScenario.Success);

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // ── Act: start the saga — publishes InventoryReservationRequested ─────
        await orchestrator.StartAsync(order);

        // ── Assert step 1: InventoryReservationRequested was published ────────
        (await harness.Published.Any<InventoryReservationRequested>())
            .Should().BeTrue("orchestrator must publish InventoryReservationRequested");

        // ── Simulate Inventory Service → order reserved ───────────────────────
        await harness.Bus.Publish(new InventoryReserved(order.Id) { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<InventoryReservedConsumer>()
            .Consumed.Any<InventoryReserved>())
            .Should().BeTrue("InventoryReservedConsumer must consume the event");

        // ── Assert step 2: PaymentRequested was published ─────────────────────
        (await harness.Published.Any<PaymentRequested>())
            .Should().BeTrue("InventoryReservedConsumer must publish PaymentRequested");

        // ── Simulate Payment Service → payment completed ──────────────────────
        var transactionId = Guid.NewGuid();
        await harness.Bus.Publish(
            new PaymentCompleted(order.Id, transactionId) { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<PaymentCompletedConsumer>()
            .Consumed.Any<PaymentCompleted>())
            .Should().BeTrue("PaymentCompletedConsumer must consume the event");

        // ── Assert: final order state in Postgres ─────────────────────────────
        var updated = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == order.Id);

        updated.BusinessStatus.Should().Be(OrderStatus.Confirmed,
            "payment succeeded so order must be confirmed");
        updated.SagaStatus.Should().Be(SagaStatus.Completed,
            "saga must reach terminal Completed state");

        // ── Assert: MongoDB timeline has all three expected entries ───────────
        var timeline = _fixture.Timeline.Timelines[order.Id];
        timeline.Entries.Select(e => e.EventName).Should().Contain(
            new[] { "OrderCreated", "InventoryReserved", "PaymentCompleted" },
            "timeline must record each saga step");
    }
}
