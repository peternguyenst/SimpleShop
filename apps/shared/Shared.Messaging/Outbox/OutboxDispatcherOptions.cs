namespace Shared.Messaging;

public sealed class OutboxDispatcherOptions
{
    public string Topic { get; set; } = default!;
    public int BatchSize { get; set; } = 50;
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);
}
