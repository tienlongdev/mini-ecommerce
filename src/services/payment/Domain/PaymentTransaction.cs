namespace PaymentService.Domain;

public enum PaymentStatus { Pending, Completed, Failed }

/// <summary>
/// Records one payment attempt for an order.
/// Maps to the payment_transactions table (doc: database-design.md).
///
/// Status is set once — Pending → Completed or Pending → Failed.
/// A transaction is never mutated after it reaches a terminal state,
/// which keeps idempotency straightforward.
/// </summary>
public sealed class PaymentTransaction
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private PaymentTransaction() { }

    public static PaymentTransaction CreatePending(Guid orderId, decimal amount)
        => new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Amount = amount,
            Status = PaymentStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

    public void Complete()
    {
        Status = PaymentStatus.Completed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Fail(string reason)
    {
        Status = PaymentStatus.Failed;
        Reason = reason;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
