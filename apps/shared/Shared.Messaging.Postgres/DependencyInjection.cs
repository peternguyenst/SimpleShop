using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

public static class DependencyInjection
{
    /// <summary>
    /// Wires the <b>transparent transactional outbox</b> for <typeparamref name="TContext"/>:
    /// the publish buffer + <see cref="IIntegrationEventPublisher"/>, the <see cref="OutboxInterceptor"/>
    /// (add it to the DbContext via <c>options.AddInterceptors(sp.GetRequiredService&lt;OutboxInterceptor&gt;())</c>),
    /// and the dispatcher store. Apply <see cref="OutboxMessageConfiguration"/> in the DbContext's model.
    /// </summary>
    public static IServiceCollection AddPostgresOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.AddScoped<IntegrationEventBuffer>();
        services.AddScoped<IIntegrationEventPublisher>(sp => sp.GetRequiredService<IntegrationEventBuffer>());
        services.AddScoped<OutboxInterceptor>();
        services.AddScoped<IOutboxStore, EfOutboxStore<TContext>>();
        return services;
    }

    /// <summary>
    /// Registers a Kafka consumer for <typeparamref name="TEvent"/> with a <b>transparent transactional
    /// inbox</b> over <typeparamref name="TContext"/>: dedup + the handler's effect commit in one
    /// transaction, so the handler is unaware of the inbox. Apply <see cref="InboxMessageConfiguration"/>
    /// in the DbContext's model.
    /// </summary>
    public static IServiceCollection AddPostgresInboxConsumer<TEvent, THandler, TContext>(
        this IServiceCollection services, string topic, string group, string? brokers = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
        where TContext : DbContext
    {
        // Registers the handler, options, hosted consumer, and the default processor...
        services.AddKafkaConsumer<TEvent, THandler>(topic, group, brokers);
        // ...then override the processor with the transactional-inbox one (last registration wins).
        services.AddScoped<IInboxStore, EfInboxStore<TContext>>();
        services.AddScoped<IMessageProcessor<TEvent>, TransactionalInboxProcessor<TEvent, TContext>>();
        return services;
    }
}
