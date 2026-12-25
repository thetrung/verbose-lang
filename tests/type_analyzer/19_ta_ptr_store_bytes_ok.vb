' Pointer stores accept the full byte range: 243/255/-1 are valid bit
' patterns (UTF-8 sequences, binary buffers), not signed-Byte overflows.
Public Function main() As Integer
  Dim p As Pointer = Malloc(8)
  p(0) = 243
  p(1) = 255
  p(2) = -1
  Dim a As Integer = Long(p(0)) And 255
  Dim b As Integer = Long(p(1)) And 255
  Dim c As Integer = Long(p(2)) And 255
  Printf("PTROK %d %d %d\n", a, b, c)
  Return 0
End Function