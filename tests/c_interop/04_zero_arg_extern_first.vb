' Regression (2026-12-12): a zero-argument `Declare` as the FIRST definition
' in a compilation unit used to segfault the compiler — CgCollectStrings
' recursed into node.third, which NdFuncDef/NdExternDecl/NdOpDef repurpose
' as their func/op index in codegen pass 1c, so the walk cycled.
' (harness.vb's zero-arg getpid never tripped it because it is never first.)
'
' The extern is deliberately never called: the regression lives in the
' compiler's definition walk (pass 1c), not at runtime, and an uncalled
' Declare links on every hosted target — getuid is POSIX-only and cannot
' be resolved in a native Windows exe (the Release workflow compiles and
' runs this file on MSYS2 CLANG64, where the call used to fail the link).
Declare Function getuid() As Integer

Public Function main() As Integer
  Printf("ZEROARG_EXTERN_FIRST_OK\n")
  Return 0
End Function
