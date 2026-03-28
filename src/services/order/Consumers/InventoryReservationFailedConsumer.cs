using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using MassTransit;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;

namespace OrderService.Consumers;

/// <summary>
/// Receives InventoryReservationFailed from Inventory Service.
/// Transitions saga: InventoryReservationPending → Cancelled.
/// No compensation needed — stock was never reserved.
/// </summary>
public sealed class InventoryReservationFailedConsumer : IConsumer<InventoryReservationFailed>
{
    private readonly OrderDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IOrderTimelineRepository _timeline;
    private readonly ILogger<InventoryReservationFailedConsumer> _logger;

    public InventoryReservationFailedConsumer(
        OrderDbContext db, IIdempotencyService idempotency,
        IOrderTimelineRepository timeline,
        ILogger<InventoryReservationFailedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _timeline = timeline;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InventoryReservationFailed> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:order:inventory-reservation-failed:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate InventoryReservationFailed for OrderId={OrderId}", msg.OrderId);
            return;
        }

        var order = await _db.Orders.FindAsync([msg.OrderId], context.CancellationToken);
        if (order is null)
        {
            _logger.LogError("Order {OrderId} not found for InventoryReservationFailed", msg.OrderId);
            return;
        }

        order.TransitionTo(SagaStatus.Cancelled);
        order.SetBusinessStatus(OrderStatus.Cancelled);
        await _db.SaveChangesAsync(context.CancellationToken);

        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "InventoryReservationFailed",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = $"Reservation failed: {msg.Reason}. Order cancelled."
        }, context.CancellationToken);

        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
        _logger.LogInformation("Order {OrderId} → Cancelled (reservation failed)", msg.OrderId);
    }
}
