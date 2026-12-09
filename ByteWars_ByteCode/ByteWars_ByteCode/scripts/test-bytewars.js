'use strict';
// Pruebas de integración: compila y ejecuta los ejemplos con el CLI nativo.
const assert = require('assert');
const fs = require('fs');
const path = require('path');
const { execFileSync, spawnSync } = require('child_process');

const root = path.join(__dirname, '..');
const cli = path.join(root, 'bytewars', 'build', 'bytewars_cli');
const examples = path.join(root, 'bytewars', 'examples');

if (!fs.existsSync(cli)) {
  console.error('Falta bytewars/build/bytewars_cli. Ejecuta make -C bytewars cli');
  process.exit(1);
}

const names = ['basico', 'cazador', 'defensivo', 'patrulla'];
for (const name of names) {
  const file = path.join(examples, name + '.bwl');
  const out = execFileSync(cli, ['--json', file], { encoding: 'utf8' });
  const data = JSON.parse(out);
  assert.strictEqual(data.ok, 1, `${name}.bwl debe compilar`);
  assert(Array.isArray(data.code) && data.code.length > 0, `${name}.bwl debe generar bytecode`);
  assert(Array.isArray(data.vars) && data.vars.length >= 6, `${name}.bwl debe tener variables reservadas`);
}

// El ejemplo con errores debe fallar en la fase sintáctica.
const bad = spawnSync(cli, [path.join(examples, 'errores.bwl')], { encoding: 'utf8' });
assert.strictEqual(bad.status, 1, 'errores.bwl debe fallar');
assert(/sintactico/i.test(bad.stderr), 'errores.bwl debe reportar un error sintáctico');

// Una simulación real debe producir un frame con VM y juego.
const out = execFileSync(cli, ['--ticks', '120', '--quiet', '--frame', path.join(examples, 'basico.bwl')], { encoding: 'utf8' });
const line = out.trim().split('\n').pop();
const frame = JSON.parse(line);
assert(frame.vm && typeof frame.vm.pc === 'number', 'el frame debe incluir la VM');
assert(frame.game && typeof frame.game.health === 'number', 'el frame debe incluir el juego');
assert(frame.game.width === 480 && frame.game.height === 640, 'el área debe ser 480x640');

console.log('Pruebas de integración de BYTE WARS: OK');
