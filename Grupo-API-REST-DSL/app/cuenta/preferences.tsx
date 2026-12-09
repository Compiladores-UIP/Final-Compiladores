"use client";

import { useState } from "react";
import { defaults, saveStudioPreferences, useStudioPreferences, type StudioPreferences } from "../../lib/studio-preferences";
import styles from "./dashboard.module.css";

export function Preferences() {
  const current = useStudioPreferences();
  const [result, setResult] = useState("");
  function save(next: StudioPreferences) {
    try {
      saveStudioPreferences(next);
      setResult("Preferencias guardadas.");
    } catch {
      setResult("Este navegador no permite guardar las preferencias.");
    }
  }
  return (
    <section className={styles.panel}>
      <h2>Preferencias del estudio</h2>
      <p>Se aplican en este navegador y se conservan al volver.</p>
      <div className={styles.preferenceGrid}>
        <label>Tema del editor
          <select aria-label="Tema del editor" value={current.editor} onChange={(event) => save({ ...current, editor: event.target.value === "claro" ? "claro" : "oscuro" })}>
            <option value="oscuro">Oscuro</option><option value="claro">Claro</option>
          </select>
        </label>
        <label>Tamaño del código
          <select aria-label="Tamaño del código" value={current.text} onChange={(event) => save({ ...current, text: event.target.value === "grande" ? "grande" : "normal" })}>
            <option value="normal">Normal</option><option value="grande">Grande</option>
          </select>
        </label>
        <label>Animación del manual
          <select aria-label="Animación del manual" value={current.motion} onChange={(event) => save({ ...current, motion: event.target.value === "reducido" ? "reducido" : "sistema" })}>
            <option value="sistema">Según el dispositivo</option><option value="reducido">Sin giro de hoja</option>
          </select>
        </label>
      </div>
      <pre className={styles.editorPreview} data-editor={current.editor} data-text={current.text}
        aria-label="Vista previa del editor"><code>{"RECURSO Libro {\n  id: entero\n  titulo: texto\n}"}</code></pre>
      <div className={styles.actions}>
        <button className={styles.button} type="button" onClick={() => save(defaults)}>Restaurar ajustes</button>
        <a className={styles.button} href="/estudio">Abrir el editor</a>
        {result && <span role="status">{result}</span>}
      </div>
    </section>
  );
}
