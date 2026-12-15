Public Function main() As Integer
  Dim n As Integer = 0
  Dim i As Integer = 0
  While i < 3
    For j = 0 To 2
      If j = 1 Then
        Continue
      End If
      n = n + 1
    End For
    i = i + 1
  End While
  Printf("n=%d\n", n)
  Return 0
End Function