import { useEffect } from "react";
import { useAuth } from "react-oidc-context";

/**
 * Guard for protected routes (cart, checkout, orders). If not authenticated
 * (and not mid-load), kick off an interactive login. Children render only
 * once authenticated.
 */
export function RequireAuth({ children }: { children: React.ReactNode }) {
  const auth = useAuth();

  useEffect(() => {
    if (
      !auth.isLoading &&
      !auth.isAuthenticated &&
      !auth.activeNavigator &&
      !auth.error
    ) {
      void auth.signinRedirect();
    }
  }, [auth.isLoading, auth.isAuthenticated, auth.activeNavigator, auth.error, auth]);

  if (auth.isLoading || auth.activeNavigator) {
    return <div className="state">Loading…</div>;
  }
  if (auth.error) {
    return (
      <div className="state state--error">
        Authentication error: {auth.error.message}
      </div>
    );
  }
  if (!auth.isAuthenticated) {
    return <div className="state">Redirecting to sign in…</div>;
  }
  return <>{children}</>;
}
