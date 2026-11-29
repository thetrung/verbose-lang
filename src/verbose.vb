' VerBose Self-Hosting Compiler (verbose) - Full CLI Driver & Built-in Test Runner
' Compiles VerBose-Lang programs (.vb) -> Semantic Type Check -> LLVM IR -> Native Binary -> Execution.
' Written in VerBose-Lang and capable of compiling itself (Stage 1 -> Stage 2 -> Stage 3 fixpoint).

Include "constants.vb"
Include "ast_common.vb"
Include "printer.vb"
Include "generics.vb"
Include "type_analyzer.vb"
Include "codegen.vb"
Include "verbose_cli.vb"
Include "verbose_main.vb"
