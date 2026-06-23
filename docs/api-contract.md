# Threadly — API Contract (v1)

**Source of truth** for every service's HTTP surface and the `OrderPlaced` event. Services are implemented code-first to match this; each `*.Sdk` hand-mirrors its service's contract. Change this doc *before* changing an endpoint.

> Status: `catalog` reflects what's built. `basket` / `ordering` / `inventory` are the design to implement next.

---

## Conventions

- **Transport:** JSON over HTTP, **camelCase** properties. `application/json`.
- **IDs:** product/order ids are GUIDs (string).
- **Identity & tenant:** the caller is the JWT `sub` (Keycloak) — endpoints use **`/me`**, never a `userId` path/body param. **Tenant is implicit** in the stamp/host you call (e.g. `shopa.threadly.local`), never a field. See [multi-tenancy.md](./multi-tenancy.md).
- **Auth:** each service validates the Keycloak realm JWT **in-process** (ASP.NET `JwtBearer` via `Shared.Auth`) — `sub`→user id, `realm_access.roles`→roles; `ICurrentUser` exposes it. Kong routes and passes the `Authorization` header through. Service-to-service calls forward the caller's token (`AddBearerForwarding`). Admin operations require realm role `admin`.
- **Errors:** RFC7807. Validation failures → **400** `ValidationProblemDetails` (`{ title, status, errors: { field: [msgs] } }`), produced by `Shared.Telemetry.ValidationExceptionHandler`. Not-found → **404**. Unhandled → **500** problem+json.
- **Paging (list endpoints):** query `page` (1-based, default 1) + `pageSize` (default 20, max 100). v1 returns a bare JSON array; a `PagedResult<T>` envelope is a later refinement.
- **Money:** `price`/`unitPrice` are decimals; `currency` is a 3-letter ISO code (e.g. `USD`).

---

## Gateway (Kong) — public path routing

The UI talks only to Kong; Kong path-routes to the upstream service (service paths == public paths, no prefix rewriting):

Routing is **per-tenant by Host** (`shopa.threadly.local` → that tenant's stamp), then path-routed to the upstream (service paths == public paths). Kong's **`jwt` plugin** validates the tenant realm's RS256 token at the edge.

| Public path           | Upstream service   | Auth |
|-----------------------|--------------------|------|
| `/products`, `/products/*`   | catalog-service   | reads public; `POST` requires `admin` |
| `/baskets/*`          | basket-service     | authenticated (any logged-in user) |
| `/orders`, `/orders/*`| ordering-service   | authenticated |
| `/inventory/*`        | inventory-service  | reads public; `adjust` requires `admin` |

Cross-service calls inside the cluster go **service→service via the `*.Sdk`** (typed client to the target's in-cluster DNS), never through Kong.

---

## catalog-service  (Postgres)  — *built*

| Method | Path | Body | Success | Errors |
|---|---|---|---|---|
| GET | `/products?category=&page=&pageSize=` | — | 200 `ProductResponse[]` | — |
| GET | `/products/{id}` | — | 200 `ProductResponse` | 404 |
| POST | `/products` | `CreateProductRequest` | 201 `{ id }` (Location) | 400 |

```jsonc
ProductResponse      { id, name, description, category, price, currency, sizes: string[] }
CreateProductRequest { name, description, category, price, currency, sizes: string[] }
```

---

## basket-service  (Redis)  — *to build*

Basket is keyed by the caller (`sub` from the token). On add, the service resolves price/name from **Catalog.Sdk**.

| Method | Path | Body | Success | Errors |
|---|---|---|---|---|
| GET | `/baskets/me` | — | 200 `BasketResponse` (empty if none) | 401 |
| PUT | `/baskets/me/items` | `AddItemRequest` | 200 `BasketResponse` | 400, 404 (unknown product) |
| DELETE | `/baskets/me/items/{productId}?size=` | — | 200 `BasketResponse` | 404 |
| DELETE | `/baskets/me` | — | 204 | — |

```jsonc
AddItemRequest  { productId, size, quantity }
BasketResponse  { userId,
                  items: [{ productId, productName, size, unitPrice, currency, quantity, lineTotal }],
                  total }
```

---

## ordering-service  (Postgres)  — *to build*

Checkout reads the basket via **Basket.Sdk**, validates products via **Catalog.Sdk**, persists the order, clears the basket, and publishes **`OrderPlaced`** to Kafka.

| Method | Path | Body | Success | Errors |
|---|---|---|---|---|
| POST | `/orders` | — (caller's basket); **`Idempotency-Key` header required** | **201** new (Location) / **200** replay | 400 (empty basket / missing key) |
| GET | `/orders/{id}` | — | 200 `OrderResponse` | 404 (or not caller's) |
| GET | `/orders` | — | 200 `OrderResponse[]` (caller's orders) | — |

**Idempotent checkout:** the client sends an `Idempotency-Key` header per attempt; the same key returns the original order (200) instead of a duplicate (first create = 201) — safe against retries/double-submit. The basket is also cleared reliably by basket-service consuming `OrderPlaced`, so a failed synchronous clear can't strand the cart.

```jsonc
// checkout takes no body — user = token sub (+ Idempotency-Key header), basket fetched via Basket.Sdk
OrderResponse   { id, userId, status, placedAt,
                  lines: [{ productId, productName, size, unitPrice, quantity, lineTotal }],
                  total }
// status: "Placed" | "Cancelled"
```

---

## inventory-service  (Postgres)  — *to build*

Stock is tracked per **SKU = (productId, size)**. Consumes `OrderPlaced` and decrements; exposes read + admin adjust.

| Method | Path | Body | Success | Errors |
|---|---|---|---|---|
| GET | `/inventory/{productId}` | — | 200 `InventoryResponse` | 404 |
| GET | `/inventory?productIds=a,b,c` | — | 200 `InventoryResponse[]` | — |
| POST | `/inventory/{productId}/adjust` | `AdjustStockRequest` | 200 `InventoryResponse` | 400 |

```jsonc
InventoryResponse  { productId, stocks: [{ size, available }] }
AdjustStockRequest { size, delta }   // delta may be negative
```

---

## Integration event — `OrderPlaced` (Kafka)

- **Topic:** `threadly.order-placed`
- **Producer:** ordering-service (on successful checkout)
- **Consumer:** inventory-service (decrements `(productId, size)` by `quantity`)
- Wrapped in the standard envelope defined by `Shared.Messaging`:

```jsonc
{
  "eventId":    "guid",
  "type":       "OrderPlaced",
  "occurredAt": "2026-06-24T12:00:00Z",
  "data": {
    "orderId": "guid",
    "userId":  "string",
    "lines":   [{ "productId": "guid", "size": "M", "quantity": 2 }]
  }
}
```

Consumers are **idempotent** by `eventId` (an event may be redelivered).

---

## UI (React + Vite) — flows it must support

1. **Browse** — `GET /products` (+ `?category=`), `GET /products/{id}`.
2. **Cart** — `PUT /baskets/{userId}/items`, `GET /baskets/{userId}`, remove/clear.
3. **Checkout** — `POST /orders` (key-auth), then `GET /orders/{id}` for confirmation.
4. **(optional) Stock badge** — `GET /inventory/{productId}` on the product page.

The UI is served as static assets and calls the API **through Kong** (single origin), so CORS stays simple.
