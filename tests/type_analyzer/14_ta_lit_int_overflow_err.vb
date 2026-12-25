' Out-of-range signed literal must be a hard error too (Integer = 3000000000
' used to wrap to -1294967296 silently).
Public Function main() As Integer
  Dim i As Integer = 3000000000
  Return i
End Function
