import { defineConfig, devices } from "@playwright/test";

// E2E against the live kind cluster through Kong on http://localhost.
// keycloak.localhost is mapped to 127.0.0.1 at the browser level (no OS hosts-file edit needed);
// Kong then routes by the Host header to the Keycloak service.
export default defineConfig({
  testDir: "./tests",
  timeout: 90_000,
  expect: { timeout: 20_000 },
  fullyParallel: false,
  workers: 1,
  retries: 1,
  reporter: [["list"]],
  use: {
    baseURL: "http://localhost",
    headless: true,
    trace: "retain-on-failure",
    launchOptions: {
      args: ["--host-resolver-rules=MAP keycloak.localhost 127.0.0.1"],
    },
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
