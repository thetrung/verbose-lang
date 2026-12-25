# VerBose-Lang — Roadmap & TODO

Active roadmap and future extensions for **VerBose-Lang**. Completed tasks and milestones are archived in **[LOGS.md](LOGS.md)**.

> Cleanup 2026-12-25: mixed qwen4-port / verbose-lang sessions left stale entries behind. Done items are closed out here and archived in LOGS.md; only open work and parked items with revisit triggers remain.

## Active

1. **CI incremental-test failure (GitHub-only)** — opened 2026-12-25: `tests/test_incremental.vb` line 35 fails on GitHub runs 51652790378/51698442055 but passes locally on every cold/warm build and repeated `make test` (cold bootstrap 6×). FNV hash over source verified distinct for the failing fixtures (not a collision). Watching run 51712122485 (push 0fd7f17); if it still fails, debug the runner environment.
2. **De-hand-roll qwen4 tokenizer consumers** (verify) — battle-test item 5 follow-up: the tokenizer hand-rolls a string hash and bracket-matching for `added_tokens`; both are now covered by `StrMap(Of T)` + `JsonParseSlice` (v0.20.0). Migrate and drop the hand-rolled code.
3. **Unsigned follow-ups** (optional) — literal range checking against unsigned widths; `BigNum` pairing.

## Parked (revisit triggers)

- **Multithreaded compiling** (user ask 2026-12-12): safe win SHIPPED — `make test` runs all suites in parallel jobs (JOBS ?= nproc; byte-identical replay; `make test-serial` keeps the old path). Core-pipeline parallelism (parse → generics → TA → codegen in one process) is a REDESIGN, not a tweak: global flat pools (g_nodes/g_kids/g_tokens) + one deterministic 64 MiB Arena per compile, and the byte-identical fixpoint invariant demands deterministic output order. An in-compiler fork-based runner additionally breaks the Windows cross-build (fork/dup2/waitpid referenced unconditionally — no conditional compilation; mingw lacks them). Revisit only with an approved design (per-stage worker processes with ordered diagnostic merge, or file-scope parallelism if multi-file projects land).
- **Global arena / auto-cleanup design** (user ask 2026-12-15, DEFERRED): user plans a global arena-like design with auto-cleanup on exit OR automatic variable-lifetime tracking — deferred until daily-workflow observation. `--arena-report`/`--arena-strict` are the observability instruments (run on verbose-basalt / verbose-http / own src; trapped-local vs factory-transferred ratio informs the design). Do not start until the user sketches it.
  - User ideal (2026-12-25): live-tracking arena + heap — (1) untransferred Arena in a function → compile error or auto `Defer ArenaDestroy()` (function scope, since function-level Dim survives blocks); (2) transferred Arena → backtrack to leaves (ByRef callee / return / field store) and apply (1) at each leaf. Ownership *tracking* for cleanup, not a Rust borrow-checker.
  - Decision 2026-12-15: leak detection stays report-only, no Rust-style ownership — cross-function ownership semantics REJECTED (entry-barrier risk); `--arena-strict` is an opt-in linter, never a default hard error. VerBose's model is sound by construction (deterministic arena + `Defer` + transfer = responsibility moves with the arena).
  - Shipped 2026-12-25 (hardening of the two flags, NOT an ownership solution — user framing: arena memory is modified in place; only transfer + out-of-scope leaves it unmanaged): ByRef pass-edge recording at call sites (direct known callees; function-pointer calls resolved-by-default), escape recording (return / field store / array-slot store), and `CgArenaIsLeak` follows the chain to a leaf — destroy/escape/unknown callee = OK, drop = leak. Cycle-guarded (visited epoch) + depth-capped (16); owner identity per-function (aux = fnIdx), fixing same-name cross-pairing. Default compiles byte-identical.
- **WASM32 target / in-browser compiler** (DEFERRED 2026-12-17, deferred again 2026-12-25 — "just delay the WASM option later"): not a simple embed — no wasm target in codegen, the compiler shells out to `clang -O2` and runs native binaries (impossible in a browser), IR declares libc unconditionally, host-only stdlib (`fork`/`execvp`, `pthread`) can't run in wasm. Estimate 2026-12-25 (wasm32-unknown-wasi, arm-m as template): target plumbing ~0.5–1 d; wasm C ABI (structs indirect, no varargs) ~1–2 d; runtime/stdlib gating (gate process/threads, Async sync thunks, wasi calloc arena) ~1–2 d; CI/toolchain (wasi-sdk/emscripten + wasmtime) ~1 d; test/polish ~1 d → **~5–7 working days** with run-tests, **~3–4 days** compile-only; freestanding wasm32-unknown-unknown adds ~1 d libc-free audit. If resumed: feasibility spike proving one program compiles to `.wasm` before touching the landing page.
- **Compiler hang watchdog** (2026-12-24): two `verbose` processes sat at 100% CPU ~5.7 h compiling a small smoke test (zero output, killed by hand). Needs repro, identification of the hanging pass, and a watchdog/timeout + diagnostic. User rule 2026-12-25: revise only if it recurs.
- **ElseIf support — DROPPED** (user decision 2026-12-12, reaffirmed 2026-12-24): parse-time desugar implemented then dropped ("Else block carry on the next If block" unacceptable); code reverted clean; do not re-attempt without a design keeping chain legs flat in the AST. Workaround: `Match With` as an ElseIf ladder.

## Decisions & shipped (archived — details in LOGS.md)

- **stdlib size-tier — DECIDED 2026-12-25**: keep the `Integer` index tier (`StrBuilder`/`collections` length/cap, `std/strings_core` `StrLen`); no >2 GiB need exists; widening would break pointer indexing and arm-m compactness. `std/io.vb` file sizes stay `Long`. Revisit only with a real >2 GiB workload.
- Language polish plan (7 points) — all DONE v0.17.0/v0.18.0 (LOGS.md `v0.17.0`/`v0.18.0` sections).
- Battle-test feedback batches 1–3 — shipped v0.19.0 / v0.20.0 / v0.21.0, incl. vpm migration of all 9 siblings + 367 `Import x` conversions (LOGS.md post-v0.18.3 section).
- Cross-language benchmark refresh + ports (C/Rust/Go/Zig/Odin) — v0.21.0 numbers in README/BENCHMARKS.md, commit 3d5e5fe (LOGS.md).
- `verbose.nvim` synced to v0.21.0 — pushed 3f0650a.
- BigNum type, unsigned numeric system, source refactor pass, docs/wiki resync, stdlib migration of local projects, libc IO builtins, `@not-tail-call` tag — see LOGS.md.

Future roadmap items will be tracked here as they are scoped.