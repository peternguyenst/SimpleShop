using Ordering.Application;
using Ordering.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Shared.Auth;
using Shared.Telemetry;

var builder = WebApplication.CreateBuilder(args);

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "ordering-service";

builder.Services.AddObservability(serviceName);
builder.Services.AddOrderingApplication();
builder.Services.AddOrderingPersistence(builder.Configuration);
builder.Services.AddOrderingGateways(builder.Configuration);
// Forward the caller's JWT on service-to-service calls so ordering reads the user's basket AS the user.
builder.Services.AddHttpClient<Basket.Sdk.BasketClient>().AddBearerForwarding();
builder.Services.AddHttpClient<Catalog.Sdk.CatalogClient>().AddBearerForwarding();
builder.Services.AddControllers();
builder.Services.AddPlatformAuth(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/healthz");
app.MapGet("/", () => Results.Ok(new { service = serviceName, status = "ok" }));

// Dev convenience: apply migrations on startup. In-cluster this is done by an init Job.
// The outbox dispatcher lives in Ordering.Worker, not here (the Api scales to zero when idle).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await OrderingDbMigrator.MigrateAsync(db, logger);
}

app.Run();

public partial class Program { }
