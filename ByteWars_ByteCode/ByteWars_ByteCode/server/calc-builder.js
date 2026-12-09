'use strict';
// TEMA 4 — Compilador de calculadora
// XML (salida del Tema 11) → validación → layout → código C → .exe (mingw) + .wasm (emscripten)

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { execFile } = require('child_process');
const { parseXml } = require('./xml');
const { FUNCIONES, CIENTIFICAS, MODOS, TEMAS, COLORES, NAME_RE, TEMA_DEFAULTS } = require('./config-compiler');

const ROOT = path.join(__dirname, '..');
const BUILDS = path.join(ROOT, 'builds');
const TPL = (f) => fs.readFileSync(path.join(__dirname, 'templates', f), 'utf8');
const HEX = /^#[0-9a-fA-F]{6}$/;

// ───────── 1. Lectura y validación del XML ─────────
function readConfig(xml) {
  const errors = [];
  let root;
  try { root = parseXml(String(xml)); } catch (e) { return { errors: [`XML: ${e.message}`] }; }
  if (root.name !== 'calculadora') return { errors: [`El elemento raíz debe ser <calculadora>, no <${root.name}>`] };
  const kid = (n) => root.children.find((c) => c.name === n);
  const bad = (m) => errors.push(m);
  const num = (v, name, min, max) => {
    const n = Number(v);
    if (!Number.isInteger(n) || n < min || n > max) { bad(`${name} debe ser un entero entre ${min} y ${max}`); return min; }
    return n;
  };

  const nombre = root.attrs.nombre || '';
  if (!NAME_RE.test(nombre)) bad('El atributo nombre de <calculadora> es inválido (1-40 caracteres: letras, números, espacio . - _)');
  const titulo = (kid('titulo')?.text || nombre).trim();
  if (!NAME_RE.test(titulo)) bad('<titulo> es inválido (1-40 caracteres: letras, números, espacio . - _)');
  const modo = (kid('modo')?.text || '').trim();
  if (!MODOS.includes(modo)) bad(`<modo> debe ser ${MODOS.join(' o ')}`);
  const tema = kid('tema')?.attrs.nombre || '';
  if (!TEMAS.includes(tema)) bad(`<tema nombre="..."> debe ser ${TEMAS.join(' o ')}`);
  const ven = kid('ventana');
  const ancho = ven ? num(ven.attrs.ancho, 'ventana/ancho', 280, 800) : 360;
  const alto = ven ? num(ven.attrs.alto, 'ventana/alto', 360, 900) : 520;
  const decimales = kid('precision') ? num(kid('precision').attrs.decimales, 'precision/decimales', 0, 10) : 2;

  const colores = { ...(TEMA_DEFAULTS[tema] || TEMA_DEFAULTS.claro) };
  for (const c of kid('tema')?.children || []) {
    if (c.name !== 'color') continue;
    if (!COLORES.includes(c.attrs.elemento)) { bad(`Color desconocido '${c.attrs.elemento}'`); continue; }
    if (!HEX.test(c.attrs.valor || '')) { bad(`Color inválido para '${c.attrs.elemento}': use #rrggbb`); continue; }
    colores[c.attrs.elemento] = c.attrs.valor.toLowerCase();
  }

  const funciones = [];
  for (const f of kid('funciones')?.children || []) {
    const n = f.attrs.nombre;
    if (!FUNCIONES.includes(n)) bad(`Función desconocida '${n}'`);
    else if (!funciones.includes(n)) funciones.push(n);
  }
  if (!funciones.length) bad('<funciones> no puede estar vacío');
  if (modo === 'basica' && funciones.some((f) => CIENTIFICAS.includes(f))) bad('Hay funciones científicas pero el modo es basica');

  return errors.length ? { errors } : { errors, config: { nombre, titulo, modo, tema, ancho, alto, decimales, colores, funciones } };
}

// ───────── 2. Layout de botones (compartido por C y HTML) ─────────
function buildLayout(cfg) {
  const has = (f) => cfg.funciones.includes(f);
  const sci = [];
  if (cfg.modo === 'cientifica') sci.push({ label: '(', ins: '(' }, { label: ')', ins: ')' });
  if (has('potencia')) sci.push({ label: 'x^y', ins: '^' });
  if (has('raiz')) sci.push({ label: '√', ins: 'sqrt(' });
  for (const f of ['sin', 'cos', 'tan', 'log', 'ln']) if (has(f)) sci.push({ label: f, ins: f + '(' });
  if (has('pi')) sci.push({ label: 'π', ins: 'pi' });

  const btns = [];
  const add = (col, row, span, label, ins, action, kind) => btns.push({ col, row, span, label, ins, action, kind });
  let row = 0;
  sci.forEach((b, i) => { add(i % 4, row + Math.floor(i / 4), 1, b.label, b.ins, 'ins', 'sci'); });
  row += Math.ceil(sci.length / 4);

  add(0, row, 1, 'C', '', 'clear', 'ctl');
  add(1, row, 1, '←', '', 'back', 'ctl');
  if (has('porcentaje')) add(2, row, 1, '%', '%', 'ins', 'ctl');
  if (has('division')) add(3, row, 1, '÷', '/', 'ins', 'op');
  const rows = [['7', '8', '9', 'multiplicacion', '×', '*'], ['4', '5', '6', 'resta', '−', '-'], ['1', '2', '3', 'suma', '+', '+']];
  rows.forEach((r, i) => {
    r.slice(0, 3).forEach((d, c) => add(c, row + 1 + i, 1, d, d, 'ins', 'digit'));
    if (has(r[3])) add(3, row + 1 + i, 1, r[4], r[5], 'ins', 'op');
  });
  add(0, row + 4, 2, '0', '0', 'ins', 'digit');
  add(2, row + 4, 1, '.', '.', 'ins', 'digit');
  add(3, row + 4, 1, '=', '', 'eval', 'eq');
  return { cols: 4, rows: row + 5, buttons: btns };
}

// ───────── 3. Generación de código ─────────
// ASCII seguro tal cual; el resto como \uXXXX (C prohíbe \u para caracteres básicos). Evita inyección de código C.
const wide = (s) => 'L"' + [...s].map((ch) => {
  const cp = ch.codePointAt(0);
  if (ch === '"' || ch === '\\') return '\\' + ch;
  if (cp >= 0x20 && cp < 0x7f) return ch;
  return '\\u' + cp.toString(16).padStart(4, '0');
}).join('') + '"';
const rgb = (h) => `RGB(${parseInt(h.slice(1, 3), 16)}, ${parseInt(h.slice(3, 5), 16)}, ${parseInt(h.slice(5, 7), 16)})`;
const KIND = { digit: 'K_DIGIT', op: 'K_OP', eq: 'K_EQ', ctl: 'K_CTL', sci: 'K_SCI' };
const ACTION = { ins: 'A_INS', clear: 'A_CLEAR', back: 'A_BACK', eval: 'A_EVAL' };

function genConfigH(cfg, lay) {
  const has = (f) => (cfg.funciones.includes(f) ? 1 : 0);
  const L = ['/* config.h — generado a partir del XML de configuración */'];
  L.push(`#define APP_TITLE ${wide(cfg.titulo)}`);
  L.push(`#define WIN_W ${cfg.ancho}`, `#define WIN_H ${cfg.alto}`);
  L.push(`#define DECIMALS ${cfg.decimales}`, `#define GRID_COLS ${lay.cols}`, `#define GRID_ROWS ${lay.rows}`);
  L.push(`#define COL_FONDO ${rgb(cfg.colores.fondo)}`, `#define COL_PANTALLA ${rgb(cfg.colores.pantalla)}`, `#define COL_TEXTO ${rgb(cfg.colores.texto)}`);
  L.push(`#define COL_BOTONES ${rgb(cfg.colores.botones)}`, `#define COL_OPERADORES ${rgb(cfg.colores.operadores)}`, `#define COL_IGUAL ${rgb(cfg.colores.igual)}`);
  for (const f of FUNCIONES) L.push(`#define HAS_${f.toUpperCase()} ${has(f)}`);
  return L.join('\n') + '\n';
}

function genButtonsH(lay) {
  return lay.buttons.map((b) =>
    `    { ${b.col}, ${b.row}, ${b.span}, ${wide(b.label)}, "${b.ins}", ${ACTION[b.action]}, ${KIND[b.kind]} },`).join('\n') + '\n';
}

function genHtml(cfg, lay) {
  const lum = (h) => (parseInt(h.slice(1, 3), 16) * 299 + parseInt(h.slice(3, 5), 16) * 587 + parseInt(h.slice(5, 7), 16) * 114) / 1000;
  const on = (h) => (lum(h) > 140 ? '#141414' : '#fafafa');
  const c = cfg.colores;
  const vars = `--fondo:${c.fondo};--pantalla:${c.pantalla};--texto:${c.texto};--botones:${c.botones};--operadores:${c.operadores};--igual:${c.igual};` +
    `--t-botones:${on(c.botones)};--t-operadores:${on(c.operadores)};--t-igual:${on(c.igual)};`;
  const btns = lay.buttons.map(({ col, row, span, label, ins, action, kind }) => ({ col, row, span, label, ins, action, kind }));
  return TPL('app.html.tpl')
    .replace('@@TITLE@@', cfg.titulo.replace(/[<>&"]/g, ''))
    .replace('@@CSS_VARS@@', vars)
    .replace('@@WIDTH@@', String(cfg.ancho))
    .replace('@@COLS@@', String(lay.cols))
    .replace('@@BTN_H@@', String(Math.max(40, Math.min(64, Math.round((cfg.alto - 130) / lay.rows - 10)))))
    .replace('@@BUTTONS@@', JSON.stringify(btns));
}

// ───────── 4. Compilación real (mingw + emscripten) ─────────
let running = 0;
const queue = [];
function limited(fn) {
  return new Promise((resolve, reject) => {
    const go = () => { running++; fn().then(resolve, reject).finally(() => { running--; if (queue.length) queue.shift()(); }); };
    running < 2 ? go() : queue.push(go);
  });
}
const run = (cmd, args, cwd) => new Promise((resolve) => {
  execFile(cmd, args, { cwd, timeout: 180000, maxBuffer: 4e6 },
    (err, stdout, stderr) => resolve({ ok: !err, log: `$ ${cmd} ${args.join(' ')}\n${stderr || ''}${stdout || ''}${err && !stderr ? err.message : ''}`.trim() }));
});

const WIN_ARGS = ['-O2', '-s', '-static', '-mwindows', '-o', 'calc.exe', 'main_win.c', '-lgdi32', '-luser32', '-lm'];
const WASM_ARGS = ['-O2', 'main_wasm.c', '-o', 'calc.js', '--no-entry', '-sMODULARIZE=1', '-sEXPORT_NAME=CalcModule', '-sSINGLE_FILE=1',
  '-sEXPORTED_FUNCTIONS=_calc_run,_calc_out', '-sEXPORTED_RUNTIME_METHODS=ccall'];

async function buildCalc(xml) {
  const { errors, config } = readConfig(xml);
  if (errors.length) return { ok: false, errors };
  const layout = buildLayout(config);
  const id = crypto.randomBytes(6).toString('hex');
  const dir = path.join(BUILDS, id);
  fs.mkdirSync(dir, { recursive: true });

  const sources = {
    'config.h': genConfigH(config, layout),
    'buttons.h': genButtonsH(layout),
    'main_win.c': TPL('main_win.c'),
    'engine.h': TPL('engine.h'),
  };
  for (const [name, src] of Object.entries(sources)) fs.writeFileSync(path.join(dir, name), src);
  fs.writeFileSync(path.join(dir, 'main_wasm.c'), TPL('main_wasm.c'));
  fs.writeFileSync(path.join(dir, 'app.html'), genHtml(config, layout));

  const [win, wasm] = await Promise.all([
    limited(() => run('x86_64-w64-mingw32-gcc', WIN_ARGS, dir)),
    limited(() => run('emcc', WASM_ARGS, dir)),
  ]);
  return {
    ok: win.ok || wasm.ok,
    errors: [],
    id, config, layout,
    sources,
    exe: win.ok ? `/builds/${id}/calc.exe` : null,
    web: wasm.ok ? `/builds/${id}/app.html` : null,
    exeSize: win.ok ? fs.statSync(path.join(dir, 'calc.exe')).size : 0,
    log: { exe: win.log, wasm: wasm.log },
  };
}

module.exports = { buildCalc, readConfig, buildLayout, BUILDS, run, limited };
