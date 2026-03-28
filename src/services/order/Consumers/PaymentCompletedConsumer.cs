using BuildingBlocks.Idempotency;
using MassTransit;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using PaymentService.Contracts;

namespace OrderService.Consumers;

/// <summary>
/// Receives PaymentCompleted from Payment Service.
/// Transitions saga: PaymentPending → Completed.
/// Sets business status to Confirmed.
/// </summary>
public sealed class PaymentCompletedConsumer : IConsumer<PaymentCompleted>
{
    private readonly OrderDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IOrderTimelineRepository _timeline;
    private readonly ILogger<PaymentCompletedConsumer> _logger;

    public PaymentCompletedConsumer(
        OrderDbContext db, IIdempotencyService idempotency,
        IOrderTimelineRepository timeline,
        ILogger<PaymentCompletedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _timeline = timeline;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentCompleted> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:order:payment-completed:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate PaymentCompleted for OrderId={OrderId}", msg.OrderId);
            return;
        }

        var order = await _db.Orders.FindAsync([msg.OrderId], context.CancellationToken);
        if (order is null)
        {
            _logger.LogError("Order {OrderId} not found for PaymentCompleted", msg.OrderId);
            return;
        }

        order.TransitionTo(SagaStatus.Completed);
        order.SetBusinessStatus(OrderStatus.Confirmed);
        await _db.SaveChangesAsync(context.CancellationToken);

        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "PaymentCompleted",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = $"Payment succeeded. TransactionId={msg.TransactionId}. Order confirmed."
        }, context.CancellationToken);

        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
        _logger.LogInformation("Order {OrderId} → Completed", msg.OrderId);
    }
}
