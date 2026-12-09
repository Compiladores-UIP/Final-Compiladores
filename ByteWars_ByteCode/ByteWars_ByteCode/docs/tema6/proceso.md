# Proceso de trabajo

## Fases

| Fase | Fecha | Actividad | Resultado | Evidencia |
|---|---|---|---|---|
| 0 | 2026-10-20 | Análisis del portal existente, copia de seguridad y commit inicial | Línea base protegida; Temas 11 y 4 conservados | `legacy/`, commit inicial |
| 1 | 2026-10-20 | Especificación de BWL, lexer y parser | Tokens, AST y errores con línea/columna | `bytewars/src/lexer.c`, `parser.c`, pruebas |
| 2 | 2026-10-20 | Análisis semántico, símbolos y codegen | Bytecode y desensamblador | `sema.c`, `codegen.c`, pruebas golden |
| 3 | 2026-10-20 | VM, juego determinista y CLI | Ejecución, bucles, WAIT, colisiones y oleadas | `vm.c`, `game.c`, `cli.c`, pruebas |
| 4 | 2026-10-20 | Puente WASM con Emscripten | `bytewars.wasm` de 87 KB | `public/wasm/`, `wasm_api.c` |
| 5 | 2026-10-20 | Interfaz web | Tablero de cuatro paneles y análisis | `public/tema6.html`, `public/js/` |
| 6 | 2026-10-20 | Documentación y capturas | Documentación, README y entregables | `public/documentacion.html`, `docs/tema6/` |
| 7 | 2026-10-20 | QA final, responsive, accesibilidad y Docker | Verificación final | Chromium headless, móvil 390 px, Docker build y contenedor |

## Decisiones

- **C99 para todo el núcleo:** compilador, VM y juego comparten el mismo código en WASM y nativo.
- **Ejecución en el cliente:** el servidor no ejecuta código del usuario; el WASM es el sandbox.
- **VM de pila:** fácil de explicar, visualizar y probar.
- **Arenas estáticas y límites:** comportamiento predecible y sin fugas.
- **PRNG xorshift32 con semilla fija:** pruebas y partidas reproducibles.
- **Interfaz desacoplada:** la UI consume JSON; no conoce detalles internos de C.
- **Un nivel de tres oleadas:** alcance del MVP; el selector de nivel ajusta la dificultad.
- **Juego a pantalla completa (PC y móvil):** al ejecutar, el panel del juego se fija sobre la página con HUD y controles y una cuenta regresiva 3 · 2 · 1; evita el scroll entre el editor y el panel 4.
- **Tema claro/oscuro:** variables CSS, detección de la preferencia del sistema, botón sol/luna y persistencia en `localStorage`. El canvas del juego queda oscuro para conservar el contraste del espacio.

## Dificultades y soluciones

| Dificultad | Solución |
|---|---|
| Constantes decimales en un operando entero | Campo `double num` en `BwInstr` para `PUSH` |
| Bucles infinitos que congelan la página | Presupuesto de 200 instrucciones por tick y cesión de turno |
| Acoplamiento VM/juego | `BwHost` con callbacks y host falso en pruebas |
| Errores de memoria en C | Arenas estáticas, límites, validación de índices y pruebas con `asan` |
| Ocultar los Temas 11 y 4 sin borrarlos | Copias en `legacy/` y menú principal centrado en el Tema 6 |
| Wasm bloqueado con `file://` | Documentación y servidor HTTP; `npm start` |

## Control de calidad

- `make -C bytewars test` después de cada fase.
- `npm test` para las pruebas de integración.
- Pruebas en Chromium headless: carga, compilación, ejecución, pausa, paso a paso y variables.
- Revisión responsive en 1600 px, 980 px y 760 px; sin overflow horizontal a 390 px.
- Docker build y smoke test del contenedor (página, WASM y descargas).
- Playwright MCP a 390 px: el juego se abre a pantalla completa, se cierra con «Volver al editor» y se reabre con el botón flotante.
- Playwright MCP: cambio de tema en escritorio y móvil, persistencia tras recargar y capturas en modo claro.

## Repositorio

El proyecto se inicializó con git y un commit inicial antes de empezar, para que todos los cambios fueran reversibles y para conservar el proyecto anterior.
