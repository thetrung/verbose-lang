#!/usr/bin/env bash
# Build and benchmark the VerBose benchmark suite.
# For each benchmark: compile with --no-run, time one run of the binary,
# and record the binary size. Prints a markdown-style table.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
VERBBOSE="${ROOT}/../verbose"

# 1:1 ports of the benchLANG suite (primes, fib, mandelbrot).
BENCHMARKS=(primes fib mandelbrot)

printf '%-14s %10s %14s\n' "benchmark" "time(s)" "binary(size)"
printf '%-14s %10s %14s\n' "---------" "-------" "------------"

for b in "${BENCHMARKS[@]}"; do
  vb="${ROOT}/bench_${b}.vb"
  bin="${ROOT}/bench_${b}"
  "${VERBBOSE}" "${vb}" --no-run
  best=""
  for _ in 1 2 3; do
    start=$(date +%s.%N)
    "${bin}" > /dev/null
    end=$(date +%s.%N)
    elapsed=$(awk -v s="${start}" -v e="${end}" 'BEGIN { printf "%.3f", e - s }')
    if [ -z "${best}" ] || awk -v a="${elapsed}" -v b="${best}" 'BEGIN { exit !(a < b) }'; then
      best="${elapsed}"
    fi
  done
  size=$(stat -c %s "${bin}")
  printf '%-14s %10s %14s\n' "${b}" "${best}" "${size}"
done
