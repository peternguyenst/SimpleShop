namespace Shared.Messaging;

public interface IEventPublisher
{
    /// <summary>Serialize and publish a typed integration event (used directly, or by the outbox dispatcher's raw path).</summary>
    Task PublishAsync(IntegrationEvent evt, string topic, string? partitionKey = null, CancellationToken ct = default);

    /// <summary>Publish an already-serialized payload (used by the outbox dispatcher, which stores serialized events).</summary>
    Task PublishRawAsync(string topic, string key, string payload, string eventType, CancellationToken ct = default);
}
