Public Function TaTypeOfExpr2(id As Integer) As TypeInfo
  Dim k As Integer = g_nodes(id).kind
  If k = NdVolatileStore Then
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_VOLATILE_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim targetTy As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(targetTy)
    If targetTy.kind = TyNothing Then
      Printf(MSG_TA_VOLATILE_TYPE)
      ta_errCount = ta_errCount + 1
    End If
    Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsAssignable(targetTy, valTy, g_nodes(id).right) Then
      Printf(MSG_TA_VOLATILE_STORE_MISMATCH)
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyNothing)
  End If
  If k = NdAddressOf Then
    Dim tgt As Integer = g_nodes(id).left
    If tgt >= 0 Then
      Dim tk As Integer = g_nodes(tgt).kind
      If tk = NdVar Then
        Dim vp = g_nodes(tgt).intVal, vl = g_nodes(tgt).lenVal As Integer
        Dim dummyTy As TypeInfo
        If TaLookupVar(vp, vl, ByRef dummyTy) Then
          Return TaMakePrim(TyPointer)
        End If
        Dim fIdx As Integer = TaFindFunc(vp, vl)
        If fIdx >= 0 Then
          If ta_funcs(fIdx).isAsync = 1 Then
            Printf(MSG_TA_FP_ASYNC)
            ta_errCount = ta_errCount + 1
            Return TaMakePrim(TyPointer)
          End If
          If ta_funcs(fIdx).isVariadic = 1 Then
            Return TaMakePrim(TyPointer)
          End If
          Dim sigIdx As Integer = TaRegisterFpSigFromFunc(fIdx)
          Dim fpRes As TypeInfo With ( kind = TyFuncPtr, typeIdx = sigIdx, arrLen = 0, namePos = 0, nameLen = 0, innerKind = TyNothing )
          Return fpRes
        End If
        If TaHasPrivateFuncOther(vp, vl) Then
          Printf("Semantic Type Error: Cannot access Private function '")
          TaPrintSlice(vp, vl)
          Printf("' from included module\n")
          ta_errCount = ta_errCount + 1
          Return TaMakePrim(TyPointer)
        End If
        Dim dummyEnumIdx = -1, dummyU = -1, dummyV = -1 As Integer
        If (TaFindEnum(vp, vl) >= 0) Or (TaFindUnqualEnumMem(vp, vl, ByRef dummyEnumIdx) > 0) Or (TaFindUnion(vp, vl) >= 0) Or (TaFindUnqualUnionVariant(vp, vl, ByRef dummyU, ByRef dummyV) > 0) Then
          Printf(MSG_TA_ADDRESSOF_TARGET)
          ta_errCount = ta_errCount + 1
          Return TaMakePrim(TyPointer)
        End If
        TaTypeOfExpr(tgt)
        Return TaMakePrim(TyPointer)
      End If
      If tk = NdFieldAccess Then
        Dim baseId As Integer = g_nodes(tgt).left
        If (baseId >= 0) And (g_nodes(baseId).kind = NdVar) Then
          If (TaFindEnum(g_nodes(baseId).intVal, g_nodes(baseId).lenVal) >= 0) Or (TaFindUnion(g_nodes(baseId).intVal, g_nodes(baseId).lenVal) >= 0) Then
            Printf(MSG_TA_ADDRESSOF_TARGET)
            ta_errCount = ta_errCount + 1
            Return TaMakePrim(TyPointer)
          End If
        End If
        TaTypeOfExpr(tgt)
        Return TaMakePrim(TyPointer)
      End If
      If TaIsLValue(tgt) Then
        TaTypeOfExpr(tgt)
        Return TaMakePrim(TyPointer)
      End If
    End If
    Printf(MSG_TA_ADDRESSOF_TARGET)
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyPointer)
  End If
  If k = NdPtrRead Then
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_PTR_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim valTy As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(valTy)
    If valTy.kind = TyNothing Then
      Printf(MSG_TA_PTR_TYPE)
      ta_errCount = ta_errCount + 1
    End If
    Return valTy
  End If
  If k = NdPtrWrite Then
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_PTR_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim targetTy As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(targetTy)
    If targetTy.kind = TyNothing Then
      Printf(MSG_TA_PTR_TYPE)
      ta_errCount = ta_errCount + 1
    End If
    Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsAssignable(targetTy, valTy, g_nodes(id).right) Then
      Printf(MSG_TA_PTR_WRITE_MISMATCH)
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyNothing)
  End If
  If k = NdPtrAdd Then
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_PTR_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim offTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsIntType(offTy) Then
      Printf(MSG_TA_PTR_OFFSET_INT)
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyPointer)
  End If
  If k = NdAtomic Then
    Dim aop As Integer = g_nodes(id).op
    If aop = 6 Then
      Return TaMakePrim(TyNothing)
    End If
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_ATOMIC_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim targetTy As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(targetTy)
    Dim tyOk As Boolean = (targetTy.arrLen = 0) And ((targetTy.kind = TyInt) Or (targetTy.kind = TyLong))
    If (aop = 0) Or (aop = 1) Then
      tyOk = tyOk Or ((targetTy.arrLen = 0) And (targetTy.kind = TyPointer))
    End If
    If Not tyOk Then
      Printf(MSG_TA_ATOMIC_TYPE)
      ta_errCount = ta_errCount + 1
    End If
    If g_nodes(id).right >= 0 Then
      Dim vTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
      If tyOk And (Not TaIsAssignable(targetTy, vTy, g_nodes(id).right)) Then
        Printf(MSG_TA_ATOMIC_VAL_MISMATCH)
        ta_errCount = ta_errCount + 1
      End If
    End If
    If g_nodes(id).third >= 0 Then
      Dim dTy As TypeInfo = TaTypeOfExpr(g_nodes(id).third)
      If tyOk And (Not TaIsAssignable(targetTy, dTy, g_nodes(id).third)) Then
        Printf(MSG_TA_ATOMIC_VAL_MISMATCH)
        ta_errCount = ta_errCount + 1
      End If
    End If
    If aop = 1 Then
      Return TaMakePrim(TyNothing)
    End If
    If aop = 5 Then
      Return TaMakePrim(TyBoolean)
    End If
    Return targetTy
  End If
  If k = NdAwait Then
    Dim t As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (t.arrLen <> 0) Or (t.kind <> TyTask) Then
      Printf(MSG_TA_AWAIT_NON_TASK)
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Dim unwrapped As TypeInfo With ( kind = t.innerKind, typeIdx = t.typeIdx, arrLen = 0, namePos = t.namePos, nameLen = t.nameLen, innerKind = 0 )
    Return unwrapped
  End If
  If k = NdArenaAlloc Then
    If g_nodes(id).op <> 1 Then
      Printf("Semantic Type Error: ArenaAlloc expects ByRef arena as argument 1\n")
      ta_errCount = ta_errCount + 1
    Else
      If Not TaIsLValue(g_nodes(id).left) Then
        Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
        ta_errCount = ta_errCount + 1
      Else
        Dim adt As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
        If (adt.arrLen <> 0) Or (adt.kind <> TyArena) Then
          Printf("Semantic Type Error: ArenaAlloc argument 1 must be an Arena variable\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
    End If
    Dim elemTy As TypeInfo = TaResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(elemTy)
    Dim cntTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsIntType(cntTy) Then
      Printf("Semantic Type Error: ArenaAlloc count must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim res As TypeInfo With ( kind = elemTy.kind, typeIdx = elemTy.typeIdx, arrLen = -1, namePos = elemTy.namePos, nameLen = elemTy.nameLen )
    Return res
  End If
  If k = NdCall Then
    Return TaTypeOfCall(id)
  End If

  Return TaMakePrim(TyInt)
End Function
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
