using Basket.Application;
using Basket.Infrastructure;
using Shared.Auth;
using Shared.Telemetry;

var builder = WebApplication.CreateBuilder(args);

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "basket-service";

builder.Services.AddObservability(serviceName);
builder.Services.AddBasketApplication();
builder.Services.AddBasketPersistence(builder.Configuration);
builder.Services.AddBasketGateways(builder.Configuration);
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

app.Run();

public partial class Program { }
