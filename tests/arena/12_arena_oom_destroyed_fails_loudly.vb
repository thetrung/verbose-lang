Public Function main() As Integer
  Dim a As Arena = ArenaCreate(64)
  ArenaDestroy(ByRef a)
  Dim p As Pointer = ArenaAllocBytes(ByRef a, 16)
  Printf("unreachable p=%d\n", IsNull(p))
  Return 0
End Function
