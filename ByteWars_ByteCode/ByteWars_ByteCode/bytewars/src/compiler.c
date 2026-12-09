/* Orquestación del compilador: fuente -> lexer -> parser -> sema -> codegen. */
#include "bytewars.h"

#include <string.h>

static void copy_diags(BwProgram *p, const BwCompile *c) {
    p->diag_count = c->diag_count;
    for (int i = 0; i < c->diag_count && i < BW_MAX_DIAGS; i++) p->diags[i] = c->diags[i];
}

static int finish_fail(BwProgram *p, BwCompile *c, int phase) {
    p->ok = 0;
    p->failed_phase = phase;
    copy_diags(p, c);
    bw_ast_text(c, p->ast_text, sizeof p->ast_text);
    p->disasm[0] = 0;
    return 0;
}

int bw_compile_source(const char *src, BwProgram *p, BwCompile *c) {
    memset(p, 0, sizeof *p);
    memset(c, 0, sizeof *c);
    p->failed_phase = BW_PHASE_NONE;

    static char safe[BW_MAX_SOURCE + 1];
    size_t n = src ? strlen(src) : 0;
    if (n > BW_MAX_SOURCE) {
        n = BW_MAX_SOURCE;
        bw_diag(c, BW_PHASE_LEX, 1, 1, "El programa supera el tamaño máximo de %d bytes", BW_MAX_SOURCE);
    }
    if (n) memcpy(safe, src, n);
    safe[n] = 0;

    bw_lex(c, safe);
    if (c->diag_count) return finish_fail(p, c, BW_PHASE_LEX);

    bw_parse(c);
    if (c->diag_count || !c->program) return finish_fail(p, c, BW_PHASE_PARSE);

    if (!bw_sema(c)) return finish_fail(p, c, BW_PHASE_SEMA);

    int code_ok = bw_codegen(c, p);
    copy_diags(p, c);
    bw_ast_text(c, p->ast_text, sizeof p->ast_text);
    if (!code_ok || c->diag_count) {
        p->ok = 0;
        p->failed_phase = BW_PHASE_CODE;
        return 0;
    }

    p->ok = 1;
    p->failed_phase = BW_PHASE_NONE;
    return 1;
}
