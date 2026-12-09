const id = "[1-9][0-9]{0,9}";
const resource = "[a-z][a-z0-9_]{0,65}";
const swagger = "swagger(?:/(?:index\\.html|index\\.js|swagger-ui(?:-bundle|-standalone-preset)?\\.(?:js|css)|favicon-(?:16|32)x(?:16|32)\\.png|v1/swagger\\.json))?";

const readable = new RegExp(
  `^(?:health|auth/(?:config|session|sessions|api-key)|admin/(?:resources(?:/${id}(?:/(?:sources|result|runtime))?)?|endpoints|compilations(?:/${id}(?:/download)?)?)|api/${resource}(?:/${id})?|${swagger}|runtime/${id}/(?:health|${swagger}))$`,
);
const writable = {
  POST: new RegExp(`^(?:auth/(?:request|confirm|logout|api-key)|admin/(?:resources(?:/${id}/compile)?|auth/verify)|api/${resource})$`),
  PUT: new RegExp(`^(?:admin/resources|api/${resource})/${id}$`),
  DELETE: new RegExp(`^(?:auth/(?:api-key|sessions/(?:others|[a-f0-9]{32}))|(?:admin/resources|api/${resource})/${id})$`),
};

export function allowsBackendRoute(method: string, path: string) {
  if (method === "GET" || method === "HEAD") return readable.test(path);
  if (method === "POST" || method === "PUT" || method === "DELETE") return writable[method].test(path);
  return false;
}

export function needsJsonBody(method: string, path: string) {
  return method === "PUT" || (method === "POST" && (path === "admin/resources" || path.startsWith("api/") || path === "auth/request" || path === "auth/confirm"));
}
