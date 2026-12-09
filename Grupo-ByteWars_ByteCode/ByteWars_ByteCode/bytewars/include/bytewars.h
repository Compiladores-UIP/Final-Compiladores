/* BYTE WARS — núcleo del compilador, la máquina virtual y el juego.
 *
 * Tema 6: Mini máquina virtual y bytecode.
 * C99, sin dependencias externas. El mismo núcleo se compila a nativo
 * (CLI de pruebas) y a WebAssembly con Emscripten (navegador).
 */
#ifndef BYTEWARS_H
#define BYTEWARS_H

#include <stddef.h>
#include <stdint.h>

#define BW_VERSION "1.0.0"

/* ───────── Límites ───────── */
#define BW_MAX_SOURCE      16384
#define BW_MAX_TOKENS       2048
#define BW_MAX_AST          2048
#define BW_MAX_DEPTH          64
#define BW_MAX_CODE         2048
#define BW_MAX_VARS           64
#define BW_MAX_STACK         256
#define BW_MAX_LOOPS          32
#define BW_MAX_DIAGS          32
#define BW_MAX_NAME           24
#define BW_MAX_MSG           160
#define BW_MAX_AST_TEXT    16384
#define BW_MAX_DISASM      65536
#define BW_MAX_JSON       524288
#define BW_MAX_FRAME_JSON  65536

#define BW_MAX_ENEMIES        48
#define BW_MAX_BULLETS       128
#define BW_MAX_EXPLOSIONS     24

#define BW_VM_BUDGET         200
#define BW_REPEAT_LIMIT    10000
#define BW_WAIT_LIMIT        600
#define BW_TOP_WAVES           3

/* Variables reservadas (siempre en los primeros índices). */
enum {
    RV_HEALTH = 0,
    RV_SCORE,
    RV_ENEMIES_LEFT,
    RV_LEVEL,
    RV_SHIELD,
    RV_TICKS,
    RV_COUNT
};

/* ───────── Diagnósticos ───────── */
typedef enum {
    BW_PHASE_NONE = 0,
    BW_PHASE_LEX = 1,
    BW_PHASE_PARSE = 2,
    BW_PHASE_SEMA = 3,
    BW_PHASE_CODE = 4,
    BW_PHASE_RUN = 5,
    BW_PHASE_GAME = 6
} BwPhase;

typedef struct {
    int phase;
    int line;
    int col;
    char msg[BW_MAX_MSG];
} BwDiag;

/* ───────── Tokens ───────── */
typedef enum {
    TK_EOF = 0,
    TK_NUM,
    TK_IDENT,
    TK_START,
    TK_END,
    TK_SET,
    TK_MOVE,
    TK_SHOOT,
    TK_SHIELD,
    TK_WAIT,
    TK_REPEAT,
    TK_WHILE,
    TK_IF,
    TK_ELSE,
    TK_UP,
    TK_DOWN,
    TK_LEFT,
    TK_RIGHT,
    TK_TRUE,
    TK_FALSE,
    TK_PLUS,
    TK_MINUS,
    TK_STAR,
    TK_SLASH,
    TK_PERCENT,
    TK_LT,
    TK_GT,
    TK_LE,
    TK_GE,
    TK_EQ,
    TK_NE,
    TK_AND,
    TK_OR,
    TK_NOT,
    TK_LPAREN,
    TK_RPAREN,
    TK_LBRACE,
    TK_RBRACE,
    TK_COMMA,
    TK_COUNT
} BwTokenType;

typedef struct {
    int type;
    int line;
    int col;
    double num;
    char lexeme[BW_MAX_NAME * 2];
} BwToken;

/* ───────── AST ───────── */
typedef enum {
    AE_NUM = 0,
    AE_VAR,
    AE_CALL,
    AE_UNARY,
    AE_BINARY,
    AE_BOOL
} BwExprKind;

typedef struct BwExpr BwExpr;
struct BwExpr {
    int kind;
    int op;                 /* BwTokenType para unario/binario */
    double num;             /* AE_NUM */
    int var;                /* índice de variable resuelto por sema */
    int builtin;            /* BwBuiltin resuelto por sema */
    int argc;               /* argumentos de una llamada */
    char name[BW_MAX_NAME];
    int line;
    int col;
    BwExpr *a;
    BwExpr *b;
};

typedef enum {
    AS_BLOCK = 0,
    AS_START,
    AS_END,
    AS_SET,
    AS_MOVE,
    AS_SHOOT,
    AS_SHIELD,
    AS_WAIT,
    AS_REPEAT,
    AS_WHILE,
    AS_IF,
    AS_EXPR
} BwStmtKind;

typedef struct BwStmt BwStmt;
struct BwStmt {
    int kind;
    int line;
    int col;
    int dir;                /* 0 arriba, 1 abajo, 2 izquierda, 3 derecha */
    int var;                /* destino de SET resuelto por sema */
    char name[BW_MAX_NAME];
    BwExpr *expr;
    BwStmt *body;
    BwStmt *els;
    BwStmt *next;
};

/* Estado del compilador (arenas estáticas; se usa una instancia global). */
typedef struct {
    BwToken tokens[BW_MAX_TOKENS];
    int token_count;
    int tokens_overflow;
    BwDiag diags[BW_MAX_DIAGS];
    int diag_count;
    BwExpr expr_pool[BW_MAX_AST];
    int expr_used;
    BwStmt stmt_pool[BW_MAX_AST];
    int stmt_used;
    BwStmt *program;
    char var_names[BW_MAX_VARS][BW_MAX_NAME];
    int var_count;
    int var_readonly[BW_MAX_VARS];
    int depth;
} BwCompile;

/* ───────── Bytecode ───────── */
typedef enum {
    OP_PUSH = 0,
    OP_LOAD,
    OP_STORE,
    OP_ADD,
    OP_SUB,
    OP_MUL,
    OP_DIV,
    OP_MOD,
    OP_NEG,
    OP_NOT,
    OP_LT,
    OP_GT,
    OP_LE,
    OP_GE,
    OP_EQ,
    OP_NE,
    OP_AND,
    OP_OR,
    OP_JMP,
    OP_JZ,
    OP_JNZ,
    OP_CALL,
    OP_MOVE_UP,
    OP_MOVE_DOWN,
    OP_MOVE_LEFT,
    OP_MOVE_RIGHT,
    OP_SHOOT,
    OP_SHIELD,
    OP_WAIT,
    OP_REPEAT_START,
    OP_REPEAT_END,
    OP_HALT,
    OP_COUNT
} BwOp;

typedef struct {
    uint8_t op;
    int32_t arg;
    int16_t line;
    double num;             /* operando de PUSH (constantes decimales) */
} BwInstr;

typedef enum {
    BI_ENEMY_AHEAD = 0,
    BI_ENEMY_LEFT,
    BI_ENEMY_RIGHT,
    BI_RANDOM,
    BI_COUNT
} BwBuiltin;

typedef struct {
    int ok;
    int failed_phase;
    BwInstr code[BW_MAX_CODE];
    int code_len;
    BwDiag diags[BW_MAX_DIAGS];
    int diag_count;
    char var_names[BW_MAX_VARS][BW_MAX_NAME];
    int var_count;
    int var_readonly[BW_MAX_VARS];
    char ast_text[BW_MAX_AST_TEXT];
    char disasm[BW_MAX_DISASM];
} BwProgram;

/* ───────── VM ───────── */
typedef enum {
    VM_READY = 0,
    VM_RUNNING,
    VM_WAITING,
    VM_HALTED,
    VM_VICTORY,
    VM_DEFEAT,
    VM_ERROR
} BwVmStatus;

typedef struct {
    char name[BW_MAX_NAME];
    double value;
    int readonly;
} BwVar;

typedef struct {
    int start_pc;
    int remaining;
} BwLoopFrame;

typedef struct {
    void *ctx;
    void (*move)(void *ctx, int dir);
    void (*shoot)(void *ctx);
    void (*shield)(void *ctx);
    double (*builtin)(void *ctx, int id, double arg, int argc);
    int (*status)(void *ctx);          /* 0 en curso, 1 victoria, 2 derrota */
} BwHost;

typedef struct {
    BwInstr code[BW_MAX_CODE];
    int code_len;
    BwVar vars[BW_MAX_VARS];
    int var_count;
    double stack[BW_MAX_STACK];
    int sp;
    int pc;
    BwLoopFrame loops[BW_MAX_LOOPS];
    int loop_sp;
    int wait_ticks;
    int halt_ticks;
    int status;
    long steps;
    long ticks;
    int budget_hits;
    int has_error;
    BwDiag error;
    BwHost host;
} BwVM;

/* ───────── Juego ───────── */
typedef struct {
    double x, y;
    double speed;
    double phase;
    int hp;
    int type;              /* 0 explorador, 1 cazador, 2 tanque */
    int alive;
    int fire_timer;
    int hit;
} BwEnemy;

typedef struct {
    double x, y, vy;
    int alive;
    int friendly;
    int damage;
} BwBullet;

typedef struct {
    double x, y;
    int life;
    int max_life;
    int kind;
} BwExplosion;

typedef struct {
    double px, py;
    int health;
    int score;
    int level;
    int wave;
    int shield_ticks;
    int shield_cooldown;
    int shoot_cooldown;
    int ticks;
    BwEnemy enemies[BW_MAX_ENEMIES];
    BwBullet bullets[BW_MAX_BULLETS];
    BwExplosion explosions[BW_MAX_EXPLOSIONS];
    int spawn_left;
    int spawn_timer;
    int alive_enemies;
    int game_over;         /* 0 en curso, 1 victoria, 2 derrota */
    uint32_t rng;
    int hit_flash;
    int width;
    int height;
} BwGame;

/* ───────── API ───────── */
void bw_diag(BwCompile *c, int phase, int line, int col, const char *fmt, ...);

const char *bw_token_name(int type);
const char *bw_op_name(int op);
const char *bw_builtin_name(int id);
const char *bw_phase_name(int phase);
const char *bw_status_name(int status);
int bw_suggest(const char *word, const char *const *options, int count);
int bw_equal_ci(const char *a, const char *b);

int bw_lex(BwCompile *c, const char *src);
BwStmt *bw_parse(BwCompile *c);
int bw_sema(BwCompile *c);
int bw_codegen(BwCompile *c, BwProgram *p);
void bw_ast_text(BwCompile *c, char *out, size_t cap);
void bw_disasm(const BwProgram *p, char *out, size_t cap);

int bw_compile_source(const char *src, BwProgram *p, BwCompile *c);
void bw_compile_json(const BwProgram *p, const BwCompile *c, char *out, size_t cap);

void bw_vm_init(BwVM *vm, const BwProgram *p, BwHost host);
void bw_vm_reset(BwVM *vm);
int bw_vm_step(BwVM *vm);
void bw_vm_tick(BwVM *vm, int budget);
void bw_vm_set_reserved(BwVM *vm, int id, double value);

void bw_game_init(BwGame *g, int level, uint32_t seed);
void bw_game_tick(BwGame *g);
void bw_game_move(BwGame *g, int dir);
void bw_game_shoot(BwGame *g);
void bw_game_shield(BwGame *g);
double bw_game_builtin(BwGame *g, int id, double arg, int argc);
int bw_game_status(const BwGame *g);

void bw_vm_json(const BwVM *vm, char *out, size_t cap);
void bw_game_json(const BwGame *g, char *out, size_t cap);
void bw_frame_json(const BwVM *vm, const BwGame *g, char *out, size_t cap);

#endif /* BYTEWARS_H */
