import type { AuthContextProps } from "react-oidc-context";

/**
 * Bridge between the React OIDC context and the framework-agnostic axios
 * interceptors. <AuthBridge> sets these on mount; the response interceptor
 * uses them to attempt a single silent renew and, failing that, to log out.
 */
type SilentRenew = () => Promise<string | null>;
type Logout = () => Promise<void>;

let silentRenew: SilentRenew = async () => null;
let logout: Logout = async () => {};

export function registerAuthActions(auth: AuthContextProps): void {
  silentRenew = async () => {
    try {
      const user = await auth.signinSilent();
      return user?.access_token ?? null;
    } catch {
      return null;
    }
  };
  logout = async () => {
    await auth.removeUser();
    // Kick off a fresh interactive login.
    await auth.signinRedirect();
  };
}

export function trySilentRenew(): Promise<string | null> {
  return silentRenew();
}

export function forceLogout(): Promise<void> {
  return logout();
}
