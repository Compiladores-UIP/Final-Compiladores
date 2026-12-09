# Instalación y despliegue

Guía para instalar, ejecutar y desplegar el portal de mini-compiladores (Tema 11 + Tema 4). Para la descripción del proyecto y de cada compilador, ver [README.md](README.md).

Dos mini-compiladores que trabajan en conjunto:

```
texto .calc ──► [Tema 11] léxico → sintáctico → semántico ──► XML / JSON
XML ──► [Tema 4] validación → layout → código C ──┬─► mingw-w64 ──► calc.exe (Windows, sin dependencias)
                                                  └─► emscripten ──► navegador
```

## Ejecutar
Requisitos: Node 18+, `x86_64-w64-mingw32-gcc`, `gcc` y `emcc`.

    npm start        # http://localhost:3000   (PORT=xxxx para cambiar)
    npm test

## Estructura
- `server/config-compiler.js` — Tema 11: lexer, parser, análisis semántico, generador XML/JSON.
- `server/calc-builder.js` — Tema 4: lee el XML, arma los botones, genera `config.h`, compila `.exe` y WASM.
- `server/expr-compiler.js` — Tema 4: compilador de expresiones `10 + 5 * 2` → tokens → AST → código de 3 direcciones → C → `.exe` de consola.
- `server/templates/` — motor de cálculo en C (`engine.h`), ventana Win32, glue WASM y página web.
- `public/` — landing pages (`tema11.html`, `tema4.html`).

## Seguridad
El texto del usuario nunca se pega crudo en el código C: los valores se validan (enteros, `#rrggbb`, listas cerradas)
y los textos se emiten como `\uXXXX`. Las compilaciones viven en `builds/` y se borran a las 2 horas.

## Despliegue con Docker + Traefik
Sirve `https://compiladores.zachrissondev.com` (el contenedor escucha en el 3000 interno; no publica puertos).

    docker compose up -d --build

Supone un Traefik ya corriendo con la red externa `traefik`, el entrypoint `websecure` y el resolver `letsencrypt`.
Si en tu Traefik se llaman distinto, copia `.env.example` a `.env` y cambia los valores. El DNS de
`compiladores.zachrissondev.com` debe apuntar al servidor.
