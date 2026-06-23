using Ordering.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Shared.Messaging;
using Shared.Telemetry;

var builder = Host.CreateApplicationBuilder(args);

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "ordering-worker";

builder.Services.AddObservability(serviceName);

// Persistence (DbContext + IOutboxStore over it). The worker does NOT call other services,
// so it deliberately omits AddOrderingGateways.
builder.Services.AddOrderingPersistence(builder.Configuration);

// Kafka producer + the outbox dispatcher: polls unsent outbox rows and publishes them to the topic.
var brokers = builder.Configuration["Kafka:Brokers"]
    ?? throw new InvalidOperationException("'Kafka:Brokers' is not configured.");
var topic = builder.Configuration["Kafka:OrderPlacedTopic"] ?? "threadly.order-placed";

builder.Services.AddKafkaMessaging(brokers);
builder.Services.AddOutboxDispatcher(
    topic,
    pollInterval: TimeSpan.FromSeconds(builder.Configuration.GetValue("Outbox:PollIntervalSeconds", 5)),
    batchSize: builder.Configuration.GetValue("Outbox:BatchSize", 100));

var host = builder.Build();

// Apply migrations on startup in dev; in-cluster an init Job owns the schema. The dispatcher reads
// the outbox table this guarantees exists.
if (builder.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    using var scope = host.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await OrderingDbMigrator.MigrateAsync(db, logger);
}

host.Run();
