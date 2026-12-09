<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>@@TITLE@@</title>
<style>
:root { @@CSS_VARS@@ }
* { box-sizing: border-box; }
body { margin: 0; min-height: 100vh; display: grid; place-items: center; background: var(--fondo); font-family: "Segoe UI", system-ui, sans-serif; color: var(--texto); }
.calc { width: min(100vw, @@WIDTH@@px); padding: 10px; }
.disp { background: var(--pantalla); border-radius: 14px; height: 100px; padding: 8px 14px; text-align: right; display: flex; flex-direction: column; justify-content: space-between; overflow: hidden; }
.disp .expr { font-size: 18px; min-height: 24px; opacity: .8; white-space: nowrap; overflow: hidden; display: flex; justify-content: flex-end; }
.disp .res { font-size: 42px; font-weight: 600; white-space: nowrap; overflow: hidden; display: flex; justify-content: flex-end; }
.disp .res.err { font-size: 22px; color: #dc3c3c; }
.grid { display: grid; grid-template-columns: repeat(@@COLS@@, 1fr); gap: 10px; margin-top: 10px; }
button { height: @@BTN_H@@px; border: 0; border-radius: 12px; font: 600 22px "Segoe UI", system-ui, sans-serif; cursor: pointer; transition: filter .1s, transform .05s; }
button:hover { filter: brightness(1.12); }
button:active { transform: scale(.97); }
button.digit, button.ctl, button.sci { background: var(--botones); color: var(--t-botones); }
button.op { background: var(--operadores); color: var(--t-operadores); }
button.eq { background: var(--igual); color: var(--t-igual); }
</style>
</head>
<body>
<div class="calc">
  <div class="disp"><div class="expr" id="expr"></div><div class="res" id="res">0</div></div>
  <div class="grid" id="grid"></div>
</div>
<script src="calc.js"></script>
<script>
const BTNS = @@BUTTONS@@;
const grid = document.getElementById('grid'), exprEl = document.getElementById('expr'), resEl = document.getElementById('res');
let expr = '', result = '', justEval = false, resErr = false, calc = null;
const show = (s) => s.replace(/\*/g, '×').replace(/\//g, '÷');

function render() {
  exprEl.textContent = justEval ? show(expr) : '';
  resEl.textContent = result || show(expr) || '0';
  resEl.className = 'res' + (resErr ? ' err' : '');
}
function clearAll() { expr = ''; result = ''; justEval = false; resErr = false; }
function insert(s) {
  if (justEval) {
    const startsNew = /^[0-9.a-z(]/.test(s);
    expr = (startsNew || resErr) ? '' : result;
    result = ''; justEval = false; resErr = false;
  }
  if (expr.length + s.length < 255) expr += s;
}
function doEval() {
  if (!expr || !calc) return;
  resErr = calc.ccall('calc_run', 'number', ['string'], [expr]) !== 0;
  result = calc.ccall('calc_out', 'string', [], []);
  justEval = true;
}
function act(b) {
  if (b.action === 'clear') clearAll();
  else if (b.action === 'back') { if (justEval) clearAll(); else expr = expr.slice(0, -1); }
  else if (b.action === 'eval') doEval();
  else insert(b.ins);
  render();
}

for (const b of BTNS) {
  const el = document.createElement('button');
  el.className = b.kind; el.textContent = b.label;
  el.style.gridColumn = (b.col + 1) + ' / span ' + b.span;
  el.style.gridRow = String(b.row + 1);
  el.onclick = () => act(b);
  grid.appendChild(el);
}
document.addEventListener('keydown', (e) => {
  if (/^[0-9.+\-*\/()^%]$/.test(e.key)) insert(e.key);
  else if (e.key === 'Enter' || e.key === '=') doEval();
  else if (e.key === 'Backspace') act({ action: 'back' });
  else if (e.key === 'Escape' || e.key === 'c' || e.key === 'C') clearAll();
  else return;
  e.preventDefault(); render();
});
CalcModule().then((m) => { calc = m; });
render();
</script>
</body>
</html>
