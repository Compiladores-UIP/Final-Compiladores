#include <emscripten.h>
#include "config.h"
#include "engine.h"

static char out[128];

EMSCRIPTEN_KEEPALIVE int calc_run(const char *expr) { return calc_eval(expr, out, sizeof out, DECIMALS); }
EMSCRIPTEN_KEEPALIVE const char *calc_out(void) { return out; }
