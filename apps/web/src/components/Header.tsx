import { Link, NavLink } from "react-router-dom";
import { useAuth } from "react-oidc-context";
import { useCart } from "./CartContext";
import styles from "./Header.module.css";

const CATEGORIES = ["Women", "Urban", "Accessories", "Sale"];

export function Header() {
  const auth = useAuth();
  const { count } = useCart();

  return (
    <header className={styles.header}>
      <div className={styles.topbar}>Free shipping on orders over $150</div>

      <div className={styles.main}>
        <nav className={styles.navLeft} aria-label="Categories">
          {CATEGORIES.map((c) => (
            <NavLink
              key={c}
              to={`/?category=${encodeURIComponent(c)}`}
              className={c === "Sale" ? styles.saleLink : undefined}
            >
              {c}
            </NavLink>
          ))}
        </nav>

        <Link to="/" className={styles.logo} aria-label="Threadly home">
          THREADLY
        </Link>

        <div className={styles.actions}>
          {auth.isAuthenticated ? (
            <button
              className={styles.linkBtn}
              onClick={() => void auth.removeUser().then(() => auth.signoutRedirect())}
            >
              Sign out
            </button>
          ) : (
            <button
              className={styles.linkBtn}
              onClick={() => void auth.signinRedirect()}
            >
              Sign in
            </button>
          )}
          <Link to="/cart" className={styles.cart}>
            Cart{count > 0 ? <span className={styles.count}>{count}</span> : null}
          </Link>
        </div>
      </div>
    </header>
  );
}
