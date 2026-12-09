'use strict';
// Construye el WASM y los binarios nativos si aún no existen.
// Si no hay emcc, avisa pero deja arrancar el servidor para mostrar la página.
const fs = require('fs');
const path = require('path');
const { spawnSync } = require('child_process');

const root = path.join(__dirname, '..');
const wasm = path.join(root, 'public', 'wasm', 'bytewars.js');

if (fs.existsSync(wasm)) process.exit(0);

const script = path.join(__dirname, 'build-bytewars.sh');
console.log('BYTE WARS: faltan los artefactos; ejecutando scripts/build-bytewars.sh…');
const r = spawnSync('bash', [script], { stdio: 'inherit' });
if (r.error || r.status !== 0) {
  console.warn('Aviso: no se pudo construir el núcleo de BYTE WARS.');
  console.warn('La página seguirá disponible, pero mostrará un aviso hasta que ejecutes:');
  console.warn('  npm run build:bytewars');
}
process.exit(0);
