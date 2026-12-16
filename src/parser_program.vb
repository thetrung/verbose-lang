Public Function ParseProgram() As Integer
  p_pos = 0
  p_errors = 0
  p_withDepth = 0
  p_blockIfDepth = 0
  Dim defBuf(2048) As Integer
  Dim defCount As Integer = 0
  PSkipNewlines()
  While PPeekKind() <> TkEof Do
    PParseDefInto(defBuf, ByRef defCount)
    PSkipNewlines()
  End While
  Dim progId As Integer = NewNode(NdProgram)
  g_nodes(progId).op = p_errors
  g_nodes(progId).firstChild = g_kidCount
  g_nodes(progId).childCount = defCount
  For i = 0 To defCount - 1 Do
    PushKid(defBuf(i))
  End For
  Return progId
End Function
