namespace OrderService.Infrastructure;

public enum OutboxStatus { Pending, Published }

/// <summary>
/// Durable record of an integration event to publish.
/// For MVP demo, events are also published directly via MassTransit bus.
/// A background relay for Pending rows is a production TODO.
/// Maps to outbox_messages table (doc: database-design.md).
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string AggregateType { get; set; } = default!;
    public Guid AggregateId { get; set; }
    public string EventName { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public OutboxStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}
