' Regression (2026-12-12): a zero-argument `Declare` as the FIRST definition
' in a compilation unit used to segfault the compiler — CgCollectStrings
' recursed into node.third, which NdFuncDef/NdExternDecl/NdOpDef repurpose
' as their func/op index in codegen pass 1c, so the walk cycled.
' (harness.vb's zero-arg getpid never tripped it because it is never first.)
Declare Function getuid() As Integer

Public Function main() As Integer
  If getuid() >= 0 Then
    Printf("ZEROARG_EXTERN_FIRST_OK\n")
    Return 0
  End If
  Return 1
End Function
