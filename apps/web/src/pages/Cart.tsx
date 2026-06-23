import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api/client";
import type { BasketResponse } from "../api/types";
import { useCart } from "../components/CartContext";
import { formatMoney, placeholderImage } from "../lib/format";
import styles from "./Cart.module.css";

export function Cart() {
  const navigate = useNavigate();
  const { refresh } = useCart();
  const [basket, setBasket] = useState<BasketResponse | null>(null);
  const [status, setStatus] = useState<"loading" | "ready" | "error">(
    "loading",
  );
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setStatus("loading");
    try {
      setBasket(await api.baskets.getMine());
      setStatus("ready");
    } catch {
      setStatus("error");
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  async function setQuantity(
    productId: string,
    size: string,
    quantity: number,
  ) {
    if (quantity < 1) return;
    setBusy(true);
    try {
      // PUT replaces the line; idempotent set of the desired quantity.
      const next = await api.baskets.addItem({ productId, size, quantity });
      setBasket(next);
      await refresh();
    } finally {
      setBusy(false);
    }
  }

  async function remove(productId: string, size: string) {
    setBusy(true);
    try {
      const next = await api.baskets.removeItem(productId, size);
      setBasket(next);
      await refresh();
    } finally {
      setBusy(false);
    }
  }

  if (status === "loading") return <div className="state">Loading cart…</div>;
  if (status === "error")
    return <div className="state state--error">Couldn’t load your cart.</div>;

  const items = basket?.items ?? [];

  return (
    <div className="container page">
      <h1 className="section-title">Your cart</h1>

      {items.length === 0 ? (
        <div className="state">
          Your cart is empty. <Link to="/">Continue shopping</Link>.
        </div>
      ) : (
        <div className={styles.layout}>
          <ul className={styles.lines}>
            {items.map((item) => (
              <li
                key={`${item.productId}-${item.size}`}
                className={styles.line}
              >
                <img
                  className={styles.thumb}
                  src={placeholderImage(item.productId)}
                  alt={item.productName}
                />
                <div className={styles.info}>
                  <span className={styles.name}>{item.productName}</span>
                  <span className="muted">Size {item.size}</span>
                  <button
                    className={styles.remove}
                    disabled={busy}
                    onClick={() => void remove(item.productId, item.size)}
                  >
                    Remove
                  </button>
                </div>
                <div className={styles.qty}>
                  <button
                    disabled={busy || item.quantity <= 1}
                    onClick={() =>
                      void setQuantity(
                        item.productId,
                        item.size,
                        item.quantity - 1,
                      )
                    }
                  >
                    −
                  </button>
                  <span>{item.quantity}</span>
                  <button
                    disabled={busy}
                    onClick={() =>
                      void setQuantity(
                        item.productId,
                        item.size,
                        item.quantity + 1,
                      )
                    }
                  >
                    +
                  </button>
                </div>
                <span className={styles.lineTotal}>
                  {formatMoney(item.lineTotal, item.currency)}
                </span>
              </li>
            ))}
          </ul>

          <aside className={styles.summary}>
            <h3 className={styles.summaryTitle}>Order summary</h3>
            <div className={styles.summaryRow}>
              <span>Subtotal</span>
              <span>
                {formatMoney(basket?.total ?? 0, items[0]?.currency ?? "USD")}
              </span>
            </div>
            <button
              className="btn"
              style={{ width: "100%", marginTop: "1rem" }}
              onClick={() => navigate("/checkout")}
            >
              Checkout
            </button>
          </aside>
        </div>
      )}
    </div>
  );
}
