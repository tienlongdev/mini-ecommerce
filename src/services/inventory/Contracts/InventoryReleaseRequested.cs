namespace InventoryService.Contracts;

/// <summary>
/// Published by Order Service during compensation (payment failed).
/// Instructs Inventory Service to release the reserved stock for this order.
/// </summary>
public sealed record InventoryReleaseRequested(
    Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}
