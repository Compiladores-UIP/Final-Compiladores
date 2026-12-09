'use strict';
// TEMA 4 — Mini compilador de expresiones aritméticas (+ - * / y paréntesis)
// fuente → tokens → AST → validación semántica → código intermedio (3 direcciones) → C → .exe

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { execFile } = require('child_process');
const { treeText } = require('./util');
const { BUILDS, run, limited } = require('./calc-builder');

function lex(src) {
  const tokens = [], errors = [];
  let i = 0, line = 1, col = 1;
  const NAMES = { '+': 'SUMA', '-': 'RESTA', '*': 'MULT', '/': 'DIV', '(': 'PAR_IZQ', ')': 'PAR_DER' };
  while (i < src.length) {
    const c = src[i];
    if (c === '\n') { line++; col = 1; i++; continue; }
    if (/\s/.test(c)) { i++; col++; continue; }
    const m = /^\d+(\.\d+)?/.exec(src.slice(i));
    if (m) { tokens.push({ tipo: 'NUMERO', valor: m[0], linea: line, col }); i += m[0].length; col += m[0].length; continue; }
    if (NAMES[c]) { tokens.push({ tipo: NAMES[c], valor: c, linea: line, col }); i++; col++; continue; }
    errors.push({ fase: 'lexico', mensaje: `Carácter no reconocido '${c}'`, linea: line, col });
    i++; col++;
  }
  tokens.push({ tipo: 'EOF', valor: '', linea: line, col });
  return { tokens, errors };
}

// expr := term (('+'|'-') term)* ; term := factor (('*'|'/') factor)* ; factor := NUM | '(' expr ')' | '-' factor
function parse(tokens, errors) {
  let p = 0;
  const cur = () => tokens[p];
  const err = (mensaje, t) => { errors.push({ fase: 'sintactico', mensaje, linea: t.linea, col: t.col }); };
  const desc = (t) => (t.tipo === 'EOF' ? 'el fin de la expresión' : `'${t.valor}'`);

  function factor() {
    const t = cur();
    if (t.tipo === 'NUMERO') { p++; return { tipo: 'Num', valor: t.valor }; }
    if (t.tipo === 'RESTA') { p++; const e = factor(); return e && { tipo: 'Neg', expr: e }; }
    if (t.tipo === 'PAR_IZQ') {
      p++;
      const e = expr();
      if (cur().tipo !== 'PAR_DER') { err(`Falta cerrar el paréntesis; se encontró ${desc(cur())}`, cur()); return null; }
      p++;
      return e;
    }
    err(`Se esperaba un número o '(' pero se encontró ${desc(t)}`, t);
    return null;
  }
  function binary(next, ops) {
    let left = next();
    while (left && ops.includes(cur().tipo)) {
      const op = cur(); p++;
      const right = next();
      if (!right) return null;
      left = { tipo: 'Bin', op: op.valor, left, right, linea: op.linea, col: op.col };
    }
    return left;
  }
  const term = () => binary(factor, ['MULT', 'DIV']);
  const expr = () => binary(term, ['SUMA', 'RESTA']);

  const ast = expr();
  if (ast && cur().tipo !== 'EOF') { err(`Sobra ${desc(cur())} al final de la expresión`, cur()); return null; }
  return ast;
}

// Semántica: evalúa constantes para detectar división entre cero antes de generar código
function check(node, errors) {
  if (node.tipo === 'Num') return Number(node.valor);
  if (node.tipo === 'Neg') return -check(node.expr, errors);
  const a = check(node.left, errors), b = check(node.right, errors);
  switch (node.op) {
    case '+': return a + b;
    case '-': return a - b;
    case '*': return a * b;
    default:
      if (b === 0) { errors.push({ fase: 'semantico', mensaje: 'División entre cero', linea: node.linea, col: node.col }); return NaN; }
      return a / b;
  }
}

function tac(ast) {
  const lines = []; let n = 0;
  const lit = (v) => (v.includes('.') ? v : v + '.0');
  const gen = (node) => {
    if (node.tipo === 'Num') return lit(node.valor);
    if (node.tipo === 'Neg') { const a = gen(node.expr); const t = `t${++n}`; lines.push({ t, rhs: `-${a}` }); return t; }
    const a = gen(node.left), b = gen(node.right), t = `t${++n}`;
    lines.push({ t, rhs: `${a} ${node.op} ${b}` });
    return t;
  };
  const res = gen(ast);
  if (!lines.length) lines.push({ t: 't1', rhs: res });
  return lines;
}

function genC(lines) {
  const last = lines[lines.length - 1].t;
  return [
    '#include <stdio.h>', '#include <stdlib.h>', '', 'int main(void) {',
    ...lines.map((l) => `    double ${l.t} = ${l.rhs};`),
    `    printf("Resultado: %g\\n", ${last});`,
    '#ifdef _WIN32', '    system("pause");', '#endif',
    '    return 0;', '}', '',
  ].join('\n');
}

const label = (n) => (n.tipo === 'Num' ? `Num(${n.valor})` : n.tipo === 'Neg' ? 'Neg(-)' : `Bin(${n.op})`);
const kids = (n) => (n.tipo === 'Bin' ? [n.left, n.right] : n.tipo === 'Neg' ? [n.expr] : []);

async function compileExpr(source) {
  source = String(source).slice(0, 500);
  const errors = [];
  const { tokens, errors: le } = lex(source);
  errors.push(...le);
  const ast = errors.length ? null : parse(tokens, errors);
  const out = { ok: false, tokens, errors, ast: null, astText: null, tac: null, c: null, output: null, exe: null };
  if (!ast || errors.length) return out;
  out.ast = ast;
  out.astText = treeText(ast, label, kids);
  const value = check(ast, errors);
  if (errors.length) return out;
  out.tac = tac(ast);
  out.c = genC(out.tac);
  out.valorEsperado = value;

  // Todo lo que llega a C son literales numéricos y operadores generados por nosotros (nunca texto del usuario).
  const id = crypto.randomBytes(6).toString('hex');
  const dir = path.join(BUILDS, id);
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, 'expr.c'), out.c);
  const [nat, win] = await Promise.all([
    limited(() => run('gcc', ['-O2', '-o', 'expr_linux', 'expr.c'], dir)),
    limited(() => run('x86_64-w64-mingw32-gcc', ['-O2', '-s', '-static', '-o', 'expr.exe', 'expr.c'], dir)),
  ]);
  out.log = nat.log + '\n' + win.log;
  if (nat.ok) {
    out.output = await new Promise((resolve) =>
      execFile(path.join(dir, 'expr_linux'), [], { timeout: 5000 }, (e, stdout) => resolve(stdout.trim() || (e ? e.message : ''))));
  }
  if (win.ok) out.exe = `/builds/${id}/expr.exe`;
  out.ok = nat.ok;
  return out;
}

module.exports = { compileExpr, lex, parse };
