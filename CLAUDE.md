# Threadly — engineering guide for Claude

Threadly is a **clothing-shop e-commerce platform built as microservices**, used as a hands-on lab for cloud-native tooling (K8s/kind, Kong, OpenTelemetry, Prometheus/Grafana, EFK, GitHub Actions, ArgoCD, Tekton). The full roadmap and rationale live in **[PLAN.md](./PLAN.md)** — read it for the "why".

This file is the **enforced engineering contract**. Every change must obey it.

---

## 🔒 Architecture rules (non-negotiable)

These are hard constraints, not guidelines. Violating them is a bug.

1. **Controllers contain NO business logic.** A controller action only: (a) binds/validates the request shape, (b) invokes an Application use case (command/query handler), (c) maps the result to an HTTP response. No domain rules, no orchestration, no data access in the API layer.
2. **Use cases NEVER touch `DbContext` (or any ORM) directly.** All persistence goes through **repository interfaces** defined in Application.Contracts and implemented in Infrastructure. If a use case references `DbContext`, that's wrong.
3. **Dependency direction is inward only:**
   `Application.Contracts → Domain`; `Application → Application.Contracts`; `Infrastructure → Application.Contracts + Domain` (implements the ports — it does **not** reference `Application`); `Api → Application + Infrastructure` (composition root, the only place that references `Infrastructure`). Domain depends on nothing.
4. **EF Core is code-first.** Entities live in Domain; `DbContext` + `IEntityTypeConfiguration<>` live in Infrastructure; migrations are generated per service and committed.
5. **Cross-service calls go through the service's SDK.** A consumer references `<Service>.Sdk` (typed client + wire contracts) and calls its `Add<Service>Client(...)` DI extension. No hand-rolled `HttpClient` to another service, no sharing of Domain/Infrastructure across service boundaries.
6. **Multi-tenant SaaS via deployment stamp (DB-per-tenant) — but services are tenant-UNAWARE.** Each tenant is an isolated stamp: its own service instances (a K8s namespace), databases, and Keycloak realm. A service instance reads **one** connection string from env and behaves like a single-tenant app — it does **not** resolve tenants or switch DBs at runtime. Multi-tenancy lives in the platform (Kong host routing + namespace + realm per tenant) and the control plane that stamps tenants. Services know the **caller** via `ICurrentUser` (`Shared.Auth`, from the realm JWT validated **in-process** by JwtBearer; Kong just routes — auth, not tenancy); tenant is only a `TENANT` env value surfaced as an OTel/log label. See **[docs/multi-tenancy.md](./docs/multi-tenancy.md)**.

---

## Per-service layering

Each service follows Clean Architecture:

| Project | Holds | May reference |
|---|---|---|
| `<Svc>.Domain` | Entities, value objects, domain events, domain exceptions | (nothing) |
| `<Svc>.Application.Contracts` | Repository/UoW **interfaces**, DTOs, `Command`/`Query` records | Domain |
| `<Svc>.Application` | Use cases (`<Verb><Noun>UseCase`), FluentValidation validators, DI extension | Application.Contracts, Domain, Shared.Kernel |
| `<Svc>.Infrastructure` | `DbContext`, EF configs, **repository implementations**, migrations, messaging, cache | Application.Contracts, Domain, Shared.Kernel, Shared.Messaging |
| `<Svc>.Api` | MVC controllers (thin), DI composition root, OTel wiring, `Dockerfile`. **Scales to 0** when idle | Application, Infrastructure, Shared.Telemetry |
| `<Svc>.Worker` *(only services with async messaging)* | headless host (`BackgroundService`) running Kafka consumer + outbox dispatcher; own `Dockerfile`. **Runs warm (`min=1`)**, scales independently from the Api | Application, Infrastructure, Shared.Messaging, Shared.Telemetry |
| `<Svc>.Sdk` | Typed `HttpClient` + request/response contracts + `Add<Svc>Client()` extension | (standalone — contracts only) |

The `Worker` is a **second composition root** over the same core projects (no logic duplication). `ordering` (outbox dispatcher), `inventory` (OrderPlaced→stock consumer), and `basket` (OrderPlaced→clear-cart consumer) each have one; only `catalog` is API-only.

**Shared libraries** (`apps/shared/`) are split by concern so each layer pulls only the dependencies it needs — no catch-all "Shared" junk drawer:

| Lib | Holds | Referenced by | Heavy deps |
|---|---|---|---|
| `Shared.Kernel` | persistence constants (`StringLengths`), `Result<T>`, paging, integration-event **interfaces** | any layer | none |
| `Shared.Telemetry` | `AddObservability` (OTel), `ValidationExceptionHandler` | Api only | OTel, ASP.NET |
| `Shared.Messaging` | event envelope + trace propagation, Kafka producer/consumer host, `IIntegrationEventPublisher`, `IMessageProcessor<T>` | Worker + producing Infra | Confluent.Kafka |
| `Shared.Messaging.Postgres` | EF outbox/inbox configs + generic stores, outbox SaveChanges interceptor, transactional inbox processor (`AddPostgresOutbox`/`AddPostgresInboxConsumer`) | Infra/Worker of EF-backed pub/sub | EF + Npgsql |
| `Shared.Auth` | `ICurrentUser`, role policies (`Admin`), current-user middleware | Api | ASP.NET |
| `Shared.Caching` | `ICacheStore` (typed Redis distributed cache) | Infra (Redis users, e.g. basket) | StackExchange.Redis |

(There is intentionally **no** `Shared.Tenancy` — tenancy is a platform/deployment concern, not application code; see rule 6.)

All `Shared.*` are versioned **NuGet packages** (`Threadly.Shared.*`), consumed from the feed — never project references.

None of them may contain a service's domain logic.

**Shared libs are consumed as NuGet packages, not project references** — they're versioned artifacts (`Threadly.Shared.*`), and they live *outside* `Threadly.slnx`. Dev feed is `./nuget-local` (see `nuget.config`); the published feed is **GitHub Packages** (CI pushes; the `RepositoryUrl` links each package to the repo). ⚠️ **After changing any `Shared.*` lib, run `scripts/pack-shared.ps1`** (repacks + clears the cached version so the same `1.0.0` refreshes), then rebuild. Bump `Version` in `apps/shared/Directory.Build.props` before publishing (GitHub Packages versions are immutable). Service SDKs will follow the same package model later.

---

## Tech stack

- **.NET 10** (`net10.0`), ASP.NET Core MVC controllers.
- **FluentValidation** for input validation (validators in Application).
- **EF Core** code-first on **PostgreSQL** (catalog, ordering, inventory — DB-per-service).
- **Redis** for the basket. **Apache Kafka** for integration events (`OrderPlaced` topic).
- **OpenTelemetry** SDK → OTel Collector → Tempo (traces) + Prometheus (metrics).
- Cluster: **kind**. Gateway: **Kong**. GitOps: **ArgoCD**. CI: **GitHub Actions** (→ GHCR) + **Tekton**.

## Services

| Service | Store | Role |
|---|---|---|
| catalog-service | Postgres | product catalog (read-heavy) |
| basket-service | Redis | per-user cart; calls catalog for price |
| ordering-service | Postgres | checkout; uses Catalog.Sdk + Basket.Sdk; publishes `OrderPlaced` |
| inventory-service | Postgres | consumes `OrderPlaced`, decrements stock |

---

## Conventions

- One **root solution** `Threadly.slnx` references all projects (so cross-service `Catalog.Sdk` references resolve). Logical layering is per-service; physical build is one solution.
- Use cases are **one class per use case**, named `<Verb><Noun>UseCase` with an `ExecuteAsync(...)` method (e.g. `CreateProductUseCase`). Keep them thin; push rules into Domain entities. The `Command`/`Query` record is the input.
- **`Handler`/`HandleAsync` is reserved for message-bus consumers** (integration-event handlers, e.g. `OrderPlacedHandler.HandleAsync`). Never name an application use case `*Handler`.
- **Validation:** FluentValidation validators live in Application (`<Command>Validator`), registered via `AddValidatorsFromAssemblyContaining<>`, and invoked **inside the use case** with `ValidateAndThrowAsync`. A thrown `ValidationException` is mapped to an RFC7807 **400** by `Shared.Telemetry.ValidationExceptionHandler` (registered in each Api). Reuse `Shared.Kernel.Persistence.StringLengths` for max-length rules so input limits match column capacity.
- Repository interfaces are **named for intent** (`IProductRepository`), return Domain types or Application DTOs — never EF/`IQueryable` leaking outward.
- Async all the way; `CancellationToken` flows through use cases and repositories.
- Migrations applied on startup in dev; via an init Job in-cluster.
- **Messaging reliability (transparent to the app):** Kafka is at-least-once; we get exactly-once *effect* via a **transactional outbox** + **inbox dedup** — but the application is **unaware** of both. A producer use case calls `IIntegrationEventPublisher.Publish(evt)` and a SaveChanges interceptor writes the outbox row in the same transaction; a consumer handler only applies the effect and a transactional inbox processor dedups + commits it. The plumbing lives in `Shared.Messaging` (core) + `Shared.Messaging.Postgres` (EF stores/interceptor/processor); services just `AddPostgresOutbox<TContext>()` / `AddPostgresInboxConsumer<TEvent,THandler,TContext>()`. Never implement an outbox/inbox in a service. The outbox dispatcher uses `FOR UPDATE SKIP LOCKED` (safe at any replica count); consumers run warm (`minReplicaCount: 1`). See **[docs/messaging.md](./docs/messaging.md)**.
- **Integration tests run at the controller/consumer level** — drive the real HTTP pipeline via `WebApplicationFactory<Program>` (or the real message consumer), never repositories directly. Use a **real datastore via Testcontainers** (Postgres/Redis/Kafka) and **fake auth** via a `Test` authentication scheme (`X-Test-User`/`X-Test-Roles`) so `[Authorize]`/`Admin` are genuinely exercised without Keycloak. See **[docs/testing.md](./docs/testing.md)**.
- **No unbounded string columns.** Every string column has a max length, sized from `Shared.Kernel.Persistence.StringLengths` (`Tiny` 16, `Short` 64, `Medium` 256, `Long` 1024, `VeryLong` 4000) — never a magic number. Each `DbContext` also sets a default in `ConfigureConventions` (`Properties<string>().HaveMaxLength(StringLengths.Medium)`) so any unconfigured string is still bounded; per-property `HasMaxLength(...)` overrides it.

---

## Commands

```bash
# build / test (from repo root) — .NET 10 uses the new .slnx solution format
dotnet build Threadly.slnx
dotnet test  Threadly.slnx

# EF migrations (run from the service folder; needs: dotnet tool install -g dotnet-ef)
dotnet ef migrations add <Name> -p src/Catalog.Infrastructure -s src/Catalog.Api
dotnet ef database update      -p src/Catalog.Infrastructure -s src/Catalog.Api

# run one service locally
dotnet run --project apps/catalog-service/src/Catalog.Api

# repack shared libs to the local feed after changing them (then rebuild)
pwsh scripts/pack-shared.ps1
# publish shared libs to GitHub Packages (needs GITHUB_USER + GITHUB_TOKEN env vars)
pwsh scripts/publish-shared.ps1
```

---

## Environment status (2026-06-24)

Host is **Windows** (Docker Desktop, kubectl, .NET 10 present). Still to install when we reach the platform phase:
- A **WSL2 Ubuntu distro** (`wsl --install -d Ubuntu`) — preferred dev shell; bash scripts target it.
- **git**, **kind**, **helm**, and `dotnet-ef` tool.

> Performance note: once Ubuntu/WSL2 is in place, keep the working copy on the **native Linux filesystem** (`~/threadly`), not `/mnt/...`, for fast Docker/EF/kind I/O.
