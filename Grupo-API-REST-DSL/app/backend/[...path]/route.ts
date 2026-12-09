import { NextRequest } from "next/server";
import { isIP } from "node:net";
import { countryDenied, outsidePanama } from "../../../lib/hosted-access";
import { allowsBackendRoute, needsJsonBody } from "../../../lib/backend-routes";
import { collectionQuery } from "../../../backend/edge/collection-query.mjs";
export const runtime = "nodejs";
export const dynamic = "force-dynamic";
export const maxDuration = 240;
const maxBodyBytes = 65536;
const sessionCookie = "__Host-forja_session";
const swaggerPolicy = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; connect-src 'self'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

function allowsResponseType(endpoint: string, contentType: string, ok: boolean) {
  if (!contentType || contentType === "application/json" || contentType === "application/problem+json") return true;
  if (!ok) return false;
  if (endpoint.endsWith("/download")) return contentType === "application/zip";
  if (!/(?:^|\/)swagger\//.test(endpoint)) return false;
  if (endpoint.endsWith("/index.html")) return contentType === "text/html";
  if (endpoint.endsWith(".js")) return contentType === "text/javascript" || contentType === "application/javascript";
  if (endpoint.endsWith(".css")) return contentType === "text/css";
  return endpoint.endsWith(".png") && contentType === "image/png";
}

async function boundedBody(request: Request, maxBytes: number) {
  if (Number(request.headers.get("content-length")) > maxBytes) return null;
  const reader = request.body?.getReader();
  if (!reader) return new Uint8Array(0);
  const buffer = new Uint8Array(maxBytes);
  let size = 0;
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) return buffer.slice(0, size);
      if (size + value.length > maxBytes) {
        void reader.cancel().catch(() => {});
        return null;
      }
      buffer.set(value, size);
      size += value.length;
    }
  } finally { reader.releaseLock(); }
}

function unavailable() {
  return Response.json({ status: 503, title: "Servicio no disponible", detail: "No pudimos completar la solicitud. Intenta de nuevo." }, { status: 503, headers: { "Cache-Control": "no-store" } });
}
async function forward(
  request: NextRequest,
  context: { params: Promise<{ path: string[] }> },
) {
  if (outsidePanama(request)) return countryDenied();
  const { path } = await context.params;
  const endpoint = path.join("/");
  const hosted = process.env.VERCEL === "1";
  if (hosted && (path[0] === "swagger" || endpoint === "admin/auth/verify")) {
    return new Response(null, { status: 404, headers: { "Cache-Control": "no-store" } });
  }
  if (path.some((part) => !/^[a-z0-9_-]/i.test(part) || /[^a-z0-9_.-]/i.test(part)) || !allowsBackendRoute(request.method, endpoint)) {
    return new Response(null, { status: 404 });
  }
  const query = request.nextUrl.searchParams;
  const canPage = hosted ? collectionQuery(request.method, endpoint, query) : null;
  if (request.method === "DELETE" ? (query.size !== 1 || query.get("confirm") !== "true") : query.size !== 0 && !canPage) {
    return Response.json({ title: "Parámetros de solicitud no válidos" }, { status: 400, headers: { "Cache-Control": "no-store" } });
  }
  const writes = ["POST", "PUT", "DELETE"].includes(request.method);
  const origin = request.headers.get("origin");
  const session = request.cookies.get(sessionCookie)?.value;
  const validSession = !!session && /^[a-f0-9]{64}$/.test(session);
  const requestOrigin = `${hosted ? "https:" : request.nextUrl.protocol}//${request.headers.get("host") ?? request.nextUrl.host}`;
  const browserWrite = hosted && (validSession || endpoint.startsWith("auth/"));
  if (writes && (request.headers.get("sec-fetch-site") === "cross-site" ||
    ((browserWrite || origin) && origin !== requestOrigin))) {
    return Response.json({ title: "Origen de solicitud no autorizado" }, { status: 403, headers: { "Cache-Control": "no-store" } });
  }
  const expectsJson = needsJsonBody(request.method, endpoint);
  if (expectsJson && request.headers.get("content-type")?.split(";", 1)[0].trim().toLowerCase() !== "application/json") {
    return Response.json({ title: "Se requiere application/json" }, { status: 415, headers: { "Cache-Control": "no-store" } });
  }
  const originKey = process.env.FORJA_ORIGIN_KEY;
  const backendUrl = process.env.FORJA_BACKEND_URL;
  if (hosted && (!backendUrl || !originKey || originKey.length < 32)) return unavailable();
  const headers = new Headers({ "X-Forja-Proxy": "true" });
  if (originKey) headers.set("X-Forja-Origin-Key", originKey);
  if (expectsJson) headers.set("Content-Type", "application/json");
  const key = request.headers.get("x-api-key");
  if (key && key.length <= 512 && !key.includes(",")) headers.set("X-Api-Key", key);
  if (validSession) headers.set("Cookie", `${sessionCookie}=${session}`);
  const clientIp = hosted ? request.headers.get("x-vercel-forwarded-for") : null;
  if (clientIp && isIP(clientIp)) headers.set("X-Forja-Client-IP", clientIp);
  try {
    const target = new URL(backendUrl || "http://127.0.0.1:5090");
    if ((hosted && target.protocol !== "https:") || target.username || target.password || target.pathname !== "/") return unavailable();
    target.pathname = "/" + endpoint;
    target.search = request.method === "DELETE" ? "?confirm=true" : canPage?.paginated ? query.toString() : "";
    const body = expectsJson ? await boundedBody(request, path[0] === "auth" ? 4096 : maxBodyBytes) : undefined;
    if (body === null)
      return Response.json(
        { status: 413, title: "Solicitud demasiado grande" },
        { status: 413 },
      );
    const response = await fetch(target, {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      signal: AbortSignal.any([request.signal, AbortSignal.timeout(path[0] === "auth" ? 25000 : 225000)]),
      redirect: "manual",
    });
    if (hosted && response.status >= 500) {
      void response.body?.cancel().catch(() => {});
      return unavailable();
    }
    if (hosted && endpoint === "health" && request.method === "GET" && response.ok) {
      const health = await response.json();
      return Response.json({
        ready: health.database === true,
        accounts: health.accounts === true,
        artifactLanguage: health.artifactLanguage === "javascript" ? "javascript" : undefined,
      }, { headers: { "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff" } });
    }
    const contentType = response.headers.get("content-type")?.split(";", 1)[0].trim().toLowerCase() ?? "";
    if (!allowsResponseType(endpoint, contentType, response.ok)) return unavailable();
    const outputHeaders = new Headers({ "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff" });
    for (const name of ["content-type", "www-authenticate", "retry-after"]) {
      const value = response.headers.get(name);
      if (value) outputHeaders.set(name, value);
    }
    const location = response.headers.get("location");
    if (endpoint === "auth/confirm" || endpoint === "auth/logout") {
      const cookie = response.headers.get("set-cookie");
      if (cookie && /^__Host-forja_session=(?:[a-f0-9]{64})?; Secure; HttpOnly; SameSite=Strict; Path=\/; Max-Age=(?:86400|0)$/.test(cookie))
        outputHeaders.set("Set-Cookie", cookie);
    }
    if (location && /^\/(?:admin\/resources|api\/[a-z][a-z0-9_]{0,65})\/[1-9][0-9]{0,9}$/.test(location))
      outputHeaders.set("location", "/backend" + location);
    if (response.status >= 300 && response.status < 400 && response.status !== 304) return unavailable();
    if (contentType === "application/zip") {
      const id = endpoint.split("/").at(-2);
      outputHeaders.set("Content-Disposition", `attachment; filename="Forja-${id}.zip"`);
    }
    if (contentType === "text/html" && hosted) {
      outputHeaders.set("Content-Security-Policy", swaggerPolicy);
    }
    return new Response([204, 205, 304].includes(response.status) ? null : response.body, {
      status: response.status,
      headers: outputHeaders,
    });
  } catch {
    return unavailable();
  }
}
export { forward as GET, forward as HEAD, forward as POST, forward as PUT, forward as DELETE };
