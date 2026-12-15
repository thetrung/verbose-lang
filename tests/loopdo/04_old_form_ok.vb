Public Function main() As Integer
  Dim s As Integer = 0
  For i = 1 To 3 Do
    s = s + i
  End For
  Dim c As Integer = 0
  While c < 2 Do
    c = c + 1
  End While
  Printf("s=%d c=%d\n", s, c)
  Return 0
End Function