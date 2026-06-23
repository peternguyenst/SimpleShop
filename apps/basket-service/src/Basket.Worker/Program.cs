using Basket.Application.Baskets;
using Basket.Infrastructure;
using Shared.Messaging;
using Shared.Telemetry;

// Second composition root (alongside Basket.Api) over the same core projects. This headless host runs the
// OrderPlaced Kafka consumer that reliably clears a buyer's basket after checkout (the synchronous clear in
// ordering is just a fast path). Runs warm (minReplicaCount: 1); see docs/messaging.md.
var builder = Host.CreateApplicationBuilder(args);

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "basket-worker";

// OTel so the consumer participates in the cross-service trace (ordering -> Kafka -> basket clear).
builder.Services.AddObservability(serviceName);

// Redis-backed basket store only — the worker doesn't call catalog, so no gateways.
builder.Services.AddBasketPersistence(builder.Configuration);

// Kafka consumer for OrderPlaced + the idempotent clear handler (delete is naturally idempotent → no inbox).
var brokers = builder.Configuration["Kafka:Brokers"]
    ?? throw new InvalidOperationException("'Kafka:Brokers' is not configured.");
builder.Services.AddKafkaConsumer<OrderPlacedEvent, ClearBasketOnOrderPlacedHandler>(
    topic: "threadly.order-placed",
    group: "basket-service",
    brokers: brokers);

var host = builder.Build();
host.Run();
