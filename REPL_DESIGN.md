# REPL (Interactive Mode) — Design & Implementation Plan

In-process interpreter for `./verbose --repl` — persistent session state in a single
process, built on the existing lexer + parser + AST. Design decided by negumak
2026-11-29 (in-process interpreter over dlopen/session-image replay).
**Status: design complete, implementation not started (2026-11-29).**

## Goals & scope

- `./verbose --repl` reads stdin line by line; each input is parsed with the real
  VerBose parser and evaluated in-process; expression results are printed.
- Persistent session: variables, functions and structs defined earlier stay alive.
- Reuses the compiler's lexer/parser/AST — no second syntax layer. Only the
  semantics layer is new (this keeps the maintenance cost contained).

### Phase 1 (core subset — first milestone)

| Supported | Notes |
| --- | --- |
| Variables | `Dim` (local + top-level), assignment, `Static` globals |
| Arithmetic | int / long / float ops, `And`/`Or`/`Xor`/`Shl`/`Shr`, comparisons |
| Functions | `Function`/`Sub` defs, calls, recursion, closures (defining-scope frames) |
| Control flow | `If`/`Else`, `While`, `For`, `Break`, `Continue` |
| Strings | literals, `&` / `+` concat, `$"..."` interpolation |

### Phase 2 (later)

Structs, enums, arrays, `Match`, `ByRef`, generics, unions, `With` blocks,
`Assert`/`Test`, defer/await.

## Architecture

### Value model

```vb
Public Enum ValueKind
  VkNothing = 0
  VkInt = 1
  VkLong = 2
  VkFloat = 3      ' Double
  VkBool = 4
  VkString = 5
  VkStruct = 6     ' phase 2
  VkEnum = 7       ' phase 2
  VkFunc = 8
End Enum

Public Structure Value
  Dim kind As Integer
  Dim iVal As Long
  Dim fVal As Double
  Dim sPos As Pointer   ' malloc'd null-terminated buffer
  Dim sLen As Integer
  Dim pVal As Integer   ' struct instance / func def node (phase 2)
End Structure
```

- Every value is allocated in the session arena: `ArenaAlloc(ByRef arena, Value, 1)`.
- Environments hold **pointers** to `Value` (arena indirection) — enables `ByRef` in phase 2.
- Strings: `Malloc`ed null-terminated buffers; session never frees (arena/heap grows for the session lifetime).

### Environments

```vb
Public Structure InterpFrame
  Dim namePos As Integer   ' into g_srcPool (pool only grows -> positions stable)
  Dim nameLen As Integer
  Dim valuePtr As Pointer
  Dim parent As Integer
  Dim tyKind As Integer    ' declared type, gates init/assignment
End Structure
```

- Arena-allocated pool (cap 32768). Global frame = root; function calls push a
  frame whose parent is the **defining scope** (closures).
- Name lookup walks the parent chain.

### Evaluation

- `InterpEvalExpr(id As Integer) As Pointer` — tree-walking evaluator, one big
  `Match` over `NodeKind`.
- `InterpExecStmt(id As Integer) As Integer` — returns signal:
  `0` = normal, `1` = return, `2` = break, `3` = continue.
- Runtime errors: global `g_interpErr` flag; `InterpError(msg)` prints and sets;
  evaluators check the flag after each sub-evaluation.

### Lexer extension

- Extract the tokenization loop out of `LexerLoadFile` into
  `LxLexRange(ByRef arena, pathPos, pathLen, fileBase, fileEnd, line) As Integer`
  (loop = `lexer_load.vb` lines 60-253; references only globals).
- Add `LexerLoadString(ByRef arena, strPtr As Pointer, strLen As Integer) As Integer`:
  append the string to `g_srcPool` (+ trailing newline), call `LxLexRange`, emit
  `TkEof`, return `g_tokCount`.
- Per REPL line: reset `g_tokCount = 0`, `p_pos = 0`, `p_errors = 0`,
  `p_withDepth = 0`, `lx_interpDepth = 0`.

### REPL loop

1. Read a line with `Getc` from `Fopen("/dev/stdin", "r")` into a `Malloc`ed
   buffer (a 64 KB stack array would violate `--max-stack`).
2. Append to the input buffer; classify the first token:
   - def keywords (`Structure`, `Union`, `Enum`, `Static`, `Declare`, `Test`,
     `Operator`, `Async`, `Sub`, `Function`, `Public`, `Private`, `Description`)
     → `PParseDefInto`
   - stmt keywords (`Return`, `Label`, `GoTo`, `Break`, `Continue`, `Defer`,
     `Await`, `Assert`, `If`, `While`, `With`, `For`, `Select`, `Match`, `Dim`,
     `Static`, `Volatile`) → `ParseStmt`
   - else → `ParseExpr`
3. Multi-line continuation: if `p_errors > 0` AND `p_pos == g_tokCount - 1`
   (at `TkEof`) → input incomplete (e.g. a multi-line def) → keep reading.
   Otherwise → real parse error → report and clear the buffer.
4. Evaluate; if the input was an expression, print the value.
5. `Ctrl-D`/EOF exits; `Ctrl-C` clears the current input line.

### Interpreter semantics (documented deviations from compiled VerBose)

- Int/Long arithmetic wraps at width (Int 32-bit, Long 64-bit); mixed int widths
  unify to the wider one.
- Float is `Double` only; **int + float → runtime error** (matches the compiler's
  "no implicit int/float mixing" rule).
- String `=` is **text equality** (matches `StrEq`); compiled VerBose compares
  string pointers.
- Declared types gate `Dim` initialization and assignment only; function return
  values are untyped.
- `Break`/`Continue` outside a loop → runtime error.

## Implementation checklist

- [ ] `src/interp_value.vb` — `ValueKind`, `Value`, session globals, `InterpError`
- [ ] `src/interp_env.vb` — `InterpFrame`, frame alloc/lookup/store
- [ ] `src/interp_expr.vb` — `InterpEvalExpr`
- [ ] `src/interp_stmt.vb` — `InterpExecStmt`
- [ ] `src/interp_defs.vb` — function/global-var registration (structs/enums: phase 2)
- [ ] `src/interp_entry.vb` — `InterpRunRepl` loop
- [ ] `src/interp.vb` — aggregator (includes the above)
- [ ] `src/verbose.vb` — add `Include "interp.vb"`
- [ ] `src/verbose_main.vb` — add `Case "--repl"`
- [ ] `src/lexer_load.vb` — `LxLexRange` extraction + `LexerLoadString`
- [ ] `make build` (Stage 3 fixpoint) + `make test` (39/39) + `make bootstrap`
- [ ] Smoke tests: `echo '1 + 2' | ./verbose --repl` → `3`; multi-line function defs
- [ ] Docs: `FEATURES.md`, `FLAGS.md` (`--repl`), `STATE.md`, `TODO.md`, `LOGS.md`

## Maintenance notes

- The interpreter is scoped to the core subset and documented as such; it is not a
  second full implementation of the language.
- Cross-check plan: run the existing `tests/test_*.vb` corpus through both the
  compiler (codegen) and the interpreter and diff outputs to catch semantic drift
  between the two evaluation paths.
