using BuildingBlocks.Idempotency;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using PaymentService.Contracts;
using PaymentService.Domain;
using PaymentService.Persistence;

namespace PaymentService.Consumers;

/// <summary>
/// Handles PaymentRequested from Order Service.
///
/// Idempotency: if a non-Pending transaction already exists for the OrderId,
/// the result event is republished without creating a duplicate transaction.
///
/// Scenario.Success  → marks Completed → publishes PaymentCompleted
/// Scenario.Fail     → marks Failed    → publishes PaymentFailed
/// </summary>
public sealed class PaymentRequestedConsumer : IConsumer<PaymentRequested>
{
    private readonly PaymentDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly ILogger<PaymentRequestedConsumer> _logger;

    public PaymentRequestedConsumer(
        PaymentDbContext db,
        IIdempotencyService idempotency,
        ILogger<PaymentRequestedConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentRequested> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:payment:requested:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate PaymentRequested for OrderId={OrderId} – skipped", msg.OrderId);
            return;
        }

        _logger.LogInformation("Processing payment for OrderId={OrderId}, Scenario={Scenario}",
            msg.OrderId, msg.Scenario);

        // Check whether a completed/failed transaction already exists (retry after partial commit)
        var existing = await _db.PaymentTransactions
            .Where(t => t.OrderId == msg.OrderId && t.Status != PaymentStatus.Pending)
            .FirstOrDefaultAsync(context.CancellationToken);

        if (existing is not null)
        {
            _logger.LogWarning("Transaction already finalised for OrderId={OrderId} – republishing result", msg.OrderId);
            await PublishResult(context, existing, msg.CorrelationId);
            await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
            return;
        }

        var transaction = PaymentTransaction.CreatePending(msg.OrderId, msg.Amount);

        if (msg.Scenario == PaymentScenario.Success)
            transaction.Complete();
        else
            transaction.Fail("Simulated payment failure");

        _db.PaymentTransactions.Add(transaction);
        await _db.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation("Payment {Status} for OrderId={OrderId}, TransactionId={TransactionId}",
            transaction.Status, msg.OrderId, transaction.Id);

        await PublishResult(context, transaction, msg.CorrelationId);
        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
    }

    private static Task PublishResult(
        ConsumeContext context,
        PaymentTransaction transaction,
        string correlationId)
        => transaction.Status == PaymentStatus.Completed
            ? context.Publish(new PaymentCompleted(transaction.OrderId, transaction.Id)
            { CorrelationId = correlationId })
            : context.Publish(new PaymentFailed(transaction.OrderId, transaction.Reason ?? "Unknown")
            { CorrelationId = correlationId });
}
