'use strict';
// TEMA 11 — Compilador de lenguaje de configuración
// texto (.calc) → análisis léxico → sintáctico → semántico → XML / JSON

const { treeText, suggest } = require('./util');
const { esc } = require('./xml');

// ───────── Definición del lenguaje (compartida con el Tema 4) ─────────
const BASICAS = ['suma', 'resta', 'multiplicacion', 'division', 'porcentaje'];
const CIENTIFICAS = ['potencia', 'raiz', 'sin', 'cos', 'tan', 'log', 'ln', 'pi'];
const FUNCIONES = [...BASICAS, ...CIENTIFICAS];
const MODOS = ['basica', 'cientifica'];
const TEMAS = ['claro', 'oscuro'];
const COLORES = ['fondo', 'pantalla', 'texto', 'botones', 'operadores', 'igual'];
const NAME_RE = /^[A-Za-z0-9À-ſ _.-]{1,40}$/;

const TEMA_DEFAULTS = {
  claro: { fondo: '#f3f3f3', pantalla: '#ffffff', texto: '#1b1b1b', botones: '#e1e1e1', operadores: '#cfd8e8', igual: '#2563eb' },
  oscuro: { fondo: '#1e1e1e', pantalla: '#111111', texto: '#f5f5f5', botones: '#3a3a3a', operadores: '#ff8800', igual: '#16a34a' },
};

const PROPS = {
  titulo: { type: 'string' },
  modo: { type: 'ident', values: MODOS },
  tema: { type: 'ident', values: TEMAS },
  funciones: { type: 'list', values: FUNCIONES },
  decimales: { type: 'number', min: 0, max: 10 },
  ancho: { type: 'number', min: 280, max: 800 },
  alto: { type: 'number', min: 360, max: 900 },
  ...Object.fromEntries(COLORES.map((c) => ['color_' + c, { type: 'color' }])),
};
const TIPO_NODO = { string: 'Cadena', ident: 'Identificador', number: 'Numero', color: 'Color', list: 'Lista' };
const TIPO_DESC = { string: 'un texto entre comillas', ident: 'una palabra', number: 'un número', color: 'un color (#rrggbb)', list: 'una lista [a, b, c]' };

// ───────── 1. Análisis léxico ─────────
function lex(src) {
  const tokens = [], errors = [];
  let i = 0, line = 1, col = 1;
  const adv = (n = 1) => {
    for (let k = 0; k < n; k++) {
      if (src[i] === '\n') { line++; col = 1; } else col++;
      i++;
    }
  };
  const push = (tipo, valor, l, c) => tokens.push({ tipo, valor, linea: l, col: c });
  const SIMPLE = { '{': 'LLAVE_IZQ', '}': 'LLAVE_DER', '[': 'CORCHETE_IZQ', ']': 'CORCHETE_DER', ':': 'DOS_PUNTOS', ',': 'COMA' };

  while (i < src.length) {
    const c = src[i];
    if (/\s/.test(c)) { adv(); continue; }
    if (c === '/' && src[i + 1] === '/') { while (i < src.length && src[i] !== '\n') adv(); continue; }
    const l = line, cl = col, rest = src.slice(i);
    let m;
    if (SIMPLE[c]) { push(SIMPLE[c], c, l, cl); adv(); }
    else if (c === '#') {
      m = /^#(?:[0-9a-fA-F]{6}|[0-9a-fA-F]{3})(?![0-9A-Za-z])/.exec(rest);
      if (m) { push('COLOR', m[0].toLowerCase(), l, cl); adv(m[0].length); }
      else { errors.push({ fase: 'lexico', mensaje: "Color inválido: use #rrggbb o #rgb", linea: l, col: cl }); adv(); }
    }
    else if (c === '"') {
      m = /^"([^"\n]*)"/.exec(rest);
      if (m) { push('CADENA', m[1], l, cl); adv(m[0].length); }
      else { errors.push({ fase: 'lexico', mensaje: 'Cadena sin cerrar (falta la comilla ")', linea: l, col: cl }); while (i < src.length && src[i] !== '\n') adv(); }
    }
    else if ((m = /^\d+/.exec(rest))) { push('NUMERO', m[0], l, cl); adv(m[0].length); }
    else if ((m = /^[A-Za-z_À-ſ][A-Za-z0-9_À-ſ]*/.exec(rest))) {
      push(m[0] === 'calculadora' ? 'PALABRA_CLAVE' : 'IDENTIFICADOR', m[0], l, cl);
      adv(m[0].length);
    }
    else { errors.push({ fase: 'lexico', mensaje: `Carácter no reconocido '${c}'`, linea: l, col: cl }); adv(); }
  }
  push('EOF', '', line, col);
  return { tokens, errors };
}

// ───────── 2. Análisis sintáctico (descenso recursivo) ─────────
// programa   := 'calculadora' CADENA '{' propiedad* '}'
// propiedad  := IDENT ':' valor
// valor      := IDENT | NUMERO | COLOR | CADENA | '[' IDENT (',' IDENT)* ']'
function parse(tokens, errors) {
  let p = 0;
  const cur = () => tokens[p];
  const advance = () => { if (cur().tipo !== 'EOF') p++; };
  const describe = (t) => (t.tipo === 'EOF' ? 'el fin del archivo' : `'${t.valor}'`);
  const err = (mensaje, t) => errors.push({ fase: 'sintactico', mensaje, linea: t.linea, col: t.col });
  const expect = (tipo, desc) => {
    const t = cur();
    if (t.tipo === tipo) { advance(); return t; }
    err(`Se esperaba ${desc} pero se encontró ${describe(t)}`, t);
    return null;
  };

  function valor() {
    const t = cur();
    switch (t.tipo) {
      case 'IDENTIFICADOR': advance(); return { tipo: 'Identificador', valor: t.valor, linea: t.linea, col: t.col };
      case 'NUMERO': advance(); return { tipo: 'Numero', valor: Number(t.valor), linea: t.linea, col: t.col };
      case 'COLOR': advance(); return { tipo: 'Color', valor: t.valor, linea: t.linea, col: t.col };
      case 'CADENA': advance(); return { tipo: 'Cadena', valor: t.valor, linea: t.linea, col: t.col };
      case 'CORCHETE_IZQ': {
        advance();
        const items = [];
        if (cur().tipo !== 'CORCHETE_DER') {
          for (;;) {
            const it = cur();
            if (it.tipo !== 'IDENTIFICADOR') { err(`Se esperaba un nombre de función pero se encontró ${describe(it)}`, it); return null; }
            advance();
            items.push({ tipo: 'Identificador', valor: it.valor, linea: it.linea, col: it.col });
            if (cur().tipo === 'COMA') advance(); else break;
          }
        }
        if (!expect('CORCHETE_DER', "']'")) return null;
        return { tipo: 'Lista', items, linea: t.linea, col: t.col };
      }
      default:
        err(`Se esperaba un valor pero se encontró ${describe(t)}`, t);
        return null;
    }
  }

  function propiedad() {
    const k = cur();
    if (k.tipo !== 'IDENTIFICADOR') { err(`Se esperaba el nombre de una propiedad pero se encontró ${describe(k)}`, k); return null; }
    advance();
    if (!expect('DOS_PUNTOS', `':' después de '${k.valor}'`)) return null;
    const v = valor();
    return v ? { tipo: 'Propiedad', clave: k.valor, valor: v, linea: k.linea, col: k.col } : null;
  }

  const ast = { tipo: 'Calculadora', nombre: null, propiedades: [] };
  const kw = cur();
  if (kw.tipo === 'PALABRA_CLAVE') advance(); else err("El archivo debe iniciar con la palabra 'calculadora'", kw);
  const nombre = cur();
  if (nombre.tipo === 'CADENA') { ast.nombre = nombre.valor; ast.nombreTok = nombre; advance(); }
  else err('Se esperaba el nombre de la calculadora entre comillas, ej: calculadora "MiCalc"', nombre);
  expect('LLAVE_IZQ', "'{'");

  while (cur().tipo !== 'LLAVE_DER' && cur().tipo !== 'EOF') {
    const start = p;
    const prop = propiedad();
    if (prop) { ast.propiedades.push(prop); continue; }
    // modo pánico: avanzar hasta la próxima propiedad
    if (p === start) advance();
    while (!(cur().tipo === 'EOF' || cur().tipo === 'LLAVE_DER' ||
      (cur().tipo === 'IDENTIFICADOR' && tokens[p + 1] && tokens[p + 1].tipo === 'DOS_PUNTOS'))) advance();
  }
  expect('LLAVE_DER', "'}' al final de la calculadora");
  if (cur().tipo !== 'EOF') err('Hay contenido después de la llave de cierre', cur());
  return ast;
}

// ───────── 3. Análisis semántico ─────────
const lum = (hex) => {
  const h = hex.length === 4 ? '#' + [...hex.slice(1)].map((x) => x + x).join('') : hex;
  const ch = [1, 3, 5].map((k) => parseInt(h.slice(k, k + 2), 16) / 255)
    .map((v) => (v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * ch[0] + 0.7152 * ch[1] + 0.0722 * ch[2];
};
const contrast = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m); return (x + 0.05) / (y + 0.05); };
const expandHex = (h) => (h.length === 4 ? '#' + [...h.slice(1)].map((x) => x + x).join('') : h);

function analyze(ast, errors, warnings) {
  const sem = (mensaje, n) => errors.push({ fase: 'semantico', mensaje, linea: n.linea, col: n.col });
  const warn = (mensaje, n) => warnings.push({ fase: 'semantico', mensaje, linea: n && n.linea, col: n && n.col });
  const vals = {}, nodes = {};

  if (ast.nombre !== null && !NAME_RE.test(ast.nombre))
    sem('El nombre debe tener de 1 a 40 caracteres: letras, números, espacio, punto, guion o guion bajo', ast.nombreTok);

  for (const prop of ast.propiedades) {
    const def = PROPS[prop.clave];
    if (!def) {
      const s = suggest(prop.clave, Object.keys(PROPS));
      sem(`Propiedad desconocida '${prop.clave}'${s ? `. ¿Quiso decir '${s}'?` : ''}`, prop);
      continue;
    }
    if (prop.clave in vals) { sem(`La propiedad '${prop.clave}' está duplicada`, prop); continue; }
    const v = prop.valor;
    if (v.tipo !== TIPO_NODO[def.type]) { sem(`'${prop.clave}' espera ${TIPO_DESC[def.type]}`, v); continue; }
    nodes[prop.clave] = prop;

    if (def.type === 'ident') {
      if (!def.values.includes(v.valor)) {
        const s = suggest(v.valor, def.values);
        sem(`Valor '${v.valor}' no válido para '${prop.clave}'. Opciones: ${def.values.join(' | ')}${s ? `. ¿Quiso decir '${s}'?` : ''}`, v);
        continue;
      }
      vals[prop.clave] = v.valor;
    } else if (def.type === 'number') {
      if (v.valor < def.min || v.valor > def.max) { sem(`'${prop.clave}' debe estar entre ${def.min} y ${def.max}`, v); continue; }
      vals[prop.clave] = v.valor;
    } else if (def.type === 'string') {
      if (!NAME_RE.test(v.valor)) { sem(`'${prop.clave}' debe tener de 1 a 40 caracteres: letras, números, espacio, punto, guion o guion bajo`, v); continue; }
      vals[prop.clave] = v.valor;
    } else if (def.type === 'color') {
      vals[prop.clave] = expandHex(v.valor);
    } else if (def.type === 'list') {
      if (!v.items.length) { sem(`La lista '${prop.clave}' no puede estar vacía`, v); continue; }
      const out = [];
      for (const it of v.items) {
        if (!def.values.includes(it.valor)) {
          const s = suggest(it.valor, def.values);
          sem(`Función desconocida '${it.valor}'${s ? `. ¿Quiso decir '${s}'?` : `. Disponibles: ${def.values.join(', ')}`}`, it);
        } else if (out.includes(it.valor)) warn(`La función '${it.valor}' está repetida`, it);
        else out.push(it.valor);
      }
      vals[prop.clave] = out;
    }
  }

  const modo = vals.modo || 'basica';
  const tema = vals.tema || 'claro';
  if (!vals.modo && !errors.some((e) => e.mensaje.includes("'modo'"))) warn("No se indicó 'modo'; se usará 'basica'");
  let funciones = vals.funciones;
  if (!funciones) {
    funciones = ['suma', 'resta', 'multiplicacion', 'division'];
    if (!('funciones' in nodes)) warn("No se indicó 'funciones'; se usarán las 4 operaciones básicas");
  }
  if (modo === 'basica' && nodes.funciones)
    for (const f of funciones)
      if (CIENTIFICAS.includes(f)) sem(`La función '${f}' requiere modo cientifica, pero el modo es 'basica'`, nodes.funciones.valor);
  if (modo === 'cientifica' && !funciones.some((f) => CIENTIFICAS.includes(f)) && nodes.funciones)
    warn("El modo es 'cientifica' pero no hay funciones científicas en la lista", nodes.funciones.valor);

  const colores = { ...TEMA_DEFAULTS[tema] };
  for (const c of COLORES) if (vals['color_' + c]) colores[c] = vals['color_' + c];
  if (contrast(colores.texto, colores.pantalla) < 3)
    warn(`Poco contraste entre color_texto (${colores.texto}) y color_pantalla (${colores.pantalla}); la pantalla será difícil de leer`, nodes.color_texto || nodes.color_pantalla);

  return {
    nombre: ast.nombre,
    titulo: vals.titulo || ast.nombre,
    modo, tema,
    ancho: vals.ancho || 360,
    alto: vals.alto || (modo === 'cientifica' ? 640 : 520),
    decimales: vals.decimales ?? 2,
    colores,
    funciones,
  };
}

// ───────── 4. Generación de código (XML / JSON) ─────────
function toXml(cfg) {
  const L = [];
  L.push('<?xml version="1.0" encoding="UTF-8"?>');
  L.push(`<calculadora nombre="${esc(cfg.nombre)}" version="1.0">`);
  L.push(`  <titulo>${esc(cfg.titulo)}</titulo>`);
  L.push(`  <modo>${cfg.modo}</modo>`);
  L.push(`  <ventana ancho="${cfg.ancho}" alto="${cfg.alto}"/>`);
  L.push(`  <tema nombre="${cfg.tema}">`);
  for (const c of COLORES) L.push(`    <color elemento="${c}" valor="${cfg.colores[c]}"/>`);
  L.push('  </tema>');
  L.push(`  <precision decimales="${cfg.decimales}"/>`);
  L.push('  <funciones>');
  for (const f of cfg.funciones) L.push(`    <funcion nombre="${f}"/>`);
  L.push('  </funciones>');
  L.push('</calculadora>');
  return L.join('\n') + '\n';
}

const astLabel = (n) => {
  switch (n.tipo) {
    case 'Calculadora': return `Calculadora "${n.nombre ?? '?'}"`;
    case 'Propiedad': return `Propiedad ${n.clave}`;
    case 'Lista': return 'Lista';
    default: return `${n.tipo}(${n.valor})`;
  }
};
const astKids = (n) => (n.tipo === 'Calculadora' ? n.propiedades : n.tipo === 'Propiedad' ? [n.valor] : n.tipo === 'Lista' ? n.items : []);

function compileConfig(source) {
  const errors = [], warnings = [];
  const { tokens, errors: lexErrors } = lex(String(source));
  errors.push(...lexErrors);
  const ast = parse(tokens, errors);
  let config = null;
  if (!errors.length) config = analyze(ast, errors, warnings);
  const ok = errors.length === 0;
  const fase = ok ? null : errors[0].fase;
  const clean = (n) => { const { nombreTok, ...rest } = n; return rest; };
  return {
    ok,
    faseFallida: fase,
    tokens,
    ast: clean(ast),
    astText: treeText(ast, astLabel, astKids),
    errors, warnings,
    config: ok ? config : null,
    xml: ok ? toXml(config) : null,
    json: ok ? JSON.stringify(config, null, 2) + '\n' : null,
  };
}

module.exports = { compileConfig, lex, parse, analyze, toXml, FUNCIONES, BASICAS, CIENTIFICAS, MODOS, TEMAS, COLORES, NAME_RE, TEMA_DEFAULTS };
