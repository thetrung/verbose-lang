# Verbose Language

[![CI](https://github.com/thetrung/verbose-lang/actions/workflows/ci.yml/badge.svg)](https://github.com/thetrung/verbose-lang/actions/workflows/ci.yml)
[![Release](https://github.com/thetrung/verbose-lang/actions/workflows/release.yml/badge.svg)](https://github.com/thetrung/verbose-lang/actions/workflows/release.yml)
[![Latest Release](https://img.shields.io/github/v/release/thetrung/verbose-lang)](https://github.com/thetrung/verbose-lang/releases/latest)

A Human-Readable Language inspired by Visual Basic, compiled directly to LLVM-IR without a garbage collector, **brace-free**, and **100% self-hosted**!

---

## Overview

Verbose-Lang pairs Visual Basic's brace-free readability with C-speed, zero-GC systems programming on LLVM IR. It compiles natively for Linux (x86-64, arm64), macOS (arm64), Windows (x86-64), and bare-metal 32-bit ARM-M, with deterministic memory (`Static`/`Heap`/`Arena`), zero-overhead monomorphized generics, hardware MMIO, native C FFI, structured `Async`/`Await`, a pure-VerBose standard library, and built-in `Test`/`Assert` suites. The compiler is 100% self-hosted in VerBose-Lang itself — zero OCaml or Python.

Full catalog: **[FEATURES.md](FEATURES.md)** · language tour: **[Wiki Tutorial](https://github.com/thetrung/verbose-lang/wiki/Tutorial)**.

---

## Quick Taste

```vb
' VerBose-Lang quick taste — brace-free, zero-GC, 100% self-hosted
Include "std/span.vb"                          ' pure-VerBose bounds-checked views

Declare Function sqrt(x As Double) As Double   ' native C FFI (variadic ..., ByRef, structs)

Public Enum Status
  Idle = 0
  Active = 1
  Done = 2
End Enum

Public Structure Vec2
  Dim x, y As Single
End Structure

Public Operator +(a, b As Vec2) As Vec2        ' operator overloading on structs
  Return Vec2(a.x + b.x, a.y + b.y)
End Operator

Public Structure Entity
  Dim id As Integer
  Dim state As Status
  Dim pos As Vec2
End Structure

Private Async Function SquareAsync(n As Integer) As Integer
  Return n * n
End Function

Private Sub StepEntity(ByRef e As Entity)
  With e
    .pos = .pos + Vec2(10.5, -2.25)
    Match .state With
      Case Idle Then .state = Active
      Case Active Then .state = Done
      Case _ Then .state = Done
    End Match
  End With
End Sub

Public Function main() As Integer
  ' Structs, named initializers, enums, With blocks, Match, ByRef params
  Dim hero As Entity With (id = 42, state = Idle, pos = Vec2 With (x = 1.5, y = 4.0))
  StepEntity(ByRef hero)

  ' Zero-overhead monomorphized generics + deterministic Arena memory
  Dim scratch As Arena = ArenaCreate(1024)
  Dim mark As Long = ArenaMark(ByRef scratch)
  Dim pts() As Vec2 = ArenaAlloc(ByRef scratch, Vec2, 2)
  pts(0) = hero.pos
  ArenaRewind(ByRef scratch, mark)
  ArenaDestroy(ByRef scratch)

  ' Structured Async/Await concurrency (OS threads on Linux/macOS/Windows)
  Dim job As Task(Integer) = SquareAsync(9)
  Dim sq As Integer = Await job

  ' Explicit casts, VB array literals, string interpolation, builtin C helpers
  Dim nums() As Integer = (1, 2, 3)
  Dim banner As String = $"VerBose: hero#{hero.id} sq={sq} avg={Integer(Single(6) / Single(Len(nums)))}"
  Printf("%s\n", banner)
  Printf("pos=(%.2f,%.2f) sqrt=%.1f\n", hero.pos.x, hero.pos.y, sqrt(16.0))
  HeapFree(banner)
  Return 0
End Function
```

The exhaustive "every current feature" tour lives in the [Wiki Tutorial](https://github.com/thetrung/verbose-lang/wiki/Tutorial).

---

## Usage

**Prerequisites**: `clang` (LLVM 19+ recommended). No network, OCaml, or Python — the repo ships a target-neutral `verbose.ll` for offline cold-bootstrap. Prebuilt binaries for all four platforms are on [GitHub Releases](https://github.com/thetrung/verbose-lang/releases/latest).

**Install (Linux & macOS, one-line):**
```bash
curl -fsSL https://raw.githubusercontent.com/thetrung/verbose-lang/main/install.sh | sh
```

**Arch Linux (pacman repo via Releases)** — add to `/etc/pacman.conf`:
```ini
[verbose-lang]
SigLevel = Optional TrustAll
Server = https://github.com/thetrung/verbose-lang/releases/latest/download
```
then `sudo pacman -Sy verbose-lang`.

**Build & run:**
```bash
make bootstrap     # cold-bootstrap ./verbose from verbose.ll (Stage 1→2→3 fixpoint)
make build         # self-hosted fixpoint build + verify
make test          # all 48 pure-VerBose suites (parallel)
./verbose your_file.vb                    # compile & run
./verbose --target arm-m -c f.vb -o f.o   # cross-compile to object
```

All CLI flags: **[FLAGS.md](FLAGS.md)** · testing & C-linking: **[TEST.md](TEST.md)** · repo structure: **[LAYOUT.md](LAYOUT.md)**.

---

## Benchmarks

1:1 ports of the [benchLANG](https://github.com/GlebOlsen/benchLANG) workloads, checksum-verified against a C reference. All six languages are measured on the same machine with identical workloads — best of 3 runs, stripped binary sizes. Lower is better.

| Benchmark | VerBose | C | Zig | Rust | Go | Odin |
| --- | --- | --- | --- | --- | --- | --- |
| Primes (8M) | **0.594 s** · 14.5 KB | 0.596 s · 14.5 KB | 0.596 s · 565 KB | 0.599 s · 342 KB | 0.692 s · 1.5 MB | 0.596 s · 216 KB |
| Fib (fib 43) | 1.050 s · 14.5 KB | 0.953 s · 14.5 KB | 1.469 s · 565 KB | **0.952 s** · 342 KB | 1.811 s · 1.5 MB | **0.952 s** · 216 KB |
| Mandelbrot (2048² × 256) | **0.422 s** · 14.5 KB | 0.665 s · 14.5 KB | 0.438 s · 565 KB | **0.421 s** · 342 KB | 0.425 s · 1.5 MB | **0.422 s** · 216 KB |

VerBose is fastest on primes, effectively tied on mandelbrot, and ~10% behind the best on fib (the compiler-maturity gap) — with the smallest binaries of the set (~14.5 KB, tied with C). Full methodology, toolchain versions, and the reproducible `cross.sh` runner: **[BENCHMARKS.md](BENCHMARKS.md)**.

---

## Design Goals

- Bootstrap minimally and stay 100% self-hosted.
- Human-readable, brace-free, Visual Basic–inspired syntax that fits in your head.
- Case-sensitive to eliminate C/DLL `Alias` boilerplate.
- Fast as C/Rust with zero GC, native C-interop.
- Deterministic memory (`Arena`, `Static`, `Heap`, raw `Pointer`).
- Portable across LLVM targets — up to bare-metal 32-bit ARM-M microcontrollers.

---

## Ecosystem

Official companion repositories built for VerBose-Lang `v0.19.0`:

- **[verbose-raylib](https://github.com/thetrung/verbose-raylib)** — 100% pure-VerBose Raylib 5.x/6.x wrapper, zero custom C shims.
- **[verbose.nvim](https://github.com/thetrung/verbose.nvim)** — Tree-sitter grammar + in-process LSP + `:VerboseInstall` compiler installer.
- **[verbose-pkg](https://github.com/thetrung/verbose-pkg)** — `vpm`, a serverless Cargo-inspired package manager written natively in VerBose.
- **[verbose-tui](https://github.com/thetrung/verbose-tui)** — pure-VerBose Ratatui-inspired zero-GC 24-bit TrueColor TUI framework.
- **[verbose-openSKP](https://github.com/thetrung/verbose-openSKP)** — VerBose + C ABI loader for SketchUp `.skp` scenes.
- **[verbose-viewSKP](https://github.com/thetrung/verbose-viewSKP)** — pure-VerBose multithreaded CPU raytracing `.skp` studio (PBR, BVH, 2.5D toon).

---

## Documentation

| File | What it covers |
| --- | --- |
| [FEATURES.md](FEATURES.md) | complete language, FFI, stdlib & tooling catalog |
| [FLAGS.md](FLAGS.md) | every compiler CLI flag & option |
| [LAYOUT.md](LAYOUT.md) | repository structure & directory descriptions |
| [TEST.md](TEST.md) | testing, `Test`/`Assert` suites, C-linking guide |
| [BENCHMARKS.md](BENCHMARKS.md) | cross-language benchmark methodology & results |
| [TODO.md](TODO.md) | active roadmap & future extensions |
| [LOGS.md](LOGS.md) | completed tasks & milestone history |
| [STATE.md](STATE.md) | current project state |
| [LESSON.md](LESSON.md) | lessons from building the 6 ecosystem repos |
| [Wiki Tutorial](https://github.com/thetrung/verbose-lang/wiki/Tutorial) | full language tutorial + complete feature tour |

---

## Roadmap

Active work and future extensions live in **[TODO.md](TODO.md)**; milestone history in **[LOGS.md](LOGS.md)**.