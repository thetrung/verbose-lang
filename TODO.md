# VerBose-Lang — Roadmap & TODO

Active roadmap and future extensions for **VerBose-Lang**. Completed tasks and milestones are archived in **[LOGS.md](LOGS.md)**.

## Language Polish Plan (7 points — user-directed 2026-12-15)

Sharpen the axe before the qwen4 rewrite: every milestone feeds these back. Order = unsigned first (foundational), then the rest. Each point lands with tests + fixpoint build + docs.

1. **Unsigned numeric siblings** (`UByte`/`UShort`/`UInt`/`ULong`, u8/u16/u32/u64) — **DONE v0.17.0**. Lexer keywords + built-in casts, TA rules (no implicit mixing with the signed tier — explicit casts both directions), codegen (`zext` widening, `trunc` narrowing, unsigned compares `ult`/`ule`/`ugt`/`uge`, unsigned div/mod `udiv`/`urem`), lowering across all 5 targets. Kills the `And 255` / sign-extension tax on raw byte reads. (Tracked above as the Unsigned numeric system item.)
2. **Loop-header `Do` made optional** — **DONE (v0.18.0 batch)**: `While cond` / `For i = a To b` parse without trailing `Do`; `MSG_PARSE_EXPECT_DO` diagnostic kept as a safety net. New `tests/test_loopdo.vb` (5 cases). Highest-frequency papercut (hit 11×/session).
3. **Assert semantics** — **DONE (v0.18.0 batch)**: `Assert` conditions must be `Boolean`; bare integers are rejected at compile time with a diagnostic pointing at an explicit comparison (`x <> 0`), killing the `Assert 0` reads-as-false trap. `tests/test_assert.vb` updated + extended.
4. **Implicit `ByRef` at call site** — **DONE (v0.18.0 batch)**: `foo(x)` binds a callee `ByRef x` parameter without repeating `ByRef` at the call (explicit `foo(ByRef x)` stays legal; non-lvalues rejected). Covers direct calls, FuncPtr/SubPtr indirect calls, and Declare externs.
5. **String/buffer ergonomics** — **DONE (v0.18.0 batch)**: growable `StrBuilder` (`SbGrowNew(cap)` owns a private arena; all `SbAppend*` auto-grow by doubling via `SbEnsureCap`; fixed-capacity `SbNew` contract unchanged) + unsigned append variants (`SbAppendUByte`/`UShort`/`UInt`/`ULong`). New tests in `tests/test_std_strings.vb` (10/10).
6. **FFI `Declare` sugar** — **DONE (v0.18.0 batch)**: (a) `Alias "c_sym"` after the function name binds the VerBose name to any C symbol (emitted verbatim, bypassing Windows popen/pclose mangling); (b) per-target C type aliases (`c_int`/`c_uint`/`c_char`/`c_long`/`c_size_t`/`c_ssize_t`/`c_void_ptr`) — pure parse-time sugar that disappears before TA (`c_long` → i64 on linux-x64/macos-arm64/linux-arm64, i32 on windows-x64/arm-m; `c_size_t`/`c_ssize_t` follow pointer width); (c) grouped `Declare Extern ... End Declare` block (256-prototype cap, mixed Function/Sub). New `tests/c_interop/05_declare_sugar.vb` + `declare_sugar_helper.c`, negatives (unclosed block, non-string alias) wired into `tests/test_c_interop.vb` (7/7). Full C-header import = later endgame.
7. **Sugar gaps** — `\u` string escapes (ElseIf is DROPPED per user decision above; `Match With` ladder stands).

## Active TODO
- **Multithreaded compiling** (user ask 2026-12-12): safe win SHIPPED — `make test` now runs all suites in parallel jobs (JOBS ?= nproc, ~8× here; output replayed byte-identical; `make test-serial` keeps the old path). Core-pipeline parallelism (parse → generics → TA → codegen in one process) is a REDESIGN, not a tweak: the compiler is built on global flat pools (g_nodes/g_kids/g_tokens) + one deterministic 64 MiB Arena per compile, and the byte-identical fixpoint invariant demands deterministic output order. An in-compiler fork-based runner additionally breaks the Windows cross-build (fork/dup2/waitpid referenced unconditionally — no conditional compilation exists; mingw lacks them). Revisit only with an approved design (e.g. per-stage worker processes with ordered diagnostic merge, or file-scope parallelism if multi-file projects ever land).
- **ElseIf support — DROPPED** (user decision 2026-12-12): the parse-time desugar (ElseIf → nested If in the else branch) was implemented but the user dropped it — "Else block carry on the next If block" isn't acceptable. Code reverted clean; do not re-attempt without a design that keeps chain legs flat in the AST. Workaround stands: `Match With` as an ElseIf ladder, or nested If/Else.
- Build `benchmarks/` that match common bench used in other popular languages (Rust, Zig, Odin, C/C++, Go..) :
  so we can fetch numbers on their websites to our repo for a general comparison table (x86-64 Linux only for now ) in both size + speed, then put that on `README.md` to show-off.
- Add `BigNum` type — arbitrary-precision integers (128-bit up to 512-bit): current max is `Long` (64-bit); `fib(n)` overflows it for `n > 93` (`fib(93) = 12200160415121876738` > signed 64-bit max). Needed for big-integer math (big `fib`, crypto, hashing).
- **Unsigned numeric system** (user ask 2026-12-14) — **SHIPPED v0.17.0**: `UByte`/`UShort`/`UInt`/`ULong` (u8/u16/u32/u64) landed with lexer keywords, built-in casts, same-tier-only implicit conversion (cross-tier needs explicit casts both directions), `zext`/`trunc`/`uitofp`/`fptoui` conversions, `ult`/`ule`/`ugt`/`uge` compares, `udiv`/`urem`, and `tests/test_unsigned.vb` (6 cases). Follow-up (if ever needed): literal range checking against unsigned widths, `BigNum` pairing.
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
