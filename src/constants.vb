' VerBose Self-Hosting Compiler (verbose) - Shared Diagnostics, Messages & LLVM IR Templates

' --- Compiler Version & CLI Driver Messages ---
Public Static MSG_CLI_VERSION As Pointer = "verbose 0.21.0 (VerBose-Lang Self-Hosted Compiler)\n"
Public Static MSG_CLI_USAGE As Pointer = "Usage: verbose <filename>.vb [options]\n" &
  "       verbose test [file.vb | dir] [options]\n" &
  "  test         Run built-in Test/Assert blocks in a .vb file or directory (default: tests)\n" &
  "  --test       Alias for 'verbose test'\n" &
  "  --ast        Show parsed AST\n" &
  "  --ir         Show generated LLVM-IR\n" &
  "  --ta         Verbose type-analyzer pass (runs automatically before codegen)\n" &
  "  --no-ta      Skip semantic type-analyzer pass\n" &
  "  --arena-report Print the ArenaCreate accounting (sites, per-owner min/max, total max-cap) + per-variable leak check\n" &
  "  --arena-strict   Fail the build if a created arena never reaches a destroy or a transfer (ByRef chains are followed to the leaf; report printed on failure; default: off)\n" &
  "  --bounds-check Enable runtime bounds checks on fixed-size arrays (default: off)\n" &
  "  --max-stack <N> Max stack frame bytes per function (default: 65536 hosted, 4096 arm-m; 0 disables)\n" &
  "  -g, --debug  Emit LLVM DWARF debug info (file names & line numbers) and compile with clang -O0 -g\n" &
  "  --emit-only  Emit .ll only (skip clang & execution)\n" &
  "  -c, --emit-obj Compile to object file (.o) via clang -c (skip linking & run)\n" &
  "  --target <t> Target: linux-x86_64, linux-arm64, macos-arm64, windows-x86_64, arm-m\n" &
  "  --no-run     Compile binary with clang without executing it\n" &
  "  --incremental Cache by source+flags hash; reuse prior .ll/binary on hit\n" &
  "  -I <dir>     Add module Include search directory\n" &
  "  -o <path>    Specify output binary path (or .ll path with --emit-only)\n" &
  "  -l<lib>      Link external C library (e.g. -lm, -lraylib)\n" &
  "  -L<dir>      Add library search path for clang\n" &
  "  <file.c/.o>  Additional C/object files to compile and link with clang\n" &
  "  -h, --help   Show this help message\n" &
  "  --version    Show compiler version\n"

Public Static MSG_CLI_PARSE_ABORT = "verbose: aborting due to %d parse error(s)\n",
  MSG_CLI_AST_HEADER = "\n --------- Parsed Source Code ---------\n",
  MSG_CLI_TA_OK = " [OK] Type Analyzer: semantic check passed.\n",
  MSG_CLI_IR_HEADER = "\n ------- GENERATED LLVM IR CODE -------\n",
  MSG_CLI_CLANG_STATUS = "Status: clang = %d\n",
  MSG_CLI_ERR_O_ARG = "Error: -o requires a path argument\n",
  MSG_CLI_ERR_I_ARG = "Error: -I requires a directory argument\n",
  MSG_CLI_ERR_TARGET_ARG = "Error: --target requires a target name (linux-x86_64, linux-arm64, macos-arm64, windows-x86_64, arm-m)\n",
  MSG_CLI_ERR_UNKNOWN_TARGET = "Error: unknown target '%s' (supported: linux-x86_64, linux-arm64, macos-arm64, windows-x86_64, arm-m)\n",
  MSG_CLI_ERR_STACK_ARG = "Error: --max-stack requires a non-negative integer byte limit\n",
  MSG_CLI_ERR_UNKNOWN_OPT = "Unknown option: %s\n",
  MSG_CLI_ERR_UNEXPECTED_ARG = "Unexpected argument: %s\n",
  MSG_CLI_TEST_NO_BLOCKS = "verbose test error: no Test blocks found in '%s'\n",
  MSG_CLI_TEST_SCAN_FAIL = "verbose test error: failed to scan directory '%s'\n",
  MSG_CLI_TEST_NO_FILES = "verbose test error: no test_*.vb or *_test.vb files found in '%s'\n",
  MSG_CLI_TEST_RUNNING = "\n=== Running %s ===\n",
  MSG_CLI_TEST_SEP = "\n========================================\n",
  MSG_CLI_TEST_SUMMARY = "Test suites: %d/%d passed, %d failed.\n",
  MSG_CLI_ARENA_STRICT_FAIL = "verbose error (--arena-strict): %d unpaired ArenaCreate site(s) - destroy or transfer every created arena (see report above)\n" As Pointer

' --- Lexer & Module Loader Diagnostics ---
Public Static MSG_LEX_INC_NOT_FOUND = "Module Load Error: Included file not found: '%s'\n",
  MSG_LEX_CIRCULAR_INC = "Module Load Error: Circular Include detected: '%s'\n",
  MSG_LEX_OPEN_FAIL = "verbose error: cannot open file '%s'\n",
  MSG_LEX_OOM = "verbose error: arena OOM reading file\n",
  MSG_LEX_UNEXPECTED_CHAR = "verbose lexer error: unexpected char %d at line %d\n",
  MSG_LEX_UNTERM_INTERP = "verbose lexer error: unterminated interpolated string at line %d\n" As Pointer

' --- Parser Diagnostics ---
Public Static MSG_PARSE_EXPECT = "verbose parse error: expected token %s, got %s at line %d\n",
  MSG_PARSE_EXPECT_DO = "verbose parse error: expected Do - loop headers end with Do: While cond Do ... End While (For: For i = a To b Do ... End For), got %s at line %d\n",
  MSG_PARSE_EXPECT_TYPE = "verbose parse error: expected type, got token %s at line %d\n",
  MSG_PARSE_EXTERN_FULL = "verbose parse error: Declare Extern block exceeds 256 prototypes at line %d\n",
  MSG_PARSE_EXTERN_UNCLOSED = "verbose parse error: Declare Extern block is missing 'End Declare' at line %d\n",
  MSG_PARSE_UNEXPECTED_PRIMARY = "verbose parse error: unexpected token %s in primary at line %d\n",
  MSG_PARSE_INVALID_ASSIGN = "verbose parse error: invalid assignment target at line %d\n" As Pointer

' --- Type Analyzer Shared Diagnostics ---
Public Static MSG_TA_ARRAY_SIZE_POS = "Semantic Type Error: Array size must be greater than 0\n",
  MSG_TA_PRIVATE_TYPE = "Semantic Type Error: Cannot access Private type '",
  MSG_TA_UNKNOWN_TYPE = "Semantic Type Error: Unknown type '",
  MSG_TA_FROM_MOD_SUFFIX = "' from included module (mark it Internal to share across files)\n",
  MSG_TA_BYREF_LVALUE = "Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n",
  MSG_TA_INDEX_INT = "Semantic Type Error: Array index must be an integer type\n",
  MSG_TA_INDEX_NON_ARR = "Semantic Type Error: Cannot index non-array, non-pointer expression\n",
  MSG_TA_BINOP_MISMATCH = "Semantic Type Error: Type mismatch in binary operation: ",
  MSG_TA_FLOAT_BITWISE = "Semantic Type Error: Unsupported bitwise operation on floating point values\n",
  MSG_TA_STR_CONCAT_ERR = "Semantic Type Error: String concatenation '&' requires Pointer or Byte array operands\n",
  MSG_TA_STATIC_ARR_OVERFLOW = "Semantic Type Error: Static array initializer has %d elements, exceeding size %d\n",
  MSG_TA_STATIC_STRUCT_MISMATCH = "Semantic Type Error: Static struct type mismatch\n",
  MSG_TA_STATIC_CONST_ERR = "Semantic Type Error: Static variable initializer must be a compile-time constant\n",
  MSG_TA_BUILTIN_NO_BYREF = "Semantic Type Error: Built-in function does not accept ByRef arguments\n",
  MSG_TA_AT_NON_STATIC = "Semantic Type Error: 'At' fixed memory address is only allowed on module-level Static declarations\n",
  MSG_TA_AT_WITH_INIT = "Semantic Type Error: Fixed-address 'At' Static variable cannot have an initializer\n",
  MSG_TA_AT_CONST_ADDR = "Semantic Type Error: 'At' fixed memory address must be an integer literal\n",
  MSG_TA_VOLATILE_ADDR = "Semantic Type Error: VolatileLoad/VolatileStore address must be a Pointer or integer\n",
  MSG_TA_VOLATILE_TYPE = "Semantic Type Error: VolatileLoad/VolatileStore requires a non-empty type\n",
  MSG_TA_VOLATILE_STORE_MISMATCH = "Semantic Type Error: VolatileStore value type mismatch\n",
  MSG_TA_ADDRESSOF_TARGET = "Semantic Type Error: AddressOf requires a variable, struct field, array element, or function\n",
  MSG_TA_PTR_ADDR = "Semantic Type Error: PtrRead/PtrWrite/PtrAdd address must be a Pointer, array, or integer\n",
  MSG_TA_PTR_TYPE = "Semantic Type Error: PtrRead/PtrWrite requires a non-empty type\n",
  MSG_TA_PTR_WRITE_MISMATCH = "Semantic Type Error: PtrWrite value type mismatch\n",
  MSG_TA_PTR_OFFSET_INT = "Semantic Type Error: PtrAdd offset must be an integer type\n",
  MSG_TA_DUP_LABEL = "Semantic Type Error: Duplicate label '",
  MSG_TA_UNDEF_LABEL = "Semantic Type Error: Undefined GoTo label '",
  MSG_TA_AWAIT_NON_TASK = "Semantic Type Error: Await requires a Task expression\n",
  MSG_TA_ASYNC_MAIN = "Semantic Type Error: Entry point 'main' cannot be Async\n",
  MSG_TA_INTERP_TYPE = "Semantic Type Error: Unsupported type in string interpolation\n",
  MSG_TA_MATCH_TYPE = "Semantic Type Error: Match Case pattern type mismatch\n",
  MSG_TA_MATCH_GUARD = "Semantic Type Error: Match When guard must be Boolean\n" As Pointer

Public Static MSG_TA_BREAK_LOOP = "Semantic Type Error: 'Break' can only be used inside a While or For loop\n",
  MSG_TA_CONTINUE_LOOP = "Semantic Type Error: 'Continue' can only be used inside a While or For loop\n",
  MSG_TA_OP_ARITY = "Semantic Type Error: Operator overload has invalid parameter count\n",
  MSG_TA_OP_BYREF = "Semantic Type Error: Operator overload parameters cannot be ByRef\n",
  MSG_TA_OP_STRUCT = "Semantic Type Error: Operator overload must have at least one Structure parameter\n",
  MSG_TA_OP_RET = "Semantic Type Error: Operator overload must specify a non-Nothing return type\n",
  MSG_TA_OP_DUP = "Semantic Type Error: Duplicate operator overload definition\n",
  MSG_TA_OP_NO_OVERLOAD = "Semantic Type Error: No matching Operator overload for Structure operand(s)\n",
  MSG_TA_UNION_BYREF = "Semantic Type Error: Union variant fields cannot be ByRef\n",
  MSG_TA_UNION_DUP_VAR = "Semantic Type Error: Duplicate variant name in Union definition\n",
  MSG_TA_UNION_EMPTY = "Semantic Type Error: Union must declare at least one Case variant\n",
  MSG_TA_UNION_PAT_MULTI_BIND = "Semantic Type Error: Cannot bind payload variables in comma-separated multi-variant Case pattern (use '_' to ignore)\n",
  MSG_TA_DEFER_RETURN = "Semantic Type Error: 'Return' cannot be used inside a Defer block\n",
  MSG_TA_DEFER_BREAK = "Semantic Type Error: 'Break' cannot escape a Defer block\n",
  MSG_TA_DEFER_CONTINUE = "Semantic Type Error: 'Continue' cannot escape a Defer block\n",
  MSG_TA_DEFER_GOTO = "Semantic Type Error: 'GoTo' cannot be used inside a Defer block\n",
  MSG_TA_DEFER_LABEL = "Semantic Type Error: 'Label' cannot be declared inside a Defer block\n",
  MSG_TA_DEFER_GOTO_CROSS = "Semantic Type Error: 'GoTo' cannot jump across a Defer statement\n",
  MSG_TA_FP_ASYNC = "Semantic Type Error: Cannot take AddressOf an Async function\n",
  MSG_TA_FP_CALL_NON_FP = "Semantic Type Error: Cannot invoke expression that is not a function pointer\n",
  MSG_TA_ATOMIC_ADDR = "Semantic Type Error: Atomic operation address must be a Pointer, array, or integer address\n",
  MSG_TA_ATOMIC_TYPE = "Semantic Type Error: Atomic operation requires Integer, Long, or Pointer type (Integer or Long for Add/Sub/Exchange/Cas)\n",
  MSG_TA_ATOMIC_VAL_MISMATCH = "Semantic Type Error: Atomic operation value type does not match target type\n" As Pointer

' --- Generics / Monomorphizer Diagnostics ---
Public Static MSG_GM_MAX_DEPTH = "Generic Error: Maximum generic instantiation depth exceeded (possible infinite recursive instantiation)\n",
  MSG_GM_MAX_SPECS = "Generic Error: Maximum generic specialization limit exceeded\n",
  MSG_GM_NESTED_TASK = "Generic Error: Nested Task(Task(...)) is not supported\n" As Pointer

' --- Codegen Diagnostics ---
Public Static MSG_CG_OPEN_FAIL = "verbose codegen error: cannot open output file\n",
  MSG_CG_UNDEF_VAR = "verbose codegen error: undefined variable\n",
  MSG_CG_INVALID_LVAL = "verbose codegen error: invalid lvalue\n" As Pointer

' --- Target Platform Presets & LLVM Target Triples / Data Layouts ---
Public Enum TargetKind
  TgtLinuxX64 = 0
  TgtMacosArm64 = 1
  TgtArmM = 2
  TgtLinuxArm64 = 3
  TgtWindowsX64 = 4
End Enum

Public Static IR_DL_LINUX_X64 = "target datalayout = \"e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128\"\n",
  IR_TRIPLE_LINUX_X64 = "target triple = \"x86_64-pc-linux-gnu\"\n\n",
  IR_DL_LINUX_ARM64 = "target datalayout = \"e-m:e-i8:8:32-i16:16:32-i64:64-i128:128-n32:64-S128\"\n",
  IR_TRIPLE_LINUX_ARM64 = "target triple = \"aarch64-unknown-linux-gnu\"\n\n",
  IR_DL_MACOS_ARM64 = "target datalayout = \"e-m:o-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-n32:64-S128\"\n",
  IR_TRIPLE_MACOS_ARM64 = "target triple = \"arm64-apple-macosx11.0.0\"\n\n",
  IR_DL_WINDOWS_X64 = "target datalayout = \"e-m:w-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128\"\n",
  IR_TRIPLE_WINDOWS_X64 = "target triple = \"x86_64-w64-windows-gnu\"\n\n",
  IR_DL_ARM_M = "target datalayout = \"e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64\"\n",
  IR_TRIPLE_ARM_M = "target triple = \"thumbv7em-unknown-none-eabi\"\n\n",
  CLANG_TRIPLE_LINUX_X64 = "x86_64-pc-linux-gnu",
  CLANG_TRIPLE_LINUX_ARM64 = "aarch64-unknown-linux-gnu",
  CLANG_TRIPLE_MACOS_ARM64 = "arm64-apple-macosx11.0.0",
  CLANG_TRIPLE_WINDOWS_X64 = "x86_64-w64-windows-gnu",
  CLANG_TRIPLE_ARM_M = "thumbv7em-unknown-none-eabi" As Pointer

' --- LLVM IR Module & Runtime Templates (emitted via fputs) ---
Public Static IR_MODULE_HEADER = "; Generated by verbose (VerBose Self-Hosting Compiler)\n\n",
  IR_ARENA_STRUCT_DEF = "%struct.__vb_arena = type { ptr, i64, i64 }\n\n",
  IR_MEMCPY_DECL = "declare void @llvm.memcpy.p0.p0.i64(ptr nocapture writeonly, ptr nocapture readonly, i64, i1 immarg)\n\n" As Pointer

Public Static IR_ARENA_RT_INIT_HEAP As Pointer = "declare void @llvm.memset.p0.i64(ptr nocapture writeonly, i8, i64, i1 immarg)\n\n" &
  "define internal void @__vb_arena_init_heap(ptr %a, i64 %cap) {\n" &
  "entry:\n" &
  "  %valid = icmp sgt i64 %cap, 0\n" &
  "  br i1 %valid, label %alloc_blk, label %zero_blk\n" &
  "alloc_blk:\n" &
  "  %mem = call ptr @calloc(i64 1, i64 %cap)\n" &
  "  %ok = icmp ne ptr %mem, null\n" &
  "  br i1 %ok, label %store_ok, label %zero_blk\n" &
  "store_ok:\n" &
  "  %p0 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 0\n" &
  "  store ptr %mem, ptr %p0, align 8\n" &
  "  %p1 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 1\n" &
  "  store i64 %cap, ptr %p1, align 8\n" &
  "  %p2 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  store i64 0, ptr %p2, align 8\n" &
  "  ret void\n" &
  "zero_blk:\n" &
  "  store %struct.__vb_arena zeroinitializer, ptr %a, align 8\n" &
  "  ret void\n" &
  "}\n\n"

Public Static IR_ARENA_RT_INIT_BUF As Pointer = "define internal void @__vb_arena_init_buf(ptr %a, ptr %buf, i64 %cap) {\n" &
  "entry:\n" &
  "  %valid = icmp sgt i64 %cap, 0\n" &
  "  br i1 %valid, label %store_ok, label %zero_blk\n" &
  "store_ok:\n" &
  "  %p0 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 0\n" &
  "  store ptr %buf, ptr %p0, align 8\n" &
  "  %p1 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 1\n" &
  "  store i64 %cap, ptr %p1, align 8\n" &
  "  %p2 = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  store i64 0, ptr %p2, align 8\n" &
  "  ret void\n" &
  "zero_blk:\n" &
  "  store %struct.__vb_arena zeroinitializer, ptr %a, align 8\n" &
  "  ret void\n" &
  "}\n\n"

Public Static IR_ARENA_RT_ALLOC As Pointer = "define internal ptr @__vb_arena_alloc(ptr %a, i64 %size) {\n" &
  "entry:\n" &
  "  %cap_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 1\n" &
  "  %cap = load i64, ptr %cap_ptr, align 8\n" &
  "  %off_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  %off = load i64, ptr %off_ptr, align 8\n" &
  "  %le0 = icmp sle i64 %size, 0\n" &
  "  br i1 %le0, label %oom, label %align_blk\n" &
  "align_blk:\n" &
  "  %plus7 = add i64 %size, 7\n" &
  "  %aligned = and i64 %plus7, -8\n" &
  "  %new_off = add i64 %off, %aligned\n" &
  "  %wrap = icmp ult i64 %new_off, %off\n" &
  "  %ovf = icmp ugt i64 %new_off, %cap\n" &
  "  %fail = or i1 %wrap, %ovf\n" &
  "  br i1 %fail, label %oom, label %ok\n" &
  "ok:\n" &
  "  %base_slot = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 0\n" &
  "  %base = load ptr, ptr %base_slot, align 8\n" &
  "  %isnull = icmp eq ptr %base, null\n" &
  "  br i1 %isnull, label %oom, label %commit\n" &
  "commit:\n" &
  "  store i64 %new_off, ptr %off_ptr, align 8\n" &
  "  %res = getelementptr inbounds i8, ptr %base, i64 %off\n" &
  "  call void @llvm.memset.p0.i64(ptr align 8 %res, i8 0, i64 %aligned, i1 false)\n" &
  "  ret ptr %res\n" &
  "oom:\n" &
  "  call void @__vb_arena_oom_fail(i64 %size, i64 %off, i64 %cap)\n" &
  "  unreachable\n" &
  "}\n\n"

' --- Arena OOM failure: fail loudly (hosted: print + exit(1); freestanding: llvm.trap) ---
Public Static IR_ARENA_RT_OOM_HOSTED As Pointer = "@__vb_arena_oom_fmt = private unnamed_addr constant [64 x i8] c\"verbose error: arena OOM (alloc %lld bytes, %lld of %lld used)\\0A\\00\", align 1\n\n" &
  "define internal void @__vb_arena_oom_fail(i64 %size, i64 %used, i64 %cap) {\n" &
  "entry:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_arena_oom_fmt, i64 %size, i64 %used, i64 %cap)\n" &
  "  call i32 @fflush(ptr null)\n" &
  "  call void @exit(i32 1)\n" &
  "  unreachable\n" &
  "}\n\n"

Public Static IR_ARENA_RT_OOM_FREESTANDING As Pointer = "define internal void @__vb_arena_oom_fail(i64 %size, i64 %used, i64 %cap) {\n" &
  "entry:\n" &
  "  call void @llvm.trap()\n" &
  "  unreachable\n" &
  "}\n\n"

Public Static IR_ARENA_RT_OPS As Pointer = "define internal void @__vb_arena_reset(ptr %a) {\n" &
  "  %off_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  store i64 0, ptr %off_ptr, align 8\n" &
  "  ret void\n" &
  "}\n\n" &
  "define internal i64 @__vb_arena_used(ptr %a) {\n" &
  "  %off_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  %off = load i64, ptr %off_ptr, align 8\n" &
  "  ret i64 %off\n" &
  "}\n\n" &
  "define internal i64 @__vb_arena_capacity(ptr %a) {\n" &
  "  %cap_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 1\n" &
  "  %cap = load i64, ptr %cap_ptr, align 8\n" &
  "  ret i64 %cap\n" &
  "}\n\n" &
  "define internal i64 @__vb_arena_remaining(ptr %a) {\n" &
  "  %cap_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 1\n" &
  "  %cap = load i64, ptr %cap_ptr, align 8\n" &
  "  %off_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  %off = load i64, ptr %off_ptr, align 8\n" &
  "  %rem = sub i64 %cap, %off\n" &
  "  ret i64 %rem\n" &
  "}\n\n"

Public Static IR_ARENA_RT_REWIND_DESTROY As Pointer = "define internal void @__vb_arena_rewind(ptr %a, i64 %mark) {\n" &
  "entry:\n" &
  "  %off_ptr = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 2\n" &
  "  %off = load i64, ptr %off_ptr, align 8\n" &
  "  %nonneg = icmp sge i64 %mark, 0\n" &
  "  %le_off = icmp sle i64 %mark, %off\n" &
  "  %ok = and i1 %nonneg, %le_off\n" &
  "  br i1 %ok, label %do_rewind, label %done\n" &
  "do_rewind:\n" &
  "  store i64 %mark, ptr %off_ptr, align 8\n" &
  "  br label %done\n" &
  "done:\n" &
  "  ret void\n" &
  "}\n\n" &
  "define internal void @__vb_arena_destroy(ptr %a) {\n" &
  "entry:\n" &
  "  %base_slot = getelementptr inbounds %struct.__vb_arena, ptr %a, i32 0, i32 0\n" &
  "  %base = load ptr, ptr %base_slot, align 8\n" &
  "  %nonnull = icmp ne ptr %base, null\n" &
  "  br i1 %nonnull, label %do_free, label %clear\n" &
  "do_free:\n" &
  "  call void @free(ptr %base)\n" &
  "  br label %clear\n" &
  "clear:\n" &
  "  store %struct.__vb_arena zeroinitializer, ptr %a, align 8\n" &
  "  ret void\n" &
  "}\n\n"

Public Static IR_ASSERT_TEST_DECLS As Pointer = "@__vb_test_cur_fail = internal global i32 0, align 4\n" &
  "@__vb_assert_fmt = private unnamed_addr constant [27 x i8] c\"  [ASSERT FAILED] line %d\\0A\\00\", align 1\n" &
  "@__vb_assert_msg_fmt = private unnamed_addr constant [31 x i8] c\"  [ASSERT FAILED] line %d: %s\\0A\\00\", align 1\n" &
  "@__vb_test_pass_fmt = private unnamed_addr constant [11 x i8] c\"[PASS] %s\\0A\\00\", align 1\n" &
  "@__vb_test_fail_fmt = private unnamed_addr constant [11 x i8] c\"[FAIL] %s\\0A\\00\", align 1\n" &
  "@__vb_test_sum_fmt = private unnamed_addr constant [42 x i8] c\"\\0ASummary: %d/%d tests passed, %d failed.\\0A\\00\", align 1\n\n"

Public Static IR_ASSERT_TEST_FN As Pointer = "define internal void @__vb_assert_fail(i32 %line, ptr %msg) {\n" &
  "entry:\n" &
  "  store i32 1, ptr @__vb_test_cur_fail, align 4\n" &
  "  %isnull = icmp eq ptr %msg, null\n" &
  "  br i1 %isnull, label %no_msg, label %has_msg\n" &
  "no_msg:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_assert_fmt, i32 %line)\n" &
  "  br label %done\n" &
  "has_msg:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_assert_msg_fmt, i32 %line, ptr %msg)\n" &
  "  br label %done\n" &
  "done:\n" &
  "  call i32 @fflush(ptr null)\n" &
  "  ret void\n" &
  "}\n\n"

Public Static IR_ASSERT_NORM_DECLS As Pointer = "@__vb_assert_fmt = private unnamed_addr constant [25 x i8] c\"[ASSERT FAILED] line %d\\0A\\00\", align 1\n" &
  "@__vb_assert_msg_fmt = private unnamed_addr constant [29 x i8] c\"[ASSERT FAILED] line %d: %s\\0A\\00\", align 1\n\n"

Public Static IR_ASSERT_NORM_FN As Pointer = "define internal void @__vb_assert_fail(i32 %line, ptr %msg) {\n" &
  "entry:\n" &
  "  %isnull = icmp eq ptr %msg, null\n" &
  "  br i1 %isnull, label %no_msg, label %has_msg\n" &
  "no_msg:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_assert_fmt, i32 %line)\n" &
  "  br label %done\n" &
  "has_msg:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_assert_msg_fmt, i32 %line, ptr %msg)\n" &
  "  br label %done\n" &
  "done:\n" &
  "  call i32 @fflush(ptr null)\n" &
  "  call void @exit(i32 1)\n" &
  "  ret void\n" &
  "}\n\n"

Public Static IR_ASSERT_FREESTANDING_FN As Pointer = "define internal void @__vb_assert_fail(i32 %line, ptr %msg) {\n" &
  "entry:\n" &
  "  call void @llvm.trap()\n" &
  "  unreachable\n" &
  "}\n\n"

Public Static IR_BOUNDS_HOSTED_FN As Pointer = "@__vb_bounds_fmt = private unnamed_addr constant [54 x i8] c\"Runtime Error: Array index %lld out of bounds (%lld)\\0A\\00\", align 1\n\n" &
  "define internal void @__vb_bounds_fail(i64 %idx, i64 %len) {\n" &
  "entry:\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_bounds_fmt, i64 %idx, i64 %len)\n" &
  "  call i32 @fflush(ptr null)\n" &
  "  call void @exit(i32 1)\n" &
  "  unreachable\n" &
  "}\n\n"

Public Static IR_BOUNDS_FREESTANDING_FN As Pointer = "define internal void @__vb_bounds_fail(i64 %idx, i64 %len) {\n" &
  "entry:\n" &
  "  call void @llvm.trap()\n" &
  "  unreachable\n" &
  "}\n\n"

Public Static IR_TEST_MAIN_PROLOGUE As Pointer = "define i32 @main() {\n" &
  "entry:\n" &
  "  %passed = alloca i32, align 4\n" &
  "  %failed = alloca i32, align 4\n" &
  "  store i32 0, ptr %passed, align 4\n" &
  "  store i32 0, ptr %failed, align 4\n"

Public Static IR_TEST_MAIN_EPILOGUE As Pointer = "  %tot_p = load i32, ptr %passed, align 4\n" &
  "  %tot_f = load i32, ptr %failed, align 4\n" &
  "  %tot = add i32 %tot_p, %tot_f\n" &
  "  call i32 (ptr, ...) @printf(ptr @__vb_test_sum_fmt, i32 %tot_p, i32 %tot, i32 %tot_f)\n" &
  "  call i32 @fflush(ptr null)\n" &
  "  %any_fail = icmp ne i32 %tot_f, 0\n" &
  "  %rc = zext i1 %any_fail to i32\n" &
  "  ret i32 %rc\n" &
  "}\n\n"

Public Static IR_INTERP_STR_CONSTS As Pointer = "@__vb_true_str = private unnamed_addr constant [5 x i8] c\"True\\00\", align 1\n" &
  "@__vb_false_str = private unnamed_addr constant [6 x i8] c\"False\\00\", align 1\n" &
  "@__vb_empty_str = private unnamed_addr constant [1 x i8] c\"\\00\", align 1\n\n"

Public Static IR_STR_EQ_RT As Pointer = "define internal i1 @__vb_str_eq(ptr %a, ptr %b) {\n" &
  "entry:\n" &
  "  %same = icmp eq ptr %a, %b\n" &
  "  br i1 %same, label %ret_true, label %check_null\n" &
  "check_null:\n" &
  "  %an = icmp eq ptr %a, null\n" &
  "  %bn = icmp eq ptr %b, null\n" &
  "  %either = or i1 %an, %bn\n" &
  "  br i1 %either, label %ret_false, label %do_cmp\n" &
  "do_cmp:\n" &
  "  %c = call i32 @strcmp(ptr %a, ptr %b)\n" &
  "  %eq = icmp eq i32 %c, 0\n" &
  "  ret i1 %eq\n" &
  "ret_true:\n" &
  "  ret i1 true\n" &
  "ret_false:\n" &
  "  ret i1 false\n" &
  "}\n\n"

Public Static IR_STR_CONCAT_RT As Pointer = "define internal ptr @__vb_str_concat(ptr %a, ptr %b) {\n" &
  "entry:\n" &
  "  %a_null = icmp eq ptr %a, null\n" &
  "  br i1 %a_null, label %a_zero, label %a_len\n" &
  "a_zero:\n" &
  "  br label %check_b\n" &
  "a_len:\n" &
  "  %la_val = call i64 @strlen(ptr %a)\n" &
  "  br label %check_b\n" &
  "check_b:\n" &
  "  %la = phi i64 [ 0, %a_zero ], [ %la_val, %a_len ]\n" &
  "  %b_null = icmp eq ptr %b, null\n" &
  "  br i1 %b_null, label %b_zero, label %b_len\n" &
  "b_zero:\n" &
  "  br label %alloc\n" &
  "b_len:\n" &
  "  %lb_val = call i64 @strlen(ptr %b)\n" &
  "  br label %alloc\n" &
  "alloc:\n" &
  "  %lb = phi i64 [ 0, %b_zero ], [ %lb_val, %b_len ]\n" &
  "  %sum = add i64 %la, %lb\n" &
  "  %tot = add i64 %sum, 1\n" &
  "  %buf = call ptr @calloc(i64 %tot, i64 1)\n" &
  "  %buf_null = icmp eq ptr %buf, null\n" &
  "  br i1 %buf_null, label %done, label %copy_a\n" &
  "copy_a:\n" &
  "  %has_a = icmp sgt i64 %la, 0\n" &
  "  br i1 %has_a, label %do_copy_a, label %copy_b\n" &
  "do_copy_a:\n" &
  "  call void @llvm.memcpy.p0.p0.i64(ptr %buf, ptr %a, i64 %la, i1 false)\n" &
  "  br label %copy_b\n" &
  "copy_b:\n" &
  "  %has_b = icmp sgt i64 %lb, 0\n" &
  "  br i1 %has_b, label %do_copy_b, label %done\n" &
  "do_copy_b:\n" &
  "  %dst_b = getelementptr inbounds i8, ptr %buf, i64 %la\n" &
  "  call void @llvm.memcpy.p0.p0.i64(ptr %dst_b, ptr %b, i64 %lb, i1 false)\n" &
  "  br label %done\n" &
  "done:\n" &
  "  ret ptr %buf\n" &
  "}\n\n"
