/* Utilidades compartidas: diagnósticos, nombres y sugerencias. */
#include "bytewars.h"

#include <stdarg.h>
#include <stdio.h>
#include <string.h>

void bw_diag(BwCompile *c, int phase, int line, int col, const char *fmt, ...) {
    if (!c || c->diag_count >= BW_MAX_DIAGS) return;
    BwDiag *d = &c->diags[c->diag_count++];
    d->phase = phase;
    d->line = line;
    d->col = col;
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(d->msg, sizeof d->msg, fmt, ap);
    va_end(ap);
}

const char *bw_token_name(int type) {
    switch (type) {
        case TK_EOF: return "EOF";
        case TK_NUM: return "NUMERO";
        case TK_IDENT: return "IDENTIFICADOR";
        case TK_START: return "START";
        case TK_END: return "END";
        case TK_SET: return "SET";
        case TK_MOVE: return "MOVE";
        case TK_SHOOT: return "SHOOT";
        case TK_SHIELD: return "SHIELD";
        case TK_WAIT: return "WAIT";
        case TK_REPEAT: return "REPEAT";
        case TK_WHILE: return "WHILE";
        case TK_IF: return "IF";
        case TK_ELSE: return "ELSE";
        case TK_UP: return "UP";
        case TK_DOWN: return "DOWN";
        case TK_LEFT: return "LEFT";
        case TK_RIGHT: return "RIGHT";
        case TK_TRUE: return "TRUE";
        case TK_FALSE: return "FALSE";
        case TK_PLUS: return "SUMA";
        case TK_MINUS: return "RESTA";
        case TK_STAR: return "MULT";
        case TK_SLASH: return "DIV";
        case TK_PERCENT: return "MOD";
        case TK_LT: return "MENOR";
        case TK_GT: return "MAYOR";
        case TK_LE: return "MENOR_IGUAL";
        case TK_GE: return "MAYOR_IGUAL";
        case TK_EQ: return "IGUAL";
        case TK_NE: return "DISTINTO";
        case TK_AND: return "AND";
        case TK_OR: return "OR";
        case TK_NOT: return "NOT";
        case TK_LPAREN: return "PAR_IZQ";
        case TK_RPAREN: return "PAR_DER";
        case TK_LBRACE: return "LLAVE_IZQ";
        case TK_RBRACE: return "LLAVE_DER";
        case TK_COMMA: return "COMA";
        default: return "?";
    }
}

const char *bw_op_name(int op) {
    switch (op) {
        case OP_PUSH: return "PUSH";
        case OP_LOAD: return "LOAD";
        case OP_STORE: return "STORE";
        case OP_ADD: return "ADD";
        case OP_SUB: return "SUB";
        case OP_MUL: return "MUL";
        case OP_DIV: return "DIV";
        case OP_MOD: return "MOD";
        case OP_NEG: return "NEG";
        case OP_NOT: return "NOT";
        case OP_LT: return "LT";
        case OP_GT: return "GT";
        case OP_LE: return "LE";
        case OP_GE: return "GE";
        case OP_EQ: return "EQ";
        case OP_NE: return "NE";
        case OP_AND: return "AND";
        case OP_OR: return "OR";
        case OP_JMP: return "JMP";
        case OP_JZ: return "JZ";
        case OP_JNZ: return "JNZ";
        case OP_CALL: return "CALL";
        case OP_MOVE_UP: return "MOVE_UP";
        case OP_MOVE_DOWN: return "MOVE_DOWN";
        case OP_MOVE_LEFT: return "MOVE_LEFT";
        case OP_MOVE_RIGHT: return "MOVE_RIGHT";
        case OP_SHOOT: return "SHOOT";
        case OP_SHIELD: return "SHIELD";
        case OP_WAIT: return "WAIT";
        case OP_REPEAT_START: return "REPEAT_START";
        case OP_REPEAT_END: return "REPEAT_END";
        case OP_HALT: return "HALT";
        default: return "?";
    }
}

const char *bw_builtin_name(int id) {
    switch (id) {
        case BI_ENEMY_AHEAD: return "enemy_ahead";
        case BI_ENEMY_LEFT: return "enemy_left";
        case BI_ENEMY_RIGHT: return "enemy_right";
        case BI_RANDOM: return "random";
        default: return "?";
    }
}

const char *bw_phase_name(int phase) {
    switch (phase) {
        case BW_PHASE_LEX: return "lexico";
        case BW_PHASE_PARSE: return "sintactico";
        case BW_PHASE_SEMA: return "semantico";
        case BW_PHASE_CODE: return "codigo";
        case BW_PHASE_RUN: return "ejecucion";
        case BW_PHASE_GAME: return "juego";
        default: return "ninguna";
    }
}

const char *bw_status_name(int status) {
    switch (status) {
        case VM_READY: return "listo";
        case VM_RUNNING: return "ejecutando";
        case VM_WAITING: return "esperando";
        case VM_HALTED: return "halt";
        case VM_VICTORY: return "victoria";
        case VM_DEFEAT: return "derrota";
        case VM_ERROR: return "error";
        default: return "?";
    }
}

static char lower_char(char c) {
    return (c >= 'A' && c <= 'Z') ? (char)(c - 'A' + 'a') : c;
}

static int equal_ci(const char *a, const char *b) {
    while (*a && *b) {
        if (lower_char(*a) != lower_char(*b)) return 0;
        a++;
        b++;
    }
    return *a == *b;
}

int bw_suggest(const char *word, const char *const *options, int count) {
    int best = -1;
    int best_dist = 3; /* solo distancias 0, 1 o 2 */
    for (int k = 0; k < count; k++) {
        const char *a = word;
        const char *b = options[k];
        size_t la = strlen(a), lb = strlen(b);
        if (la > 31) la = 31;
        if (lb > 31) lb = 31;
        int d[32][32];
        for (size_t i = 0; i <= la; i++) d[i][0] = (int)i;
        for (size_t j = 0; j <= lb; j++) d[0][j] = (int)j;
        for (size_t i = 1; i <= la; i++) {
            for (size_t j = 1; j <= lb; j++) {
                int cost = lower_char(a[i - 1]) == lower_char(b[j - 1]) ? 0 : 1;
                int x = d[i - 1][j] + 1;
                int y = d[i][j - 1] + 1;
                int z = d[i - 1][j - 1] + cost;
                int m = x < y ? x : y;
                d[i][j] = m < z ? m : z;
            }
        }
        int dist = d[la][lb];
        if (dist < best_dist) {
            best_dist = dist;
            best = k;
        }
    }
    return best;
}

/* Igualdad sin distinguir mayúsculas, para palabras clave y builtins. */
int bw_equal_ci(const char *a, const char *b) {
    return equal_ci(a, b);
}
