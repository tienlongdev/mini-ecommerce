// These types mirror InventoryService.Contracts exactly so that MassTransit
// routes messages to the same RabbitMQ exchanges as the Inventory Service.
// For MVP, contracts are duplicated; for production, extract to a shared assembly.
namespace InventoryService.Contracts;

public sealed record InventoryReservationRequested(
    Guid OrderId,
    IReadOnlyList<ReservationItem> Items)
{
    public string CorrelationId { get; init; } = string.Empty;
}

/// <summary>
/// Named ReservationItem (not OrderItem) to avoid collision with OrderService.Domain.OrderItem.
/// JSON field names still match — MassTransit uses property names, not type names, for serialization.
/// </summary>
public sealed record ReservationItem(Guid ProductId, int Quantity);

public sealed record InventoryReserved(Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record InventoryReservationFailed(Guid OrderId, string Reason)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record InventoryReleaseRequested(Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record InventoryReleased(Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}
