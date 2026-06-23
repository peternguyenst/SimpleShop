import { test, expect, type Page } from "@playwright/test";

// Drive the real browser through Kong: browse → OIDC login → add to cart → checkout →
// assert the async event flow (inventory decrement + cart cleared by the basket-worker).

async function signIn(page: Page, username: string, password: string) {
  await page.getByRole("button", { name: /sign in/i }).click();
  // Keycloak default login form (reached at keycloak.localhost, mapped to 127.0.0.1).
  await page.waitForURL(/keycloak\.localhost\/realms\/shopa/, { timeout: 30_000 });
  await page.fill("#username", username);
  await page.fill("#password", password);
  await page.click("#kc-login");
  // Back in the app and authenticated.
  await expect(page.getByRole("button", { name: /sign out/i })).toBeVisible({ timeout: 30_000 });
}

const totalStock = (inv: { stocks: { available: number }[] }) =>
  inv.stocks.reduce((a, s) => a + s.available, 0);

test("browse: home lists products and a product page opens", async ({ page }) => {
  await page.goto("/");
  const cards = page.locator('a[href^="/product/"]');
  await expect(cards.first()).toBeVisible();
  expect(await cards.count()).toBeGreaterThan(0);
  await cards.first().click();
  await expect(page).toHaveURL(/\/product\//);
  await expect(page.getByRole("button", { name: /add to cart/i })).toBeVisible();
});

test("auth: unauthenticated cart access is rejected (401)", async ({ request }) => {
  const res = await request.get("/baskets/me");
  expect(res.status()).toBe(401);
});

test("full purchase: login → add to cart → checkout → inventory decrement + cart cleared", async ({ page, request }) => {
  await page.goto("/");
  await signIn(page, "shopper", "password");

  const cards = page.locator('a[href^="/product/"]');
  await expect(cards.first()).toBeVisible();
  await cards.first().click();
  await expect(page).toHaveURL(/\/product\//);
  const productId = page.url().split("/product/")[1].split(/[?#]/)[0];

  const before = totalStock(await (await request.get(`/inventory/${productId}`)).json());

  await page.getByRole("button", { name: /add to cart/i }).click();
  await expect(page.getByText(/added to cart/i)).toBeVisible();

  await page.goto("/cart");
  await page.getByRole("button", { name: /checkout/i }).click();
  await expect(page).toHaveURL(/\/checkout/);

  await page.getByRole("button", { name: /place order/i }).click();
  await expect(page.getByText(/thank you/i)).toBeVisible({ timeout: 30_000 });
  await expect(page.getByText(/Placed/)).toBeVisible();

  // Inventory decremented by the OrderPlaced consumer (async via Kafka).
  await expect
    .poll(async () => totalStock(await (await request.get(`/inventory/${productId}`)).json()), {
      timeout: 30_000,
      intervals: [1000, 2000, 3000],
    })
    .toBeLessThan(before);

  // Basket cleared by the basket-worker (also via OrderPlaced).
  await expect
    .poll(
      async () => {
        await page.goto("/cart");
        return page.getByText(/your cart is empty/i).isVisible().catch(() => false);
      },
      { timeout: 30_000, intervals: [1000, 2000, 3000] },
    )
    .toBe(true);
});
