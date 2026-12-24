Include "lib_internal.vb"

Public Function main() As Integer
  Dim a As Integer = InternalDouble(5)
  Dim b As Integer = g_internalSeed
  Dim c As Integer = PublicViaInternal(1)
  Printf("internal=%d seed=%d via=%d\n", a, b, c)
  Return 0
End Function