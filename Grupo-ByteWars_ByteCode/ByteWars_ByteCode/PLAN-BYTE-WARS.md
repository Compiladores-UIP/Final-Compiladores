# Plan de implementación — BYTE WARS
## Tema 6 · Mini máquina virtual y bytecode

**Estado:** implementado y verificado el 20 de octubre de 2026. Este documento se conserva como registro del plan; los resultados están en `docs/tema6/` y en `public/documentacion.html`.
**Fecha:** 20 de octubre de 2026.
**Base:** portal `temporal_taller_colaborativo` (Temas 11 y 4).

---

## 0. Resumen ejecutivo

BYTE WARS será un juego 2D en el navegador donde el jugador **no controla la nave con el teclado**: escribe un programa en un lenguaje propio (**Byte Wars Language, BWL**), ese programa se **compila a bytecode** y una **máquina virtual** ejecuta cada instrucción para mover, disparar y activar el escudo de la nave.

El núcleo completo se implementará en **C99**:

```
código BWL → lexer → parser → AST → análisis semántico → bytecode → VM → juego
```

Ese núcleo se compila con **Emscripten a WebAssembly** y se ejecuta en el navegador. La interfaz (editor, panel de bytecode, panel de la VM y canvas del juego) se hará con **HTML + CSS + JavaScript + Canvas 2D**, reutilizando el estilo y la estructura del portal actual.

El proyecto se integrará como **Tema 6** del portal existente, de forma **aditiva**: se agregan páginas y archivos nuevos, y a los archivos actuales solo se les añaden enlaces, tarjetas y secciones. Los Temas 11 y 4 seguirán funcionando igual.

**Resultado esperado:** una página `tema6.html` donde se escribe un programa, se ve el bytecode generado, se ejecuta paso a paso la VM y se juega en tiempo real, acompañada de documentación, grupo, proceso y resultados.

---

## 1. Análisis del proyecto existente

### 1.1 Qué hay hoy

| Parte | Implementación actual | Qué se reutiliza para BYTE WARS |
|---|---|---|
| Servidor | `server/index.js`: HTTP nativo de Node, sin framework | Mismo patrón: API JSON + archivos estáticos + `builds/` |
| Tema 11 | `server/config-compiler.js`: lexer, parser, semántica, XML/JSON en JavaScript | Patrón de fases, tokens, AST, errores con línea/columna, sugerencias |
| Tema 4 | `server/expr-compiler.js` y `server/calc-builder.js`: C generado, mingw y Emscripten | Patrón de compilación real a ejecutable y a WASM; límites y cola de compilación |
| Motor C | `server/templates/engine.h`: intérprete en C compartido por `.exe` y navegador | Demuestra que un mismo núcleo C puede correr en ambos destinos |
| Interfaz | `public/tema11.html`, `public/tema4.html`, `common.js`, `style.css` | Topbar, pestañas, paneles, tablas de tokens, diagnóstico, descarga de artefactos |
| Pruebas | `server/test.js` con `assert` | Mismo estilo de pruebas automáticas |
| Despliegue | Docker + Traefik, `builds/` temporal, usuario no root | Misma imagen y mismas garantías |

### 1.2 Restricciones y decisiones de bajo riesgo

- **No borrar ni reescribir** los Temas 11 y 4.
- Los cambios en archivos existentes serán **aditivos**: un enlace en la barra de navegación, una tarjeta en el inicio, una sección en la documentación y scripts nuevos en `package.json`.
- El proyecto se protegió con **git y un commit inicial** antes de empezar, para que todos los cambios fueran reversibles. Los Temas 11 y 4 se conservan en `legacy/`.
- El núcleo de BYTE WARS vivirá en una carpeta nueva `bytewars/` y la interfaz en archivos nuevos `public/tema6*.html`, `public/css/bytewars.css` y `public/js/bytewars*.js`.
- `npm test` debe seguir pasando al terminar cada fase.

---

## 2. Arquitectura propuesta

### 2.1 Diagrama

```
┌──────────────────────────── NAVEGADOR ────────────────────────────┐
│  tema6.html                                                       │
│  ├── editor BWL (textarea + resaltado + números de línea)         │
│  ├── panel de bytecode (direcciones, instrucción actual)          │
│  ├── panel de VM (PC, pila, variables, estado)                    │
│  └── canvas 2D (naves, balas, HUD, partículas)                    │
│                │                                                   │
│                ▼                                                   │
│  ByteWarsModule (WebAssembly, generado con Emscripten)            │
│  ├── lexer.c      → tokens                                        │
│  ├── parser.c     → AST                                           │
│  ├── sema.c       → tabla de símbolos y validación                │
│  ├── codegen.c    → bytecode + desensamblador                     │
│  ├── vm.c         → máquina virtual de pila                       │
│  ├── game.c       → motor del juego determinista                  │
│  └── json.c       → snapshots de estado para la interfaz          │
└───────────────────────────────────────────────────────────────────┘
                              │
                              │  mismo código C
                              ▼
┌──────────────────────────── NATIVO ────────────────────────────────┐
│  bytewars_cli: compila, desensambla y simula sin navegador         │
│  → pruebas automáticas y evidencia de "proceso" y "resultados"     │
│  (opcional) bytewars.exe con mingw-w64 para demostración en Windows│
└───────────────────────────────────────────────────────────────────┘
```

### 2.2 Decisiones técnicas

| Decisión | Elección | Motivo |
|---|---|---|
| Lenguaje del compilador y la VM | **C99** | Es el requisito del tema y permite el mismo núcleo en WASM y nativo |
| Destino principal | **WebAssembly con Emscripten** | Corre en el navegador sin instalar nada; sandbox y arranque inmediato |
| Destino secundario | **CLI nativo con gcc** (y `.exe` opcional con mingw) | Pruebas rápidas, depuración y evidencia académica |
| ¿Compilar en el servidor o en el cliente? | **En el cliente** | El usuario compila y ejecuta en su navegador; el servidor no gasta CPU ni ejecuta código ajeno |
| Interfaz | **HTML/CSS/JS + Canvas 2D** | Sin dependencias externas, coherente con el portal actual |
| Estado de la UI | **JSON generado por C** (`bw_compile_json`, `bw_frame_json`) | Un solo contrato claro entre C y JS; fácil de inspeccionar y probar |
| Hilos | **Sin pthreads** | No requiere cabeceras COOP/COEP ni configuración especial del servidor |
| Aleatoriedad | **PRNG xorshift con semilla fija** | Partidas reproducibles y pruebas deterministas |
| Memoria | **Arenas estáticas con límites** | Sin fugas, tamaño predecible y validación sencilla |

### 2.3 Por qué no hacer el compilador en JavaScript

El proyecto de la calculadora ya tiene compiladores en JS; repetir ese enfoque no demostraría el tema. BYTE WARS debe enseñar **el ciclo completo en C**: análisis léxico, sintáctico, semántico, generación de bytecode y ejecución en una VM propia. Emscripten es solo el puente hacia el navegador, no el compilador.

---

## 3. Alcance

### 3.1 MVP (lo que se entrega primero)

- Lenguaje BWL con: `START`, `END`, `SET`, `MOVE`, `SHOOT`, `SHIELD`, `WAIT`, `REPEAT`, `WHILE`, `IF/ELSE`, expresiones aritméticas y comparaciones.
- Lexer, parser, análisis semántico y generación de bytecode en C.
- VM de pila con PC, pila, variables, saltos, bucles y `WAIT`.
- Juego con una nave, tres tipos de enemigos, balas, escudo, salud, puntuación y tres oleadas (un nivel).
- Interfaz con los cuatro paneles del mockup: código, bytecode, VM y juego.
- Modo **paso a paso** y modo **tiempo real**.
- Errores de compilación con fase, línea y columna.
- Pruebas unitarias en C + pruebas de integración.
- Documentación, grupo, proceso, resultados y README.
- Build reproducible con `npm run build:bytewars`.

### 3.2 Extras (después del MVP)

- Tres niveles con dificultad creciente y jefe final.
- Sonido con WebAudio (disparo, explosión, escudo), con botón de silencio.
- Selector de ejemplos y guardado del código en `localStorage`.
- Enlace para compartir el programa codificado en la URL.
- Panel de tokens y AST dentro de la interfaz.
- `bytewars.exe` nativo para Windows.
- Modo "tick a tick" además de "instrucción a instrucción".
- Descarga del listado de bytecode y del programa.

### 3.3 Fuera de alcance

- Multijugador en red.
- Editor visual por bloques (el objetivo es escribir código).
- Compilación de código de usuario en el servidor.
- Assets gráficos externos con licencia; todo se dibuja de forma procedural.
- Emulación de hardware real; la VM es didáctica, no un emulador de CPU.

---

## 4. Lenguaje Byte Wars (BWL)

### 4.1 Ejemplo

```bwl
// Estrategia básica
START
SET speed 3
REPEAT 5 {
  MOVE RIGHT
  SHOOT
  WAIT 10
}
WHILE enemy_ahead() {
  IF health < 30 {
    SHIELD
  } ELSE {
    SHOOT
    MOVE UP
  }
}
END
```

### 4.2 Gramática (EBNF)

```ebnf
programa       := sentencia* EOF

sentencia      := 'START'
                | 'END'
                | 'SET' IDENT expresion
                | 'MOVE' direccion
                | 'SHOOT'
                | 'SHIELD'
                | 'WAIT' expresion
                | 'REPEAT' expresion bloque
                | 'WHILE' expresion bloque
                | 'IF' expresion bloque ('ELSE' bloque)?

bloque         := '{' sentencia* '}'
direccion      := 'UP' | 'DOWN' | 'LEFT' | 'RIGHT'

expresion      := or
or             := and ('||' and)*
and            := igualdad ('&&' igualdad)*
igualdad       := comparacion (('==' | '!=') comparacion)*
comparacion    := suma (('<' | '>' | '<=' | '>=') suma)*
suma           := multiplicacion (('+' | '-') multiplicacion)*
multiplicacion := unario (('*' | '/' | '%') unario)*
unario         := ('-' | '!') unario | primario
primario       := NUMERO
                | IDENT
                | IDENT '(' (expresion (',' expresion)*)? ')'
                | '(' expresion ')'
                | 'TRUE'
                | 'FALSE'
```

### 4.3 Tokens

| Categoría | Ejemplos | Notas |
|---|---|---|
| Palabras clave | `START END SET MOVE SHOOT SHIELD WAIT REPEAT WHILE IF ELSE UP DOWN LEFT RIGHT TRUE FALSE` | Sin distinción de mayúsculas/minúsculas para palabras clave |
| Identificadores | `speed`, `miVariable`, `_x` | Sensibles a mayúsculas; máximo 15 caracteres |
| Números | `3`, `10`, `2.5` | Enteros y decimales; rango `-1e6..1e6` |
| Operadores | `+ - * / % < > <= >= == != && \|\| !` | Precedencia según la gramática |
| Símbolos | `{ } ( ) ,` | Bloques y llamadas |
| Comentarios | `// hasta el final de la línea` | Se ignoran; no se generan tokens |
| EOF | — | Token final para el parser |

### 4.4 Variables y valores reservados

| Nombre | Tipo | Escritura | Significado |
|---|---|---|---|
| `health` | número 0–100 | solo lectura | Salud de la nave |
| `score` | número | solo lectura | Puntuación |
| `enemies_left` | número | solo lectura | Enemigos vivos |
| `level` | número | solo lectura | Nivel actual |
| `shield` | 0 o 1 | solo lectura | Escudo activo |
| `ticks` | número | solo lectura | Ticks de juego transcurridos |

Las variables del usuario se crean con `SET` y deben existir antes de leerse. Se pueden reasignar. Los nombres reservados no se pueden modificar; intentarlo produce un error semántico.

### 4.5 Funciones integradas

| Función | Argumentos | Devuelve | Significado |
|---|---|---|---|
| `enemy_ahead()` | 0 | 0/1 | Hay un enemigo delante de la nave |
| `enemy_left()` | 0 | 0/1 | Hay un enemigo a la izquierda |
| `enemy_right()` | 0 | 0/1 | Hay un enemigo a la derecha |
| `random(n)` | 1 | entero | Entero pseudoaleatorio entre `0` y `n-1` |

### 4.6 Semántica

- `SET nombre expresion`: evalúa la expresión y guarda el valor. Si la variable no existía, se crea.
- `MOVE DIRECCION`: desplaza la nave un paso fijo (con límites del área).
- `SHOOT`: dispara hacia arriba; tiene tiempo de recarga para evitar abuso.
- `SHIELD`: activa el escudo durante unos segundos; tiene recarga.
- `WAIT n`: la VM deja de ejecutar instrucciones durante `n` ticks de juego (se limita a `0..600`).
- `REPEAT n { ... }`: repite el bloque `n` veces. Si `n <= 0`, no ejecuta el cuerpo.
- `WHILE condicion { ... }`: repite mientras la condición sea distinta de cero.
- `IF condicion { ... } ELSE { ... }`: ejecuta una rama u otra. `ELSE` es opcional.
- Una condición es verdadera si su valor numérico es distinto de 0.
- `START` y `END` son opcionales; si falta `END`, el compilador añade un `HALT` al final.
- Al llegar a `HALT`/`END`, el programa se reinicia automáticamente tras una pausa breve, para que la nave siga actuando mientras la partida continúa. Al terminar la partida (victoria o derrota), la VM se detiene.

### 4.7 Errores y límites

| Fase | Ejemplos de error |
|---|---|
| Léxico | carácter no reconocido, número fuera de rango, comentario sin cerrar |
| Sintáctico | falta `{`, falta `}`, se esperaba una expresión, `ELSE` sin `IF` |
| Semántico | variable no definida, asignación a variable reservada, función desconocida, aridad incorrecta, división entre cero literal |
| Código | programa demasiado grande (más de 4096 instrucciones) |
| Ejecución | pila vacía, salto inválido, división entre cero dinámica, límite de instrucciones por tick, error del juego |

Límites duros:

| Recurso | Límite |
|---|---|
| Fuente | 16 KB |
| Tokens | 4096 |
| Nodos del AST | 4096 |
| Profundidad de bloques/expresiones | 64 |
| Instrucciones de bytecode | 4096 |
| Variables | 64 |
| Pila de la VM | 256 |
| Instrucciones por tick de juego | 200 (luego cede el turno, no se cuelga) |
| Iteraciones de un `REPEAT` | 10 000 por entrada |

Los errores léxicos y semánticos se acumulan; el sintáctico detiene el parser en el primer error para no generar un AST inválido. Cada diagnóstico lleva fase, línea, columna y mensaje.

---

## 5. Bytecode e ISA

### 5.1 Formato

Cada instrucción tiene:

```c
typedef struct {
    uint8_t  op;      // código de operación
    int32_t  arg;     // operando (constante, dirección, índice de variable o builtin)
    int16_t  line;    // línea del fuente, para resaltar en el editor
} BwInstr;
```

La VM es de **pila**. Las operaciones binarias sacan dos valores y empujan el resultado. Las comparaciones producen `1` (verdadero) o `0` (falso).

### 5.2 Juego de instrucciones (ISA)

| Opcode | Operando | Efecto en la pila | Descripción |
|---|---|---|---|
| `PUSH` | número | `+1` | Empuja una constante |
| `LOAD` | variable | `+1` | Empuja el valor de una variable |
| `STORE` | variable | `-1` | Guarda el tope en una variable |
| `ADD` | — | `-1` | Suma |
| `SUB` | — | `-1` | Resta |
| `MUL` | — | `-1` | Multiplicación |
| `DIV` | — | `-1` | División (error si el divisor es 0) |
| `MOD` | — | `-1` | Módulo |
| `NEG` | — | `0` | Cambia el signo |
| `NOT` | — | `0` | Negación lógica |
| `LT` `GT` `LE` `GE` `EQ` `NE` | — | `-1` | Comparaciones |
| `AND` `OR` | — | `-1` | Lógica (evaluación no cortocircuitada) |
| `JMP` | dirección | `0` | Salto incondicional |
| `JZ` | dirección | `-1` | Salta si el tope es 0 |
| `JNZ` | dirección | `-1` | Salta si el tope no es 0 |
| `CALL` | builtin | variable | Llama a una función integrada y empuja el resultado |
| `MOVE_UP` `MOVE_DOWN` `MOVE_LEFT` `MOVE_RIGHT` | — | `0` | Mueve la nave |
| `SHOOT` | — | `0` | Dispara |
| `SHIELD` | — | `0` | Activa el escudo |
| `WAIT` | — | `-1` | Espera `n` ticks |
| `REPEAT_START` | dirección de fin | `-1` | Inicia un `REPEAT`; si el contador es 0, salta al final |
| `REPEAT_END` | — | `0` | Decrementa el contador y vuelve al inicio del cuerpo |
| `HALT` | — | `0` | Detiene la VM |

### 5.3 Ejemplo de compilación

Fuente:

```bwl
START
SET speed 3
REPEAT 5 {
  MOVE RIGHT
  SHOOT
  WAIT 10
}
WHILE enemy_ahead() {
  IF health < 30 {
    SHIELD
  } ELSE {
    SHOOT
    MOVE UP
  }
}
END
```

Bytecode (ilustrativo; las direcciones exactas las fija el compilador):

```
0000  PUSH 3
0001  STORE speed
0002  PUSH 5
0003  REPEAT_START 0010
0004  MOVE_RIGHT
0005  SHOOT
0006  PUSH 10
0007  WAIT
0008  REPEAT_END
0009  CALL enemy_ahead
0010  JZ 0020
0011  LOAD health
0012  PUSH 30
0013  LT
0014  JZ 0018
0015  SHIELD
0016  JMP 0019
0017  SHOOT
0018  MOVE_UP
0019  JMP 0009
0020  HALT
```

El desensamblador genera exactamente este formato de tres columnas (dirección, opcode, operando), que es el que se muestra en el panel de bytecode del mockup.

### 5.4 Estructura de la VM

```c
typedef struct {
    BwInstr code[BW_MAX_CODE];
    int     code_len;
    BwVar   vars[BW_MAX_VARS];
    int     var_count;
    double  stack[BW_MAX_STACK];
    int     sp;
    int     pc;
    BwLoop  loops[BW_MAX_LOOPS];
    int     loop_sp;
    int     wait_ticks;
    int     status;
    long    steps;
    long    ticks;
    BwDiag  errors[BW_MAX_DIAGS];
    int     error_count;
} BwVM;
```

La VM no conoce el juego directamente: recibe un **host** con callbacks (`move`, `shoot`, `shield`, `read_var`, `call_builtin`). Así se puede probar la VM con un host falso, sin canvas ni gráficos, y el juego se puede probar por separado.

### 5.5 Estados

`LISTO` → `EJECUTANDO` ⇄ `ESPERANDO` → `HALT` / `VICTORIA` / `DERROTA` / `ERROR`.

- **Paso a paso:** ejecuta exactamente una instrucción y actualiza los paneles.
- **Tiempo real:** cada tick de juego ejecuta hasta 200 instrucciones o hasta que la VM entre en `WAIT`/`HALT`.
- **Protección contra bucles infinitos:** al agotar el presupuesto por tick, la VM cede el turno; el juego sigue avanzando y la interfaz muestra un aviso. La página nunca se congela.

---

## 6. Juego

### 6.1 Reglas

- Área lógica de **480 × 640** unidades; el canvas se escala con `devicePixelRatio`.
- La nave del jugador se mueve en la parte inferior; `MOVE` la desplaza un paso fijo y se limita al área.
- Las balas del jugador suben; las de los enemigos bajan.
- Tres tipos de enemigo: explorador (1 golpe), cazador (2), tanque (3).
- Los enemigos descienden con oscilación lateral y disparan con intervalos.
- La salud empieza en 100; recibir un impacto o dejar que un enemigo cruce la línea inferior resta salud.
- El escudo bloquea daño durante unos segundos y tiene recarga.
- Puntuación por enemigo destruido; nivel y oleada visibles en el HUD.
- Victoria al limpiar las oleadas; derrota si la salud llega a 0 o un enemigo cruza la línea.

### 6.2 Ciclo del programa

1. `Compilar y ejecutar` compila, reinicia la partida y arranca la VM.
2. Cada tick de juego la VM ejecuta instrucciones; `MOVE`, `SHOOT` y `SHIELD` afectan al mundo.
3. `WAIT n` deja la VM en espera durante `n` ticks.
4. Al llegar a `HALT`/`END`, el programa se reinicia automáticamente tras una pausa breve (la nave vuelve a ejecutar su estrategia).
5. Si la partida termina, la VM se detiene y se muestra la pantalla de victoria/derrota.
6. Si la VM falla, el juego se pausa y se muestra el error con línea y columna.

### 6.3 Determinismo

Todo el azar (aparición de enemigos, disparos, `random(n)`) usa un **xorshift32** con semilla fija por partida. El mismo programa, nivel y semilla producen el mismo resultado. Esto permite pruebas automáticas de victoria, derrota y colisiones sin depender del tiempo real.

### 6.4 Niveles

| Nivel | Oleadas | Enemigos | Velocidad | Notas |
|---|---|---|---|---|
| 1 | 3 | exploradores | lenta | Tutorial: mover, disparar, esperar |
| 2 | 3 | exploradores + cazadores | media | Enemigos que disparan |
| 3 | 3 + jefe | tanques + jefe | rápida | Patrones y más salud |

El MVP implementa el nivel 1 completo y deja los niveles 2 y 3 como extras si el tiempo alcanza.

---

## 7. Interfaz web

### 7.1 Estructura de la página `tema6.html`

```
[topbar del portal: Inicio · Documentación · Tema 11 · Tema 4 · Tema 6]
[hero BYTE WARS: título, "PROGRAMA · COMPILA · EJECUTA · DESTRUYE",
 descripción y chips: lenguaje propio · compilador en C · VM y bytecode · juego 2D]
[tablero de 4 paneles]
  ┌────────────────┬────────────────┬────────────────┬────────────────┐
  │ 1. Código      │ 2. Bytecode    │ 3. VM          │ 4. Juego       │
  │ editor +      │ direcciones +  │ PC, pila,      │ canvas + HUD   │
  │ botones       │ instrucción    │ variables,     │ salud, escudo, │
  │               │ actual         │ estado         │ score, nivel   │
  └────────────────┴────────────────┴────────────────┴────────────────┘
[sección Análisis: tokens, AST, tabla de símbolos, diagnósticos]
[sección Arquitectura: diagrama de cajas]
[sección Lenguaje: gramática, variables, funciones integradas, ISA]
[sección Tecnologías: C, Emscripten, WASM, HTML/CSS/JS, Canvas 2D]
[enlace a Documentación del Tema 6]
```

### 7.2 Editor

- Números de línea y resaltado de sintaxis para palabras clave, direcciones, builtins, números y comentarios.
- Resaltado de la línea que se está ejecutando (mapeada desde el bytecode).
- Manejo de `Tab` (dos espacios), autoindentación después de `{` y `Enter`.
- Atajos: `Ctrl+Enter` compila, `F5` ejecuta/pausa, `F8` paso a paso, `Ctrl+R` reinicia.
- Guardado automático en `localStorage` y botón para restaurar el ejemplo.
- Contador de caracteres con el límite visible.

### 7.3 Paneles

**Bytecode**
- Tabla: dirección, opcode, operando.
- Instrucción actual resaltada y auto-scroll.
- Copiar/descargar el listado.

**VM**
- Estado (`listo`, `ejecutando`, `esperando`, `halt`, `victoria`, `derrota`, `error`).
- Instrucción actual, PC, ticks, instrucciones ejecutadas.
- Pila (tope primero).
- Variables: nombre, valor, tipo (usuario/reservada/solo lectura).
- Pila de bucles.
- Mensaje de error con línea/columna cuando corresponda.

**Juego**
- Canvas con fondo estrellado parallax, nave, enemigos, balas, explosiones y escudo.
- HUD: barras segmentadas de HEALTH y SHIELD, SCORE y LEVEL, como en el mockup.
- Overlays de pausa, victoria, derrota y error.
- Botones: Compilar y ejecutar, Pausa/Reanudar, Paso a paso, Reiniciar, nivel, velocidad, sonido.

### 7.4 Estilo visual

- Fondo espacial oscuro con gradientes azul/violeta y acentos cian/naranja.
- Paneles con bordes luminosos y tipografía monoespaciada en el código.
- Todo el arte se dibuja con Canvas 2D (naves poligonales, partículas, estrellas); no se usan imágenes externas ni fuentes de CDN.
- La barra superior reutiliza el estilo del portal para que el Tema 6 se sienta parte del mismo sitio.

### 7.5 Responsive y accesibilidad

- Escritorio: 4 columnas; tablet: 2×2; móvil: una columna.
- Canvas con relación de aspecto fija y controles táctiles de tamaño adecuado.
- Contraste suficiente, foco visible, etiquetas ARIA en botones y paneles.
- Respeta `prefers-reduced-motion`: desactiva parallax y partículas intensas.
- Sin parpadeos rápidos; el HUD no depende solo del color (texto + forma).

---

## 8. Estructura de archivos

### 8.1 Archivos nuevos

```
bytewars/
├── include/
│   └── bytewars.h          API pública, límites, enums, estructuras
├── src/
│   ├── lexer.c             análisis léxico
│   ├── parser.c            parser de descenso recursivo + AST
│   ├── sema.c              tabla de símbolos y validación semántica
│   ├── codegen.c           AST → bytecode + desensamblador
│   ├── vm.c                máquina virtual de pila
│   ├── game.c              motor del juego determinista
│   ├── json.c              serialización del estado para la UI
│   ├── wasm_api.c          exports de Emscripten
│   └── cli.c               runner nativo (compilar, desensamblar, simular)
├── tests/
│   ├── test_bytewars.c     pruebas unitarias en C
│   └── programs/           programas .bwl de prueba
├── examples/               ejemplos para la interfaz
│   ├── basico.bwl
│   ├── cazador.bwl
│   ├── defensivo.bwl
│   └── errores.bwl
├── Makefile                make test / make cli / make wasm
└── README.md               API del núcleo y cómo probarlo

scripts/
├── build-bytewars.sh       compila WASM y CLI con emcc/gcc
├── ensure-bytewars.js      compila solo si faltan los artefactos
└── test-bytewars.js        pruebas de integración con el CLI

server/
└── bytewars-builder.js     (opcional) build y caché del WASM

public/
├── tema6.html              aplicación interactiva
├── tema6-documentacion.html documentación: grupo, proceso, resultados
├── css/bytewars.css        estilos del Tema 6
├── js/bytewars.js          orquestación de la UI y el módulo WASM
├── js/bw-editor.js         editor con resaltado y números de línea
├── js/bw-render.js         render del canvas (naves, balas, HUD)
└── wasm/
    ├── bytewars.js         generado por emcc (no editar)
    └── bytewars.wasm       generado por emcc (no editar)

docs/tema6/
├── README.md               documentación técnica completa
├── grupo.md                integrantes, roles y aportes
├── proceso.md              fases, fechas, decisiones y dificultades
└── resultados.md           pruebas, capturas, métricas y conclusiones
```

### 8.2 Archivos existentes que se modifican (solo aditivo)

| Archivo | Cambio |
|---|---|
| `README.md` | Resumen pasa de dos a tres temas; nueva sección del Tema 6 con enlace a la documentación |
| `INSTALACION.md` | Nuevo paso `npm run build:bytewars` y requisitos de emcc |
| `package.json` | Scripts `build:bytewars`, `prestart`, `test:bytewars` |
| `public/index.html` | Enlace en la barra y tarjeta del Tema 6 |
| `public/tema4.html`, `public/tema11.html`, `public/documentacion.html` | Enlace "Tema 6" en la barra de navegación; sección breve en la documentación |
| `Dockerfile` | Copiar `bytewars/` y `scripts/`, ejecutar el build del WASM en la imagen |
| `.gitignore` | Ignorar `public/wasm/` y `dist/` (artefactos generados) |

No se toca la lógica de los compiladores existentes ni `server/test.js`.

### 8.3 Artefactos generados

| Archivo | Generado por | Se sirve |
|---|---|---|
| `public/wasm/bytewars.js` | `emcc` | sí |
| `public/wasm/bytewars.wasm` | `emcc` | sí, con MIME `application/wasm` |
| `dist/bytewars_cli` | `gcc` | no (solo pruebas) |
| `dist/bytewars.exe` | mingw (opcional) | descarga |

---

## 9. Proceso de trabajo

Cada fase termina con pruebas y una entrada en `docs/tema6/proceso.md`.

| Fase | Trabajo | Entregable | Sesiones estimadas |
|---|---|---|---|
| 0 | Copia de seguridad/git, verificar `npm test`, crear esqueleto y build | Línea base intacta | 0.5 |
| 1 | Especificación BWL, lexer, parser, AST, errores, tokens | `lexer.c`, `parser.c`, pruebas | 2 |
| 2 | Análisis semántico, tabla de símbolos, bytecode, desensamblador | `sema.c`, `codegen.c`, pruebas golden | 2 |
| 3 | VM de pila, saltos, bucles, `WAIT`, host, juego headless, CLI | `vm.c`, `game.c`, `cli.c`, pruebas | 3 |
| 4 | Exports WASM, snapshots JSON, build con emcc, wrapper JS | `wasm_api.c`, `bytewars.js`, build reproducible | 1 |
| 5 | Página `tema6.html`, editor, paneles, canvas, controles, responsive | Interfaz completa | 3 |
| 6 | README, documentación, grupo, proceso, resultados, capturas | Documentación entregable | 2 |
| 7 | QA en navegador, accesibilidad, rendimiento, Docker, demo | Versión final | 1.5 |

**Total aproximado:** 14–15 sesiones de 2–3 horas (35–45 horas). El MVP (fases 0–5) se puede tener en 11–12 sesiones (25–30 horas). Los niveles 2 y 3, el sonido y los extras se añaden si el calendario lo permite.

### 9.1 Orden recomendado

1. Primero el **núcleo headless**: compilar y ejecutar programas en la CLI, sin interfaz. Esto permite probar la lógica con rapidez.
2. Después el **puente WASM**: verificar que el mismo núcleo funciona en el navegador.
3. Después la **interfaz**: conectar los paneles y el canvas.
4. Al final la **documentación y el pulido**: capturas, métricas, demo.

### 9.2 Registro de proceso

`docs/tema6/proceso.md` se actualiza en cada fase con:

| Fecha | Fase | Actividad | Resultado | Evidencia |
|---|---|---|---|---|
| — | — | — | — | — |

Además se documentan:
- Decisiones técnicas y su motivo (por qué C, por qué WASM, por qué VM de pila).
- Dificultades encontradas y cómo se resolvieron.
- Cambios de alcance.
- Reparto de tareas del grupo.

---

## 10. Pruebas y resultados

### 10.1 Matriz de pruebas

| Nivel | Qué se prueba | Herramienta |
|---|---|---|
| Unitario C | lexer, parser, sema, codegen, VM, juego | `make -C bytewars test` con `assert` |
| Golden | bytecode exacto de programas de ejemplo | comparación contra archivos `.expected` |
| Integración | compilar y simular programas con el CLI | `scripts/test-bytewars.js` |
| Determinismo | mismo programa + semilla → mismo resultado | pruebas de victoria/derrota |
| Errores | una prueba por fase y por límite | casos negativos |
| Navegador | cargar, compilar, paso a paso, ejecutar, reiniciar | Playwright/Chrome DevTools |
| Responsive | 375 px, 768 px, 1440 px | capturas y revisión |
| Accesibilidad | foco, contraste, teclado, movimiento reducido | revisión + auditoría |
| Regresión | Temas 11 y 4 siguen funcionando | `npm test` |

### 10.2 Casos mínimos

- Programa vacío → compila con `HALT` y aviso.
- `SET x 3` + `SET y x * 2` → variables correctas.
- Precedencia: `2 + 3 * 4` → 14.
- Comparaciones y `IF/ELSE` → rama correcta.
- `REPEAT 3` → cuerpo 3 veces.
- `WHILE` con contador → termina.
- `WAIT` → la VM espera los ticks indicados.
- `MOVE` en los cuatro bordes → la nave queda dentro del área.
- `SHOOT` respeta la recarga.
- `SHIELD` bloquea daño y caduca.
- Enemigo destruido → score sube.
- Salud 0 → derrota.
- Oleadas limpias → victoria.
- Variable no definida → error semántico con línea.
- Falta `}` → error sintáctico con línea.
- Carácter raro → error léxico con columna.
- `DIV` entre cero dinámico → error de ejecución.
- Bucle infinito → la página no se congela y muestra el aviso.
- Programa de más de 4096 instrucciones → error de código.

### 10.3 Métricas para "resultados"

| Métrica | Objetivo |
|---|---|
| Tiempo de compilación de 100 líneas | < 20 ms |
| Tamaño del `.wasm` | < 400 KB |
| FPS del juego | 60 fps estables en escritorio |
| Instrucciones por tick | hasta 200 sin bloquear |
| Pruebas unitarias | ≥ 30, todas pasando |
| Cobertura de fases | léxico, sintáctico, semántico, código, ejecución |
| Errores de consola en la página | 0 |

### 10.4 Evidencia para la entrega

- Captura del tablero con código, bytecode, VM y juego.
- Captura del modo paso a paso con PC, pila y variables.
- Captura de un error de cada fase.
- Captura de victoria y de derrota.
- Listado de bytecode de un ejemplo.
- Salida de `npm test`, `make test` y `npm run test:bytewars`.
- Diagrama de arquitectura.
- Guion de demostración de 3 minutos.

---

## 11. Documentación y entregables

| Entregable | Archivo o sección |
|---|---|
| **Documentación** | `docs/tema6/README.md`, `public/tema6-documentacion.html`, referencia dentro de `tema6.html` |
| **Grupo** | `docs/tema6/grupo.md` y sección `#grupo` de la página; incluye integrantes, roles y aportes |
| **Proceso** | `docs/tema6/proceso.md` y sección `#proceso`; fases, fechas, decisiones, dificultades |
| **Resultados** | `docs/tema6/resultados.md` y sección `#resultados`; pruebas, capturas, métricas, conclusiones |
| **README** | `README.md` de la raíz actualizado con el Tema 6, cómo ejecutarlo y enlaces |

### 11.1 Contenido mínimo de la documentación

1. Resumen y objetivo del Tema 6.
2. Integrantes y roles.
3. Arquitectura y tecnologías.
4. Lenguaje BWL: gramática, tokens, variables, builtins.
5. Fases del compilador con ejemplos.
6. ISA y formato del bytecode.
7. VM: estado, ejecución, errores.
8. Juego: reglas, niveles, determinismo.
9. Cómo compilar y ejecutar (local y Docker).
10. Pruebas y resultados.
11. Proceso: cronograma, decisiones y dificultades.
12. Conclusiones y referencias.

### 11.2 README de la raíz

Se añadirá:

- Un párrafo que explique que el portal ahora tiene tres temas.
- Una sección "Tema 6 · BYTE WARS" con el ejemplo BWL, el flujo de compilación y el enlace a `tema6.html`.
- El comando `npm run build:bytewars`.
- La estructura de carpetas actualizada.
- Los enlaces a `docs/tema6/`.

---

## 12. Riesgos y mitigaciones

| Riesgo | Impacto | Mitigación |
|---|---|---|
| El alcance (compilador + VM + juego + UI) es grande | Alto | MVP primero: un nivel, instrucciones esenciales, sin sonido; extras después |
| Acoplar VM y juego dificulta las pruebas | Medio | Interfaz `BwHost` con callbacks y un host falso para pruebas |
| Bucles infinitos congelan la página | Alto | Presupuesto de 200 instrucciones por tick y cesión de turno |
| Errores de memoria en C | Alto | Arenas estáticas, límites, validación de índices, sanitizers en pruebas nativas |
| Emscripten falla o cambia flags | Medio | Build reproducible en Docker; probar `emcc` 3.1.6; documentar el comando |
| La UI no se ve tan bien como el mockup | Medio | Arte procedural coherente, paleta definida, revisión visual iterativa |
| Regresión en los Temas 11 y 4 | Alto | Cambios aditivos, `npm test` después de cada fase, copia de seguridad/git |
| Falta de tiempo | Alto | Fases con entregables; el MVP ya es demostrable; los extras son opcionales |
| El juego no es divertido o es muy fácil/difícil | Medio | Ajustar oleadas, recargas y daño con pruebas deterministas; dificultad progresiva |

---

## 13. Criterios de aceptación

El proyecto se considera terminado cuando:

- [ ] El programa de ejemplo compila sin errores y genera el bytecode esperado.
- [ ] Cada fase reporta errores con línea y columna y un mensaje claro.
- [ ] `Paso a paso` ejecuta exactamente una instrucción y actualiza PC, pila, variables y juego.
- [ ] `Compilar y ejecutar` corre el juego en tiempo real y la nave obedece al programa.
- [ ] Se puede ganar y perder el nivel; salud, escudo, score y nivel se actualizan.
- [ ] `Reiniciar` deja la VM y el juego en el estado inicial.
- [ ] Un bucle infinito no congela la página.
- [ ] Los Temas 11 y 4 siguen funcionando y `npm test` pasa.
- [ ] El build del WASM es reproducible con un comando y funciona en Docker.
- [ ] La página es responsive (375/768/1440), accesible por teclado y sin errores de consola.
- [ ] Existen `README.md`, documentación, grupo, proceso y resultados.
- [ ] Hay capturas y pruebas que evidencian cada fase.

---

## 14. Decisiones que conviene confirmar antes de empezar

1. **Integración:** ¿se integra BYTE WARS como **Tema 6** del portal existente (recomendado, aditivo) o se crea una carpeta/proyecto separado?
2. **Alcance inicial:** ¿MVP con un nivel y tres oleadas, o se intentan desde el inicio los tres niveles?
3. **Entrega nativa:** ¿basta el CLI nativo para pruebas y evidencia, o se requiere también `bytewars.exe` para Windows?
4. **Equipo:** confirmar integrantes y roles. El README actual menciona a Carlos Zachrisson y Karen Arauz; la propuesta de roles es:
   - Carlos Zachrisson: compilador, bytecode, VM, integración WASM.
   - Karen Arauz: motor de juego, canvas, interfaz y documentación.
5. **Fecha de presentación:** para convertir las "sesiones" en un calendario con fechas.
6. **Idioma del lenguaje:** palabras clave en inglés (`START`, `MOVE`, `SHOOT`) como en el mockup, con interfaz y documentación en español (recomendado).

---

## 15. Estado de implementación

Completado:

- Núcleo C99 con lexer, parser, semántica, codegen, VM y juego.
- Bytecode con ISA documentada y desensamblador.
- WebAssembly con Emscripten (87 KB) y binarios nativos (`bytewars_cli`, `bytewars.exe`).
- Interfaz web con editor, bytecode, VM en vivo, canvas, HUD y análisis de tokens/AST.
- Modo tiempo real, pausa, paso a paso y reinicio.
- Pruebas unitarias en C, integración con el CLI y verificación en Chromium headless.
- Documentación, grupo, proceso y resultados en `docs/tema6/`.
- Docker build verificado; Temas 11 y 4 conservados en `legacy/` y fuera del menú principal.

El plan se ejecutó en el orden previsto: primero el núcleo headless, después el puente WASM, después la interfaz y al final la documentación y el QA.
