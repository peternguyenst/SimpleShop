# Threadly — Messaging reliability (Kafka)

**Delivery is at-least-once. We engineer for exactly-once *effect*** via transactional outbox (producer) + inbox/dedup + idempotent handlers (consumer). `OrderPlaced` (topic `threadly.order-placed`) is the first event; the pattern generalises.

---

## Producer side — Transactional Outbox (ordering-service)

The dual-write problem: you must not "save the order" and "publish the event" as two independent steps — a crash between them loses or fabricates an event.

- **The application is unaware of the outbox.** The use case just calls `IIntegrationEventPublisher.Publish(evt)`. A `SaveChanges` **interceptor** (`Shared.Messaging.Postgres`) transparently drains the published events into the **`outbox`** table in the SAME save — so persist-the-order **and** write-the-event commit in **one DB transaction**, with no outbox code in the use case.
- A background **dispatcher** claims unsent rows with **`FOR UPDATE SKIP LOCKED`** in one transaction, publishes to Kafka, marks them sent, commits; retries on failure. The row-lock makes the dispatcher safe at **any** replica count (concurrent dispatchers skip each other's rows).
- Guarantee: the event is published **iff** the business change committed. No lost events, no phantom events.

> A second consumer of `OrderPlaced` is **basket-service** (a Basket.Worker), which clears the buyer's cart. Clearing is idempotent by nature (deleting a missing key is a no-op), so it needs no inbox.

## Consumer side — Inbox + dedup + idempotency (inventory-service)

At-least-once means the same event can arrive twice. Make reprocessing a no-op — **transparently**:

- **The application handler is unaware of the inbox.** It only applies the effect (decrement `(productId, size)` by `quantity`) on tracked entities — it does NOT dedup or save.
- A **transactional inbox processor** (`Shared.Messaging.Postgres`) wraps the handler: per message it opens a transaction, **skips** if the `eventId` is in the **`inbox`** table, else invokes the handler, records the `eventId`, then SaveChanges + commits — so "apply effect + record eventId" is exactly-once in **one transaction**. The Kafka offset commits only after success.

## Who owns what

- **`Shared.Messaging`** (core, EF-free): the event **envelope** + serialization + OTel trace-context propagation; `IIntegrationEventPublisher` (publish abstraction); the Kafka producer + consumer host; `IMessageProcessor<T>` (default = invoke handler directly, used by the Redis-backed basket clear).
- **`Shared.Messaging.Postgres`** (EF + Npgsql): the `OutboxMessage`/`InboxMessage` **EF configs**, the generic `EfOutboxStore<TContext>` (dispatcher, `FOR UPDATE SKIP LOCKED`) and `EfInboxStore<TContext>`, the **outbox SaveChanges interceptor**, and the **transactional inbox processor**. Kept a separate package so Redis-only consumers don't drag in EF.
- A service just **registers** it — `AddPostgresOutbox<TContext>()` (producer) / `AddPostgresInboxConsumer<TEvent,THandler,TContext>()` (consumer) — and applies the EF configs in its `DbContext`. No per-service outbox/inbox implementation.

## Scaling the dispatch — CDC scale-path (documented, not built)

The current dispatcher (poll + `FOR UPDATE SKIP LOCKED`) is correct and simple, and it scales fine at this system's throughput. The lock is **row-level and short** (held only for claim→publish→mark), it's Postgres's recommended idiom for concurrent queue consumers, and it lets N dispatcher replicas run safely. At genuinely **high throughput** the real costs are the constant **polling** and the outbox table being a read+write hot spot — *not* the lock itself.

The canonical lock-free, poll-free evolution is **CDC (log-tailing)**: the app keeps writing outbox rows inside the business transaction, and **Debezium** (Kafka Connect) tails the Postgres **WAL** through a logical replication slot and publishes them (the Debezium *outbox event router*). No `SELECT … FOR UPDATE`, no poll loop, dispatch fully decoupled from the table. Cost: extra infra — Kafka Connect + Debezium + a logical replication slot. **Not built now**; it's the explicit scale-path for when polling/locking becomes the bottleneck. (Cheaper intermediate: keep `SKIP LOCKED` but add `LISTEN/NOTIFY` to drop polling latency, or run a single dispatcher to avoid the lock at the cost of HA.)

The **inbox needs no such change — it's already lock-free**: dedup is the `eventId` primary key (insert-on-process; a duplicate delivery hits the unique constraint and is treated as a no-op), not a row lock.

## Deployment shape — Worker ≠ Api

Background processing lives in a **separate `<Svc>.Worker`** deployment (a `dotnet new worker` host, a second composition root over the same core projects), **not** inside the Api:

- **`<Svc>.Worker`** hosts the Kafka **consumer** (inventory) and the **outbox dispatcher** (ordering). Runs **warm (`minReplicaCount: 1`)**, KEDA scales it *up* on lag. A warm dispatcher matters because the Api scales to zero — otherwise outbox rows would wait for the next Api wake.
- **`<Svc>.Api`** serves HTTP only and **scales to 0** when idle.
- Independent scaling + fault isolation (a consumer crash can't take the Api down, and vice-versa).

## Scaling / backlog (ties to multi-tenancy.md)

- The warm worker keeps lag ≈ 0, so there's no cold-start **backlog flood** (waking from zero into a deep queue can swamp the DB).
- If a worker ever scales from zero later, **bound the drain**: `max.poll.records`, capped handler concurrency, KEDA lag-per-replica with `maxReplicas ≤ partitions`.

## Status

Built **with ordering (outbox) + inventory (inbox)** when those services land. Scale-to-zero on consumers: **not now**. Catalog/basket are unaffected.
