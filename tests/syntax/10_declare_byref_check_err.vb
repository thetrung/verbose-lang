' Test 10 (expected error): Declare extern ByRef param needs an lvalue argument
Declare Sub external_inc(ByRef n As Integer)

Public Function main() As Integer
  external_inc(10)
  Return 0
End Function