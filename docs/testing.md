# Threadly — testing strategy

Two tiers, each testing at a deliberate level:

| Tier | Project | Tests *through* | Dependencies | Reference |
|---|---|---|---|---|
| **Unit** | `<Svc>.UnitTests` | domain + use cases | fakes (e.g. in-memory repo) — **no infra** | `Catalog.UnitTests` |
| **Integration** | `<Svc>.IntegrationTests` | **controllers** (HTTP) and **consumers** (events) | **real** DB/broker via Testcontainers; **faked auth** | `Catalog.IntegrationTests` |

**Principle (non-negotiable):** integration tests drive the **entry points** — the controller (real HTTP pipeline) and, for messaging services, the **consumer/handler** — **never repositories directly**. A repository test proves the repo; a controller test proves the wiring, validation, auth, mapping, and persistence end-to-end.

---

## Integration pattern (catalog reference)

`apps/catalog-service/tests/Catalog.IntegrationTests/`:

- **Real Postgres via Testcontainers** — `CatalogApiFixture : IAsyncLifetime` starts one `PostgreSqlContainer` per test class.
- **Real pipeline** — `CatalogApiFactory : WebApplicationFactory<Program>` hosts the actual `Catalog.Api`. It:
  - re-registers `CatalogDbContext` against the container connection in `ConfigureTestServices` (runs last → always wins over `appsettings.json`);
  - sets `MigrateOnStartup=true` so the service's **real migrations + seed** populate the container.
- **Faked auth** — `TestAuthHandler` (an `AuthenticationHandler`) is registered as the **default** scheme, overriding the real `GatewayHeaders` scheme. It reads test headers and builds the principal — **no Keycloak/Kong needed**, and `[Authorize]` + the `Admin` policy are still genuinely enforced:
  - no `X-Test-User` → anonymous → `401` on protected routes;
  - `X-Test-Roles` (comma-separated) feeds role policies → `admin` passes `Admin`, others get `403`.
- **Ergonomics** — `client.AsAdmin()`, `client.AsUser("id")`, `client.Anonymous()` set those headers.

What the catalog tests cover (controller level): list returns seeded products; get-by-id 200/404; `POST` → 401 anon / 403 non-admin / 201 admin then read-back; invalid body → 400. All green against a live container.

## Consumer-level integration (ordering / inventory, when built)

Same philosophy for messaging: spin a **real Kafka** (Testcontainers `KafkaContainer`) + real Postgres, publish an event (or invoke the consumer host), and assert the **effect** in the DB (e.g. stock decremented) and **idempotency** (re-deliver the same `eventId` → no double effect). Drive the **consumer**, not the inbox repo.

## Replicating for a new service

1. `dotnet new xunit` → `<Svc>.IntegrationTests`, add to `Threadly.slnx`, reference `<Svc>.Api`, add `Microsoft.AspNetCore.Mvc.Testing` + `Testcontainers.PostgreSql` (+ `Testcontainers.Kafka`/`Testcontainers.Redis` as needed) + `FrameworkReference Microsoft.AspNetCore.App`.
2. Copy `TestAuthHandler`, `CatalogApiFactory`, `CatalogApiFixture`, and the `AsAdmin/AsUser/Anonymous` helpers; rename per service.
3. Test each controller action's happy path + auth (401/403) + validation (400); for consumers, test effect + idempotency.
