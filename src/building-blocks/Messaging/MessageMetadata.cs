namespace BuildingBlocks.Messaging;

/// <summary>
/// Common message envelope carried by every integration event.
/// All fields are set automatically by <see cref="IntegrationEvent"/>.
/// </summary>
public sealed record MessageMetadata
{
    /// <summary>Unique ID for this specific message instance.</summary>
    public string MessageId { get; init; } = Guid.NewGuid().ToString();

    /// <summary>Traces the full request / saga chain.</summary>
    public string? CorrelationId { get; init; }

    /// <summary>ID of the message that directly caused this one.</summary>
    public string? CausationId { get; init; }

    /// <summary>UTC timestamp when the event was created.</summary>
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}
