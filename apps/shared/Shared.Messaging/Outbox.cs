using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Messaging;

/// <summary>Transactional-outbox row. Written in the same DB transaction as the domain change.</summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
}

/// <summary>Enqueues an event into the outbox within the caller's DbContext transaction. Impl in service Infra.</summary>
public interface IOutbox
{
    Task EnqueueAsync(IntegrationEvent evt, CancellationToken ct = default);
}

/// <summary>Reads/marks outbox rows for the dispatcher. Impl in service Infra (over its DbContext).</summary>
public interface IOutboxStore
{
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct = default);
    Task MarkSentAsync(Guid id, CancellationToken ct = default);
}

public sealed class OutboxDispatcherOptions
{
    public string Topic { get; set; } = default!;
    public int BatchSize { get; set; } = 50;
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);
}

/// <summary>Relays pending outbox rows to Kafka. Runs in the service's Worker (warm), not the Api.</summary>
public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    OutboxDispatcherOptions options,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
                var pending = await store.GetPendingAsync(options.BatchSize, stoppingToken);
                foreach (var msg in pending)
                {
                    await publisher.PublishRawAsync(options.Topic, msg.Id.ToString(), msg.Payload, msg.Type, stoppingToken);
                    await store.MarkSentAsync(msg.Id, stoppingToken);
                }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { logger.LogError(ex, "Outbox dispatch failed; will retry"); }

            try { await Task.Delay(options.PollInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
