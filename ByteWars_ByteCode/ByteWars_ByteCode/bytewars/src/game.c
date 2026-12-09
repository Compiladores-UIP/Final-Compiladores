/* Motor del juego: nave, enemigos, balas, escudo y oleadas.
 * Determinista: todo el azar usa un PRNG xorshift con semilla fija. */
#include "bytewars.h"

#include <math.h>
#include <string.h>

#define BW_ARENA_W 480.0
#define BW_ARENA_H 640.0
#define BW_PLAYER_MIN_X 24.0
#define BW_PLAYER_MAX_X 456.0
#define BW_PLAYER_MIN_Y 330.0
#define BW_PLAYER_MAX_Y 604.0

static uint32_t rnd(BwGame *g) {
    uint32_t x = g->rng;
    x ^= x << 13;
    x ^= x >> 17;
    x ^= x << 5;
    g->rng = x;
    return x;
}

static double frand(BwGame *g, double max) {
    if (max <= 0) return 0;
    return (double)(rnd(g) % 100000) / 100000.0 * max;
}

static void add_explosion(BwGame *g, double x, double y, int kind) {
    int slot = -1;
    for (int i = 0; i < BW_MAX_EXPLOSIONS; i++) {
        if (g->explosions[i].life <= 0) { slot = i; break; }
    }
    if (slot < 0) {
        int low = 0;
        for (int i = 1; i < BW_MAX_EXPLOSIONS; i++)
            if (g->explosions[i].life < g->explosions[low].life) low = i;
        slot = low;
    }
    BwExplosion *e = &g->explosions[slot];
    e->x = x;
    e->y = y;
    e->life = kind == 2 ? 36 : 24;
    e->max_life = e->life;
    e->kind = kind;
}

static void spawn_bullet(BwGame *g, double x, double y, double vy, int friendly, int damage) {
    for (int i = 0; i < BW_MAX_BULLETS; i++) {
        if (!g->bullets[i].alive) {
            BwBullet *b = &g->bullets[i];
            b->x = x;
            b->y = y;
            b->vy = vy;
            b->friendly = friendly;
            b->damage = damage;
            b->alive = 1;
            return;
        }
    }
}

static void kill_enemy(BwGame *g, BwEnemy *e) {
    if (!e->alive) return;
    e->alive = 0;
    if (g->alive_enemies > 0) g->alive_enemies--;
    add_explosion(g, e->x, e->y, 1);
}

static void damage_player(BwGame *g, int amount) {
    if (g->shield_ticks > 0) return;
    g->health -= amount;
    if (g->health < 0) g->health = 0;
    g->hit_flash = 8;
}

static void start_wave(BwGame *g) {
    g->wave++;
    if (g->wave > BW_TOP_WAVES) {
        g->game_over = 1;
        return;
    }
    g->spawn_left = 3 + g->level + g->wave;
    g->spawn_timer = 20;
}

static void spawn_enemy(BwGame *g) {
    int slot = -1;
    for (int i = 0; i < BW_MAX_ENEMIES; i++) {
        if (!g->enemies[i].alive) { slot = i; break; }
    }
    if (slot < 0) return;
    BwEnemy *e = &g->enemies[slot];
    memset(e, 0, sizeof *e);
    int roll = (int)(rnd(g) % 100);
    int type = 0;
    if (g->level >= 2 && g->wave >= 2 && roll < 20) type = 2;
    else if ((g->level >= 2 || g->wave >= 2) && roll < 45) type = 1;
    e->type = type;
    e->hp = 1 + type;
    e->x = 40.0 + frand(g, BW_ARENA_W - 80.0);
    e->y = -24.0 - frand(g, 40.0);
    e->speed = 0.34 + 0.05 * g->level + 0.035 * g->wave + 0.08 * type;
    e->phase = frand(g, 6.283);
    e->fire_timer = 90 + (int)(rnd(g) % 150);
    e->alive = 1;
    e->hit = 0;
    g->alive_enemies++;
}

void bw_game_init(BwGame *g, int level, uint32_t seed) {
    memset(g, 0, sizeof *g);
    g->width = (int)BW_ARENA_W;
    g->height = (int)BW_ARENA_H;
    g->px = BW_ARENA_W / 2.0;
    g->py = 560.0;
    g->health = 100;
    g->level = level < 1 ? 1 : (level > 3 ? 3 : level);
    g->wave = 0;
    g->game_over = 0;
    g->rng = seed ? seed : 0xB17E0A55u;
    g->spawn_timer = 30;
    start_wave(g);
}

void bw_game_move(BwGame *g, int dir) {
    const double step = 16.0;
    if (dir == 0) g->py -= 18.0;
    else if (dir == 1) g->py += 18.0;
    else if (dir == 2) g->px -= step;
    else if (dir == 3) g->px += step;
    if (g->px < BW_PLAYER_MIN_X) g->px = BW_PLAYER_MIN_X;
    if (g->px > BW_PLAYER_MAX_X) g->px = BW_PLAYER_MAX_X;
    if (g->py < BW_PLAYER_MIN_Y) g->py = BW_PLAYER_MIN_Y;
    if (g->py > BW_PLAYER_MAX_Y) g->py = BW_PLAYER_MAX_Y;
}

void bw_game_shoot(BwGame *g) {
    if (g->shoot_cooldown > 0 || g->game_over) return;
    spawn_bullet(g, g->px, g->py - 22.0, -7.0, 1, 1);
    g->shoot_cooldown = 7;
}

void bw_game_shield(BwGame *g) {
    if (g->shield_cooldown > 0 || g->game_over) return;
    g->shield_ticks = 180;
    g->shield_cooldown = 600;
    add_explosion(g, g->px, g->py, 2);
}

double bw_game_builtin(BwGame *g, int id, double arg, int argc) {
    (void)argc;
    switch (id) {
        case BI_ENEMY_AHEAD:
            for (int i = 0; i < BW_MAX_ENEMIES; i++) {
                BwEnemy *e = &g->enemies[i];
                if (e->alive && e->y < g->py - 8 && fabs(e->x - g->px) < 30.0) return 1;
            }
            return 0;
        case BI_ENEMY_LEFT:
            for (int i = 0; i < BW_MAX_ENEMIES; i++) {
                BwEnemy *e = &g->enemies[i];
                if (e->alive && e->y < g->py && e->x < g->px - 16.0) return 1;
            }
            return 0;
        case BI_ENEMY_RIGHT:
            for (int i = 0; i < BW_MAX_ENEMIES; i++) {
                BwEnemy *e = &g->enemies[i];
                if (e->alive && e->y < g->py && e->x > g->px + 16.0) return 1;
            }
            return 0;
        case BI_RANDOM: {
            int n = (int)arg;
            if (n <= 0) return 0;
            return (double)(rnd(g) % (uint32_t)n);
        }
        default:
            return 0;
    }
}

void bw_game_tick(BwGame *g) {
    if (g->game_over) return;
    g->ticks++;

    if (g->shoot_cooldown > 0) g->shoot_cooldown--;
    if (g->shield_cooldown > 0) g->shield_cooldown--;
    if (g->shield_ticks > 0) g->shield_ticks--;
    if (g->hit_flash > 0) g->hit_flash--;

    if (g->spawn_left > 0) {
        if (--g->spawn_timer <= 0) {
            spawn_enemy(g);
            g->spawn_left--;
            g->spawn_timer = 34 - g->level * 3;
            if (g->spawn_timer < 10) g->spawn_timer = 10;
        }
    }

    for (int i = 0; i < BW_MAX_ENEMIES; i++) {
        BwEnemy *e = &g->enemies[i];
        if (!e->alive) continue;
        if (e->hit > 0) e->hit--;
        e->y += e->speed;
        e->x += sin(e->phase + g->ticks * 0.03) * 0.8;
        if (e->x < 18) e->x = 18;
        if (e->x > BW_ARENA_W - 18) e->x = BW_ARENA_W - 18;

        if (e->fire_timer > 0) e->fire_timer--;
        if (e->fire_timer <= 0 && e->y > 20 && e->y < 380) {
            spawn_bullet(g, e->x, e->y + 16.0, 2.1 + g->level * 0.15, 0, 9 + e->type * 3);
            e->fire_timer = 160 + (int)(rnd(g) % 180);
        }

        if (e->y > BW_ARENA_H - 28) {
            damage_player(g, 15);
            kill_enemy(g, e);
        }
    }

    for (int i = 0; i < BW_MAX_BULLETS; i++) {
        BwBullet *b = &g->bullets[i];
        if (!b->alive) continue;
        b->y += b->vy;
        if (b->y < -24 || b->y > BW_ARENA_H + 24) b->alive = 0;
    }

    /* Balas del jugador contra enemigos. */
    for (int i = 0; i < BW_MAX_BULLETS; i++) {
        BwBullet *b = &g->bullets[i];
        if (!b->alive || !b->friendly) continue;
        for (int j = 0; j < BW_MAX_ENEMIES; j++) {
            BwEnemy *e = &g->enemies[j];
            if (!e->alive) continue;
            if (fabs(b->x - e->x) < 16.0 && fabs(b->y - e->y) < 18.0) {
                b->alive = 0;
                e->hp -= b->damage;
                e->hit = 6;
                if (e->hp <= 0) {
                    g->score += 10 + e->type * 10;
                    kill_enemy(g, e);
                } else {
                    add_explosion(g, b->x, b->y, 0);
                }
                break;
            }
        }
    }

    /* Balas enemigas contra el jugador. */
    for (int i = 0; i < BW_MAX_BULLETS; i++) {
        BwBullet *b = &g->bullets[i];
        if (!b->alive || b->friendly) continue;
        if (fabs(b->x - g->px) < 16.0 && fabs(b->y - g->py) < 18.0) {
            b->alive = 0;
            if (g->shield_ticks > 0) add_explosion(g, b->x, b->y, 2);
            else {
                damage_player(g, b->damage);
                add_explosion(g, b->x, b->y, 1);
            }
        }
    }

    /* Colisión directa de un enemigo con la nave. */
    for (int i = 0; i < BW_MAX_ENEMIES; i++) {
        BwEnemy *e = &g->enemies[i];
        if (!e->alive) continue;
        if (fabs(e->x - g->px) < 24.0 && fabs(e->y - g->py) < 26.0) {
            damage_player(g, 20);
            kill_enemy(g, e);
        }
    }

    for (int i = 0; i < BW_MAX_EXPLOSIONS; i++) {
        if (g->explosions[i].life > 0) g->explosions[i].life--;
    }

    if (g->health <= 0) {
        g->game_over = 2;
        return;
    }

    if (g->spawn_left == 0 && g->alive_enemies == 0) {
        if (g->wave >= BW_TOP_WAVES) g->game_over = 1;
        else start_wave(g);
    }
}

int bw_game_status(const BwGame *g) {
    return g->game_over;
}
