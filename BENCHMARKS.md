# Benchmarks

VerBose-Lang ships a cross-language benchmark suite in [`benchmarks/`](benchmarks/). Each benchmark is a self-contained program with a known-correct result (verified at runtime). VerBose compiles with `clang -O2`.

## Methodology — fair comparison

The workloads are **1:1 ports** of the [benchLANG](https://github.com/GlebOlsen/benchLANG) suite. To make the comparison fair:

- **Same machine, comparable compiler flags** — all six languages are compiled and timed on this machine (AMD Ryzen 7 8700G): C with `clang -O2` (clang 23.1.5), Zig with `-O ReleaseSafe` (zig 0.17.1), Rust with `rustc -O` (rustc 1.100.1), Go with `go build` (go1.27.4), Odin with `-o:speed` (odin dev-2026-10:84bc3fc21 — note: Odin's default `-o:minimal` is ~4× slower on mandelbrot, so the release flag is required for a fair number). Times are best of 3 runs. So this is a true apples-to-apples comparison — no cross-hardware columns.
  - The reference sources live on the [`bench-c-zig`](https://github.com/thetrung/verbose-lang/tree/bench-c-zig) branch (kept off `main` to keep the repo free of external toolchain dependencies): `benchmarks/c`, `benchmarks/zig`, `benchmarks/rust`, `benchmarks/go`, `benchmarks/odin`. Restore with `git checkout bench-c-zig -- benchmarks/c benchmarks/zig benchmarks/rust benchmarks/go benchmarks/odin`.
- **Identical workloads, naive implementations** — the benchLANG suite is naive across C, Rust, Zig and Go (no SIMD, no intrinsics, no cache tricks), so it's a clean "non-trick" benchmark set. Every port (VerBose, Zig, Rust, Go, Odin) is verified to emit the **identical checksum** to the C reference (primes 539777, fib 433494437, mandelbrot 199372603), proving a faithful port.
- **Compiler-maturity caveat** — C's compiler has decades of accumulated optimization that VerBose's (new) compiler does not yet have, so VerBose is competitive but not always faster in raw speed. VerBose's clear advantage is **binary size**.

## VerBose results (v0.18.3, x86-64, clang -O2, best of 3)

| Benchmark | Workload | Time | Binary size (stripped) |
| --- | --- | --- | --- |
| Primes | trial division below 8,000,000 | 0.594 s | 14,472 B |
| Fib | naive recursive `fib(43)` | 1.050 s | 14,472 B |
| Mandelbrot | 2048×2048 pixels, 256 iterations | 0.422 s | 14,472 B |

## Cross-language comparison — all six languages measured on this machine

Identical workloads, checksums verified identical to the C reference, best of 3 runs, stripped binary sizes. Lower is better.

| Benchmark | VerBose | C | Zig | Rust | Go | Odin |
| --- | --- | --- | --- | --- | --- | --- |
| Primes (8M) | **0.594 s** · 14.5 KB | 0.596 s · 14.5 KB | 0.596 s · 565 KB | 0.599 s · 342 KB | 0.692 s · 1.5 MB | 0.596 s · 216 KB |
| Fib (fib 43) | 1.050 s · 14.5 KB | 0.953 s · 14.5 KB | 1.469 s · 565 KB | **0.952 s** · 342 KB | 1.811 s · 1.5 MB | **0.952 s** · 216 KB |
| Mandelbrot (2048²×256) | **0.422 s** · 14.5 KB | 0.665 s · 14.5 KB | 0.438 s · 565 KB | **0.421 s** · 342 KB | 0.425 s · 1.5 MB | **0.422 s** · 216 KB |

Each cell shows `time · stripped binary size`. Toolchains: VerBose 0.18.3 (clang -O2), clang 23.1.5 `-O2`, zig 0.17.1 `-O ReleaseSafe`, rustc 1.100.1 `-O`, go1.27.4 `go build`, odin dev-2026-10 `-o:speed`.

For reference, the published [benchLANG](https://github.com/GlebOlsen/benchLANG) run (15 November 2026, Nix-pinned toolchains, Ryzen 9 5900X @ 3.5 GHz) reported Rust 0.75/1.22/0.55 s and Go 0.75/2.32/0.56 s on different hardware — same ranking shape, slower absolute times.

### Highlights

- **Fastest on primes** — VerBose 0.594 s beats C/Zig/Odin (0.596 s), Rust (0.599 s) and Go (0.692 s).
- **Effectively tied for fastest on mandelbrot** — Rust 0.421, VerBose 0.422, Odin 0.422, Go 0.425 are within noise; VerBose beats C by 36% (0.422 vs 0.665 s) and Zig by 4%.
- **Fib trails the best by ~10%** — Rust/Odin 0.952 s, C 0.953 s, VerBose 1.050 s; Zig 1.469 s and Go 1.811 s (naive exponential recursion + GC overhead) are slower. The gap to C/Rust is the compiler-maturity caveat, not the algorithm.
- **Tiny binaries** — VerBose ~14.5 KB stripped (tied with C), ~15× smaller than Odin (216 KB), ~24× smaller than Rust (342 KB), ~39× smaller than Zig (565 KB), ~105× smaller than Go (1.5 MB).
- **Fib is algorithm-bound, not compiler-bound** — the naive (exponential) `fib(43)` takes ~1 s in VerBose; an iterative or memoized version computes it in ~1.6 ms (~660× faster). So VerBose's compiler is fast; the benchmark uses the naive form to match the reference.

> **Caveats** — Absolute timings are hardware- and compiler-version-specific. Binary sizes are for the specific benchmark programs built here (VerBose and C each build ~14 KB; Odin 216 KB; Rust 342 KB; Zig links its standard library at ~565 KB; Go's runtime lands at ~1.5 MB). Re-run `benchmarks/run.sh` for local VerBose numbers; the cross-language ports live on the `bench-c-zig` branch.

## Ported / not yet ported

- **Ported (1:1, checksum-verified)**: primes, fib, mandelbrot — in VerBose, C, Zig, Rust, Go, and Odin.
- **Not yet ported to VerBose**: binarytrees (heap + recursion), knucleotide (hash map), text (string formatting), dispatch (function-pointer dispatch) — these rely on language-specific stdlib/feature support to be ported faithfully.

## Running the benchmarks

```bash
cd benchmarks
./run.sh
```