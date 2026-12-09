# BYTE WARS — Documentación técnica

**Tema 6 · Mini máquina virtual y bytecode**
Universidad Interamericana de Panamá · Materia: Compiladores

Este documento describe el núcleo implementado en `bytewars/`. La versión web completa está en [`public/documentacion.html`](../../public/documentacion.html).

## 1. Objetivo

Construir un compilador y una máquina virtual reales, escritos en C, que controlen un juego 2D. El jugador escribe un programa en BWL; el compilador genera bytecode; la VM lo ejecuta; el juego reacciona.

## 2. Arquitectura

```
BWL → lexer.c → parser.c → sema.c → codegen.c → bytecode → vm.c → game.c
                                      │
                                      ├── wasm_api.c → Emscripten → navegador
                                      └── cli.c → gcc/mingw → CLI y .exe
```

La VM recibe un `BwHost` con callbacks; no conoce el juego directamente. El juego es determinista y usa un PRNG xorshift32 con semilla fija. La interfaz consume snapshots JSON generados en C.

## 3. Archivos

| Archivo | Responsabilidad |
|---|---|
| `include/bytewars.h` | API, límites, estructuras y enums |
| `src/lexer.c` | Tokens, palabras clave, números, comentarios, errores léxicos |
| `src/parser.c` | Descenso recursivo, AST y errores sintácticos |
| `src/sema.c` | Tabla de símbolos, variables reservadas, builtins y validaciones |
| `src/codegen.c` | AST → bytecode, parcheo de saltos, desensamblador |
| `src/compiler.c` | Orquesta las fases y conserva diagnósticos |
| `src/vm.c` | VM de pila, PC, bucles, WAIT y errores de ejecución |
| `src/game.c` | Naves, balas, escudo, oleadas, colisiones y builtins |
| `src/json.c` | Serialización de compilación, VM y juego |
| `src/wasm_api.c` | Exports de Emscripten |
| `src/cli.c` | Runner nativo de consola |
| `tests/test_bytewars.c` | Pruebas unitarias |
| `examples/*.bwl` | Programas de ejemplo |

## 4. Lenguaje BWL

```bwl
START
SET speed 3
REPEAT 5 {
  MOVE RIGHT
  SHOOT
  WAIT 10
}
WHILE enemy_ahead() {
  IF health < 30 { SHIELD } ELSE { SHOOT MOVE UP }
}
END
```

### Gramática

```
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

### Variables y builtins

- Reservadas de solo lectura: `health`, `score`, `enemies_left`, `level`, `shield`, `ticks`.
- Usuario: se crean con `SET`; deben existir antes de leerse.
- Builtins: `enemy_ahead()`, `enemy_left()`, `enemy_right()`, `random(n)`.

### Límites

Fuente 16 KB; 2048 tokens; 2048 nodos AST; 2048 instrucciones; 64 variables; 256 valores de pila; profundidad 64; `WAIT` 0–600; 10 000 iteraciones por `REPEAT`; 200 instrucciones de VM por tick.

## 5. Bytecode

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
| `PUSH` | número | +1 | Constante |
| `LOAD` / `STORE` | variable | +1 / −1 | Variable |
| `ADD SUB MUL DIV MOD` | — | −1 | Aritmética |
| `NEG NOT` | — | 0 | Negación |
| `LT GT LE GE EQ NE` | — | −1 | Comparación |
| `AND OR` | — | −1 | Lógica |
| `JMP JZ JNZ` | dirección | 0 / −1 | Salto |
| `CALL` | builtin | variable | Función integrada |
| `MOVE_* SHOOT SHIELD` | — | 0 | Acción del juego |
| `WAIT` | — | −1 | Espera n ticks |
| `REPEAT_START / REPEAT_END` | dirección | −1 / 0 | Bucle contado |
| `HALT` | — | 0 | Fin |

## 6. VM

- Pila de 256 valores; PC; variables; pila de bucles.
- `WAIT n` deja la VM esperando n ticks.
- `REPEAT_START` guarda el contador; `REPEAT_END` lo decrementa.
- Al llegar a `HALT`/`END`, el programa se reinicia tras 30 ticks.
- Errores: pila vacía, división entre cero, variable inválida, salto inválido, opcode desconocido, presupuesto excedido.
- Presupuesto de 200 instrucciones por tick para evitar bloqueos.

## 7. Juego

- Área 480 × 640; nave en la parte inferior con límites.
- Disparo y escudo con recarga.
- Enemigos explorador, cazador y tanque; descienden, oscilan y disparan.
- Salud 100; daño por impactos y por enemigos que cruzan la línea.
- Tres oleadas por nivel; victoria al limpiarlas; derrota si la salud llega a 0.
- Determinismo con xorshift32 y semilla fija.

## 8. API de WebAssembly

| Export | Uso |
|---|---|
| `bw_compile(source)` | Compila y devuelve 1/0 |
| `bw_get_compile_json()` | Tokens, AST, bytecode, variables y errores |
| `bw_start(level, seed)` | Inicializa juego y VM |
| `bw_update(dt_ms)` | Avanza el juego y la VM |
| `bw_step()` | Ejecuta una instrucción |
| `bw_get_frame_json()` | Estado de VM y juego |
| `bw_reset()` | Reinicia la partida |
| `bw_set_paused(p)` | Pausa o reanuda |
| `bw_get_status()` | Estado de la VM |
| `bw_get_level()` | Nivel actual |

## 9. Juego a pantalla completa (PC y móvil)

Al pulsar **Compilar y ejecutar**, el juego se abre en un panel fijo a pantalla completa tanto en PC como en móvil, precedido por una cuenta regresiva **3 · 2 · 1**. Incluye:

- Canvas del juego y HUD (salud, escudo, score, nivel).
- Instrucción actual, PC y ticks.
- Botones de pausa, paso a paso, reinicio y volver al editor.
- Botón flotante **Ver juego / Ver resultado** en móvil cuando el panel está cerrado.

El panel bloquea el scroll del documento mientras está abierto y se cierra con `Esc` o con el botón de volver. Si se cierra durante la cuenta regresiva, la partida se cancela.

## 10. Tema claro/oscuro

El portal incluye un botón sol/luna en la barra superior. El tema se guarda en `localStorage` (`bytewars.theme.v1`); si no hay preferencia guardada, se usa `prefers-color-scheme`. El tema claro redefine las variables `--bw-*` y los componentes principales (paneles, editor, tablas, documentación y pantalla completa). El canvas del juego permanece oscuro para conservar el contraste del espacio y los láseres.

## 11. Construcción y pruebas

```bash
npm run build:bytewars
npm start
npm test
make -C bytewars test
```

Ver [`INSTALACION.md`](../../INSTALACION.md) para requisitos, Docker y solución de problemas.

## 10. Equipo

Carlos Zachrisson · Karen Arauz.
