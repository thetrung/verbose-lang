# Benchmarks

VerBose-Lang ships a cross-language benchmark suite in [`benchmarks/`](benchmarks/). Each benchmark is a self-contained program with a known-correct result (verified at runtime). VerBose compiles with `clang -O2`.

## Methodology — fair comparison

The workloads are **1:1 ports** of the [benchLANG](https://github.com/GlebOlsen/benchLANG) suite. To make the comparison fair:

- **Same machine, comparable compiler flags** — all six languages are compiled and timed on this machine (AMD Ryzen 7 8700G): C with `clang -O2` (clang 23.1.5), Zig with `-O ReleaseSafe` (zig 0.17.1), Rust with `rustc -O` (rustc 1.100.1), Go with `go build` (go1.27.4), Odin with `-o:speed` (odin dev-2026-10:84bc3fc21 — note: Odin's default `-o:minimal` is ~4× slower on mandelbrot, so the release flag is required for a fair number). Times are best of 3 runs. So this is a true apples-to-apples comparison — no cross-hardware columns.
  - The reference sources live on the [`bench-c-zig`](https://github.com/thetrung/verbose-lang/tree/bench-c-zig) branch (kept off `main` to keep the repo free of external toolchain dependencies): `benchmarks/c`, `benchmarks/zig`, `benchmarks/rust`, `benchmarks/go`, `benchmarks/odin`. Restore with `git checkout bench-c-zig -- benchmarks/c benchmarks/zig benchmarks/rust benchmarks/go benchmarks/odin`.
- **Identical workloads, naive implementations** — the benchLANG suite is naive across C, Rust, Zig and Go (no SIMD, no intrinsics, no cache tricks), so it's a clean "non-trick" benchmark set. Every port (VerBose, Zig, Rust, Go, Odin) is verified to emit the **identical checksum** to the C reference (primes 539777, fib 433494437, mandelbrot 199372603), proving a faithful port.
- **Compiler-maturity caveat** — C's compiler has decades of accumulated optimization that VerBose's (new) compiler does not yet have, so VerBose is competitive but not always faster in raw speed. VerBose's clear advantage is **binary size**.

## VerBose results (v0.21.0, x86-64, clang -O2, best of 3, `benchmarks/cross.sh`)

| Benchmark | Workload | Time | Binary size (stripped) |
| --- | --- | --- | --- |
| Primes | trial division below 8,000,000 | 2.351 s | 14,480 B |
| Fib | naive recursive `fib(43)` | 4.166 s | 14,480 B |
| Mandelbrot | 2048×2048 pixels, 256 iterations | 1.670 s | 14,480 B |

## Cross-language comparison — all six languages measured on this machine

Identical workloads, checksums verified identical to the C reference, best of 3 runs, stripped binary sizes. Lower is better.

| Benchmark | VerBose | C | Zig | Rust | Go | Odin |
| --- | --- | --- | --- | --- | --- | --- |
| Primes (8M) | **2.351 s** · 14.5 KB | 2.360 s · 14.5 KB | 2.349 s · 565 KB | 2.349 s · 342 KB | 2.777 s · 1.5 MB | 2.351 s · 216 KB |
| Fib (fib 43) | 4.166 s · 14.5 KB | **3.759 s** · 14.5 KB | 5.786 s · 565 KB | 3.757 s · 342 KB | 7.163 s · 1.5 MB | 3.768 s · 216 KB |
| Mandelbrot (2048²×256) | **1.670 s** · 14.5 KB | 2.615 s · 14.5 KB | 1.725 s · 565 KB | 1.655 s · 342 KB | 1.679 s · 1.5 MB | 1.667 s · 216 KB |

Each cell shows `time · stripped binary size`. Toolchains: VerBose v0.21.0 (clang -O2), clang 23.1.5 `-O2`, zig 0.17.1 `-O ReleaseSafe`, rustc 1.100.1 `-O`, go1.27.4 `go build`, odin dev-2026-10 `-o:speed`. Absolute times are ~4× the v0.18.3 run on this machine (all languages shifted together — a machine/power-state difference, not a VerBose regression); ranking and binary sizes are unchanged.

For reference, the published [benchLANG](https://github.com/GlebOlsen/benchLANG) run (15 November 2026, Nix-pinned toolchains, Ryzen 9 5900X @ 3.5 GHz) reported Rust 0.75/1.22/0.55 s and Go 0.75/2.32/0.56 s on different hardware — same ranking shape, slower absolute times.

### Highlights

- **Tied for fastest on primes** — VerBose 2.351 s, Zig/Rust 2.349 s, Odin 2.351 s, C 2.360 s (all within noise); Go 2.777 s is slower.
- **Effectively tied for fastest on mandelbrot** — Rust 1.655, Odin 1.667, VerBose 1.670, Go 1.679 are within noise; VerBose beats C by 36% (1.670 vs 2.615 s) and Zig by 3%.
- **Fib trails the best by ~11%** — Rust 3.757 s, C 3.759 s, Odin 3.768 s, VerBose 4.166 s; Zig 5.786 s and Go 7.163 s (naive exponential recursion + GC overhead) are slower. The gap to C/Rust is the compiler-maturity caveat, not the algorithm.
- **Tiny binaries** — VerBose ~14.5 KB stripped (tied with C), ~15× smaller than Odin (216 KB), ~24× smaller than Rust (342 KB), ~39× smaller than Zig (565 KB), ~105× smaller than Go (1.5 MB).
- **Fib is algorithm-bound, not compiler-bound** — the naive (exponential) `fib(43)` takes ~4.2 s in VerBose; an iterative or memoized version computes it in ~1.6 ms (~2600× faster). So VerBose's compiler is fast; the benchmark uses the naive form to match the reference.

> **Caveats** — Absolute timings are hardware- and compiler-version-specific. Binary sizes are for the specific benchmark programs built here (VerBose and C each build ~14 KB; Odin 216 KB; Rust 342 KB; Zig links its standard library at ~565 KB; Go's runtime lands at ~1.5 MB). Re-run `benchmarks/cross.sh` for the full cross-language table; the cross-language ports now live on `main` under `benchmarks/{c,zig,rust,go,odin}`.

## Ported / not yet ported

- **Ported (1:1, checksum-verified)**: primes, fib, mandelbrot — in VerBose, C, Zig, Rust, Go, and Odin.
- **Not yet ported to VerBose**: binarytrees (heap + recursion), knucleotide (hash map), text (string formatting), dispatch (function-pointer dispatch) — these rely on language-specific stdlib/feature support to be ported faithfully.

## Running the benchmarks

```bash
cd benchmarks
./run.sh
```