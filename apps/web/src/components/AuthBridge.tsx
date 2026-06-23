import { useEffect } from "react";
import { useAuth } from "react-oidc-context";
import { registerAuthActions } from "../api/authBridge";

/**
 * Wires the live OIDC auth context into the framework-agnostic axios bridge,
 * and enforces auto-logout when silent renew fails (refresh token dead).
 */
export function AuthBridge({ children }: { children: React.ReactNode }) {
  const auth = useAuth();

  useEffect(() => {
    registerAuthActions(auth);
  }, [auth]);

  useEffect(() => {
    // When both access + refresh tokens are dead, sign out and re-login.
    const onError = () => {
      void auth.removeUser().then(() => auth.signinRedirect());
    };
    const unsub = auth.events?.addSilentRenewError(onError);
    return () => {
      unsub?.();
    };
  }, [auth.events, auth]);

  return <>{children}</>;
}
