import { Link } from "react-router-dom";
import type { ProductResponse } from "../api/types";
import { formatMoney, placeholderImage } from "../lib/format";
import styles from "./ProductCard.module.css";

export function ProductCard({ product }: { product: ProductResponse }) {
  // SALE is cosmetic (no compareAtPrice in the contract): flag the Sale category.
  const onSale = product.category?.toLowerCase() === "sale";

  return (
    <Link to={`/products/${product.id}`} className={styles.card}>
      <div className={styles.imageWrap}>
        {onSale ? <span className="sale-badge">Sale</span> : null}
        <img
          className={styles.image}
          src={placeholderImage(product.id)}
          alt={product.name}
          loading="lazy"
        />
      </div>
      <div className={styles.body}>
        <span className={styles.category}>{product.category}</span>
        <h3 className={styles.name}>{product.name}</h3>
        <span className={onSale ? "price--sale" : undefined}>
          {formatMoney(product.price, product.currency)}
        </span>
      </div>
    </Link>
  );
}
