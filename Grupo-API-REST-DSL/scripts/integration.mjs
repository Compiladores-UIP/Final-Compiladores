import assert from "node:assert/strict";
import fs from "node:fs/promises";
import { execFileSync } from "node:child_process";
const base = process.env.FORJA_TEST_URL || "http://127.0.0.1:5090";
const key = (
  process.env.WriteKey ||
  (await fs.readFile("backend/Forja.Api/.local/write-key.txt", "utf8"))
).trim();
const checks = [];
async function request(
  path,
  { method = "GET", body, auth = true, status = 200 } = {},
) {
  const response = await fetch(base + path, {
    method,
    headers: {
      "Content-Type": "application/json",
      ...(auth ? { "X-Api-Key": key } : {}),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: AbortSignal.timeout(240000),
  });
  const text = await response.text();
  let data;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = text;
  }
  assert.equal(
    response.status,
    status,
    `${method} ${path}: ${text.slice(0, 5000)}`,
  );
  return data;
}
function pass(label) {
  checks.push(label);
  console.log("PASS " + label);
}
const stamp = Date.now();
const name = "Ensayo" + stamp;
const source = (n) =>
  `RECURSO ${n} {\n id: entero\n nombre: texto\n precio: decimal\n stock: entero\n activo: booleano\n fecha: fecha\n}\nOPERACIONES { GET POST PUT DELETE }`;
const health = await request("/health", { auth: false });
assert.equal(health.database, true);
pass("Conexión SQL Server real");
await request("/admin/resources", {
  method: "POST",
  body: { name, source: source(name) },
  auth: false,
  status: 401,
});
pass("Administración rechaza escrituras sin credencial");
await request("/admin/resources", {
  method: "POST",
  body: {
    name: "Abuso { id: entero } OPERACIONES { GET }//",
    source: "RECURSO Abuso { id: entero } OPERACIONES { GET }",
  },
  status: 422,
});
pass("Nombres administrativos rechazan texto incrustado y comentarios");

const draft = await request("/admin/resources", {
  method: "POST",
  body: { name: "Borrador" + stamp, source: source("Borrador" + stamp) },
  status: 201,
});

for (const [path, method, body] of [
  [
    `/admin/resources/${draft.id}`,
    "PUT",
    { name: draft.name, source: draft.source, version: 1 },
  ],
  [`/admin/resources/${draft.id}?confirm=true`, "DELETE", undefined],
  [`/admin/resources/${draft.id}/compile`, "POST", undefined],
])
  await request(path, { method, body, auth: false, status: 401 });
const wrongKey = await fetch(base + "/admin/auth/verify", {
  method: "POST",
  headers: { "X-Api-Key": "incorrecta" },
});
assert.equal(wrongKey.status, 401);
pass(
  "Guardar, eliminar y compilar exigen credencial; una credencial falsa se rechaza",
);
const changed = await request(`/admin/resources/${draft.id}`, {
  method: "PUT",
  body: {
    name: draft.name,
    source: draft.source + "\n// revisión",
    version: draft.version,
  },
});
assert.equal(changed.version, 2);
await request(`/admin/resources/${draft.id}`, {
  method: "PUT",
  body: { name: draft.name, source: draft.source, version: 1 },
  status: 409,
});
assert.equal((await request(`/admin/resources/${draft.id}/sources`)).length, 2);
pass(
  "Create, Read y Update SQL de definiciones con versiones y control de concurrencia",
);
await request(`/admin/resources/${draft.id}`, {
  method: "DELETE",
  status: 400,
});
await request(`/admin/resources/${draft.id}?confirm=true`, {
  method: "DELETE",
  status: 204,
});
await request(`/admin/resources/${draft.id}`, { status: 404 });
pass("Delete de borrador con confirmación real");
const definition = await request("/admin/resources", {
  method: "POST",
  body: { name, source: source(name) },
  status: 201,
});
await request("/admin/resources", {
  method: "POST",
  body: { name, source: source(name) },
  status: 409,
});
const collisionName = "Colision" + stamp;
const collision = await request("/admin/resources", {
  method: "POST",
  body: { name: collisionName, source: source(collisionName) },
  status: 201,
});
await request("/admin/resources", {
  method: "POST",
  body: { name: collisionName + "es", source: source(collisionName + "es") },
  status: 409,
});
await request(`/admin/resources/${collision.id}?confirm=true`, {
  method: "DELETE",
  status: 204,
});
pass("Nombres y rutas únicos entre definiciones");
const compiled = await request(`/admin/resources/${definition.id}/compile`, {
  method: "POST",
});
assert.equal(compiled.ast.name, name);
assert.ok(compiled.tokens.length > 10);
assert.ok(compiled.files["migration.sql"].includes("CREATE TABLE"));
assert.match(
  compiled.files["build.log"],
  /0 (Error|errores|Errores)|Build succeeded|Compilación correcta/i,
);
assert.ok(compiled.files[`${name}Controller.cs`]);
pass(
  "Lexer → parser → AST → C# → dotnet build → migración EF → API ejecutable",
);
const route = compiled.ast.route;
const published = await request(`/admin/resources/${definition.id}`);
const generatedSpec = await request(
  `/runtime/${definition.id}/swagger/v1/swagger.json`,
);
const documented = Object.entries(generatedSpec.paths)
  .filter(([path]) => path.startsWith("/api/"))
  .flatMap(([path, methods]) =>
    Object.keys(methods).map((method) => method.toUpperCase() + " " + path),
  )
  .sort();
assert.deepEqual(
  published.endpoints.map((e) => e.method + " " + e.path).sort(),
  documented,
);
pass(
  "Metadatos SQL coinciden con todos los endpoints de OpenAPI, incluido GET por ID",
);

const item = {
  nombre: "Producto persistente",
  precio: 18.5,
  stock: 4,
  activo: true,
  fecha: "2026-11-19T12:00:00Z",
};
await request(route, { method: "POST", body: item, auth: false, status: 401 });
await request(route, {
  method: "POST",
  body: { ...item, stock: 1.5 },
  status: 400,
});
await request(route, {
  method: "POST",
  body: { ...item, fecha: "no-es-fecha" },
  status: 400,
});
await request(route, {
  method: "POST",
  body: { ...item, precio: 1.234 },
  status: 400,
});
await request(route, {
  method: "POST",
  body: { ...item, campoIntruso: true },
  status: 400,
});
const { nombre, ...missing } = item;
await request(route, { method: "POST", body: missing, status: 400 });
pass(
  "API generada valida autenticación, modelos, tipos, fechas, precisión y campos adicionales",
);
const created = await request(route, {
  method: "POST",
  body: item,
  status: 201,
});
assert.ok(created.id > 0);
assert.equal(
  (await request(route, { auth: false })).find((x) => x.id === created.id)
    .nombre,
  item.nombre,
);
assert.equal((await request(route + "/" + created.id)).nombre, item.nombre);

await request(route + "/" + created.id, {
  method: "PUT",
  body: item,
  auth: false,
  status: 401,
});
await request(route + "/" + created.id + "?confirm=true", {
  method: "DELETE",
  auth: false,
  status: 401,
});
pass("PUT y DELETE de negocio también rechazan escrituras anónimas");
const sqlText = "texto'); DROP TABLE [" + route.slice(5) + "]; --";
const quoted = await request(route, {
  method: "POST",
  body: { ...item, nombre: sqlText },
  status: 201,
});
assert.equal((await request(route + "/" + quoted.id)).nombre, sqlText);
await request(route + "/" + quoted.id + "?confirm=true", {
  method: "DELETE",
  status: 204,
});
pass("Texto con sintaxis SQL se persiste como dato sin ejecutar instrucciones");
const updated = await request(route + "/" + created.id, {
  method: "PUT",
  body: { ...item, nombre: "Actualizado", stock: 7 },
});
assert.equal(updated.stock, 7);
pass("POST / GET / PUT HTTP con EF Core y SQL");
const sql = execFileSync(
  "sqlcmd",
  [
    "-S",
    process.env.FORJA_SQL_SERVER || ".\\SQLEXPRESS",
    "-E",
    "-C",
    "-d",
    `Forja_Resource_${definition.id}`,
    "-h",
    "-1",
    "-W",
    "-Q",
    `SET NOCOUNT ON; SELECT [Stock] FROM [${route.slice(5)}] WHERE [Id] = ${Number(created.id)};`,
  ],
  { encoding: "utf8", windowsHide: true },
);
assert.match(sql.trim(), /^7$/);
pass("Lectura independiente con sqlcmd confirma el registro en SQL Server");
const spec = await request(
  `/runtime/${definition.id}/swagger/v1/swagger.json`,
  { auth: false },
);
assert.ok(spec.paths[route].post);
assert.ok(spec.components.securitySchemes.ApiKey);
pass("OpenAPI generado documenta endpoints y autenticación");
const otherName = "Aislado" + stamp;
const other = await request("/admin/resources", {
  method: "POST",
  body: { name: otherName, source: source(otherName) },
  status: 201,
});
const otherCompiled = await request(`/admin/resources/${other.id}/compile`, {
  method: "POST",
});
assert.deepEqual(await request(otherCompiled.ast.route), []);
pass("Aislamiento de datos entre APIs generadas");
const bad = await request(`/admin/resources/${definition.id}`, {
  method: "PUT",
  body: {
    name,
    source: source(name).replace("stock: entero", "stock: moneda"),
    version: definition.version,
  },
});
await request(`/admin/resources/${definition.id}/compile`, {
  method: "POST",
  status: 422,
});
assert.equal((await request(route)).length, 1);
pass(
  "Diagnóstico semántico persistido y API publicada conservada ante compilación fallida",
);
const additive = source(name)
  .replace("GET POST PUT DELETE", "GET POST DELETE")
  .replace("activo: booleano", "activo: booleano\n etiqueta: texto");
const revision = await request(`/admin/resources/${definition.id}`, {
  method: "PUT",
  body: { name, source: additive, version: bad.version },
});
await request(`/admin/resources/${definition.id}/compile`, { method: "POST" });
const retained = await request(route);
assert.equal(retained[0].stock, 7);
assert.equal(retained[0].etiqueta, "");
pass("Migración incremental añade un campo y conserva registros existentes");
await request(route + "/" + created.id, {
  method: "PUT",
  body: item,
  status: 405,
});
const revisedSpec = await request(
  `/runtime/${definition.id}/swagger/v1/swagger.json`,
);
assert.equal(revisedSpec.paths[route + "/{id}"].put, undefined);
pass("Cambiar operaciones en el DSL actualiza la API ejecutada y su OpenAPI");

await request(`/admin/resources/${definition.id}`, {
  method: "PUT",
  body: { name, source: source(name), version: revision.version },
});
await request(`/admin/resources/${definition.id}/compile`, {
  method: "POST",
  status: 422,
});
pass("Migración destructiva bloqueada");
await request(route + "/" + created.id, { method: "DELETE", status: 400 });
await request(route + "/" + created.id + "?confirm=true", {
  method: "DELETE",
  status: 204,
});
assert.deepEqual(await request(route), []);
await request(route + "/2147483647?confirm=true", {
  method: "DELETE",
  status: 404,
});
pass("DELETE confirmado y errores 404 reales");
await request(`/admin/resources/${definition.id}?confirm=true`, {
  method: "DELETE",
  status: 409,
});
pass("Una definición publicada no puede borrarse como borrador");
const executions = await request("/admin/compilations");
const evidence = executions.find(
  (c) => c.resourceDefinitionId === definition.id && c.state === "Completada",
);
const detail = await request("/admin/compilations/" + evidence.id);
assert.ok(detail.artifacts.some((a) => a.name === "build.log"));
assert.ok(detail.source);
pass("Trazabilidad inmutable: fuente original, resultado y artefactos en SQL");
const current = await request(`/admin/resources/${definition.id}`);
await request(`/admin/resources/${definition.id}`, {
  method: "PUT",
  body: { name, source: additive, version: current.version },
});
await fs.mkdir("docs/evidence", { recursive: true });
await fs.writeFile(
  "docs/evidence/integration.json",
  JSON.stringify(
    {
      at: new Date().toISOString(),
      checks,
      resources: [definition.id, other.id],
      sqlProvider: health.provider,
    },
    null,
    2,
  ),
);
console.log(`\n${checks.length} comprobaciones aprobadas.`);
