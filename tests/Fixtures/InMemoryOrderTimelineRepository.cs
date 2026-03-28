using System.Collections.Concurrent;
using OrderService.Infrastructure.Mongo;

namespace OrderSagaTests.Fixtures;

/// <summary>
/// In-memory implementation of IOrderTimelineRepository for integration tests.
/// Stores timeline documents in a thread-safe dictionary so tests can assert on entries.
/// </summary>
public sealed class InMemoryOrderTimelineRepository : IOrderTimelineRepository
{
    /// <summary>Key = OrderId. Visible to tests for assertions.</summary>
    public ConcurrentDictionary<Guid, OrderTimelineDocument> Timelines { get; } = new();

    public Task AppendEntryAsync(
        Guid orderId,
        TimelineEntry entry,
        CancellationToken cancellationToken = default)
    {
        var doc = Timelines.GetOrAdd(orderId, id => new OrderTimelineDocument { OrderId = id });
        lock (doc.Entries)
            doc.Entries.Add(entry);
        return Task.CompletedTask;
    }

    public Task<OrderTimelineDocument?> GetTimelineAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        Timelines.TryGetValue(orderId, out var doc);
        return Task.FromResult(doc);
    }

    // Audit log entries are not asserted in unit tests — no-op is sufficient.
    public Task LogEventAsync(
        Guid orderId,
        string eventName,
        string correlationId,
        string payloadJson,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
