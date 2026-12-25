' Out-of-range literal in a call argument must be a hard error.
Sub SetU(x As UByte)
  Printf("%d\n", x)
End Sub
Public Function main() As Integer
  SetU(300)
  Return 0
End Function
