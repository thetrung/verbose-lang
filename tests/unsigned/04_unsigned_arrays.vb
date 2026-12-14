Public Function main() As Integer
  Dim arr(3) As UByte = (10, 20, 30)
  Dim s As UByte = 0
  For i = 0 To 2 Do
    s = s + arr(i)
  End For
  Dim z As UShort = arr(0)
  Printf("s=%d a0=%d len=%d z=%d\n", s, arr(0), Len(arr), z)
  Return 0
End Function