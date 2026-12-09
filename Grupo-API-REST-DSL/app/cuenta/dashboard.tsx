"use client";

import { useEffect, useState } from "react";
import { ArrowUpRight, BookOpen, BracketsCurly, CheckCircle, Key, Monitor, ShieldCheck, SignOut, SlidersHorizontal, SquaresFour } from "@phosphor-icons/react";
import { api, BackendError, type Definition } from "../../lib/api";
import { useStudioPreferences } from "../../lib/studio-preferences";
import { AccountAccess } from "../account-access";
import { ExampleLibrary } from "../ejemplos/library";
import { Preferences } from "./preferences";
import styles from "./dashboard.module.css";

type Session = { id: string; current: boolean; createdAt: number; lastSeenAt: number };
const formatTime = (seconds: number) => new Intl.DateTimeFormat("es-PA", {
  dateStyle: "medium", timeStyle: "short", timeZone: "America/Panama",
}).format(seconds * 1000);

const sections = [
  ["inicio", "Inicio", SquaresFour],
  ["ejemplos", "Ejemplos", BracketsCurly],
  ["preferencias", "Preferencias", SlidersHorizontal],
  ["claves", "Clave API", Key],
  ["sesiones", "Sesiones", ShieldCheck],
] as const;
type AccountSection = (typeof sections)[number][0];

export function AccountDashboard({ email }: { email: string }) {
  const [active, setActive] = useState<AccountSection>("inicio");
  useEffect(() => {
    const sync = () => setActive(sections.find(([id]) => location.hash === "#" + id)?.[0] ?? "inicio");
    sync();
    window.addEventListener("hashchange", sync);
    return () => window.removeEventListener("hashchange", sync);
  }, []);
  return (
    <main className={styles.dashboard}>
      <header className={styles.heading}>
        <div><h1>Tu cuenta</h1><p>Recursos, preferencias y seguridad de tu espacio.</p></div>
        <a className={styles.button} href="/estudio">Abrir el estudio <ArrowUpRight size={17} /></a>
      </header>
      <div className={styles.layout}>
        <aside className={styles.sidebar}>
          <div className={styles.profile}>
            <div className={styles.avatar} aria-hidden="true">{email[0].toUpperCase()}</div>
            <strong>{email}</strong>
            <span><CheckCircle size={16} /> Correo verificado</span>
          </div>
          <nav className={styles.sections} aria-label="Secciones de Cuenta">
            {sections.map(([id, label, Icon]) => (
              <a href={`#${id}`} aria-current={id === active ? "page" : undefined} key={id}>
                <Icon size={17} aria-hidden="true" /> {label}
              </a>
            ))}
          </nav>
        </aside>
        <div className={styles.cards}>
          {active === "inicio" && <DashboardOverview />}
          {active === "ejemplos" && <ExampleLibrary signedIn />}
          {active === "preferencias" && <Preferences />}
          {active === "claves" && (
            <section className={styles.keySection} aria-label="Integración con la API">
              <AccountAccess email={email} />
            </section>
          )}
          {active === "sesiones" && <SessionPanel />}
        </div>
      </div>
    </main>
  );
}

function DashboardOverview() {
  const [resources, setResources] = useState<Definition[]>();
  const [error, setError] = useState("");
  const preferences = useStudioPreferences();
  useEffect(() => {
    const request = new AbortController();
    api<Definition[]>("/admin/resources", { signal: request.signal }).then((items) => {
      if (!request.signal.aborted) setResources(items);
    }).catch((cause: unknown) => {
      if (request.signal.aborted) return;
      if (cause instanceof BackendError && cause.status === 401) window.location.reload();
      else setError("No pudimos cargar tus recursos.");
    });
    return () => request.abort();
  }, []);
  const published = resources?.filter((resource) => resource.publishedCompilationId !== null).length;
  const recent = resources ? [...resources].sort((a, b) => b.updatedAt.localeCompare(a.updatedAt)).slice(0, 5) : [];

  return (
    <>
      <div className={styles.overview}>
        <section className={styles.panel}>
          <h2>Tus recursos</h2>
          {resources && (
            <dl className={styles.totals}>
              <div><dt>Total</dt><dd>{resources.length}</dd></div>
              <div><dt>Con API publicada</dt><dd>{published}</dd></div>
              <div><dt>Sin publicar</dt><dd>{resources.length - (published ?? 0)}</dd></div>
            </dl>
          )}
          {error && <p role="alert">{error}</p>}
          {!resources && !error && <p role="status">Cargando recursos…</p>}
          {recent.length > 0 ? (
            <div>
              <h3 className={styles.listHeading}>Editados recientemente</h3>
              <ul className={styles.resources}>
                {recent.map((resource) => (
                  <li key={resource.id}>
                    <a href={`/estudio?recurso=${resource.id}`}>
                      <BracketsCurly size={19} aria-hidden="true" />
                      <strong>{resource.name}</strong>
                      <span data-published={resource.publishedCompilationId !== null}>{resource.publishedCompilationId !== null ? "API publicada" : "Borrador"}</span>
                      <ArrowUpRight size={15} aria-hidden="true" />
                    </a>
                  </li>
                ))}
              </ul>
            </div>
          ) : resources && <p><a className={styles.textLink} href="#ejemplos">Elige un ejemplo para crear tu primer recurso <ArrowUpRight size={15} /></a></p>}
        </section>
        <section className={styles.panel}>
          <h2>Tu entorno</h2>
          <dl className={styles.settingsSummary}>
            <div><dt>Editor</dt><dd>{preferences.editor === "claro" ? "Claro" : "Oscuro"}</dd></div>
            <div><dt>Tamaño del código</dt><dd>{preferences.text === "grande" ? "Grande" : "Normal"}</dd></div>
            <div><dt>Giro de hoja</dt><dd>{preferences.motion === "reducido" ? "Desactivado" : "Según el dispositivo"}</dd></div>
          </dl>
          <a href="#preferencias" className={styles.textLink}>Cambiar preferencias <ArrowUpRight size={15} /></a>
        </section>
      </div>
      <section className={styles.panel}>
        <h2>Recursos de aprendizaje</h2>
        <div className={styles.shortcuts}>
          <a href="#ejemplos"><BracketsCurly size={23} /><strong>Usar una plantilla</strong><span>Elige un modelo y llévalo al estudio.</span></a>
          <a href="/manual#3"><BookOpen size={23} /><strong>Consultar el lenguaje</strong><span>Revisa la sintaxis antes de compilar.</span></a>
          <a href="/manual#5"><SquaresFour size={23} /><strong>Probar el CRUD</strong><span>Consulta ejemplos de solicitudes y datos.</span></a>
        </div>
      </section>
    </>
  );
}

function SessionPanel() {
  const [sessions, setSessions] = useState<Session[]>();
  const [confirm, setConfirm] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  async function load(signal?: AbortSignal) {
    try {
      const items = await api<Session[]>("/auth/sessions", { signal });
      if (!signal?.aborted) setSessions(items);
    } catch (cause) {
      if (signal?.aborted) return;
      if (cause instanceof BackendError && cause.status === 401) window.location.reload();
      else setError((cause as Error).message);
    }
  }
  useEffect(() => {
    const request = new AbortController();
    void load(request.signal);
    return () => request.abort();
  }, []);
  async function closeSession(target: string) {
    setPending(true);
    setError("");
    setNotice("");
    try {
      if (target === "current") {
        await api("/auth/logout", { method: "POST" });
        window.location.reload();
        return;
      }
      await api(`/auth/sessions/${target}?confirm=true`, { method: "DELETE" });
      setSessions((current) => current?.filter((session) => target === "others" ? session.current : session.id !== target));
      setNotice(target === "others" ? "Las demás sesiones se cerraron." : "Sesión cerrada.");
    } catch (cause) {
      if (cause instanceof BackendError && cause.status === 401) window.location.reload();
      else setError((cause as Error).message);
    } finally {
      setPending(false);
      setConfirm(null);
    }
  }
  return (
          <section className={styles.sessions} aria-labelledby="sessions-title">
            <div className={styles.cardHeading}><ShieldCheck size={21} /><h2 id="sessions-title">Sesiones</h2></div>
            <p>Revisa los accesos abiertos y cierra los que ya no uses.</p>
            <ul className={styles.sessionList}>
              {sessions?.map((session) => (
                <li key={session.id}>
                  <Monitor size={22} aria-hidden="true" />
                  <div><strong>{session.current ? "Sesión actual" : "Otra sesión"}</strong>
                    <span>Última actividad {formatTime(session.lastSeenAt)}</span>
                    <span>Inició {formatTime(session.createdAt)}</span>
                  </div>
                  {!session.current && <button className={styles.button} disabled={pending} onClick={() => setConfirm(session.id)}>Cerrar</button>}
                </li>
              ))}
            </ul>
            {!sessions && !error && <p role="status">Cargando sesiones…</p>}
            {confirm && (
              <div className={styles.confirm}>
                <p>{confirm === "others" ? "Vas a cerrar todas las sesiones salvo esta." : "Vas a cerrar esta sesión remota."}</p>
                <div className={styles.actions}>
                  <button className={styles.button} disabled={pending} onClick={() => setConfirm(null)}>Cancelar</button>
                  <button className={styles.primary} disabled={pending} onClick={() => void closeSession(confirm)}>Confirmar cierre</button>
                </div>
              </div>
            )}
            {error && <p role="alert" className={styles.error}>{error}</p>}
            {notice && <p role="status">{notice}</p>}
            <div className={styles.actions}>
              <button className={styles.button} disabled={pending} onClick={() => void closeSession("current")}><SignOut size={17} /> Cerrar sesión</button>
              {sessions?.some((session) => !session.current) &&
                <button className={styles.button} disabled={pending} onClick={() => setConfirm("others")}>Cerrar las demás</button>}
            </div>
          </section>
  );
}
