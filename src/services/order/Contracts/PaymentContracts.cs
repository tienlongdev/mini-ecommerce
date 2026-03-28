// These types mirror PaymentService.Contracts exactly so that MassTransit
// routes messages to the same RabbitMQ exchanges as the Payment Service.
namespace PaymentService.Contracts;

// Mirrors PaymentService.Contracts.PaymentScenario — same ordinal values.
public enum PaymentScenario { Success, Fail }

public sealed record PaymentRequested(
    Guid OrderId,
    decimal Amount,
    PaymentScenario Scenario)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record PaymentCompleted(Guid OrderId, Guid TransactionId)
{
    public string CorrelationId { get; init; } = string.Empty;
}

public sealed record PaymentFailed(Guid OrderId, string Reason)
{
    public string CorrelationId { get; init; } = string.Empty;
}
