import { BookOpen, BracketsCurly, Files, HouseSimple, UserCircle } from "@phosphor-icons/react/dist/ssr";
import styles from "./site-nav.module.css";

const destinations = [
  { label: "Inicio", href: "/", icon: HouseSimple },
  { label: "Estudio", href: "/estudio", icon: BracketsCurly },
  { label: "Ejemplos", href: "/ejemplos", icon: Files },
  { label: "Manual", href: "/manual", icon: BookOpen },
  { label: "Cuenta", href: "/cuenta", icon: UserCircle },
] as const;

export function SiteNav({ current, sidebarBrand = false }: { current?: (typeof destinations)[number]["label"]; sidebarBrand?: boolean }) {
  return (
    <header className={styles.header} data-sidebar-brand={sidebarBrand || undefined}>
      <div className={styles.inner}>
        <a href="/" className={styles.brand} aria-label="Forja, inicio">
          <span><BracketsCurly size={18} weight="bold" /></span> forja
        </a>
        <nav className={styles.links} aria-label="Navegación principal">
          {destinations.map(({ label, href, icon: Icon }) => (
            <a key={href} href={href} aria-current={current === label ? "page" : undefined}>
              <Icon size={17} aria-hidden="true" /> {label}
            </a>
          ))}
        </nav>
      </div>
    </header>
  );
}
