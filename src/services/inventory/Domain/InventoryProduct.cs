namespace InventoryService.Domain;

/// <summary>
/// Tracks available and reserved stock for one product SKU.
/// Maps to the inventory_products table (doc: database-design.md).
/// </summary>
public sealed class InventoryProduct
{
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = default!;
    public int AvailableQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    // EF Core ctor
    private InventoryProduct() { }

    public static InventoryProduct Create(Guid productId, string sku, int availableQuantity)
        => new()
        {
            ProductId = productId,
            Sku = sku,
            AvailableQuantity = availableQuantity,
            ReservedQuantity = 0,
            UpdatedAtUtc = DateTime.UtcNow
        };

    /// <summary>
    /// Returns true and adjusts quantities when sufficient stock exists.
    /// Returns false without mutating state when stock is insufficient.
    /// </summary>
    public bool TryReserve(int quantity)
    {
        if (AvailableQuantity < quantity) return false;
        AvailableQuantity -= quantity;
        ReservedQuantity += quantity;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }

    /// <summary>Releases previously reserved quantity back to available.</summary>
    public void Release(int quantity)
    {
        ReservedQuantity = Math.Max(0, ReservedQuantity - quantity);
        AvailableQuantity += quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
