using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Orders;

namespace Ordering.Application;

public static class DependencyInjection
{
    /// <summary>Registers Application use-case classes and validators. No infrastructure concerns here.</summary>
    public static IServiceCollection AddOrderingApplication(this IServiceCollection services)
    {
        services.AddScoped<PlaceOrderUseCase>();
        services.AddScoped<GetOrderUseCase>();
        services.AddScoped<ListOrdersUseCase>();

        services.AddValidatorsFromAssemblyContaining<PlaceOrderCommandValidator>();

        return services;
    }
}
