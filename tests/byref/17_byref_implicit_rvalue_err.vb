' Test 17 (expected error): implicit ByRef binding requires an lvalue argument
Sub SetInt(ByRef x As Integer)
  x = 42
End Sub

Public Function main() As Integer
  SetInt(123)
  Return 0
End Function