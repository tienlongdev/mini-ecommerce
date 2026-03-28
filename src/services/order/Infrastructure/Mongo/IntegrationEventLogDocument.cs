using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OrderService.Infrastructure.Mongo;

/// <summary>
/// Append-only log of every integration event that passes through the Order Service.
/// Stored in the integration_event_logs collection.
/// Useful for debugging and audit — lets you replay what happened and when.
/// </summary>
public sealed class IntegrationEventLogDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = default!;

    [BsonRepresentation(BsonType.String)]
    public Guid OrderId { get; set; }

    public string EventName { get; set; } = default!;
    public string CorrelationId { get; set; } = default!;
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>JSON-serialized event payload for full auditability.</summary>
    public string Payload { get; set; } = default!;
}
