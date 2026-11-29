Public Sub TaResetScopes()
  ta_curScopeId = 0
  ta_nextScopeId = 1
  ta_curDeferTotal = 0
  ta_scopeParent(0) = -1
  ta_scopeDeferCnt(0) = 0
End Sub
Public Function TaPushScope() As Integer
  Dim prev As Integer = ta_curScopeId
  If ta_deferDepth > 0 Then
    Return prev
  End If
  Dim nid As Integer = ta_nextScopeId
  If nid < 4096 Then
    ta_nextScopeId = nid + 1
    ta_scopeParent(nid) = prev
    ta_scopeDeferCnt(nid) = 0
    ta_curScopeId = nid
  End If
  Return prev
End Function
Public Function TaFindLabel(pos, slen As Integer) As Integer
  For i = 0 To ta_labelCount - 1 Do
    If SlicesEqual(ta_labels(i).namePos, ta_labels(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Sub TaCollectLabels(startIdx, cnt As Integer)
  For i = 0 To cnt - 1 Do
    Dim sid As Integer = g_kids(startIdx + i)
    Dim sk As Integer = g_nodes(sid).kind
    If sk = NdDefer Then
      ta_scopeDeferCnt(ta_curScopeId) = ta_scopeDeferCnt(ta_curScopeId) + 1
      ta_curDeferTotal = ta_curDeferTotal + 1
    End If
    If sk = NdLabel Then
      If TaFindLabel(g_nodes(sid).intVal, g_nodes(sid).lenVal) >= 0 Then
        Printf(MSG_TA_DUP_LABEL)
        TaPrintSlice(g_nodes(sid).intVal, g_nodes(sid).lenVal)
        Printf("'\n")
        ta_errCount = ta_errCount + 1
      Else
        If ta_labelCount < 128 Then
          ta_labels(ta_labelCount) = TaLabelInfo With (
            namePos = g_nodes(sid).intVal,
            nameLen = g_nodes(sid).lenVal,
            scopeId = ta_curScopeId,
            deferCnt = ta_scopeDeferCnt(ta_curScopeId),
            totalDefers = ta_curDeferTotal
          )
          ta_labelCount = ta_labelCount + 1
        End If
      End If
    End If
    If sk = NdIf Then
      Dim savedTot1 As Integer = ta_curDeferTotal
      Dim p1 As Integer = TaPushScope()
      TaCollectLabels(g_nodes(sid).firstChild, g_nodes(sid).childCount)
      ta_curScopeId = p1
      ta_curDeferTotal = savedTot1
      Dim savedTot2 As Integer = ta_curDeferTotal
      Dim p2 As Integer = TaPushScope()
      TaCollectLabels(g_nodes(sid).extraStart, g_nodes(sid).extraCount)
      ta_curScopeId = p2
      ta_curDeferTotal = savedTot2
    End If
    If (sk = NdWhile) Or (sk = NdFor) Or (sk = NdWith) Then
      Dim savedTot As Integer = ta_curDeferTotal
      Dim p1 As Integer = TaPushScope()
      TaCollectLabels(g_nodes(sid).firstChild, g_nodes(sid).childCount)
      ta_curScopeId = p1
      ta_curDeferTotal = savedTot
    End If
    If sk = NdMatch Then
      For bi = 0 To g_nodes(sid).childCount - 1 Do
        Dim arm As Integer = g_kids(g_nodes(sid).firstChild + bi)
        Dim savedTot As Integer = ta_curDeferTotal
        Dim p1 As Integer = TaPushScope()
        TaCollectLabels(g_nodes(arm).firstChild, g_nodes(arm).childCount)
        ta_curScopeId = p1
        ta_curDeferTotal = savedTot
      End For
    End If
  End For
End Sub
