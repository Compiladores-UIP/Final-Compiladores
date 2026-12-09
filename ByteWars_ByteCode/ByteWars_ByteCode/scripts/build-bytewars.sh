#!/usr/bin/env bash
# Compila el núcleo de BYTE WARS a WebAssembly (Emscripten) y a binarios nativos.
# Uso: ./scripts/build-bytewars.sh [--wasm-only|--native-only]
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BW="$ROOT/bytewars"
OUT="$ROOT/public/wasm"
DIST="$ROOT/dist"
MODE="${1:-all}"

CORE=(
  "$BW/src/util.c" "$BW/src/lexer.c" "$BW/src/parser.c" "$BW/src/sema.c"
  "$BW/src/codegen.c" "$BW/src/compiler.c" "$BW/src/vm.c" "$BW/src/game.c"
  "$BW/src/json.c"
)

mkdir -p "$OUT" "$DIST" "$ROOT/public/downloads"

build_wasm() {
  if ! command -v emcc >/dev/null 2>&1; then
    echo "ERROR: emcc no está instalado. Instala Emscripten o usa la imagen Docker." >&2
    exit 1
  fi
  echo "→ Compilando WebAssembly con emcc…"
  emcc "${CORE[@]}" "$BW/src/wasm_api.c" \
    -I"$BW/include" -std=c99 -O2 \
    -sMODULARIZE=1 \
    -sEXPORT_NAME=ByteWarsModule \
    -sALLOW_MEMORY_GROWTH=1 \
    -sENVIRONMENT=web \
    -sFILESYSTEM=0 \
    -sASSERTIONS=0 \
    -sEXPORTED_FUNCTIONS='["_bw_compile","_bw_get_compile_json","_bw_start","_bw_update","_bw_step","_bw_get_frame_json","_bw_reset","_bw_set_paused","_bw_get_status","_bw_get_level","_malloc","_free"]' \
    -sEXPORTED_RUNTIME_METHODS='["ccall","cwrap","UTF8ToString"]' \
    -o "$OUT/bytewars.js"
  echo "   $OUT/bytewars.js"
  echo "   $OUT/bytewars.wasm"
}

build_native() {
  if ! command -v gcc >/dev/null 2>&1; then
    echo "   (gcc no disponible: se omiten los binarios nativos)"
    return
  fi
  echo "→ Compilando CLI nativo con gcc…"
  gcc -std=c99 -O2 -Wall -Wextra -I"$BW/include" \
    "${CORE[@]}" "$BW/src/cli.c" -lm -o "$DIST/bytewars_cli"
  cp "$DIST/bytewars_cli" "$ROOT/public/downloads/bytewars_cli"
  echo "   $DIST/bytewars_cli"

  if command -v x86_64-w64-mingw32-gcc >/dev/null 2>&1; then
    echo "→ Compilando bytewars.exe para Windows con mingw-w64…"
    x86_64-w64-mingw32-gcc -std=c99 -O2 -s -static -I"$BW/include" \
      "${CORE[@]}" "$BW/src/cli.c" -lm -o "$DIST/bytewars.exe"
    cp "$DIST/bytewars.exe" "$ROOT/public/downloads/bytewars.exe"
    echo "   $DIST/bytewars.exe"
  else
    echo "   (mingw-w64 no disponible: se omite bytewars.exe)"
  fi
}

case "$MODE" in
  --wasm-only) build_wasm ;;
  --native-only) build_native ;;
  *) build_wasm; build_native ;;
esac
