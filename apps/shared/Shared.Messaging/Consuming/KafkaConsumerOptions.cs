namespace Shared.Messaging;

public sealed class KafkaConsumerOptions<TEvent>
{
    public string Topic { get; set; } = default!;
    public string GroupId { get; set; } = default!;
    public string Brokers { get; set; } = default!;
}
