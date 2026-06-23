using Inventory.Application.Inventory;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging;

namespace Inventory.Application;

public static class DependencyInjection
{
    /// <summary>Registers Application use-case classes and validators. No infrastructure concerns here.</summary>
    public static IServiceCollection AddInventoryApplication(this IServiceCollection services)
    {
        services.AddScoped<GetProductInventoryUseCase>();
        services.AddScoped<ListInventoryUseCase>();
        services.AddScoped<AdjustStockUseCase>();

        services.AddValidatorsFromAssemblyContaining<AdjustStockCommandValidator>();

        return services;
    }

    /// <summary>
    /// Registers the <c>OrderPlaced</c> consumer pieces (the integration-event handler). Hosted by the
    /// Worker, not the Api. The Kafka consumer host itself is wired in the Worker's composition root.
    /// </summary>
    public static IServiceCollection AddInventoryConsumer(this IServiceCollection services)
    {
        services.AddScoped<IIntegrationEventHandler<OrderPlacedEvent>, OrderPlacedHandler>();
        return services;
    }
}
