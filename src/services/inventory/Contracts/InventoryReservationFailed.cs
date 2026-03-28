namespace InventoryService.Contracts;

/// <summary>
/// Published by Inventory Service when stock is insufficient or a product is missing.
/// Consumed by Order Service to cancel the saga immediately (no compensation needed).
/// </summary>
public sealed record InventoryReservationFailed(
    Guid OrderId,
    string Reason)
{
    public string CorrelationId { get; init; } = string.Empty;
}
