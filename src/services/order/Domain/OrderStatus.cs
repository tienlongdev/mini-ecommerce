namespace OrderService.Domain;

/// <summary>Business-visible order status (shown to customers / exposed via API).</summary>
public enum OrderStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Failed
}
