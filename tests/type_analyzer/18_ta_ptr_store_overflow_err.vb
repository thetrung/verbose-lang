' Raw pointer store: a byte of memory has no signed interpretation, so any
' bit pattern (-128..255) is valid — but a literal outside the byte range is
' still a hard error (no silent truncation into the low byte).
Public Function main() As Integer
  Dim p As Pointer = Malloc(8)
  p(0) = 300
  Return 0
End Function