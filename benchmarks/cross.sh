#!/usr/bin/env bash
# Cross-language benchmark runner: builds the VerBose suite plus the C/Zig/Rust/
# Go/Odin ports, verifies every port emits the C reference checksum, then times
# all languages on this machine (best of 3 runs) and prints a markdown table
# (time · stripped binary size). Toolchains are optional — a language whose
# compiler is missing is skipped.
#
# Usage: ./cross.sh   (from benchmarks/; expects ../verbose for the VerBose ports)
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
OUT="$(mktemp -d)"
trap 'rm -rf "$OUT"' EXIT

EXPECT_PRIMES=539777
EXPECT_FIB=433494437
EXPECT_MANDEL=199372603

run3() {
  local best="" s e el i
  for i in 1 2 3; do
    s=$(date +%s.%N)
    "$@" > /dev/null 2>&1
    e=$(date +%s.%N)
    el=$(awk -v s="$s" -v e="$e" 'BEGIN { printf "%.3f", e - s }')
    if [ -z "$best" ] || awk -v a="$el" -v b="$best" 'BEGIN { exit !(a < b) }'; then
      best="$el"
    fi
  done
  echo "$best"
}

stripped_size() {
  cp "$1" "$1.sz"
  strip "$1.sz"
  stat -c %s "$1.sz"
  rm -f "$1.sz"
}

# digits-only checksum of a run (handles "primes=539777", "fib43=433494437"
# and bare "539777"): take everything after the last '=', then digits only.
# 2>&1 because Zig's std.debug.print goes to stderr.
checksum() {
  local out
  out="$("$@" 2>&1)"
  if [[ "$out" == *=* ]]; then out="${out##*=}"; fi
  printf '%s' "$out" | tr -cd '0-9'
}

# --- VerBose ports (three binaries, built by the repo compiler) ---
VB_BINS=()
if [ -x "$ROOT/../verbose" ]; then
  for b in primes fib mandelbrot; do
    (cd "$ROOT" && "$ROOT/../verbose" "bench_$b.vb" --no-run)
    VB_BINS+=("$ROOT/bench_$b")
  done
fi

# --- C reference (single binary, argv modes) ---
C_BIN=""
if [ -d "$ROOT/c" ] && command -v clang >/dev/null; then
  clang -O2 "$ROOT/c/bench.c" -o "$OUT/c"
  C_BIN="$OUT/c"
fi

# --- Zig ports ---
ZIG_BINS=()
if [ -d "$ROOT/zig" ] && command -v zig >/dev/null; then
  for b in primes fib mandelbrot; do
    zig build-exe "$ROOT/zig/bench_$b.zig" -O ReleaseSafe -femit-bin="$OUT/${b}_zig"
    ZIG_BINS+=("$OUT/${b}_zig")
  done
fi

# --- Rust / Go / Odin ports (single binaries, argv modes) ---
RUST_BIN=""
if [ -d "$ROOT/rust" ] && command -v rustc >/dev/null; then
  rustc -O "$ROOT/rust/bench.rs" -o "$OUT/rust"
  RUST_BIN="$OUT/rust"
fi
GO_BIN=""
if [ -d "$ROOT/go" ] && command -v go >/dev/null; then
  (cd "$ROOT/go" && go build -o "$OUT/go" bench.go)
  GO_BIN="$OUT/go"
fi
ODIN_BIN=""
if [ -d "$ROOT/odin" ] && command -v odin >/dev/null; then
  odin build "$ROOT/odin/bench.odin" -file -o:speed -out:"$OUT/odin"
  ODIN_BIN="$OUT/odin"
fi

# --- Checksum verification against the C reference ---
fail=0
if [ -n "$C_BIN" ]; then
  for pair in "primes $EXPECT_PRIMES" "fib $EXPECT_FIB" "mandelbrot $EXPECT_MANDEL"; do
    set -- $pair
    got=$(checksum "$C_BIN" "$1")
    if [ "$got" != "$2" ]; then echo "C reference $1: got $got, want $2" >&2; fail=1; fi
  done
fi
verify() { # label, binary, mode-or-empty, expect
  local label="$1" bin="$2" mode="$3" want="$4" got
  if [ -z "$bin" ]; then return 0; fi
  if [ -n "$mode" ]; then got=$(checksum "$bin" "$mode"); else got=$(checksum "$bin"); fi
  if [ "$got" != "$want" ]; then echo "$label: got $got, want $want" >&2; fail=1; fi
}
verify "VerBose primes" "${VB_BINS[0]:-}" "" "$EXPECT_PRIMES"
verify "VerBose fib" "${VB_BINS[1]:-}" "" "$EXPECT_FIB"
verify "VerBose mandelbrot" "${VB_BINS[2]:-}" "" "$EXPECT_MANDEL"
verify "Zig primes" "${ZIG_BINS[0]:-}" "" "$EXPECT_PRIMES"
verify "Zig fib" "${ZIG_BINS[1]:-}" "" "$EXPECT_FIB"
verify "Zig mandelbrot" "${ZIG_BINS[2]:-}" "" "$EXPECT_MANDEL"
verify "Rust primes" "$RUST_BIN" primes "$EXPECT_PRIMES"
verify "Rust fib" "$RUST_BIN" fib "$EXPECT_FIB"
verify "Rust mandelbrot" "$RUST_BIN" mandelbrot "$EXPECT_MANDEL"
verify "Go primes" "$GO_BIN" primes "$EXPECT_PRIMES"
verify "Go fib" "$GO_BIN" fib "$EXPECT_FIB"
verify "Go mandelbrot" "$GO_BIN" mandelbrot "$EXPECT_MANDEL"
verify "Odin primes" "$ODIN_BIN" primes "$EXPECT_PRIMES"
verify "Odin fib" "$ODIN_BIN" fib "$EXPECT_FIB"
verify "Odin mandelbrot" "$ODIN_BIN" mandelbrot "$EXPECT_MANDEL"
if [ "$fail" != 0 ]; then echo "checksum verification FAILED" >&2; exit 1; fi
echo "All checksums verified against the C reference."

# --- Timing table ---
idx_for() { case "$1" in primes) echo 0 ;; fib) echo 1 ;; mandelbrot) echo 2 ;; esac; }
printf '%-14s %10s %14s\n' "benchmark" "time(s)" "size(stripped)"
printf '%-14s %10s %14s\n' "---------" "-------" "------------"
row() { # label, cmd..., size-binary
  local label="$1"; shift
  local bin="${@: -1}"
  local args=("${@:1:$#-1}")
  local t sz
  t=$(run3 "${args[@]}")
  sz=$(stripped_size "$bin")
  printf '%-14s %10s %14s\n' "$label" "$t" "$sz"
}
if [ -n "${VB_BINS[0]:-}" ]; then
  for b in primes fib mandelbrot; do
    i=$(idx_for "$b")
    row "vb-$b" "${VB_BINS[$i]}" "${VB_BINS[$i]}"
  done
fi
[ -n "$C_BIN" ] && for b in primes fib mandelbrot; do row "c-$b" "$C_BIN" "$b" "$C_BIN"; done
if [ -n "${ZIG_BINS[0]:-}" ]; then
  for b in primes fib mandelbrot; do
    i=$(idx_for "$b")
    row "zig-$b" "${ZIG_BINS[$i]}" "${ZIG_BINS[$i]}"
  done
fi
[ -n "$RUST_BIN" ] && for b in primes fib mandelbrot; do row "rust-$b" "$RUST_BIN" "$b" "$RUST_BIN"; done
[ -n "$GO_BIN" ] && for b in primes fib mandelbrot; do row "go-$b" "$GO_BIN" "$b" "$GO_BIN"; done
[ -n "$ODIN_BIN" ] && for b in primes fib mandelbrot; do row "odin-$b" "$ODIN_BIN" "$b" "$ODIN_BIN"; done