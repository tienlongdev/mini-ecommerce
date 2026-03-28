namespace BuildingBlocks.Idempotency;

/// <summary>
/// Abstraction for tracking whether a command or event has already been
/// processed, preventing duplicate side effects.
///
/// Typical Redis key patterns (from docs/03-design/database-design.md):
///   idem:order:create:{idempotencyKey}
///   consumer:processed:{messageId}
/// </summary>
public interface IIdempotencyService
{
    /// <summary>Returns true if the key has already been processed.</summary>
    Task<bool> HasBeenProcessedAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the key as processed. Defaults to a 24-hour TTL when expiry is null.
    /// </summary>
    Task MarkAsProcessedAsync(string key, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
}
