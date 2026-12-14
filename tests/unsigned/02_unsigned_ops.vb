Public Function main() As Integer
  Dim a As UByte = 200
  Dim q As UByte = a / 7
  Dim m As UByte = a Mod 7
  Dim wrap As UByte = a + 56
  Dim gt As Boolean = (a > 100)
  Dim lt As Boolean = (a < 100)
  Dim u As ULong = 10000000000
  Dim q2 As ULong = u / 3
  Printf("q=%d m=%d wrap=%d gt=%d lt=%d\n", q, m, wrap, gt, lt)
  Printf("u=%lu q2=%lu\n", u, q2)
  Return 0
End Function