using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Messaging;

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
