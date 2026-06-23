using Catalog.Application.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Application;

public static class DependencyInjection
{
    /// <summary>Registers Application use-case classes and validators. No infrastructure concerns here.</summary>
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddScoped<GetProductByIdUseCase>();
        services.AddScoped<ListProductsUseCase>();
        services.AddScoped<CreateProductUseCase>();

        services.AddValidatorsFromAssemblyContaining<CreateProductCommandValidator>();

        return services;
    }
}
