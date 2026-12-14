Public Function main() As Integer
  Dim u As UByte = 200
  Dim i As Integer = Integer(u)
  Dim d As Double = Double(u)
  Dim t As UByte = UByte(300)
  Dim f As UByte = UByte(3.7)
  Dim ul As ULong = ULong(u)
  Printf("i=%d d=%.1f t=%d f=%d ul=%lu\n", i, d, t, f, ul)
  Return 0
End Function