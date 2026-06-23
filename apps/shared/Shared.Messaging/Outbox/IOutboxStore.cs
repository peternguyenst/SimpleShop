namespace Shared.Messaging;

/// <summary>
/// Dispatcher side of the outbox. Implemented <b>transparently</b> in Shared.Messaging.Postgres
/// (<c>EfOutboxStore&lt;TContext&gt;</c>) — the application never touches it. A single transactional method
/// claims a batch with row-level locks (FOR UPDATE SKIP LOCKED), publishes each row, marks it sent, and
/// commits — so multiple dispatcher replicas never double-publish the same row.
/// </summary>
public interface IOutboxStore
{
    /// <summary>
    /// Atomically claim up to <paramref name="batchSize"/> pending rows (skipping rows another dispatcher
    /// has locked), publish each via <paramref name="publishAsync"/>, mark them sent, and commit.
    /// Returns the number processed.
    /// </summary>
    Task<int> ProcessPendingAsync(
        int batchSize, Func<OutboxMessage, CancellationToken, Task> publishAsync, CancellationToken ct = default);
}
