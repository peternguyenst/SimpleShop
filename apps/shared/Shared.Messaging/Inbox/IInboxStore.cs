namespace Shared.Messaging;

/// <summary>
/// Consumer-side dedup store. Implemented <b>transparently</b> in Shared.Messaging.Postgres
/// (<c>EfInboxStore&lt;TContext&gt;</c>) and applied by the transactional inbox processor — the application
/// handler is unaware of it and only implements the effect.
/// </summary>
public interface IInboxStore
{
    Task<bool> HasProcessedAsync(Guid eventId, CancellationToken ct = default);
    Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default);
}
