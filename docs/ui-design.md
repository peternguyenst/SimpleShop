# Threadly — UI design brief

**Stack:** React + Vite, served as static assets, talks to the API **through Kong** (single origin → no CORS fuss). Consumes the contracts in [api-contract.md](./api-contract.md).

**Auth/tenant:** the app is reached per-tenant by subdomain (`shopa.threadly.local`); it logs in via **Keycloak OIDC (Auth Code + PKCE)** against that tenant's realm, then sends the Bearer token to the API. Cart/orders are the logged-in user's (`/me`). See [multi-tenancy.md](./multi-tenancy.md).

### Front-end auth mechanics (requirements)

Use **`react-oidc-context`** (wraps **`oidc-client-ts`**) — it does the PKCE flow, token storage, and **automatic silent renew**, and exposes auth state + events. Don't hand-roll token handling.

- **OIDC authority is tenant-derived:** `authority = https://<keycloak>/realms/<tenant-from-host>`, `client_id = threadly-web`, `response_type=code` (PKCE). One build serves every tenant; the realm comes from the subdomain.
- **Auto-attach token:** a single shared **Axios instance** with a *request interceptor* that injects `Authorization: Bearer <access_token>` from the current OIDC user. All API calls go through it — no per-call token wiring.
- **Auto refresh:** `automaticSilentRenew: true` renews the access token from the **refresh token** before expiry. A *response interceptor* catches a race-condition `401`, triggers one renew, and retries the request once.
- **Auth guard for components:** a `<RequireAuth>` wrapper using `useAuth()` — if not authenticated (and not mid-load), call `signinRedirect()`; render protected children (cart, checkout, orders, account) only when authenticated. Public browse/product pages render without it.
- **Auto-logout when both tokens are dead:** subscribe to `onSilentRenewError` / token-expired events — when the refresh fails (refresh token expired/invalid), `removeUser()` + redirect to login. So once **access *and* refresh** are both expired, the user is signed out automatically rather than seeing silent 401s.

**Visual reference:** [elise.vn](https://elise.vn/) — contemporary, minimal Vietnamese fashion-retail aesthetic ("quiet luxury").

> Build is **step ③** (after the 3 services). This brief just locks the look so we don't design ad hoc.

---

## Design tokens (from the reference)

- **Mood:** clean, minimal, editorial; product photography does the talking. Generous whitespace.
- **Palette:** white / off-white background; charcoal/dark-gray text; muted earth-tone accents (beige, taupe, soft brown); **red/coral reserved for SALE badges and price drops**. One restrained accent — avoid loud color.
- **Typography:** sans-serif throughout; clear weight hierarchy (bold headings vs light body); roomy line-height.
- **Imagery:** large, consistent aspect-ratio product shots; image is the hero of every card.

## Layout

- **Header:** slim top bar, **centered logo**, horizontal category nav with dropdowns (Women / Urban / Accessories / Sale); search + account + cart top-right; cart shows item count.
- **Home:** full-width hero image slider (lifestyle photography) → category tiles → product grid.
- **Product grid:** **4 columns on desktop** (2 on tablet, 1–2 on mobile), even spacing. Card = image, product name, price; struck-through original + highlighted sale price when discounted; optional **SALE** badge; subtle hover (image zoom / quick-add).
- **Product page:** large gallery left, details right (name, price, size selector from `sizes[]`, add-to-cart); optional stock badge from `/inventory/{productId}`.
- **Cart / checkout:** line items with thumbnail, size, qty, line total; order summary; single checkout CTA → `POST /orders` → confirmation.
- **Footer:** multi-column (company / help / stores / social), understated.

## Mapping to our domain

| UI surface | API |
|---|---|
| Home + category grid | `GET /products?category=` |
| Product page | `GET /products/{id}`, `GET /inventory/{productId}` |
| Add to cart / cart | `PUT /baskets/me/items`, `GET /baskets/me` |
| Checkout + confirmation | `POST /orders` (authenticated), `GET /orders/{id}` |

## Notes

- Catalog is small/seeded, so "SALE" pricing is cosmetic for now (no discount field in the contract yet) — treat badges as presentational unless we add a `compareAtPrice` to `ProductResponse` later.
- When building, apply the **artifact-design** practices (deliberate token system, real hierarchy) rather than a template look.
