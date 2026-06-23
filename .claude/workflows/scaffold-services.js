export const meta = {
  name: 'scaffold-services',
  description: 'Scaffold basket/ordering/inventory in PARALLEL (no .slnx edits), then add all to the solution and build/test with an auto-fix loop.',
  whenToUse: 'Build the three remaining Threadly services at once, following CLAUDE.md + catalog + the contract + the integration-test pattern.',
  phases: [
    { title: 'Scaffold', detail: 'parallel: 3 services (code only, no .slnx) + the React UI (apps/web, code only — Node not installed)' },
    { title: 'Integrate', detail: 'add all new projects to the solution, then build + test' },
    { title: 'Fix', detail: 'repair build/test failures, re-verify (up to 3x)' },
  ],
}

const SCAFFOLD_SCHEMA = {
  type: 'object',
  required: ['service', 'projects'],
  properties: {
    service: { type: 'string' },
    projects: { type: 'array', items: { type: 'string' } },
    notes: { type: 'string' },
  },
}
const VERIFY_SCHEMA = {
  type: 'object',
  required: ['ok'],
  properties: { ok: { type: 'boolean' }, summary: { type: 'string' }, errors: { type: 'string' } },
}
const UI_SCHEMA = {
  type: 'object',
  required: ['path'],
  properties: {
    path: { type: 'string' },
    runCommands: { type: 'array', items: { type: 'string' } },
    notes: { type: 'string' },
  },
}

const conventions = `AUTHORITATIVE: Read and obey CLAUDE.md. Read docs/api-contract.md (endpoints/DTOs — source of truth), docs/multi-tenancy.md (services are tenant-UNAWARE: one connection string from config, no tenant code), docs/messaging.md (outbox/inbox/idempotency), and docs/testing.md (integration-test pattern). Mirror apps/catalog-service EXACTLY for structure, naming, layering, thin controllers, <Verb><Noun>UseCase + ExecuteAsync, FluentValidation inside use cases, repository interfaces in *.Application.Contracts implemented in *.Infrastructure, the *.Sdk typed-client pattern, and Program wiring (AddObservability + AddPlatformAuth + UseAuthentication/UseAuthorization). Consume Shared.* ONLY as NuGet from the local feed (Threadly.Shared.Kernel/Telemetry/Auth/Caching/Messaging), never as project references. Target net10.0.`

const rules = `HARD RULES (parallel run — other agents are scaffolding sibling services concurrently):
- ONLY create/edit files under apps/<service>-service/.
- Do NOT touch Threadly.slnx. Do NOT run 'dotnet build Threadly.slnx' or 'dotnet test' (the Integrate phase does that after every service exists).
- You MAY 'dotnet new', 'dotnet add reference', 'dotnet add package' for your own projects. Cross-service references (e.g. ordering -> Basket.Sdk) are written by path even if that sibling is still being created — they resolve at the Integrate build, not now.
- Use the Admin policy (Shared.Auth PlatformAuth.AdminPolicy) for admin endpoints; [Authorize] for authenticated ones; leave public reads unauthenticated.`

const specs = [
  {
    name: 'basket',
    detail: `Redis-backed cart (NO EF Core). Use Threadly.Shared.Caching ICacheStore as the store (key by the caller's user id from Shared.Auth ICurrentUser). Endpoints per contract: GET /baskets/me, PUT /baskets/me/items, DELETE /baskets/me/items/{productId}?size=, DELETE /baskets/me (all authenticated). On add, resolve price+name via Catalog.Sdk (add a project reference to apps/catalog-service/src/Catalog.Sdk and call AddCatalogClient). Publish a Basket.Sdk (BasketClient + BasketResponse/AddItemRequest contracts + AddBasketClient extension) mirroring Catalog.Sdk. Projects: Basket.Domain, Basket.Application.Contracts, Basket.Application, Basket.Infrastructure (ICacheStore-backed repo + Catalog.Sdk), Basket.Api, Basket.Sdk; tests/Basket.UnitTests (+ an integration test following docs/testing.md, adapted to a Redis Testcontainer). NO Worker (no messaging).`,
  },
  {
    name: 'ordering',
    detail: `Postgres (EF Core code-first), tenant-unaware (connection string from config like catalog). Endpoints: POST /orders (checkout: read the caller's basket via Basket.Sdk, validate products via Catalog.Sdk, persist Order, enqueue OrderPlaced to the OUTBOX in the same DB transaction, clear the basket), GET /orders/{id}, GET /orders (caller's). Use Threadly.Shared.Messaging: implement IOutbox + IOutboxStore over the DbContext (OutboxMessage EF table + migration). Add a SEPARATE Ordering.Worker project (dotnet new worker) that hosts the OutboxDispatcher (publishes outbox -> Kafka topic threadly.order-placed). The OrderPlaced event payload = { orderId, userId, lines:[{ productId, size, quantity }] }. Project-reference apps/catalog-service/src/Catalog.Sdk and apps/basket-service/src/Basket.Sdk. Projects: Ordering.Domain, Ordering.Application.Contracts, Ordering.Application, Ordering.Infrastructure, Ordering.Api, Ordering.Sdk, Ordering.Worker; tests/Ordering.UnitTests (+ integration test per docs/testing.md with a Postgres Testcontainer).`,
  },
  {
    name: 'inventory',
    detail: `Postgres (EF Core code-first), tenant-unaware. Stock tracked per SKU = (productId, size). Endpoints: GET /inventory/{productId} (stocks per size), GET /inventory?productIds=a,b, POST /inventory/{productId}/adjust (Admin only). Add a SEPARATE Inventory.Worker (dotnet new worker) hosting a Threadly.Shared.Messaging KafkaConsumerService<OrderPlaced> on topic threadly.order-placed. Define inventory's OWN OrderPlaced consumer DTO matching the wire shape { orderId, userId, lines:[{ productId, size, quantity }] } (do NOT reference ordering's projects). Consumer is idempotent: implement IInboxStore over the DbContext (InboxMessage table); skip seen eventId, else decrement (productId,size) by quantity AND record the eventId in one transaction. Projects: Inventory.Domain, Inventory.Application.Contracts, Inventory.Application, Inventory.Infrastructure, Inventory.Api, Inventory.Sdk, Inventory.Worker; tests/Inventory.UnitTests (+ integration test per docs/testing.md with a Postgres Testcontainer).`,
  },
]

phase('Scaffold')

const uiPrompt = `Scaffold the Threadly storefront — a React + Vite + TypeScript SPA in apps/web — per docs/api-contract.md (endpoints/DTOs) and docs/ui-design.md (elise.vn aesthetic + the front-end auth mechanics).

Node IS installed at C:\\Program Files\\nodejs, but the shell PATH may be stale — before ANY npm/node command run (PowerShell): $env:PATH = 'C:\\Program Files\\nodejs;' + $env:PATH

Implement:
- Vite + React + TypeScript + React Router.
- A single shared Axios instance: request interceptor attaches 'Authorization: Bearer <access_token>' from the OIDC user; response interceptor on 401 attempts one silent renew then logs out.
- Auth via react-oidc-context (+ oidc-client-ts): OIDC authority from the subdomain (https://<keycloak>/realms/<tenant-from-host>), client_id threadly-web, PKCE, automaticSilentRenew; a <RequireAuth> guard (signinRedirect when unauthenticated); auto-logout when refresh fails (onSilentRenewError -> removeUser + redirect). Use the /me endpoints for cart/orders.
- A typed API client per docs/api-contract.md (products, baskets/me, orders, inventory) over the shared axios instance; base URL from VITE_API_BASE_URL (single origin via Kong); OIDC settings from env.
- Pages: Home (hero + category tiles + 4-col product grid from GET /products), Product (GET /products/{id} + size selector + add-to-cart + optional stock badge from GET /inventory/{id}), Cart (GET /baskets/me + update/remove), Checkout (POST /orders -> confirmation via GET /orders/{id}). Public browse; cart/checkout/orders behind <RequireAuth>.
- Style per docs/ui-design.md tokens (white/charcoal base, muted earth accents, red/coral for SALE only, centered-logo header, multi-column footer). Plain CSS / CSS-modules is fine; SALE badges are cosmetic (no compareAtPrice in the contract).

VERIFY: run 'npm install' then 'npm run build' (after prepending the node path). Fix until the build is clean.

Constraints: ONLY create files under apps/web/. Do NOT touch Threadly.slnx or any dotnet project; do NOT run dotnet.
Return: the app path, whether 'npm run build' succeeded, the run commands (install / dev / build), and notes.`

const work = await parallel([
  ...specs.map(spec => () =>
    agent(
      `Scaffold the **${spec.name}-service** in the Threadly monorepo (repo root = cwd).\n\n${conventions}\n\nSERVICE: ${spec.detail}\n\n${rules}\n\nReturn the created project paths.`,
      { label: `scaffold:${spec.name}`, phase: 'Scaffold', agentType: 'general-purpose', schema: SCAFFOLD_SCHEMA },
    )),
  () => agent(uiPrompt, { label: 'scaffold:web', phase: 'Scaffold', agentType: 'general-purpose', schema: UI_SCHEMA }),
])
const scaffolded = work.slice(0, specs.length)
const ui = work[specs.length]

log(`Scaffolded ${scaffolded.filter(Boolean).length}/${specs.length} services + UI(${ui ? 'built' : 'failed'}). Integrating .NET into the solution…`)

phase('Integrate')
let verify = await agent(
  `All three services (basket, ordering, inventory) have been scaffolded under apps/*-service/ but are NOT yet in Threadly.slnx. Do this:
1. Add EVERY new project (all src/* and tests/* .csproj under apps/basket-service, apps/ordering-service, apps/inventory-service) to Threadly.slnx via 'dotnet sln Threadly.slnx add ...'.
2. Run 'dotnet build Threadly.slnx -c Debug', then 'dotnet test Threadly.slnx' (unit tests; integration tests may be skipped/fail if Docker images are slow — note that separately, don't treat a Testcontainers/Docker timeout as a code failure).
Report ok=true only if the build succeeds and unit tests pass. Put key compiler/test errors verbatim into 'errors'.`,
  { label: 'integrate', phase: 'Integrate', agentType: 'general-purpose', schema: VERIFY_SCHEMA },
)

let attempts = 0
while (verify && !verify.ok && attempts < 3) {
  attempts++
  phase('Fix')
  await agent(
    `The Threadly.slnx build/test is failing after scaffolding basket/ordering/inventory. Fix the issues while obeying CLAUDE.md and mirroring catalog-service; do not weaken the architecture to make it pass. Ignore Testcontainers/Docker-only failures. Errors:\n${verify.errors ?? verify.summary ?? ''}`,
    { label: `fix#${attempts}`, phase: 'Fix', agentType: 'general-purpose' },
  )
  verify = await agent(
    `Re-run 'dotnet build Threadly.slnx -c Debug' and 'dotnet test Threadly.slnx'. Report ok and any remaining errors verbatim (ignore Docker/Testcontainers-only failures).`,
    { label: `reverify#${attempts}`, phase: 'Integrate', agentType: 'general-purpose', schema: VERIFY_SCHEMA },
  )
}

return { services: scaffolded.filter(Boolean).map(s => s?.service), verified: verify?.ok ?? false, verify }
