# Resultados

## Resumen

BYTE WARS permite escribir un programa BWL, compilarlo a bytecode, inspeccionar la ejecución de la VM y controlar una nave en un juego 2D. Todo el núcleo está en C y se ejecuta en el navegador mediante WebAssembly.

## Evidencias visuales

| Captura | Archivo |
|---|---|
| Tablero completo (código, bytecode, VM y juego) | `public/img/bytewars-tablero.png` |
| Panel de la VM con variables en vivo | `public/img/bytewars-vm.png` |
| Juego 2D con nave, enemigos y HUD | `public/img/bytewars-juego.png` |
| Diagnóstico de un error sintáctico | `public/img/bytewars-errores.png` |
| Pantalla de victoria | `public/img/bytewars-victoria.png` |
| Vista móvil a 390 px | `public/img/bytewars-mobile.png` |
| Juego a pantalla completa en móvil | `public/img/bytewars-mobile-focus.png` |
| Tablero en modo claro | `public/img/bytewars-light.png` |
| Juego a pantalla completa en modo claro | `public/img/bytewars-light-mobile.png` |
| Cuenta regresiva 3 · 2 · 1 | `public/img/bytewars-countdown.png` |

## Pruebas

Salida de `make -C bytewars test`:

```text
== Pruebas de BYTE WARS ==
lexer
parser
errores por fase
codegen
vm aritmética
vm if/else
vm repeat/while
vm error de ejecución
vm wait
vm acciones y builtins
vm límite por tick
juego límites
juego disparo/escudo
juego determinista
programa de ejemplo
json

Todas las pruebas pasaron.
```

Pruebas de integración (`npm test`):

- Los cuatro ejemplos (`basico`, `cazador`, `defensivo`, `patrulla`) compilan y generan bytecode.
- El ejemplo `errores.bwl` falla en la fase sintáctica con código de salida 1.
- Una simulación de 120 ticks produce un frame JSON con VM y juego.
- El área del juego es 480 × 640.

## Métricas

| Métrica | Resultado |
|---|---|
| Compilación del ejemplo (21 instrucciones) | ≈ 0.2 ms |
| Serialización de un frame | ≈ 0.03 ms |
| `bytewars.wasm` | 87 KB |
| `bytewars.js` | 19 KB |
| `bytewars_cli` | 69 KB |
| `bytewars.exe` | 98 KB |
| Pruebas unitarias | 16 grupos, todos pasando |
| Errores de consola en la página | 0 |

## Verificación con Playwright

Se probó la aplicación con Playwright MCP en Chromium, usando clics y evaluación real del DOM:

- Navegación portada → BYTE WARS → documentación.
- `Compilar y ejecutar`: ticks, PC, variables, puntuación y píxeles del canvas.
- `Pausa`: overlay, texto «Reanudar» y detención de la simulación.
- `Paso a paso`: avance del PC y actualización de la VM.
- `Reiniciar`: PC 0000 y ticks 0.
- Ejemplo con errores: fase sintáctica, línea 8 y mensaje con el fin del archivo.
- Error de ejecución: overlay «ERROR DE EJECUCIÓN» por división entre cero.
- Bucle infinito: presupuesto por tick, aviso visible y página responsiva.
- Victoria con el ejemplo «Cazador» a 2×: overlay «VICTORIA», 240 puntos y salud 73.
- Portada y documentación sin enlaces a los Temas 11 y 4.
- Descargas `bytewars.exe`, `bytewars_cli` y `bytewars.wasm` con HTTP 200.
- Móvil a 390 px sin overflow horizontal.
- Juego a pantalla completa en PC y móvil, con HUD, PC/ticks, controles y cuenta regresiva 3 · 2 · 1.
- Cambio de tema claro/oscuro, persistencia en localStorage y detección de la preferencia del sistema.

## Qué funciona

- Lexer, parser, semántica y codegen con errores por fase.
- Bytecode visible y desensamblador.
- VM con PC, pila, variables, bucles y WAIT.
- Modo tiempo real y paso a paso.
- Juego con salud, escudo, puntuación, oleadas y victoria/derrota.
- Protección contra bucles infinitos.
- Juego a pantalla completa en PC y móvil: al ejecutar, el juego se abre sin scroll, con cuenta regresiva 3 · 2 · 1; botón flotante para volver.
- Tema claro/oscuro con botón sol/luna, detección de `prefers-color-scheme` y persistencia.
- Descarga de `bytewars.exe` y `bytewars_cli`.
- Portal responsive y accesible por teclado.

## Limitaciones

- Un nivel de tres oleadas; el selector 1–3 ajusta dificultad, no mapas.
- Sin sonido ni multijugador.
- `bytewars.exe` es un runner de consola, no una ventana gráfica; al abrirlo sin argumentos ejecuta una demo incluida.
- La VM es didáctica, no un emulador de hardware.

## Conclusión

El objetivo del Tema 6 se cumple: el juego está controlado por un compilador y una VM reales, no por lógica decorativa. El código fuente, el bytecode, la pila y las variables son visibles y verificables en todo momento.
