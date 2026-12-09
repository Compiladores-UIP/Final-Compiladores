/* Máquina virtual de pila de BYTE WARS. */
#include "bytewars.h"

#include <math.h>
#include <stdarg.h>
#include <stdio.h>
#include <string.h>

static void vm_fail(BwVM *vm, int line, const char *fmt, ...) {
    if (vm->has_error) return;
    vm->has_error = 1;
    vm->status = VM_ERROR;
    vm->error.phase = BW_PHASE_RUN;
    vm->error.line = line;
    vm->error.col = 0;
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(vm->error.msg, sizeof vm->error.msg, fmt, ap);
    va_end(ap);
}

static int push(BwVM *vm, double v, int line) {
    if (vm->sp >= BW_MAX_STACK) {
        vm_fail(vm, line, "Desbordamiento de pila de la VM (máximo %d valores)", BW_MAX_STACK);
        return 0;
    }
    vm->stack[vm->sp++] = v;
    return 1;
}

static int pop(BwVM *vm, double *v, int line) {
    if (vm->sp <= 0) {
        vm_fail(vm, line, "Pila vacía: la instrucción intentó sacar un valor que no existe");
        return 0;
    }
    *v = vm->stack[--vm->sp];
    return 1;
}

static int pop2(BwVM *vm, double *a, double *b, int line) {
    if (!pop(vm, b, line)) return 0;
    if (!pop(vm, a, line)) return 0;
    return 1;
}

static int jump_to(BwVM *vm, int target, int line) {
    if (target < 0 || target >= vm->code_len) {
        vm_fail(vm, line, "Salto inválido a la dirección %d", target);
        return 0;
    }
    vm->pc = target;
    return 1;
}

void bw_vm_init(BwVM *vm, const BwProgram *p, BwHost host) {
    memset(vm, 0, sizeof *vm);
    vm->code_len = p->code_len;
    for (int i = 0; i < p->code_len; i++) vm->code[i] = p->code[i];
    vm->var_count = p->var_count;
    for (int i = 0; i < p->var_count; i++) {
        size_t n = strlen(p->var_names[i]);
        if (n >= BW_MAX_NAME) n = BW_MAX_NAME - 1;
        memcpy(vm->vars[i].name, p->var_names[i], n);
        vm->vars[i].name[n] = 0;
        vm->vars[i].readonly = p->var_readonly[i];
        vm->vars[i].value = 0;
    }
    vm->status = VM_READY;
    vm->host = host;
}

void bw_vm_reset(BwVM *vm) {
    vm->pc = 0;
    vm->sp = 0;
    vm->loop_sp = 0;
    vm->wait_ticks = 0;
    vm->halt_ticks = 0;
    vm->status = VM_RUNNING;
    vm->steps = 0;
    vm->ticks = 0;
    vm->budget_hits = 0;
    vm->has_error = 0;
    memset(&vm->error, 0, sizeof vm->error);
    for (int i = 0; i < vm->var_count; i++) vm->vars[i].value = 0;
}

void bw_vm_set_reserved(BwVM *vm, int id, double value) {
    if (id >= 0 && id < RV_COUNT && id < vm->var_count) vm->vars[id].value = value;
}

int bw_vm_step(BwVM *vm) {
    if (vm->status == VM_WAITING) {
        if (--vm->wait_ticks <= 0) {
            vm->wait_ticks = 0;
            vm->status = VM_RUNNING;
        }
        return vm->status;
    }
    if (vm->status != VM_RUNNING) return vm->status;
    if (vm->pc < 0 || vm->pc >= vm->code_len) {
        vm_fail(vm, 0, "Contador de programa fuera del bytecode (%d)", vm->pc);
        return vm->status;
    }

    BwInstr in = vm->code[vm->pc++];
    int line = in.line;
    double a = 0, b = 0;
    vm->steps++;

    switch (in.op) {
        case OP_PUSH:
            push(vm, in.num, line);
            break;
        case OP_LOAD:
            if (in.arg < 0 || in.arg >= vm->var_count) {
                vm_fail(vm, line, "Variable inválida en LOAD (%d)", in.arg);
                break;
            }
            push(vm, vm->vars[in.arg].value, line);
            break;
        case OP_STORE:
            if (in.arg < 0 || in.arg >= vm->var_count) {
                vm_fail(vm, line, "Variable inválida en STORE (%d)", in.arg);
                break;
            }
            if (pop(vm, &a, line)) vm->vars[in.arg].value = a;
            break;
        case OP_ADD:
            if (pop2(vm, &a, &b, line)) push(vm, a + b, line);
            break;
        case OP_SUB:
            if (pop2(vm, &a, &b, line)) push(vm, a - b, line);
            break;
        case OP_MUL:
            if (pop2(vm, &a, &b, line)) push(vm, a * b, line);
            break;
        case OP_DIV:
            if (pop2(vm, &a, &b, line)) {
                if (b == 0) vm_fail(vm, line, "División entre cero en ejecución");
                else push(vm, a / b, line);
            }
            break;
        case OP_MOD:
            if (pop2(vm, &a, &b, line)) {
                if (b == 0) vm_fail(vm, line, "Módulo entre cero en ejecución");
                else push(vm, fmod(a, b), line);
            }
            break;
        case OP_NEG:
            if (pop(vm, &a, line)) push(vm, -a, line);
            break;
        case OP_NOT:
            if (pop(vm, &a, line)) push(vm, a == 0 ? 1 : 0, line);
            break;
        case OP_LT:
            if (pop2(vm, &a, &b, line)) push(vm, a < b, line);
            break;
        case OP_GT:
            if (pop2(vm, &a, &b, line)) push(vm, a > b, line);
            break;
        case OP_LE:
            if (pop2(vm, &a, &b, line)) push(vm, a <= b, line);
            break;
        case OP_GE:
            if (pop2(vm, &a, &b, line)) push(vm, a >= b, line);
            break;
        case OP_EQ:
            if (pop2(vm, &a, &b, line)) push(vm, a == b, line);
            break;
        case OP_NE:
            if (pop2(vm, &a, &b, line)) push(vm, a != b, line);
            break;
        case OP_AND:
            if (pop2(vm, &a, &b, line)) push(vm, (a != 0 && b != 0) ? 1 : 0, line);
            break;
        case OP_OR:
            if (pop2(vm, &a, &b, line)) push(vm, (a != 0 || b != 0) ? 1 : 0, line);
            break;
        case OP_JMP:
            jump_to(vm, in.arg, line);
            break;
        case OP_JZ:
            if (pop(vm, &a, line) && a == 0) jump_to(vm, in.arg, line);
            break;
        case OP_JNZ:
            if (pop(vm, &a, line) && a != 0) jump_to(vm, in.arg, line);
            break;
        case OP_CALL: {
            int id = in.arg;
            int argc = (id == BI_RANDOM) ? 1 : 0;
            double arg = 0;
            if (argc == 1 && !pop(vm, &arg, line)) break;
            if (id < 0 || id >= BI_COUNT) {
                vm_fail(vm, line, "Función integrada inválida (%d)", id);
                break;
            }
            double result = vm->host.builtin ? vm->host.builtin(vm->host.ctx, id, arg, argc) : 0;
            push(vm, result, line);
            break;
        }
        case OP_MOVE_UP:
            if (vm->host.move) vm->host.move(vm->host.ctx, 0);
            break;
        case OP_MOVE_DOWN:
            if (vm->host.move) vm->host.move(vm->host.ctx, 1);
            break;
        case OP_MOVE_LEFT:
            if (vm->host.move) vm->host.move(vm->host.ctx, 2);
            break;
        case OP_MOVE_RIGHT:
            if (vm->host.move) vm->host.move(vm->host.ctx, 3);
            break;
        case OP_SHOOT:
            if (vm->host.shoot) vm->host.shoot(vm->host.ctx);
            break;
        case OP_SHIELD:
            if (vm->host.shield) vm->host.shield(vm->host.ctx);
            break;
        case OP_WAIT:
            if (pop(vm, &a, line)) {
                int n = (int)a;
                if (n < 0) n = 0;
                if (n > BW_WAIT_LIMIT) n = BW_WAIT_LIMIT;
                vm->wait_ticks = n;
                if (n > 0) vm->status = VM_WAITING;
            }
            break;
        case OP_REPEAT_START:
            if (pop(vm, &a, line)) {
                long count = (long)a;
                if (count <= 0) {
                    jump_to(vm, in.arg, line);
                } else {
                    if (vm->loop_sp >= BW_MAX_LOOPS) {
                        vm_fail(vm, line, "Demasiados REPEAT anidados (máximo %d)", BW_MAX_LOOPS);
                        break;
                    }
                    if (count > BW_REPEAT_LIMIT) count = BW_REPEAT_LIMIT;
                    vm->loops[vm->loop_sp].start_pc = vm->pc;
                    vm->loops[vm->loop_sp].remaining = (int)count;
                    vm->loop_sp++;
                }
            }
            break;
        case OP_REPEAT_END:
            if (vm->loop_sp <= 0) {
                vm_fail(vm, line, "REPEAT_END sin un REPEAT_START activo");
                break;
            } else {
                BwLoopFrame *f = &vm->loops[vm->loop_sp - 1];
                f->remaining--;
                if (f->remaining > 0) vm->pc = f->start_pc;
                else vm->loop_sp--;
            }
            break;
        case OP_HALT:
            vm->status = VM_HALTED;
            vm->halt_ticks = 0;
            break;
        default:
            vm_fail(vm, line, "Opcode desconocido (%d)", in.op);
            break;
    }

    if (vm->status == VM_RUNNING && vm->host.status) {
        int hs = vm->host.status(vm->host.ctx);
        if (hs == 1) vm->status = VM_VICTORY;
        else if (hs == 2) vm->status = VM_DEFEAT;
    }
    return vm->status;
}

void bw_vm_tick(BwVM *vm, int budget) {
    if (!vm) return;
    if (budget <= 0) budget = BW_VM_BUDGET;

    if (vm->status == VM_HALTED) {
        if (++vm->halt_ticks < 30) {
            vm->ticks++;
            return;
        }
        vm->pc = 0;
        vm->sp = 0;
        vm->loop_sp = 0;
        vm->wait_ticks = 0;
        vm->halt_ticks = 0;
        vm->status = VM_RUNNING;
    }
    if (vm->status != VM_RUNNING && vm->status != VM_WAITING) {
        vm->ticks++;
        return;
    }
    if (vm->status == VM_WAITING) {
        bw_vm_step(vm);
        if (vm->status != VM_RUNNING) {
            vm->ticks++;
            return;
        }
    }

    int n = 0;
    while (vm->status == VM_RUNNING && n < budget) {
        bw_vm_step(vm);
        n++;
    }
    if (n >= budget && vm->status == VM_RUNNING) vm->budget_hits++;
    vm->ticks++;
}
