'use strict';

const ENT = { '&lt;': '<', '&gt;': '>', '&amp;': '&', '&quot;': '"', '&apos;': "'" };
const decode = (s) => s.replace(/&(lt|gt|amp|quot|apos);/g, (m) => ENT[m]);

// Parser XML mínimo (elementos, atributos, texto, comentarios). Suficiente para nuestro esquema.
function parseXml(src) {
  const re = /<!--[\s\S]*?-->|<\?[\s\S]*?\?>|<\/([A-Za-z_][\w.-]*)\s*>|<([A-Za-z_][\w.-]*)((?:\s+[A-Za-z_][\w.:-]*\s*=\s*(?:"[^"]*"|'[^']*'))*)\s*(\/?)>|([^<]+)/g;
  const stack = [];
  let root = null, last = 0, m;
  const lineOf = (idx) => src.slice(0, idx).split('\n').length;

  while ((m = re.exec(src)) !== null) {
    if (m.index !== last) throw new Error(`XML mal formado cerca de la línea ${lineOf(last)}`);
    last = re.lastIndex;
    const [, close, open, attrsRaw, selfClose, text] = m;
    if (close) {
      const top = stack.pop();
      if (!top || top.name !== close) throw new Error(`Etiqueta de cierre </${close}> inesperada (línea ${lineOf(m.index)})`);
    } else if (open) {
      const attrs = {};
      for (const a of attrsRaw.matchAll(/([A-Za-z_][\w.:-]*)\s*=\s*(?:"([^"]*)"|'([^']*)')/g))
        attrs[a[1]] = decode(a[2] ?? a[3]);
      const node = { name: open, attrs, children: [], text: '' };
      if (stack.length) stack[stack.length - 1].children.push(node);
      else if (root) throw new Error('El XML solo puede tener un elemento raíz');
      else root = node;
      if (!selfClose) stack.push(node);
    } else if (text !== undefined && stack.length) {
      stack[stack.length - 1].text += decode(text);
    } else if (text !== undefined && text.trim()) {
      throw new Error('Texto fuera del elemento raíz');
    }
  }
  if (last !== src.length) throw new Error(`XML mal formado cerca de la línea ${lineOf(last)}`);
  if (stack.length) throw new Error(`Falta cerrar la etiqueta <${stack[stack.length - 1].name}>`);
  if (!root) throw new Error('El XML está vacío');
  return root;
}

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

module.exports = { parseXml, esc };
