' Internal-visibility test module (v0.19.0).
' Internal marks cross-file-shared intent; mechanically Public today.
' Private stays file-local.

Internal Function InternalDouble(x As Integer) As Integer
  Return x * 2
End Function

Internal Static g_internalSeed As Integer = 21

Private Function PrivateHelper(x As Integer) As Integer
  Return x * 3
End Function

Public Function PublicViaInternal(x As Integer) As Integer
  Return InternalDouble(x) + PrivateHelper(0)
End Function