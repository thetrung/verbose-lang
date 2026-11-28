# VerBose-Lang — Roadmap & TODO

Active roadmap and future extensions for **VerBose-Lang**. Completed tasks and milestones are archived in **[LOGS.md](LOGS.md)**.

## Active TODO
- Move LESSON LEARNED section into LESSON.md file, also share link into WIKI.
- Breakdown lengthy source files ( like 6,000+ lines codegen.vb ) into smaller modules with 600 lines of code as max length.
- Retest, rebuild to ensure integrity.
- Add function & variable Description support to compiler: so we can later show function & variable descriptions on `verbose.nvim` too !
- Add `_` as line continuation: allow a trailing `_` at end of line to continue the next line (e.g. long expressions/declarations spanning multiple lines), keeping the 600-line file rule practical.
- Update `verbose.nvim` to latest verbose-lang version, also add above Description feature to it.
- Add Interactive Mode so LLM can test/verify/understand what any function does easily as it need in-loop.
- Build `benchmarks/` that match common bench used in other popular languages (Rust, Zig, Odin, C/C++, Go..) :
  so we can fetch numbers on their websites to our repo for a general comparison table (x86-64 Linux only for now ) in both size + speed, then put that on `README.md` to show-off.
- Analyze & seek chances to refactor all source codes to minimize size, improve speed & reliability. 
- Summary after all then send me via telegram.
- Move all finished tasks into **LOGS.md** as usual.

Future roadmap items will be tracked here as they are scoped._

## Extensions

_All completed ecosystem extensions (`verbose-raylib`, `verbose.nvim`, `verbose-pkg`, `verbose-tui`, `verbose-openSKP`, `verbose-viewSKP`, `verbose-sqlite3`, `verbose-curl`) have been moved to **[LOGS.md](LOGS.md)**._
