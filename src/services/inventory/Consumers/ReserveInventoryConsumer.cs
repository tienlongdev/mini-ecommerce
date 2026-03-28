using BuildingBlocks.Idempotency;
using InventoryService.Contracts;
using InventoryService.Domain;
using InventoryService.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Consumers;

/// <summary>
/// Handles InventoryReservationRequested from Order Service.
///
/// Idempotency: if a reservation for the same OrderId already exists (Reserved status),
/// the message is acknowledged without repeating stock movements or publishing duplicate events.
///
/// On success  → publishes InventoryReserved
/// On failure  → publishes InventoryReservationFailed
/// </summary>
public sealed class ReserveInventoryConsumer : IConsumer<InventoryReservationRequested>
{
    private readonly InventoryDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly ILogger<ReserveInventoryConsumer> _logger;

    public ReserveInventoryConsumer(
        InventoryDbContext db,
        IIdempotencyService idempotency,
        ILogger<ReserveInventoryConsumer> logger)
    {
        _db = db;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InventoryReservationRequested> context)
    {
        var msg = context.Message;
        var idemKey = $"consumer:inventory:reserve:{msg.OrderId}";

        if (await _idempotency.HasBeenProcessedAsync(idemKey, context.CancellationToken))
        {
            _logger.LogWarning("Duplicate InventoryReservationRequested for OrderId={OrderId} – skipped", msg.OrderId);
            return;
        }

        _logger.LogInformation("Reserving inventory for OrderId={OrderId}", msg.OrderId);

        // Check for pre-existing reservations (message retry after partial commit)
        var existingReservations = await _db.InventoryReservations
            .Where(r => r.OrderId == msg.OrderId && r.Status == ReservationStatus.Reserved)
            .AnyAsync(context.CancellationToken);

        if (existingReservations)
        {
            _logger.LogWarning("Reservations already exist for OrderId={OrderId} – republishing success", msg.OrderId);
            await context.Publish(new InventoryReserved(msg.OrderId) { CorrelationId = msg.CorrelationId });
            await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
            return;
        }

        // Load all involved products in one query
        var productIds = msg.Items.Select(i => i.ProductId).ToList();
        var products = await _db.InventoryProducts
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, context.CancellationToken);

        // Validate existence
        var missingId = productIds.FirstOrDefault(id => !products.ContainsKey(id));
        if (missingId != default)
        {
            var reason = $"Product {missingId} not found in inventory";
            _logger.LogWarning("Reservation failed for OrderId={OrderId}: {Reason}", msg.OrderId, reason);
            await context.Publish(new InventoryReservationFailed(msg.OrderId, reason) { CorrelationId = msg.CorrelationId });
            await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
            return;
        }

        // Validate stock and try to reserve (all-or-nothing)
        var reservations = new List<InventoryReservation>();
        foreach (var item in msg.Items)
        {
            var product = products[item.ProductId];
            if (!product.TryReserve(item.Quantity))
            {
                var reason = $"Insufficient stock for product {item.ProductId}: requested {item.Quantity}, available {product.AvailableQuantity + item.Quantity}";
                _logger.LogWarning("Reservation failed for OrderId={OrderId}: {Reason}", msg.OrderId, reason);
                await context.Publish(new InventoryReservationFailed(msg.OrderId, reason) { CorrelationId = msg.CorrelationId });
                await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
                return;
            }
            reservations.Add(InventoryReservation.Create(msg.OrderId, item.ProductId, item.Quantity));
        }

        _db.InventoryReservations.AddRange(reservations);
        await _db.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation("Inventory reserved for OrderId={OrderId}", msg.OrderId);

        await context.Publish(new InventoryReserved(msg.OrderId) { CorrelationId = msg.CorrelationId });
        await _idempotency.MarkAsProcessedAsync(idemKey, cancellationToken: context.CancellationToken);
    }
}
