import type { Metadata } from "next";
import { SiteNav } from "../site-nav";
import { ExampleLibrary } from "./library";
import styles from "./library.module.css";

export const dynamic = "force-dynamic";
export const metadata: Metadata = { title: "Ejemplos · Forja" };

export default function ExamplesPage() {
  return <>
      <SiteNav current="Ejemplos" />
    <main className={styles.page}>
      <h1>Ejemplos para empezar</h1>
      <p>Explora cada definición y la solicitud que podrás probar después de publicarla.</p>
      <ExampleLibrary />
    </main>
  </>;
}
