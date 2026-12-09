import { randomBytes } from "node:crypto";
import { NextRequest, NextResponse } from "next/server";
import { countryDenied, outsidePanama } from "./lib/hosted-access";

export function proxy(request: NextRequest) {
  if (outsidePanama(request)) return countryDenied();
  if (!["/", "/estudio", "/manual", "/cuenta", "/ejemplos"].includes(request.nextUrl.pathname)) return NextResponse.next();

  const nonce = randomBytes(18).toString("base64");
  const turnstile = "https://challenges.cloudflare.com";
  const development = process.env.NODE_ENV === "development";
  const policy = [
    "default-src 'none'",
    `script-src 'nonce-${nonce}' 'strict-dynamic' 'self' ${turnstile}${development ? " 'unsafe-eval'" : ""}`,
    development ? "style-src 'self' 'unsafe-inline'" : `style-src 'self' 'nonce-${nonce}'`,
    "img-src 'self' data: blob:",
    "font-src 'self'",
    `connect-src 'self' ${turnstile}${development ? " ws: wss:" : ""}`,
    `frame-src ${turnstile}`,
    "frame-ancestors 'none'",
    "object-src 'none'",
    "base-uri 'none'",
    "form-action 'self'",
  ].join("; ");
  const headers = new Headers(request.headers);
  headers.set("content-security-policy", policy);
  headers.set("x-forja-nonce", nonce);
  const response = NextResponse.next({ request: { headers } });
  response.headers.set("Content-Security-Policy", policy);
  response.headers.set("Cache-Control", "private, no-store");
  return response;
}
