/* Motor de evaluación de la calculadora (generado por el compilador del Tema 4).
 * Las funciones habilitadas vienen de config.h (HAS_*), que sale del XML. */
#ifndef ENGINE_H
#define ENGINE_H
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

enum { E_OK = 0, E_SYNTAX, E_DIV0, E_DOMAIN, E_DISABLED };
static const char *ep;
static int eerr;

static double e_expr(void);
static void e_skip(void) { while (*ep == ' ') ep++; }
static void e_fail(int code) { if (!eerr) eerr = code; }

static double e_primary(void) {
    e_skip();
    if (eerr) return 0;
    if (*ep == '(') {
        ep++;
        double v = e_expr();
        e_skip();
        if (*ep == ')') ep++; else e_fail(E_SYNTAX);
        return v;
    }
    if (isdigit((unsigned char)*ep) || *ep == '.') {
        char buf[64]; int n = 0;
        while ((isdigit((unsigned char)*ep) || *ep == '.') && n < 63) buf[n++] = *ep++;
        buf[n] = 0;
        return atof(buf);
    }
    if (isalpha((unsigned char)*ep)) {
        char name[8]; int n = 0;
        while (isalpha((unsigned char)*ep) && n < 7) name[n++] = *ep++;
        name[n] = 0;
        if (!strcmp(name, "pi")) { if (!HAS_PI) e_fail(E_DISABLED); return M_PI; }
        e_skip();
        if (*ep != '(') { e_fail(E_SYNTAX); return 0; }
        ep++;
        double a = e_expr();
        e_skip();
        if (*ep == ')') ep++; else e_fail(E_SYNTAX);
        if (eerr) return 0;
        if (!strcmp(name, "sqrt")) { if (!HAS_RAIZ) e_fail(E_DISABLED); else if (a < 0) e_fail(E_DOMAIN); else return sqrt(a); }
        else if (!strcmp(name, "sin")) { if (!HAS_SIN) e_fail(E_DISABLED); else return sin(a * M_PI / 180.0); }
        else if (!strcmp(name, "cos")) { if (!HAS_COS) e_fail(E_DISABLED); else return cos(a * M_PI / 180.0); }
        else if (!strcmp(name, "tan")) { if (!HAS_TAN) e_fail(E_DISABLED); else return tan(a * M_PI / 180.0); }
        else if (!strcmp(name, "log")) { if (!HAS_LOG) e_fail(E_DISABLED); else if (a <= 0) e_fail(E_DOMAIN); else return log10(a); }
        else if (!strcmp(name, "ln"))  { if (!HAS_LN) e_fail(E_DISABLED); else if (a <= 0) e_fail(E_DOMAIN); else return log(a); }
        else e_fail(E_SYNTAX);
        return 0;
    }
    e_fail(E_SYNTAX);
    return 0;
}

static double e_post(void) {
    double v = e_primary();
    for (;;) {
        e_skip();
        if (*ep != '%') break;
        ep++;
        if (!HAS_PORCENTAJE) e_fail(E_DISABLED);
        v /= 100.0;
    }
    return v;
}

static double e_unary(void);
static double e_power(void) {
    double b = e_post();
    e_skip();
    if (*ep == '^') {
        ep++;
        if (!HAS_POTENCIA) e_fail(E_DISABLED);
        double x = e_unary();
        if (eerr) return 0;
        return pow(b, x);
    }
    return b;
}

static double e_unary(void) {
    e_skip();
    if (*ep == '-') { ep++; if (!HAS_RESTA) e_fail(E_DISABLED); return -e_unary(); }
    if (*ep == '+') { ep++; return e_unary(); }
    return e_power();
}

static double e_term(void) {
    double v = e_unary();
    for (;;) {
        e_skip();
        if (eerr) return 0;
        if (*ep == '*') { ep++; if (!HAS_MULTIPLICACION) e_fail(E_DISABLED); v *= e_unary(); }
        else if (*ep == '/') {
            ep++;
            if (!HAS_DIVISION) e_fail(E_DISABLED);
            double d = e_unary();
            if (d == 0) e_fail(E_DIV0); else v /= d;
        }
        else break;
    }
    return v;
}

static double e_expr(void) {
    double v = e_term();
    for (;;) {
        e_skip();
        if (eerr) return 0;
        if (*ep == '+') { ep++; if (!HAS_SUMA) e_fail(E_DISABLED); v += e_term(); }
        else if (*ep == '-') { ep++; if (!HAS_RESTA) e_fail(E_DISABLED); v -= e_term(); }
        else break;
    }
    return v;
}

/* Evalúa `s`; escribe el resultado (o el mensaje de error) en `out`. Devuelve 0 si todo salió bien. */
static int calc_eval(const char *s, char *out, int n, int dec) {
    ep = s; eerr = 0;
    double v = e_expr();
    e_skip();
    if (!eerr && *ep) eerr = E_SYNTAX;
    if (!eerr && (isnan(v) || isinf(v))) eerr = E_DOMAIN;
    if (eerr) {
        static const char *msg[] = { "", "Error de sintaxis", "Division entre cero", "Operacion no valida", "Funcion no disponible" };
        snprintf(out, n, "%s", msg[eerr]);
        return eerr;
    }
    if (fabs(v) >= 1e15) { snprintf(out, n, "%.6g", v); return 0; }
    char buf[400];
    snprintf(buf, sizeof buf, "%.*f", dec, v);
    if (strchr(buf, '.')) {
        int len = (int)strlen(buf);
        while (len > 0 && buf[len - 1] == '0') buf[--len] = 0;
        if (len > 0 && buf[len - 1] == '.') buf[--len] = 0;
    }
    if (!strcmp(buf, "-0")) strcpy(buf, "0");
    snprintf(out, n, "%s", buf);
    return 0;
}
#endif
