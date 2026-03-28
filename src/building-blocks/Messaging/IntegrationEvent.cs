using BuildingBlocks.Common;

namespace BuildingBlocks.Messaging;

/// <summary>
/// Base record for all integration events published via RabbitMQ.
/// Subclasses must provide a versioned event name, e.g. "order.created.v1".
/// CorrelationId is automatically copied from <see cref="CorrelationContext"/>
/// when not explicitly supplied.
/// </summary>
public abstract record IntegrationEvent
{
    public MessageMetadata Metadata { get; init; }

    protected IntegrationEvent(string? causationId = null)
    {
        Metadata = new MessageMetadata
        {
            CorrelationId = CorrelationContext.CorrelationId,
            CausationId = causationId
        };
    }
}
