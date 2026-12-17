# AGENTS.md — VerBose-Lang

Project memory & engineering guide for AI agents working in `verbose-lang`.
For mutable status and roadmap, check [STATE.md](STATE.md) and [TODO.md](TODO.md) first.
See also: [Wiki Tutorial](https://github.com/thetrung/verbose-lang/wiki/Tutorial), [CACHE.md](CACHE.md), [FEATURES.md](FEATURES.md), [FLAGS.md](FLAGS.md), [LAYOUT.md](LAYOUT.md), [TEST.md](TEST.md), [LOGS.md](LOGS.md).

## Project Identity

- **VerBose-Lang** (`v0.18.4`): brace-free, case-sensitive, Visual Basic–inspired systems language compiled directly to LLVM IR via `clang -O2` (zero GC, native C ABI, **100% self-hosted**).
- **Zero external toolchain deps**: `clang` + `curl` only (no OCaml, no Python). The archival OCaml Stage 0 compiler lives on the `stage0` git branch.
- **Targets** (`--target` / `VERBOSE_TARGET`): `linux-x86_64`, `linux-arm64`, `macos-arm64`, `windows-x86_64`, and freestanding 32-bit `arm-m` (`thumbv7em-unknown-none-eabi`).
- **Companion ecosystem repos** (sibling dirs in `../` when checked out): `verbose-raylib`, `verbose.nvim`, `verbose-pkg` (`vpm`), `verbose-tui`, `verbose-openSKP`, `verbose-viewSKP`, `verbose-sqlite3`, `verbose-curl`.

## Architecture & Compiler Internals (`src/`, 48 files, 20,065 LOC)

Every compilation allocates a single **64 MiB deterministic `Arena`** in `RunSingleTarget` (`src/verbose.vb`) for source pools, tokens, AST nodes, and symbol tables:

| Module | Responsibility & Key Internals |
| --- | --- |
| `src/verbose.vb` | CLI driver, host auto-detection (`VERBOSE_TARGET`, `OS=Windows_NT`, `uname -sm`), `--bounds-check` / `--max-stack` wiring, `verbose test` runner (`test_*.vb` / `*_test.vb`), `clang -O2` invocation, auto-links `-lpthread` only when `CgUsesAsync() = 1` on Linux/Windows. |
| `src/constants.vb` | Version string (`MSG_CLI_VERSION`), diagnostics, `TargetKind`, LLVM datalayouts/triples, inline IR runtime templates (`@__vb_arena_*`, `@__vb_assert_fail`, `@__vb_bounds_fail`, `@__vb_str_eq`, `@__vb_str_concat`, test harness). |
| `src/token.vb`, `src/lexer.vb` | `g_srcPool` (2 MiB byte pool), `g_tokens` (262,144 cap), `$"..."` interpolation scanner, cross-platform (`/` & `\`, `<drive>:`) `Include` loader (max 64 files, 32 `-I` dirs; search: current file dir → `-I` → CWD `.`; diamond include-once + circular-include detection; per-file `modId`). |
| `src/ast.vb`, `src/parser.vb`, `src/printer.vb` | Flat AST pools `g_nodes` (131,072) & `g_kids` (262,144), 64-param/arg capacity, `--ast` pretty-printer. VB-style `(Of T, ...)` generic parameters & arguments (`NdTypeRef`), built-in primitive casts (`NdCast`), `Break`/`Continue` (`NdBreak`/`NdContinue`), `Operator` defs (`NdOpDef`), `Select Case` desugars into `NdMatch`, `With` blocks emit `NdWithTarget`, compile-time literal folding (`PFoldStrLit`) on `&` and `+`. |
| `src/generics.vb` | Pre-TA zero-overhead AST monomorphization pass instantiating generic `Structure`, `Function`, `Sub`, `Async`, and `Operator` templates (`(Of T, ...)`) into concrete AST definitions (`Base__Of_<A1>_And_<A2>_End`), with specialization caching, recursion/depth guards, `T(x)` cast/constructor rewriting, structural call-site type inference, and cross-module `Private` isolation. |
| `src/type_analyzer.vb` | Two-pass semantic checker (1a enums/struct headers → 1b struct fields → 1c globals/funcs/operators/externs → 2 bodies & const global inits). Enforces `Private` module isolation (with `ta_altModId` for cross-module generic type args), target-aware stack-frame budgets (`--max-stack`: `64 KB` hosted / `4 KB` `arm-m`, zero silent `malloc`), zero-cost compile-time constant fixed-array OOB errors (`TaTryEvalConstInt`), primitive cast legality, loop-depth `Break`/`Continue` validation, `Structure` operator overload resolution/uniqueness, unqualified enum fallback + ambiguity errors, `ByRef` lvalue rules, `Static` const initializers, `At` MMIO rules, `Label`/`GoTo`, `Async`/`Await`. |
| `src/codegen.vb` | Direct LLVM IR emitter (opaque `ptr`). Hoists all static `alloca`s to LLVM `entry:` blocks (`CgBeginFuncBody`/`CgEndFuncBody`/`CgEmitHoistedAlloca`) for constant O(1) loop stack & `mem2reg` promotion. Supports explicit opt-in `--bounds-check` (`icmp ult i64` + `@__vb_bounds_fail` / `llvm.trap`). Mangles `Private` symbols from included modules (`modId > 0`) as `@__mod<id>_<name>` and `Operator` overloads as `@__vb_op_<op>_<ty>...`. Tracks innermost `While`/`For` label stacks for `Break`/`Continue`. Aliases `popen`/`pclose` → `_popen`/`_pclose` on Windows. Target-native C ABI struct lowering (`CgClassifyCStruct`: SysV x86-64, AAPCS64 HFA/packed/indirect, Win64, ARM AAPCS), C variadic promotions (`Single→Double`, `Boolean→zext i32`, `Byte/Short→sext i32`, `UByte/UShort→zext i32`), short-circuit boolean `And`/`Or` via phi trampolines, freestanding `arm-m` (`cg_ptrSize = 4`, suppresses unused libc/`pthread` externs, lowers `Async` to synchronous deferred thunks). |

### Standard Library (`std/`, 18 files, 5,510 LOC)
All pure VerBose, zero-GC, Arena-backed:
- `std/strings.vb` — `Str*`, `StrView`, `StrBuilder` (fixed-capacity `SbNew` + v0.18.0 growable `SbGrowNew` with auto-doubling `SbAppend*` and unsigned variants), and zero-libc Arena `{}` formatting (`StrFmt*`, `LongToStr`, `HexToStr`, `DoubleToStr`, `BoolToStr`, `StrJoin`, `StrRepeat`, bare-metal safe).
- `std/sync.vb` — Bare-metal-safe `AtomicInt`, `AtomicLong`, `SpinLock`, `RwSpinLock`, `Once` (`SubPtr()`), `WaitGroup`, `SpinBarrier` (built on LLVM `Atomic*` builtins) + hosted POSIX/winpthreads `Mutex` & `CondVar`.
- `std/math.vb` — `MATH_*`, `Math*` integer/long/double/trig/exp/ln/pow/sqrt (**100% pure VerBose, zero `-lm`**).
- `std/result.vb` — Generic tagged-union `Option(Of T)` (`OptNone`/`OptSome`/`OptIsSome`/`OptIsNone`/`OptUnwrap`/`OptUnwrapOr`) & `Result(Of T, E)` (`ResOk`/`ResErr`/`ResIsOk`/`ResIsErr`/`ResUnwrap`/`ResUnwrapOr`/`ResUnwrapErr`/`ResOkOpt`/`ResErrOpt`, zero libc, bare-metal safe).
- `std/collections.vb` — Generic `Vec(Of T)`, `Ring(Of T)`, `Buffer(Of T)` (fixed-capacity circular buffer, `BufferAppend` overwrites the oldest item when full) + concrete `IntVec`, `PtrVec`, `IntRing`, `IntMap`.
- `std/io.vb` — `IoBuf`, `IoReadFile`, `IoWriteFile`, `IoWriteText`, `IoAppendText`, `IoWriteAt`, `IoFileExists`, `IoFileSize`, `IoRemoveFile`, `IoPrint`, `IoPrintLn`, `IoReadLine`, plus hosted fd-level I/O (`IoFdOpen`/`IoFdClose`/`IoFdSeek`/`IoFdRead`/`IoFdWriteAll` — Darwin `O_*` translation + variadic `open()` prototype so the mode argument survives on arm64 Darwin) and poll multiplexing (`IoPollSet`/`IoPollEvents`/`IoPollWait`).
- `std/process.vb` — Hosted POSIX process primitives: `fork`/`execvp`/`waitpid`/`kill`/`pipe`/`dup2`/`access`/`_exit` FFI + wait-status decoding (`ProcExited`/`ProcExitCode`/`ProcSignaled`/`ProcTermSig`), `ProcSpawn`, blocking `ProcRun`, `ProcAccess`. Hosted-only (not arm-m safe); Windows later.
- `std/threads.vb` — Hosted thread primitives: `pthread_create`/`pthread_join`/`pthread_detach`/`pthread_self` FFI + `ThreadSpawn`/`ThreadJoin`/`ThreadDetach`/`ThreadSelf`/`ThreadIsSelf`. The seam for a later winpthread port. Hosted-only (not arm-m safe).
- `std/span.vb` — Generic `Span(Of T)` + concrete `ByteSpan`, `IntSpan`, `LongSpan`, `SingleSpan`, `PtrSpan` (`*SpanFrom`, `*SpanInBounds`, `*SpanGet`, `*SpanSet`, `*SpanAt`, `*SpanSub` — explicit length-carried bounds-checked views, zero libc, bare-metal safe).
- `std/json.vb` — Strict RFC 8259 Arena-backed DOM parser (`JsonParse`, `JsonDoc`, `JsonNode`, `JsonGet`/`JsonAt`/`JsonFirst`/`JsonNext`, `JsonAs*`, `JsonStringify`) and streaming `JsonWriter` (`JwNew`, `JwBeginObj`/`JwBeginArr`, `JwField*`, `JwFinish` — zero libc, bare-metal safe).
- `std/bignum.vb` — Fixed-capacity 512-bit signed `BigNum` (sign-magnitude value struct: 16×u32 limbs + count + sign, zero libc/arena, bare-metal safe): `BnZero`/`BnFromLong`/`BnFromULong`/`BnFromString`, `BnAdd`/`BnSub`/`BnMul`/`BnDiv`/`BnMod` (truncating toward zero, remainder takes dividend sign), `BnCmp`, `BnToString` (caller buffer, `-1` if too small), full operator overloads; documented 512-bit wrap + zero-divisor→0.

### Tests (`tests/`)
- 48 native pure-VerBose `Test`/`Assert` suites (`tests/test_*.vb`, 328 `Test` blocks) + `tests/bootstrap_suite.vb` + `tests/harness.vb` + `tests/raylib/` (Raylib 5.x bindings, demos & headless C shim).

## Build, Bootstrap & Test Commands

```bash
make bootstrap                            # Cold-bootstrap ./verbose from checked-in verbose.ll via clang + Stage 1->2->3 fixpoint
make build                                # Stage 1 -> 2 -> 3 fixpoint (diff verbose2.ll verbose3.ll) + bootstrap_suite.vb
make bootstrap-ir                         # Regenerate checked-in target-neutral verbose.ll from ./verbose
make pkg-arch                             # Build Arch Linux .pkg.tar.zst + pacman repo DB in packaging/arch/
make test                                 # All 48 suites in PARALLEL (JOBS ?= nproc; output replayed in scan order — byte-identical to sequential; `make test-serial` = the old ./verbose test path)
make test-all                             # Full fixpoint build + all tests
./verbose test tests/test_<name>.vb       # Run a single suite
./verbose --ast file.vb                   # Dump parsed AST
./verbose --ta --emit-only file.vb        # Type-check & emit .ll only
./verbose --ir --emit-only file.vb        # Print generated LLVM IR
./verbose --target arm-m -c file.vb       # Cross-compile freestanding Thumb .o
```

## VerBose Language Quick Memory (Writing `.vb` Correctly)

- **Syntax**: Case-sensitive PascalCase keywords (`Dim`, `Integer`, `End If`, `True`, `False`); comments `'`; no `{}` or `[]` anywhere except `{expr}` inside `$"..."` (escape literal braces as `{{`/`}}`).
- **Types & Casts**: `Byte`/`Short`/`Integer`/`Long`, unsigned siblings `UByte`/`UShort`/`UInt`/`ULong` (same widths; signed↔unsigned never mixes implicitly — cast explicitly), `Single`/`Double`, `Boolean`, `Pointer`/`String` (alias), `Arena`, `Task`/`Task(T)`, `Nothing`. Uninitialized locals auto zero-initialize. Explicit conversions are built in: `Byte(x)`, `Short(x)`, `Integer(x)`, `Long(x)`, `UByte(x)`, `UShort(x)`, `UInt(x)`, `ULong(x)`, `Single(x)`, `Double(x)`, `Boolean(x)`, `Pointer(x)`, `String(x)` (use `Single(i)` / `Integer(f)` when mixing ints & floats).
- **Declarations & Params**: Grouped same-type & mixed-type `Dim`/`Static`/fields/params allowed (`Dim a, b As Integer = 0`, `Dim x = 1, y = 2 As Integer`). Pass-by-value is default (**no `ByVal` keyword**). `ByRef` params bind **implicitly** at the call site since v0.18.0 (`foo(x)` with an lvalue `x`; explicit `foo(ByRef x)` stays legal; non-lvalues rejected). `ByRef` propagates across grouped params before `As`.
- **Control Flow**: The trailing `Do` on loop headers is **optional** (v0.18.0): `While cond` / `While cond Do` and `For i = a To b` / `For i = a To b Do` both parse (inclusive bounds, step `+1`, `i` auto-declared `Integer`). `Break` and `Continue` target the innermost `While` or `For` loop (`Continue` increments `For` counters). `If` supports both block form (`If cond Then ... End If`) and single-line `If cond Then stmt [Else stmt]` (no `End If` required; a same-line trailing `End If` is the legacy form and always binds to it; a next-line `End If` binds to the single-line `If` only when no block-form `If` is open — inside a block `If` it closes that enclosing `If`). No `ElseIf` — use `Match With` as an `ElseIf` ladder.
- **Operators & Overloading**: `And`/`Or` short-circuit on `Boolean` and are bitwise on integers (`Shr` is logical right shift `lshr`). `Not`, `And`, `Or`, `Xor` bind looser than comparisons — parenthesize bitwise ops in comparisons (`(m And 4) = 4`) and compound boolean clauses. No implicit int/float mixing in binary ops. `Structure` types support `[Public|Private] Operator <op>(params) As RetType ... End Operator` for binary (`+`, `-`, `*`, `/`, `Mod`, `&`, `=`, `<>`, `<`, `>`, `<=`, `>=`, `And`, `Or`, `Xor`, `Shl`, `Shr`) and unary (`-`, `Not`) operators (with mixed struct/scalar overloads and contextual numeric literal matching).
- **Strings**: `s1 = s2` compares pointers, NOT text — use `StrEq(s1, s2)` or `Match s With` (null-safe `strcmp`). Runtime `&`/`+` concat and `$"..."` allocate via `calloc` (call `HeapFree` or use `Arena` + `std/strings.vb` in hot loops). String literals support C-style escapes (`\n`, `\r`, `\t`, `\"`, `\\`, `\0`) plus `\uXXXX` BMP code-point escapes decoded to UTF-8 at compile time (v0.18.0).
- **Enums & Structs**: Every `Enum` member requires explicit `= <int>` (no auto-numbering); unqualified member lookup works unless ambiguous. Structs support positional `T(a, b)`, named `T With ( a = 1 )`, and zero-copy `With lval ... End With` blocks.
- **Built-in C helpers** (no `Declare` needed): `Printf`, `Malloc`, `Calloc`, `Realloc`, `Free`, `Fopen`, `Getc`, `Putc`, plus the stdio FILE\* tier `Fclose`, `Fseek`, `Ftell`, `Fread`, `Fwrite`, `Remove`, `StrLen`, `GetEnv` (i64 size/offset slots auto-widen from Integer literals; hosted targets only).
- **FFI `Declare` sugar (v0.18.0)**: `Declare Function name Alias "c_sym"(params) As T` binds the VerBose name to any C symbol (emitted verbatim); `Declare Extern ... End Declare` groups up to 256 prototypes (mixed `Function`/`Sub`, alias and plain); the `@not-tail-call` codegen tag (v0.18.3) prefixes any prototype — every call to it carries a volatile store/load barrier so clang -O2 cannot form a tail call; per-target C type aliases `c_int`/`c_uint`/`c_char`/`c_long`/`c_size_t`/`c_ssize_t`/`c_void_ptr` are pure parse-time sugar (`c_char`→Byte/i8, `c_void_ptr`→Pointer; `c_long` is i64 on 64-bit Linux/macOS, i32 on Windows/arm-m; `c_size_t`/`c_ssize_t` follow pointer width).
- **Assert**: `Assert cond [, "msg"]` requires a `Boolean` condition — bare integers are a compile-time error since v0.18.0 (write `x <> 0` / `x = 0`). No truthy-zero trap.

## Hard Invariants & Gotchas

1. **Bootstrap fixpoint safety**: `make build` and `make bootstrap` must pass Stage 3 byte-for-byte (`verbose2.ll == verbose3.ll`). Never dogfood new syntax inside `src/` before bootstrapping a `./verbose` binary that parses it; refresh checked-in `verbose.ll` via `make bootstrap-ir` when updating compiler syntax/releases (and update `BOOTSTRAP_CHAIN` in `makefile` if adding a cut-point).
2. **Multi-target & C ABI parity**: Any `codegen.vb` change must preserve pointer sizes (`4` on `arm-m`, `8` on 64-bit), all 4 C struct ABIs, C variadic promotions, and freestanding `arm-m` cleanliness (no unused host libc/`pthread` decls).
3. **Pure stdlib & zero-script CI**: Keep `std/math.vb` free of `-lm`, `std/strings.vb` free of libc, and builds/tests/CI free of Python/OCaml.
4. **Zero hidden magic / no silent auto-spill**: Never add silent implicit conversions or automatic `Dim`→`malloc` heap spilling behind the programmer's back. Oversized stack locals/frames (`> 64 KB` hosted, `> 4 KB` `arm-m`, overrideable via `--max-stack`) are hard compile-time errors in `type_analyzer.vb` requiring explicit `HeapAlloc`, `ArenaAlloc`, or `Static`.
5. **Docs hygiene**: Update `FEATURES.md`, `FLAGS.md`, `LAYOUT.md`, `STATE.md`, `TODO.md`, `LOGS.md` (and the GitHub Wiki if language syntax/features change) when modifying compiler capabilities.
