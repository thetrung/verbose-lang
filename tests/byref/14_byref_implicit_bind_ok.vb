' Test 14: implicit ByRef binding at the call site (no ByRef keyword needed)
Sub SetInt(ByRef x As Integer)
  x = 42
End Sub

Structure Pair
  Dim a As Integer
  Dim b As Integer
End Structure

Sub BumpPair(ByRef p As Pair)
  p.a = p.a + 1
  p.b = p.b + 1
End Sub

Public Function main() As Integer
  Dim a As Integer = 1
  SetInt(a)
  Printf("a=%d\n", a)
  Dim p As Pair(1, 2)
  BumpPair(p)
  Printf("p=%d,%d\n", p.a, p.b)
  Return 0
End Function