' Regression: hosted string-concat with NO strlen Declare must emit exactly
' one `declare i64 @strlen`. The module preamble (codegen_entry.vb) and the
' concat runtime (CgEmitStrConcatRuntime) used to both emit it, and clang
' rejects the duplicate ("invalid redefinition of function 'strlen'"). Fixed
' via the cg_emittedStrLen dedup flag. This suite deliberately avoids
' harness.vb, which declares strlen and would mask the bug.

Test "string concat without a strlen Declare compiles and concatenates"
  Dim a As String = "foo"
  Dim b As String = "bar"
  Dim c As String = a + b
  Assert c(0) = 102
  Assert c(1) = 111
  Assert c(2) = 111
  Assert c(3) = 98
  Assert c(4) = 97
  Assert c(5) = 114
  Assert c(6) = 0
End Test