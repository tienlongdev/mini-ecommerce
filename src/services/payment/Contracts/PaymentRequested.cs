namespace PaymentService.Contracts;

/// <summary>
/// Published by Order Service when the saga reaches PaymentPending.
/// PaymentScenario drives the simulated outcome in Payment Service.
/// </summary>
public sealed record PaymentRequested(
    Guid OrderId,
    decimal Amount,
    PaymentScenario Scenario)
{
    public string CorrelationId { get; init; } = string.Empty;
}

/// <summary>Controls simulated outcome for demo / test purposes.</summary>
public enum PaymentScenario
{
    Success,
    Fail
}
