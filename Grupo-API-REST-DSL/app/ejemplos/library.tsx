"use client";

import { useState } from "react";
import { ArrowRight, Copy } from "@phosphor-icons/react";
import { examples, exampleSource } from "../../lib/dsl-examples";
import styles from "./library.module.css";

export function ExampleLibrary({ signedIn = false }: { signedIn?: boolean }) {
  const [index, setIndex] = useState(0);
  const [feedback, setFeedback] = useState("");
  const example = examples[index];
  const source = exampleSource(example);
  return (
    <section className={styles.library} aria-label="Ejemplos del lenguaje">
      <div className={styles.selector} role="group" aria-label="Elige un ejemplo">
        {examples.map((item, position) => <button type="button" key={item.id} aria-pressed={index === position}
          onClick={() => { setIndex(position); setFeedback(""); }}>{item.title}</button>)}
      </div>
      <div className={styles.preview}>
        <div>
          <h2>{example.title}</h2>
          <p>{example.description}</p>
        </div>
        <div className={styles.codeGrid}>
          <section>
            <h3>{example.name}.rest</h3>
            <pre tabIndex={0}><code>{source}</code></pre>
          </section>
          <section>
            <h3>{example.sample ? "Crear un registro" : "Consultar el catálogo"}</h3>
            <pre tabIndex={0}><code>{example.sample
              ? `POST /backend/api/${example.route}\nX-Api-Key: <tu_clave>\nContent-Type: application/json\n\n${JSON.stringify(example.sample, null, 2)}`
              : `GET /backend/api/${example.route}\nX-Api-Key: <tu_clave>`}</code></pre>
          </section>
        </div>
        <div className={styles.actions}>
          <a className={styles.primary} href={`${signedIn ? "/estudio" : "/cuenta"}?ejemplo=${example.id}`}>
            {signedIn ? "Usar en el estudio" : "Entrar y usar el ejemplo"} <ArrowRight size={17} />
          </a>
          <button type="button" onClick={() => {
            navigator.clipboard.writeText(source).then(() => setFeedback("DSL copiado."))
              .catch(() => setFeedback("Selecciona el código para copiarlo manualmente."));
          }}><Copy size={17} /> Copiar DSL</button>
          {feedback && <span role="status">{feedback}</span>}
        </div>
      </div>
    </section>
  );
}
