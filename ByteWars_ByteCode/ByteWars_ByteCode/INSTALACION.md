# Instalación y despliegue — BYTE WARS

Guía para construir, ejecutar y desplegar el Tema 6 (BYTE WARS). Para la descripción del proyecto, el lenguaje y la arquitectura, ver [README.md](README.md) y [public/documentacion.html](public/documentacion.html).

## Requisitos

| Herramienta | Uso | ¿Obligatoria? |
|---|---|---|
| Node.js 18+ | Servidor HTTP y scripts | Sí |
| gcc | CLI nativo de pruebas | Recomendada |
| Emscripten (`emcc`) | Compilar C a WebAssembly | Sí para la versión web |
| mingw-w64 | Generar `bytewars.exe` | Opcional |
| make | Objetivos del Makefile | Recomendada |

En Ubuntu 24.04:

```bash
sudo apt-get update
sudo apt-get install -y nodejs gcc libc6-dev mingw-w64 emscripten make
```

## Construir y ejecutar

```bash
# 1. Construir el núcleo
npm run build:bytewars

# 2. Arrancar el portal
npm start
# → http://localhost:3000
```

`npm start` ejecuta `prestart`, que construye el WASM si falta. Si `emcc` no está instalado, el servidor arranca igual y la página muestra un aviso con el comando que falta.

### Puertos

```bash
PORT=4100 npm start
```

### Builds individuales

```bash
npm run build:wasm      # solo public/wasm/bytewars.js + .wasm
npm run build:native    # solo bytewars_cli y bytewars.exe
```

## Pruebas

```bash
npm test                # unitarias C + integración con el CLI
npm run test:legacy     # pruebas de los Temas 11 y 4 (proyecto anterior)
```

También se puede trabajar directamente en el núcleo:

```bash
make -C bytewars test
make -C bytewars cli
make -C bytewars asan    # AddressSanitizer + UBSan
```

## Ejecutar el runner nativo

```bash
./bytewars/build/bytewars_cli bytewars/examples/basico.bwl
./bytewars/build/bytewars_cli --ticks 900 --seed 12345 --level 1 --frame bytewars/examples/basico.bwl
./bytewars/build/bytewars_cli --json bytewars/examples/basico.bwl
```

En Windows:

```bat
bytewars.exe examples\basico.bwl
```

Si se abre con doble clic, el `.exe` ejecuta una demo incluida y espera a que pulses Enter.

## Despliegue con Docker + Traefik

El `Dockerfile` instala Node, gcc, mingw-w64 y Emscripten, y compila el WASM durante el build.

```bash
docker compose up -d --build
```

El contenedor escucha en el puerto 3000 y se publica en `https://compiladores.zachrissondev.com` mediante Traefik. Supone una red externa `traefik`, el entrypoint `websecure` y el resolver `letsencrypt`. Si los nombres cambian, copia `.env.example` a `.env` y ajusta los valores.

## Problemas comunes

| Síntoma | Causa / solución |
|---|---|
| «No se encontró el módulo WebAssembly» | Ejecuta `npm run build:bytewars` y recarga. |
| Error al cargar el `.wasm` | Abre la página por HTTP (`npm start`), no con `file://`. |
| `emcc: command not found` | Instala Emscripten o usa la imagen Docker. |
| No se genera `bytewars.exe` | Instala `mingw-w64`; el resto del proyecto funciona sin él. |
| El puerto 3000 está ocupado | Usa `PORT=4100 npm start`. |
| `make: command not found` | Instala `make` o ejecuta las pruebas del CLI con el build de Docker. |

## Temas 11 y 4

El proyecto anterior se conserva y no se elimina. Sus páginas siguen en `public/tema11.html` y `public/tema4.html`, y su documentación está en `legacy/`. Para esta entrega solo el Tema 6 aparece en el menú principal.

- Documentación anterior: `legacy/README-temas-11-4.md`.
- Instalación anterior: `legacy/INSTALACION-temas-11-4.md`.
- Pruebas anteriores: `npm run test:legacy`.
