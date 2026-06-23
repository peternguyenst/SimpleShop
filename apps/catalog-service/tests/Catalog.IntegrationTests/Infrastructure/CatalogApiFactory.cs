using Catalog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Catalog.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real Catalog.Api pipeline against a Testcontainers Postgres, with auth swapped for
/// <see cref="TestAuthHandler"/>. Catalog's Program migrates + seeds on startup when MigrateOnStartup=true,
/// so the real schema + seed data land in the container.
/// </summary>
public sealed class CatalogApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:CatalogDb"] = connectionString,
                ["MigrateOnStartup"] = "true",
            }));

        builder.ConfigureTestServices(services =>
        {
            // No DbContext re-registration needed: the service reads its connection string lazily from
            // configuration, so the ConnectionStrings:CatalogDb override above is honoured against the
            // real Testcontainers Postgres.
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            // Make the Test scheme the default so [Authorize] + the Admin policy resolve to it
            // instead of the real GatewayHeaders scheme registered by AddPlatformAuth().
            services.Configure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                o.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}
