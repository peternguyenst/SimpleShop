using Inventory.Application.Inventory;
using Inventory.Infrastructure;
using Shared.Messaging;

// Second composition root (alongside Inventory.Api) over the same core projects. The Worker is a
// headless host that runs the OrderPlaced Kafka consumer; it runs warm (minReplicaCount: 1) and scales
// independently from the Api. See docs/messaging.md.
var builder = Host.CreateApplicationBuilder(args);

// EF Core + repositories + the inbox/dedup store (over InventoryDbContext).
builder.Services.AddInventoryInfrastructure(builder.Configuration);

// Kafka consumer for OrderPlaced + its idempotent handler. AddKafkaConsumer registers the handler
// (IIntegrationEventHandler<OrderPlacedEvent> -> OrderPlacedHandler) and the hosted consumer service.
var brokers = builder.Configuration["Kafka:Brokers"] ?? "localhost:9092";
builder.Services.AddKafkaConsumer<OrderPlacedEvent, OrderPlacedHandler>(
    topic: "threadly.order-placed",
    group: "inventory-service",
    brokers: brokers);

var host = builder.Build();
host.Run();
