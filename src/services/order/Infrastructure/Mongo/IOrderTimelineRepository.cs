namespace OrderService.Infrastructure.Mongo;

/// <summary>
/// Abstraction over MongoDB timeline and audit log persistence.
/// Used by consumers and the saga orchestrator to write observable audit entries.
/// Separated from the concrete implementation so tests can substitute an in-memory fake.
/// </summary>
public interface IOrderTimelineRepository
{
    /// <summary>Appends a single event entry to the order's timeline document (upsert).</summary>
    Task AppendEntryAsync(Guid orderId, TimelineEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Returns the full timeline document for an order, or null if not found.</summary>
    Task<OrderTimelineDocument?> GetTimelineAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Logs a raw outbound integration event for audit/debug purposes.</summary>
    Task LogEventAsync(
        Guid orderId,
        string eventName,
        string correlationId,
        string payloadJson,
        CancellationToken cancellationToken = default);
}
