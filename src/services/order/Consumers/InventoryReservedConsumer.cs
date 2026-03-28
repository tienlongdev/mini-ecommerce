using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using PaymentService.Contracts;

namespace OrderService.Consumers;

/// <summary>
/// Receives InventoryReserved from Inventory Service.
/// Transitions saga: InventoryReservationPending → PaymentPending.
/// Publishes PaymentRequested to Payment Service.
/// Writes timeline entry.
/// </summary>
public sealed class InventoryReservedConsumer : IConsumer<InventoryReserved>
{
    private readonly OrderDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IPublishEndpoint _bus;
    private readonly IOrderTimelineRepository _timeline;
    private readonly ILogger<InventoryReservedConsumer> _logger;

    public InventoryReservedConsumer(
        OrderDbContext db, IIdempotencyService idempotency,
        IPublishEndpoint bus, IOrderTimelineRepository timeline,
        ILogger<InventoryReservedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _bus = bus;
        _timeline = timeline;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InventoryReserved> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:order:inventory-reserved:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate InventoryReserved for OrderId={OrderId}", msg.OrderId);
            return;
        }

        var order = await _db.Orders.FindAsync([msg.OrderId], context.CancellationToken);
        if (order is null)
        {
            _logger.LogError("Order {OrderId} not found for InventoryReserved", msg.OrderId);
            return;
        }

        if (!order.TransitionTo(SagaStatus.PaymentPending))
        {
            _logger.LogWarning("Cannot transition {OrderId} via InventoryReserved (current: {Status})",
                msg.OrderId, order.SagaStatus);
            await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
            return;
        }

        await _db.SaveChangesAsync(context.CancellationToken);

        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "InventoryReserved",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = "Inventory reserved. Publishing payment request."
        }, context.CancellationToken);

        await _bus.Publish(new PaymentRequested(
            order.Id,
            order.TotalAmount,
            (PaymentService.Contracts.PaymentScenario)(int)order.PaymentScenario
        )
        { CorrelationId = msg.CorrelationId }, context.CancellationToken);

        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
        _logger.LogInformation("Order {OrderId} → PaymentPending", msg.OrderId);
    }
}
