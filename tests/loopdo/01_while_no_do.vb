Public Function main() As Integer
  Dim i As Integer = 0
  Dim s As Integer = 0
  While i < 5
    s = s + i
    i = i + 1
  End While
  Printf("s=%d i=%d\n", s, i)
  Return 0
End Function