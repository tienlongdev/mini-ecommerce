using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using MassTransit;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;

namespace OrderService.Consumers;

/// <summary>
/// Receives InventoryReleased from Inventory Service after compensation.
/// Transitions saga: Compensating → Cancelled.
/// Sets business status to Cancelled.
/// </summary>
public sealed class InventoryReleasedConsumer : IConsumer<InventoryReleased>
{
    private readonly OrderDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IOrderTimelineRepository _timeline;
    private readonly ILogger<InventoryReleasedConsumer> _logger;

    public InventoryReleasedConsumer(
        OrderDbContext db, IIdempotencyService idempotency,
        IOrderTimelineRepository timeline,
        ILogger<InventoryReleasedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _timeline = timeline;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InventoryReleased> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:order:inventory-released:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate InventoryReleased for OrderId={OrderId}", msg.OrderId);
            return;
        }

        var order = await _db.Orders.FindAsync([msg.OrderId], context.CancellationToken);
        if (order is null)
        {
            _logger.LogError("Order {OrderId} not found for InventoryReleased", msg.OrderId);
            return;
        }

        order.TransitionTo(SagaStatus.Cancelled);
        order.SetBusinessStatus(OrderStatus.Cancelled);
        await _db.SaveChangesAsync(context.CancellationToken);

        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "InventoryReleased",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = "Inventory released. Saga cancelled."
        }, context.CancellationToken);

        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
        _logger.LogInformation("Order {OrderId} → Cancelled (compensation complete)", msg.OrderId);
    }
}
