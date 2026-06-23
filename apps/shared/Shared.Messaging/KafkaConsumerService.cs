using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Shared.Messaging;

public sealed class KafkaConsumerOptions<TEvent>
{
    public string Topic { get; set; } = default!;
    public string GroupId { get; set; } = default!;
    public string Brokers { get; set; } = "localhost:9092";
}

/// <summary>
/// Consumes <typeparamref name="TEvent"/> from Kafka (at-least-once), extracts trace context, dedups via
/// an optional <see cref="IInboxStore"/>, dispatches to <see cref="IIntegrationEventHandler{TEvent}"/>,
/// and commits the offset only after success. Hosted in the service's Worker.
/// </summary>
public sealed class KafkaConsumerService<TEvent>(
    KafkaConsumerOptions<TEvent> options,
    IServiceScopeFactory scopeFactory,
    ILogger<KafkaConsumerService<TEvent>> logger) : BackgroundService
    where TEvent : IntegrationEvent
{
    private static readonly TextMapPropagator Propagator = Propagators.DefaultTextMapPropagator;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

    private async Task ConsumeLoop(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = options.Brokers,
            GroupId = options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(options.Topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            ConsumeResult<string, string>? result;
            try { result = consumer.Consume(stoppingToken); }
            catch (OperationCanceledException) { break; }
            catch (ConsumeException ex) { logger.LogError(ex, "Kafka consume error on {Topic}", options.Topic); continue; }

            if (result?.Message is null) continue;

            var parentContext = Propagator.Extract(default, result.Message.Headers, ExtractHeader);
            Baggage.Current = parentContext.Baggage;
            using var activity = KafkaEventPublisher.ActivitySource.StartActivity(
                $"{options.Topic} receive", ActivityKind.Consumer, parentContext.ActivityContext);

            try
            {
                var evt = JsonSerializer.Deserialize<TEvent>(result.Message.Value, Json);
                if (evt is null) { consumer.Commit(result); continue; }

                using var scope = scopeFactory.CreateScope();
                var inbox = scope.ServiceProvider.GetService<IInboxStore>();

                if (inbox is not null && await inbox.HasProcessedAsync(evt.EventId, stoppingToken))
                {
                    consumer.Commit(result);
                    continue;
                }

                var handler = scope.ServiceProvider.GetRequiredService<IIntegrationEventHandler<TEvent>>();
                await handler.HandleAsync(evt, stoppingToken);

                if (inbox is not null) await inbox.MarkProcessedAsync(evt.EventId, stoppingToken);
                consumer.Commit(result);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                // Don't commit — the message redelivers (at-least-once); handlers must be idempotent.
                logger.LogError(ex, "Handling {Topic} message failed; will redeliver", options.Topic);
            }
        }

        consumer.Close();
    }

    private static IEnumerable<string> ExtractHeader(Headers headers, string key)
        => headers.TryGetLastBytes(key, out var bytes)
            ? new[] { Encoding.UTF8.GetString(bytes) }
            : Array.Empty<string>();
}
