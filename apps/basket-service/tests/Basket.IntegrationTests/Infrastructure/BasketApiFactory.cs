using Basket.Application.Contracts.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Caching;

namespace Basket.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real Basket.Api pipeline against a Testcontainers Redis, with auth swapped for
/// <see cref="TestAuthHandler"/> and the catalog gateway swapped for <see cref="StubCatalogGateway"/>
/// (so no live catalog-service is needed). The basket store is the real Redis-backed repository.
/// </summary>
public sealed class BasketApiFactory(string redisConnectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = redisConnectionString,
                // A base address is required to wire Catalog.Sdk's typed client even though the gateway is stubbed.
                ["Services:Catalog:BaseAddress"] = "http://catalog.invalid",
            }));

        builder.ConfigureTestServices(services =>
        {
            // Swap the real Catalog.Sdk-backed gateway for an in-process stub — legitimate isolation of an
            // external service, NOT a real-container workaround (the basket store stays the real Redis).
            services.RemoveAll<ICatalogGateway>();
            services.AddSingleton<ICatalogGateway, StubCatalogGateway>();

            // No cache re-registration: the service reads ConnectionStrings:Redis lazily, so the override
            // above points the real Redis-backed cache at the Testcontainers Redis.
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            // Make the Test scheme the default so [Authorize] resolves to it instead of the real
            // GatewayHeaders scheme registered by AddPlatformAuth().
            services.Configure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                o.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}
