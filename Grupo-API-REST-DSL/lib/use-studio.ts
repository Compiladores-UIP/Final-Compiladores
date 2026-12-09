"use client";
import { useEffect, useRef, useState } from "react";
import { exampleSource, type DslExample } from "./dsl-examples";
import {
  api,
  BackendError,
  blankResult,
  type CompilerResult,
  type Definition,
  type Execution,
} from "./api";

export function useStudio(initialResource?: number) {
  const [page, setPage] = useState("Compilador"),
    [source, setSource] = useState(""),
    [result, setResult] = useState<CompilerResult>(blankResult),
    [tab, setTab] = useState("Código C#"),
    [file, setFile] = useState(""),
    [error, setError] = useState(""),
    [toast, setToastMessage] = useState(""),
    [toastError, setToastError] = useState(false),
    [busy, setBusy] = useState(false),
    [loading, setLoading] = useState(true),
    [defs, setDefs] = useState<Definition[]>([]),
    [selected, setSelected] = useState(""),
    [history, setHistory] = useState<Execution[]>([]),
    [modal, setModal] = useState(""),
    [name, setName] = useState(""),
    [query, setQuery] = useState(""),
    [records, setRecords] = useState<Record<string, unknown>[]>([]),
    [json, setJson] = useState("{}"),
    [response, setResponse] = useState(""),
    [method, setMethod] = useState("GET"),
    [getById, setGetById] = useState(false),
    [recordId, setRecordId] = useState("1");
  const [dataLoading, setDataLoading] = useState(false);
  const [dataError, setDataError] = useState("");
  const [recordForm, setRecordForm] = useState<
    Record<string, string | boolean>
  >({});
  const [formRecordId, setFormRecordId] = useState<number | null>(null);
  const [formError, setFormError] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [health, setHealth] = useState<{
      ready: boolean;
      artifactLanguage?: "javascript";
      accounts?: boolean;
    } | null>(null),
    [authorized, setAuthorized] = useState(false),
    [keyDraft, setKeyDraft] = useState(""),
    [requestBusy, setRequestBusy] = useState(false),
    [versions, setVersions] = useState<
      { version: number; source: string; createdAt: string }[]
    >([]),
    [execution, setExecution] = useState<{
      source: string;
      diagnostics: string;
      state: string;
      artifacts: { name: string; content: string }[];
    } | null>(null);
  const selection = useRef(0);
  const active = defs.find((d) => d.name === selected);
  const endpoints = result.ast.operations.flatMap((method) =>
    method === "GET"
      ? [
          { method, path: result.ast.route, byId: false },
          { method, path: result.ast.route + "/{id}", byId: true },
        ]
      : [
          {
            method,
            path:
              result.ast.route +
              (["PUT", "DELETE"].includes(method) ? "/{id}" : ""),
            byId: false,
          },
        ],
  );
  function setToast(message: string, failed = false) {
    setToastError(failed);
    setToastMessage(message);
  }
  function failure(e: unknown) {
    const message =
      (e as Error).message || "No se pudo completar la operación.";
    setToast(
      message.length > 200
        ? message.slice(0, 200) + "… Consulta el diagnóstico completo."
        : message,
      true,
    );
    if (e instanceof BackendError && e.status === 401) {
      setAuthorized(false);
      setModal("settings");
    }
  }
  async function refresh() {
    const [definitions, executions] = await Promise.all([
      api<Definition[]>("/admin/resources"),
      api<Execution[]>("/admin/compilations"),
    ]);
    setDefs(definitions);
    setHistory(executions);
    return definitions;
  }
  function showResult(r: CompilerResult) {
    setGetById(false);
    setResult(r);
    setFile(Object.keys(r.files)[0] || "");
    setMethod(
      r.ast.operations.includes("GET") ? "GET" : r.ast.operations[0] || "GET",
    );
    const body = Object.fromEntries(
      r.ast.fields
        .filter((f) => f.name !== "id")
        .map((f) => [
          f.name,
          (
            {
              texto: "",
              entero: 0,
              decimal: 0,
              booleano: true,
              fecha: new Date().toISOString(),
            } as Record<string, unknown>
          )[f.type],
        ]),
    );
    setJson(JSON.stringify(body, null, 2));
  }
  async function pickDefinition(d: Definition) {
    const current = ++selection.current;
    setSelected(d.name);
    setSource(d.source);
    setResult(blankResult(d.name, d.route));
    setFile("");
    setRecords([]);
    setResponse("");
    setError("");
    setDataError("");
    setDataLoading(true);
    try {
      const r = await api<CompilerResult | null>(
        `/admin/resources/${d.id}/result`,
      );
      if (current !== selection.current) return;
      if (r) {
        showResult(r);
        if (r.ast.operations.includes("GET")) {
          const data = await api<Record<string, unknown>[]>(d.route);
          if (current === selection.current) setRecords(data);
        }
      }
    } catch (e) {
      if (current === selection.current) {
        setDataError((e as Error).message);
        failure(e);
      }
    } finally {
      if (current === selection.current) setDataLoading(false);
    }
  }
  useEffect(() => {
    let mounted = true;
    (async () => {
      try {
        const h = await api<Partial<NonNullable<typeof health>> & { database?: boolean }>("/health");
        if (!mounted) return;
        setHealth({ ...h, ready: h.ready ?? h.database === true });
        if (h?.accounts) {
          sessionStorage.removeItem("forja-write-key");
          try {
            await api("/auth/session");
            if (!mounted) return;
            setAuthorized(true);
          } catch (e) {
            if (e instanceof BackendError && e.status === 401) return;
            throw e;
          }
        }
        const [definitions, executions] = await Promise.all([
          api<Definition[]>("/admin/resources"),
          api<Execution[]>("/admin/compilations"),
        ]);
        if (!mounted) return;
        setDefs(definitions);
        setHistory(executions);
        const open = definitions.find((definition) => definition.id === initialResource) ?? definitions[0];
        if (open) await pickDefinition(open);
        if (sessionStorage.getItem("forja-write-key")) {
          try {
            await api("/admin/auth/verify", { method: "POST" });
            if (mounted) setAuthorized(true);
          } catch {
            sessionStorage.removeItem("forja-write-key");
          }
        }
      } catch (e) {
        if (mounted) failure(e);
      } finally {
        if (mounted) setLoading(false);
      }
    })();
    return () => {
      mounted = false;
    };
  }, []);
  useEffect(() => {
    if (toast) {
      const t = setTimeout(() => setToast(""), 6000);
      return () => clearTimeout(t);
    }
  }, [toast]);
  async function saveDefinition(notify = true) {
    if (!active) throw new Error("Crea o selecciona un recurso.");
    if (source === active.source) {
      if (notify) setToast("La fuente ya está guardada.");
      return active;
    }
    const updated = await api<Definition>(`/admin/resources/${active.id}`, {
      method: "PUT",
      body: JSON.stringify({
        name: active.name,
        source,
        version: active.version,
      }),
    });
    setDefs((d) => d.map((x) => (x.id === updated.id ? updated : x)));
    if (notify) setToast(`Versión ${updated.version} guardada.`);
    return updated;
  }
  async function save() {
    try {
      await saveDefinition();
    } catch (e) {
      failure(e);
    }
  }
  async function run() {
    if (busy) return;
    const current = selection.current;
    setBusy(true);
    setError("");
    try {
      const d = await saveDefinition(false);
      const r = await api<CompilerResult>(`/admin/resources/${d.id}/compile`, {
        method: "POST",
      });
      if (current === selection.current) showResult(r);
      await refresh();
      if (current === selection.current) setToast("API compilada y ejecutándose.");
    } catch (e) {
      if (current === selection.current) {
        setError((e as Error).message);
        failure(e);
      }
      try {
        await refresh();
      } catch {}
    } finally {
      setBusy(false);
    }
  }
  async function createDefinition(example?: DslExample) {
    if (busy) return;
    if (!/^[A-Za-z][A-Za-z0-9_]{0,63}$/.test(name)) {
      setToast("Usa un nombre válido de hasta 64 caracteres.");
      return;
    }
    setBusy(true);
    try {
      const text = example ? exampleSource(example, name)
        : `RECURSO ${name} {\n  id: entero\n  nombre: texto\n}\n\nOPERACIONES { GET POST PUT DELETE }`;
      const d = await api<Definition>("/admin/resources", {
        method: "POST",
        body: JSON.stringify({ name, source: text }),
      });
      await refresh();
      await pickDefinition(d);
      setPage("Compilador");
      setModal("");
      setToast("Definición creada.");
    } catch (e) {
      failure(e);
    } finally {
      setBusy(false);
    }
  }
  async function deleteDefinition() {
    const d = defs.find((d) => d.name === name);
    if (!d) return;
    try {
      await api(`/admin/resources/${d.id}?confirm=true`, { method: "DELETE" });
      const next = await refresh();
      if (selected === name) {
        if (next[0]) await pickDefinition(next[0]);
        else {
          setSelected("");
          setSource("");
          setResult(blankResult());
        }
      }
      setModal("");
      setToast("Borrador eliminado.");
    } catch (e) {
      failure(e);
    }
  }
  function download() {
    if (!active?.publishedCompilationId) {
      setToast("Compila el recurso antes de exportar.");
      return;
    }
    const a = document.createElement("a");
    a.href = `/backend/admin/compilations/${active.publishedCompilationId}/download`;
    a.download = "";
    a.click();
  }
  async function request() {
    if (requestBusy || !active) return;
    const current = selection.current;
    setRequestBusy(true);
    try {
      if (!active.publishedCompilationId)
        throw new Error("Compila el recurso antes de ejecutar su API.");
      let path = active.route;
      if (["PUT", "DELETE"].includes(method) || (method === "GET" && getById)) {
        if (!/^[1-9]\d*$/.test(recordId) || Number(recordId) > 2147483647)
          throw new Error("El ID debe ser un entero positivo de 32 bits.");
        path += "/" + recordId;
      }
      if (method === "DELETE") path += "?confirm=true";
      const body = ["POST", "PUT"].includes(method)
        ? JSON.stringify(JSON.parse(json))
        : undefined;
      const data = await api<unknown>(path, { method, body });
      if (current !== selection.current) return;
      setResponse(
        `${method === "POST" ? "201 Created" : method === "DELETE" ? "204 No Content" : "200 OK"}\n${data ? JSON.stringify(data, null, 2) : ""}`,
      );
      if (method === "GET" && !getById)
        setRecords(data as Record<string, unknown>[]);
      if (method !== "GET") {
        setModal("");
        setToast("Operación completada.");
      }
      if (method !== "GET" || getById) await refreshRecords();
    } catch (e) {
      if (current !== selection.current) return;
      setResponse(
        e instanceof BackendError
          ? `${e.status}\n${JSON.stringify(e.payload, null, 2)}`
          : (e as Error).message,
      );
      failure(e);
    } finally {
      setRequestBusy(false);
    }
  }
  async function verifyKey() {
    try {
      await api("/admin/auth/verify", {
        method: "POST",
        headers: { "X-Api-Key": keyDraft.trim() },
      });
      sessionStorage.setItem("forja-write-key", keyDraft.trim());
      setAuthorized(true);
      setKeyDraft("");
      setToast("Escrituras autorizadas para esta sesión.");
      setModal("");
    } catch (e) {
      failure(e);
    }
  }
  function lock() {
    sessionStorage.removeItem("forja-write-key");
    setAuthorized(false);
    setKeyDraft("");
    setToast("Credencial retirada de esta sesión.");
  }
  async function showVersions() {
    if (!active) return;
    try {
      setVersions(await api(`/admin/resources/${active.id}/sources`));
      setModal("sources");
    } catch (e) {
      failure(e);
    }
  }
  async function showExecution(id: number) {
    try {
      setExecution(await api(`/admin/compilations/${id}`));
      setModal("execution");
    } catch (e) {
      failure(e);
    }
  }
  function editRecord(record: Record<string, unknown>) {
    setMethod("PUT");
    setRecordId(String(record.id));
    const { id, ...body } = record;
    setJson(JSON.stringify(body, null, 2));
    document
      .querySelector(".request-bar")
      ?.scrollIntoView({ behavior: "smooth", block: "center" });
  }
  function deleteRecord(record: Record<string, unknown>) {
    setMethod("DELETE");
    setRecordId(String(record.id));
    setModal("delete-record");
  }
  async function refreshRecords() {
    if (!active || !result.ast.operations.includes("GET")) return;
    const current = selection.current;
    setDataLoading(true);
    setDataError("");
    try {
      const records = await api<Record<string, unknown>[]>(active.route);
      if (current === selection.current) setRecords(records);
    } catch (e) {
      if (current === selection.current) setDataError((e as Error).message);
    } finally {
      if (current === selection.current) setDataLoading(false);
    }
  }
  function openRecordForm(record?: Record<string, unknown>) {
    if (!authorized) {
      setModal("settings");
      return;
    }
    setFormRecordId(record ? Number(record.id) : null);
    setRecordForm(
      Object.fromEntries(
        result.ast.fields
          .filter((f) => f.name !== "id")
          .map((f) => [
            f.name,
            f.type === "booleano"
              ? Boolean(record?.[f.name] ?? false)
              : f.type === "fecha"
                ? String(record?.[f.name] ?? "")
                    .replace(/Z$/, "")
                    .slice(0, 23)
                : String(record?.[f.name] ?? ""),
          ]),
      ),
    );
    setFormError("");
    setFieldErrors({});
    setModal(record ? "record-edit" : "record-create");
  }
  async function saveRecordForm() {
    if (!active || requestBusy) return;
    const current = selection.current;
    setRequestBusy(true);
    setFormError("");
    setFieldErrors({});
    try {
      const payload = Object.fromEntries(
        result.ast.fields
          .filter((f) => f.name !== "id")
          .map((f) => [
            f.name,
            f.type === "entero" || f.type === "decimal"
              ? Number(recordForm[f.name])
              : recordForm[f.name],
          ]),
      );
      const path =
        active.route + (formRecordId === null ? "" : "/" + formRecordId);
      await api(path, {
        method: formRecordId === null ? "POST" : "PUT",
        body: JSON.stringify(payload),
      });
      if (current !== selection.current) return;
      setModal("");
      setToast(
        formRecordId === null
          ? "Registro creado."
          : "Cambios guardados.",
      );
      await refreshRecords();
    } catch (e) {
      if (current !== selection.current) return;
      const problem =
        e instanceof BackendError
          ? (e.payload as { errors?: Record<string, string[]> })
          : null;
      setFormError((e as Error).message);
      if (problem?.errors) setFieldErrors(problem.errors);
      if (e instanceof BackendError && e.status === 401) failure(e);
    } finally {
      setRequestBusy(false);
    }
  }
  useEffect(() => {
    const handler = (event: KeyboardEvent) => {
      if ((event.metaKey || event.ctrlKey) && event.key === "Enter") {
        event.preventDefault();
        void run();
      }
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        setPage("Compilador");
        setTimeout(
          () =>
            document.querySelector<HTMLTextAreaElement>("textarea")?.focus(),
          0,
        );
      }
      if (event.key === "Escape" && !busy) setModal("");
    };
    window.addEventListener("keydown", handler);
    return () => window.removeEventListener("keydown", handler);
  });
  const output =
    tab === "Tokens"
      ? JSON.stringify(result.tokens, null, 2)
      : tab === "AST"
        ? JSON.stringify(result.ast, null, 2)
        : result.files[file] ||
          Object.values(result.files)[0] ||
          "Compila el recurso para consultar su código.";
  return {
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
    dataLoading,
    dataError,
    refreshRecords,
    recordForm,
    setRecordForm,
    formRecordId,
    formError,
    fieldErrors,
    openRecordForm,
    saveRecordForm,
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
  };
}
