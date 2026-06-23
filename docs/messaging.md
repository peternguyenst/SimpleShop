# Threadly — Messaging reliability (Kafka)

**Delivery is at-least-once. We engineer for exactly-once *effect*** via transactional outbox (producer) + inbox/dedup + idempotent handlers (consumer). `OrderPlaced` (topic `threadly.order-placed`) is the first event; the pattern generalises.

---

## Producer side — Transactional Outbox (ordering-service)

The dual-write problem: you must not "save the order" and "publish the event" as two independent steps — a crash between them loses or fabricates an event.

- On checkout, in **one DB transaction**: persist the `Order` **and** insert the `OrderPlaced` event into an **`outbox`** table (carrying a stable `eventId`).
- A background **dispatcher** claims unsent rows with **`FOR UPDATE SKIP LOCKED`** in one transaction, publishes to Kafka, marks them sent, commits; retries on failure. The row-lock makes the dispatcher safe at **any** replica count (concurrent dispatchers skip each other's rows).
- Guarantee: the event is published **iff** the business change committed. No lost events, no phantom events.

> A second consumer of `OrderPlaced` is **basket-service** (a Basket.Worker), which clears the buyer's cart. Clearing is idempotent by nature (deleting a missing key is a no-op), so it needs no inbox.

## Consumer side — Inbox + dedup + idempotency (inventory-service)

At-least-once means the same event can arrive twice. Make reprocessing a no-op:

- On receive, check the **`inbox`** table for `eventId`:
  - **seen** → skip (dedup);
  - **new** → in **one DB transaction**: apply the effect (decrement `(productId, size)` by `quantity`) **and** record `eventId` in the inbox.
- Commit the Kafka offset only after that transaction. Handlers are **idempotent** by construction (keyed on `eventId`).

## `Shared.Messaging` owns

- The event **envelope** (`eventId`, `type`, `occurredAt`, `data`) + serialization + OTel trace-context propagation across the topic.
- **Outbox** dispatcher base + an `IOutbox.Enqueue(...)` used inside the producer's transaction.
- **Inbox/dedup** consumer wrapper + Kafka consumer host base.
- Each service's **Infrastructure** supplies the `outbox` / `inbox` EF tables + migrations.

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
