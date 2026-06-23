# Threadly — Multi-tenancy & Auth design

Threadly is a **multi-tenant SaaS** using **database-per-tenant** realized as a **deployment stamp (silo)**: each tenant gets an isolated set of service instances + databases + a Keycloak realm. **Services are tenant-UNAWARE** — ordinary single-tenant apps configured by env (one connection string per instance). Multi-tenancy lives in the **platform** (K8s namespace-per-tenant + Kong host routing + Keycloak realm-per-tenant) and a **control plane** that stamps tenants out.

Built as **seams now / one tenant `shopa` / onboarding deferred**.

**Why silo:** strongest isolation (compute + data + identity), simplest app code (no per-request DB switching, no tenant filters to forget), clean blast radius + per-tenant scaling/versioning. **Cost:** more pods per tenant — a premium model, fine at our scale, and softened by KEDA scale-to-zero (below). Great K8s/GitOps learning (namespaces, ApplicationSets, host routing).

**Two orthogonal axes** (don't conflate them):

| Axis | Options | Decision |
|---|---|---|
| **Compute** | silo (deployment per tenant) ↔ pooled (one deployment serves all) | **silo** |
| **DB topology** | per-tenant databases on a shared cluster ↔ dedicated instance per tenant | **deferred deployment knob** |

DB-per-tenant is locked, so the topology choice exists regardless of compute. Because services only get a **connection string in env**, topology is invisible to code: default to per-tenant databases on a **shared Postgres cluster**; promote a hot tenant to a **dedicated instance** (perf-isolation + independent blast radius) by changing its env — no code change, mixable per tier. **Data-leak isolation holds either way** — an app connection to `shopa_catalog` cannot read another tenant's database.

---

## Core rule

**Services are not multi-tenant-aware.** A service instance reads **one** connection string from env and behaves like a single-tenant app. It never resolves a tenant or switches databases at runtime. The tenant boundary is the **deployment + database**, drawn by the platform — not application code.

What a service *does* know:
- **The caller** — `ICurrentUser` (`UserId` = `sub`, roles) from the Kong-validated JWT, via `Shared.Auth`. (This is auth, not tenancy; there are many users within one tenant.)
- **Its tenant label** — a static `TENANT=shopa` env value, surfaced only as an **OpenTelemetry resource attribute + log scope** so traces/logs are tagged by tenant. Not used in business logic.

---

## A tenant = a stamp

Provisioned per tenant (once, by hand for `shopa` now; by the control plane later):

- **K8s namespace** `tenant-shopa` with one Deployment per service. Each Deployment's env carries `ConnectionStrings__Db=…shopa_catalog…` (etc.), `TENANT=shopa`, and that tenant's realm/issuer for the gateway.
- **Databases** `shopa_catalog`, `shopa_ordering`, `shopa_inventory` (+ the tenant's Redis + Kafka topics). Each service migrates **its own single DB** on startup / via an init Job — normal single-tenant migration, no fan-out.
- **Keycloak realm** `shopa` + a public SPA client (`threadly-web`, Auth Code + PKCE).
- **Kong route**: host `shopa.threadly.local` → shopa's services; a `jwt` credential holding realm `shopa`'s RS256 key (matched by `iss`).
- **GitOps**: an **ArgoCD `ApplicationSet`** templated by tenant renders the whole stamp from one template — adding a tenant is a generator entry.

---

## Request flow

```
Browser (shopa.threadly.local)
  → React SPA ──OIDC PKCE──► Keycloak realm "shopa"   (login → RS256 JWT, iss=…/realms/shopa, sub=userId, roles)
  → API calls: Authorization: Bearer <jwt>
        ▼
  Kong  (route matched by Host = shopa.threadly.local → shopa namespace)
        • routes to the service; passes the Authorization header through (no edge auth plugin)
        ▼
  Service instance (already wired to shopa's DB via env)
        • Shared.Auth JwtBearer validates the realm JWT IN-PROCESS → ICurrentUser
          (sub → userId, realm_access.roles → roles); service→service calls forward the caller's token
        • uses its own env connection string (shopa_catalog) — no tenant logic
```

Services aren't publicly reachable (network policy); the only way in is Kong. Auth is validated **in-process** (JwtBearer against the realm), so Kong needs no edge auth plugin. Test fallback: when no `Keycloak:Authority` is configured, `Shared.Auth` falls back to a header scheme (integration tests authenticate via a `Test` scheme sending `X-User-*`).

---

## Seams now (code)

| Package (NuGet `Threadly.Shared.*`) | Holds | Note |
|---|---|---|
| `Shared.Auth` | `ICurrentUser`, role policies (`Admin`), `AddPlatformAuth(config)` (Keycloak JwtBearer), `AddBearerForwarding()` | validates the realm JWT in-process; forwards the caller's token on service-to-service calls; falls back to a header scheme when no authority is set (tests) |
| `Shared.Telemetry` | adds `tenant` resource attribute from `TENANT` env to OTel | tiny addition |

- **No `Shared.Tenancy`** — there is no per-request tenant routing. Services use standard env connection strings; **catalog-service is unchanged** on the data side.
- **Migrations**: each service migrates its single DB on startup (dev) / init Job (cluster). No tenant loop.

## Deferred (control plane / onboarding)

A control plane that stamps a new tenant end-to-end: create per-service DBs → migrate → seed; create the Keycloak realm + SPA client (admin API); add the ArgoCD `ApplicationSet` generator entry + Kong route/jwt credential. Today: done once, by hand, for `shopa`.

**Deferred levers** (named so we don't pretend they're free, but not built day one):
- **DB topology per tier** — shared cluster by default; promote a tenant to a dedicated instance via env only.
- **pgbouncer** in front of the shared cluster — the server-wide `max_connections` ceiling is the real shared-cluster constraint.
- **KEDA scale-to-zero** for the **`<Svc>.Api`** tier of idle tenants — reclaims the per-stamp idle pod floor (cold-start tradeoff). **`<Svc>.Worker`** (consumer/dispatcher) stays warm at `min=1` — see [messaging.md](./messaging.md).

## Local (single tenant `shopa`)

- hosts file: `127.0.0.1  shopa.threadly.local`. Kong route on that Host.
- Keycloak realm `shopa`. Services get `shopa_*` connection strings + `TENANT=shopa` via manifest/env.

## Impact on the API contract

- User comes from the token (`sub`) — `GET /baskets/me`, `GET /orders` (caller's orders). Tenant is implicit (which stamp/host you hit), never a path/body field.
- Admin endpoints (`POST /products`, `POST /inventory/{id}/adjust`) require realm role `admin`.
