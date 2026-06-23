# "Threadly" — a Cloud-Native Clothing Shop (microservices lab)

A **real, simple-domain** e-commerce product (a clothing shop) built as microservices, used to gain hands-on experience with **K8s, containers, EFK, Grafana/Prometheus/OpenTelemetry, Tekton, GitHub Actions, ArgoCD, and Kong**.

> The domain is real but deliberately small. It's rich enough to justify multiple services, a cache, a message broker, and databases — which is exactly what makes the platform tooling meaningful — without becoming a months-long app build.

---

## 1. The domain (clothing shop)

Customer journey we support end-to-end:

1. Browse the **catalog** of clothes (T-shirts, jeans… each with sizes, price, stock).
2. Add items to a **basket**.
3. **Checkout** → an order is created, stock is reserved.

### Service decomposition

| Service             | Responsibility                                  | Store        | Talks to |
|---------------------|-------------------------------------------------|--------------|----------|
| **catalog-service** | Product catalog: list/get products, sizes, price| Postgres     | — |
| **basket-service**  | Per-user cart: add/remove/view, clear on checkout| Redis        | catalog (price check) |
| **ordering-service**| Checkout: validate basket, create order, emit event| Postgres   | catalog, basket; publishes `OrderPlaced` |
| **inventory-service**| Stock levels; consumes `OrderPlaced`, decrements stock| Postgres | (consumer only) |

This gives you the patterns interviewers actually probe on:
- **DB-per-service** (separate Postgres databases for catalog/ordering/inventory; Redis for basket).
- **Synchronous REST** (ordering → catalog/basket) **and async messaging** (ordering → Kafka → inventory).
- A **distributed trace** that crosses both an HTTP hop *and* a message-queue hop — the impressive OTel demo.

> Auth is intentionally out of scope as a service — **Kong's key-auth plugin** stands in for "authenticated API," which is the realistic gateway pattern anyway.

---

## 2. What you'll build (architecture)

```
   browser / curl
        │
        ▼
 ┌──────────────────────────────────────────────┐
 │ Kong (API Gateway + Ingress)                 │
 │  /catalog  /basket  /orders                  │
 │  plugins: rate-limit, key-auth, prometheus   │
 └───┬─────────────┬───────────────┬────────────┘
     ▼             ▼               ▼
┌─────────┐  ┌──────────┐   ┌──────────────┐
│ catalog │◄─┤  basket  │   │   ordering   │
│ (Postgres) │ (Redis)  │   │  (Postgres)  │
└────┬────┘  └──────────┘   └──────┬───────┘
     ▲  price check ───────────────┘  │ publishes OrderPlaced
     │                                ▼
     │                         ┌─────────────┐    OrderPlaced     ┌────────────┐
     └─────────────────────────┤    Kafka    ├───────────────────►│ inventory  │
                               └─────────────┘                    │ (Postgres) │
                                                                  └────────────┘
 OBSERVABILITY (all .NET services + Kong instrumented):
   OTel SDK ─► OTel Collector ─► Tempo (traces, in Grafana)
                              └─► Prometheus ─► Grafana (metrics + dashboards + alerts)
   stdout logs ─► Fluent Bit (DaemonSet) ─► Elasticsearch ─► Kibana          (the EFK stack)

 DELIVERY:
   git push ─► GitHub Actions (build/test, push image→GHCR, bump tag in /deploy)
   /deploy   ◄── ArgoCD watches & syncs (GitOps) ──► cluster
   Tekton (in-cluster) reproduces the build/push pipeline (learn both CI models)
```

---

## 3. Tech & version choices

| Concern         | Choice                              | Why |
|-----------------|-------------------------------------|-----|
| Cluster         | **kind** (multi-node)               | Free, fast reset, runs in Docker |
| Services        | **.NET 10** MVC controllers ×4      | Your main language; strong OTel + Prometheus support |
| Front-end       | **React + Vite** (static, served via Kong) | Industry-standard SPA; single-origin through the gateway; visual ref [elise.vn](https://elise.vn/) — see `docs/ui-design.md` |
| API design      | **Contract-first doc** (`docs/api-contract.md`) | Lock endpoints/DTOs before coding; services + SDKs + UI all match it |
| Catalog/Order/Inv DB | **Postgres** (one instance, DB-per-service) | Realistic, light, easy seed |
| Basket store    | **Redis**                           | Realistic cart cache |
| Messaging       | **Apache Kafka**                    | Industry-standard event streaming; `Confluent.Kafka` client; high learning value (heavier than RabbitMQ, but you have the RAM) |
| Gateway         | **Kong Ingress Controller** (Helm)  | The Kong requirement; K8s CRDs + plugins; per-tenant host routing + `jwt` validation |
| Identity        | **Keycloak**, realm-per-tenant      | OIDC (PKCE) login; services validate the RS256 JWT in-process (JwtBearer); Kong routes |
| Multi-tenancy   | **DB-per-tenant, deployment stamp** | Tenant = namespace + DBs + realm; services are tenant-unaware (see `docs/multi-tenancy.md`) |
| Metrics         | **kube-prometheus-stack** (Helm)    | Prometheus + Grafana + alertmanager in one chart |
| Tracing         | **OTel Collector → Tempo**          | Keeps traces in Grafana (single pane) |
| Logging         | **Elasticsearch + Fluent Bit + Kibana** | The EFK stack |
| CI (cloud)      | **GitHub Actions → GHCR**           | Free, integrated registry |
| CI (in-cluster) | **Tekton** Pipelines + Triggers     | K8s-native CI model |
| CD              | **ArgoCD** (app-of-apps)            | The GitOps standard |

> EFK note: requirement says *Fluentd*; **Fluent Bit** fills the same "F" role with less memory. Swap the DaemonSet if you specifically want "Fluentd" on the resume.

---

## 4. Resources — you're fine

With **32 GB RAM** you can run the entire stack concurrently. Still smart practice: single-replica Helm values and modest resource requests (provided in the scaffold) so the cluster schedules cleanly. No need to tear stacks down between phases.

---

## 5. Repo layout (what I'll scaffold)

```
Sample/
├─ apps/
│  ├─ catalog-service/      # layered (see §5b); EF Core code-first(Postgres) + OTel
│  ├─ basket-service/       # layered; Redis + OTel
│  ├─ ordering-service/     # layered; Postgres + Kafka publish + OTel; uses Catalog.Sdk, Basket.Sdk
│  ├─ inventory-service/    # layered; Postgres + Kafka consume + OTel
│  └─ shared/               # shared OTel/telemetry setup, base classes, messaging abstractions
├─ deploy/                  # GitOps source of truth (ArgoCD watches this)
│  ├─ apps/                 # Deployment/Service/Kong Ingress per service
│  ├─ infra/                # Postgres, Redis, Kafka (Strimzi operator or Bitnami chart, KRaft mode) Helm values
│  ├─ kong/                 # Kong install + plugins (rate-limit, key-auth, prometheus)
│  ├─ observability/        # OTel Collector, Tempo, kube-prometheus values, EFK
│  └─ argocd/               # app-of-apps + Application CRs
├─ ci/
│  ├─ github/               # .github/workflows/*.yml (build/test/push, manifest bump)
│  └─ tekton/               # Tasks, Pipeline, Trigger, PipelineRun
├─ scripts/                 # cluster-up ... teardown (idempotent)
└─ README.md                # the runbook you follow
```

---

## 5b. .NET architecture (per service)

Clean Architecture layering with a published SDK. Every service is one solution shaped like:

```
catalog-service/
├─ src/
│  ├─ Catalog.Domain/                # Entities (Product), value objects, domain events. No external deps.
│  ├─ Catalog.Application.Contracts/  # Repository/UoW interfaces, DTOs, Command/Query records.
│  ├─ Catalog.Application/            # Use cases (<Verb><Noun>UseCase + ExecuteAsync), FluentValidation validators, DI.
│  ├─ Catalog.Infrastructure/         # EF Core DbContext + code-first migrations, repo impls, Kafka, Redis.
│  ├─ Catalog.Api/                    # MVC controllers (thin), DI composition root, OTel wiring, Dockerfile.
│  └─ Catalog.Sdk/                    # PUBLIC: typed client (CatalogClient over HttpClient) + wire contracts.
└─ tests/
   └─ Catalog.UnitTests/
```

**Dependency rule (inward only):** `Application.Contracts → Domain`; `Application → Application.Contracts`; `Infrastructure → Application.Contracts + Domain` (implements ports, does *not* reference Application); `Api → Application + Infrastructure` (composition root only). `Sdk` is standalone (contracts + thin client) so **other services reference it without dragging in Domain/Infrastructure**.

- **EF Core code-first:** entities in Domain, `DbContext` + `IEntityTypeConfiguration<>` in Infrastructure, migrations generated per service, applied on startup in dev (and/or via an init job in-cluster).
- **SDK pattern:** `ordering-service` adds project/package references to `Catalog.Sdk` and `Basket.Sdk`. Each SDK ships an `AddCatalogClient(...)` DI extension that registers a typed `HttpClient` with the gateway/service base address + resilience (Polly) and OTel propagation built in.
- **Shared libs (`apps/shared/`), split by concern** to avoid a catch-all junk drawer and transitive-dep leakage:
  - `Shared.Kernel` (zero deps) — `StringLengths`, `Result<T>`, paging, integration-event interfaces; safe for any layer.
  - `Shared.Telemetry` (OTel + ASP.NET) — `AddObservability`, `ValidationExceptionHandler`; referenced by Api only.
  - `Shared.Messaging` (Confluent.Kafka) — producer/consumer base + event envelope + trace propagation; referenced by publisher/consumer Infra only.

---

## 6. Day-by-day plan

### Day 0 — Prereqs (~1 hr, night before)
- Install: Docker, **kind**, **kubectl**, **helm**, **.NET 10 SDK**, `k9s` (optional, big QoL).
- `kind create cluster` with a config mapping host ports 80/443 (for Kong).
- `kubectl get nodes` is green.

### Build order (API-first)
**① Lock the API contract** (`docs/api-contract.md` — done) → **② implement the 3 remaining services** (basket, ordering, inventory) to match, hand-writing each `*.Sdk` → **③ build the React UI** against the same contract, through Kong. catalog-service is already the reference implementation.

### Day 1 AM — Domain services + data + containers
1. Build the four .NET services (MVC controllers, EF Core/Redis/Kafka clients, `/healthz`) per `docs/api-contract.md`.
2. Seed the catalog with ~10 clothing products.
3. Multi-stage Dockerfiles; run the whole thing locally via **docker compose** (Postgres + Redis + Kafka + 4 services) to prove the happy path: browse → add to basket → checkout → stock drops.
4. **Checkpoint:** checkout works locally end-to-end.

### Day 1 midday — Onto kind + Kong
1. Deploy infra (Postgres/Redis/Kafka) and the 4 services to kind.
2. `helm install` Kong Ingress Controller; routes `/catalog`, `/basket`, `/orders`.
3. Add **rate-limit** + **key-auth** plugins on the `/orders` route.
4. **Checkpoint:** full journey works through `curl localhost/...`; protected route needs a key; flooding triggers 429.

### Day 1 PM — Observability (the big one)
1. **Metrics:** kube-prometheus-stack → Grafana. Kong Prometheus plugin + scrape .NET `/metrics`.
2. **Traces:** OTel SDK in all services → OTel Collector → Tempo. View a checkout trace that spans `ordering → catalog (HTTP)` **and** `ordering → Kafka → inventory (async)`.
3. **Logs:** Elasticsearch + Fluent Bit DaemonSet + Kibana; find a checkout's logs in Kibana.
4. **Checkpoint:** one checkout = a metric, a multi-hop trace, and correlated logs (three pillars).

### Day 2 AM — CI with GitHub Actions
1. Push repo to GitHub.
2. Matrix workflow: per service → restore → test → `docker build` → push to **GHCR** (tag = git SHA).
3. Job to bump image tags in `deploy/apps/` and commit (feeds GitOps).
4. **Checkpoint:** a push produces published images + updated manifests.

### Day 2 midday — CD with ArgoCD
1. `helm install` ArgoCD; app-of-apps `Application` pointed at `deploy/`.
2. ArgoCD auto-syncs the new tags from Day 2 AM → rolling update, no `kubectl apply`.
3. **Checkpoint:** end-to-end GitOps — `git push` → images built → ArgoCD deploys.

### Day 2 PM — Tekton + polish
1. Install Tekton Pipelines + Dashboard.
2. Recreate build/push as Tekton `Task`s + `Pipeline`; run a `PipelineRun`; (stretch) EventListener trigger.
3. Polish: a Grafana "shop overview" dashboard, an alert (e.g. checkout error rate), screenshots, clean READMEs.

---

## 7. Minimum viable path (if you slip)

Core that still covers every headline skill:
**kind → catalog + basket + ordering (skip inventory/Kafka) → Kong routes → Prometheus/Grafana → OTel traces → GitHub Actions → ArgoCD.**
Trim-first items: **inventory + Kafka**, then **EFK**, then **Tekton**. Each is a clean "phase 2" story.

---

## 8. Interview-readiness checklist (one story per item)

- [ ] **K8s/containers** — multi-node kind, multi-stage .NET Dockerfiles, Deployments/Services/Ingress, DB-per-service.
- [ ] **Microservices** — 4 services, sync REST + async Kafka events, Redis cache, separate datastores.
- [ ] **Kong** — Ingress Controller, rate-limit + key-auth plugins, metrics via Prometheus plugin.
- [ ] **Prometheus/Grafana** — kube-prometheus-stack, app + Kong metrics, a dashboard + an alert.
- [ ] **OpenTelemetry** — OTel SDK → Collector → Tempo; a trace spanning an HTTP hop *and* a queue hop.
- [ ] **EFK** — Fluent Bit → Elasticsearch → Kibana; queried real app logs.
- [ ] **GitHub Actions** — build/test/push to GHCR, then GitOps manifest bump.
- [ ] **ArgoCD** — app-of-apps GitOps reconciliation from `deploy/`.
- [ ] **Tekton** — in-cluster Tasks/Pipeline/Triggers; can compare to GitHub Actions.

---

## 9. Decisions

**Locked:**
- **Environment:** WSL2 + **bash** scripts. (Clone the repo *inside* the WSL2 filesystem, e.g. `~/threadly`, not `/mnt/g/...` — kind/Docker/EF are much faster on the native ext4 mount.)
- **.NET:** Clean Architecture layering (Domain/Application/Infrastructure/Api) + per-service **Sdk**, **EF Core code-first**.
- **Traces:** Tempo (single pane in Grafana).
- **Messaging:** Kafka + inventory in core from day one.
- **Registry:** GHCR.

**Still need from you (image paths + ArgoCD repoURL depend on these):**
1. **GitHub username/org** for the GHCR image path `ghcr.io/<owner>/threadly-*`.
2. **Repo public or private?** (Public = simplest GHCR + ArgoCD access; private needs an imagePullSecret + ArgoCD repo creds.)

I'll use `<owner>` placeholders if you'd rather fill them in later.

---

## 10. Scaffolding approach

Rather than dump 4 services × 5 projects at once, I'll **build `catalog-service` as the complete reference template** (all five layers, EF code-first migration, Sdk with typed client, Dockerfile, unit test), you sanity-check the pattern, then I replicate it across basket/ordering/inventory and move on to the platform layers. Faster to course-correct on one service than on four.
```
