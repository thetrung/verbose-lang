Public Sub CgEmitStmt(id As Integer)
  Dim k As Integer = g_nodes(id).kind

  If k = NdDescription Then
    Return
  End If
  If cg_blockEnded = 1 Then
    If k = NdLabel Then
      fprintf(cg_out, "ulbl_")
      CgEmitSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
      fprintf(cg_out, ":\n")
      cg_blockEnded = 0
    End If
    Return
  End If
  If k = NdLabel Then
    fprintf(cg_out, "  br label %%ulbl_")
    CgEmitSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    fprintf(cg_out, "\nulbl_")
    CgEmitSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    fprintf(cg_out, ":\n")
    Return
  End If
  If k = NdGoTo Then
    Dim targetScope As Integer = CgFindLabelScope(g_nodes(id).intVal, g_nodes(id).lenVal)
    If targetScope >= 0 Then
      Dim sd As Integer = cg_scopeDepth - 1
      While sd >= 0 Do
        If cg_scopeIdStack(sd) = targetScope Then
          If (sd + 1) < cg_scopeDepth Then
            CgEmitDefersDownTo(cg_scopeDeferBase(sd + 1))
          End If
          Break
        End If
        sd = sd - 1
      End While
    End If
    fprintf(cg_out, "  br label %%ulbl_")
    CgEmitSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    fprintf(cg_out, "\n")
    cg_blockEnded = 1
    Return
  End If
  If k = NdBreak Then
    If cg_loopDepth > 0 Then
      Dim bLbl As Integer = cg_loopBreakLbls(cg_loopDepth - 1)
      Dim bBase As Integer = cg_loopDeferBases(cg_loopDepth - 1)
      CgEmitDefersDownTo(bBase)
      fprintf(cg_out, "  br label %%L%d\n", bLbl)
      cg_blockEnded = 1
    End If
    Return
  End If
  If k = NdContinue Then
    If cg_loopDepth > 0 Then
      Dim cLbl As Integer = cg_loopContLbls(cg_loopDepth - 1)
      Dim cBase As Integer = cg_loopDeferBases(cg_loopDepth - 1)
      CgEmitDefersDownTo(cBase)
      fprintf(cg_out, "  br label %%L%d\n", cLbl)
      cg_blockEnded = 1
    End If
    Return
  End If
  If k = NdDefer Then
    If cg_deferCount < 256 Then
      cg_defers(cg_deferCount) = CgDeferEntry With (
        nodeId = id,
        localCount = cg_localCount,
        withDepth = cg_withDepth
      )
      cg_deferCount = cg_deferCount + 1
    End If
    Return
  End If
  If k = NdStaticDim Then
    Dim sid As Integer = g_nodes(id).op
    Dim ty As TypeInfo = cg_staticLocals(sid).ty
    Dim isInd As Integer = 0
    If ty.arrLen < 0 Then
      isInd = 1
    End If
    cg_locals(cg_localCount) = CgLocalSym With (
      namePos = g_nodes(id).intVal,
      nameLen = g_nodes(id).lenVal,
      slotReg = 0,
      isIndirect = isInd,
      staticPlusOne = sid + 1,
      isVolatile = cg_staticLocals(sid).isVolatile,
      ty = ty,
      isDim = 1
    )
    cg_localCount = cg_localCount + 1
    Return
  End If
  If k = NdDim Then
    Dim ty As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, g_nodes(id).tyArrLen, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim slot As Integer = CgNextReg()
    Dim isInd As Integer = 0
    If ty.arrLen < 0 Then
      isInd = 1
    End If
    Dim isVol As Integer = 0
    If g_nodes(id).flags = 1 Then
      isVol = 1
    End If
    CgEmitHoistedAlloca(slot, ty, 8)

    cg_locals(cg_localCount) = CgLocalSym With (
      namePos = g_nodes(id).intVal,
      nameLen = g_nodes(id).lenVal,
      slotReg = slot,
      isIndirect = isInd,
      isVolatile = isVol,
      ty = ty,
      isDim = 1
    )
    cg_localCount = cg_localCount + 1

    Dim initId As Integer = g_nodes(id).left
    If initId < 0 Then
      Dim align As Integer = CgTypeAlign(ty)
      If isVol = 1 Then
        fprintf(cg_out, "  store volatile ")
      Else
        fprintf(cg_out, "  store ")
      End If
      CgEmitLlvmType(ty)
      fprintf(cg_out, " ")
      CgEmitZeroVal(ty)
      fprintf(cg_out, ", ptr %%r%d, align %d\n", slot, align)
      Return
    End If

    If (ty.arrLen > 0) And (g_nodes(initId).kind = NdArrayLit) Then
      fprintf(cg_out, "  store ")
      CgEmitLlvmType(ty)
      fprintf(cg_out, " zeroinitializer, ptr %%r%d, align 8\n", slot)
      Dim elemTy As TypeInfo = CgElemType(ty)
      Dim st As Integer = g_nodes(initId).firstChild
      Dim cnt As Integer = g_nodes(initId).childCount
      Dim i As Integer = 0
      While i < cnt Do
        Dim vTy As TypeInfo
        Dim vReg As Integer = CgEmitExpr(g_kids(st + i), ByRef vTy)
        Dim ePtr As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr inbounds ", ePtr)
        CgEmitLlvmType(ty)
        fprintf(cg_out, ", ptr %%r%d, i64 0, i64 %d\n", slot, i)
        CgEmitStoreTypedEx(ePtr, elemTy, vReg, vTy, isVol)
        i = i + 1
      End While
      Return
    End If

    Dim vTy As TypeInfo
    cg_curArenaVarPos = g_nodes(id).intVal
    cg_curArenaVarLen = g_nodes(id).lenVal
    Dim vReg As Integer = CgEmitExpr(initId, ByRef vTy)
    cg_curArenaVarPos = 0
    cg_curArenaVarLen = 0
    CgEmitStoreTypedEx(slot, ty, vReg, vTy, isVol)
    Return
  End If
  If k = NdAssign Then
    Dim tmpVar As Integer = NewNode(NdVar)
    g_nodes(tmpVar).intVal = g_nodes(id).intVal
    g_nodes(tmpVar).lenVal = g_nodes(id).lenVal
    Dim dstTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim dstPtr As Integer = CgEmitLValuePtr(tmpVar, ByRef dstTy, ByRef isInd, ByRef isVol)
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef vTy)
    CgEmitStoreTypedEx(dstPtr, dstTy, vReg, vTy, isVol)
    Return
  End If
  If k = NdFieldAssign Then
    Dim tmpFa As Integer = NewNode(NdFieldAccess)
    g_nodes(tmpFa).left = g_nodes(id).left
    g_nodes(tmpFa).intVal = g_nodes(id).intVal
    g_nodes(tmpFa).lenVal = g_nodes(id).lenVal
    If g_nodes(g_nodes(id).right).kind = NdVar Then
      CgArenaMarkTransferred(g_nodes(g_nodes(id).right).intVal, g_nodes(g_nodes(id).right).lenVal)
    End If
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    Dim dstTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim dstPtr As Integer = CgEmitLValuePtr(tmpFa, ByRef dstTy, ByRef isInd, ByRef isVol)
    CgEmitStoreTypedEx(dstPtr, dstTy, vReg, vTy, isVol)
    Return
  End If
  If k = NdIndexAssign Then
    Dim tmpIa As Integer = NewNode(NdIndexAccess)
    g_nodes(tmpIa).left = g_nodes(id).left
    g_nodes(tmpIa).right = g_nodes(id).right
    If g_nodes(g_nodes(id).third).kind = NdVar Then
      CgArenaMarkTransferred(g_nodes(g_nodes(id).third).intVal, g_nodes(g_nodes(id).third).lenVal)
    End If
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).third, ByRef vTy)
    Dim dstTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim dstPtr As Integer = CgEmitLValuePtr(tmpIa, ByRef dstTy, ByRef isInd, ByRef isVol)
    CgEmitStoreTypedEx(dstPtr, dstTy, vReg, vTy, isVol)
    Return
  End If
  If k = NdExprStmt Then
    Dim dummyTy As TypeInfo
    CgEmitExpr(g_nodes(id).left, ByRef dummyTy)
    Return
  End If
  If k = NdReturn Then
    If g_nodes(id).left < 0 Then
      CgEmitDefersDownTo(0)
      fprintf(cg_out, "  ret void\n")
      cg_blockEnded = 1
      Return
    End If
    If g_nodes(g_nodes(id).left).kind = NdVar Then
      CgArenaMarkTransferred(g_nodes(g_nodes(id).left).intVal, g_nodes(g_nodes(id).left).lenVal)
    End If
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef vTy)
    If CgIsAggregate(cg_curRetTy) Then
      Dim rAl As Integer = CgTypeAlign(cg_curRetTy)
      Dim loaded As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load ", loaded)
      CgEmitLlvmType(cg_curRetTy)
      fprintf(cg_out, ", ptr %%r%d, align %d\n", vReg, rAl)
      CgEmitDefersDownTo(0)
      fprintf(cg_out, "  ret ")
      CgEmitLlvmType(cg_curRetTy)
      fprintf(cg_out, " %%r%d\n", loaded)
    Else
      Dim coerced As Integer = CgCoerceScalar(vReg, vTy, cg_curRetTy)
      CgEmitDefersDownTo(0)
      fprintf(cg_out, "  ret ")
      CgEmitLlvmType(cg_curRetTy)
      fprintf(cg_out, " %%r%d\n", coerced)
    End If
    cg_blockEnded = 1
    Return
  End If
  If k = NdAssert Then
    Dim cTy As TypeInfo
    Dim cReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef cTy)
    Dim cBit As Integer = cReg
    If cTy.kind <> TyBoolean Then
      cBit = CgNextReg()
      fprintf(cg_out, "  %%r%d = icmp ne ", cBit)
      CgEmitLlvmType(cTy)
      fprintf(cg_out, " %%r%d, 0\n", cReg)
    End If
    Dim lOk As Integer = CgNextLbl()
    Dim lFail As Integer = CgNextLbl()
    fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", cBit, lOk, lFail)
    fprintf(cg_out, "L%d:\n", lFail)
    Dim msgNode As Integer = g_nodes(id).right
    If msgNode >= 0 Then
      Dim mTy As TypeInfo
      Dim mReg As Integer = CgEmitExpr(msgNode, ByRef mTy)
      fprintf(cg_out, "  call void @__vb_assert_fail(i32 %d, ptr %%r%d)\n", g_nodes(id).intVal, mReg)
    Else
      fprintf(cg_out, "  call void @__vb_assert_fail(i32 %d, ptr null)\n", g_nodes(id).intVal)
    End If
    If cg_inTestFn = 1 Then
      If cg_inDeferEmit = 0 Then
        CgEmitDefersDownTo(0)
      Else
        If cg_deferCount > cg_deferInnerBase Then
          CgEmitDefersRange(cg_deferCount - 1, cg_deferInnerBase)
        End If
        If cg_deferOuterTop >= 0 Then
          CgEmitDefersRange(cg_deferOuterTop, 0)
        End If
      End If
      fprintf(cg_out, "  ret void\n")
    Else
      fprintf(cg_out, "  br label %%L%d\n", lOk)
    End If
    fprintf(cg_out, "L%d:\n", lOk)
    Return
  End If
  If k = NdIf Then
    Dim cTy As TypeInfo
    Dim cReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef cTy)
    Dim cBit As Integer = cReg
    If cTy.kind <> TyBoolean Then
      cBit = CgNextReg()
      fprintf(cg_out, "  %%r%d = icmp ne ", cBit)
      CgEmitLlvmType(cTy)
      fprintf(cg_out, " %%r%d, 0\n", cReg)
    End If
    Dim lThen As Integer = CgNextLbl()
    Dim lElse As Integer = CgNextLbl()
    Dim lCont As Integer = CgNextLbl()

    fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", cBit, lThen, lElse)
    fprintf(cg_out, "L%d:\n", lThen)
    cg_blockEnded = 0
    Dim saved1 As Integer = cg_localCount
    Dim savedD1 As Integer = cg_deferCount
    CgPushScope()
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      CgEmitStmt(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    Dim thenEnded As Boolean = (cg_blockEnded = 1)
    If Not thenEnded Then
      CgEmitDefersDownTo(savedD1)
      fprintf(cg_out, "  br label %%L%d\n", lCont)
    End If
    CgPopScope()
    cg_deferCount = savedD1
    CgCompactLocals(saved1)

    fprintf(cg_out, "L%d:\n", lElse)
    cg_blockEnded = 0
    Dim saved2 As Integer = cg_localCount
    Dim savedD2 As Integer = cg_deferCount
    CgPushScope()
    For j = 0 To g_nodes(id).extraCount - 1 Do
      CgEmitStmt(g_kids(g_nodes(id).extraStart + j))
    End For
    Dim elseEnded As Boolean = (cg_blockEnded = 1)
    If Not elseEnded Then
      CgEmitDefersDownTo(savedD2)
      fprintf(cg_out, "  br label %%L%d\n", lCont)
    End If
    CgPopScope()
    cg_deferCount = savedD2
    CgCompactLocals(saved2)

    If thenEnded And elseEnded Then
      cg_blockEnded = 1
    Else
      fprintf(cg_out, "L%d:\n", lCont)
      cg_blockEnded = 0
    End If
    Return
  End If
  If k = NdWhile Then
    Dim lCond As Integer = CgNextLbl()
    Dim lBody As Integer = CgNextLbl()
    Dim lEnd As Integer = CgNextLbl()
    fprintf(cg_out, "  br label %%L%d\n", lCond)
    fprintf(cg_out, "L%d:\n", lCond)
    cg_blockEnded = 0
    Dim cTy As TypeInfo
    Dim cReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef cTy)
    Dim cBit As Integer = cReg
    If cTy.kind <> TyBoolean Then
      cBit = CgNextReg()
      fprintf(cg_out, "  %%r%d = icmp ne ", cBit)
      CgEmitLlvmType(cTy)
      fprintf(cg_out, " %%r%d, 0\n", cReg)
    End If
    fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", cBit, lBody, lEnd)
    fprintf(cg_out, "L%d:\n", lBody)
    cg_blockEnded = 0
    Dim saved As Integer = cg_localCount
    Dim savedD As Integer = cg_deferCount
    CgPushScope()
    cg_loopBreakLbls(cg_loopDepth) = lEnd
    cg_loopContLbls(cg_loopDepth) = lCond
    cg_loopDeferBases(cg_loopDepth) = savedD
    cg_loopDepth = cg_loopDepth + 1
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      CgEmitStmt(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    If cg_blockEnded = 0 Then
      CgEmitDefersDownTo(savedD)
      fprintf(cg_out, "  br label %%L%d\n", lCond)
    End If
    cg_loopDepth = cg_loopDepth - 1
    CgPopScope()
    cg_deferCount = savedD
    CgCompactLocals(saved)
    fprintf(cg_out, "L%d:\n", lEnd)
    cg_blockEnded = 0
    Return
  End If
  If k = NdFor Then
    Dim lCond As Integer = CgNextLbl()
    Dim lBody As Integer = CgNextLbl()
    Dim lInc As Integer = CgNextLbl()
    Dim lEnd As Integer = CgNextLbl()
    Dim sTy As TypeInfo
    Dim sReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef sTy)
    Dim intTy As TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim s32 As Integer = CgCoerceScalar(sReg, sTy, intTy)

    Dim saved As Integer = cg_localCount
    Dim slot As Integer = -1
    Dim loopSym As Integer = 0
    Dim existing As Integer = CgFindLocal(g_nodes(id).intVal, g_nodes(id).lenVal)
    If existing >= 0 Then
      slot = cg_locals(existing).slotReg
    Else
      slot = CgNextReg()
      CgEmitHoistedAllocaRaw(slot, "i32", 4)
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = g_nodes(id).intVal,
        nameLen = g_nodes(id).lenVal,
        slotReg = slot,
        isIndirect = 0,
        ty = intTy
      )
      cg_localCount = cg_localCount + 1
      loopSym = 1
    End If
    fprintf(cg_out, "  store i32 %%r%d, ptr %%r%d, align 4\n", s32, slot)
    fprintf(cg_out, "  br label %%L%d\n", lCond)

    fprintf(cg_out, "L%d:\n", lCond)
    cg_blockEnded = 0
    Dim curV As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = load i32, ptr %%r%d, align 4\n", curV, slot)
    Dim fTy As TypeInfo
    Dim fReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef fTy)
    Dim f32 As Integer = CgCoerceScalar(fReg, fTy, intTy)
    Dim cmp As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = icmp sle i32 %%r%d, %%r%d\n", cmp, curV, f32)
    fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", cmp, lBody, lEnd)

    fprintf(cg_out, "L%d:\n", lBody)
    cg_blockEnded = 0
    Dim savedBody As Integer = cg_localCount
    Dim savedD As Integer = cg_deferCount
    CgPushScope()
    cg_loopBreakLbls(cg_loopDepth) = lEnd
    cg_loopContLbls(cg_loopDepth) = lInc
    cg_loopDeferBases(cg_loopDepth) = savedD
    cg_loopDepth = cg_loopDepth + 1
    For i = 0 To g_nodes(id).childCount - 1 Do
      CgEmitStmt(g_kids(g_nodes(id).firstChild + i))
    End For
    If cg_blockEnded = 0 Then
      CgEmitDefersDownTo(savedD)
      fprintf(cg_out, "  br label %%L%d\n", lInc)
    End If
    cg_loopDepth = cg_loopDepth - 1
    CgPopScope()
    cg_deferCount = savedD
    CgCompactLocals(savedBody)

    fprintf(cg_out, "L%d:\n", lInc)
    cg_blockEnded = 0
    Dim relV As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = load i32, ptr %%r%d, align 4\n", relV, slot)
    Dim incV As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = add nsw i32 %%r%d, 1\n", incV, relV)
    fprintf(cg_out, "  store i32 %%r%d, ptr %%r%d, align 4\n", incV, slot)
    fprintf(cg_out, "  br label %%L%d\n", lCond)

    fprintf(cg_out, "L%d:\n", lEnd)
    cg_blockEnded = 0
    ' Drop the loop-variable symbol (block-local); keep compacted Dim entries.
    If loopSym = 1 Then
      For i = saved + 1 To cg_localCount - 1 Do
        cg_locals(i - 1) = cg_locals(i)
      End For
      cg_localCount = cg_localCount - 1
    End If
    Return
  End If
  If k = NdWith Then
    Dim tTy As TypeInfo
    Dim tInd = 0, tVol = 0 As Integer
    Dim tPtr As Integer = CgEmitLValuePtr(g_nodes(id).left, ByRef tTy, ByRef tInd, ByRef tVol)
    cg_withPtrs(cg_withDepth) = tPtr
    cg_withTys(cg_withDepth) = tTy
    cg_withVols(cg_withDepth) = tVol
    cg_withDepth = cg_withDepth + 1
    Dim savedW As Integer = cg_localCount
    Dim savedD As Integer = cg_deferCount
    CgPushScope()
    For wi = 0 To g_nodes(id).childCount - 1 Do
      CgEmitStmt(g_kids(g_nodes(id).firstChild + wi))
    End For
    If cg_blockEnded = 0 Then
      CgEmitDefersDownTo(savedD)
    End If
    CgPopScope()
    cg_deferCount = savedD
    CgCompactLocals(savedW)
    cg_withDepth = cg_withDepth - 1
    Return
  End If
  CgEmitStmt2(id)
End Sub
Public Sub CgEmitStmt2(id As Integer)
  Dim k As Integer = g_nodes(id).kind
  If k = NdMatch Then
    Dim isCondMatch As Boolean = (g_nodes(id).op = 1)
    Dim tTy As TypeInfo
    Dim tReg As Integer = 0
    If Not isCondMatch Then
      tReg = CgEmitExpr(g_nodes(id).left, ByRef tTy)
    End If

    ' Tagged Union Match lowering (tag check + payload destructuring bindings + optional When guard)
    If (Not isCondMatch) And (tTy.arrLen = 0) And (tTy.kind = TyUnion) And (tTy.typeIdx >= 0) Then
      Dim uIdx As Integer = tTy.typeIdx
      Dim tagPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", tagPtr)
      CgEmitLlvmType(tTy)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 0\n", tReg)
      Dim tagReg As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load i32, ptr %%r%d, align 4\n", tagReg, tagPtr)

      Dim lExit As Integer = CgNextLbl()
      Dim anyFalls As Boolean = False
      Dim hasUncondWild As Boolean = False
      Dim brStart As Integer = g_nodes(id).firstChild
      Dim brCount As Integer = g_nodes(id).childCount
      Dim bi As Integer = 0
      While (bi < brCount) And (Not hasUncondWild) Do
        Dim arm As Integer = g_kids(brStart + bi)
        Dim isWild As Boolean = (g_nodes(arm).op = 1)
        Dim guardNode As Integer = g_nodes(arm).left
        Dim lBody As Integer = CgNextLbl()
        Dim lNext As Integer = CgNextLbl()
        Dim savedB As Integer = cg_localCount

        If isWild And (guardNode < 0) Then
          hasUncondWild = True
          fprintf(cg_out, "  br label %%L%d\n", lBody)
        Else
          If isWild Then
            Dim gTy As TypeInfo
            Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
            Dim gBit As Integer = gReg
            If gTy.kind <> TyBoolean Then
              gBit = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
              CgEmitLlvmType(gTy)
              fprintf(cg_out, " %%r%d, 0\n", gReg)
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
          Else
            Dim vStart As Integer = g_nodes(arm).extraStart
            Dim vCount As Integer = g_nodes(arm).extraCount
            Dim singleVIdx As Integer = -1
            Dim bindNodes(32) As Integer
            Dim bindCnt As Integer = 0
            Dim lMatch As Integer = lBody
            Dim hasBindOrGuard As Boolean = (guardNode >= 0)

            ' Pre-inspect single-pattern arm to see if bindings exist
            If vCount = 1 Then
              Dim pe0 As Integer = g_kids(vStart)
              Dim pk0 As Integer = g_nodes(pe0).kind
              Dim vp0 = 0, vl0 = 0 As Integer
              If pk0 = NdVar Then
                vp0 = g_nodes(pe0).intVal
                vl0 = g_nodes(pe0).lenVal
              Else
                If pk0 = NdCall Then
                  vp0 = g_nodes(pe0).intVal
                  vl0 = g_nodes(pe0).lenVal
                  For ai = 0 To g_nodes(pe0).childCount - 1 Do
                    If bindCnt < 32 Then
                      bindNodes(bindCnt) = g_nodes(g_kids(g_nodes(pe0).firstChild + ai)).left
                      bindCnt = bindCnt + 1
                    End If
                  End For
                Else
                  If pk0 = NdFieldAccess Then
                    vp0 = g_nodes(pe0).intVal
                    vl0 = g_nodes(pe0).lenVal
                  Else
                    If pk0 = NdIndexAccess Then
                      Dim fa0 As Integer = g_nodes(pe0).left
                      vp0 = g_nodes(fa0).intVal
                      vl0 = g_nodes(fa0).lenVal
                      bindNodes(0) = g_nodes(pe0).right
                      bindCnt = 1
                    Else
                      If pk0 = NdUnionInit Then
                        vp0 = g_nodes(pe0).intVal
                        vl0 = g_nodes(pe0).lenVal
                        For ai = 0 To g_nodes(pe0).childCount - 1 Do
                          If bindCnt < 32 Then
                            bindNodes(bindCnt) = g_kids(g_nodes(pe0).firstChild + ai)
                            bindCnt = bindCnt + 1
                          End If
                        End For
                      End If
                    End If
                  End If
                End If
              End If
              singleVIdx = CgFindUnionVariant(uIdx, vp0, vl0)
              If bindCnt > 0 Then
                hasBindOrGuard = True
              End If
            End If

            If hasBindOrGuard Then
              lMatch = CgNextLbl()
            End If

            For vi = 0 To vCount - 1 Do
              Dim lTryNext As Integer = lNext
              If (vi + 1) < vCount Then
                lTryNext = CgNextLbl()
              End If
              Dim pe As Integer = g_kids(vStart + vi)
              Dim pk As Integer = g_nodes(pe).kind
              Dim vp = 0, vl = 0 As Integer
              If (pk = NdVar) Or (pk = NdCall) Or (pk = NdFieldAccess) Or (pk = NdUnionInit) Then
                vp = g_nodes(pe).intVal
                vl = g_nodes(pe).lenVal
              Else
                If pk = NdIndexAccess Then
                  Dim faNode As Integer = g_nodes(pe).left
                  vp = g_nodes(faNode).intVal
                  vl = g_nodes(faNode).lenVal
                End If
              End If
              Dim matchVIdx As Integer = CgFindUnionVariant(uIdx, vp, vl)
              Dim eqR As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp eq i32 %%r%d, %d\n", eqR, tagReg, matchVIdx)
              fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", eqR, lMatch, lTryNext)
              If (vi + 1) < vCount Then
                fprintf(cg_out, "L%d:\n", lTryNext)
              End If
            End For

            If hasBindOrGuard Then
              fprintf(cg_out, "L%d:\n", lMatch)
              If (singleVIdx >= 0) And (bindCnt > 0) Then
                Dim vInfo As CgUnionVar = cg_unionVars(cg_unions(uIdx).varStart + singleVIdx)
                Dim payPtr As Integer = CgNextReg()
                fprintf(cg_out, "  %%r%d = getelementptr inbounds ", payPtr)
                CgEmitLlvmType(tTy)
                fprintf(cg_out, ", ptr %%r%d, i32 0, i32 1\n", tReg)
                Dim lim As Integer = bindCnt
                If vInfo.fieldCount < lim Then
                  lim = vInfo.fieldCount
                End If
                For pbi = 0 To lim - 1 Do
                  Dim bn As Integer = bindNodes(pbi)
                  If (bn >= 0) And (g_nodes(bn).kind = NdVar) Then
                    Dim bp = g_nodes(bn).intVal, bl = g_nodes(bn).lenVal As Integer
                    If Not ((bl = 1) And (g_srcPool(bp) = 95)) Then
                      Dim fTy As TypeInfo = cg_fields(vInfo.fieldStart + pbi).ty
                      Dim fAl As Integer = CgTypeAlign(fTy)
                      Dim fPtr As Integer = CgNextReg()
                      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
                      CgEmitUnionPayloadLlvmType(uIdx, singleVIdx)
                      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", payPtr, pbi)
                      Dim slot As Integer = CgNextReg()
                      CgEmitHoistedAlloca(slot, fTy, fAl)
                      If CgIsAggregate(fTy) Then
                        Dim fSz As Integer = CgTypeSize(fTy)
                        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", fAl, slot, fAl, fPtr, fSz)
                      Else
                        Dim fVal As Integer = CgNextReg()
                        fprintf(cg_out, "  %%r%d = load ", fVal)
                        CgEmitLlvmType(fTy)
                        fprintf(cg_out, ", ptr %%r%d, align %d\n", fPtr, fAl)
                        fprintf(cg_out, "  store ")
                        CgEmitLlvmType(fTy)
                        fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", fVal, slot, fAl)
                      End If
                      cg_locals(cg_localCount) = CgLocalSym With (
                        namePos = bp,
                        nameLen = bl,
                        slotReg = slot,
                        isIndirect = 0,
                        staticPlusOne = 0,
                        isVolatile = 0,
                        ty = fTy
                      )
                      cg_localCount = cg_localCount + 1
                    End If
                  End If
                End For
              End If
              If guardNode >= 0 Then
                Dim gTy As TypeInfo
                Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
                Dim gBit As Integer = gReg
                If gTy.kind <> TyBoolean Then
                  gBit = CgNextReg()
                  fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
                  CgEmitLlvmType(gTy)
                  fprintf(cg_out, " %%r%d, 0\n", gReg)
                End If
                fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
              Else
                fprintf(cg_out, "  br label %%L%d\n", lBody)
              End If
            End If
          End If
        End If

        fprintf(cg_out, "L%d:\n", lBody)
        cg_blockEnded = 0
        Dim savedD As Integer = cg_deferCount
        CgPushScope()
        For si = 0 To g_nodes(arm).childCount - 1 Do
          CgEmitStmt(g_kids(g_nodes(arm).firstChild + si))
        End For
        If cg_blockEnded = 0 Then
          CgEmitDefersDownTo(savedD)
          anyFalls = True
          fprintf(cg_out, "  br label %%L%d\n", lExit)
        End If
        CgPopScope()
        cg_deferCount = savedD
        CgCompactLocals(savedB)
        If Not hasUncondWild Then
          fprintf(cg_out, "L%d:\n", lNext)
          cg_blockEnded = 0
        End If
        bi = bi + 1
      End While

      If Not hasUncondWild Then
        anyFalls = True
        fprintf(cg_out, "  br label %%L%d\n", lExit)
      End If
      If anyFalls Then
        fprintf(cg_out, "L%d:\n", lExit)
        cg_blockEnded = 0
      Else
        cg_blockEnded = 1
      End If
      Return
    End If

    Dim tIsStr As Boolean = (Not isCondMatch) And (((tTy.arrLen = 0) And (tTy.kind = TyPointer)) Or ((tTy.arrLen <> 0) And (tTy.kind = TyByte)))
    Dim lExit As Integer = CgNextLbl()
    Dim anyFalls As Boolean = False
    Dim hasUncondWild As Boolean = False

    Dim brStart As Integer = g_nodes(id).firstChild
    Dim brCount As Integer = g_nodes(id).childCount
    Dim bi As Integer = 0
    While (bi < brCount) And (Not hasUncondWild) Do
      Dim arm As Integer = g_kids(brStart + bi)
      Dim isWild As Boolean = (g_nodes(arm).op = 1)
      Dim guardNode As Integer = g_nodes(arm).left
      Dim lBody As Integer = CgNextLbl()
      Dim lNext As Integer = CgNextLbl()

      If isWild And (guardNode < 0) Then
        hasUncondWild = True
        fprintf(cg_out, "  br label %%L%d\n", lBody)
      Else
        If isWild Then
          Dim gTy As TypeInfo
          Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
          Dim gBit As Integer = gReg
          If gTy.kind <> TyBoolean Then
            gBit = CgNextReg()
            fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
            CgEmitLlvmType(gTy)
            fprintf(cg_out, " %%r%d, 0\n", gReg)
          End If
          fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
        Else
          Dim lGuard As Integer = lBody
          If guardNode >= 0 Then
            lGuard = CgNextLbl()
          End If
          Dim vStart As Integer = g_nodes(arm).extraStart
          Dim vCount As Integer = g_nodes(arm).extraCount
          For vi = 0 To vCount - 1 Do
            Dim lTryNext As Integer = lNext
            If (vi + 1) < vCount Then
              lTryNext = CgNextLbl()
            End If
            Dim pe As Integer = g_kids(vStart + vi)
            Dim cTy As TypeInfo
            Dim cReg As Integer = CgEmitExpr(pe, ByRef cTy)
            Dim eqR As Integer = 0
            If isCondMatch Then
              eqR = cReg
              If cTy.kind <> TyBoolean Then
                eqR = CgNextReg()
                fprintf(cg_out, "  %%r%d = icmp ne ", eqR)
                CgEmitLlvmType(cTy)
                fprintf(cg_out, " %%r%d, 0\n", cReg)
              End If
            Else
              If tIsStr Then
                If (g_nodes(pe).kind = NdIntLit) And (g_nodes(pe).longVal = 0) Then
                  eqR = CgNextReg()
                  fprintf(cg_out, "  %%r%d = icmp eq ptr %%r%d, null\n", eqR, tReg)
                Else
                  cg_usesStrEq = 1
                  eqR = CgNextReg()
                  fprintf(cg_out, "  %%r%d = call i1 @__vb_str_eq(ptr %%r%d, ptr %%r%d)\n", eqR, tReg, cReg)
                End If
              Else
                Dim coerced As Integer = CgCoerceScalar(cReg, cTy, tTy)
                eqR = CgNextReg()
                If CgIsFloat(tTy.kind) Then
                  fprintf(cg_out, "  %%r%d = fcmp oeq ", eqR)
                Else
                  fprintf(cg_out, "  %%r%d = icmp eq ", eqR)
                End If
                CgEmitLlvmType(tTy)
                fprintf(cg_out, " %%r%d, %%r%d\n", tReg, coerced)
              End If
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", eqR, lGuard, lTryNext)
            If (vi + 1) < vCount Then
              fprintf(cg_out, "L%d:\n", lTryNext)
            End If
          End For
          If guardNode >= 0 Then
            fprintf(cg_out, "L%d:\n", lGuard)
            Dim gTy As TypeInfo
            Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
            Dim gBit As Integer = gReg
            If gTy.kind <> TyBoolean Then
              gBit = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
              CgEmitLlvmType(gTy)
              fprintf(cg_out, " %%r%d, 0\n", gReg)
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
          End If
        End If
      End If

      fprintf(cg_out, "L%d:\n", lBody)
      cg_blockEnded = 0
      Dim savedB As Integer = cg_localCount
      Dim savedD As Integer = cg_deferCount
      CgPushScope()
      For si = 0 To g_nodes(arm).childCount - 1 Do
        CgEmitStmt(g_kids(g_nodes(arm).firstChild + si))
      End For
      If cg_blockEnded = 0 Then
        CgEmitDefersDownTo(savedD)
        anyFalls = True
        fprintf(cg_out, "  br label %%L%d\n", lExit)
      End If
      CgPopScope()
      cg_deferCount = savedD
      CgCompactLocals(savedB)
      If Not hasUncondWild Then
        fprintf(cg_out, "L%d:\n", lNext)
        cg_blockEnded = 0
      End If
      bi = bi + 1
    End While

    If Not hasUncondWild Then
      anyFalls = True
      fprintf(cg_out, "  br label %%L%d\n", lExit)
    End If
    If anyFalls Then
      fprintf(cg_out, "L%d:\n", lExit)
      cg_blockEnded = 0
    Else
      cg_blockEnded = 1
    End If
    Return
  End If
End Sub
