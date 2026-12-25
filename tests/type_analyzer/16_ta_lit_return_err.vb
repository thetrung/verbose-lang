' Out-of-range literal in a Return must be a hard error.
Function MakeU() As UByte
  Return 300
End Function
Public Function main() As Integer
  Dim u As UByte = MakeU()
  Printf("%d\n", u)
  Return 0
End Function
