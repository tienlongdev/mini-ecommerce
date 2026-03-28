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
/// Payment failed compensation: order created → inventory reserved → payment fails
///                               → inventory released → order cancelled.
///
/// Saga state transitions:
///   (Create)            → InventoryReservationPending
///   + InventoryReserved → PaymentPending
///   + PaymentFailed     → Compensating   (publishes InventoryReleaseRequested)
///   + InventoryReleased → Cancelled
///
/// Expected final states:
///   SagaStatus     = Cancelled
///   BusinessStatus = Cancelled
///
/// Invariants:
///   - InventoryReleaseRequested IS published (compensation must run)
///   - Order does NOT end up Confirmed
/// </summary>
public sealed class PaymentFailedCompensationTests : IAsyncLifetime
{
    private SagaTestFixture _fixture = null!;

    public async Task InitializeAsync()
    {
        _fixture = new SagaTestFixture($"{nameof(PaymentFailedCompensationTests)}-{Guid.NewGuid()}");
        await _fixture.StartAsync();
    }

    public async Task DisposeAsync() => await _fixture.DisposeAsync();

    [Fact]
    public async Task CreateOrder_PaymentFails_InventoryIsReleasedAndOrderIsCancelled()
    {
        var harness = _fixture.Harness;

        // ── Arrange: create order with PaymentScenario.Fail ──────────────────
        using var scope = _fixture.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<OrderSagaOrchestrator>();

        var order = Order.Create(
            customerId: Guid.NewGuid(),
            items: [(Guid.NewGuid(), "Widget B", 50.00m, 1)],
            scenario: OrderService.Domain.PaymentScenario.Fail);     // ← triggers compensation path

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // ── Act: start saga ───────────────────────────────────────────────────
        await orchestrator.StartAsync(order);

        (await harness.Published.Any<InventoryReservationRequested>())
            .Should().BeTrue("orchestrator must publish InventoryReservationRequested");

        // ── Step 1: simulate inventory reserved ──────────────────────────────
        await harness.Bus.Publish(new InventoryReserved(order.Id) { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<InventoryReservedConsumer>()
            .Consumed.Any<InventoryReserved>())
            .Should().BeTrue("InventoryReservedConsumer must consume InventoryReserved");

        (await harness.Published.Any<PaymentRequested>())
            .Should().BeTrue("InventoryReservedConsumer must publish PaymentRequested");

        // ── Step 2: simulate payment failure ─────────────────────────────────
        await harness.Bus.Publish(
            new PaymentFailed(order.Id, "Card declined — simulated failure")
            { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<PaymentFailedConsumer>()
            .Consumed.Any<PaymentFailed>())
            .Should().BeTrue("PaymentFailedConsumer must consume PaymentFailed");

        // ── Assert: compensation event published ──────────────────────────────
        (await harness.Published.Any<InventoryReleaseRequested>())
            .Should().BeTrue("PaymentFailedConsumer must publish InventoryReleaseRequested to compensate");

        // ── Validate intermediate saga state ──────────────────────────────────
        var compensating = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == order.Id);
        compensating.SagaStatus.Should().Be(SagaStatus.Compensating,
            "order must enter Compensating state after payment failure");

        // ── Step 3: simulate inventory released ──────────────────────────────
        await harness.Bus.Publish(new InventoryReleased(order.Id) { CorrelationId = "test-corr" });

        (await harness.GetConsumerHarness<InventoryReleasedConsumer>()
            .Consumed.Any<InventoryReleased>())
            .Should().BeTrue("InventoryReleasedConsumer must consume InventoryReleased");

        // ── Assert: final order state ─────────────────────────────────────────
        var updated = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == order.Id);

        updated.SagaStatus.Should().Be(SagaStatus.Cancelled,
            "saga must be Cancelled after successful compensation");
        updated.BusinessStatus.Should().Be(OrderStatus.Cancelled,
            "business status must reflect the final cancellation");

        updated.BusinessStatus.Should().NotBe(OrderStatus.Confirmed,
            "order must never be confirmed when payment fails");

        // ── Assert: timeline records all compensation steps ───────────────────
        var timeline = _fixture.Timeline.Timelines[order.Id];
        timeline.Entries.Select(e => e.EventName).Should().Contain(
            new[] { "OrderCreated", "InventoryReserved", "PaymentFailed", "InventoryReleased" },
            "timeline must record every saga step including compensation");
    }
}
