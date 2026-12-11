# VerBose-Lang — Roadmap & TODO

Active roadmap and future extensions for **VerBose-Lang**. Completed tasks and milestones are archived in **[LOGS.md](LOGS.md)**.

## Active TODO
- Build `benchmarks/` that match common bench used in other popular languages (Rust, Zig, Odin, C/C++, Go..) :
  so we can fetch numbers on their websites to our repo for a general comparison table (x86-64 Linux only for now ) in both size + speed, then put that on `README.md` to show-off.
- Add `BigNum` type — arbitrary-precision integers (128-bit up to 512-bit): current max is `Long` (64-bit); `fib(n)` overflows it for `n > 93` (`fib(93) = 12200160415121876738` > signed 64-bit max). Needed for big-integer math (big `fib`, crypto, hashing).
- Analyze & seek chances to refactor all source codes to minimize size, improve speed & reliability.
- Summary after all then send me via telegram.
- Add Interactive Mode (REPL) — in-process interpreter; **design complete** (see `REPL_DESIGN.md`), implementation paused pending benchmarks + refactor.
- Update `verbose.nvim` to latest verbose-lang version, also add above Description feature to it.
- stdlib size-tier follow-up: `std/io.vb` file sizes are `Long` (64-bit) as of the 2026-12-12 tier patch; widen `StrLen`/`StrBuilder`/`collections` counts only if >2 GiB strings/collections ever become a real need — the `Integer` index tier is deliberate (arm-m compactness, 32-bit downgrade path).
- Move all finished tasks into **LOGS.md** as usual.

Future roadmap items will be tracked here as they are scoped._

## Extensions

_All completed ecosystem extensions (`verbose-raylib`, `verbose.nvim`, `verbose-pkg`, `verbose-tui`, `verbose-openSKP`, `verbose-viewSKP`, `verbose-sqlite3`, `verbose-curl`) have been moved to **[LOGS.md](LOGS.md)**._
