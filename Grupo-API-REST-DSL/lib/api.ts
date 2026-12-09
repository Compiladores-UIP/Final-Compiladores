export type Definition = {
  id: number;
  name: string;
  source: string;
  route: string;
  status: string;
  version: number;
  publishedCompilationId: number | null;
  updatedAt: string;
};
export type CompilerResult = {
  tokens: { value: string; kind: string; line: number; column: number }[];
  ast: {
    name: string;
    route: string;
    fields: { name: string; type: string }[];
    operations: string[];
  };
  files: Record<string, string>;
};
export type Execution = {
  id: number;
  resourceDefinitionId: number;
  name: string;
  sourceVersion: number;
  state: string;
  diagnostics: string;
  createdAt: string;
  artifactCount: number;
};
export const blankResult = (name = "", route = ""): CompilerResult => ({
  tokens: [],
  ast: { name, route, fields: [], operations: [] },
  files: {},
});
export class BackendError extends Error {
  constructor(
    public status: number,
    public payload: unknown,
    message: string,
    public retryAfter = 0,
  ) {
    super(message);
  }
}
export function retryMessage(seconds: number) {
  if (!seconds) return "Demasiadas solicitudes. Intenta de nuevo más tarde.";
  if (seconds >= 3600) return `Demasiadas solicitudes. Intenta de nuevo en ${Math.ceil(seconds / 3600)} h.`;
  if (seconds >= 60) return `Demasiadas solicitudes. Intenta de nuevo en ${Math.ceil(seconds / 60)} min.`;
  return `Demasiadas solicitudes. Intenta de nuevo en ${seconds} s.`;
}
export async function api<T>(
  path: string,
  options: RequestInit = {},
): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set("Content-Type", "application/json");
  const key =
    typeof window !== "undefined"
      ? sessionStorage.getItem("forja-write-key")
      : null;
  if (key && !headers.has("X-Api-Key")) headers.set("X-Api-Key", key);
  let response: Response;
  try {
    response = await fetch("/backend" + path, {
      ...options,
      headers,
      cache: "no-store",
    });
  } catch {
    throw new BackendError(
      503,
      null,
      "No se pudo conectar con Forja. Intenta de nuevo.",
    );
  }
  const text = await response.text();
  let payload: unknown = null;
  try {
    payload = text ? JSON.parse(text) : null;
  } catch {
    payload = text;
  }
  if (!response.ok) {
    const problem = payload as { detail?: string; title?: string };
    const retry = Number(response.headers.get("retry-after"));
    const retryAfter = response.status === 429 && Number.isSafeInteger(retry) && retry > 0 && retry <= 86400 ? retry : 0;
    const message = response.status === 429
      ? retryMessage(retryAfter)
      : problem?.detail || problem?.title || `Error HTTP ${response.status}`;
    throw new BackendError(
      response.status,
      payload,
      message,
      retryAfter,
    );
  }
  return payload as T;
}
