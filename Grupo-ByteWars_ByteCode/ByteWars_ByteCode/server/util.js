'use strict';

// Dibuja un árbol como texto (└── / ├──). `label` y `kids` adaptan cualquier AST.
function treeText(root, label, kids) {
  const lines = [label(root)];
  const walk = (n, prefix) => {
    const ch = kids(n);
    ch.forEach((c, i) => {
      const last = i === ch.length - 1;
      lines.push(prefix + (last ? '└── ' : '├── ') + label(c));
      walk(c, prefix + (last ? '    ' : '│   '));
    });
  };
  walk(root, '');
  return lines.join('\n');
}

function lev(a, b) {
  const d = Array.from({ length: a.length + 1 }, (_, i) => [i]);
  for (let j = 1; j <= b.length; j++) d[0][j] = j;
  for (let i = 1; i <= a.length; i++)
    for (let j = 1; j <= b.length; j++)
      d[i][j] = Math.min(d[i - 1][j] + 1, d[i][j - 1] + 1, d[i - 1][j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1));
  return d[a.length][b.length];
}

// Palabra más parecida (distancia <= 2) para el "¿quiso decir...?"
function suggest(word, options) {
  let best = null, bd = 3;
  for (const o of options) {
    const dist = lev(word.toLowerCase(), o);
    if (dist < bd) { bd = dist; best = o; }
  }
  return best;
}

module.exports = { treeText, suggest };
