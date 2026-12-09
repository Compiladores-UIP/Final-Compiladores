# BYTE WARS · Tema 6
## Mini máquina virtual y bytecode

**Demo en línea:** https://bytewars.zachrissondev.com

> El portal anterior de los Temas 11 y 4 sigue disponible en https://compiladores.zachrissondev.com y no fue modificado.

**Universidad Interamericana de Panamá · Materia: Compiladores**

BYTE WARS es un juego 2D en el navegador donde la nave no se controla con el teclado: se controla con un programa escrito en **BWL (Byte Wars Language)**. El programa se compila a **bytecode** y una **máquina virtual** propia ejecuta cada instrucción para mover, disparar y activar el escudo.

Todo el núcleo —lexer, parser, análisis semántico, generador de bytecode, VM y motor del juego— está escrito en **C99** y se compila a **WebAssembly** con **Emscripten**. El mismo núcleo se compila también a binarios nativos para pruebas y demostración.

```
código BWL
   │
   ▼
lexer → parser → AST → análisis semántico → bytecode
   │
   ▼
máquina virtual (PC, pila, variables, saltos, WAIT)
   │
   ▼
juego 2D (Canvas): naves, balas, escudo, salud, puntuación y oleadas
```

---

## 1. Lo que incluye

- **Lenguaje BWL** con `SET`, `MOVE`, `SHOOT`, `SHIELD`, `WAIT`, `REPEAT`, `WHILE`, `IF/ELSE`, expresiones aritméticas/lógicas y funciones integradas.
- **Compilador en C** con errores de léxico, sintáctico y semántico, línea y columna.
- **Bytecode propio** con ISA documentada y desensamblador.
- **Máquina virtual de pila** con PC, pila, variables, pila de bucles, `WAIT` y protección contra bucles infinitos.
- **Juego determinista** con salud, escudo, puntuación, oleadas, enemigos que disparan y victoria/derrota.
- **Interfaz web** con editor, bytecode, estado de la VM, canvas y análisis del compilador (tokens, AST y símbolos).
- **Juego a pantalla completa (PC y móvil):** al ejecutar, el juego se abre sobre la página con HUD, PC/ticks y controles, y una cuenta regresiva **3 · 2 · 1** antes de empezar. En móvil, un botón flotante permite volver a abrirlo sin hacer scroll.
- **Tema claro y oscuro:** botón sol/luna, detección de la preferencia del sistema y persistencia en `localStorage`.
- **Runner nativo** descargable: `bytewars.exe` (Windows) y `bytewars_cli` (Linux).
- **Documentación** completa, capturas, pruebas y registro de proceso.

---

## 2. Inicio rápido

Requisitos: **Node 18+**, **gcc**, **Emscripten (`emcc`)** y, opcionalmente, **mingw-w64** para el `.exe`.

```bash
# Construir el núcleo: WASM + CLI + .exe
npm run build:bytewars

# Arrancar el portal
npm start
# → http://localhost:3000
```

`npm start` intenta construir el WASM automáticamente si falta. La página debe abrirse por HTTP, no con `file://`, porque el navegador bloquea la carga del módulo WebAssembly.

### Scripts

| Comando | Qué hace |
|---|---|
| `npm start` | Arranca el servidor Node en el puerto 3000 |
| `npm run build:bytewars` | Compila el WASM y los binarios nativos |
| `npm run build:wasm` | Solo WebAssembly |
| `npm run build:native` | Solo CLI Linux y `.exe` Windows |
| `npm test` | Pruebas unitarias C + integración |
| `npm run test:legacy` | Pruebas del proyecto anterior (Temas 11 y 4) |

---

## 3. El lenguaje BWL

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

### Variables reservadas

| Nombre | Significado |
|---|---|
| `health` | Salud de la nave (0–100) |
| `score` | Puntuación |
| `enemies_left` | Enemigos vivos |
| `level` | Nivel actual |
| `shield` | Escudo activo (0/1) |
| `ticks` | Ticks de juego |

### Funciones integradas

| Función | Devuelve |
|---|---|
| `enemy_ahead()` | 1 si hay un enemigo delante |
| `enemy_left()` | 1 si hay un enemigo a la izquierda |
| `enemy_right()` | 1 si hay un enemigo a la derecha |
| `random(n)` | Entero pseudoaleatorio entre 0 y n-1 |

### Gramática

```ebnf
programa       := sentencia*
sentencia      := 'START' | 'END'
                | 'SET' IDENT expresion
                | 'MOVE' ('UP'|'DOWN'|'LEFT'|'RIGHT')
                | 'SHOOT' | 'SHIELD'
                | 'WAIT' expresion
                | 'REPEAT' expresion bloque
                | 'WHILE' expresion bloque
                | 'IF' expresion bloque ('ELSE' bloque)?
bloque         := '{' sentencia* '}'
expresion      := or
or             := and ('||' and)*
and            := igualdad ('&&' igualdad)*
igualdad       := comparacion (('=='|'!=') comparacion)*
comparacion    := suma (('<'|'>'|'<='|'>=') suma)*
suma           := multiplicacion (('+'|'-') multiplicacion)*
multiplicacion := unario (('*'|'/'|'%') unario)*
unario         := ('-'|'!') unario | primario
primario       := NUMERO | IDENT | IDENT '(' argumentos? ')'
                | '(' expresion ')' | 'TRUE' | 'FALSE'
```

---

## 4. Bytecode e ISA

Cada instrucción tiene un opcode, un operando, la línea del fuente y una constante decimal para `PUSH`.

```c
typedef struct {
    uint8_t op;
    int32_t arg;      // variable, dirección o builtin
    int16_t line;     // línea del fuente
    double  num;      // constante de PUSH
} BwInstr;
```

| Opcode | Operando | Pila | Descripción |
|---|---|---|---|
| `PUSH` | número | +1 | Empuja una constante |
| `LOAD` / `STORE` | variable | +1 / −1 | Lee o escribe una variable |
| `ADD SUB MUL DIV MOD` | — | −1 | Aritmética |
| `NEG NOT` | — | 0 | Negación |
| `LT GT LE GE EQ NE` | — | −1 | Comparaciones (1 o 0) |
| `AND OR` | — | −1 | Lógica |
| `JMP JZ JNZ` | dirección | 0 / −1 | Saltos |
| `CALL` | builtin | variable | Llama a una función integrada |
| `MOVE_* SHOOT SHIELD` | — | 0 | Acciones del juego |
| `WAIT` | — | −1 | Espera n ticks |
| `REPEAT_START` / `REPEAT_END` | dirección | −1 / 0 | Bucle contado |
| `HALT` | — | 0 | Detiene la VM |

Ejemplo de desensamblado:

```text
0000  PUSH           3
0001  STORE          speed
0002  PUSH           5
0003  REPEAT_START   0009
0004  MOVE_RIGHT
0005  SHOOT
0006  PUSH           10
0007  WAIT
0008  REPEAT_END
0009  LOAD           health
0010  PUSH           0
0011  GT
0012  JZ             0020
0013  CALL           enemy_ahead
0014  JZ             0017
0015  SHOOT
0016  JMP            0019
0017  PUSH           3
0018  WAIT
0019  JMP            0009
0020  HALT
```

---

## 5. Estructura del proyecto

```text
temporal_taller_colaborativo/
├── bytewars/                  Núcleo del Tema 6
│   ├── include/bytewars.h     API, límites y estructuras
│   ├── src/
│   │   ├── lexer.c            Análisis léxico
│   │   ├── parser.c           Parser y AST
│   │   ├── sema.c             Tabla de símbolos y validación
│   │   ├── codegen.c          AST → bytecode + desensamblador
│   │   ├── compiler.c         Orquestación de fases
│   │   ├── vm.c               Máquina virtual de pila
│   │   ├── game.c             Motor del juego determinista
│   │   ├── json.c             Snapshots para la interfaz
│   │   ├── wasm_api.c         Exports de Emscripten
│   │   └── cli.c              Runner nativo
│   ├── tests/                 Pruebas unitarias en C
│   ├── examples/              Programas .bwl de ejemplo
│   └── Makefile
├── scripts/
│   ├── build-bytewars.sh      emcc + gcc + mingw
│   ├── ensure-bytewars.js     Build automático al arrancar
│   └── test-bytewars.js       Pruebas de integración
├── public/
│   ├── index.html             Portada del Tema 6
│   ├── tema6.html             Aplicación interactiva
│   ├── documentacion.html     Documentación completa
│   ├── css/bytewars.css       Tema visual espacial
│   ├── js/bw-editor.js        Editor con resaltado y líneas
│   ├── js/bw-render.js        Render del canvas
│   ├── js/bytewars.js         Orquestación de la interfaz
│   ├── wasm/                  Generado por emcc (no editar)
│   ├── downloads/             bytewars.exe y bytewars_cli
│   └── img/                   Logo y capturas
├── docs/tema6/                Entregables: README, grupo, proceso, resultados
├── legacy/                    Copia de la documentación de los Temas 11 y 4
├── server/                    Servidor HTTP del portal
├── Dockerfile
├── docker-compose.yml
├── INSTALACION.md
└── README.md
```

Los artefactos generados (`public/wasm/`, `public/downloads/`, `dist/` y `bytewars/build/`) están en `.gitignore`; se reconstruyen con `npm run build:bytewars` o durante el build de Docker.

---

## 6. Cómo funciona la ejecución

1. El navegador carga `tema6.html` y `wasm/bytewars.js`.
2. El módulo WASM expone `bw_compile`, `bw_start`, `bw_update`, `bw_step` y `bw_get_frame_json`.
3. `bw_compile` ejecuta lexer, parser, sema y codegen en C y devuelve un JSON con tokens, AST, bytecode, variables y errores.
4. `bw_start` inicializa el juego y la VM con una semilla fija.
5. Cada frame, `bw_update(dt)` avanza el juego y ejecuta hasta 200 instrucciones de la VM.
6. La interfaz consume `bw_get_frame_json()` y actualiza bytecode, VM, variables, HUD y canvas.
7. En modo **paso a paso**, `bw_step` ejecuta exactamente una instrucción y el juego queda pausado.

La VM no conoce el juego directamente: recibe un `BwHost` con callbacks (`move`, `shoot`, `shield`, `builtin`, `status`). Eso permite probarla con un host falso y mantener el motor de juego separado.

---

## 7. Pruebas

```bash
npm test
```

Esto ejecuta:

- `make -C bytewars test`: pruebas unitarias de lexer, parser, semántica, codegen, VM y juego.
- `scripts/test-bytewars.js`: compila los cuatro ejemplos con el CLI, verifica el ejemplo con errores y valida un frame JSON de una simulación real.

Salida esperada:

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

También se verificó con Playwright MCP en Chromium: navegación, carga del WASM, compilación, ejecución, pausa, paso a paso, reinicio, variables en vivo, error sintáctico, error de ejecución, bucle infinito, victoria y cambio de tema claro/oscuro con persistencia, sin errores de consola. Se probó el diseño a 390 px sin overflow horizontal y se construyó la imagen Docker con smoke test del contenedor.

---

## 8. Descargas

- `public/downloads/bytewars.exe`: runner de consola para Windows (64 bits, sin dependencias).
- `public/downloads/bytewars_cli`: runner para Linux.

Uso:

```bash
bytewars.exe programa.bwl
bytewars.exe --ticks 900 --seed 12345 --level 1 programa.bwl
bytewars.exe --json programa.bwl
```

Si se abre con doble clic (sin argumentos), ejecuta una demo incluida y espera a que pulses Enter.

---

## 9. Documentación y equipo

- Documentación web completa: [`public/documentacion.html`](public/documentacion.html).
- README completo descargable: [`public/downloads/README-BYTE-WARS.md`](public/downloads/README-BYTE-WARS.md).
- Documentación técnica: [`docs/tema6/README.md`](docs/tema6/README.md).
- Equipo: [`docs/tema6/grupo.md`](docs/tema6/grupo.md).
- Proceso: [`docs/tema6/proceso.md`](docs/tema6/proceso.md).
- Resultados: [`docs/tema6/resultados.md`](docs/tema6/resultados.md).
- Instalación y despliegue: [`INSTALACION.md`](INSTALACION.md).
- Despliegue en el servidor: [`deploy/README.md`](deploy/README.md).

**Integrantes:** Carlos Zachrisson · Karen Arauz.

---

## 10. Nota sobre los Temas 11 y 4

El portal original de los Temas 11 y 4 se conserva íntegro:

- Páginas: `public/tema11.html` y `public/tema4.html` (fuera del menú principal de esta entrega).
- Documentación anterior: `legacy/README-temas-11-4.md`, `legacy/INSTALACION-temas-11-4.md`, `legacy/documentacion-temas-11-4.html`, `legacy/index-temas-11-4.html`.
- Pruebas anteriores: `npm run test:legacy` (requiere `gcc`, `mingw-w64` y `emcc`).

No se borró ningún archivo del proyecto de la calculadora.
