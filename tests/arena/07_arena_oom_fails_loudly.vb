Public Function main() As Integer
  Dim a As Arena = ArenaCreate(32)
  Dim p1 As Pointer = ArenaAllocBytes(ByRef a, 16)
  ' 16 + 24 > 32: arena OOM must fail loudly (abort), never return null silently
  Dim p2 As Pointer = ArenaAllocBytes(ByRef a, 24)
  Printf("unreachable n1=%d n2=%d\n", IsNull(p1), IsNull(p2))
  Return 0
End Function
