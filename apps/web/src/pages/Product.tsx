import { useEffect, useMemo, useState } from "react";
import { useParams } from "react-router-dom";
import { useAuth } from "react-oidc-context";
import { api } from "../api/client";
import type { InventoryResponse, ProductResponse } from "../api/types";
import { useCart } from "../components/CartContext";
import { formatMoney, placeholderImage } from "../lib/format";
import styles from "./Product.module.css";

export function Product() {
  const { id = "" } = useParams();
  const auth = useAuth();
  const { refresh } = useCart();

  const [product, setProduct] = useState<ProductResponse | null>(null);
  const [inventory, setInventory] = useState<InventoryResponse | null>(null);
  const [size, setSize] = useState<string>("");
  const [status, setStatus] = useState<"loading" | "ready" | "error">(
    "loading",
  );
  const [adding, setAdding] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    setStatus("loading");
    setMessage(null);
    api.products
      .get(id)
      .then((p) => {
        if (!active) return;
        setProduct(p);
        setSize(p.sizes[0] ?? "");
        setStatus("ready");
      })
      .catch(() => active && setStatus("error"));

    // Optional stock badge — best effort, never blocks the page.
    api.inventory
      .get(id)
      .then((inv) => active && setInventory(inv))
      .catch(() => active && setInventory(null));

    return () => {
      active = false;
    };
  }, [id]);

  const availableForSize = useMemo(() => {
    if (!inventory) return null;
    return inventory.stocks.find((s) => s.size === size)?.available ?? 0;
  }, [inventory, size]);

  async function addToCart() {
    if (!product || !size) return;
    if (!auth.isAuthenticated) {
      void auth.signinRedirect();
      return;
    }
    setAdding(true);
    setMessage(null);
    try {
      await api.baskets.addItem({ productId: product.id, size, quantity: 1 });
      await refresh();
      setMessage("Added to cart.");
    } catch {
      setMessage("Could not add to cart. Please try again.");
    } finally {
      setAdding(false);
    }
  }

  if (status === "loading") return <div className="state">Loading…</div>;
  if (status === "error" || !product)
    return <div className="state state--error">Product not found.</div>;

  return (
    <div className={`container page ${styles.layout}`}>
      <div className={styles.gallery}>
        <img src={placeholderImage(product.id)} alt={product.name} />
      </div>

      <div className={styles.details}>
        <span className={styles.category}>{product.category}</span>
        <h1 className={styles.name}>{product.name}</h1>
        <p className={styles.price}>
          {formatMoney(product.price, product.currency)}
        </p>
        <p className={styles.desc}>{product.description}</p>

        <div className={styles.sizes}>
          <span className={styles.label}>Size</span>
          <div className={styles.sizeRow}>
            {product.sizes.map((s) => (
              <button
                key={s}
                className={`${styles.size} ${size === s ? styles.sizeActive : ""}`}
                onClick={() => setSize(s)}
              >
                {s}
              </button>
            ))}
          </div>
        </div>

        {inventory && size ? (
          <p
            className={
              availableForSize && availableForSize > 0
                ? styles.inStock
                : styles.outStock
            }
          >
            {availableForSize && availableForSize > 0
              ? `${availableForSize} in stock`
              : "Out of stock"}
          </p>
        ) : null}

        <button
          className="btn"
          onClick={() => void addToCart()}
          disabled={adding || !size}
        >
          {adding ? "Adding…" : "Add to cart"}
        </button>

        {message ? <p className={styles.message}>{message}</p> : null}
      </div>
    </div>
  );
}
