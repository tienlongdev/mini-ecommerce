namespace BuildingBlocks.Common;

/// <summary>
/// AsyncLocal carrier for correlation and causation IDs.
/// Set by CorrelationIdMiddleware on every inbound HTTP request.
/// Copied into MessageMetadata when publishing integration events.
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> _correlationId = new();
    private static readonly AsyncLocal<string?> _causationId = new();

    public static string? CorrelationId
    {
        get => _correlationId.Value;
        set => _correlationId.Value = value;
    }

    public static string? CausationId
    {
        get => _causationId.Value;
        set => _causationId.Value = value;
    }

    /// <summary>Sets a fresh correlation ID and returns it.</summary>
    public static string SetNew()
    {
        var id = Guid.NewGuid().ToString();
        CorrelationId = id;
        return id;
    }
}
