Public Function main() As Integer
  Dim total As Integer = 0
  For i = 0 To 2
    Dim i As Integer = 5
    total = total + i
  End For
  Printf("%d\n", total)
  Return 0
End Function