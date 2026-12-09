/* Parser de descenso recursivo y construcción del AST. */
#include "bytewars.h"

#include <stdarg.h>
#include <stdio.h>
#include <string.h>

typedef struct {
    BwCompile *c;
    int pos;
    int failed;
    int depth;
} Parser;

static BwToken *cur(Parser *p) {
    if (p->pos < 0) p->pos = 0;
    if (p->pos >= p->c->token_count) p->pos = p->c->token_count - 1;
    return &p->c->tokens[p->pos];
}


static void advance(Parser *p) {
    if (cur(p)->type != TK_EOF) p->pos++;
}

static void parse_error(Parser *p, BwToken *t, const char *fmt, ...) {
    if (p->failed) return;
    char msg[BW_MAX_MSG];
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(msg, sizeof msg, fmt, ap);
    va_end(ap);
    bw_diag(p->c, BW_PHASE_PARSE, t->line, t->col, "%s", msg);
    p->failed = 1;
}

static int match(Parser *p, int type) {
    if (cur(p)->type == type) {
        advance(p);
        return 1;
    }
    return 0;
}

static void copy_name(char *dst, size_t cap, const char *src) {
    size_t n = strlen(src);
    if (n >= cap) n = cap - 1;
    memcpy(dst, src, n);
    dst[n] = 0;
}

static const char *tok_desc(const BwToken *t) {
    static char buf[2][BW_MAX_NAME * 2 + 4];
    static int slot = 0;
    if (t->type == TK_EOF) return "el fin del archivo";
    slot ^= 1;
    snprintf(buf[slot], sizeof buf[slot], "'%s'", t->lexeme);
    return buf[slot];
}

static BwToken *expect(Parser *p, int type, const char *what) {
    if (cur(p)->type == type) {
        BwToken *t = cur(p);
        advance(p);
        return t;
    }
    parse_error(p, cur(p), "Se esperaba %s pero se encontró %s", what, tok_desc(cur(p)));
    return NULL;
}

static BwExpr *new_expr(Parser *p, int kind, int line, int col) {
    if (p->c->expr_used >= BW_MAX_AST) {
        parse_error(p, cur(p), "El programa tiene demasiadas expresiones (máximo %d)", BW_MAX_AST);
        return NULL;
    }
    BwExpr *e = &p->c->expr_pool[p->c->expr_used++];
    memset(e, 0, sizeof *e);
    e->kind = kind;
    e->var = -1;
    e->builtin = -1;
    e->line = line;
    e->col = col;
    return e;
}

static BwStmt *new_stmt(Parser *p, int kind, int line, int col) {
    if (p->c->stmt_used >= BW_MAX_AST) {
        parse_error(p, cur(p), "El programa tiene demasiadas instrucciones (máximo %d)", BW_MAX_AST);
        return NULL;
    }
    BwStmt *s = &p->c->stmt_pool[p->c->stmt_used++];
    memset(s, 0, sizeof *s);
    s->kind = kind;
    s->var = -1;
    s->line = line;
    s->col = col;
    return s;
}

static void append_stmt(BwStmt *block, BwStmt *s) {
    if (!block || !s) return;
    if (!block->body) {
        block->body = s;
    } else {
        BwStmt *t = block->body;
        while (t->next) t = t->next;
        t->next = s;
    }
}

static BwExpr *parse_expr(Parser *p);
static BwStmt *parse_block(Parser *p);
static BwStmt *parse_stmt(Parser *p);

static const char *dir_name(int dir) {
    switch (dir) {
        case 0: return "UP";
        case 1: return "DOWN";
        case 2: return "LEFT";
        case 3: return "RIGHT";
        default: return "?";
    }
}

static int direction_from_token(int type) {
    switch (type) {
        case TK_UP: return 0;
        case TK_DOWN: return 1;
        case TK_LEFT: return 2;
        case TK_RIGHT: return 3;
        default: return -1;
    }
}

/* ───────── Expresiones ───────── */

static BwExpr *parse_primary(Parser *p) {
    BwToken *t = cur(p);
    if (t->type == TK_NUM) {
        advance(p);
        BwExpr *e = new_expr(p, AE_NUM, t->line, t->col);
        if (e) e->num = t->num;
        return e;
    }
    if (t->type == TK_TRUE || t->type == TK_FALSE) {
        advance(p);
        BwExpr *e = new_expr(p, AE_BOOL, t->line, t->col);
        if (e) e->num = t->type == TK_TRUE ? 1 : 0;
        return e;
    }
    if (t->type == TK_IDENT) {
        advance(p);
        BwExpr *e;
        if (cur(p)->type == TK_LPAREN) {
            advance(p);
            e = new_expr(p, AE_CALL, t->line, t->col);
            if (!e) return NULL;
            copy_name(e->name, sizeof e->name, t->lexeme);
            e->argc = 0;
            if (cur(p)->type != TK_RPAREN) {
                BwExpr *first = parse_expr(p);
                if (!first) return NULL;
                e->a = first;
                e->argc = 1;
                while (cur(p)->type == TK_COMMA) {
                    advance(p);
                    BwExpr *extra = parse_expr(p);
                    if (!extra) return NULL;
                    e->argc++;
                    (void)extra; /* solo se usa el primer argumento; sema valida la aridad */
                }
            }
            if (!expect(p, TK_RPAREN, "')'")) return NULL;
            return e;
        }
        e = new_expr(p, AE_VAR, t->line, t->col);
        if (e) {
            copy_name(e->name, sizeof e->name, t->lexeme);
        }
        return e;
    }
    if (t->type == TK_LPAREN) {
        advance(p);
        if (++p->depth > BW_MAX_DEPTH) {
            parse_error(p, cur(p), "La expresión está anidada demasiado profundo (máximo %d)", BW_MAX_DEPTH);
            p->depth--;
            return NULL;
        }
        BwExpr *e = parse_expr(p);
        p->depth--;
        if (!e) return NULL;
        if (!expect(p, TK_RPAREN, "')'")) return NULL;
        return e;
    }
    parse_error(p, t, "Se esperaba un número, una variable, una llamada o '(' pero se encontró %s", tok_desc(t));
    return NULL;
}

static BwExpr *parse_unary(Parser *p) {
    if (++p->depth > BW_MAX_DEPTH) {
        parse_error(p, cur(p), "La expresión está anidada demasiado profundo (máximo %d)", BW_MAX_DEPTH);
        p->depth--;
        return NULL;
    }
    BwToken *t = cur(p);
    if (t->type == TK_MINUS || t->type == TK_NOT) {
        advance(p);
        BwExpr *operand = parse_unary(p);
        if (!operand) { p->depth--; return NULL; }
        BwExpr *e = new_expr(p, AE_UNARY, t->line, t->col);
        if (!e) { p->depth--; return NULL; }
        e->op = t->type;
        e->a = operand;
        p->depth--;
        return e;
    }
    BwExpr *e = parse_primary(p);
    p->depth--;
    return e;
}

static BwExpr *parse_mul(Parser *p) {
    BwExpr *left = parse_unary(p);
    while (left && (cur(p)->type == TK_STAR || cur(p)->type == TK_SLASH || cur(p)->type == TK_PERCENT)) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_unary(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

static BwExpr *parse_add(Parser *p) {
    BwExpr *left = parse_mul(p);
    while (left && (cur(p)->type == TK_PLUS || cur(p)->type == TK_MINUS)) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_mul(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

static BwExpr *parse_cmp(Parser *p) {
    BwExpr *left = parse_add(p);
    while (left && (cur(p)->type == TK_LT || cur(p)->type == TK_GT ||
                    cur(p)->type == TK_LE || cur(p)->type == TK_GE)) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_add(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

static BwExpr *parse_eq(Parser *p) {
    BwExpr *left = parse_cmp(p);
    while (left && (cur(p)->type == TK_EQ || cur(p)->type == TK_NE)) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_cmp(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

static BwExpr *parse_and(Parser *p) {
    BwExpr *left = parse_eq(p);
    while (left && cur(p)->type == TK_AND) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_eq(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

static BwExpr *parse_expr(Parser *p) {
    BwExpr *left = parse_and(p);
    while (left && cur(p)->type == TK_OR) {
        BwToken *op = cur(p);
        advance(p);
        BwExpr *right = parse_and(p);
        if (!right) return NULL;
        BwExpr *e = new_expr(p, AE_BINARY, op->line, op->col);
        if (!e) return NULL;
        e->op = op->type;
        e->a = left;
        e->b = right;
        left = e;
    }
    return left;
}

/* ───────── Sentencias ───────── */

static BwStmt *parse_block(Parser *p) {
    BwToken *open = cur(p);
    if (!expect(p, TK_LBRACE, "'{'")) return NULL;
    BwStmt *block = new_stmt(p, AS_BLOCK, open->line, open->col);
    if (!block) return NULL;

    if (++p->depth > BW_MAX_DEPTH) {
        parse_error(p, cur(p), "Los bloques están anidados demasiado profundo (máximo %d)", BW_MAX_DEPTH);
        p->depth--;
        return block;
    }

    while (cur(p)->type != TK_RBRACE && cur(p)->type != TK_EOF && !p->failed) {
        BwStmt *s = parse_stmt(p);
        if (!s) break;
        append_stmt(block, s);
    }
    p->depth--;

    if (p->failed) return block;
    expect(p, TK_RBRACE, "'}'");
    return block;
}

static BwStmt *parse_stmt(Parser *p) {
    BwToken *t = cur(p);
    switch (t->type) {
        case TK_START:
        case TK_END:
        case TK_SHOOT:
        case TK_SHIELD: {
            advance(p);
            int kind = t->type == TK_START ? AS_START :
                       t->type == TK_END ? AS_END :
                       t->type == TK_SHOOT ? AS_SHOOT : AS_SHIELD;
            return new_stmt(p, kind, t->line, t->col);
        }
        case TK_SET: {
            advance(p);
            BwToken *name = expect(p, TK_IDENT, "el nombre de una variable");
            if (!name) return NULL;
            BwExpr *e = parse_expr(p);
            if (!e) return NULL;
            BwStmt *s = new_stmt(p, AS_SET, t->line, t->col);
            if (!s) return NULL;
            copy_name(s->name, sizeof s->name, name->lexeme);
            s->expr = e;
            return s;
        }
        case TK_MOVE: {
            advance(p);
            int dir = direction_from_token(cur(p)->type);
            if (dir < 0) {
                parse_error(p, cur(p), "Se esperaba una dirección (UP, DOWN, LEFT o RIGHT) pero se encontró %s", tok_desc(cur(p)));
                return NULL;
            }
            advance(p);
            BwStmt *s = new_stmt(p, AS_MOVE, t->line, t->col);
            if (s) s->dir = dir;
            return s;
        }
        case TK_WAIT: {
            advance(p);
            BwExpr *e = parse_expr(p);
            if (!e) return NULL;
            BwStmt *s = new_stmt(p, AS_WAIT, t->line, t->col);
            if (s) s->expr = e;
            return s;
        }
        case TK_REPEAT:
        case TK_WHILE: {
            advance(p);
            BwExpr *e = parse_expr(p);
            if (!e) return NULL;
            BwStmt *body = parse_block(p);
            if (!body) return NULL;
            BwStmt *s = new_stmt(p, t->type == TK_REPEAT ? AS_REPEAT : AS_WHILE, t->line, t->col);
            if (!s) return NULL;
            s->expr = e;
            s->body = body;
            return s;
        }
        case TK_IF: {
            advance(p);
            BwExpr *e = parse_expr(p);
            if (!e) return NULL;
            BwStmt *body = parse_block(p);
            if (!body) return NULL;
            BwStmt *s = new_stmt(p, AS_IF, t->line, t->col);
            if (!s) return NULL;
            s->expr = e;
            s->body = body;
            if (match(p, TK_ELSE)) {
                BwStmt *els = parse_block(p);
                if (!els) return NULL;
                s->els = els;
            }
            return s;
        }
        default:
            parse_error(p, t, "Se esperaba una instrucción (SET, MOVE, SHOOT, SHIELD, WAIT, REPEAT, WHILE, IF) pero se encontró %s", tok_desc(t));
            return NULL;
    }
}

BwStmt *bw_parse(BwCompile *c) {
    if (!c || c->token_count <= 0) return NULL;
    Parser p;
    memset(&p, 0, sizeof p);
    p.c = c;
    p.pos = 0;
    p.failed = 0;
    p.depth = 0;

    BwToken *first = cur(&p);
    BwStmt *program = new_stmt(&p, AS_BLOCK, first->line, first->col);
    if (!program) return NULL;

    while (cur(&p)->type != TK_EOF && !p.failed) {
        BwStmt *s = parse_stmt(&p);
        if (!s) break;
        append_stmt(program, s);
    }
    c->program = program;
    return program;
}

/* ───────── Representación textual del AST ───────── */

typedef struct {
    char *buf;
    size_t cap;
    size_t len;
} Text;

static void tput(Text *t, const char *s) {
    if (t->len + 1 >= t->cap) return;
    size_t n = strlen(s);
    if (n > t->cap - t->len - 1) n = t->cap - t->len - 1;
    memcpy(t->buf + t->len, s, n);
    t->len += n;
    t->buf[t->len] = 0;
}

static void tprintf(Text *t, const char *fmt, ...) {
    char tmp[512];
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(tmp, sizeof tmp, fmt, ap);
    va_end(ap);
    tput(t, tmp);
}

static void indent(Text *t, int n) {
    for (int i = 0; i < n; i++) tput(t, "  ");
}

static const char *expr_op_name(int op) {
    switch (op) {
        case TK_PLUS: return "+";
        case TK_MINUS: return "-";
        case TK_STAR: return "*";
        case TK_SLASH: return "/";
        case TK_PERCENT: return "%";
        case TK_LT: return "<";
        case TK_GT: return ">";
        case TK_LE: return "<=";
        case TK_GE: return ">=";
        case TK_EQ: return "==";
        case TK_NE: return "!=";
        case TK_AND: return "&&";
        case TK_OR: return "||";
        case TK_NOT: return "!";
        default: return "?";
    }
}

static void print_expr(Text *t, const BwExpr *e, int level) {
    if (!e) return;
    indent(t, level);
    switch (e->kind) {
        case AE_NUM:
            tprintf(t, "NUM %g\n", e->num);
            break;
        case AE_BOOL:
            tprintf(t, "BOOL %s\n", e->num != 0 ? "true" : "false");
            break;
        case AE_VAR:
            tprintf(t, "VAR %s\n", e->name);
            break;
        case AE_CALL:
            tprintf(t, "CALL %s (%d arg%s)\n", e->name, e->argc, e->argc == 1 ? "" : "s");
            if (e->a) print_expr(t, e->a, level + 1);
            break;
        case AE_UNARY:
            tprintf(t, "UNARIO %s\n", expr_op_name(e->op));
            print_expr(t, e->a, level + 1);
            break;
        case AE_BINARY:
            tprintf(t, "BINARIO %s\n", expr_op_name(e->op));
            print_expr(t, e->a, level + 1);
            print_expr(t, e->b, level + 1);
            break;
        default:
            tprintf(t, "?\n");
            break;
    }
}

static void print_stmt(Text *t, const BwStmt *s, int level) {
    if (!s) return;
    for (; s; s = s->next) {
        indent(t, level);
        switch (s->kind) {
            case AS_BLOCK:
                tprintf(t, "BLOQUE\n");
                print_stmt(t, s->body, level + 1);
                break;
            case AS_START: tprintf(t, "START\n"); break;
            case AS_END: tprintf(t, "END\n"); break;
            case AS_SET:
                tprintf(t, "SET %s\n", s->name);
                print_expr(t, s->expr, level + 1);
                break;
            case AS_MOVE:
                tprintf(t, "MOVE %s\n", dir_name(s->dir));
                break;
            case AS_SHOOT: tprintf(t, "SHOOT\n"); break;
            case AS_SHIELD: tprintf(t, "SHIELD\n"); break;
            case AS_WAIT:
                tprintf(t, "WAIT\n");
                print_expr(t, s->expr, level + 1);
                break;
            case AS_REPEAT:
                tprintf(t, "REPEAT\n");
                print_expr(t, s->expr, level + 1);
                print_stmt(t, s->body, level + 1);
                break;
            case AS_WHILE:
                tprintf(t, "WHILE\n");
                print_expr(t, s->expr, level + 1);
                print_stmt(t, s->body, level + 1);
                break;
            case AS_IF:
                tprintf(t, "IF\n");
                print_expr(t, s->expr, level + 1);
                print_stmt(t, s->body, level + 1);
                if (s->els) {
                    indent(t, level);
                    tprintf(t, "ELSE\n");
                    print_stmt(t, s->els, level + 1);
                }
                break;
            default:
                tprintf(t, "?\n");
                break;
        }
    }
}

void bw_ast_text(BwCompile *c, char *out, size_t cap) {
    if (!out || cap == 0) return;
    out[0] = 0;
    Text t = { out, cap, 0 };
    tput(&t, "Programa\n");
    if (c->program) print_stmt(&t, c->program->body, 1);
}
