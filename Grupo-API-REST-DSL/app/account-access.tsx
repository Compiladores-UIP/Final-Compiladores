"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";
import { ArrowClockwise, ArrowRight, CheckCircle, Copy, EnvelopeSimple, Key, ShieldCheck, Trash } from "@phosphor-icons/react";
import { api, BackendError, retryMessage } from "../lib/api";
import styles from "./account-access.module.css";

type Turnstile = {
  render: (container: HTMLElement, options: {
    sitekey: string;
    action: string;
    language: string;
    size: "flexible" | "compact";
    theme: "light";
    appearance: "always";
    retry: "never";
    "refresh-expired": "never";
    "refresh-timeout": "never";
    "response-field": false;
    callback: (token: string) => void;
    "before-interactive-callback": () => void;
    "expired-callback": () => void;
    "error-callback": (code: string) => boolean;
    "timeout-callback": () => void;
    "unsupported-callback": () => void;
  }) => string;
  remove: (id: string) => void;
};

const turnstileScript = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
type CaptchaStatus = "loading" | "checking" | "retrying" | "interactive" | "verified" | "rejected" | "unreachable" | "expired" | "unsupported" | "unavailable";
type CaptchaFailure = Extract<CaptchaStatus, "rejected" | "unreachable" | "expired" | "unsupported" | "unavailable">;
const captchaMessages: Record<CaptchaFailure, string> = {
  rejected: "El CAPTCHA no pudo validar esta sesión. Si vuelve a fallar, abre Forja en una ventana privada o prueba otro navegador.",
  unreachable: "El navegador no pudo cargar el CAPTCHA. Comprueba si alguna extensión o protección de rastreo lo está bloqueando.",
  expired: "La verificación caducó. Complétala de nuevo.",
  unsupported: "Este navegador no pudo ejecutar el CAPTCHA. Prueba con otro navegador actualizado.",
  unavailable: "La verificación no está disponible en este momento. Intenta de nuevo más tarde.",
};

function captchaFailure(code: string): CaptchaFailure {
  if (["110100", "110110", "110200", "400020", "400021", "400070"].includes(code)) return "unavailable";
  return code === "200500" ? "unreachable" : "rejected";
}

function Captcha({ siteKey, onToken, reset, nonce }: {
  siteKey: string;
  onToken: (token: string) => void;
  reset: number;
  nonce?: string;
}) {
  const wrapper = useRef<HTMLDivElement>(null);
  const container = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState<"compact" | "flexible">();
  const [status, setStatus] = useState<CaptchaStatus>("loading");
  const [attempt, setAttempt] = useState(0);
  const [publicKey, setPublicKey] = useState(siteKey);
  const [reference, setReference] = useState("");
  const [refreshing, setRefreshing] = useState(false);
  const autoRetryUsed = useRef(false);

  useEffect(() => {
    autoRetryUsed.current = false;
  }, [reset]);

  useEffect(() => {
    const element = wrapper.current;
    if (!element) return;
    const measure = (width: number) => setSize(width >= 300 ? "flexible" : "compact");
    measure(element.getBoundingClientRect().width);
    const observer = new ResizeObserver(([entry]) => measure(entry.contentRect.width));
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    const element = container.current;
    if (!size || !element) return;

    let script: HTMLScriptElement | undefined;
    let widget: { service: Turnstile; id: string } | undefined;
    let timer = 0;
    let active = true;

    function fail(reason: CaptchaFailure, retryable = false) {
      if (!active) return;
      active = false;
      window.clearTimeout(timer);
      onToken("");
      if (retryable && !autoRetryUsed.current) {
        autoRetryUsed.current = true;
        setStatus("retrying");
        timer = window.setTimeout(() => setAttempt((value) => value + 1), 850);
        return;
      }
      setStatus(reason);
    }

    function startTimer(duration: number, reason: CaptchaFailure, retryable = false) {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => fail(reason, retryable), duration);
    }

    const render = () => {
      if (!active) return;
      const service = (window as Window & { turnstile?: Turnstile }).turnstile;
      if (!service?.render) {
        fail("unreachable", true);
        return;
      }
      setStatus("checking");
      startTimer(24000, "rejected", true);
      try {
        const id = service.render(element, {
          sitekey: publicKey,
          action: "forja_email",
          language: "es",
          size,
          theme: "light",
          appearance: "always",
          retry: "never",
          "refresh-expired": "never",
          "refresh-timeout": "never",
          "response-field": false,
          callback: (token) => {
            if (!active) return;
            window.clearTimeout(timer);
            onToken(token);
            setStatus("verified");
          },
          "before-interactive-callback": () => {
            if (!active) return;
            setStatus("interactive");
            startTimer(75000, "expired");
          },
          "expired-callback": () => fail("expired"),
          "error-callback": (code) => {
            const reason = captchaFailure(code);
            if (active && reason === "unavailable" && /^\d{6}$/.test(code)) setReference(code);
            fail(reason, reason !== "unavailable" && code !== "200100");
            return true;
          },
          "timeout-callback": () => fail("expired"),
          "unsupported-callback": () => fail("unsupported"),
        });
        widget = { service, id };
      } catch {
        fail("unreachable", true);
      }
    };

    onToken("");
    setReference("");
    setStatus("loading");
    if ((window as Window & { turnstile?: Turnstile }).turnstile?.render) {
      render();
    } else {
      script = document.createElement("script");
      script.src = turnstileScript;
      script.async = true;
      if (nonce) script.nonce = nonce;
      script.onload = render;
      script.onerror = () => fail("unreachable", true);
      startTimer(14000, "unreachable", true);
      document.head.append(script);
    }

    return () => {
      active = false;
      window.clearTimeout(timer);
      script?.remove();
      if (widget) widget.service.remove(widget.id);
    };
  }, [publicKey, size, attempt, reset, nonce, onToken]);

  async function retry() {
    if (status === "unavailable") {
      setRefreshing(true);
      try {
        const config = await api<{ enabled: boolean; siteKey: string | null }>("/auth/config", { signal: AbortSignal.timeout(8000) });
        if (!config.enabled || !config.siteKey) return;
        setPublicKey(config.siteKey);
      } catch {
        return;
      } finally {
        setRefreshing(false);
      }
    }
    autoRetryUsed.current = false;
    setStatus("loading");
    setAttempt((value) => value + 1);
  }

  const failure = status in captchaMessages ? captchaMessages[status as CaptchaFailure] : undefined;
  return (
    <div ref={wrapper} className={styles.verification}>
      <div ref={container} hidden={!!failure} />
      {failure ? (
        <div className={styles.recovery}>
          <p role="status">{failure}{reference && <small>Referencia de soporte {reference}</small>}</p>
          <button type="button" className={styles.secondary} disabled={refreshing} onClick={() => void retry()}>
            <ArrowClockwise size={16} aria-hidden="true" /> {refreshing ? "Comprobando…" : "Reintentar verificación"}
          </button>
        </div>
      ) : <p className={styles.checkStatus} data-verified={status === "verified"} role="status">
        {status === "verified" ? <><CheckCircle size={17} aria-hidden="true" /> Verificación completada</> :
          <><ShieldCheck size={17} aria-hidden="true" /> {status === "loading" ? "Cargando la verificación…"
            : status === "retrying" ? "Volviendo a cargar la verificación…"
            : status === "interactive" ? "Completa la verificación para continuar."
            : "Verificando el acceso…"}</>}
      </p>}
    </div>
  );
}

export function AccountAccess({ email: signedIn, nonce, exampleId, siteKey }: { email: string; nonce?: string; exampleId?: string; siteKey?: string }) {
  const [email, setEmail] = useState("");
  const [token, setToken] = useState("");
  const [reset, setReset] = useState(0);
  const [challenge, setChallenge] = useState("");
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [retryAt, setRetryAt] = useState(0);
  const [clock, setClock] = useState(0);
  const [lastRequest, setLastRequest] = useState<{ email: string; resendAt: number }>();
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [key, setKey] = useState("");
  const [copied, setCopied] = useState(false);
  const [expiresAt, setExpiresAt] = useState<number | null | undefined>();
  const [confirm, setConfirm] = useState<"rotate" | "revoke" | null>(null);
  const codeField = useRef<HTMLInputElement>(null);
  const sameRecipient = email.trim().toLowerCase() === lastRequest?.email;
  const resendAt = sameRecipient ? (lastRequest?.resendAt ?? 0) : 0;
  const retrySeconds = Math.max(0, Math.ceil((retryAt - clock) / 1000));
  const resendSeconds = Math.max(0, Math.ceil((resendAt - clock) / 1000));
  const waiting = retrySeconds > 0 || resendSeconds > 0;
  useEffect(() => {
    if (!waiting) return;
    const timer = window.setInterval(() => setClock(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [waiting]);
  useEffect(() => {
    if (challenge) codeField.current?.focus();
  }, [challenge]);
  useEffect(() => {
    if (!signedIn) return;
    const request = new AbortController();
    api<{ expiresAt: number | null }>("/auth/api-key", { signal: request.signal })
      .then((result) => setExpiresAt(result.expiresAt))
      .catch((reason: Error) => { if (!request.signal.aborted) setError(reason.message); });
    return () => request.abort();
  }, [signedIn]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending || Date.now() < retryAt || (!challenge && (!token || Date.now() < resendAt))) return;
    setPending(true);
    setError("");
    try {
      if (challenge) {
        await api("/auth/confirm", { method: "POST", body: JSON.stringify({ challenge, code }) });
        if (exampleId) window.location.replace(`/estudio?ejemplo=${exampleId}`);
        else window.location.reload();
      } else {
        const result = await api<{ challenge: string; resendAfter?: number }>("/auth/request", {
          method: "POST",
          body: JSON.stringify({ email, captcha: token }),
        });
        setChallenge(result.challenge);
        setToken("");
        const timestamp = Date.now();
        setClock(timestamp);
        setLastRequest({ email: email.trim().toLowerCase(), resendAt: timestamp + (result.resendAfter ?? 0) * 1000 });
      }
    } catch (e) {
      if (e instanceof BackendError && e.retryAfter) {
        const timestamp = Date.now();
        setClock(timestamp);
        setRetryAt(timestamp + e.retryAfter * 1000);
      } else {
        setError((e as Error).message);
      }
      if (!challenge) {
        setToken("");
        setReset((value) => value + 1);
      }
    } finally {
      setPending(false);
    }
  }

  async function manage(path: string, method: "POST" | "DELETE") {
    setError("");
    setNotice("");
    setPending(true);
    try {
    const response = await api<{ key?: string; expiresAt?: number }>(path, { method });
      setCopied(false);
      setKey(response.key ?? "");
      setExpiresAt(response.expiresAt ?? null);
      setConfirm(null);
      setNotice(response.key ? "Copia la clave ahora y guárdala en un lugar seguro." : "Clave revocada.");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setPending(false);
    }
  }

  return (
    <div className={styles.access}>
      {signedIn ? (
        <>
          <section className={styles.keyCard} aria-label="Clave API">
            <div className={styles.keyTitle}><Key size={20} aria-hidden="true" /><h3>Clave API</h3><span data-active={!!expiresAt}>
              {expiresAt === undefined ? "Consultando…" : expiresAt ? "Activa" : "Sin clave"}
            </span></div>
            <p>Usa el encabezado <code>X-Api-Key</code> para llamar a tu API desde otra aplicación.</p>
            {expiresAt && <p>Vence el <time dateTime={new Date(expiresAt * 1000).toISOString()}>{new Intl.DateTimeFormat("es-PA", { dateStyle: "medium", timeZone: "America/Panama" }).format(expiresAt * 1000)}</time>.</p>}
            {confirm ? (
              <div className={styles.confirm}>
                <p>{confirm === "rotate" ? "La clave actual dejará de funcionar cuando generes la nueva." : "Las aplicaciones que usan esta clave perderán el acceso."}</p>
                <div className={styles.actions}>
                  <button className={styles.secondary} disabled={pending} onClick={() => setConfirm(null)}>Cancelar</button>
                  <button className={styles.primary} disabled={pending} onClick={() => void (confirm === "rotate"
                    ? manage("/auth/api-key", "POST") : manage("/auth/api-key?confirm=true", "DELETE"))}>
                    {confirm === "rotate" ? "Rotar clave" : "Revocar clave"}
                  </button>
                </div>
              </div>
            ) : (
              <div className={styles.actions}>
                <button className={styles.primary} disabled={pending || expiresAt === undefined} onClick={() => {
                  if (expiresAt) setConfirm("rotate");
                  else void manage("/auth/api-key", "POST");
                }}>{expiresAt ? "Rotar clave" : "Generar clave"}</button>
                {expiresAt && <button className={styles.secondary} disabled={pending} onClick={() => setConfirm("revoke")}><Trash size={17} /> Revocar</button>}
              </div>
            )}
          {key && (
            <div className={styles.copy}>
              <label>Clave API nueva
                <input readOnly value={key} onFocus={(event) => event.currentTarget.select()} />
              </label>
              <button className={styles.secondary} onClick={() => {
                navigator.clipboard.writeText(key).then(() => setCopied(true)).catch(() => setError("Selecciona la clave y cópiala manualmente."));
              }}><Copy size={17} /> {copied ? "Copiada" : "Copiar clave"}</button>
            </div>
          )}
          </section>
        </>
      ) : (
        <form className={styles.login} onSubmit={(event) => void submit(event)}>
          <div className={styles.progress} aria-label="Pasos de acceso">
            <span aria-current={!challenge ? "step" : undefined}>1. Correo</span>
            <span aria-current={challenge ? "step" : undefined}>2. Confirmación</span>
          </div>
          {challenge ? (
            <>
              <p className={styles.delivery}><EnvelopeSimple size={20} /> Enviamos un código a <strong>{email}</strong>. Vence en diez minutos.</p>
              <label>
                Código de verificación
                <input ref={codeField} className={styles.code} autoComplete="one-time-code" inputMode="numeric" pattern="[0-9]{8}" required maxLength={8} value={code} onChange={(event) => setCode(event.target.value.replace(/[^0-9]/g,""))} />
              </label>
              <button className={styles.primary} disabled={pending || retrySeconds > 0 || code.length !== 8}>{pending ? "Verificando…" : "Verificar e ingresar"} <ArrowRight size={17} /></button>
              <button className={styles.secondary} type="button" disabled={pending} onClick={() => {
                setChallenge("");
                setCode("");
                setError("");
              }}>Cambiar correo o pedir otro código</button>
            </>
          ) : (
            <>
              <p>Recibe un código de un solo uso en tu correo.</p>
              <label>
                Correo electrónico
                <input type="email" autoComplete="email" maxLength={254} required readOnly={pending} value={email} onChange={(event) => setEmail(event.target.value)} />
              </label>
              {siteKey && <Captcha key={siteKey} siteKey={siteKey} onToken={setToken} reset={reset} nonce={nonce} />}
              <button className={styles.primary} disabled={pending || retrySeconds > 0 || resendSeconds > 0 || !token}>{pending ? "Enviando…" : "Enviar código"} <ArrowRight size={17} /></button>
            </>
          )}
        </form>
      )}
      {error && <p className={styles.error} role="alert">{error}</p>}
      {retrySeconds > 0 && <p className={styles.error}>{retryMessage(retrySeconds)}</p>}
      {!challenge && !retrySeconds && resendSeconds > 0 && <p className={styles.notice}>Puedes pedir otro código en {resendSeconds} s.</p>}
      {notice && <p className={styles.notice} role="status">{notice}</p>}
    </div>
  );
}
