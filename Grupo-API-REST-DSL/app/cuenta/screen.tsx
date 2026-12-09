"use client";

import { useEffect, useState } from "react";
import { ArrowRight, BookOpen, BracketsCurly, EnvelopeSimple, Key, ShieldCheck } from "@phosphor-icons/react";
import { AccountAccess } from "../account-access";
import { SiteNav } from "../site-nav";
import { AccountDashboard } from "./dashboard";
import { api, BackendError } from "../../lib/api";
import { findExample } from "../../lib/dsl-examples";
import styles from "./screen.module.css";

export function AccountScreen({ nonce, exampleId }: { nonce?: string; exampleId?: string }) {
  const example = findExample(exampleId);
  const [email, setEmail] = useState<string | null>(null);
  const [siteKey, setSiteKey] = useState("");
  const [message, setMessage] = useState("");
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    const request = new AbortController();
    const signal = AbortSignal.any([request.signal, AbortSignal.timeout(12000)]);
    async function load() {
      let key = "";
      try {
        const config = await api<{ enabled: boolean; siteKey: string | null }>("/auth/config", { signal });
        if (!config.enabled || !config.siteKey) {
          setMessage("El acceso no está disponible en este momento. Intenta de nuevo más tarde.");
          return;
        }
        key = config.siteKey;
        const session = await api<{ email: string }>("/auth/session", { signal });
        if (exampleId) {
          window.location.replace(`/estudio?ejemplo=${exampleId}`);
          return;
        }
        setEmail(session.email);
      } catch (error) {
        if (request.signal.aborted) return;
        if (key && error instanceof BackendError && error.status === 401) {
          setSiteKey(key);
          setEmail("");
        } else setMessage("No se pudo comprobar el acceso. Intenta de nuevo.");
      }
    }
    void load();
    return () => request.abort();
  }, [attempt, exampleId]);
  if (email) return <><SiteNav current="Cuenta" /><AccountDashboard email={email} /></>;
  return (
    <>
      <SiteNav current="Cuenta" />
      <main className={styles.shell}>
        <section className={styles.description}>
          <div className={styles.identifier}><BracketsCurly size={19} /> ESTUDIO / CUENTA</div>
          <h1>Tu espacio en Forja</h1>
          <p>{example
            ? `Verifica tu correo para abrir la plantilla «${example.title}» como borrador.`
            : "Guarda tus recursos, publica tus API y genera una clave personal para conectarlas a otras aplicaciones."}</p>
          <ol className={styles.steps}>
              <li><EnvelopeSimple size={21} /><span>Introduce tu correo</span></li>
              <li><ShieldCheck size={21} /><span>Completa el CAPTCHA y confirma el código</span></li>
              <li><Key size={21} /><span>Genera tu clave API desde Cuenta</span></li>
          </ol>
        </section>
        <section className={styles.panel} aria-labelledby="account-heading">
          <h2 id="account-heading">Crea una cuenta o inicia sesión</h2>
          <div className={styles.form}>
            {message ? (
              <>
                <p className={styles.status} role="status">{message}</p>
                <a className={styles.primary} href="/estudio">Ir al estudio <ArrowRight size={17} /></a>
                <button className={styles.retry} type="button" onClick={() => {
                  setMessage("");
                  setAttempt((value) => value + 1);
                }}>Comprobar de nuevo</button>
              </>
            ) : email === null
              ? <p role="status">Comprobando el acceso…</p>
              : <AccountAccess email={email} nonce={nonce} exampleId={exampleId} siteKey={siteKey} />}
          </div>
          <a className={styles.manual} href="/manual#2"><BookOpen size={17} /> Guía de acceso y claves</a>
        </section>
      </main>
    </>
  );
}
