namespace PaymentService.Contracts;

/// <summary>
/// Published by Payment Service when the simulated payment fails.
/// Consumed by Order Service to begin compensation (release inventory).
/// </summary>
public sealed record PaymentFailed(
    Guid OrderId,
    string Reason)
{
    public string CorrelationId { get; init; } = string.Empty;
}
