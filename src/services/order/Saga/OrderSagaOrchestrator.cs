using BuildingBlocks.Common;
using InventoryService.Contracts;
using MassTransit;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using System.Text.Json;

namespace OrderService.Saga;

/// <summary>
/// Starts the saga workflow when a new order is created.
/// Transitions the order to InventoryReservationPending, publishes the first command,
/// and writes the initial MongoDB timeline entry.
/// </summary>
public sealed class OrderSagaOrchestrator
{
    private readonly IPublishEndpoint _bus;
    private readonly IOrderTimelineRepository _timeline;

    public OrderSagaOrchestrator(IPublishEndpoint bus, IOrderTimelineRepository timeline)
    {
        _bus = bus;
        _timeline = timeline;
    }

    public async Task StartAsync(Order order, CancellationToken cancellationToken = default)
    {
        var correlationId = CorrelationContext.CorrelationId ?? order.Id.ToString();

        // Publish first saga command: ask Inventory to reserve stock
        var request = new InventoryReservationRequested(
            order.Id,
            order.Items.Select(i => new ReservationItem(i.ProductId, i.Quantity)).ToList()
        )
        { CorrelationId = correlationId };

        await _bus.Publish(request, cancellationToken);

        // Write initial timeline entry
        await _timeline.AppendEntryAsync(order.Id, new TimelineEntry
        {
            EventName = "OrderCreated",
            SagaStatus = order.SagaStatus.ToString(),
            BusinessStatus = order.BusinessStatus.ToString(),
            OccurredAtUtc = DateTime.UtcNow,
            Details = $"Order created with {order.Items.Count} item(s), total {order.TotalAmount:C2}"
        }, cancellationToken);

        // Log the outbound event for audit
        await _timeline.LogEventAsync(
            order.Id,
            "InventoryReservationRequested",
            correlationId,
            JsonSerializer.Serialize(new
            {
                order.Id,
                items = order.Items.Select(i => new { i.ProductId, i.Quantity })
            }),
            cancellationToken);
    }
}
