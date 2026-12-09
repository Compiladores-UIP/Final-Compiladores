"use client";

import { useEffect, useLayoutEffect, useRef, useState, type PointerEvent } from "react";
import { ArrowLeft, ArrowRight, ArrowUpRight, BookOpen, BracketsCurly, ListBullets } from "@phosphor-icons/react";
import { SiteNav } from "../site-nav";
import { useStudioPreferences } from "../../lib/studio-preferences";
import styles from "./reader.module.css";

const source = `RECURSO Producto {
  id: entero
  nombre: texto
  precio: decimal
}

OPERACIONES { GET POST PUT DELETE }`;

const spreads = [
  {
    title: "Del DSL a una API REST",
    chapter: "Portada",
    body: "Escribe la forma de un recurso y las operaciones que admite. Forja convierte esa definición en un modelo ejecutable, documentación OpenAPI y una API que conserva tus datos.",
    note: "Empieza con Producto. Con el mismo recurso podrás seguir la compilación y probar las cuatro operaciones del CRUD.",
    label: "FUENTE DE TRABAJO",
    code: source,
  },
  {
    title: "Abre tu espacio de trabajo",
    chapter: "Cuenta y acceso",
    body: "En Cuenta, introduce tu correo y completa la verificación. Introduce el código de un solo uso que recibas para crear tu cuenta o volver a entrar.",
    note: "Para conectar otra aplicación, genera una clave personal desde Cuenta. Ahí puedes consultar cuándo vence o revocarla.",
    label: "CLIENTE HTTP",
    code: "GET /backend/api/productos\nX-Api-Key: <tu_clave_personal>",
  },
  {
    title: "Escribe el recurso",
    chapter: "Sintaxis",
    body: "Empieza con RECURSO, el nombre del modelo y un bloque de campos. Escribe cada campo como nombre: tipo. Declara exactamente un id de tipo entero y usa nombres únicos. Después elige las operaciones HTTP que el recurso debe exponer.",
    note: "Tipos admitidos: entero, texto, decimal, booleano y fecha. Usa identificadores ASCII y un recurso por fuente. Las líneas que empiezan con // son comentarios.",
    label: "GRAMÁTICA EN USO",
    code: source,
  },
  {
    title: "Sigue la compilación",
    chapter: "Tokens y AST",
    body: "En Compilador, crea Producto, pega el DSL y pulsa Compilar. Revisa Tokens para ver las piezas reconocidas y el AST para comprobar el nombre, los campos y las operaciones. Si hay errores, ajusta la fuente y vuelve a compilar.",
    note: "Abre Artefactos para ver el modelo publicado, su código y la especificación OpenAPI. Descarga el ZIP para inspeccionarlos fuera del estudio.",
    label: "DEL CÓDIGO AL MODELO",
    code: "Fuente DSL\n  → Tokens con posición\n  → AST del recurso\n  → Validación semántica\n  → Modelo publicado + OpenAPI",
  },
  {
    title: "Prueba el CRUD",
    chapter: "API y datos",
    body: "Abre Datos o Swagger. Crea un producto enviando nombre y precio. Consulta la lista, copia el id devuelto y úsalo para actualizar o borrar ese registro. Confirma el borrado en la interfaz o con confirm=true en la API.",
    note: "Usa el número que devuelve la creación del registro. Un recurso debe estar publicado y la operación debe estar declarada en su DSL.",
    label: "RUTAS PUBLICADAS",
    code: "GET    /backend/api/productos\nPOST   /backend/api/productos\nGET    /backend/api/productos/{id}\nPUT    /backend/api/productos/{id}\nDELETE /backend/api/productos/{id}?confirm=true\n\n{ \"nombre\": \"Cuaderno\", \"precio\": 2.50 }",
  },
  {
    title: "Evoluciona el modelo",
    chapter: "Versiones",
    body: "En Recursos, edita el DSL y guarda una nueva versión. Publica de nuevo para aplicar los cambios. Puedes añadir campos y ajustar operaciones. Los campos publicados conservan su tipo y el recurso publicado conserva su nombre.",
    note: "Consulta Historial para recuperar la fuente de una compilación y sus artefactos. Desde Recursos puedes eliminar borradores que nunca fueron publicados.",
    label: "UNA REVISIÓN COMPATIBLE",
    code: "RECURSO Producto {\n  id: entero\n  nombre: texto\n  precio: decimal\n  disponible: booleano\n}\n\nOPERACIONES { GET POST PUT DELETE }",
  },
  {
    title: "Resuelve una solicitud fallida",
    chapter: "Diagnóstico",
    body: "Revisa el estado y el detalle de la respuesta antes de volver a intentar la operación. En Historial puedes ver el diagnóstico de una compilación. Swagger documenta las rutas y el modelo de cada API publicada.",
    note: "Si no llega el código, comprueba el correo y la carpeta de spam. Si Forja te pide esperar, reintenta cuando termine la espera.",
    label: "ESTADOS FRECUENTES",
    code: "400  Datos o parámetros inválidos\n401  Inicia sesión o revisa tu credencial\n404  Ruta o registro inexistente\n409  Estado o versión en conflicto\n422  Corrige el DSL\n429  Límite de solicitudes alcanzado",
  },
];

const number = (value: number) => String(value).padStart(2, "0");

type PageTurn = { from: number; to: number; dragging?: boolean };
type Drag = {
  pointer: number;
  start: number;
  width: number;
  to: number;
  direction: 1 | -1;
  progress: number;
  moved: boolean;
  reduced: boolean;
};

const stripCount = 6;
const strips = Array.from({ length: stripCount }, (_, index) => index);

function bendLeaf(sheet: HTMLElement, { direction, width, progress }: Drag, position = progress) {
  const angle = Math.acos(1 - 2 * position);
  const bend = Math.sin(Math.PI * position) * 1.1;
  const stripWidth = width / (2 * stripCount);
  let x = 0;
  let depth = 0;
  for (const [index, band] of Array.from(sheet.children).entries()) {
    if (!(band instanceof HTMLElement)) continue;
    const rotation = Math.max(0, Math.min(Math.PI, angle + bend * ((index + 0.5) / stripCount - 0.5)));
    band.style.transform = `translate3d(${direction * x}px, 0, ${depth}px) rotateY(${-direction * rotation}rad)`;
    x += Math.cos(rotation) * stripWidth;
    depth += Math.sin(rotation) * stripWidth;
  }
}

function Paper({ index, preview = false }: { index: number; preview?: boolean }) {
  const spread = spreads[index];
  return (
    <article className={styles.paper}>
      <div className={styles.strap}><BookOpen size={16} /> {spread.chapter}<span>{number(index + 1)}</span></div>
      {preview ? <p className={styles.title}>{spread.title}</p> : <h1 className={styles.title}>{spread.title}</h1>}
      <p className={styles.lead}>{spread.body}</p>
      <p className={styles.note}>{spread.note}</p>
      {index === 1 && !preview && <a href="/cuenta" className={styles.inline}>Ir a Cuenta <ArrowUpRight size={15} /></a>}
      {index === 2 && !preview && <a href="/ejemplos" className={styles.inline}>Explorar ejemplos <ArrowUpRight size={15} /></a>}
    </article>
  );
}

function Plate({ index, preview = false }: { index: number; preview?: boolean }) {
  const spread = spreads[index];
  return (
    <aside className={styles.plate} aria-label={spread.label}>
      <div className={styles.plateCaption}><span>{spread.label}</span><BracketsCurly size={23} /></div>
      <pre tabIndex={preview ? undefined : 0}><code>{spread.code}</code></pre>
      <div className={styles.folio}><span>FORJA / REST DSL</span><span>{number(index + 1)}</span></div>
    </aside>
  );
}

function LeafSides({ turn, forward }: { turn: PageTurn; forward: boolean }) {
  return <>
    <div className={`${styles.face} ${styles.desktopFace}`}>{forward ? <Plate index={turn.from} preview /> : <Paper index={turn.from} preview />}</div>
    <div className={`${styles.face} ${styles.reverse} ${styles.desktopFace}`}>{forward ? <Paper index={turn.to} preview /> : <Plate index={turn.to} preview />}</div>
  </>;
}

export function ManualReader() {
  const preferences = useStudioPreferences();
  const [index, setIndex] = useState(0);
  const [turn, setTurn] = useState<PageTurn | null>(null);
  const touch = useRef<{ x: number; y: number } | null>(null);
  const book = useRef<HTMLDivElement>(null);
  const leaf = useRef<HTMLDivElement>(null);
  const drag = useRef<Drag | null>(null);
  const release = useRef<number | null>(null);
  function cancelRelease() {
    if (release.current !== null) cancelAnimationFrame(release.current);
    release.current = null;
  }
  function commit(next: number) {
    window.history.pushState(null, "", `#${next + 1}`);
    setIndex(next);
  }
  function go(next: number, animate = false) {
    if (next === index || next < 0 || next >= spreads.length) return;
    cancelRelease();
    drag.current = null;
    setTurn(animate && preferences.motion === "sistema" && !window.matchMedia("(prefers-reduced-motion: reduce)").matches
      ? { from: index, to: next }
      : null);
    commit(next);
  }
  useLayoutEffect(() => {
    if (turn?.dragging && drag.current && leaf.current) {
      bendLeaf(leaf.current, drag.current);
    }
  }, [turn]);
  useEffect(() => {
    function sync() {
      cancelRelease();
      drag.current = null;
      const value = Number(window.location.hash.slice(1)) - 1;
      setIndex(Number.isInteger(value) && value >= 0 && value < spreads.length ? value : 0);
      setTurn(null);
    }
    sync();
    window.addEventListener("hashchange", sync);
    return () => {
      cancelRelease();
      window.removeEventListener("hashchange", sync);
    };
  }, []);

  function takeCorner(event: PointerEvent<HTMLButtonElement>, direction: 1 | -1) {
    const to = index + direction;
    if (event.pointerType !== "mouse" || event.button !== 0 || drag.current ||
      release.current !== null || !book.current || to < 0 || to >= spreads.length) return;
    event.currentTarget.setPointerCapture(event.pointerId);
    drag.current = {
      pointer: event.pointerId, start: event.clientX, width: book.current.clientWidth,
      to, direction, progress: 0, moved: false,
      reduced: preferences.motion === "reducido" || window.matchMedia("(prefers-reduced-motion: reduce)").matches,
    };
  }
  function pullCorner(event: PointerEvent<HTMLButtonElement>) {
    const gesture = drag.current;
    if (!gesture || gesture.pointer !== event.pointerId) return;
    const shift = (gesture.start - event.clientX) * gesture.direction;
    gesture.progress = Math.max(0, Math.min(0.995, shift / gesture.width));
    if (!gesture.moved && Math.abs(event.clientX - gesture.start) > 5) {
      gesture.moved = true;
      if (!gesture.reduced) setTurn({ from: index, to: gesture.to, dragging: true });
    }
    if (gesture.moved && leaf.current && leaf.current.dataset.dragging === "true") {
      bendLeaf(leaf.current, gesture);
    }
  }
  function releaseCorner(event: PointerEvent<HTMLButtonElement>, cancelled = false) {
    const gesture = drag.current;
    if (!gesture || gesture.pointer !== event.pointerId) return;
    drag.current = null;
    const advance = !cancelled && (!gesture.moved || gesture.progress >= 0.32);
    if (!gesture.moved) {
      if (advance) go(gesture.to, true);
      return;
    }
    const sheet = leaf.current;
    if (gesture.reduced || sheet?.dataset.dragging !== "true") {
      setTurn(null);
      if (advance) commit(gesture.to);
      return;
    }
    const started = performance.now();
    const end = advance ? 1 : 0;
    const settle = (now: number) => {
      const fraction = Math.min(1, (now - started) / 260);
      bendLeaf(sheet, gesture, gesture.progress + (end - gesture.progress) * (1 - (1 - fraction) ** 3));
      if (fraction < 1) {
        release.current = requestAnimationFrame(settle);
        return;
      }
      release.current = null;
      setTurn(null);
      if (advance) commit(gesture.to);
    };
    release.current = requestAnimationFrame(settle);
  }
  const forward = turn && turn.to > turn.from;
  return (
    <>
    <SiteNav current="Manual" />
    <main className={styles.reader}
      onKeyDown={(event) => {
        if (event.altKey || event.ctrlKey || event.metaKey ||
          (event.target instanceof HTMLElement && event.target.closest("select, pre"))) return;
        if (event.key === "ArrowRight" || event.key === "ArrowLeft") {
          event.preventDefault();
          go(index + (event.key === "ArrowRight" ? 1 : -1));
        }
      }}>
      <div className={styles.desk}>
        <nav className={styles.index} aria-label="Índice del manual">
          <p><ListBullets size={17} /> Contenido</p>
          {spreads.map((item, position) => (
            <a href={`#${position + 1}`} key={item.chapter} aria-current={position === index ? "page" : undefined}
              onClick={(event) => {
                if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                go(position, event.detail > 0);
              }}>
              <span>{number(position + 1)}</span>{item.chapter}
            </a>
          ))}
        </nav>
        <div className={styles.volume}>
          <label className={styles.mobileIndex}>
            <ListBullets size={18} aria-hidden="true" /> Capítulo
            <select value={index} onChange={(event) => go(Number(event.target.value))}>
              {spreads.map(({ chapter }, i) => <option key={chapter} value={i}>{number(i + 1)} · {chapter}</option>)}
            </select>
          </label>
          <nav className={styles.pages} aria-label="Paginación">
            <button aria-disabled={index === 0} onClick={(event) => go(index - 1, event.detail > 0)}><ArrowLeft size={17} /> Anterior</button>
            <span role="status">Página {index + 1} de {spreads.length}</span>
            <button aria-disabled={index === spreads.length - 1} onClick={(event) => go(index + 1, event.detail > 0)}>Siguiente <ArrowRight size={17} /></button>
          </nav>
          <div className={styles.book} ref={book} tabIndex={0} aria-label={`Página ${index + 1}. ${spreads[index].chapter}`}
            onTouchStart={(event) => {
              if (event.touches.length !== 1 || (event.target instanceof Element && event.target.closest("pre, a"))) {
                touch.current = null;
                return;
              }
              const { clientX, clientY } = event.touches[0];
              touch.current = { x: clientX, y: clientY };
            }}
            onTouchEnd={(event) => {
              const start = touch.current;
              touch.current = null;
              if (!start) return;
              const { clientX, clientY } = event.changedTouches[0];
              const dx = clientX - start.x, dy = clientY - start.y;
              if (Math.abs(dx) >= 65 && Math.abs(dx) > Math.abs(dy) * 1.4)
                go(index + (dx < 0 ? 1 : -1), true);
            }}
            onTouchCancel={() => { touch.current = null; }}>
            <Paper index={index} />
            <Plate index={index} />
            {([-1, 1] as const).map((direction) => {
              const next = index + direction;
              if (next < 0 || next >= spreads.length) return null;
              const label = direction === 1 ? "Pasar a la página siguiente" : "Volver a la página anterior";
              return <button key={direction} type="button"
                className={`${styles.corner} ${direction === 1 ? styles.rightCorner : styles.leftCorner}`}
                aria-label={label} title={`${label} · Arrastra la esquina`}
                onPointerDown={(event) => takeCorner(event, direction)}
                onPointerMove={pullCorner}
                onPointerUp={(event) => releaseCorner(event)}
                onPointerCancel={(event) => releaseCorner(event, true)}
                onLostPointerCapture={(event) => releaseCorner(event, true)}
                onClick={(event) => { if (event.detail === 0 || event.nativeEvent instanceof window.PointerEvent && event.nativeEvent.pointerType !== "mouse") go(next); }}>
                {direction === 1 ? <ArrowRight size={16} /> : <ArrowLeft size={16} />}
              </button>;
            })}
            {turn?.dragging && (
              <div className={`${styles.revealed} ${forward ? styles.revealedRight : styles.revealedLeft}`} aria-hidden="true" inert>
                {forward ? <Plate index={turn.to} preview /> : <Paper index={turn.to} preview />}
              </div>
            )}
            {turn && (
              <div key={turn.to} ref={leaf} data-dragging={turn.dragging}
                className={`${styles.leaf} ${forward ? styles.forward : styles.backward}`}
                aria-hidden="true" inert onAnimationEnd={(event) => {
                  if (!turn.dragging && event.target === event.currentTarget) setTurn(null);
                }}>
                {turn.dragging ? strips.map((strip) => <div key={strip} className={styles.band}>
                  <LeafSides turn={turn} forward={!!forward} />
                </div>) : <>
                  <LeafSides turn={turn} forward={!!forward} />
                  <div className={`${styles.face} ${styles.mobileFace}`}><Paper index={turn.from} preview /></div>
                </>}
              </div>
            )}
          </div>
        </div>
      </div>
    </main>
    </>
  );
}
