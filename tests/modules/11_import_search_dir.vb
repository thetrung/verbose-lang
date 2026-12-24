Import shared

Public Function main() As Integer
  BumpShared(15)
  Printf("importdir=%d\n", g_shared_counter)
  Return 0
End Function
