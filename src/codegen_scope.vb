Public Function CgEmitOpCall2(opIdx As Integer, v1 As Integer, t1 As TypeInfo, v2 As Integer, t2 As TypeInfo, ByRef outTy As TypeInfo) As Integer
  Dim oi As CgOpInfo = cg_ops(opIdx)
  Dim p0 As CgParamInfo = cg_params(oi.paramStart)
  Dim p1 As CgParamInfo = cg_params(oi.paramStart + 1)
  Dim a0Reg = v1, a1Reg = v2, a0IsPtr = 0, a1IsPtr = 0 As Integer
  If (p0.ty.arrLen <> 0) Or (p0.ty.kind = TyStruct) Or (p0.ty.kind = TyUnion) Or (p0.ty.kind = TyArena) Then
    a0IsPtr = 1
  Else
    a0Reg = CgCoerceScalar(v1, t1, p0.ty)
  End If
  If (p1.ty.arrLen <> 0) Or (p1.ty.kind = TyStruct) Or (p1.ty.kind = TyUnion) Or (p1.ty.kind = TyArena) Then
    a1IsPtr = 1
  Else
    a1Reg = CgCoerceScalar(v2, t2, p1.ty)
  End If
  Dim resReg As Integer = CgNextReg()
  fprintf(cg_out, "  %%r%d = call ", resReg)
  CgEmitLlvmType(oi.retTy)
  fprintf(cg_out, " @")
  CgEmitOpSymName(opIdx)
  fprintf(cg_out, "(")
  If a0IsPtr = 1 Then
    fprintf(cg_out, "ptr %%r%d, ", a0Reg)
  Else
    CgEmitLlvmType(p0.ty)
    fprintf(cg_out, " %%r%d, ", a0Reg)
  End If
  If a1IsPtr = 1 Then
    fprintf(cg_out, "ptr %%r%d)\n", a1Reg)
  Else
    CgEmitLlvmType(p1.ty)
    fprintf(cg_out, " %%r%d)\n", a1Reg)
  End If
  outTy = oi.retTy
  If CgIsAggregate(oi.retTy) Then
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAlloca(tmp, oi.retTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(oi.retTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d, align 8\n", resReg, tmp)
    Return tmp
  End If
  Return resReg
End Function
Public Sub CgResetScopes()
  cg_scopeDepth = 1
  cg_scopeIdStack(0) = 0
  cg_scopeDeferBase(0) = 0
  cg_nextScopeId = 1
End Sub
Public Sub CgCompactLocals(baseIdx As Integer)
  ' v0.19.0: function-level Dim scoping. At a block end, keep only the
  ' Dim/Static declarations registered inside the block (their allocas are
  ' hoisted to the entry block, so the IR stays valid) and drop block-local
  ' symbols (For loop variables, Match payload bindings). Mirrors the TA's
  ' TaCompactLocals so both symbol tables stay in sync.
  Dim w As Integer = baseIdx
  For i = baseIdx To cg_localCount - 1 Do
    If cg_locals(i).isDim = 1 Then
      cg_locals(w) = cg_locals(i)
      w = w + 1
    End If
  End For
  cg_localCount = w
End Sub
Public Sub CgPushScope()
  If cg_inDeferEmit > 0 Then
    Return
  End If
  Dim nid As Integer = cg_nextScopeId
  cg_nextScopeId = nid + 1
  If cg_scopeDepth < 64 Then
    cg_scopeIdStack(cg_scopeDepth) = nid
    cg_scopeDeferBase(cg_scopeDepth) = cg_deferCount
    cg_scopeDepth = cg_scopeDepth + 1
  End If
End Sub
Public Sub CgPopScope()
  If cg_inDeferEmit > 0 Then
    Return
  End If
  If cg_scopeDepth > 1 Then
    cg_scopeDepth = cg_scopeDepth - 1
  End If
End Sub
Public Sub CgCollectLabelScopes(startIdx, cnt As Integer)
  For i = 0 To cnt - 1 Do
    Dim sid As Integer = g_kids(startIdx + i)
    Dim sk As Integer = g_nodes(sid).kind
    If sk = NdLabel Then
      If cg_lblScopeCount < 128 Then
        cg_lblScopes(cg_lblScopeCount) = CgLabelScope With (
          namePos = g_nodes(sid).intVal,
          nameLen = g_nodes(sid).lenVal,
          scopeId = cg_scopeIdStack(cg_scopeDepth - 1)
        )
        cg_lblScopeCount = cg_lblScopeCount + 1
      End If
    End If
    If sk = NdIf Then
      CgPushScope()
      CgCollectLabelScopes(g_nodes(sid).firstChild, g_nodes(sid).childCount)
      CgPopScope()
      CgPushScope()
      CgCollectLabelScopes(g_nodes(sid).extraStart, g_nodes(sid).extraCount)
      CgPopScope()
    End If
    If (sk = NdWhile) Or (sk = NdFor) Or (sk = NdWith) Then
      CgPushScope()
      CgCollectLabelScopes(g_nodes(sid).firstChild, g_nodes(sid).childCount)
      CgPopScope()
    End If
    If sk = NdMatch Then
      Dim bi As Integer = 0
      Dim hasWild As Boolean = False
      While (bi < g_nodes(sid).childCount) And (Not hasWild) Do
        Dim arm As Integer = g_kids(g_nodes(sid).firstChild + bi)
        If (g_nodes(arm).op = 1) And (g_nodes(arm).left < 0) Then
          hasWild = True
        End If
        CgPushScope()
        CgCollectLabelScopes(g_nodes(arm).firstChild, g_nodes(arm).childCount)
        CgPopScope()
        bi = bi + 1
      End While
    End If
  End For
End Sub
Public Function CgFindLabelScope(pos, slen As Integer) As Integer
  For i = 0 To cg_lblScopeCount - 1 Do
    If SlicesEqual(cg_lblScopes(i).namePos, cg_lblScopes(i).nameLen, pos, slen) Then
      Return cg_lblScopes(i).scopeId
    End If
  End For
  Return -1
End Function
Public Sub CgEmitDefersRange(topIdx, targetCount As Integer)
  If topIdx < targetCount Then
    Return
  End If
  Dim origDeferCount As Integer = cg_deferCount
  Dim savedLocalCount As Integer = cg_localCount
  Dim savedWithDepth As Integer = cg_withDepth
  Dim savedLoopDepth As Integer = cg_loopDepth
  Dim savedBlockEnded As Integer = cg_blockEnded
  Dim savedOuterTop As Integer = cg_deferOuterTop
  Dim savedInnerBase As Integer = cg_deferInnerBase
  Dim savedWPtrs(16), savedWVols(16) As Integer
  Dim savedWTys(16) As TypeInfo
  For wi = 0 To savedWithDepth - 1 Do
    savedWPtrs(wi) = cg_withPtrs(wi)
    savedWVols(wi) = cg_withVols(wi)
    savedWTys(wi) = cg_withTys(wi)
  End For
  cg_inDeferEmit = cg_inDeferEmit + 1
  Dim di As Integer = topIdx
  While di >= targetCount Do
    Dim ent As CgDeferEntry = cg_defers(di)
    Dim saveSp As Integer = cg_savedLocalSp
    Dim saveCnt As Integer = savedLocalCount - ent.localCount
    If saveCnt < 0 Then
      saveCnt = 0
    End If
    For li = 0 To saveCnt - 1 Do
      If cg_savedLocalSp < 1024 Then
        cg_savedLocals(cg_savedLocalSp) = cg_locals(ent.localCount + li)
        cg_savedLocalSp = cg_savedLocalSp + 1
      End If
    End For
    cg_localCount = ent.localCount
    cg_withDepth = ent.withDepth
    For wi = 0 To ent.withDepth - 1 Do
      cg_withPtrs(wi) = savedWPtrs(wi)
      cg_withVols(wi) = savedWVols(wi)
      cg_withTys(wi) = savedWTys(wi)
    End For
    cg_blockEnded = 0
    Dim innerBase As Integer = cg_deferCount
    cg_deferInnerBase = innerBase
    If targetCount = 0 Then
      cg_deferOuterTop = di - 1
    End If
    Dim dNode As Integer = ent.nodeId
    For si = 0 To g_nodes(dNode).childCount - 1 Do
      CgEmitStmt(g_kids(g_nodes(dNode).firstChild + si))
    End For
    If (cg_deferCount > innerBase) And (cg_blockEnded = 0) Then
      CgEmitDefersRange(cg_deferCount - 1, innerBase)
    End If
    cg_deferCount = innerBase
    For li = 0 To saveCnt - 1 Do
      If (saveSp + li) < 1024 Then
        cg_locals(ent.localCount + li) = cg_savedLocals(saveSp + li)
      End If
    End For
    cg_savedLocalSp = saveSp
    di = di - 1
  End While
  cg_inDeferEmit = cg_inDeferEmit - 1
  cg_deferOuterTop = savedOuterTop
  cg_deferInnerBase = savedInnerBase
  cg_deferCount = origDeferCount
  cg_localCount = savedLocalCount
  cg_withDepth = savedWithDepth
  For wi = 0 To savedWithDepth - 1 Do
    cg_withPtrs(wi) = savedWPtrs(wi)
    cg_withVols(wi) = savedWVols(wi)
    cg_withTys(wi) = savedWTys(wi)
  End For
  cg_loopDepth = savedLoopDepth
  cg_blockEnded = savedBlockEnded
End Sub
Public Sub CgEmitDefersDownTo(targetCount As Integer)
  If cg_deferCount > targetCount Then
    CgEmitDefersRange(cg_deferCount - 1, targetCount)
  End If
End Sub
