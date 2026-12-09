const $ = (s, r = document) => r.querySelector(s);
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

function initTabs() {
  const tabs = [...document.querySelectorAll('.tabs button')];
  const show = (id) => {
    tabs.forEach((t) => t.setAttribute('aria-selected', String(t.dataset.tab === id)));
    document.querySelectorAll('.panel').forEach((p) => (p.hidden = p.id !== id));
  };
  tabs.forEach((t) => t.addEventListener('click', () => show(t.dataset.tab)));
  window.showTab = show;
  show(tabs[0].dataset.tab);
}

async function post(url, body) {
  const r = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  const data = await r.json();
  if (!r.ok) throw new Error(data.error || 'Error del servidor');
  return data;
}

function tokensTable(tokens) {
  const rows = tokens.filter((t) => t.tipo !== 'EOF').map((t, i) =>
    `<tr><td>${i + 1}</td><td><code>${esc(t.tipo)}</code></td><td>${esc(t.valor)}</td><td>${t.linea}:${t.col}</td></tr>`).join('');
  return `<div class="scroll"><table><thead><tr><th>#</th><th>Tipo de token</th><th>Lexema</th><th>Línea:col</th></tr></thead><tbody>${rows}</tbody></table></div>`;
}

function diagList(errors = [], warnings = [], okMsg = '') {
  const pos = (d) => (d.linea ? ` <small>(línea ${d.linea}${d.col ? ', col ' + d.col : ''})</small>` : '');
  const items = [
    ...errors.map((e) => `<li class="e"><b>Error ${esc(e.fase || '')}:</b> ${esc(e.mensaje ?? e)}${pos(e)}</li>`),
    ...warnings.map((w) => `<li class="w"><b>Aviso:</b> ${esc(w.mensaje)}${pos(w)}</li>`),
  ];
  if (!errors.length && okMsg) items.unshift(`<li class="o">${okMsg}</li>`);
  return items.length ? `<ul class="diag">${items.join('')}</ul>` : '';
}

function steps(list) { // [[nombre, 'ok'|'bad'|'']]
  return `<div class="steps">${list.map(([n, s]) => `<span class="step ${s}">${s === 'ok' ? '✓ ' : s === 'bad' ? '✗ ' : ''}${n}</span>`).join('')}</div>`;
}

function download(name, text) {
  const a = document.createElement('a');
  a.href = URL.createObjectURL(new Blob([text], { type: 'text/plain' }));
  a.download = name; a.click(); URL.revokeObjectURL(a.href);
}

function calcPreview(cfg) {
  const c = cfg.colores, lum = (h) => (parseInt(h.slice(1, 3), 16) * 299 + parseInt(h.slice(3, 5), 16) * 587 + parseInt(h.slice(5, 7), 16) * 114) / 1000;
  const on = (h) => (lum(h) > 140 ? '#141414' : '#fafafa');
  const sci = cfg.modo === 'cientifica' ? ['(', ')', 'x^y', '√'] : [];
  const keys = [...sci.map((k) => [k, c.botones]), ['C', c.botones], ['←', c.botones], ['%', c.botones], ['÷', c.operadores],
    ...'789'.split('').flatMap((d, i) => [[d, c.botones]]), ['×', c.operadores], ...'456'.split('').map((d) => [d, c.botones]), ['−', c.operadores],
    ...'123'.split('').map((d) => [d, c.botones]), ['+', c.operadores], ['0', c.botones], ['.', c.botones], ['', c.botones], ['=', c.igual]];
  const cells = keys.slice(0, 24).map(([k, bg]) => `<b style="background:${bg};color:${on(bg)}">${esc(k)}</b>`).join('');
  return `<div class="mini" style="background:${c.fondo}"><div class="d" style="background:${c.pantalla};color:${c.texto}">0</div><div class="g">${cells}</div></div>`;
}
