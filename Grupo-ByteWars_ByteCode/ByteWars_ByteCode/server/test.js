'use strict';
const assert = require('assert');
const { compileConfig } = require('./config-compiler');
const { compileExpr } = require('./expr-compiler');
const { readConfig, buildLayout } = require('./calc-builder');

const ok = compileConfig('calculadora "A" { modo: cientifica\n funciones: [suma, sin] }');
assert(ok.ok && ok.xml.includes('<funcion nombre="sin"/>'));

assert.strictEqual(compileConfig('calculadora "A" { modo: basica\n funciones: [sin] }').faseFallida, 'semantico');
assert.strictEqual(compileConfig('calculadora "A" { modo: ?? }').faseFallida, 'lexico');
assert.strictEqual(compileConfig('calculadora "A" { modo basica }').faseFallida, 'sintactico');
assert(/¿Quiso decir 'cientifica'/.test(compileConfig('calculadora "A" { modo: cientifca }').errors[0].mensaje));

// el XML del Tema 11 es aceptado por el Tema 4
const rt = readConfig(ok.xml);
assert.deepStrictEqual(rt.errors, []);
assert.deepStrictEqual(rt.config.funciones, ['suma', 'sin']);
assert(buildLayout(rt.config).buttons.some((b) => b.label === 'sin'));
assert(readConfig('<calculadora nombre="x&quot;;"/>').errors.length, 'nombres con comillas se rechazan');

(async () => {
  const r = await compileExpr('10 + 5 * 2');
  assert.strictEqual(r.valorEsperado, 20);
  assert(/Resultado: 20/.test(r.output));
  assert((await compileExpr('1 / (2 - 2)')).errors[0].fase === 'semantico');
  assert((await compileExpr('1 +')).errors[0].fase === 'sintactico');
  console.log('Todas las pruebas pasaron');
})();
