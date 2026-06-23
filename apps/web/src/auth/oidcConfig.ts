import { WebStorageStateStore } from "oidc-client-ts";
import type { AuthProviderProps } from "react-oidc-context";

/**
 * The tenant (== Keycloak realm) is implicit in the host subdomain:
 *   shopa.threadly.local -> realm "shopa"
 * One build serves every tenant; the realm is derived at runtime.
 * VITE_OIDC_TENANT can override this for local dev where there is no subdomain.
 */
export function resolveTenant(host: string = window.location.hostname): string {
  const override = import.meta.env.VITE_OIDC_TENANT;
  if (override) return override;

  const labels = host.split(".");
  // localhost / bare host -> fall back to a sensible default
  if (labels.length < 2 || host === "localhost") return "shopa";
  return labels[0];
}

const keycloakBase = (import.meta.env.VITE_KEYCLOAK_BASE ?? "").replace(/\/$/, "");

export function buildAuthority(tenant: string = resolveTenant()): string {
  return `${keycloakBase}/realms/${tenant}`;
}

const redirectBase = window.location.origin;

export const oidcConfig: AuthProviderProps = {
  authority: buildAuthority(),
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID,
  redirect_uri: `${redirectBase}/auth/callback`,
  post_logout_redirect_uri: redirectBase,
  response_type: "code", // Authorization Code + PKCE
  scope: "openid profile email",
  automaticSilentRenew: true,
  // Persist tokens across reloads so silent renew has a refresh token.
  userStore: new WebStorageStateStore({ store: window.localStorage }),
  // Strip the ?code/&state from the URL after the callback completes.
  onSigninCallback: () => {
    window.history.replaceState({}, document.title, window.location.pathname);
  },
};
