import { useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "react-oidc-context";

/**
 * OIDC redirect target. react-oidc-context processes the ?code/&state
 * automatically; once authenticated we return to the home page.
 */
export function AuthCallback() {
  const auth = useAuth();
  const navigate = useNavigate();

  useEffect(() => {
    if (!auth.isLoading && auth.isAuthenticated) {
      navigate("/", { replace: true });
    }
  }, [auth.isLoading, auth.isAuthenticated, navigate]);

  if (auth.error) {
    return (
      <div className="state state--error">Sign-in failed: {auth.error.message}</div>
    );
  }
  return <div className="state">Signing you in…</div>;
}
