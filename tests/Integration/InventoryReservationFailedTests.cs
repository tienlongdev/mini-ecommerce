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
/// Inventory reservation failed: order created → inventory reservation fails → order cancelled.
///
/// Saga state transitions:
///   (Create) → InventoryReservationPending
///   InventoryReservationPending + InventoryReservationFailed → Cancelled
///
/// Expected final states:
///   SagaStatus     = Cancelled
///   BusinessStatus = Cancelled
///
/// Invariants:
///   - PaymentRequested is NOT published (payment never starts)
///   - No compensation required (inventory was never reserved)
/// </summary>
public sealed class InventoryReservationFailedTests : IAsyncLifetime
{
    private SagaTestFixture _fixture = null!;

    public async Task InitializeAsync()
    {
        _fixture = new SagaTestFixture($"{nameof(InventoryReservationFailedTests)}-{Guid.NewGuid()}");
        await _fixture.StartAsync();
    }

    public async Task DisposeAsync() => await _fixture.DisposeAsync();

    [Fact]
    public async Task CreateOrder_InventoryReservationFailed_OrderIsCancelledWithNoPayment()
    {
        var harness = _fixture.Harness;

        // ── Arrange: create and persist an order ─────────────────────────────
        using var scope = _fixture.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<OrderSagaOrchestrator>();

        var order = Order.Create(
            customerId: Guid.NewGuid(),
            items: [(Guid.NewGuid(), "Out-Of-Stock Item", 25.00m, 999)],
            scenario: OrderService.Domain.PaymentScenario.Success);

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // ── Act: start saga ───────────────────────────────────────────────────
        await orchestrator.StartAsync(order);

        (await harness.Published.Any<InventoryReservationRequested>())
            .Should().BeTrue("orchestrator must publish InventoryReservationRequested");

        // ── Simulate Inventory Service → insufficient stock ───────────────────
        await harness.Bus.Publish(
            new InventoryReservationFailed(order.Id, "Insufficient stock for SKU-007")
            { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<InventoryReservationFailedConsumer>()
            .Consumed.Any<InventoryReservationFailed>())
            .Should().BeTrue("InventoryReservationFailedConsumer must consume the event");

        // ── Assert: order is cancelled in Postgres ────────────────────────────
        var updated = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == order.Id);

        updated.SagaStatus.Should().Be(SagaStatus.Cancelled,
            "saga must be cancelled when inventory is unavailable");
        updated.BusinessStatus.Should().Be(OrderStatus.Cancelled,
            "business status must reflect cancellation");

        // ── Assert: PaymentRequested was NOT published ────────────────────────
        (await harness.Published.Any<PaymentRequested>())
            .Should().BeFalse("payment must never be requested when inventory fails");

        // ── Assert: timeline records the failure ──────────────────────────────
        var timeline = _fixture.Timeline.Timelines[order.Id];
        timeline.Entries.Select(e => e.EventName).Should().Contain(
            new[] { "OrderCreated", "InventoryReservationFailed" },
            "timeline must record creation and the failure step");
        timeline.Entries.Select(e => e.EventName).Should().NotContain(
            "PaymentCompleted",
            "payment was never attempted");
    }
}
