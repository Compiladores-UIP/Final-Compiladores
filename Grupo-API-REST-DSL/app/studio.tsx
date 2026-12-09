"use client";

import { useEffect, useRef, useState } from "react";
import {
  BracketsCurly,
  SquaresFour,
  Stack,
  GitBranch,
  ClockCounterClockwise,
  GearSix,
  ArrowUpRight,
  ArrowRight,
  BookOpen,
  Files,
  Play,
  Plus,
  CaretDown,
  Check,
  CheckCircle,
  Copy,
  DownloadSimple,
  FileCode,
  Code,
  TreeStructure,
  Terminal,
  Lightning,
  X,
  Trash,
  PencilSimple,
  Database,
  MagnifyingGlass,
  DotsThree,
  Command,
  FloppyDisk,
} from "@phosphor-icons/react";
import { useStudio } from "../lib/use-studio";
import { examples, exampleSource, findExample, type DslExample } from "../lib/dsl-examples";
import { useStudioPreferences } from "../lib/studio-preferences";
import { BusinessData, RecordForm } from "./business-data";
import { SiteNav } from "./site-nav";
const nav = [
  { name: "Compilador", icon: BracketsCurly },
  { name: "Recursos", icon: Stack },
  { name: "Datos", icon: Database },
  { name: "Endpoints", icon: GitBranch },
  { name: "Artefactos", icon: FileCode },
  { name: "Historial", icon: ClockCounterClockwise },
];
function availableName(name: string, definitions: { name: string }[]) {
  const existing = new Set(definitions.map((definition) => definition.name.toLowerCase()));
  let suggested = name;
  for (let suffix = 2; existing.has(suggested.toLowerCase()); suffix++) suggested = name + suffix;
  return suggested;
}

export default function Studio({ initialExample, initialResource }: { initialExample?: string; initialResource?: number }) {
  const studio = useStudio(initialResource);
  const preferences = useStudioPreferences();
  const [example, setExample] = useState<DslExample>();
  const handledExample = useRef(false);
  const {
    page,
    setPage,
    source,
    setSource,
    result,
    tab,
    setTab,
    file,
    setFile,
    error,
    toast,
    toastError,
    setToast,
    busy,
    loading,
    defs,
    selected,
    history,
    modal,
    setModal,
    name,
    setName,
    query,
    setQuery,
    records,
    json,
    setJson,
    response,
    method,
    setMethod,
    getById,
    setGetById,
    endpoints,
    recordId,
    setRecordId,
    health,
    authorized,
    keyDraft,
    setKeyDraft,
    requestBusy,
    versions,
    execution,
    active,
    pickDefinition,
    save,
    run,
    createDefinition,
    deleteDefinition,
    download,
    request,
    verifyKey,
    lock,
    showVersions,
    showExecution,
    editRecord,
    deleteRecord,
    output,
  } = studio;
  const edge = health?.artifactLanguage === "javascript";
  useEffect(() => {
    const preset = findExample(initialExample);
    if (!preset || !authorized || loading || handledExample.current) return;
    handledExample.current = true;
    setExample(preset);
    setName(availableName(preset.name, defs));
    setModal("new");
    window.history.replaceState(window.history.state, "", "/estudio");
  }, [authorized, defs, initialExample, loading, setModal, setName]);
  if (!health || (health.accounts && !authorized)) {
    const preset = findExample(initialExample);
    return <>
      <SiteNav current="Estudio" />
      <main className="studio-access">
        <section className="studio-access-intro" aria-labelledby="studio-access-title">
          <span className="project-icon"><BracketsCurly size={24} aria-hidden="true" /></span>
          <h1 id="studio-access-title">{loading ? "Abriendo el Estudio…" : health ? "Estudio de APIs REST" : "Forja no está disponible"}</h1>
          {!loading && health?.accounts && <>
            <p>{preset ? `Inicia sesión para abrir «${preset.title}» como borrador.` : "Inicia sesión para guardar tus recursos, publicar sus APIs y trabajar con sus datos."}</p>
            <a className="button primary" href={preset ? `/cuenta?ejemplo=${preset.id}` : "/cuenta"}>Iniciar sesión <ArrowRight size={17} aria-hidden="true" /></a>
          </>}
          {!loading && !health && <>
            <p>Puedes seguir probando el DSL en la portada.</p>
            <button className="button" onClick={() => window.location.reload()}>Reintentar</button>
          </>}
        </section>
        <nav className="studio-access-links" aria-label="Explorar Forja">
          <a href="/#demo"><Code size={22} aria-hidden="true" /><span><strong>Probar el DSL</strong><small>Compila y revisa las rutas, los tokens y el AST.</small></span><ArrowUpRight size={17} aria-hidden="true" /></a>
          <a href="/ejemplos"><Files size={22} aria-hidden="true" /><span><strong>Explorar ejemplos</strong><small>Prueba Inventario, Tareas o Biblioteca.</small></span><ArrowUpRight size={17} aria-hidden="true" /></a>
          <a href="/manual"><BookOpen size={22} aria-hidden="true" /><span><strong>Leer el manual</strong><small>Consulta la sintaxis y el flujo de publicación.</small></span><ArrowUpRight size={17} aria-hidden="true" /></a>
        </nav>
      </main>
    </>;
  }
  return (
    <div className="app-shell">
      <aside className="sidebar">
        <a className="studio-brand" href="/" aria-label="Forja, inicio">
          <span className="studio-brand-symbol"><BracketsCurly weight="bold" size={27} aria-hidden="true" /></span>
          forja<span className="studio-brand-mark" aria-hidden="true">®</span>
        </a>
        <div className="workspace">
          <span className="project-icon">
            <BracketsCurly size={20} />
          </span>
          <div>
            Proyecto REST<small>Estudio de compilación</small>
          </div>
        </div>
        <div className="nav-label">CONSTRUIR</div>
        <nav className="studio-sections" aria-label="Secciones del estudio">
          {nav.map((n) => (
            <button
              key={n.name}
              onClick={() => setPage(n.name)}
              className={page === n.name ? "nav-item active" : "nav-item"}
              aria-current={page === n.name ? "page" : undefined}
            >
              <n.icon size={19} />
              {n.name}
              {n.name === "Recursos" && (
                <span className="nav-count">{defs.length}</span>
              )}
            </button>
          ))}
        </nav>
        <div className="sidebar-projects">
          <div className="nav-label">
            TUS RECURSOS
            <button
              aria-label="Nuevo recurso"
              onClick={() => {
                setName("");
                setExample(undefined);
                setModal("new");
              }}
            >
              <Plus size={15} />
            </button>
          </div>
          {defs.map((d) => (
            <button
              className="resource-link"
              key={d.name}
              disabled={busy || requestBusy}
              onClick={() => {
                void pickDefinition(d);
                setPage("Compilador");
              }}
            >
              <span
                className={d.status === "Compilado" ? "dot green" : "dot"}
              />
              <span className="resource-name" title={d.name}>
                {d.name}
              </span>
              <span className="resource-ext">.rest</span>
            </button>
          ))}
        </div>
        <div className="sidebar-bottom">
          <div className="help-card">
            <span className="tiny-label">DEL LENGUAJE A LA API</span>
            <p>
              Una idea. Un recurso.
              <br />
              Todo lo que viene después.
            </p>
            <a href="/manual#3">
              Explorar la sintaxis <ArrowUpRight size={15} />
            </a>
          </div>
        </div>
      </aside>
      <main>
        <SiteNav current="Estudio" sidebarBrand />
        <nav className="studio-sections-mobile" aria-label="Secciones del estudio">
          {nav.map(({ name, icon: Icon }) => (
            <button key={name} onClick={() => setPage(name)} aria-current={page === name ? "page" : undefined}>
              <Icon size={17} aria-hidden="true" /> {name}
            </button>
          ))}
        </nav>
        <header className="topbar">
          <div>
            <span className="breadcrumb">Proyecto REST</span>
            <span className="slash">/</span>
            <span>{page}</span>
          </div>
          <div className="top-actions">
            <a href="/ejemplos" className="studio-action">Ejemplos</a>
            {!health?.accounts && <button className="studio-action" onClick={() => setModal("settings")}>
              <GearSix size={15} /> Configuración
            </button>}
          </div>
        </header>
        <div className="main-content">
          <div className="page-heading">
            <div>
              <div className="eyebrow">
                <span />
                ESTUDIO DE APIS REST <span className="version">V.1.0</span>
              </div>
              <h1>
                {page === "Compilador"
                  ? "De tu lenguaje a tu API."
                  : page === "Recursos"
                    ? "Cada recurso, una posibilidad."
                    : page === "Datos"
                      ? "Tus datos, en acción."
                      : page === "Endpoints"
                        ? "Tu API, ruta por ruta."
                        : page === "Artefactos"
                          ? "Código listo para continuar."
                          : "Historial de compilaciones."}
              </h1>
              <p>
                {page === "Datos"
                  ? "Crea, consulta, actualiza y elimina registros de tus recursos publicados."
                  : page === "Compilador"
                    ? "Define, compila y construye. Tu próxima API empieza con unas líneas."
                    : "Explora y administra los resultados de tu lenguaje."}
              </p>
            </div>
            <button
              className="button new-button"
              onClick={() => {
                setName("");
                setExample(undefined);
                setModal("new");
              }}
            >
              <Plus size={17} />
              Nuevo recurso
            </button>
          </div>
          {!loading && !health?.ready && (
            <div className="connection-notice" role="alert">
              <Database size={18} />
              <span>
                Forja no está disponible en este momento. Vuelve a cargar la página para reintentar.
              </span>
            </div>
          )}
          {!loading && health?.ready && !authorized && (
            <div className="connection-notice">
              <span className="dot orange" />
              <span>
                {health.accounts
                  ? "Crea una cuenta o inicia sesión para abrir tu espacio de trabajo."
                  : "Lectura pública. Autoriza la sesión para crear, editar, compilar o eliminar."}
              </span>
              {health.accounts ? <a className="studio-action" href="/cuenta">Acceder con correo <ArrowRight size={14} /></a> :
                <button onClick={() => setModal("settings")}>Autorizar escrituras <ArrowRight size={14} /></button>}
            </div>
          )}
          {busy && (
            <div className="compilation-progress" role="status">
              <Lightning size={18} />
              <span>
                Analizando la fuente y publicando la API.
              </span>
            </div>
          )}
          <div className="project-bar">
            <div className="project-identity">
              <span className="project-icon">
                <SquaresFour size={21} />
              </span>
              <div>
                <strong>{selected || "Selecciona un recurso"}</strong>
                <span>
                  REST DSL <span className="inline-dot">·</span>{" "}
                  {active ? `Versión ${active.version}` : "Definición"}
                </span>
              </div>
              <span className="badge">
                {active?.status === "Borrador" && active?.publishedCompilationId
                  ? "Cambios sin publicar"
                  : active?.status || "Proyecto local"}
              </span>
            </div>
            <a href="/manual" className="studio-action">
              Guía de inicio
              <ArrowUpRight size={15} />
            </a>
          </div>
          {page === "Compilador" ? (
            <>
              <div className="pipeline">
                {[
                  {
                    n: "01",
                    title: "Código fuente",
                    sub: "Tu definición DSL",
                    icon: Code,
                  },
                  {
                    n: "02",
                    title: "Análisis",
                    sub: "Léxico · sintáctico · semántico",
                    icon: TreeStructure,
                  },
                  {
                    n: "03",
                    title: "Generación",
                    sub: edge ? "Modelo · JavaScript · OpenAPI" : "C# · DbContext · SQL",
                    icon: Lightning,
                  },
                  {
                    n: "04",
                    title: "API REST",
                    sub: "Compilación y ejecución real",
                    icon: GitBranch,
                  },
                ].map((s, i) => (
                  <div
                    className={"pipeline-step " + (i === 0 ? "current" : "")}
                    key={s.n}
                  >
                    <span className="step-num">{s.n}</span>
                    <s.icon size={21} />
                    <div>
                      <strong>{s.title}</strong>
                      <small>{s.sub}</small>
                    </div>
                    {i < 3 && <ArrowRight className="step-arrow" size={17} />}
                  </div>
                ))}
              </div>
              <div className="workbench">
                <section className="editor-panel">
                  <div className="panel-title">
                    <span>
                      <Code size={17} />
                      Editor de recurso
                    </span>
                    <span className="tiny-label">
                      REST DSL <span className="orange-dot">●</span>
                    </span>
                  </div>
                  <div className="editor-toolbar">
                    <button className="file-tab">
                      <FileCode size={15} />
                      {selected.toLowerCase()}.rest
                      <span className="dot orange" />
                    </button>
                    <button
                      title="Versiones de la fuente"
                      disabled={!active || busy}
                      onClick={showVersions}
                    >
                      <ClockCounterClockwise size={16} />
                    </button>
                    <button
                      title="Guardar definición"
                      disabled={busy || !active}
                      onClick={save}
                    >
                      <FloppyDisk size={17} />
                    </button>
                  </div>
                  <div className="code-editor" data-editor={preferences.editor} data-text={preferences.text}>
                    <div className="line-numbers">
                      {source.split("\n").map((_, i) => (
                        <div key={i}>{i + 1}</div>
                      ))}
                    </div>
                    <div className="editor-input">
                      <pre aria-hidden="true">
                        {source.split("\n").map((line, i) => (
                          <div key={i}>
                            {line
                              .split(
                                /(\/\/.*|\b(?:RECURSO|OPERACIONES|GET|POST|PUT|DELETE)\b|\b(?:entero|texto|decimal|booleano|fecha)\b|[{}:])/g,
                              )
                              .map((part, j) => (
                                <span
                                  key={j}
                                  className={
                                    part.startsWith("//")
                                      ? "comment"
                                      : /^(RECURSO|OPERACIONES|GET|POST|PUT|DELETE)$/.test(
                                            part,
                                          )
                                        ? "keyword"
                                        : /^(entero|texto|decimal|booleano|fecha)$/.test(
                                              part,
                                            )
                                          ? "type"
                                          : /^[{}:]$/.test(part)
                                            ? "punctuation"
                                            : ""
                                  }
                                >
                                  {part}
                                </span>
                              ))}
                            {"\n"}
                          </div>
                        ))}
                      </pre>
                      <textarea
                        spellCheck={false}
                        aria-label="Código fuente DSL"
                        disabled={busy}
                        value={source}
                        onChange={(e) => setSource(e.target.value)}
                        onKeyDown={(e) => {
                            if (e.key === "Tab" && !e.shiftKey && !e.altKey && !e.ctrlKey) {
                            e.preventDefault();
                            const t = e.currentTarget;
                            setSource(
                              source.slice(0, t.selectionStart) +
                                "  " +
                                source.slice(t.selectionEnd),
                            );
                          }
                        }}
                      />
                    </div>
                  </div>
                  <div className="editor-status">
                    <span>
                      <span className="dot green" /> {source.split("\n").length}{" "}
                      líneas <span className="status-separator">|</span> UTF-8
                    </span>
                    <span>REST DSL</span>
                  </div>
                  <div className="editor-footer">
                    <span>
                      <span className="shortcut">⌘ ↵</span> Dar forma a tu idea
                    </span>
                    <button
                      className="button primary"
                      disabled={busy || !active || !health?.ready}
                      onClick={run}
                    >
                      <Play weight="fill" size={14} />
                      {busy ? "Compilando…" : "Compilar recurso"}
                      <span className="button-shortcut">↵</span>
                    </button>
                  </div>
                </section>
                <section className="output-panel">
                  <div className="panel-title">
                    <span>
                      <Terminal size={17} />
                      Resultado de compilación
                    </span>
                    <span className={error ? "result-error" : "result-success"}>
                      <span className={"dot " + (error ? "orange" : "green")} />
                      {error
                        ? "Con errores"
                        : busy
                          ? "Construyendo API…"
                          : active?.publishedCompilationId
                            ? "API publicada"
                            : "Sin compilar"}
                    </span>
                  </div>
                  <div className="output-tabs">
                    {["Código C#", "Tokens", "AST"].map((t) => (
                      <button
                        className={tab === t ? "selected" : ""}
                        onClick={() => setTab(t)}
                        key={t}
                      >
                        {t === "Código C#" ? (
                          <FileCode size={15} />
                        ) : t === "Tokens" ? (
                          <BracketsCurly size={15} />
                        ) : (
                          <TreeStructure size={15} />
                        )}
                        {edge && t === "Código C#" ? "Código" : t}
                        {t === "Código C#" && (
                          <span>{Object.keys(result.files).length}</span>
                        )}
                      </button>
                    ))}
                    <button
                      className="copy-button"
                      title="Copiar resultado"
                      onClick={() => {
                        navigator.clipboard.writeText(output);
                        setToast("Resultado copiado");
                      }}
                    >
                      <Copy size={16} />
                    </button>
                  </div>
                  <div className="output-filebar">
                    {tab === "Código C#" ? (
                      <>
                        <FileCode size={15} />
                        <select
                          aria-label="Archivo generado"
                          value={file}
                          onChange={(e) => setFile(e.target.value)}
                        >
                          {Object.keys(result.files).map((f) => (
                            <option key={f}>{f}</option>
                          ))}
                        </select>
                        <span>{edge ? "JavaScript / JSON" : "C# / .NET"}</span>
                      </>
                    ) : (
                      <span>
                        {tab === "Tokens"
                          ? `${result.tokens.length} tokens identificados`
                          : "Árbol de sintaxis abstracta"}
                      </span>
                    )}
                  </div>
                  <div className="generated-code">
                    {error ? (
                      <div className="error-box">
                        <X size={20} />
                        <strong>No se pudo compilar</strong>
                        <p>{error}</p>
                        <small>
                          Corrige el código fuente y vuelve a intentarlo.
                        </small>
                      </div>
                    ) : (
                      <pre>
                        {output.split("\n").map((line, i) => (
                          <div key={i}>
                            <span className="output-line">{i + 1}</span>
                            <span>
                              {line
                                .split(
                                  /(public|class|namespace|using|int|string|decimal|bool|DateTime|get|set)/g,
                                )
                                .map((p, j) => (
                                  <span
                                    key={j}
                                    className={
                                      /^(public|class|namespace|using|get|set)$/.test(
                                        p,
                                      )
                                        ? "code-purple"
                                        : /^(int|string|decimal|bool|DateTime)$/.test(
                                              p,
                                            )
                                          ? "code-blue"
                                          : ""
                                    }
                                  >
                                    {p}
                                  </span>
                                ))}
                            </span>
                          </div>
                        ))}
                      </pre>
                    )}
                  </div>
                  <div className="output-footer">
                    <span>
                      <CheckCircle size={15} weight="fill" />
                      {error
                        ? "Revisa los diagnósticos"
                        : active?.publishedCompilationId
                          ? (edge ? "Modelo publicado" : "Build verificado")
                          : "Esperando compilación"}
                      <span className="status-separator">·</span>
                      {result.ast.fields.length} campos validados
                    </span>
                    <button onClick={download}>
                      <DownloadSimple size={15} />
                      Exportar
                    </button>
                  </div>
                </section>
              </div>
              <div className="bottom-grid">
                <section className="endpoints-card">
                  <div className="section-heading">
                    <h2>
                      <GitBranch size={18} />
                      Endpoints generados{" "}
                      <span className="count-pill">{endpoints.length}</span>
                    </h2>
                    <button onClick={() => setPage("Endpoints")}>
                      Explorar API
                      <ArrowUpRight size={15} />
                    </button>
                  </div>
                  <div className="endpoint-list">
                    {endpoints.map((endpoint) => (
                      <button
                        key={endpoint.method + endpoint.path}
                        className="endpoint-row"
                        onClick={() => {
                          setMethod(endpoint.method);
                          setGetById(endpoint.byId);
                          setPage("Endpoints");
                        }}
                      >
                        <span
                          className={"method " + endpoint.method.toLowerCase()}
                        >
                          {endpoint.method}
                        </span>
                        <code>{endpoint.path}</code>
                        <span className="endpoint-desc">
                          {
                            (
                              {
                                GET: "Listar recursos",
                                POST: "Crear recurso",
                                PUT: "Actualizar recurso",
                                DELETE: "Eliminar recurso",
                              } as Record<string, string>
                            )[endpoint.method]
                          }
                          {endpoint.byId && " por ID"}
                        </span>
                        <ArrowUpRight size={14} />
                      </button>
                    ))}
                  </div>
                </section>
                <section className="build-card">
                  <div className="build-card-top">
                    <span className="build-icon">
                      <Stack size={22} />
                    </span>
                    <span className="tiny-label">
                      LA SALIDA ES SOLO EL COMIENZO
                    </span>
                  </div>
                  <h2>
                    Menos estructura.
                    <br />
                    Más posibilidades.
                  </h2>
                  <p>
                    Tu definición se transforma en modelos, contexto de datos y
                    endpoints. Tú decides qué construir después.
                  </p>
                  <div className="build-tags">
                    <span>{edge ? "JavaScript" : "C#"}</span>
                    <span>OpenAPI</span>
                  </div>
                  <button onClick={() => setPage("Artefactos")}>
                    Ver artefactos generados
                    <ArrowRight size={17} />
                  </button>
                </section>
              </div>
            </>
          ) : null}
          {page === "Recursos" && (
            <section className="management">
              <div className="section-heading">
                <h2>
                  Definiciones de recursos{" "}
                  <span className="count-pill">{defs.length}</span>
                </h2>
                <div className="search">
                  <MagnifyingGlass size={16} />
                  <input
                    placeholder="Buscar recurso…"
                    value={query}
                    onChange={(e) => setQuery(e.target.value)}
                  />
                </div>
              </div>
              <table>
                <thead>
                  <tr>
                    <th>RECURSO</th>
                    <th>ESTADO</th>
                    <th>FUENTE</th>
                    <th>ACCIONES</th>
                  </tr>
                </thead>
                <tbody>
                  {defs
                    .filter((d) =>
                      d.name.toLowerCase().includes(query.toLowerCase()),
                    )
                    .map((d) => (
                      <tr key={d.name}>
                        <td>
                          <FileCode size={18} /> {d.name}
                        </td>
                        <td>
                          <span className="badge">{d.status}</span>
                        </td>
                        <td>
                          <code>{d.name.toLowerCase()}.rest</code>
                        </td>
                        <td>
                          <button
                            title="Editar recurso"
                            disabled={busy || requestBusy}
                            onClick={() => {
                              void pickDefinition(d);
                              setPage("Compilador");
                            }}
                          >
                            <PencilSimple size={18} />
                          </button>
                          <button
                            disabled={
                              d.status !== "Borrador" ||
                              !!d.publishedCompilationId
                            }
                            title="Eliminar borrador"
                            onClick={() => {
                              setName(d.name);
                              setModal("delete");
                            }}
                          >
                            <Trash size={18} />
                          </button>
                        </td>
                      </tr>
                    ))}
                </tbody>
              </table>
              <p className="management-note">
                Solo se eliminan borradores nunca publicados. Las fuentes se
                guardan por versión.
              </p>
            </section>
          )}
          {page === "Artefactos" && (
            <section className="management">
              <div className="section-heading">
                <h2>Salida de {result.ast.name}</h2>
                <button className="button" onClick={download}>
                  <DownloadSimple />
                  Exportar todo
                </button>
              </div>
              {Object.entries(result.files).map(([n, c]) => (
                <details className="artifact" key={n}>
                  <summary>
                    <FileCode size={20} />
                    {n}
                    <span>{c.length} bytes</span>
                  </summary>
                  <pre>{c}</pre>
                </details>
              ))}
            </section>
          )}
          {page === "Historial" && (
            <section className="management">
              <div className="section-heading">
                <h2>Historial de compilaciones</h2>
              </div>
              {history.length ? (
                history.map((h, i) => (
                  <div className="history-row" key={i}>
                    <CheckCircle
                      size={22}
                      color={h.state === "Completada" ? "#34896c" : "#c75b39"}
                    />
                    <strong>
                      {h.name} · v{h.sourceVersion}
                    </strong>
                    <span>
                      {h.state} · {h.artifactCount} artefactos
                    </span>
                    <time>{new Date(h.createdAt).toLocaleString("es")}</time>
                    <button
                      title="Ver evidencia de compilación"
                      onClick={() => showExecution(h.id)}
                    >
                      <ArrowUpRight size={17} />
                    </button>
                  </div>
                ))
              ) : (
                <div className="empty-state">
                  <ClockCounterClockwise size={40} />
                  <h2>Tu historia empieza aquí</h2>
                  <p>Compila un recurso para registrar la primera ejecución.</p>
                  <button
                    className="button"
                    onClick={() => setPage("Compilador")}
                  >
                    Ir al compilador
                    <ArrowRight />
                  </button>
                </div>
              )}
            </section>
          )}
          {page === "Datos" && <BusinessData studio={studio} />}
          {page === "Endpoints" && (
            <section className="management">
              <div className="section-heading">
                <h2>
                  <GitBranch />
                  Explorador de API · {result.ast.name}
                </h2>
                {active?.publishedCompilationId && <a
                  className="button"
                  href={`/backend/runtime/${active.id}/swagger/index.html`}
                  target="_blank"
                  rel="noreferrer"
                >
                  Swagger / OpenAPI
                  <ArrowUpRight size={14} />
                </a>}
              </div>
              <p className="management-note">
                Ejecuta solicitudes HTTP contra la API publicada. Confirma las eliminaciones antes de enviarlas.
              </p>
              <div className="request-bar">
                <select
                  value={method}
                  onChange={(e) => {
                    setMethod(e.target.value);
                    setGetById(false);
                  }}
                >
                  {result.ast.operations.map((o) => (
                    <option key={o}>{o}</option>
                  ))}
                </select>
                <code>{result.ast.route}</code>
                {method === "GET" && (
                  <label className="get-id-toggle">
                    <input
                      type="checkbox"
                      checked={getById}
                      onChange={(e) => setGetById(e.target.checked)}
                    />
                    Por ID
                  </label>
                )}
                {(["PUT", "DELETE"].includes(method) ||
                  (method === "GET" && getById)) && (
                  <input
                    type="number"
                    min="1"
                    aria-label="ID del registro"
                    value={recordId}
                    onChange={(e) => setRecordId(e.target.value)}
                  />
                )}
                <button
                  className="button primary"
                  disabled={requestBusy || !active?.publishedCompilationId}
                  onClick={() =>
                    method === "DELETE" ? setModal("delete-record") : request()
                  }
                >
                  <Play size={15} />
                  Ejecutar
                </button>
              </div>
              <div className="request-grid">
                <div>
                  <h3>Cuerpo de la solicitud</h3>
                  <textarea
                    aria-label="JSON de la solicitud"
                    value={json}
                    onChange={(e) => setJson(e.target.value)}
                    spellCheck={false}
                  />
                </div>
                <div>
                  <h3>
                    Respuesta <span className="tiny-label">JSON</span>
                  </h3>
                  <pre>
                    {response || "Ejecuta una solicitud para ver el resultado."}
                  </pre>
                </div>
              </div>
              <div className="section-heading">
                <h2>
                  <Database size={18} />
                  Registros <span className="count-pill">{records.length}</span>
                </h2>
                {result.ast.operations.includes("POST") && (
                  <button
                    onClick={() => {
                      setMethod("POST");
                      document
                        .querySelector<HTMLTextAreaElement>(
                          '[aria-label="JSON de la solicitud"]',
                        )
                        ?.focus();
                    }}
                  >
                    <Plus size={15} />
                    Nuevo registro
                  </button>
                )}
              </div>
              {records.length ? (
                <div className="records-scroll">
                  <table>
                    <thead>
                      <tr>
                        {Object.keys(records[0]).map((k) => (
                          <th key={k}>{k}</th>
                        ))}
                        <th>ACCIONES</th>
                      </tr>
                    </thead>
                    <tbody>
                      {records.map((r, i) => (
                        <tr key={i}>
                          {Object.values(r).map((v, j) => (
                            <td key={j}>{String(v)}</td>
                          ))}
                          <td>
                            {result.ast.operations.includes("PUT") && (
                              <button
                                title="Editar registro"
                                onClick={() => editRecord(r)}
                              >
                                <PencilSimple size={17} />
                              </button>
                            )}
                            {result.ast.operations.includes("DELETE") && (
                              <button
                                title="Eliminar registro"
                                onClick={() => deleteRecord(r)}
                              >
                                <Trash size={17} />
                              </button>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              ) : (
                <p className="management-note">
                  Todavía no hay registros. Envía una solicitud POST para crear
                  el primero.
                </p>
              )}
            </section>
          )}
          <footer className="page-footer">
            <span>
              Compilador REST DSL
            </span>
            <span>
              Hecho para construir.<span className="footer-mark">✳</span>
            </span>
          </footer>
        </div>
      </main>
      {toast && (
        <div className={toastError ? "toast toast-error" : "toast"} role={toastError ? "alert" : "status"}>
          {toastError ? <X size={20} /> : <CheckCircle size={20} />}
          {toast}
          <button aria-label="Cerrar aviso" onClick={() => setToast("")}>
            <X size={16} />
          </button>
        </div>
      )}
      {modal && (
        <div className="modal-overlay" onClick={() => setModal("")}>
          <section
            className="modal"
            role="dialog"
            aria-modal="true"
            aria-label={
              modal === "record-create"
                ? `Crear registro de ${selected}`
                : modal === "record-edit"
                  ? `Editar registro de ${selected}`
                  : modal === "delete" || modal === "delete-record"
                    ? "Confirmar eliminación"
                    : modal === "new"
                      ? "Crear recurso"
                      : "Detalle del proyecto"
            }
            onClick={(e) => e.stopPropagation()}
          >
            <button
              className="modal-close"
              aria-label="Cerrar"
              onClick={() => setModal("")}
            >
              <X size={20} />
            </button>
            {modal === "record-create" || modal === "record-edit" ? (
              <RecordForm studio={studio} />
            ) : modal === "new" ? (
              <>
                <span className="eyebrow">CONSTRUYE ALGO NUEVO</span>
                <h2>Todo empieza con un nombre.</h2>
                <p>
                  Usa un identificador sin espacios ni acentos para tu recurso.
                </p>
                <form
                  onSubmit={(e) => {
                    e.preventDefault();
                    void createDefinition(example);
                  }}
                >
                  <label>
                    Plantilla
                    <select aria-label="Plantilla" value={example?.id ?? ""} onChange={(event) => {
                      const preset = findExample(event.target.value);
                      if (preset) setName(availableName(preset.name, defs));
                      setExample(preset);
                    }}>
                      <option value="">En blanco</option>
                      {examples.map((item) => <option key={item.id} value={item.id}>{item.title}</option>)}
                    </select>
                  </label>
                  <label>
                    Nombre del recurso
                    <input
                      autoFocus
                      value={name}
                      onChange={(e) => setName(e.target.value)}
                      placeholder="Ej. Proveedor"
                      required
                    />
                  </label>
                  {example && <pre>{exampleSource(example, name || example.name)}</pre>}
                  <button className="button primary" type="submit">
                    <Plus />
                    Crear recurso
                  </button>
                </form>
              </>
            ) : modal === "delete" || modal === "delete-record" ? (
              <>
                <Trash size={30} />
                <h2>
                  ¿Eliminar{" "}
                  {modal === "delete" ? name : "el registro " + recordId}?
                </h2>
                <p>
                  Esta acción eliminará el registro. No
                  se puede deshacer.
                </p>
                <button
                  className="button primary"
                  disabled={requestBusy}
                  onClick={() =>
                    modal === "delete" ? deleteDefinition() : request()
                  }
                >
                  Confirmar eliminación
                </button>
              </>
            ) : modal === "sources" ? (
              <>
                <ClockCounterClockwise size={28} />
                <h2>Versiones de {selected}</h2>
                <p>Cada guardado conserva la fuente original.</p>
                {versions.map((v) => (
                  <details className="source-version" key={v.version}>
                    <summary>
                      Versión {v.version} ·{" "}
                      {new Date(v.createdAt).toLocaleString("es")}
                    </summary>
                    <pre>{v.source}</pre>
                    <button
                      className="button"
                      onClick={() => {
                        setSource(v.source);
                        setModal("");
                        setToast(
                          "Fuente cargada en el editor. Guarda para crear una nueva versión.",
                        );
                      }}
                    >
                      Cargar en el editor
                    </button>
                  </details>
                ))}
              </>
            ) : modal === "execution" ? (
              <>
                <Terminal size={28} />
                <h2>Evidencia de compilación</h2>
                <span className="badge">{execution?.state}</span>
                <p>{execution?.diagnostics}</p>
                <h3>Fuente original</h3>
                <pre>{execution?.source}</pre>
                {execution?.artifacts.map((a) => (
                  <details className="source-version" key={a.name}>
                    <summary>{a.name}</summary>
                    <pre>{a.content}</pre>
                  </details>
                ))}
              </>
            ) : modal === "settings" ? (
              <>
                <GearSix size={30} />
                <h2>{health?.accounts ? "Accede a tu cuenta" : "Credencial de escritura"}</h2>
                {health?.accounts ? <>
                  <p>Inicia sesión para acceder a tus recursos.</p>
                  <a className="documentation-link" href="/cuenta">Ir a Cuenta <ArrowRight size={15} /></a>
                </> : <>
                <p>
                  Introduce la credencial de operación. Se conserva únicamente durante esta sesión del navegador.
                </p>
                <form
                  onSubmit={(e) => {
                    e.preventDefault();
                    void verifyKey();
                  }}
                >
                  <label>
                    Credencial de escritura
                    <input
                      type="password"
                      autoComplete="off"
                      value={keyDraft}
                      onChange={(e) => setKeyDraft(e.target.value)}
                      placeholder="X-Api-Key"
                      required
                      minLength={32}
                    />
                  </label>
                  <button className="button primary" type="submit">
                    Autorizar escrituras
                    <Check size={15} />
                  </button>
                  {authorized && (
                    <button className="button" type="button" onClick={lock}>
                      Bloquear sesión
                    </button>
                  )}
                </form>
                </>}
              </>
            ) : null}
          </section>
        </div>
      )}
    </div>
  );
}
