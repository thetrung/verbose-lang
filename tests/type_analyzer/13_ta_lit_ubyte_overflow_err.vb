' Out-of-range unsigned literal must be a hard error (no silent truncation).
Public Function main() As Integer
  Dim u As UByte = 300
  Printf("%d\n", u)
  Return 0
End Function
