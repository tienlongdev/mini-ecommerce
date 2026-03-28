using BuildingBlocks.Idempotency;

namespace OrderSagaTests.Fixtures;

/// <summary>
/// Test double for IIdempotencyService.
/// Always reports "not yet processed" so consumers execute unconditionally.
/// Each test gets a fresh fixture so there is no cross-test contamination.
/// </summary>
public sealed class NoOpIdempotencyService : IIdempotencyService
{
    public Task<bool> HasBeenProcessedAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task MarkAsProcessedAsync(string key, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
