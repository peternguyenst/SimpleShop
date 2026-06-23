using Microsoft.Extensions.DependencyInjection;

namespace Shared.Messaging;

public static class DependencyInjection
{
    /// <summary>Registers the Kafka producer + <see cref="IEventPublisher"/>.</summary>
    public static IServiceCollection AddKafkaMessaging(this IServiceCollection services, string brokers)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brokers);
        services.AddSingleton(new KafkaOptions { Brokers = brokers });
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
        return services;
    }

    /// <summary>Registers a hosted Kafka consumer for <typeparamref name="TEvent"/> + its handler.</summary>
    public static IServiceCollection AddKafkaConsumer<TEvent, THandler>(
        this IServiceCollection services, string topic, string group, string brokers)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brokers);
        services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();
        // Default processor: invoke the handler directly (no DB inbox). A Postgres consumer overrides this
        // with a transactional inbox processor (last registration wins).
        services.AddScoped<IMessageProcessor<TEvent>, DirectMessageProcessor<TEvent>>();
        services.AddSingleton(new KafkaConsumerOptions<TEvent>
        {
            Topic = topic,
            GroupId = group,
            Brokers = brokers
        });
        services.AddHostedService<KafkaConsumerService<TEvent>>();
        return services;
    }

    /// <summary>Registers the outbox dispatcher (host it in the producing service's Worker).</summary>
    public static IServiceCollection AddOutboxDispatcher(
        this IServiceCollection services, string topic, TimeSpan? pollInterval = null, int batchSize = 50)
    {
        services.AddSingleton(new OutboxDispatcherOptions
        {
            Topic = topic,
            BatchSize = batchSize,
            PollInterval = pollInterval ?? TimeSpan.FromSeconds(5)
        });
        services.AddHostedService<OutboxDispatcher>();
        return services;
    }
}
