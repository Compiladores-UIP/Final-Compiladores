import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";
import assert from "node:assert/strict";
import { test } from "node:test";
import worker from "./worker.mjs";

test("registro, claves y CRUD aislados por cuenta", async (t) => {
  t.mock.timers.enable({ apis: ["Date"], now: new Date("2026-11-21T00:00:20Z") });
  const sqlite = new DatabaseSync(":memory:");
  t.after(() => sqlite.close());
  for (const file of ["schema.sql", "accounts.sql", "sessions.sql"]) {
    sqlite.exec(readFileSync(new URL(file, import.meta.url), "utf8"));
  }
  const env = {
    DB: {
      prepare(sql) {
        const statement = sqlite.prepare(sql);
        const bind = (...args) => ({
          first: async () => statement.get(...args) ?? null,
          all: async () => ({ results: statement.all(...args) }),
          run: async () => statement.run(...args),
        });
        return { ...bind(), bind };
      },
      async batch(statements) {
        sqlite.exec("BEGIN");
        try {
          for (const statement of statements) await statement.run();
          sqlite.exec("COMMIT");
        } catch (error) {
          sqlite.exec("ROLLBACK");
          throw error;
        }
      },
    },
    ORIGIN_KEY: "o".repeat(32),
    WRITE_KEY: "w".repeat(32),
    AUTH_SECRET: "a".repeat(32),
    AUTH_HOST: "forja.example",
    TURNSTILE_SITE_KEY: "test-site",
    TURNSTILE_SECRET: "test-secret",
    RESEND_API_KEY: "test-resend",
    MAIL_FROM: "Forja <test@forja.example>",
  };
  const received = new Map();
  let deliveries = 0;
  t.mock.method(globalThis, "fetch", async (url, options) => {
    if (url === "https://challenges.cloudflare.com/turnstile/v0/siteverify") {
      const token = options.body.get("response");
      const success = token.startsWith("valid-");
      return Response.json({ success, hostname: env.AUTH_HOST, action: "forja_email" });
    }
    assert.equal(url, "https://api.resend.com/emails");
    const mail = JSON.parse(options.body);
    assert.match(mail.html, /Tu código de acceso/);
    assert.match(mail.html, /https:\/\/forja-eight-mu\.vercel\.app\/cuenta/);
    received.set(mail.to[0], mail.text.match(/\d{8}/)[0]);
    deliveries++;
    return Response.json({ id: "test" });
  });
  const call = async (path, { method = "GET", input, cookie, key, ip, expected = 200 } = {}) => {
    const headers = new Headers({ "X-Forja-Origin-Key": env.ORIGIN_KEY });
    if (cookie) headers.set("Cookie", cookie);
    if (key) headers.set("X-Api-Key", key);
    if (ip) headers.set("X-Forja-Client-IP", ip);
    if (input) headers.set("Content-Type", "application/json");
    const response = await worker.fetch(new Request("https://forja.example" + path, {
      method, headers, body: input ? JSON.stringify(input) : undefined,
    }), env);
    const body = await response.text();
    assert.equal(response.status, expected, body);
    return { headers: response.headers, data: body ? JSON.parse(body) : null };
  };
  const post = (path, input, expected, cookie) => call(path, { method: "POST", input, expected, cookie });
  assert.equal((await call("/admin/resources")).data[0].name, "Producto");
  env.ACCOUNT_MODE = "enabled";
  env.MAIL_PROVIDER = "brevo";
  assert.equal((await call("/auth/config")).data.enabled, false);
  env.BREVO_SMTP_LOGIN = "forja@example.com";
  env.BREVO_SMTP_PASSWORD = "test-smtp";
  assert.equal((await call("/auth/config")).data.enabled, true);
  env.MAIL_PROVIDER = "resend";
  await call("/admin/resources", { key: env.WRITE_KEY, expected: 401 });
  await post("/auth/request", { email: "one@example.com", captcha: "x".repeat(4200) }, 413);
  await post("/auth/request", { email: "one@example.com", captcha: "invalid" }, 400);
  assert.equal((await call("/auth/config", { method: "HEAD" })).data, null);
  const beforeBurst = deliveries;
  const simultaneous = await Promise.all([1, 2].map((n) => worker.fetch(new Request("https://forja.example/auth/request", {
    method: "POST",
    headers: { "X-Forja-Origin-Key": env.ORIGIN_KEY, "X-Forja-Client-IP": `192.0.2.${n}`, "Content-Type": "application/json" },
    body: JSON.stringify({ email: n === 1 ? "burst@example.com" : " BURST@example.com ", captcha: "valid-burst-" + n }),
  }), env)));
  assert.deepEqual(simultaneous.map(item => item.status).sort(), [202, 429]);
  assert.equal(simultaneous.find(item => item.status === 429).headers.get("Retry-After"), "60");
  assert.equal(deliveries, beforeBurst + 1);
  async function register(email, suffix = "") {
    const token = "valid-" + email + suffix;
    const { data: { challenge } } = await post("/auth/request", { email, captcha: token }, 202);
    const code = received.get(email);
    await post("/auth/request", { email, captcha: token }, 400);
    const verified = await post("/auth/confirm", { challenge, code }, 200);
    const header = verified.headers.get("Set-Cookie");
    assert.match(header, /^__Host-forja_session=[a-f0-9]{64}; Secure; HttpOnly; SameSite=Strict; Path=\/; Max-Age=86400$/);
    await post("/auth/confirm", { challenge, code }, 400);
    assert.equal(verified.data.email, email);
    return header.split(";")[0];
  }
  const first = await register("one@example.com");
  const second = await register("two@example.com");
  await post("/auth/request", { email: "ONE@example.com", captcha: "valid-one-before-cooldown" }, 429);
  t.mock.timers.tick(60000);
  const extra = await register("one@example.com", "-second-session");
  const { data: sessions } = await call("/auth/sessions", { cookie: first });
  assert.equal(sessions.length, 2);
  const remote = sessions.find((session) => !session.current);
  assert.match(remote.id, /^[a-f0-9]{32}$/);
  await call("/auth/sessions/" + remote.id + "?confirm=true", { method: "DELETE", cookie: second, expected: 404 });
  await call("/auth/sessions/" + remote.id + "?confirm=true", { method: "DELETE", cookie: first });
  await call("/auth/session", { cookie: extra, expected: 401 });
  await call("/swagger/index.html", { cookie: first, expected: 404 });
  assert.deepEqual((await call("/auth/api-key", { cookie: first })).data, { expiresAt: null });
  assert.deepEqual((await call("/admin/resources", { cookie: first })).data, []);
  const source = "RECURSO Producto { id: entero nombre: texto precio: decimal } OPERACIONES { GET POST PUT DELETE }";
  const resource = { name: "Producto", source };
  const a = (await post("/admin/resources", resource, 201, first)).data;
  const b = (await post("/admin/resources", resource, 201, second)).data;
  assert.notEqual(a.id, b.id);
  assert.equal(a.route, "/api/productos");
  await call("/admin/resources/" + a.id, { cookie: second, expected: 404 });
  await post("/admin/resources/" + a.id + "/compile", null, 200, first);
  await post("/admin/resources/" + b.id + "/compile", null, 200, second);
  const spec = (await call("/runtime/" + a.id + "/swagger/v1/swagger.json", { cookie: first })).data;
  assert.deepEqual(spec.security, [{ ApiKey: [] }]);
  assert.ok(spec.paths[a.route].get.responses[401]);
  assert.ok(spec.paths[a.route].get.responses[429].headers["Retry-After"]);
  assert.deepEqual(spec.paths[a.route].get.parameters.map(({ name }) => name), ["limit", "after"]);
  const history = (await call("/admin/compilations", { cookie: first })).data;
  await call("/admin/compilations/" + history[0].id, { cookie: second, expected: 404 });
  sqlite.prepare("UPDATE account_limits SET hits=15 WHERE bucket='window:60:compile:total'").run();
  const limitedCompile = await post("/admin/resources/" + a.id + "/compile", null, 429, first);
  assert.equal(limitedCompile.headers.get("Retry-After"), "40");
  assert.equal((await call("/admin/compilations", { cookie: first })).data.length, history.length);
  const label = "O'Brien <edición>";
  await post(a.route, { nombre: label, precio: 2.5, formato: "especial" }, 400, first);
  const record = (await post(a.route, { nombre: label, precio: 2.5 }, 201, first)).data;
  assert.equal(record.nombre, label);
  const nextRecord = (await post(a.route, { nombre: "Lápiz", precio: 1.5 }, 201, first)).data;
  assert.deepEqual((await call(a.route + "?limit=1", { cookie: first })).data, [record]);
  assert.deepEqual((await call(a.route + "?limit=1&after=" + record.id, { cookie: first })).data, [nextRecord]);
  assert.deepEqual((await call(a.route + "?after=" + nextRecord.id, { cookie: first })).data, []);
  for (const query of ["limit=0", "limit=101", "limit=1&limit=2", "after=01", "after=-1", "otro=1"])
    await call(a.route + "?" + query, { cookie: first, expected: 400 });
  await call(a.route + "/" + record.id + "?limit=1", { cookie: first, expected: 400 });
  assert.deepEqual((await call(b.route, { cookie: second })).data, []);
  const item = a.route + "/" + record.id;
  assert.equal((await call(item, { cookie: first })).data.nombre, label);
  assert.equal((await call(item, {
    method: "PUT", input: { nombre: "Cuaderno", precio: 3 }, cookie: first,
  })).data.precio, 3);
  const { data: { key, expiresAt } } = await post("/auth/api-key", null, 200, first);
  assert.deepEqual((await call("/auth/api-key", { cookie: first })).data, { expiresAt });
  assert.match(key, /^forja_[a-f0-9]{64}$/);
  assert.equal((await call(item, { key })).data.id, record.id);
  await call("/admin/resources", { key, expected: 401 });
  await call("/auth/api-key?confirm=true", { method: "DELETE", cookie: first });
  assert.deepEqual((await call("/auth/api-key", { cookie: first })).data, { expiresAt: null });
  await call(item, { key, expected: 401 });
  await call(item + "?confirm=true", { method: "DELETE", cookie: first, expected: 204 });
  await call(item, { cookie: first, expected: 404 });
  const account = sqlite.prepare("SELECT id FROM accounts WHERE email=?").get("one@example.com");
  const setUsage = sqlite.prepare("UPDATE account_limits SET hits=? WHERE bucket=?");
  await call(a.route, { cookie: first });
  setUsage.run(24, `window:60:account:${account.id}:collection-full`);
  const wholeList = await call(a.route, { cookie: first, expected: 429 });
  assert.equal(wholeList.headers.get("Retry-After"), "40");
  assert.deepEqual((await call(a.route + "?limit=1", { cookie: first })).data, [nextRecord]);
  await call(b.route, { cookie: second });
  setUsage.run(179, `window:60:account:${account.id}:read`);
  const responses = await Promise.all(Array.from({ length: 2 }, () => {
    const req = new Request("https://forja.example/admin/resources", { headers: { "X-Forja-Origin-Key": env.ORIGIN_KEY, Cookie: first } });
    return worker.fetch(req, env);
  }));
  assert.deepEqual(responses.map(response => response.status).sort(), [200, 429]);
  assert.equal(responses.find(response => response.status === 429).headers.get("Retry-After"), "40");
  setUsage.run(300, `window:86400:account:${account.id}:write`);
  const daily = await call(a.route, { method: "POST", cookie: first, input: { nombre: "Otro", precio: 3 }, expected: 429 });
  assert.equal(daily.headers.get("Retry-After"), "86320");
  t.mock.timers.tick(40000);
  await call("/admin/resources", { cookie: first });
  await call(a.route, { method: "POST", cookie: first, input: { nombre: "Otro", precio: 3 }, expected: 429 });
  await call("/admin/resources", { cookie: second });
  await post(b.route, { nombre: "Otro", precio: 3 }, 201, second);
  await post("/auth/logout", null, 200, first);
  await call("/auth/session", { cookie: first, expected: 401 });
  sqlite.prepare("UPDATE credentials SET last_seen_at=? WHERE kind='session'").run(Math.floor(Date.now() / 1000) - 1801);
  await call("/auth/session", { cookie: second, expected: 401 });
  const beforeUnverifiedBurst = deliveries;
  for (let index = 0; index < 9; index++) {
    await call("/auth/request", { method: "POST", ip: "192.0.2.99", input: { email: "other@example.com", captcha: "invalid-" + index }, expected: index === 8 ? 429 : 400 });
  }
  assert.equal(deliveries, beforeUnverifiedBurst);
});
