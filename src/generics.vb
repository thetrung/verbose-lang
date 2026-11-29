' VerBose Self-Hosting Compiler (verbose) - Generics Monomorphization Pass
' Transforms parametric Structure, Function, Sub, and Operator templates (Of T, ...)
' into concrete zero-overhead monomorphized AST definitions prior to Type Analysis and LLVM IR Codegen.

Include "constants.vb"
Include "parser.vb"
Include "generics_core.vb"
Include "generics_resolve.vb"
Include "generics_instantiate.vb"
Include "generics_expr.vb"
Include "generics_stmt.vb"
Include "generics_entry.vb"
