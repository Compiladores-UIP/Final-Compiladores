export function outsidePanama(request: Request) {
  return process.env.VERCEL === "1" && request.headers.get("x-vercel-ip-country") !== "PA";
}

export function countryDenied() {
  return new Response("Forja solo está disponible desde Panamá.", {
    status: 403,
    headers: { "Cache-Control": "private, no-store", "Content-Type": "text/plain; charset=utf-8" },
  });
}
