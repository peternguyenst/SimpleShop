using Inventory.Application.Inventory;
using Inventory.Infrastructure;
using Inventory.Infrastructure.Persistence;
using Shared.Messaging.Postgres;
using Shared.Telemetry;

// Second composition root (alongside Inventory.Api) over the same core projects. The Worker is a
// headless host that runs the OrderPlaced Kafka consumer; it runs warm (minReplicaCount: 1) and scales
// independently from the Api. See docs/messaging.md.
var builder = Host.CreateApplicationBuilder(args);

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "inventory-worker";

// OTel so the OrderPlaced consumer is traced — this is the Kafka hop of the cross-service distributed
// trace (ordering -> Kafka -> inventory). Without it the trace breaks exactly at the consumer.
builder.Services.AddObservability(serviceName);

// EF Core + repositories (over InventoryDbContext).
builder.Services.AddInventoryInfrastructure(builder.Configuration);

// Kafka consumer for OrderPlaced with a TRANSPARENT transactional inbox: dedup + the handler's stock
// decrement commit in one transaction (Shared.Messaging.Postgres). The handler is unaware of the inbox.
var brokers = builder.Configuration["Kafka:Brokers"]
    ?? throw new InvalidOperationException("'Kafka:Brokers' is not configured.");
builder.Services.AddPostgresInboxConsumer<OrderPlacedEvent, OrderPlacedHandler, InventoryDbContext>(
    topic: "threadly.order-placed",
    group: "inventory-service",
    brokers: brokers);

var host = builder.Build();

// Apply migrations on startup in dev; in-cluster an init Job owns the schema. The consumer's inbox +
// stock tables must exist before the first message is processed (a worker-only start otherwise fails).
if (builder.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    using var scope = host.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await InventoryDbMigrator.MigrateAsync(db, logger);
}

host.Run();
