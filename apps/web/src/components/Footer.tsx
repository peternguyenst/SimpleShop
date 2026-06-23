import styles from "./Footer.module.css";

const COLUMNS: { title: string; links: string[] }[] = [
  { title: "Company", links: ["About", "Careers", "Sustainability", "Press"] },
  { title: "Help", links: ["Shipping", "Returns", "Size guide", "Contact"] },
  { title: "Stores", links: ["Find a store", "Book an appointment", "Events"] },
  { title: "Social", links: ["Instagram", "Facebook", "Pinterest", "TikTok"] },
];

export function Footer() {
  return (
    <footer className={styles.footer}>
      <div className={styles.grid}>
        {COLUMNS.map((col) => (
          <div key={col.title} className={styles.col}>
            <h4 className={styles.title}>{col.title}</h4>
            <ul>
              {col.links.map((l) => (
                <li key={l}>
                  <a href="#">{l}</a>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
      <div className={styles.legal}>
        © {new Date().getFullYear()} Threadly — quiet luxury, everyday.
      </div>
    </footer>
  );
}
