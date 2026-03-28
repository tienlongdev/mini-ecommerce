using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OrderService.Infrastructure.Mongo;

/// <summary>
/// Single document per order stored in the order_timelines collection.
/// Uses OrderId as the document _id for direct O(1) lookups.
/// Timeline entries are appended via MongoDB $push — no full document replacement needed.
/// </summary>
public sealed class OrderTimelineDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid OrderId { get; set; }

    public List<TimelineEntry> Entries { get; set; } = [];
}

public sealed class TimelineEntry
{
    public string EventName { get; set; } = default!;
    public string SagaStatus { get; set; } = default!;
    public string BusinessStatus { get; set; } = default!;
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>Human-readable summary for debugging / demo display.</summary>
    public string? Details { get; set; }
}
