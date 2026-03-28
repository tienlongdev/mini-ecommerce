using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using InventoryService.Domain;
using InventoryService.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Consumers;

/// <summary>
/// Handles InventoryReleaseRequested from Order Service (compensation path).
///
/// Idempotency: if the reservations are already Released, republishes InventoryReleased
/// without touching stock again.
///
/// On success → publishes InventoryReleased
/// </summary>
public sealed class ReleaseInventoryConsumer : IConsumer<InventoryReleaseRequested>
{
    private readonly InventoryDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly ILogger<ReleaseInventoryConsumer> _logger;

    public ReleaseInventoryConsumer(
        InventoryDbContext db,
        IIdempotencyService idempotency,
        ILogger<ReleaseInventoryConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InventoryReleaseRequested> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:inventory:release:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate InventoryReleaseRequested for OrderId={OrderId} – skipped", msg.OrderId);
            return;
        }

        _logger.LogInformation("Releasing inventory for OrderId={OrderId}", msg.OrderId);

        var reservations = await _db.InventoryReservations
            .Where(r => r.OrderId == msg.OrderId)
            .ToListAsync(context.CancellationToken);

        if (!reservations.Any())
        {
            // Nothing was reserved — treat as already released and ack gracefully
            _logger.LogWarning("No reservations found for OrderId={OrderId} – publishing InventoryReleased anyway", msg.OrderId);
            await context.Publish(new InventoryReleased(msg.OrderId) { CorrelationId = msg.CorrelationId });
            await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
            return;
        }

        // Idempotent check at the domain level: skip rows already released
        var productIds = reservations
            .Where(r => r.Status == ReservationStatus.Reserved)
            .Select(r => r.ProductId)
            .Distinct()
            .ToList();

        if (productIds.Count > 0)
        {
            var products = await _db.InventoryProducts
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId, context.CancellationToken);

            foreach (var reservation in reservations.Where(r => r.Status == ReservationStatus.Reserved))
            {
                if (products.TryGetValue(reservation.ProductId, out var product))
                    product.Release(reservation.Quantity);

                reservation.MarkReleased();
            }

            await _db.SaveChangesAsync(context.CancellationToken);
        }

        _logger.LogInformation("Inventory released for OrderId={OrderId}", msg.OrderId);

        await context.Publish(new InventoryReleased(msg.OrderId) { CorrelationId = msg.CorrelationId });
        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
    }
}
