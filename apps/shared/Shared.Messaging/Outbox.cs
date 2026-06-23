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

/// <summary>
/// Dispatcher side of the outbox. Impl in service Infra (over its DbContext). A single transactional
/// method claims a batch with row-level locks (FOR UPDATE SKIP LOCKED), publishes each row, marks it
/// sent, and commits — so multiple dispatcher replicas never double-publish the same row.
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
                await store.ProcessPendingAsync(
                    options.BatchSize,
                    (msg, ct) => publisher.PublishRawAsync(options.Topic, msg.Id.ToString(), msg.Payload, msg.Type, ct),
                    stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { logger.LogError(ex, "Outbox dispatch failed; will retry"); }

            try { await Task.Delay(options.PollInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
