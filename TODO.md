# VerBose-Lang — Roadmap & TODO

Active roadmap and future extensions for **VerBose-Lang**. Completed tasks and milestones are archived in **[LOGS.md](LOGS.md)**.

## Active TODO
- **Multithreaded compiling** (user ask 2026-12-12): safe win SHIPPED — `make test` now runs all suites in parallel jobs (JOBS ?= nproc, ~8× here; output replayed byte-identical; `make test-serial` keeps the old path). Core-pipeline parallelism (parse → generics → TA → codegen in one process) is a REDESIGN, not a tweak: the compiler is built on global flat pools (g_nodes/g_kids/g_tokens) + one deterministic 64 MiB Arena per compile, and the byte-identical fixpoint invariant demands deterministic output order. An in-compiler fork-based runner additionally breaks the Windows cross-build (fork/dup2/waitpid referenced unconditionally — no conditional compilation exists; mingw lacks them). Revisit only with an approved design (e.g. per-stage worker processes with ordered diagnostic merge, or file-scope parallelism if multi-file projects ever land).
- **ElseIf support — DROPPED** (user decision 2026-12-12): the parse-time desugar (ElseIf → nested If in the else branch) was implemented but the user dropped it — "Else block carry on the next If block" isn't acceptable. Code reverted clean; do not re-attempt without a design that keeps chain legs flat in the AST. Workaround stands: `Match With` as an ElseIf ladder, or nested If/Else.
- Build `benchmarks/` that match common bench used in other popular languages (Rust, Zig, Odin, C/C++, Go..) :
  so we can fetch numbers on their websites to our repo for a general comparison table (x86-64 Linux only for now ) in both size + speed, then put that on `README.md` to show-off.
- Add `BigNum` type — arbitrary-precision integers (128-bit up to 512-bit): current max is `Long` (64-bit); `fib(n)` overflows it for `n > 93` (`fib(93) = 12200160415121876738` > signed 64-bit max). Needed for big-integer math (big `fib`, crypto, hashing).
- **Unsigned numeric system** (user ask 2026-12-14): the integer tier is entirely signed — `Byte` (i8) / `Short` (i16) / `Integer` (i32) / `Long` (i64) — so there is no u64 equivalent today (values ≥ 2^63 read as negative; big literals won't parse). Add `UByte`/`UShort`/`UInt`/`ULong` (u8/u16/u32/u64): lexer keywords + built-in casts, TA rules (no implicit mixing with the signed tier — explicit casts both directions), codegen (zero-extend `zext` on widening, `trunc` on narrowing, unsigned compares `ult`/`ule`/`ugt`/`uge`, unsigned div/mod), and lowering across all 5 targets (incl. freestanding arm-m + Windows). Interim workarounds: `Long` bit pattern with bitwise-only ops, or hi/lo `Integer` pairs. Pairs naturally with the `BigNum` item above.
- Analyze & seek chances to refactor all source codes to minimize size, improve speed & reliability.
- Summary after all then send me via telegram.
- Add Interactive Mode (REPL) — in-process interpreter; **design complete** (see `REPL_DESIGN.md`), implementation paused pending benchmarks + refactor.
- Update `verbose.nvim` to latest verbose-lang version, also add above Description feature to it.
- stdlib size-tier follow-up: `std/io.vb` file sizes are `Long` (64-bit) as of the 2026-12-12 tier patch; widen `StrLen`/`StrBuilder`/`collections` counts only if >2 GiB strings/collections ever become a real need — the `Integer` index tier is deliberate (arm-m compactness, 32-bit downgrade path).
- **Resync all documents & the wiki** (user ask 2026-12-12): refresh every doc in verbose-lang (README, AGENTS, STATE, FEATURES, FLAGS, LAYOUT, TEST, CACHE, LESSON — std module list is now 12 with `time.vb`/`env.vb`, suite counts moved) AND the core ecosystem repos' docs (verbose-raylib, verbose.nvim, verbose-pkg, verbose-tui, verbose-openSKP, verbose-viewSKP, verbose-sqlite3, verbose-curl), plus the GitHub Wiki tutorial — syntax, std API and examples all caught up to current behaviour.
- **Refactor local verbose projects onto the new std/ + improved syntax** (user ask 2026-12-12): walk every local verbose-based project (verbose-basalt, verbose-http, the ecosystem repos) and replace hand-rolled libc declares/loops with std modules (`io.vb` fd-level + `IoWriteAt`, `env.vb`, `time.vb`, `strings`, `result`, ...) and the newer syntax — goal: more concise, more robust, easier to read, shorter to write.
- Move all finished tasks into **LOGS.md** as usual.

Future roadmap items will be tracked here as they are scoped._

## Extensions

_All completed ecosystem extensions (`verbose-raylib`, `verbose.nvim`, `verbose-pkg`, `verbose-tui`, `verbose-openSKP`, `verbose-viewSKP`, `verbose-sqlite3`, `verbose-curl`) have been moved to **[LOGS.md](LOGS.md)**._
