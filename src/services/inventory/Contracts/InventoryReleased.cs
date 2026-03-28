namespace InventoryService.Contracts;

/// <summary>
/// Published by Inventory Service after releasing reserved stock.
/// Consumed by Order Service to advance the saga from Compensating to Cancelled.
/// </summary>
public sealed record InventoryReleased(
    Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}
