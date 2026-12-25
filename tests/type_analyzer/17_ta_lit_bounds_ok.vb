' Boundary values must still compile: every integer width accepts its
' extremes (and rejects nothing in range). Formats match C variadic
' semantics: %d signed int (Byte/UByte/Short/UShort/Integer promote),
' %u unsigned int (UInt), %lld 64-bit (Long/ULong).
Public Function main() As Integer
  Dim a As UByte = 255
  Dim b As UShort = 65535
  Dim c As UInt = 4294967295
  Dim d As Long = 9223372036854775807
  Dim e As Integer = 2147483647
  Dim f As ULong = 9223372036854775807
  Dim g As Byte = 127
  Dim h As Short = 32767
  Dim i As UByte = 0
  Printf("LITOK %d %d %u %lld %d %lld %d %d %d\n", a, b, c, d, e, f, g, h, i)
  Return 0
End Function
