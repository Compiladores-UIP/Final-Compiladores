/* Análisis léxico de Byte Wars Language. */
#include "bytewars.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int is_alpha(char c) {
    return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
}

static int is_digit(char c) {
    return c >= '0' && c <= '9';
}

static int is_alnum(char c) {
    return is_alpha(c) || is_digit(c);
}

typedef struct {
    const char *word;
    int type;
} Keyword;

static const Keyword KEYWORDS[] = {
    { "start", TK_START }, { "end", TK_END }, { "set", TK_SET },
    { "move", TK_MOVE }, { "shoot", TK_SHOOT }, { "shield", TK_SHIELD },
    { "wait", TK_WAIT }, { "repeat", TK_REPEAT }, { "while", TK_WHILE },
    { "if", TK_IF }, { "else", TK_ELSE },
    { "up", TK_UP }, { "down", TK_DOWN }, { "left", TK_LEFT }, { "right", TK_RIGHT },
    { "true", TK_TRUE }, { "false", TK_FALSE },
    { "and", TK_AND }, { "or", TK_OR }, { "not", TK_NOT },
};

static int keyword_type(const char *word) {
    for (size_t k = 0; k < sizeof KEYWORDS / sizeof KEYWORDS[0]; k++) {
        if (bw_equal_ci(word, KEYWORDS[k].word)) return KEYWORDS[k].type;
    }
    return TK_IDENT;
}

static char take(const char *src, size_t *i, int *line, int *col) {
    char c = src[*i];
    if (!c) return 0;
    (*i)++;
    if (c == '\n') {
        (*line)++;
        *col = 1;
    } else {
        (*col)++;
    }
    return c;
}

static void push(BwCompile *c, int type, const char *lexeme, double num, int line, int col) {
    if (type != TK_EOF && c->token_count >= BW_MAX_TOKENS - 1) {
        if (!c->tokens_overflow) {
            c->tokens_overflow = 1;
            bw_diag(c, BW_PHASE_LEX, line, col, "Demasiados tokens (máximo %d)", BW_MAX_TOKENS);
        }
        return;
    }
    if (c->token_count >= BW_MAX_TOKENS) return;
    BwToken *t = &c->tokens[c->token_count++];
    t->type = type;
    t->line = line;
    t->col = col;
    t->num = num;
    t->lexeme[0] = 0;
    if (lexeme) {
        size_t n = strlen(lexeme);
        if (n >= sizeof t->lexeme) n = sizeof t->lexeme - 1;
        memcpy(t->lexeme, lexeme, n);
        t->lexeme[n] = 0;
    }
}

int bw_lex(BwCompile *c, const char *src) {
    c->token_count = 0;
    c->tokens_overflow = 0;
    size_t i = 0;
    int line = 1, col = 1;
    while (src[i]) {
        char ch = src[i];

        if (ch == '\n') { take(src, &i, &line, &col); continue; }
        if (ch == ' ' || ch == '\t' || ch == '\r') { take(src, &i, &line, &col); continue; }

        /* Comentarios de línea. */
        if (ch == '/' && src[i + 1] == '/') {
            while (src[i] && src[i] != '\n') take(src, &i, &line, &col);
            continue;
        }

        int sl = line, sc = col;

        /* Números. */
        if (is_digit(ch) || (ch == '.' && is_digit(src[i + 1]))) {
            char buf[64];
            size_t n = 0;
            int seen_dot = 0;
            while (src[i] && (is_digit(src[i]) || (src[i] == '.' && !seen_dot))) {
                if (src[i] == '.') seen_dot = 1;
                if (n < sizeof buf - 1) buf[n++] = src[i];
                take(src, &i, &line, &col);
            }
            buf[n] = 0;
            double v = strtod(buf, NULL);
            if (v > 1e6 || v < -1e6)
                bw_diag(c, BW_PHASE_LEX, sl, sc, "Número fuera de rango (máximo 1e6)");
            push(c, TK_NUM, buf, v, sl, sc);
            continue;
        }

        /* Identificadores y palabras clave. */
        if (is_alpha(ch)) {
            char buf[BW_MAX_NAME * 2];
            size_t n = 0;
            while (src[i] && is_alnum(src[i])) {
                if (n < sizeof buf - 1) buf[n++] = src[i];
                take(src, &i, &line, &col);
            }
            buf[n] = 0;
            if (n >= BW_MAX_NAME)
                bw_diag(c, BW_PHASE_LEX, sl, sc, "Nombre demasiado largo (máximo %d caracteres)", BW_MAX_NAME - 1);
            push(c, keyword_type(buf), buf, 0, sl, sc);
            continue;
        }

        /* Operadores de dos caracteres. */
        if (ch == '<' && src[i + 1] == '=') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_LE, "<=", 0, sl, sc); continue; }
        if (ch == '>' && src[i + 1] == '=') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_GE, ">=", 0, sl, sc); continue; }
        if (ch == '=' && src[i + 1] == '=') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_EQ, "==", 0, sl, sc); continue; }
        if (ch == '!' && src[i + 1] == '=') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_NE, "!=", 0, sl, sc); continue; }
        if (ch == '&' && src[i + 1] == '&') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_AND, "&&", 0, sl, sc); continue; }
        if (ch == '|' && src[i + 1] == '|') { take(src, &i, &line, &col); take(src, &i, &line, &col); push(c, TK_OR, "||", 0, sl, sc); continue; }

        /* Operadores y símbolos de un carácter. */
        switch (ch) {
            case '+': take(src, &i, &line, &col); push(c, TK_PLUS, "+", 0, sl, sc); break;
            case '-': take(src, &i, &line, &col); push(c, TK_MINUS, "-", 0, sl, sc); break;
            case '*': take(src, &i, &line, &col); push(c, TK_STAR, "*", 0, sl, sc); break;
            case '/': take(src, &i, &line, &col); push(c, TK_SLASH, "/", 0, sl, sc); break;
            case '%': take(src, &i, &line, &col); push(c, TK_PERCENT, "%", 0, sl, sc); break;
            case '<': take(src, &i, &line, &col); push(c, TK_LT, "<", 0, sl, sc); break;
            case '>': take(src, &i, &line, &col); push(c, TK_GT, ">", 0, sl, sc); break;
            case '!': take(src, &i, &line, &col); push(c, TK_NOT, "!", 0, sl, sc); break;
            case '(': take(src, &i, &line, &col); push(c, TK_LPAREN, "(", 0, sl, sc); break;
            case ')': take(src, &i, &line, &col); push(c, TK_RPAREN, ")", 0, sl, sc); break;
            case '{': take(src, &i, &line, &col); push(c, TK_LBRACE, "{", 0, sl, sc); break;
            case '}': take(src, &i, &line, &col); push(c, TK_RBRACE, "}", 0, sl, sc); break;
            case ',': take(src, &i, &line, &col); push(c, TK_COMMA, ",", 0, sl, sc); break;
            default:
                if (ch == '"') {
                    bw_diag(c, BW_PHASE_LEX, sl, sc, "Las cadenas de texto no están soportadas en BWL");
                    take(src, &i, &line, &col);
                    while (src[i] && src[i] != '"' && src[i] != '\n') take(src, &i, &line, &col);
                    if (src[i] == '"') take(src, &i, &line, &col);
                } else {
                    bw_diag(c, BW_PHASE_LEX, sl, sc, "Carácter no reconocido '%c'", ch);
                    take(src, &i, &line, &col);
                }
                break;
        }

    }

    push(c, TK_EOF, "", 0, line, col);
    return c->token_count;
}
