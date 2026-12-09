/* Análisis semántico: tabla de símbolos, variables reservadas y builtins. */
#include "bytewars.h"

#include <stdio.h>
#include <string.h>

static const char *RESERVED[RV_COUNT] = {
    "health", "score", "enemies_left", "level", "shield", "ticks"
};

static const char *BUILTINS[BI_COUNT] = {
    "enemy_ahead", "enemy_left", "enemy_right", "random"
};

static int find_var(const BwCompile *c, const char *name) {
    for (int i = 0; i < c->var_count; i++) {
        if (strcmp(c->var_names[i], name) == 0) return i;
    }
    return -1;
}

static int add_var(BwCompile *c, const char *name, int readonly) {
    if (c->var_count >= BW_MAX_VARS) {
        bw_diag(c, BW_PHASE_SEMA, 0, 0, "Demasiadas variables (máximo %d)", BW_MAX_VARS);
        return -1;
    }
    int id = c->var_count++;
    size_t n = strlen(name);
    if (n >= BW_MAX_NAME) n = BW_MAX_NAME - 1;
    memcpy(c->var_names[id], name, n);
    c->var_names[id][n] = 0;
    c->var_readonly[id] = readonly;
    return id;
}

static void init_vars(BwCompile *c) {
    c->var_count = 0;
    for (int i = 0; i < RV_COUNT; i++) add_var(c, RESERVED[i], 1);
}

static int builtin_id(const char *name) {
    for (int i = 0; i < BI_COUNT; i++) {
        if (bw_equal_ci(name, BUILTINS[i])) return i;
    }
    return -1;
}

static void unresolved_var(BwCompile *c, const BwExpr *e) {
    const char *options[BW_MAX_VARS];
    for (int i = 0; i < c->var_count; i++) options[i] = c->var_names[i];
    int s = bw_suggest(e->name, options, c->var_count);
    if (s >= 0)
        bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                "Variable no definida '%s'. ¿Quiso decir '%s'?", e->name, options[s]);
    else
        bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                "Variable no definida '%s'. Usa SET para crearla antes de leerla.", e->name);
}

static int resolve_expr(BwCompile *c, BwExpr *e) {
    if (!e) return 0;
    switch (e->kind) {
        case AE_NUM:
        case AE_BOOL:
            return 1;
        case AE_VAR: {
            int id = find_var(c, e->name);
            if (id < 0) {
                unresolved_var(c, e);
                return 0;
            }
            e->var = id;
            return 1;
        }
        case AE_CALL: {
            int id = builtin_id(e->name);
            if (id < 0) {
                int s = bw_suggest(e->name, BUILTINS, BI_COUNT);
                if (s >= 0)
                    bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                            "Función desconocida '%s'. ¿Quiso decir '%s'?", e->name, BUILTINS[s]);
                else
                    bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                            "Función desconocida '%s'. Disponibles: enemy_ahead(), enemy_left(), enemy_right(), random(n)", e->name);
                return 0;
            }
            int expected = (id == BI_RANDOM) ? 1 : 0;
            if (e->argc != expected) {
                bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                        "'%s' espera %d argumento%s y recibió %d",
                        e->name, expected, expected == 1 ? "" : "s", e->argc);
                return 0;
            }
            if (e->a && !resolve_expr(c, e->a)) return 0;
            e->builtin = id;
            return 1;
        }
        case AE_UNARY:
            return resolve_expr(c, e->a);
        case AE_BINARY: {
            int ok = resolve_expr(c, e->a);
            ok = resolve_expr(c, e->b) && ok;
            if ((e->op == TK_SLASH || e->op == TK_PERCENT) &&
                e->b && e->b->kind == AE_NUM && e->b->num == 0) {
                bw_diag(c, BW_PHASE_SEMA, e->line, e->col,
                        "División entre cero: el divisor es 0");
                ok = 0;
            }
            return ok;
        }
        default:
            bw_diag(c, BW_PHASE_SEMA, e->line, e->col, "Expresión no válida");
            return 0;
    }
}

static int resolve_stmt(BwCompile *c, BwStmt *s) {
    int ok = 1;
    for (; s; s = s->next) {
        switch (s->kind) {
            case AS_BLOCK:
                ok = resolve_stmt(c, s->body) && ok;
                break;
            case AS_SET: {
                int id = find_var(c, s->name);
                if (id >= 0 && c->var_readonly[id]) {
                    bw_diag(c, BW_PHASE_SEMA, s->line, s->col,
                            "'%s' es una variable reservada y no se puede modificar", s->name);
                    ok = 0;
                } else if (id < 0) {
                    id = add_var(c, s->name, 0);
                    if (id < 0) ok = 0;
                }
                s->var = id;
                ok = resolve_expr(c, s->expr) && ok;
                break;
            }
            case AS_START:
            case AS_END:
            case AS_SHOOT:
            case AS_SHIELD:
            case AS_MOVE:
                break;
            case AS_WAIT:
            case AS_REPEAT:
            case AS_WHILE:
                ok = resolve_expr(c, s->expr) && ok;
                ok = resolve_stmt(c, s->body) && ok;
                break;
            case AS_IF:
                ok = resolve_expr(c, s->expr) && ok;
                ok = resolve_stmt(c, s->body) && ok;
                ok = resolve_stmt(c, s->els) && ok;
                break;
            case AS_EXPR:
                ok = resolve_expr(c, s->expr) && ok;
                break;
            default:
                bw_diag(c, BW_PHASE_SEMA, s->line, s->col, "Instrucción no válida");
                ok = 0;
                break;
        }
    }
    return ok;
}

int bw_sema(BwCompile *c) {
    init_vars(c);
    if (!c->program) return 0;
    int ok = resolve_stmt(c, c->program);
    return ok && c->diag_count == 0;
}
