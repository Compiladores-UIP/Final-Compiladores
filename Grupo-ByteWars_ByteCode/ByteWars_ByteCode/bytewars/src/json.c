/* Serialización JSON del compilador, la VM y el juego. */
#include "bytewars.h"

#include <stdarg.h>
#include <stdio.h>
#include <string.h>

typedef struct {
    char *buf;
    size_t cap;
    size_t len;
    int over;
} JW;

static void jw_init(JW *w, char *buf, size_t cap) {
    w->buf = buf;
    w->cap = cap;
    w->len = 0;
    w->over = 0;
    if (cap) buf[0] = 0;
}

static void jw_raw(JW *w, const char *s) {
    if (!w->buf || w->over) return;
    size_t n = strlen(s);
    if (w->len + n + 1 >= w->cap) {
        if (w->cap) w->buf[w->len < w->cap ? w->len : w->cap - 1] = 0;
        w->over = 1;
        return;
    }
    memcpy(w->buf + w->len, s, n);
    w->len += n;
    w->buf[w->len] = 0;
}

static void jw_printf(JW *w, const char *fmt, ...) {
    char tmp[512];
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(tmp, sizeof tmp, fmt, ap);
    va_end(ap);
    jw_raw(w, tmp);
}

static void jw_esc(JW *w, const char *s) {
    jw_raw(w, "\"");
    if (!s) s = "";
    for (const unsigned char *p = (const unsigned char *)s; *p; p++) {
        switch (*p) {
            case '"': jw_raw(w, "\\\""); break;
            case '\\': jw_raw(w, "\\\\"); break;
            case '\n': jw_raw(w, "\\n"); break;
            case '\r': jw_raw(w, "\\r"); break;
            case '\t': jw_raw(w, "\\t"); break;
            default:
                if (*p < 0x20) jw_printf(w, "\\u%04x", *p);
                else {
                    char one[2] = { (char)*p, 0 };
                    jw_raw(w, one);
                }
                break;
        }
    }
    jw_raw(w, "\"");
}

static int finite_num(double v) {
    return v == v && v <= 1e308 && v >= -1e308;
}

static void jw_num(JW *w, double v) {
    if (!finite_num(v)) jw_raw(w, "0");
    else jw_printf(w, "%.6g", v);
}


static void code_operand(const BwProgram *p, const BwInstr *in, char *buf, size_t n) {
    buf[0] = 0;
    switch (in->op) {
        case OP_PUSH:
            snprintf(buf, n, "%g", in->num);
            break;
        case OP_LOAD:
        case OP_STORE:
            if (in->arg >= 0 && in->arg < p->var_count)
                snprintf(buf, n, "%s", p->var_names[in->arg]);
            else
                snprintf(buf, n, "#%d", in->arg);
            break;
        case OP_JMP:
        case OP_JZ:
        case OP_JNZ:
        case OP_REPEAT_START:
            snprintf(buf, n, "%04d", in->arg);
            break;
        case OP_CALL:
            snprintf(buf, n, "%s", bw_builtin_name(in->arg));
            break;
        default:
            break;
    }
}

void bw_compile_json(const BwProgram *p, const BwCompile *c, char *out, size_t cap) {
    JW w;
    jw_init(&w, out, cap);
    jw_raw(&w, "{");
    jw_printf(&w, "\"ok\":%d,", p->ok ? 1 : 0);
    jw_printf(&w, "\"phase\":%d,\"phaseName\":", p->failed_phase);
    jw_esc(&w, bw_phase_name(p->failed_phase));
    jw_raw(&w, ",\"errors\":[");
    for (int i = 0; i < p->diag_count; i++) {
        if (i) jw_raw(&w, ",");
        const BwDiag *d = &p->diags[i];
        jw_raw(&w, "{\"phase\":");
        jw_printf(&w, "%d", d->phase);
        jw_raw(&w, ",\"phaseName\":");
        jw_esc(&w, bw_phase_name(d->phase));
        jw_printf(&w, ",\"line\":%d,\"col\":%d,\"message\":", d->line, d->col);
        jw_esc(&w, d->msg);
        jw_raw(&w, "}");
    }
    jw_raw(&w, "],\"tokens\":[");
    if (c) {
        for (int i = 0; i < c->token_count; i++) {
            if (i) jw_raw(&w, ",");
            const BwToken *t = &c->tokens[i];
            jw_raw(&w, "{\"type\":");
            jw_esc(&w, bw_token_name(t->type));
            jw_raw(&w, ",\"lexeme\":");
            jw_esc(&w, t->lexeme);
            jw_printf(&w, ",\"line\":%d,\"col\":%d", t->line, t->col);
            if (t->type == TK_NUM) {
                jw_raw(&w, ",\"num\":");
                jw_num(&w, t->num);
            }
            jw_raw(&w, "}");
        }
    }
    jw_raw(&w, "],\"astText\":");
    jw_esc(&w, p->ast_text);
    jw_raw(&w, ",\"disasm\":");
    jw_esc(&w, p->disasm);
    jw_raw(&w, ",\"code\":[");
    for (int i = 0; i < p->code_len; i++) {
        if (i) jw_raw(&w, ",");
        const BwInstr *in = &p->code[i];
        char operand[96];
        code_operand(p, in, operand, sizeof operand);
        jw_printf(&w, "{\"addr\":%d,\"op\":", i);
        jw_esc(&w, bw_op_name(in->op));
        jw_printf(&w, ",\"arg\":%d,\"num\":", in->arg);
        jw_num(&w, in->num);
        jw_printf(&w, ",\"line\":%d,\"operand\":", in->line);
        jw_esc(&w, operand);
        jw_raw(&w, "}");
    }
    jw_raw(&w, "],\"vars\":[");
    for (int i = 0; i < p->var_count; i++) {
        if (i) jw_raw(&w, ",");
        jw_raw(&w, "{\"name\":");
        jw_esc(&w, p->var_names[i]);
        jw_printf(&w, ",\"readonly\":%d}", p->var_readonly[i] ? 1 : 0);
    }
    jw_raw(&w, "]}");
}

static void vm_json(JW *w, const BwVM *vm) {
    jw_raw(w, "{");
    jw_raw(w, "\"status\":");
    jw_esc(w, bw_status_name(vm->status));
    jw_printf(w, ",\"statusCode\":%d,\"pc\":%d,\"steps\":%ld,\"ticks\":%ld,\"wait\":%d,\"budgetHits\":%d",
              vm->status, vm->pc, vm->steps, vm->ticks, vm->wait_ticks, vm->budget_hits);
    jw_raw(w, ",\"instruction\":");
    if (vm->pc >= 0 && vm->pc < vm->code_len) jw_esc(w, bw_op_name(vm->code[vm->pc].op));
    else jw_esc(w, "—");
    jw_raw(w, ",\"stack\":[");
    for (int i = vm->sp - 1, k = 0; i >= 0; i--, k++) {
        if (k) jw_raw(w, ",");
        jw_num(w, vm->stack[i]);
    }
    jw_raw(w, "],\"vars\":[");
    for (int i = 0; i < vm->var_count; i++) {
        if (i) jw_raw(w, ",");
        jw_raw(w, "{\"name\":");
        jw_esc(w, vm->vars[i].name);
        jw_raw(w, ",\"value\":");
        jw_num(w, vm->vars[i].value);
        jw_printf(w, ",\"readonly\":%d}", vm->vars[i].readonly ? 1 : 0);
    }
    jw_printf(w, "],\"loopDepth\":%d,\"error\":", vm->loop_sp);
    if (vm->has_error) {
        jw_raw(w, "{\"phase\":");
        jw_printf(w, "%d", vm->error.phase);
        jw_raw(w, ",\"phaseName\":");
        jw_esc(w, bw_phase_name(vm->error.phase));
        jw_printf(w, ",\"line\":%d,\"col\":%d,\"message\":", vm->error.line, vm->error.col);
        jw_esc(w, vm->error.msg);
        jw_raw(w, "}");
    } else {
        jw_raw(w, "null");
    }
    jw_raw(w, "}");
}

static void game_json(JW *w, const BwGame *g) {
    jw_raw(w, "{");
    jw_printf(w, "\"px\":%g,\"py\":%g,\"health\":%d,\"score\":%d,\"level\":%d,\"wave\":%d,\"ticks\":%d",
              g->px, g->py, g->health, g->score, g->level, g->wave, g->ticks);
    jw_printf(w, ",\"shield\":%d,\"shieldCooldown\":%d,\"shootCooldown\":%d,\"hitFlash\":%d",
              g->shield_ticks > 0 ? 1 : 0, g->shield_cooldown, g->shoot_cooldown, g->hit_flash);
    jw_printf(w, ",\"width\":%d,\"height\":%d,\"status\":%d", g->width, g->height, g->game_over);
    jw_raw(w, ",\"enemies\":[");
    int first = 1;
    for (int i = 0; i < BW_MAX_ENEMIES; i++) {
        const BwEnemy *e = &g->enemies[i];
        if (!e->alive) continue;
        if (!first) jw_raw(w, ",");
        first = 0;
        jw_printf(w, "{\"x\":%g,\"y\":%g,\"hp\":%d,\"type\":%d,\"hit\":%d}", e->x, e->y, e->hp, e->type, e->hit);
    }
    jw_raw(w, "],\"bullets\":[");
    first = 1;
    for (int i = 0; i < BW_MAX_BULLETS; i++) {
        const BwBullet *b = &g->bullets[i];
        if (!b->alive) continue;
        if (!first) jw_raw(w, ",");
        first = 0;
        jw_printf(w, "{\"x\":%g,\"y\":%g,\"friendly\":%d}", b->x, b->y, b->friendly);
    }
    jw_raw(w, "],\"explosions\":[");
    first = 1;
    for (int i = 0; i < BW_MAX_EXPLOSIONS; i++) {
        const BwExplosion *x = &g->explosions[i];
        if (x->life <= 0) continue;
        if (!first) jw_raw(w, ",");
        first = 0;
        jw_printf(w, "{\"x\":%g,\"y\":%g,\"life\":%d,\"maxLife\":%d,\"kind\":%d}",
                  x->x, x->y, x->life, x->max_life, x->kind);
    }
    jw_raw(w, "]}");
}

void bw_vm_json(const BwVM *vm, char *out, size_t cap) {
    JW w;
    jw_init(&w, out, cap);
    vm_json(&w, vm);
}

void bw_game_json(const BwGame *g, char *out, size_t cap) {
    JW w;
    jw_init(&w, out, cap);
    game_json(&w, g);
}

void bw_frame_json(const BwVM *vm, const BwGame *g, char *out, size_t cap) {
    JW w;
    jw_init(&w, out, cap);
    jw_raw(&w, "{\"vm\":");
    vm_json(&w, vm);
    jw_raw(&w, ",\"game\":");
    game_json(&w, g);
    jw_raw(&w, "}");
}
