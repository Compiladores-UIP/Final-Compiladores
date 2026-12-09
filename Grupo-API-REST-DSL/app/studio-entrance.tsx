import { ArrowDown, ArrowRight, ArrowUpRight, BookOpen, BracketsCurly, GithubLogo, UserCircle } from "@phosphor-icons/react/dist/ssr";
import { examples, exampleSource } from "../lib/dsl-examples";
import { LandingDemo } from "./landing-demo";
import styles from "./studio-entrance.module.css";

const codeLines = exampleSource(examples[0])
  .replace(/OPERACIONES \{ (.+) \}/, "OPERACIONES {\n  $1\n}")
  .split("\n");

function SourcePreview() {
  return (
    <figure className={styles.preview}>
      <figcaption>
        <span className={styles.windowDots} aria-hidden="true"><i /><i /><i /></span>
        <span>producto.rest</span>
        <span className={styles.fileType}>DSL</span>
      </figcaption>
      <pre><code>{codeLines.map((line, index) => (
        <span className={styles.codeLine} key={index}>
          <span className={styles.previewNumber} aria-hidden="true">{index + 1}</span>
          <span>{line.split(/\b(RECURSO|OPERACIONES|GET|POST|PUT|DELETE|entero|texto|decimal)\b/g).map((part, position) =>
            position % 2 === 0 ? part : <span key={position} className={part === part.toUpperCase() ? styles.keyword : styles.type}>{part}</span>
          )}</span>
          {"\n"}
        </span>
      ))}</code></pre>
    </figure>
  );
}

export function StudioEntrance() {
  return (
    <div className={styles.entrance}>
      <a className={styles.skip} href="#contenido">Saltar al contenido</a>
      <header className={styles.header}>
        <nav className={styles.nav} aria-label="Navegación principal">
          <a className={styles.brand} href="/" aria-label="Forja, inicio"><span><BracketsCurly size={17} weight="bold" aria-hidden="true" /></span>forja</a>
          <div className={styles.navLinks}>
            <a href="/estudio"><BracketsCurly size={16} aria-hidden="true" />Estudio</a>
            <a href="/ejemplos">Ejemplos</a>
            <a href="/manual"><BookOpen size={16} aria-hidden="true" />Manual</a>
            <a href="/cuenta"><UserCircle size={17} aria-hidden="true" />Cuenta</a>
          </div>
        </nav>
      </header>
      <main id="contenido" tabIndex={-1}>
        <section className={styles.hero} aria-labelledby="hero-title">
          <div className={styles.masthead}>
            <div className={styles.intro}>
              <p className={styles.eyebrow}>Estudio de APIs REST</p>
              <h1 id="hero-title" aria-label="Forja. De tu lenguaje a tu API.">
                <span className={styles.wordmark}><span><BracketsCurly weight="regular" aria-hidden="true" /></span>forja</span>
                <span className={styles.tagline}>De tu lenguaje<br />a tu API.</span>
              </h1>
              <div className={styles.actions}>
                <a className={styles.primary} href="/estudio">Abrir el Estudio <ArrowRight size={18} aria-hidden="true" /></a>
                <a className={styles.demoLink} href="#demo">Probar el compilador <ArrowDown size={16} aria-hidden="true" /></a>
              </div>
            </div>
            <SourcePreview />
          </div>
          <div className={styles.heroRule} aria-hidden="true" />
        </section>
        <div className={styles.benchBand}>
          <div className={styles.workbench}><LandingDemo /></div>
        </div>
        <div className={styles.body}>
          <section className={styles.templates} aria-labelledby="templates-title">
            <div className={styles.templateHeading}>
              <h2 id="templates-title">Archivos de partida</h2>
              <p>Abre un ejemplo como borrador en el Estudio.</p>
              <a className={styles.inlineLink} href="/manual">Leer el manual <ArrowUpRight size={17} aria-hidden="true" /></a>
            </div>
            <ul className={styles.templateGrid}>
              {examples.map((example) => (
                <li key={example.id}>
                  <a className={styles.template} href={`/estudio?ejemplo=${example.id}`}>
                    <div><h3>{example.title}</h3><p>{example.description}</p></div>
                    <code>{example.name}.rest</code>
                    <ArrowUpRight size={20} aria-hidden="true" />
                  </a>
                </li>
              ))}
            </ul>
          </section>
        </div>
      </main>
      <footer className={styles.footer}>
        <div>
          <a className={styles.footerBrand} href="/" aria-label="Forja, inicio"><BracketsCurly size={21} weight="bold" aria-hidden="true" /> forja</a>
          <nav aria-label="Enlaces de Forja">
            <a href="/estudio">Estudio</a><a href="/manual">Manual</a>
            <a href="https://github.com/fl2on/Forja"><GithubLogo size={19} aria-hidden="true" /> GitHub</a>
          </nav>
        </div>
      </footer>
    </div>
  );
}
