using Shared.Messaging;

namespace Inventory.UnitTests.Doubles;

/// <summary>In-memory inbox/dedup store for handler tests. Mirrors the "stage, persisted on save" semantics.</summary>
public sealed class FakeInboxStore : IInboxStore
{
    public HashSet<Guid> Processed { get; } = new();

    public Task<bool> HasProcessedAsync(Guid eventId, CancellationToken ct = default) =>
        Task.FromResult(Processed.Contains(eventId));

    public Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default)
    {
        Processed.Add(eventId);
        return Task.CompletedTask;
    }
}
