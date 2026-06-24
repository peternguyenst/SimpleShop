# Threadly — Platform Rebuild Lab

A hands-on guide to **rebuild the cloud-native platform** for Threadly from a fresh clone. The .NET app design (Clean Architecture, CQRS, messaging patterns) is **deliberately not covered** — you know it. This is about the *platform*: kind, container builds, Kong, Kafka-on-k8s, Keycloak/edge-auth, observability, CI/CD, and the deployment-stamp multi-tenancy.

**How to use this:** sections **§0–§7 are pre-built and verified** in this repo (you can follow them to reproduce, or just read to understand). **§8–§9 are yours to build** (observability + CI/CD) — that's where the real muscle is. §10 is conceptual.

> **Shell note (you'll hit this constantly):** tools installed *after* your terminal opened won't be on `PATH`. Prepend them:
> ```powershell
> $env:PATH = "$env:USERPROFILE\scoop\shims;C:\Program Files\Docker\Docker\resources\bin;C:\Program Files\Git\cmd;C:\Program Files\nodejs;" + $env:PATH
> ```

---

## What's running right now (snapshot)

- Cluster `kind-threadly` (1 control-plane + 2 workers).
- ns **`shopa`** (the tenant stamp): `catalog`, `basket`, `ordering`, `inventory` + 3 workers (`ordering-worker`, `inventory-worker`, `basket-worker`), `postgres` (3 DBs), `redis`, `kafka`, `web`.
- ns **`kong`**: the gateway on `localhost:80`.
- ns **`identity`**: Keycloak (realm `shopa`).
- **Re-verify the e2e:** `pwsh scripts/seed-inventory.ps1` (stock is ephemeral — re-seed after any inventory-pod restart), then `cd e2e; npm test`.

---

## §0 — Prereqs & the shared-package model  *[pre-built]*

**Tools:** Docker Desktop, `kind`, `helm`, `kubectl`, .NET 10 SDK, Node, `git`. (`kubectl` ships with Docker Desktop; `kind`/`helm` via `scoop install kind helm`.)

**The `Shared.*` packages are NuGet, not project references.** They live outside `Threadly.slnx` and are consumed as `Threadly.Shared.*` from a **local feed**:
- `nuget.config` registers `threadly-local` → `./nuget-local`.
- `scripts/pack-shared.ps1` packs each `apps/shared/Shared.*` into `./nuget-local` (and clears the cached copy so the same `1.0.0` refreshes).

```powershell
& .\scripts\pack-shared.ps1          # after ANY change to a Shared.* lib, then rebuild
dotnet build Threadly.slnx           # 0 warnings (TreatWarningsAsErrors is on)
dotnet test  Threadly.slnx           # 69 tests (39 unit + 30 integration via Testcontainers)
```
> **Gotcha:** integration tests need Docker (Testcontainers spins real Postgres/Redis/Kafka). `TreatWarningsAsErrors` is enforced repo-wide — a new warning fails the build.

---

## §1 — kind cluster  *[pre-built]*

```powershell
kind create cluster --name threadly --config deploy/cluster/kind-config.yaml
kubectl get nodes        # 3 Ready
```
`deploy/cluster/kind-config.yaml` labels the control-plane node `ingress-ready=true` and maps host **80/443 → that node**. **Why:** kind has no LoadBalancer; the only way external `http://localhost` traffic reaches the cluster is via those port-mappings, so Kong's proxy must run on that labeled node (see §4).

---

## §2 — Build & side-load images  *[pre-built]*

kind nodes can't pull `threadly/*` from a registry — you **side-load** local images:
```powershell
docker build -t threadly/catalog-api:dev -f apps/catalog-service/src/Catalog.Api/Dockerfile .   # context = repo ROOT
kind load docker-image threadly/catalog-api:dev --name threadly
```
Manifests use `imagePullPolicy: IfNotPresent` so k8s uses the side-loaded image.

The **Dockerfile pattern** (see `apps/catalog-service/src/Catalog.Api/Dockerfile`): copy `nuget.config` + `nuget-local/` + the sources, `dotnet restore`, `dotnet publish --no-restore`.
> **Gotchas we hit:** (1) forgetting `COPY nuget-local/` → restore can't find `Threadly.Shared.*`. (2) **Workers must use the `aspnet:10.0` base, not `runtime:10.0`** — they reference `Microsoft.AspNetCore.App` via `Shared.Telemetry`, so `runtime` crashes with "No frameworks found". (3) build context is the **repo root** (the feed + cross-service SDKs live above the service dir).

---

## §3 — The tenant stamp `shopa`  *[pre-built]*

A tenant = a namespace + its own DBs + (later) its own realm. Services are **tenant-unaware** — each gets one connection string via env (see `docs/multi-tenancy.md`).

```powershell
kubectl apply -f deploy/tenants/shopa/00-namespace.yaml
kubectl apply -f deploy/tenants/shopa/10-postgres.yaml   # one Postgres, 3 DBs
kubectl apply -f deploy/tenants/shopa/11-redis.yaml
kubectl apply -f deploy/tenants/shopa/12-kafka.yaml
kubectl apply -f deploy/tenants/shopa/{20-catalog,40-basket,50-ordering,60-inventory}.yaml
```
- **Postgres** (`10-postgres.yaml`): one instance hosts `shopa_catalog` / `shopa_ordering` / `shopa_inventory`. The image creates the first; an **initdb ConfigMap** (`create-extra-dbs.sql`) creates the other two on first init. Services connect with `ConnectionStrings__<Svc>Db=Host=postgres;...`.
- **Kafka** (`12-kafka.yaml`): single-node **KRaft** (`apache/kafka:3.7.0`, combined broker+controller, no ZooKeeper). Clients use `Kafka__Brokers=kafka:9092`; topics auto-create. The key env is `KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://kafka:9092` (must be the in-cluster Service DNS, or clients can't reconnect).
- **Service env** (see `50-ordering.yaml`): `MigrateOnStartup=true` (the **Api** migrates its DB; the **Worker** does not — it waits, crash-looping until the table exists, to avoid concurrent-migration races), `Services__Catalog__BaseAddress=http://catalog` (in-cluster service→service via SDK), `TENANT=shopa` (OTel label only).
> **Gotcha:** recreating Postgres (for the initdb change) while APIs are up makes them migrate against the about-to-be-wiped DB → restart the APIs once Postgres is stable.

---

## §4 — Kong gateway  *[pre-built]*

```powershell
helm repo add kong https://charts.konghq.com; helm repo update
helm upgrade --install kong kong/kong -n kong --create-namespace -f deploy/platform/kong/values.yaml --wait
```
`deploy/platform/kong/values.yaml`: proxy is **`ClusterIP`** (not LoadBalancer — kind can't fulfill an LB) and binds **`hostPort: 80/443`** with `nodeSelector: ingress-ready=true` + a control-plane toleration, so the proxy lands on the node carrying the kind port-mappings. Result: `http://localhost/...` reaches Kong.

Routes are plain `Ingress` (`ingressClassName: kong`, `konghq.com/strip-path: "false"` so the path passes through unchanged). The rate-limit plugin (`31-catalog-rate-limit.yaml`) is a `KongPlugin` (10/min) attached via the `konghq.com/plugins` annotation — Kong returns `429` at the edge.

```powershell
curl.exe http://localhost/products            # 200 through Kong
1..13 | % { curl.exe -s -o NUL -w "%{http_code} " http://localhost/products }   # 10x200 then 429
```
> **Gotcha (host-precedence):** a **host-specific** Ingress (`host: localhost`) out-ranks a **wildcard/hostless** one in Kong *regardless of path length*, so a `host: localhost` web Ingress shadowed `/products`. Fix: make the web Ingress **hostless** (`70-web.yaml`) so it sits at the same host-specificity as the API Ingresses, then Kong's path-length priority routes `/products` etc. to the services and `/` to the SPA.

---

## §5 — Keycloak + in-process JWT  *[pre-built]*

```powershell
kubectl create namespace identity
kubectl create configmap shopa-realm -n identity --from-file=deploy/platform/keycloak/shopa-realm.json
kubectl apply -f deploy/platform/keycloak/keycloak.yaml          # start-dev --import-realm
kubectl apply -f deploy/platform/keycloak/keycloak-ingress.yaml  # host keycloak.localhost
```
`shopa-realm.json`: realm `shopa`, public PKCE client `threadly-web` (+ direct grants for CLI testing), realm role `admin`, users `shopper`/`password` and `shopadmin`/`password`.

**Auth is validated in-process** (not at Kong): `Shared.Auth.AddPlatformAuth(config)` registers ASP.NET **JwtBearer** when `Keycloak:Authority` is set — maps `sub`→user id and `realm_access.roles`→role claims; falls back to a header scheme (so the `Test` auth in integration tests works). **Why not Kong-edge:** OSS Kong can't cleanly map JWT claims → `X-User-*` headers (enterprise/Lua), so each service validates the realm token itself; Kong just routes and passes the `Authorization` header.
> **Gotchas:** (1) **iss/JWKS** — the service reaches Keycloak in-cluster (`http://keycloak.identity:8080/realms/shopa`) but the browser-minted token's `iss` is `http://keycloak.localhost/...`; both are listed in `Keycloak__ValidIssuers` so either validates. (2) **service→service token forwarding** — ordering's `Basket.Sdk`/`Catalog.Sdk` must forward the caller's bearer (`Shared.Auth`'s `AddBearerForwarding()`), or the downstream call gets 401 and checkout 500s.

CLI smoke (proves the whole flow without a browser):
```powershell
pwsh scripts/seed-inventory.ps1     # also shows the password-grant token dance
```

---

## §6 — React UI through Kong  *[pre-built]*

`apps/web/Dockerfile` is a 2-stage build (`node:22` → `nginx:1.27`, SPA fallback in `nginx.conf`). Build + load + apply:
```powershell
# (build apps/web image, kind load threadly/web:dev)
kubectl apply -f deploy/tenants/shopa/70-web.yaml
```
The SPA's Vite env points the API at the same origin (`http://localhost`, single-origin via Kong) and OIDC at `http://keycloak.localhost/realms/shopa` (client `threadly-web`).
> **Gotcha:** the SPA route was `/products/:id` which collided with the catalog API path → renamed to **`/product/:id`** (singular). And checkout must send the **`Idempotency-Key`** header (the ordering API requires it).

---

## §7 — Playwright e2e  *[pre-built]*

```powershell
pwsh scripts/seed-inventory.ps1     # ensure stock > 0 first
cd e2e
npm install
npx playwright install chromium
npm test                            # 3/3 green
```
`e2e/playwright.config.ts` launches Chromium with **`--host-resolver-rules=MAP keycloak.localhost 127.0.0.1`** — so the OIDC redirect resolves **without editing the OS hosts file** (`localhost` resolves natively; Kong routes by Host header). `e2e/tests/shop.spec.ts` asserts: (1) browse, (2) unauth `/baskets/me` → 401, (3) **full purchase** — OIDC login → add to cart → checkout → poll until inventory **decrements** and the cart is **cleared** (the async Kafka `OrderPlaced` → inventory-worker + basket-worker).
> **Gotcha:** inventory stock is ephemeral — re-run the seed after an inventory-pod restart or test #3 can't observe a decrement. For *manual* browser use add `127.0.0.1 keycloak.localhost` to your hosts file.

---

## §8 — Observability  *[hands-on — you build it]*

The services already emit OTLP (`Shared.Telemetry.AddObservability`) — they just need a collector endpoint. **Your exercise:**

1. **OTel Collector → Tempo (traces).**
   ```powershell
   helm repo add grafana https://grafana.github.io/helm-charts; helm repo update
   helm install tempo grafana/tempo -n observability --create-namespace
   helm install otel-collector open-telemetry/opentelemetry-collector -n observability `
     --set mode=deployment   # configure an otlp receiver + otlp/tempo exporter
   ```
   Then add `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector.observability:4317` to each service Deployment's env and `kubectl rollout restart`. **Payoff:** do a checkout, open Grafana → Tempo, and watch one trace span the HTTP hop (ordering→basket/catalog) *and* the Kafka hop (ordering→inventory-worker).
2. **Metrics — kube-prometheus-stack.**
   ```powershell
   helm repo add prometheus-community https://prometheus-community.github.io/helm-charts; helm repo update
   helm install kps prometheus-community/kube-prometheus-stack -n monitoring --create-namespace
   ```
   Scrape Kong (`prometheus` plugin) + the services' `/metrics`; build a Grafana dashboard + an alert (e.g. checkout error rate).
3. **Logs — EFK.** Elasticsearch (single-node, small heap) + **Fluent Bit** (DaemonSet shipping container stdout) + Kibana. Query a checkout's logs across services in Kibana.

> Keep configs lean (single replicas, modest heap) — the cluster already runs the full app + Kafka.

---

## §9 — CI/CD  *[hands-on — you build it]*

1. **GitHub Actions → GHCR** (`.github/workflows/`): on push, `dotnet test`, build each image, push to `ghcr.io/peternguyenst/threadly-*`, then bump the image tag in `deploy/`. (Repo + a `write:packages` PAT — you already have the Packages setup from the `Shared.*` NuGet work.)
2. **ArgoCD (GitOps)**: `helm install argo-cd`, an app-of-apps `Application` pointed at `deploy/` so the cluster reconciles from git — push a tag bump, watch ArgoCD roll it out (no `kubectl apply`).
3. **Tekton** (in-cluster CI): re-create the build/push pipeline as `Task`s + `Pipeline` + an EventListener trigger — to compare the K8s-native model against GitHub Actions.

---

## §10 — Multi-tenancy recap  *[conceptual]*

`shopa` is one **deployment stamp** (namespace + DBs + realm), and services are tenant-unaware (one connection string from env). Onboarding tenant #2 (`shopb`) = stamp out the same set: create `shopb_*` DBs, a Keycloak realm `shopb`, the namespace + Deployments with `shopb` env, and a Kong route on `shopb.threadly.local`. The end-state is a **control plane** that does this automatically (Keycloak admin API + an ArgoCD `ApplicationSet` templated per tenant). See `docs/multi-tenancy.md` for the full design (compute=silo, DB-topology as a deployment knob, the deferred levers: pgbouncer, KEDA scale-to-zero of the Api tier, CDC/Debezium for the outbox at scale).
