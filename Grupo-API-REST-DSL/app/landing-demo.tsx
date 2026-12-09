"use client";

import { useRef, useState } from "react";
import { ArrowRight, BracketsCurly, CheckCircle, GitBranch, Play, WarningCircle } from "@phosphor-icons/react";
import { compile, DslError } from "../backend/edge/compiler.mjs";
import { examples, exampleSource, findExample } from "../lib/dsl-examples";
import styles from "./studio-entrance.module.css";

const initialSource = exampleSource(examples[0]);
const views = ["Modelo", "Tokens", "AST"] as const;

export function LandingDemo() {
  const [example, setExample] = useState<(typeof examples)[number]>(examples[0]);
  const [source, setSource] = useState(initialSource);
  const [compiled, setCompiled] = useState(() => ({ source: initialSource, output: compile(initialSource) }));
  const [view, setView] = useState<(typeof views)[number]>("Modelo");
  const [diagnostic, setDiagnostic] = useState("");
  const lineNumbers = useRef<HTMLDivElement>(null);
  const editor = useRef<HTMLTextAreaElement>(null);
  const current = compiled.source === source;
  const lines = source.split("\n").length;
  const { ast, tokens } = compiled.output;
  const endpoints = ast.operations.flatMap((method) => {
    const item = ast.route + "/{id}";
    if (method === "GET") return [{ method, path: ast.route }, { method, path: item }];
    return [{ method, path: method === "POST" ? ast.route : item }];
  });

  function compileSource() {
    try {
      setCompiled({ source, output: compile(source) });
      setDiagnostic("");
    } catch (error) {
      setDiagnostic(error instanceof DslError ? error.message : "No pudimos compilar el ejemplo.");
    }
  }

  function selectToken(value: string, line: number, column: number) {
    const input = editor.current;
    if (!input || !current) return;
    const previous = source.split("\n", line - 1);
    const start = previous.reduce((offset, text) => offset + text.length + 1, column - 1);
    input.focus();
    input.setSelectionRange(start, start + value.length);
  }

  return (
    <section id="demo" tabIndex={-1} aria-labelledby="demo-title" className={styles.demo}>
      <div className={styles.demoHead}>
        <h2 id="demo-title"><BracketsCurly size={22} aria-hidden="true" /> Compilador interactivo</h2>
        <label className={styles.preset}>
          <span>Plantilla</span>
          <select value={example.id} onChange={(event) => {
            const selected = findExample(event.target.value);
            if (!selected) return;
            const next = exampleSource(selected);
            setExample(selected);
            setSource(next);
            setCompiled({ source: next, output: compile(next) });
            setDiagnostic("");
            if (editor.current) editor.current.scrollTop = 0;
            if (lineNumbers.current) lineNumbers.current.scrollTop = 0;
          }}>
            {examples.map((item) => <option key={item.id} value={item.id}>{item.title}</option>)}
          </select>
        </label>
      </div>
      <div className={styles.demoGrid}>
        <div className={styles.inputPane}>
          <div className={styles.paneHead}>
            <label htmlFor="landing-source">Fuente DSL</label>
            <span>{current ? ast.name : example.name}.rest</span>
            <ArrowRight aria-hidden="true" size={14} className={styles.stageArrow} />
          </div>
          <div className={styles.editor}>
            <div className={styles.lineNumbers} ref={lineNumbers} aria-hidden="true">
              {Array.from({ length: Math.min(lines, 300) }, (_, index) => <div key={index}>{index + 1}</div>)}
            </div>
            <textarea id="landing-source" ref={editor} className={styles.source} value={source} spellCheck={false} autoCapitalize="off" wrap="off"
              maxLength={24000} onChange={(event) => { setSource(event.target.value); setDiagnostic(""); }}
              onScroll={(event) => { if (lineNumbers.current) lineNumbers.current.scrollTop = event.currentTarget.scrollTop; }}
              onKeyDown={(event) => {
                if (event.key !== "Enter" || (!event.ctrlKey && !event.metaKey) || event.nativeEvent.isComposing) return;
                event.preventDefault();
                compileSource();
              }} />
          </div>
          <div className={styles.editorActions}>
            <button type="button" aria-keyshortcuts="Control+Enter Meta+Enter" onClick={compileSource}><Play size={14} weight="fill" aria-hidden="true" /> Compilar</button>
            <p role="status" data-error={!!diagnostic}>
              {diagnostic ? <><WarningCircle size={17} aria-hidden="true" />{diagnostic}</>
                : current ? <><CheckCircle size={17} aria-hidden="true" />{tokens.length} tokens</>
                : <><GitBranch size={17} aria-hidden="true" />Falta compilar</>}
            </p>
          </div>
        </div>
        <div className={styles.analysisPane}>
          <div className={styles.views} role="group" aria-label="Análisis de la fuente">
            {views.map((item) => <button key={item} type="button" aria-pressed={view === item} onClick={() => setView(item)}>{item}</button>)}
            <ArrowRight aria-hidden="true" size={14} className={styles.stageArrow} />
          </div>
          <div className={styles.output} tabIndex={0} role="region" aria-label={view}>
            <div className={styles.result} key={view + compiled.source}>
              {view === "Modelo" ? (
                <div className={styles.model}>
                  <strong><BracketsCurly size={19} aria-hidden="true" /> {ast.name}</strong>
                  <dl>
                    {ast.fields.map(({ name, type }) => (
                      <div key={name}><dt>{name}</dt><dd>{type}</dd></div>
                    ))}
                  </dl>
                </div>
              ) : view === "Tokens" ? (
                <ul className={styles.tokens}>
                  {tokens.map(({ value, line, column, kind }) => (
                    <li key={line + ":" + column}>
                      <button type="button" aria-label={`Seleccionar ${value} en la línea ${line}, columna ${column}`} disabled={!current}
                        onClick={() => selectToken(value, line, column)}>
                        <code>{value}</code><span>{kind}</span><code>{line}:{column}</code>
                      </button>
                    </li>
                  ))}
                </ul>
              ) : <pre>{JSON.stringify(ast, null, 2)}</pre>}
            </div>
          </div>
        </div>
        <div className={styles.outputPane}>
          <div className={styles.paneHead}>Salida HTTP <span>{current ? `${endpoints.length} rutas` : "Salida anterior"}</span></div>
          <div className={styles.output} role="region" aria-label="Rutas" tabIndex={0}>
            <div className={styles.result} key={compiled.source}>
              <ul className={styles.routes}>
                {endpoints.map(({ method, path }) => <li key={method + path}><b data-method={method}>{method}</b><code>{path}</code></li>)}
              </ul>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
