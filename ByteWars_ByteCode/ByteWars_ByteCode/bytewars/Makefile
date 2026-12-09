# BYTE WARS — compilación del núcleo en C.
CC      ?= gcc
CFLAGS  ?= -std=c99 -O2 -Wall -Wextra -Iinclude
LDFLAGS ?= -lm

SRC      = src/util.c src/lexer.c src/parser.c src/sema.c src/codegen.c \
           src/compiler.c src/vm.c src/game.c src/json.c
CLI_SRC  = $(SRC) src/cli.c
TEST_SRC = $(SRC) tests/test_bytewars.c

.PHONY: all cli test asan clean wasm

all: cli test

build:
	mkdir -p build

cli: build
	$(CC) $(CFLAGS) -o build/bytewars_cli $(CLI_SRC) $(LDFLAGS)

test: build
	$(CC) $(CFLAGS) -o build/test_bytewars $(TEST_SRC) $(LDFLAGS)
	./build/test_bytewars

asan: build
	$(CC) $(CFLAGS) -g -fsanitize=address,undefined -fno-omit-frame-pointer \
		-o build/test_bytewars_asan $(TEST_SRC) $(LDFLAGS)
	./build/test_bytewars_asan

wasm:
	bash ../scripts/build-bytewars.sh

clean:
	rm -rf build
