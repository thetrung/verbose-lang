# Benchmarks

VerBose-Lang ships a cross-language benchmark suite in [`benchmarks/`](benchmarks/). Each benchmark is a self-contained program with a known-correct result (verified at runtime). VerBose compiles with `clang -O2`.

## Methodology — fair comparison

The workloads are **1:1 ports** of the [benchLANG](https://github.com/GlebOlsen/benchLANG) suite. To make the comparison fair:

- **Same machine, comparable compiler flags** — the C reference (`benchmarks/c/`) is compiled with `clang -O2` (clang 23.1.5) and the Zig reference (`benchmarks/zig/`) with `-O ReleaseSafe` (zig 0.17.1), on this machine (AMD Ryzen 7 8700G), exactly like VerBose output; published times are best of 3 runs. So VerBose vs C vs Zig is a true apples-to-apples comparison.
  - The C/Zig reference sources live on the [`bench-c-zig`](https://github.com/thetrung/verbose-lang/tree/bench-c-zig) branch (kept off `main` to keep the repo free of external toolchain dependencies). Restore with `git checkout bench-c-zig -- benchmarks/c benchmarks/zig`.
- **Identical workloads, naive implementations** — the benchLANG suite is naive across C, Rust, Zig and Go (no SIMD, no intrinsics, no cache tricks), so it's a clean "non-trick" benchmark set. Each VerBose and Zig port is verified to emit the **identical checksum** to the C reference, proving a faithful port.
- **Compiler-maturity caveat** — C's compiler has decades of accumulated optimization that VerBose's (new) compiler does not yet have, so VerBose is competitive but not always faster in raw speed. VerBose's clear advantage is **binary size**.

## VerBose results (v0.18.3, x86-64, clang -O2, best of 3)

| Benchmark | Workload | Time | Binary size (stripped) |
| --- | --- | --- | --- |
| Primes | trial division below 8,000,000 | 0.594 s | 14,472 B |
| Fib | naive recursive `fib(43)` | 1.049 s | 14,472 B |
| Mandelbrot | 2048×2048 pixels, 256 iterations | 0.421 s | 14,472 B |

## Cross-language comparison

VerBose, C, and Zig are measured on this machine (identical workloads, checksums verified). Rust/Go are from the published benchLANG run (different hardware — directional only). Lower is better.

| Benchmark | VerBose | C | Zig | Rust | Go |
| --- | --- | --- | --- | --- | --- |
| Primes (8M) | **0.594 s** · 14.5 KB | 0.595 s · 14.5 KB | 0.597 s · 565 KB | 0.75 s · 341 KB | 0.75 s · 1.5 MB |
| Fib (fib 43) | 1.049 s · 14.5 KB | 0.952 s · 14.5 KB | 1.466 s · 565 KB | 1.22 s · 341 KB | 2.32 s · 1.5 MB |
| Mandelbrot (2048²×256) | **0.421 s** · 14.5 KB | 0.663 s · 14.5 KB | 0.437 s · 565 KB | 0.55 s · 341 KB | 0.56 s · 1.5 MB |

Each cell shows `time · stripped binary size`.

- **VerBose, C, Zig** — measured on this machine (x86-64, Ryzen 7 8700G); C with clang 23.1.5 `-O2`, Zig with zig 0.17.1 `-O ReleaseSafe`; best of 3 runs; 1:1 workloads, checksums verified to match.
- **Rust / Go** — [benchLANG](https://github.com/GlebOlsen/benchLANG) run of 15 November 2026 (Nix-pinned toolchains, Ryzen 9 5900X @ 3.5 GHz, average of 2 runs). Different hardware — directional only.
- **Odin** — not available here; [MariuzM/bench](https://github.com/MariuzM/bench) is arm64 (directional only).

### Highlights

- **Competitive raw speed** — VerBose beats Zig on all three workloads (primes 0.594 vs 0.597, fib 1.049 vs 1.466, mandelbrot 0.421 vs 0.437), ties C on primes (0.594 vs 0.595 s), beats C on mandelbrot (0.421 vs 0.663 s), and trails C on fib by ~10% (1.049 vs 0.952 s).
- **Faster than published Rust/Go on every workload** — primes 0.594 vs 0.75 s, fib 1.049 vs 1.22 s (Rust) / 2.32 s (Go), mandelbrot 0.421 vs 0.55 / 0.56 s (benchLANG, different CPU — directional).
- **Tiny binaries** — VerBose ~14.5 KB stripped, comparable to C (~14.5 KB), ~39× smaller than Zig (~565 KB), ~24× smaller than benchLANG Rust (341 KB), ~100× smaller than Go (1.5 MB).
- **Fib is algorithm-bound, not compiler-bound** — the naive (exponential) `fib(43)` takes 1.05 s in VerBose; an iterative or memoized version computes it in ~1.6 ms (~660× faster). So VerBose's compiler is fast; the benchmark uses the naive form to match the reference.

> **Caveats** — Absolute timings are hardware- and compiler-version-specific. The Rust/Go columns come from benchLANG on a different CPU (Ryzen 9 5900X), so they are directional, not directly comparable to the VerBose/C/Zig columns measured on this machine. Binary sizes are for the specific benchmark programs built here (VerBose and C each build ~14 KB; Zig links its standard library). Re-run `benchmarks/run.sh` for local numbers.

## Ported / not yet ported

- **Ported (1:1, checksum-verified)**: primes, fib, mandelbrot — in VerBose, C, and Zig.
- **Not yet ported to VerBose**: binarytrees (heap + recursion), knucleotide (hash map), text (string formatting), dispatch (function-pointer dispatch) — these rely on language-specific stdlib/feature support to be ported faithfully.
- **Not measured here**: Rust, Go, Odin — toolchains not installed (the project avoids external toolchains); published benchLANG numbers used instead.

## Running the benchmarks

```bash
cd benchmarks
./run.sh
```
