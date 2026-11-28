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
      ty = ty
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
      ty = ty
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
    Dim vReg As Integer = CgEmitExpr(initId, ByRef vTy)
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
    cg_localCount = saved1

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
    cg_localCount = saved2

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
    cg_localCount = saved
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
    cg_localCount = savedBody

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
    cg_localCount = saved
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
    cg_localCount = savedW
    cg_withDepth = cg_withDepth - 1
    Return
  End If
  CgEmitStmt2(id)
End Sub
