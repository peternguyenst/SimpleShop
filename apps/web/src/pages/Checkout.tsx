import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api/client";
import type { BasketResponse, OrderResponse } from "../api/types";
import { useCart } from "../components/CartContext";
import { formatMoney } from "../lib/format";
import styles from "./Checkout.module.css";

export function Checkout() {
  const { refresh } = useCart();
  const [basket, setBasket] = useState<BasketResponse | null>(null);
  const [order, setOrder] = useState<OrderResponse | null>(null);
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [status, setStatus] = useState<"loading" | "ready">("loading");

  useEffect(() => {
    let active = true;
    api.baskets
      .getMine()
      .then((b) => {
        if (!active) return;
        setBasket(b);
        setStatus("ready");
      })
      .catch(() => active && setStatus("ready"));
    return () => {
      active = false;
    };
  }, []);

  async function placeOrder() {
    setPlacing(true);
    setError(null);
    try {
      // POST /orders (no body) -> then confirm via GET /orders/{id}.
      const placed = await api.orders.place();
      const confirmed = await api.orders.get(placed.id);
      setOrder(confirmed);
      await refresh();
    } catch {
      setError("Checkout failed. Your basket may be empty or unavailable.");
    } finally {
      setPlacing(false);
    }
  }

  if (order) {
    return (
      <div className="container page">
        <div className={styles.confirm}>
          <h1 className={styles.confirmTitle}>Thank you</h1>
          <p className="muted">
            Order <strong>{order.id}</strong> — {order.status}
          </p>
          <ul className={styles.lines}>
            {order.lines.map((l) => (
              <li key={`${l.productId}-${l.size}`} className={styles.line}>
                <span>
                  {l.productName} · {l.size} × {l.quantity}
                </span>
                <span>{formatMoney(l.lineTotal, "USD")}</span>
              </li>
            ))}
          </ul>
          <div className={styles.total}>
            <span>Total</span>
            <span>{formatMoney(order.total, "USD")}</span>
          </div>
          <Link to="/" className="btn" style={{ marginTop: "1.5rem" }}>
            Continue shopping
          </Link>
        </div>
      </div>
    );
  }

  if (status === "loading") return <div className="state">Loading…</div>;

  const items = basket?.items ?? [];

  return (
    <div className="container page">
      <h1 className="section-title">Checkout</h1>
      {items.length === 0 ? (
        <div className="state">
          Nothing to check out. <Link to="/">Browse products</Link>.
        </div>
      ) : (
        <div className={styles.review}>
          <ul className={styles.lines}>
            {items.map((i) => (
              <li key={`${i.productId}-${i.size}`} className={styles.line}>
                <span>
                  {i.productName} · {i.size} × {i.quantity}
                </span>
                <span>{formatMoney(i.lineTotal, i.currency)}</span>
              </li>
            ))}
          </ul>
          <div className={styles.total}>
            <span>Total</span>
            <span>
              {formatMoney(basket?.total ?? 0, items[0]?.currency ?? "USD")}
            </span>
          </div>
          {error ? <p className="state--error">{error}</p> : null}
          <button
            className="btn"
            style={{ marginTop: "1.5rem" }}
            disabled={placing}
            onClick={() => void placeOrder()}
          >
            {placing ? "Placing order…" : "Place order"}
          </button>
        </div>
      )}
    </div>
  );
}
