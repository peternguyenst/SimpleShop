import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { api } from "../api/client";
import type { ProductResponse } from "../api/types";
import { ProductGrid } from "../components/ProductGrid";
import styles from "./Home.module.css";

const TILES = ["Women", "Urban", "Accessories", "Sale"];

export function Home() {
  const [params, setParams] = useSearchParams();
  const category = params.get("category") ?? "";
  const [products, setProducts] = useState<ProductResponse[]>([]);
  const [status, setStatus] = useState<"loading" | "ready" | "error">(
    "loading",
  );

  useEffect(() => {
    let active = true;
    setStatus("loading");
    api.products
      .list({ category: category || undefined, pageSize: 20 })
      .then((data) => {
        if (!active) return;
        setProducts(data);
        setStatus("ready");
      })
      .catch(() => active && setStatus("error"));
    return () => {
      active = false;
    };
  }, [category]);

  return (
    <>
      <section className={styles.hero}>
        <div className={styles.heroInner}>
          <p className={styles.heroEyebrow}>New season</p>
          <h1 className={styles.heroTitle}>Quiet luxury, everyday.</h1>
          <p className={styles.heroSub}>
            Considered pieces in muted earth tones — made to be worn, not noticed.
          </p>
          <a href="#catalog" className="btn btn--ghost">
            Shop the edit
          </a>
        </div>
      </section>

      <section className="container page">
        <div className={styles.tiles}>
          {TILES.map((t) => (
            <button
              key={t}
              className={`${styles.tile} ${
                category === t ? styles.tileActive : ""
              }`}
              onClick={() =>
                setParams(category === t ? {} : { category: t })
              }
            >
              {t}
            </button>
          ))}
        </div>
      </section>

      <section id="catalog" className="container page">
        <h2 className="section-title">
          {category ? category : "Featured"}
        </h2>
        {status === "loading" && <div className="state">Loading products…</div>}
        {status === "error" && (
          <div className="state state--error">
            Couldn’t load products. Is the API reachable?
          </div>
        )}
        {status === "ready" &&
          (products.length ? (
            <ProductGrid products={products} />
          ) : (
            <div className="state">No products in this category yet.</div>
          ))}
      </section>
    </>
  );
}
