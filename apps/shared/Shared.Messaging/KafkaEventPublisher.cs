using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Shared.Messaging;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    internal static readonly ActivitySource ActivitySource = new("Threadly.Shared.Messaging");
    private static readonly TextMapPropagator Propagator = Propagators.DefaultTextMapPropagator;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(KafkaOptions options, ILogger<KafkaEventPublisher> logger)
    {
        _producer = new ProducerBuilder<string, string>(new ProducerConfig { BootstrapServers = options.Brokers }).Build();
        _logger = logger;
    }

    public Task PublishAsync(IntegrationEvent evt, string topic, string? partitionKey = null, CancellationToken ct = default)
    {
        var payload = JsonSerializer.Serialize(evt, evt.GetType(), Json);
        return PublishRawAsync(topic, partitionKey ?? evt.EventId.ToString(), payload, evt.EventType, ct);
    }

    public async Task PublishRawAsync(string topic, string key, string payload, string eventType, CancellationToken ct = default)
    {
        using var activity = ActivitySource.StartActivity($"{topic} publish", ActivityKind.Producer);

        var headers = new Headers();
        Propagator.Inject(
            new PropagationContext(activity?.Context ?? Activity.Current?.Context ?? default, Baggage.Current),
            headers,
            static (h, k, v) => h.Add(k, Encoding.UTF8.GetBytes(v)));
        headers.Add("event-type", Encoding.UTF8.GetBytes(eventType));

        await _producer.ProduceAsync(
            topic,
            new Message<string, string> { Key = key, Value = payload, Headers = headers },
            ct);

        _logger.LogInformation("Published {EventType} to {Topic} (key {Key})", eventType, topic, key);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
