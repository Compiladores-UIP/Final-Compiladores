'use strict';
const http = require('http');
const fs = require('fs');
const path = require('path');
const { compileConfig } = require('./config-compiler');
const { buildCalc, BUILDS } = require('./calc-builder');
const { compileExpr } = require('./expr-compiler');

const PORT = process.env.PORT || 3000;
const BYTEWARS_ONLY = process.env.BYTEWARS_ONLY === '1';
const PUBLIC = path.join(__dirname, '..', 'public');
const MIME = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'text/javascript', '.json': 'application/json',
  '.svg': 'image/svg+xml', '.md': 'text/markdown; charset=utf-8', '.png': 'image/png', '.exe': 'application/vnd.microsoft.portable-executable', '.wasm': 'application/wasm' };
const BUILD_FILES = new Set(['calc.exe', 'expr.exe', 'app.html', 'calc.js', 'config.h', 'buttons.h', 'main_win.c', 'engine.h', 'expr.c']);

function readBody(req) {
  return new Promise((resolve, reject) => {
    let size = 0; const chunks = [];
    req.on('data', (c) => { size += c.length; if (size > 100_000) { reject(new Error('Cuerpo demasiado grande')); req.destroy(); } else chunks.push(c); });
    req.on('end', () => { try { resolve(JSON.parse(Buffer.concat(chunks).toString() || '{}')); } catch { reject(new Error('JSON inválido')); } });
  });
}
const send = (res, code, obj) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(obj)); };

const API = BYTEWARS_ONLY ? {} : {
  '/api/config/compile': async (b) => compileConfig(b.source ?? ''),
  '/api/calc/build': async (b) => buildCalc(b.xml ?? ''),
  '/api/expr/compile': async (b) => compileExpr(b.source ?? ''),
};

function serveFile(res, file, extra = {}) {
  fs.readFile(file, (err, data) => {
    if (err) { res.writeHead(404); return res.end('No encontrado'); }
    res.writeHead(200, { 'Content-Type': MIME[path.extname(file)] || 'application/octet-stream', ...extra });
    res.end(data);
  });
}

http.createServer(async (req, res) => {
  const url = new URL(req.url, 'http://x');
  try {
    if (req.method === 'POST' && API[url.pathname]) return send(res, 200, await API[url.pathname](await readBody(req)));
    if (req.method !== 'GET') { res.writeHead(405); return res.end(); }

    const bm = /^\/builds\/([a-f0-9]{12})\/([\w.]+)$/.exec(url.pathname);
    if (bm) {
      if (!BUILD_FILES.has(bm[2])) { res.writeHead(404); return res.end(); }
      const dl = bm[2].endsWith('.exe') ? { 'Content-Disposition': `attachment; filename="${bm[2]}"` } : {};
      return serveFile(res, path.join(BUILDS, bm[1], bm[2]), dl);
    }
    const rel = url.pathname === '/' ? 'index.html' : url.pathname.slice(1);
    const file = path.normalize(path.join(PUBLIC, rel));
    if (!file.startsWith(PUBLIC + path.sep)) { res.writeHead(403); return res.end(); }
    serveFile(res, file);
  } catch (e) {
    send(res, 400, { error: e.message });
  }
}).listen(PORT, () => console.log(`Portal en http://localhost:${PORT}`));

// Limpia compilaciones de más de 2 horas
setInterval(() => {
  for (const d of fs.readdirSync(BUILDS)) {
    const p = path.join(BUILDS, d);
    if (/^[a-f0-9]{12}$/.test(d) && Date.now() - fs.statSync(p).mtimeMs > 2 * 3600_000) fs.rmSync(p, { recursive: true, force: true });
  }
}, 600_000).unref();
