using System.Text.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

/// <summary>
/// Transparent transactional outbox: on every save, drains the scoped <see cref="IntegrationEventBuffer"/>
/// (events the application <c>Publish</c>ed) into <see cref="OutboxMessage"/> rows added to the SAME save,
/// so the domain change and the events commit atomically. The application never touches the outbox.
/// </summary>
public sealed class OutboxInterceptor(IntegrationEventBuffer buffer) : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        var db = eventData.Context;
        if (db is not null)
        {
            foreach (var evt in buffer.Drain())
            {
                db.Set<OutboxMessage>().Add(new OutboxMessage
                {
                    Id = evt.EventId,
                    Type = evt.EventType,
                    Payload = JsonSerializer.Serialize(evt, evt.GetType(), Json),
                    OccurredAt = evt.OccurredAt,
                    ProcessedAt = null,
                });
            }
        }

        return base.SavingChangesAsync(eventData, result, ct);
    }
}
