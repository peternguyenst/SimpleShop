using Basket.Application.Baskets;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Basket.Application;

public static class DependencyInjection
{
    /// <summary>Registers Application use-case classes and validators. No infrastructure concerns here.</summary>
    public static IServiceCollection AddBasketApplication(this IServiceCollection services)
    {
        services.AddScoped<GetBasketUseCase>();
        services.AddScoped<AddItemUseCase>();
        services.AddScoped<RemoveItemUseCase>();
        services.AddScoped<ClearBasketUseCase>();

        services.AddValidatorsFromAssemblyContaining<AddItemCommandValidator>();

        return services;
    }
}
