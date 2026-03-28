namespace OrderService.Domain;

/// <summary>Controls simulated payment outcome. Stored on the order so saga consumers know how to route.</summary>
public enum PaymentScenario { Success, Fail }

public sealed class Order
{
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public OrderStatus BusinessStatus { get; private set; }
    public SagaStatus SagaStatus { get; private set; }
    public PaymentScenario PaymentScenario { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public List<OrderItem> Items { get; private set; } = [];

    private Order() { }

    public static Order Create(
        Guid customerId,
        IEnumerable<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)> items,
        PaymentScenario scenario)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            BusinessStatus = OrderStatus.Pending,
            SagaStatus = SagaStatus.InventoryReservationPending,
            PaymentScenario = scenario,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        foreach (var (productId, productName, unitPrice, quantity) in items)
            order.Items.Add(OrderItem.Create(order.Id, productId, productName, unitPrice, quantity));

        order.TotalAmount = order.Items.Sum(i => i.LineTotal);
        return order;
    }

    /// <summary>
    /// Advances the saga to the next status.
    /// Returns false (no-op) if the order is already in a terminal state.
    /// </summary>
    public bool TransitionTo(SagaStatus next)
    {
        if (SagaStatus is SagaStatus.Completed or SagaStatus.Cancelled or SagaStatus.Failed)
            return false;

        SagaStatus = next;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }

    public void SetBusinessStatus(OrderStatus status)
    {
        BusinessStatus = status;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
