namespace PaymentService.Contracts;

/// <summary>
/// Published by Payment Service when the simulated payment succeeds.
/// Consumed by Order Service to advance the saga to Completed.
/// </summary>
public sealed record PaymentCompleted(
    Guid OrderId,
    Guid TransactionId)
{
    public string CorrelationId { get; init; } = string.Empty;
}
