using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using MassTransit;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using PaymentService.Contracts;

namespace OrderService.Consumers;

/// <summary>
/// Receives PaymentFailed from Payment Service.
/// Transitions saga: PaymentPending → Compensating.
/// Publishes InventoryReleaseRequested to begin compensation.
/// </summary>
public sealed class PaymentFailedConsumer : IConsumer<PaymentFailed>
{
    private readonly OrderDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IPublishEndpoint _bus;
    private readonly IOrderTimelineRepository _timeline;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        OrderDbContext db, IIdempotencyService idempotency,
        IPublishEndpoint bus, IOrderTimelineRepository timeline,
        ILogger<PaymentFailedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _bus = bus;
        _timeline = timeline;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailed> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:order:payment-failed:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate PaymentFailed for OrderId={OrderId}", msg.OrderId);
            return;
        }

        var order = await _db.Orders.FindAsync([msg.OrderId], context.CancellationToken);
        if (order is null)
        {
            _logger.LogError("Order {OrderId} not found for PaymentFailed", msg.OrderId);
            return;
        }

        order.TransitionTo(SagaStatus.Compensating);
        await _db.SaveChangesAsync(context.CancellationToken);

        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "PaymentFailed",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = $"Payment failed: {msg.Reason}. Starting compensation (releasing inventory)."
        }, context.CancellationToken);

        await _bus.Publish(
            new InventoryReleaseRequested(msg.OrderId) { CorrelationId = msg.CorrelationId },
            context.CancellationToken);

        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
        _logger.LogInformation("Order {OrderId} → Compensating", msg.OrderId);
    }
}
