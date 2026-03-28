namespace InventoryService.Contracts;

/// <summary>
/// Published by Inventory Service when all requested items were reserved successfully.
/// Consumed by Order Service to advance the saga to PaymentPending.
/// </summary>
public sealed record InventoryReserved(
    Guid OrderId)
{
    public string CorrelationId { get; init; } = string.Empty;
}
