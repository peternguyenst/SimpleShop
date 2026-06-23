import { User } from "oidc-client-ts";
import { buildAuthority } from "./oidcConfig";

/**
 * The axios interceptors live outside React, so they cannot call useAuth().
 * react-oidc-context / oidc-client-ts persist the User under a well-known
 * storage key: `oidc.user:<authority>:<client_id>`. We read it directly.
 */
function storageKey(): string {
  return `oidc.user:${buildAuthority()}:${import.meta.env.VITE_OIDC_CLIENT_ID}`;
}

export function getStoredUser(): User | null {
  const raw = window.localStorage.getItem(storageKey());
  if (!raw) return null;
  try {
    return User.fromStorageString(raw);
  } catch {
    return null;
  }
}

export function getAccessToken(): string | null {
  const user = getStoredUser();
  if (!user || user.expired) return user?.access_token ?? null;
  return user.access_token;
}
