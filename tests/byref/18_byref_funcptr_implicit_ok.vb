' Test 18: implicit ByRef through SubPtr call sites (multi-arg + single-arg)
Sub AddTo(ByRef dst As Integer, delta As Integer)
  dst = dst + delta
End Sub

Sub SetOne(ByRef dst As Integer)
  dst = 1
End Sub

Public Function main() As Integer
  Dim acc As Integer = 10
  Dim sp As SubPtr(ByRef dst As Integer, delta As Integer) = AddressOf(AddTo)
  sp(acc, 5)
  Printf("acc=%d\n", acc)

  Dim one As Integer = 0
  Dim sp1 As SubPtr(ByRef dst As Integer) = AddressOf(SetOne)
  sp1(one)
  Printf("one=%d\n", one)
  Return 0
End Function