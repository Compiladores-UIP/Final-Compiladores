/* Generación de bytecode y desensamblador. */
#include "bytewars.h"

#include <stdio.h>
#include <string.h>

typedef struct {
    BwCompile *c;
    BwProgram *p;
    int failed;
} Gen;

static int emit(Gen *g, int op, int arg, double num, int line) {
    if (g->p->code_len >= BW_MAX_CODE) {
        if (!g->failed) {
            bw_diag(g->c, BW_PHASE_CODE, line, 0,
                    "El programa genera demasiadas instrucciones (máximo %d)", BW_MAX_CODE);
        }
        g->failed = 1;
        return -1;
    }
    int at = g->p->code_len++;
    BwInstr *in = &g->p->code[at];
    in->op = (uint8_t)op;
    in->arg = arg;
    in->line = (int16_t)line;
    in->num = num;
    return at;
}

static void patch(Gen *g, int at, int arg) {
    if (at >= 0 && at < g->p->code_len) g->p->code[at].arg = arg;
}

static int op_for_binary(int token) {
    switch (token) {
        case TK_PLUS: return OP_ADD;
        case TK_MINUS: return OP_SUB;
        case TK_STAR: return OP_MUL;
        case TK_SLASH: return OP_DIV;
        case TK_PERCENT: return OP_MOD;
        case TK_LT: return OP_LT;
        case TK_GT: return OP_GT;
        case TK_LE: return OP_LE;
        case TK_GE: return OP_GE;
        case TK_EQ: return OP_EQ;
        case TK_NE: return OP_NE;
        case TK_AND: return OP_AND;
        case TK_OR: return OP_OR;
        default: return -1;
    }
}

static void gen_expr(Gen *g, const BwExpr *e);
static void gen_block(Gen *g, const BwStmt *s);

static void gen_expr(Gen *g, const BwExpr *e) {
    if (!e || g->failed) return;
    switch (e->kind) {
        case AE_NUM:
            emit(g, OP_PUSH, 0, e->num, e->line);
            break;
        case AE_BOOL:
            emit(g, OP_PUSH, 0, e->num != 0 ? 1.0 : 0.0, e->line);
            break;
        case AE_VAR:
            emit(g, OP_LOAD, e->var, 0, e->line);
            break;
        case AE_CALL:
            if (e->a) gen_expr(g, e->a);
            emit(g, OP_CALL, e->builtin, 0, e->line);
            break;
        case AE_UNARY:
            gen_expr(g, e->a);
            emit(g, e->op == TK_NOT ? OP_NOT : OP_NEG, 0, 0, e->line);
            break;
        case AE_BINARY: {
            gen_expr(g, e->a);
            gen_expr(g, e->b);
            int op = op_for_binary(e->op);
            if (op < 0) {
                bw_diag(g->c, BW_PHASE_CODE, e->line, e->col, "Operador no soportado en bytecode");
                g->failed = 1;
                return;
            }
            emit(g, op, 0, 0, e->line);
            break;
        }
        default:
            bw_diag(g->c, BW_PHASE_CODE, e->line, e->col, "Expresión no válida en bytecode");
            g->failed = 1;
            break;
    }
}

static void gen_stmt(Gen *g, const BwStmt *s) {
    if (!s || g->failed) return;
    switch (s->kind) {
        case AS_BLOCK:
            gen_block(g, s->body);
            break;
        case AS_START:
            break;
        case AS_END:
            emit(g, OP_HALT, 0, 0, s->line);
            break;
        case AS_SET:
            gen_expr(g, s->expr);
            emit(g, OP_STORE, s->var, 0, s->line);
            break;
        case AS_MOVE: {
            int op = s->dir == 0 ? OP_MOVE_UP :
                     s->dir == 1 ? OP_MOVE_DOWN :
                     s->dir == 2 ? OP_MOVE_LEFT : OP_MOVE_RIGHT;
            emit(g, op, 0, 0, s->line);
            break;
        }
        case AS_SHOOT:
            emit(g, OP_SHOOT, 0, 0, s->line);
            break;
        case AS_SHIELD:
            emit(g, OP_SHIELD, 0, 0, s->line);
            break;
        case AS_WAIT:
            gen_expr(g, s->expr);
            emit(g, OP_WAIT, 0, 0, s->line);
            break;
        case AS_REPEAT: {
            gen_expr(g, s->expr);
            int start = emit(g, OP_REPEAT_START, 0, 0, s->line);
            gen_block(g, s->body);
            emit(g, OP_REPEAT_END, 0, 0, s->line);
            patch(g, start, g->p->code_len);
            break;
        }
        case AS_WHILE: {
            int start = g->p->code_len;
            gen_expr(g, s->expr);
            int jz = emit(g, OP_JZ, 0, 0, s->line);
            gen_block(g, s->body);
            emit(g, OP_JMP, start, 0, s->line);
            patch(g, jz, g->p->code_len);
            break;
        }
        case AS_IF: {
            gen_expr(g, s->expr);
            int jz = emit(g, OP_JZ, 0, 0, s->line);
            gen_block(g, s->body);
            if (s->els) {
                int jmp = emit(g, OP_JMP, 0, 0, s->line);
                patch(g, jz, g->p->code_len);
                gen_block(g, s->els);
                patch(g, jmp, g->p->code_len);
            } else {
                patch(g, jz, g->p->code_len);
            }
            break;
        }
        case AS_EXPR:
            gen_expr(g, s->expr);
            break;
        default:
            bw_diag(g->c, BW_PHASE_CODE, s->line, s->col, "Instrucción no válida en bytecode");
            g->failed = 1;
            break;
    }
}

/* Genera una lista de sentencias; END detiene el resto del bloque. */
static void gen_block(Gen *g, const BwStmt *s) {
    for (; s && !g->failed; s = s->next) {
        gen_stmt(g, s);
        if (s->kind == AS_END) break;
    }
}

void bw_disasm(const BwProgram *p, char *out, size_t cap) {
    if (!out || cap == 0) return;
    out[0] = 0;
    size_t used = 0;
    for (int i = 0; i < p->code_len; i++) {
        const BwInstr *in = &p->code[i];
        char operand[96];
        operand[0] = 0;
        switch (in->op) {
            case OP_PUSH:
                snprintf(operand, sizeof operand, "%g", in->num);
                break;
            case OP_LOAD:
            case OP_STORE:
                if (in->arg >= 0 && in->arg < p->var_count)
                    snprintf(operand, sizeof operand, "%s", p->var_names[in->arg]);
                else
                    snprintf(operand, sizeof operand, "#%d", in->arg);
                break;
            case OP_JMP:
            case OP_JZ:
            case OP_JNZ:
            case OP_REPEAT_START:
                snprintf(operand, sizeof operand, "%04d", in->arg);
                break;
            case OP_CALL:
                snprintf(operand, sizeof operand, "%s", bw_builtin_name(in->arg));
                break;
            default:
                break;
        }
        char line[192];
        if (operand[0])
            snprintf(line, sizeof line, "%04d  %-14s %s\n", i, bw_op_name(in->op), operand);
        else
            snprintf(line, sizeof line, "%04d  %s\n", i, bw_op_name(in->op));
        size_t n = strlen(line);
        if (used + n + 1 >= cap) break;
        memcpy(out + used, line, n);
        used += n;
        out[used] = 0;
    }
}

int bw_codegen(BwCompile *c, BwProgram *p) {
    int before = c->diag_count;
    p->code_len = 0;
    p->var_count = c->var_count;
    for (int i = 0; i < c->var_count; i++) {
        size_t n = strlen(c->var_names[i]);
        if (n >= BW_MAX_NAME) n = BW_MAX_NAME - 1;
        memcpy(p->var_names[i], c->var_names[i], n);
        p->var_names[i][n] = 0;
        p->var_readonly[i] = c->var_readonly[i];
    }

    Gen g = { c, p, 0 };
    if (c->program) gen_block(&g, c->program->body);

    if (p->code_len == 0 || p->code[p->code_len - 1].op != OP_HALT)
        emit(&g, OP_HALT, 0, 0, 0);

    bw_disasm(p, p->disasm, sizeof p->disasm);
    return !g.failed && c->diag_count == before;
}
