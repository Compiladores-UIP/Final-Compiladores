/* Runner nativo de BYTE WARS: compila, desensambla y simula sin navegador.
 * Uso:
 *   bytewars_cli [--ticks N] [--seed N] [--level N] [--quiet] [--json] [--frame] archivo.bwl
 */
#include "bytewars.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static BwProgram program;
static BwCompile compiler;
static BwVM vm;
static BwGame game;
static uint32_t seed = 12345;
static int level = 1;

/* Demo incluida para que el .exe haga algo al abrirse con doble clic. */
static const char *DEMO_SRC =
    "// Demo incluida en bytewars.exe\n"
    "START\n"
    "REPEAT 4 { SHOOT WAIT 8 MOVE RIGHT }\n"
    "REPEAT 4 { SHOOT WAIT 8 MOVE LEFT }\n"
    "WHILE health > 0 {\n"
    "  IF enemy_ahead() { SHOOT }\n"
    "  WAIT 3\n"
    "}\n"
    "END\n";

static void pause_if_windows(void) {
#ifdef _WIN32
    printf("\nPresiona Enter para salir...");
    fflush(stdout);
    getchar();
#endif
}

static void h_move(void *ctx, int dir) { bw_game_move((BwGame *)ctx, dir); }
static void h_shoot(void *ctx) { bw_game_shoot((BwGame *)ctx); }
static void h_shield(void *ctx) { bw_game_shield((BwGame *)ctx); }
static double h_builtin(void *ctx, int id, double arg, int argc) {
    return bw_game_builtin((BwGame *)ctx, id, arg, argc);
}
static int h_status(void *ctx) { return bw_game_status((BwGame *)ctx); }

static void sync_reserved(BwVM *v, BwGame *g) {
    bw_vm_set_reserved(v, RV_HEALTH, g->health);
    bw_vm_set_reserved(v, RV_SCORE, g->score);
    bw_vm_set_reserved(v, RV_ENEMIES_LEFT, g->alive_enemies);
    bw_vm_set_reserved(v, RV_LEVEL, g->level);
    bw_vm_set_reserved(v, RV_SHIELD, g->shield_ticks > 0 ? 1 : 0);
    bw_vm_set_reserved(v, RV_TICKS, g->ticks);
}

static char *read_file(const char *path, size_t *out_len) {
    FILE *f = fopen(path, "rb");
    if (!f) return NULL;
    if (fseek(f, 0, SEEK_END) != 0) { fclose(f); return NULL; }
    long n = ftell(f);
    if (n < 0) { fclose(f); return NULL; }
    if (n > BW_MAX_SOURCE) n = BW_MAX_SOURCE;
    rewind(f);
    char *buf = (char *)malloc((size_t)n + 1);
    if (!buf) { fclose(f); return NULL; }
    size_t got = fread(buf, 1, (size_t)n, f);
    buf[got] = 0;
    fclose(f);
    if (out_len) *out_len = got;
    return buf;
}

static void print_diags(const BwProgram *p) {
    for (int i = 0; i < p->diag_count; i++) {
        const BwDiag *d = &p->diags[i];
        fprintf(stderr, "[%s] línea %d, col %d: %s\n",
                bw_phase_name(d->phase), d->line, d->col, d->msg);
    }
}

int main(int argc, char **argv) {
    const char *path = NULL;
    int ticks = 900;
    int quiet = 0, json = 0, frame = 0, demo = 0;

    for (int i = 1; i < argc; i++) {
        if (!strcmp(argv[i], "--ticks") && i + 1 < argc) ticks = atoi(argv[++i]);
        else if (!strcmp(argv[i], "--seed") && i + 1 < argc) seed = (uint32_t)strtoul(argv[++i], NULL, 10);
        else if (!strcmp(argv[i], "--level") && i + 1 < argc) level = atoi(argv[++i]);
        else if (!strcmp(argv[i], "--quiet")) quiet = 1;
        else if (!strcmp(argv[i], "--json")) json = 1;
        else if (!strcmp(argv[i], "--frame")) frame = 1;
        else if (!strcmp(argv[i], "--demo")) demo = 1;
        else if (!strcmp(argv[i], "--help") || !strcmp(argv[i], "-h")) {
            printf("Uso: bytewars_cli [--ticks N] [--seed N] [--level N] [--quiet] [--json] [--frame] archivo.bwl\n");
            return 0;
        } else if (argv[i][0] == '-') {
            fprintf(stderr, "Opción desconocida: %s\n", argv[i]);
            return 2;
        } else {
            path = argv[i];
        }
    }

    char *src = NULL;
    if (!path || demo) {
        src = (char *)DEMO_SRC;
        demo = 1;
        if (!quiet) printf("No se indicó archivo: ejecutando la demo incluida.\n\n");
    } else {
        size_t len = 0;
        src = read_file(path, &len);
        if (!src) {
            fprintf(stderr, "No se pudo leer %s\n", path);
            if (demo) pause_if_windows();
            return 2;
        }
    }

    int ok = bw_compile_source(src, &program, &compiler);
    if (!demo) free(src);
    if (!ok) {
        print_diags(&program);
        if (json) {
            static char cj[BW_MAX_JSON];
            bw_compile_json(&program, &compiler, cj, sizeof cj);
            printf("%s\n", cj);
        }
        if (demo) pause_if_windows();
        return 1;
    }

    if (json) {
        static char cj[BW_MAX_JSON];
        bw_compile_json(&program, &compiler, cj, sizeof cj);
        printf("%s\n", cj);
        if (demo) pause_if_windows();
        return 0;
    }

    if (!quiet) {
        printf("BYTE WARS %s — %s\n\n", BW_VERSION, demo ? "demo incluida" : path);
        printf("%s\n", program.disasm);
    }

    bw_game_init(&game, level, seed);
    BwHost host = { &game, h_move, h_shoot, h_shield, h_builtin, h_status };
    bw_vm_init(&vm, &program, host);
    bw_vm_reset(&vm);
    sync_reserved(&vm, &game);

    if (!quiet) printf("Simulando %d ticks (nivel %d, semilla %u)...\n", ticks, level, seed);

    for (int t = 0; t < ticks; t++) {
        bw_game_tick(&game);
        sync_reserved(&vm, &game);
        if (!game.game_over) bw_vm_tick(&vm, BW_VM_BUDGET);
        sync_reserved(&vm, &game);
        if (game.game_over) {
            vm.status = game.game_over == 1 ? VM_VICTORY : VM_DEFEAT;
            break;
        }
        if (!quiet && (t + 1) % 60 == 0) {
            printf("t=%4d  hp=%3d  score=%4d  wave=%d  enemigos=%2d  pc=%4d  vm=%s\n",
                   t + 1, game.health, game.score, game.wave, game.alive_enemies,
                   vm.pc, bw_status_name(vm.status));
        }
    }

    if (!quiet) {
        printf("\nResultado: %s\n", bw_status_name(vm.status));
        printf("Salud: %d  Puntuación: %d  Oleada: %d  Ticks: %ld\n",
               game.health, game.score, game.wave, vm.ticks);
        printf("Instrucciones ejecutadas: %ld  Veces al límite por tick: %d\n",
               vm.steps, vm.budget_hits);
        if (vm.has_error) printf("Error de ejecución: línea %d: %s\n", vm.error.line, vm.error.msg);
    }

    if (frame) {
        static char fj[BW_MAX_FRAME_JSON];
        bw_frame_json(&vm, &game, fj, sizeof fj);
        printf("%s\n", fj);
    }
    if (demo) pause_if_windows();
    return 0;
}
