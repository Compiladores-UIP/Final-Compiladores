/* Pruebas unitarias del núcleo de BYTE WARS. */
#include "bytewars.h"

#include <stdio.h>
#include <string.h>

static BwProgram prog;
static BwCompile comp;
static int failures = 0;

#define CHECK(cond) do { \
    if (!(cond)) { printf("  FALLO %s:%d: %s\n", __FILE__, __LINE__, #cond); failures++; } \
} while (0)

#define CHECK_STR(hay, needle) do { \
    if (!strstr((hay), (needle))) { \
        printf("  FALLO %s:%d: no se encontró '%s' en: %.200s\n", __FILE__, __LINE__, (needle), (hay)); \
        failures++; \
    } \
} while (0)

typedef struct {
    int moves[4];
    int shots;
    int shields;
    double ahead;
    double random_value;
} Fake;

static void f_move(void *ctx, int dir) { ((Fake *)ctx)->moves[dir]++; }
static void f_shoot(void *ctx) { ((Fake *)ctx)->shots++; }
static void f_shield(void *ctx) { ((Fake *)ctx)->shields++; }
static double f_builtin(void *ctx, int id, double arg, int argc) {
    (void)arg; (void)argc;
    Fake *f = (Fake *)ctx;
    if (id == BI_ENEMY_AHEAD) return f->ahead;
    if (id == BI_RANDOM) return f->random_value;
    return 0;
}
static int f_status(void *ctx) { (void)ctx; return 0; }

static int compile_ok(const char *src) {
    return bw_compile_source(src, &prog, &comp);
}

static void init_fake(BwVM *vm, Fake *f) {
    memset(f, 0, sizeof *f);
    BwHost h = { f, f_move, f_shoot, f_shield, f_builtin, f_status };
    bw_vm_init(vm, &prog, h);
    bw_vm_reset(vm);
}

static void run_all(BwVM *vm, int limit) {
    for (int i = 0; i < limit && (vm->status == VM_RUNNING || vm->status == VM_WAITING); i++)
        bw_vm_step(vm);
}

static int var_index(const BwVM *vm, const char *name) {
    for (int i = 0; i < vm->var_count; i++)
        if (strcmp(vm->vars[i].name, name) == 0) return i;
    return -1;
}

static double var_value(const BwVM *vm, const char *name) {
    int i = var_index(vm, name);
    return i >= 0 ? vm->vars[i].value : -99999;
}

static void test_lexer(void) {
    printf("lexer\n");
    CHECK(compile_ok("SET x 3\nMOVE RIGHT\nSHOOT\n"));
    CHECK(comp.token_count >= 7);
    CHECK(comp.tokens[0].type == TK_SET);
    CHECK(comp.tokens[1].type == TK_IDENT);
    CHECK(comp.tokens[2].type == TK_NUM);
    CHECK(comp.tokens[3].type == TK_MOVE);
    CHECK(comp.tokens[4].type == TK_RIGHT);
    CHECK(comp.tokens[5].type == TK_SHOOT);
    CHECK(comp.tokens[6].type == TK_EOF);
    CHECK(comp.tokens[2].num == 3);
}

static void test_parser(void) {
    printf("parser\n");
    const char *src =
        "START\n"
        "SET x 2 + 3 * 4\n"
        "IF x > 10 { SHOOT } ELSE { SHIELD }\n"
        "END\n";
    CHECK(compile_ok(src));
    CHECK(strstr(prog.ast_text, "BINARIO *") != NULL);
    CHECK(strstr(prog.ast_text, "IF") != NULL);
    CHECK(strstr(prog.ast_text, "ELSE") != NULL);
    CHECK(strstr(prog.ast_text, "BINARIO >") != NULL);
}

static void test_errors(void) {
    printf("errores por fase\n");
    CHECK(!compile_ok("SET x @"));
    CHECK(prog.failed_phase == BW_PHASE_LEX);
    CHECK_STR(prog.diags[0].msg, "Carácter no reconocido");

    CHECK(!compile_ok("SET x (1 + )"));
    CHECK(prog.failed_phase == BW_PHASE_PARSE);

    CHECK(!compile_ok("SET x y"));
    CHECK(prog.failed_phase == BW_PHASE_SEMA);
    CHECK_STR(prog.diags[0].msg, "Variable no definida");

    CHECK(!compile_ok("SET health 5"));
    CHECK(prog.failed_phase == BW_PHASE_SEMA);
    CHECK_STR(prog.diags[0].msg, "reservada");

    CHECK(!compile_ok("SET x 1 / 0"));
    CHECK(prog.failed_phase == BW_PHASE_SEMA);
    CHECK_STR(prog.diags[0].msg, "División entre cero");

    CHECK(!compile_ok("SET x foo()"));
    CHECK(prog.failed_phase == BW_PHASE_SEMA);
    CHECK_STR(prog.diags[0].msg, "Función desconocida");
}

static void test_codegen(void) {
    printf("codegen\n");
    CHECK(compile_ok("SET x 3"));
    CHECK(prog.ok);
    CHECK(prog.code_len >= 3);
    CHECK(prog.code[0].op == OP_PUSH);
    CHECK(prog.code[0].num == 3);
    CHECK(prog.code[1].op == OP_STORE);
    CHECK(prog.code[2].op == OP_HALT);
    CHECK_STR(prog.disasm, "PUSH");
    CHECK_STR(prog.disasm, "STORE");
    CHECK_STR(prog.disasm, "HALT");
}

static void test_vm_arithmetic(void) {
    printf("vm aritmética\n");
    CHECK(compile_ok("SET x 3\nSET y x * 2 + 1\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    run_all(&vm, 100);
    CHECK(vm.status == VM_HALTED);
    CHECK(var_value(&vm, "x") == 3);
    CHECK(var_value(&vm, "y") == 7);
}

static void test_vm_branches(void) {
    printf("vm if/else\n");
    CHECK(compile_ok("SET x 0\nIF 1 { SET x 7 } ELSE { SET x 9 }\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    run_all(&vm, 100);
    CHECK(var_value(&vm, "x") == 7);

    CHECK(compile_ok("SET x 0\nIF 0 { SET x 7 } ELSE { SET x 9 }\n"));
    init_fake(&vm, &f);
    run_all(&vm, 100);
    CHECK(var_value(&vm, "x") == 9);
}

static void test_vm_loops(void) {
    printf("vm repeat/while\n");
    CHECK(compile_ok("SET x 0\nREPEAT 3 { SET x x + 1 }\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    run_all(&vm, 200);
    CHECK(var_value(&vm, "x") == 3);

    CHECK(compile_ok("SET x 0\nWHILE x < 5 { SET x x + 1 }\n"));
    init_fake(&vm, &f);
    run_all(&vm, 300);
    CHECK(var_value(&vm, "x") == 5);
}

static void test_vm_runtime_error(void) {
    printf("vm error de ejecución\n");
    CHECK(compile_ok("SET z 0\nSET x 10 / z\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    run_all(&vm, 100);
    CHECK(vm.status == VM_ERROR);
    CHECK(vm.has_error);
    CHECK_STR(vm.error.msg, "División");
}

static void test_vm_wait(void) {
    printf("vm wait\n");
    CHECK(compile_ok("SET x 1\nWAIT 3\nSET x 2\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    bw_vm_step(&vm); /* PUSH 1 */
    bw_vm_step(&vm); /* STORE x */
    bw_vm_step(&vm); /* PUSH 3 */
    bw_vm_step(&vm); /* WAIT */
    CHECK(vm.status == VM_WAITING);
    CHECK(var_value(&vm, "x") == 1);
    bw_vm_step(&vm);
    CHECK(vm.wait_ticks == 2);
    bw_vm_step(&vm);
    bw_vm_step(&vm);
    CHECK(vm.status == VM_RUNNING);
    bw_vm_step(&vm); /* PUSH 2 */
    bw_vm_step(&vm); /* STORE x */
    CHECK(var_value(&vm, "x") == 2);
}

static void test_vm_actions(void) {
    printf("vm acciones y builtins\n");
    CHECK(compile_ok("SET x enemy_ahead()\nSHOOT\nSHIELD\nMOVE LEFT\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    f.ahead = 1;
    run_all(&vm, 100);
    CHECK(var_value(&vm, "x") == 1);
    CHECK(f.shots == 1);
    CHECK(f.shields == 1);
    CHECK(f.moves[2] == 1);
}

static void test_vm_budget(void) {
    printf("vm límite por tick\n");
    CHECK(compile_ok("SET x 0\nWHILE 1 { SET x x + 1 }\n"));
    BwVM vm; Fake f; init_fake(&vm, &f);
    bw_vm_tick(&vm, 50);
    CHECK(vm.status == VM_RUNNING);
    CHECK(vm.budget_hits == 1);
    CHECK(vm.steps >= 50);
}

static void test_game_bounds(void) {
    printf("juego límites\n");
    BwGame g;
    bw_game_init(&g, 1, 12345);
    CHECK(g.health == 100);
    CHECK(g.wave == 1);
    for (int i = 0; i < 100; i++) bw_game_move(&g, 2);
    CHECK(g.px >= 24.0 && g.px <= 24.001);
    for (int i = 0; i < 200; i++) bw_game_move(&g, 3);
    CHECK(g.px >= 455.999 && g.px <= 456.001);
    for (int i = 0; i < 100; i++) bw_game_move(&g, 0);
    CHECK(g.py >= 329.999 && g.py <= 330.001);
    for (int i = 0; i < 100; i++) bw_game_move(&g, 1);
    CHECK(g.py >= 603.999 && g.py <= 604.001);
}

static int alive_bullets(const BwGame *g) {
    int n = 0;
    for (int i = 0; i < BW_MAX_BULLETS; i++) if (g->bullets[i].alive) n++;
    return n;
}

static void test_game_actions(void) {
    printf("juego disparo/escudo\n");
    BwGame g;
    bw_game_init(&g, 1, 12345);
    CHECK(alive_bullets(&g) == 0);
    bw_game_shoot(&g);
    CHECK(alive_bullets(&g) == 1);
    bw_game_shoot(&g);
    CHECK(alive_bullets(&g) == 1);
    for (int i = 0; i < 8; i++) bw_game_tick(&g);
    bw_game_shoot(&g);
    CHECK(alive_bullets(&g) >= 1);
    bw_game_shield(&g);
    CHECK(g.shield_ticks > 0);
    CHECK(g.shield_cooldown > 0);
}

static void test_game_determinism(void) {
    printf("juego determinista\n");
    BwGame a, b;
    bw_game_init(&a, 1, 777);
    bw_game_init(&b, 1, 777);
    for (int i = 0; i < 180; i++) { bw_game_tick(&a); bw_game_tick(&b); }
    int ia = -1, ib = -1;
    for (int i = 0; i < BW_MAX_ENEMIES; i++) if (a.enemies[i].alive) { ia = i; break; }
    for (int i = 0; i < BW_MAX_ENEMIES; i++) if (b.enemies[i].alive) { ib = i; break; }
    CHECK(ia >= 0 && ib >= 0);
    if (ia >= 0 && ib >= 0) {
        CHECK(a.enemies[ia].x == b.enemies[ib].x);
        CHECK(a.enemies[ia].y == b.enemies[ib].y);
        CHECK(a.enemies[ia].hp == b.enemies[ib].hp);
        CHECK(a.enemies[ia].type == b.enemies[ib].type);
    }
    CHECK(a.health == b.health);
    CHECK(a.score == b.score);
}

static const char *SAMPLE =
    "// Estrategia básica\n"
    "START\n"
    "SET speed 3\n"
    "REPEAT 5 {\n"
    "  MOVE RIGHT\n"
    "  SHOOT\n"
    "  WAIT 10\n"
    "}\n"
    "WHILE enemy_ahead() {\n"
    "  IF health < 30 {\n"
    "    SHIELD\n"
    "  } ELSE {\n"
    "    SHOOT\n"
    "    MOVE UP\n"
    "  }\n"
    "}\n"
    "END\n";

static void test_sample(void) {
    printf("programa de ejemplo\n");
    CHECK(compile_ok(SAMPLE));
    CHECK(prog.ok);
    CHECK(prog.failed_phase == BW_PHASE_NONE);
    CHECK(prog.code_len > 20);
    int has_repeat = 0, has_call = 0, has_jz = 0, has_halt = 0;
    for (int i = 0; i < prog.code_len; i++) {
        if (prog.code[i].op == OP_REPEAT_START) has_repeat = 1;
        if (prog.code[i].op == OP_CALL && prog.code[i].arg == BI_ENEMY_AHEAD) has_call = 1;
        if (prog.code[i].op == OP_JZ) has_jz = 1;
        if (prog.code[i].op == OP_HALT) has_halt = 1;
    }
    CHECK(has_repeat);
    CHECK(has_call);
    CHECK(has_jz);
    CHECK(has_halt);
    CHECK_STR(prog.disasm, "REPEAT_START");
    CHECK_STR(prog.disasm, "CALL");
    CHECK_STR(prog.ast_text, "REPEAT");
    CHECK_STR(prog.ast_text, "WHILE");
    CHECK_STR(prog.ast_text, "IF");
    CHECK_STR(prog.ast_text, "ELSE");
}

static void test_json(void) {
    printf("json\n");
    CHECK(compile_ok(SAMPLE));
    static char cj[BW_MAX_JSON];
    bw_compile_json(&prog, &comp, cj, sizeof cj);
    CHECK_STR(cj, "\"ok\":1");
    CHECK_STR(cj, "\"tokens\"");
    CHECK_STR(cj, "\"code\"");
    CHECK_STR(cj, "\"astText\"");

    BwGame g;
    BwVM vm;
    Fake f;
    bw_game_init(&g, 1, 12345);
    BwHost h = { &f, f_move, f_shoot, f_shield, f_builtin, f_status };
    bw_vm_init(&vm, &prog, h);
    bw_vm_reset(&vm);
    static char fj[BW_MAX_FRAME_JSON];
    bw_frame_json(&vm, &g, fj, sizeof fj);
    CHECK_STR(fj, "\"vm\"");
    CHECK_STR(fj, "\"game\"");
    CHECK_STR(fj, "\"health\"");
}

int main(void) {
    printf("== Pruebas de BYTE WARS ==\n");
    test_lexer();
    test_parser();
    test_errors();
    test_codegen();
    test_vm_arithmetic();
    test_vm_branches();
    test_vm_loops();
    test_vm_runtime_error();
    test_vm_wait();
    test_vm_actions();
    test_vm_budget();
    test_game_bounds();
    test_game_actions();
    test_game_determinism();
    test_sample();
    test_json();
    if (failures) {
        printf("\n%d prueba(s) fallaron.\n", failures);
        return 1;
    }
    printf("\nTodas las pruebas pasaron.\n");
    return 0;
}
