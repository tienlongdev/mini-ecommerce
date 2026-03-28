using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace OrderService.Infrastructure.Mongo;

/// <summary>
/// Lightweight repository for order timeline and integration event log operations.
/// Registered as singleton — MongoClient is thread-safe.
/// </summary>
public sealed class OrderTimelineRepository : IOrderTimelineRepository
{
    private readonly IMongoCollection<OrderTimelineDocument> _timelines;
    private readonly IMongoCollection<IntegrationEventLogDocument> _eventLogs;

    public OrderTimelineRepository(IMongoClient mongoClient, IOptions<MongoOptions> options)
    {
        var db = mongoClient.GetDatabase(options.Value.Database);
        _timelines = db.GetCollection<OrderTimelineDocument>(options.Value.OrderTimelinesCollection);
        _eventLogs = db.GetCollection<IntegrationEventLogDocument>(options.Value.IntegrationEventLogsCollection);
    }

    /// <summary>
    /// Appends a single timeline entry to the order's document.
    /// Creates the document if it doesn't exist (upsert).
    /// </summary>
    public async Task AppendEntryAsync(
        Guid orderId,
        TimelineEntry entry,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<OrderTimelineDocument>.Filter.Eq(d => d.OrderId, orderId);
        var update = Builders<OrderTimelineDocument>.Update
            .SetOnInsert(d => d.OrderId, orderId)
            .Push(d => d.Entries, entry);

        await _timelines.UpdateOneAsync(
            filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
    }

    /// <summary>Returns the full timeline document for an order, or null if not found.</summary>
    public async Task<OrderTimelineDocument?> GetTimelineAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<OrderTimelineDocument>.Filter.Eq(d => d.OrderId, orderId);
        return await _timelines.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Logs a raw integration event for audit/debug.</summary>
    public async Task LogEventAsync(
        Guid orderId,
        string eventName,
        string correlationId,
        string payloadJson,
        CancellationToken cancellationToken = default)
    {
        var doc = new IntegrationEventLogDocument
        {
            OrderId = orderId,
            EventName = eventName,
            CorrelationId = correlationId,
            OccurredAtUtc = DateTime.UtcNow,
            Payload = payloadJson
        };

        await _eventLogs.InsertOneAsync(doc, null, cancellationToken);
    }
}
