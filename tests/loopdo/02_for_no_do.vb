Public Function main() As Integer
  Dim s As Integer = 0
  For i = 1 To 4
    s = s + i
  End For
  Printf("s=%d\n", s)
  Return 0
End Function