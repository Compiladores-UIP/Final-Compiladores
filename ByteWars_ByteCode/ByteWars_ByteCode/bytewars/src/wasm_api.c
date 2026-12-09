/* Puente WebAssembly: exports que consume la interfaz web. */
#include <emscripten.h>

#include "bytewars.h"

static BwProgram g_program;
static BwCompile g_compiler;
static BwVM g_vm;
static BwGame g_game;
static char g_compile_json[BW_MAX_JSON];
static char g_frame_json[BW_MAX_FRAME_JSON];
static int g_started = 0;
static int g_paused = 0;
static int g_level = 1;
static uint32_t g_seed = 12345;
static double g_accum = 0.0;

static void h_move(void *ctx, int dir) { bw_game_move((BwGame *)ctx, dir); }
static void h_shoot(void *ctx) { bw_game_shoot((BwGame *)ctx); }
static void h_shield(void *ctx) { bw_game_shield((BwGame *)ctx); }
static double h_builtin(void *ctx, int id, double arg, int argc) {
    return bw_game_builtin((BwGame *)ctx, id, arg, argc);
}
static int h_status(void *ctx) { return bw_game_status((BwGame *)ctx); }

static void sync_reserved(BwVM *vm, BwGame *g) {
    bw_vm_set_reserved(vm, RV_HEALTH, g->health);
    bw_vm_set_reserved(vm, RV_SCORE, g->score);
    bw_vm_set_reserved(vm, RV_ENEMIES_LEFT, g->alive_enemies);
    bw_vm_set_reserved(vm, RV_LEVEL, g->level);
    bw_vm_set_reserved(vm, RV_SHIELD, g->shield_ticks > 0 ? 1 : 0);
    bw_vm_set_reserved(vm, RV_TICKS, g->ticks);
}

static void build_frame(void) {
    bw_frame_json(&g_vm, &g_game, g_frame_json, sizeof g_frame_json);
}

EMSCRIPTEN_KEEPALIVE int bw_compile(const char *source) {
    int ok = bw_compile_source(source ? source : "", &g_program, &g_compiler);
    bw_compile_json(&g_program, &g_compiler, g_compile_json, sizeof g_compile_json);
    g_started = 0;
    return ok;
}

EMSCRIPTEN_KEEPALIVE const char *bw_get_compile_json(void) {
    return g_compile_json;
}

EMSCRIPTEN_KEEPALIVE int bw_start(int level, int seed) {
    if (!g_program.ok) return 0;
    g_level = level < 1 ? 1 : (level > 3 ? 3 : level);
    g_seed = (uint32_t)seed;
    bw_game_init(&g_game, g_level, g_seed);
    BwHost host = { &g_game, h_move, h_shoot, h_shield, h_builtin, h_status };
    bw_vm_init(&g_vm, &g_program, host);
    bw_vm_reset(&g_vm);
    sync_reserved(&g_vm, &g_game);
    g_started = 1;
    g_paused = 0;
    g_accum = 0.0;
    build_frame();
    return 1;
}

EMSCRIPTEN_KEEPALIVE int bw_update(double dt_ms) {
    if (!g_started) return VM_READY;
    if (g_paused) return g_vm.status;
    if (dt_ms < 0) dt_ms = 0;
    if (dt_ms > 100) dt_ms = 100;
    g_accum += dt_ms;
    int guard = 0;
    while (g_accum >= 16.6667 && guard < 4) {
        bw_game_tick(&g_game);
        sync_reserved(&g_vm, &g_game);
        if (g_game.game_over) {
            g_vm.status = g_game.game_over == 1 ? VM_VICTORY : VM_DEFEAT;
        } else {
            bw_vm_tick(&g_vm, BW_VM_BUDGET);
        }
        sync_reserved(&g_vm, &g_game);
        g_accum -= 16.6667;
        guard++;
    }
    build_frame();
    return g_vm.status;
}

EMSCRIPTEN_KEEPALIVE int bw_step(void) {
    if (!g_started) return VM_READY;
    bw_vm_step(&g_vm);
    sync_reserved(&g_vm, &g_game);
    build_frame();
    return g_vm.status;
}

EMSCRIPTEN_KEEPALIVE const char *bw_get_frame_json(void) {
    if (!g_started) {
        /* Aún sin partida: devuelve un frame con la VM y un juego en cero. */
        BwGame empty;
        bw_game_init(&empty, g_level, g_seed);
        bw_frame_json(&g_vm, &empty, g_frame_json, sizeof g_frame_json);
        return g_frame_json;
    }
    build_frame();
    return g_frame_json;
}

EMSCRIPTEN_KEEPALIVE int bw_reset(void) {
    return bw_start(g_level, (int)g_seed);
}

EMSCRIPTEN_KEEPALIVE void bw_set_paused(int paused) {
    g_paused = paused ? 1 : 0;
}

EMSCRIPTEN_KEEPALIVE int bw_get_status(void) {
    return g_vm.status;
}

EMSCRIPTEN_KEEPALIVE int bw_get_level(void) {
    return g_level;
}
