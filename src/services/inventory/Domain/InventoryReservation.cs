namespace InventoryService.Domain;

public enum ReservationStatus { Reserved, Released }

/// <summary>
/// Records one product-line reservation within an order.
/// Maps to the inventory_reservations table (doc: database-design.md).
/// </summary>
public sealed class InventoryReservation
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private InventoryReservation() { }

    public static InventoryReservation Create(Guid orderId, Guid productId, int quantity)
        => new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            Status = ReservationStatus.Reserved,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

    public void MarkReleased()
    {
        Status = ReservationStatus.Released;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
