namespace InventoryService.Contracts;

/// <summary>
/// Published by Order Service when it wants Inventory Service to reserve stock.
/// Each item contains the product id and quantity needed.
/// </summary>
public sealed record InventoryReservationRequested(
    Guid OrderId,
    IReadOnlyList<OrderItem> Items)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record OrderItem(Guid ProductId, int Quantity);
