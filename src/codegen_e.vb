Public Function CgEmitExpr(id As Integer, ByRef outTy As TypeInfo) As Integer
  Dim k As Integer = g_nodes(id).kind

  If k = NdIntLit Then
    Dim r As Integer = CgNextReg()
    Dim v As Long = g_nodes(id).longVal
    If (v > 2147483647) Or (v < 0) Then
      fprintf(cg_out, "  %%r%d = add i64 0, %lld\n", r, v)
      outTy = TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Else
      fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, Integer(v))
      outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    End If
    Return r
  End If
  If k = NdFloatLit Then
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = fadd double 0.0, ", r)
    CgEmitDoubleLit(g_nodes(id).intVal, g_nodes(id).lenVal, 0)
    fprintf(cg_out, "\n")
    outTy = TypeInfo With ( kind = TyDouble, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If k = NdBoolLit Then
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = add i1 0, %d\n", r, g_nodes(id).intVal)
    outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If k = NdStrLit Then
    Dim sid As Integer = g_nodes(id).op
    Dim bl As Integer = cg_strs(sid).byteLen
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds [%d x i8], ptr @.str_%d, i64 0, i64 0\n", r, bl, sid)
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If k = NdStrInterp Then
    cg_usesStrInterp = 1
    cg_usesCalloc = 1
    Dim pStart As Integer = g_nodes(id).firstChild
    Dim pCount As Integer = g_nodes(id).childCount
    Dim argRegs(64), argKinds(64) As Integer
    Dim argTys(64) As TypeInfo
    Dim argCount As Integer = 0
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )

    ' Pass 1: Evaluate all interpolated expressions before writing format string to g_srcPool
    For pi = 0 To pCount - 1 Do
      Dim ch As Integer = g_kids(pStart + pi)
      If g_nodes(ch).kind <> NdStrLit Then
        Dim aTy As TypeInfo
        Dim aReg As Integer = CgEmitExpr(ch, ByRef aTy)
        If (aTy.arrLen = 0) And (aTy.kind = TyBoolean) Then
          Dim bSel As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = select i1 %%r%d, ptr @__vb_true_str, ptr @__vb_false_str\n", bSel, aReg)
          argRegs(argCount) = bSel
          argTys(argCount) = ptrTy
          argKinds(argCount) = 4
        Else
          If ((aTy.arrLen = 0) And (aTy.kind = TyPointer)) Or ((aTy.arrLen <> 0) And (aTy.kind = TyByte)) Then
            Dim nCmp As Integer = CgNextReg()
            Dim nSel As Integer = CgNextReg()
            fprintf(cg_out, "  %%r%d = icmp eq ptr %%r%d, null\n", nCmp, aReg)
            fprintf(cg_out, "  %%r%d = select i1 %%r%d, ptr @__vb_empty_str, ptr %%r%d\n", nSel, nCmp, aReg)
            argRegs(argCount) = nSel
            argTys(argCount) = ptrTy
            argKinds(argCount) = 4
          Else
            If aTy.kind = TyLong Then
              argRegs(argCount) = aReg
              argTys(argCount) = aTy
              argKinds(argCount) = 2
            Else
              If (aTy.kind = TySingle) Or (aTy.kind = TyDouble) Then
                aReg = CgPromoteVariadic(aReg, ByRef aTy)
                argRegs(argCount) = aReg
                argTys(argCount) = aTy
                argKinds(argCount) = 3
              Else
                aReg = CgPromoteVariadic(aReg, ByRef aTy)
                argRegs(argCount) = aReg
                argTys(argCount) = aTy
                argKinds(argCount) = 1
              End If
            End If
          End If
        End If
        argCount = argCount + 1
      End If
    End For

    ' Pass 2: Build synthesized printf format string contiguously in g_srcPool
    Dim fmtStart As Integer = g_srcPoolLen
    Dim ai As Integer = 0
    For pi = 0 To pCount - 1 Do
      Dim ch As Integer = g_kids(pStart + pi)
      If g_nodes(ch).kind = NdStrLit Then
        Dim sp = g_nodes(ch).intVal, sl = g_nodes(ch).lenVal, j = 0 As Integer
        While j < sl Do
          Dim b As Integer = g_srcPool(sp + j)
          If (b = 92) And ((j + 1) < sl) Then
            CgAppendPoolChar(b)
            CgAppendPoolChar(g_srcPool(sp + j + 1))
            j = j + 2
          Else
            If b = 37 Then
              CgAppendPoolChar(37)
              CgAppendPoolChar(37)
            Else
              CgAppendPoolChar(b)
            End If
            j = j + 1
          End If
        End While
      Else
        Match argKinds(ai) With
          Case 2 Then CgAppendPoolStr("%lld", 4)
          Case 3 Then CgAppendPoolStr("%g", 2)
          Case 4 Then CgAppendPoolStr("%s", 2)
          Case _ Then CgAppendPoolStr("%d", 2)
        End Match
        ai = ai + 1
      End If
    End For
    Dim fmtLen As Integer = g_srcPoolLen - fmtStart
    Dim fmtSid As Integer = CgRegisterString(fmtStart, fmtLen)
    Dim fmtBl As Integer = cg_strs(fmtSid).byteLen

    ' Pass 3: Exact-sized two-pass snprintf + calloc
    Dim fmtPtr As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds [%d x i8], ptr @.str_%d, i64 0, i64 0\n", fmtPtr, fmtBl, fmtSid)
    Dim szTyStr As Pointer = "i64"
    If cg_ptrSize = 4 Then
      szTyStr = "i32"
    End If
    Dim lenReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call i32 (ptr, %s, ptr, ...) @snprintf(ptr null, %s 0, ptr %%r%d", lenReg, szTyStr, szTyStr, fmtPtr)
    ai = 0
    While ai < argCount Do
      fprintf(cg_out, ", ")
      CgEmitLlvmType(argTys(ai))
      fprintf(cg_out, " %%r%d", argRegs(ai))
      ai = ai + 1
    End While
    fprintf(cg_out, ")\n")

    Dim posCmp = CgNextReg(), safeLen = CgNextReg(), len64 = CgNextReg(), tot64 = CgNextReg(), bufReg = CgNextReg() As Integer
    fprintf(cg_out, "  %%r%d = icmp sgt i32 %%r%d, 0\n", posCmp, lenReg)
    fprintf(cg_out, "  %%r%d = select i1 %%r%d, i32 %%r%d, i32 0\n", safeLen, posCmp, lenReg)
    fprintf(cg_out, "  %%r%d = sext i32 %%r%d to i64\n", len64, safeLen)
    fprintf(cg_out, "  %%r%d = add i64 %%r%d, 1\n", tot64, len64)
    fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 %%r%d, i64 1)\n", bufReg, tot64)

    Dim nullCmp = CgNextReg(), lFill = CgNextLbl(), lDone = CgNextLbl() As Integer
    fprintf(cg_out, "  %%r%d = icmp eq ptr %%r%d, null\n", nullCmp, bufReg)
    fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", nullCmp, lDone, lFill)
    fprintf(cg_out, "L%d:\n", lFill)
    Dim totSzReg As Integer = tot64
    If cg_ptrSize = 4 Then
      totSzReg = CgNextReg()
      fprintf(cg_out, "  %%r%d = trunc i64 %%r%d to i32\n", totSzReg, tot64)
    End If
    fprintf(cg_out, "  call i32 (ptr, %s, ptr, ...) @snprintf(ptr %%r%d, %s %%r%d, ptr %%r%d", szTyStr, bufReg, szTyStr, totSzReg, fmtPtr)
    ai = 0
    While ai < argCount Do
      fprintf(cg_out, ", ")
      CgEmitLlvmType(argTys(ai))
      fprintf(cg_out, " %%r%d", argRegs(ai))
      ai = ai + 1
    End While
    fprintf(cg_out, ")\n")
    fprintf(cg_out, "  br label %%L%d\n", lDone)
    fprintf(cg_out, "L%d:\n", lDone)
    outTy = ptrTy
    Return bufReg
  End If
  If k = NdWithTarget Then
    outTy = cg_withTys(cg_withDepth - 1)
    Return cg_withPtrs(cg_withDepth - 1)
  End If
  If k = NdVar Then
    Dim vPos As Integer = g_nodes(id).intVal
    Dim vLen As Integer = g_nodes(id).lenVal
    If (CgFindLocal(vPos, vLen) < 0) And (CgFindGlobal(vPos, vLen) < 0) Then
      Dim ev As Integer = 0
      If CgFindUnqualEnumVal(vPos, vLen, ByRef ev) Then
        Dim r As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, ev)
        outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Return r
      End If
      Dim uuIdx = -1, uvIdx = -1 As Integer
      If CgFindUnqualUnionVariant(vPos, vLen, ByRef uuIdx, ByRef uvIdx) Then
        Dim emptyArgs(1) As Integer
        Return CgEmitUnionConstruct(uuIdx, uvIdx, emptyArgs, 0, ByRef outTy)
      End If
    End If
    Dim vTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim ptrReg As Integer = CgEmitLValuePtr(id, ByRef vTy, ByRef isInd, ByRef isVol)
    outTy = vTy
    If CgIsAggregate(vTy) Then
      Return ptrReg
    End If
    If vTy.arrLen < 0 Then
      If isInd = 1 Then
        Dim r As Integer = CgNextReg()
        If isVol = 1 Then
          fprintf(cg_out, "  %%r%d = load volatile ptr, ptr %%r%d, align %d\n", r, ptrReg, cg_ptrAlign)
        Else
          fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", r, ptrReg, cg_ptrAlign)
        End If
        Return r
      End If
      Return ptrReg
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(vTy)
    If isVol = 1 Then
      fprintf(cg_out, "  %%r%d = load volatile ", r)
    Else
      fprintf(cg_out, "  %%r%d = load ", r)
    End If
    CgEmitLlvmType(vTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", ptrReg, align)
    Return r
  End If
  If k = NdFieldAccess Then
    ' Check EnumName.Variant and UnionName.Variant first
    Dim baseId As Integer = g_nodes(id).left
    If g_nodes(baseId).kind = NdVar Then
      Dim eIdx As Integer = CgFindEnum(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
      If eIdx >= 0 Then
        Dim ev As Integer = 0
        If CgFindEnumVal(eIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef ev) Then
          Dim r As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, ev)
          outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
          Return r
        End If
      End If
      If (CgFindLocal(g_nodes(baseId).intVal, g_nodes(baseId).lenVal) < 0) And (CgFindGlobal(g_nodes(baseId).intVal, g_nodes(baseId).lenVal) < 0) Then
        Dim uIdx As Integer = CgFindUnion(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
        If uIdx >= 0 Then
          Dim vIdx As Integer = CgFindUnionVariant(uIdx, g_nodes(id).intVal, g_nodes(id).lenVal)
          If vIdx >= 0 Then
            Dim emptyArgs(1) As Integer
            Return CgEmitUnionConstruct(uIdx, vIdx, emptyArgs, 0, ByRef outTy)
          End If
        End If
      End If
    End If
    Dim fTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim fPtr As Integer = 0
    If CgIsLValueNode(id) Then
      fPtr = CgEmitLValuePtr(id, ByRef fTy, ByRef isInd, ByRef isVol)
    Else
      ' Rvalue member access (e.g. GetMousePosition().x, GetShip().tf.pos.z, (Await t).field)
      Dim baseTy As TypeInfo
      Dim basePtr As Integer = CgEmitExpr(baseId, ByRef baseTy)
      Dim fIdx As Integer = CgFindStructField(baseTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy)
      fPtr = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
      CgEmitBaseLlvmType(baseTy.kind, baseTy.typeIdx, baseTy.namePos, baseTy.nameLen)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", basePtr, fIdx)
    End If
    outTy = fTy
    If CgIsAggregate(fTy) Then
      Return fPtr
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(fTy)
    If isVol = 1 Then
      fprintf(cg_out, "  %%r%d = load volatile ", r)
    Else
      fprintf(cg_out, "  %%r%d = load ", r)
    End If
    CgEmitLlvmType(fTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", fPtr, align)
    Return r
  End If
  If k = NdUnionInit Then
    Dim baseNode As Integer = g_nodes(id).left
    If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
      If (CgFindLocal(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal) < 0) And (CgFindGlobal(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal) < 0) Then
        Dim uIdx As Integer = CgFindUnion(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal)
        If uIdx >= 0 Then
          Dim vIdx As Integer = CgFindUnionVariant(uIdx, g_nodes(id).intVal, g_nodes(id).lenVal)
          Dim argIds(64) As Integer
          Dim aCnt As Integer = g_nodes(id).childCount
          For i = 0 To aCnt - 1 Do
            argIds(i) = g_kids(g_nodes(id).firstChild + i)
          End For
          Return CgEmitUnionConstruct(uIdx, vIdx, argIds, aCnt, ByRef outTy)
        End If
      End If
    End If
    ' Indirect call on a struct field (e.g. obj.cb() or obj.cb(a, b) or .cb(a, b))
    Dim baseTy As TypeInfo
    Dim basePtr As Integer = 0
    Dim fVol As Integer = 0
    If CgIsLValueNode(baseNode) Then
      Dim bInd As Integer = 0
      basePtr = CgEmitLValuePtr(baseNode, ByRef baseTy, ByRef bInd, ByRef fVol)
    Else
      basePtr = CgEmitExpr(baseNode, ByRef baseTy)
    End If
    Dim fTy As TypeInfo
    Dim fIdx As Integer = CgFindStructField(baseTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy)
    Dim fPtr As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
    CgEmitBaseLlvmType(baseTy.kind, baseTy.typeIdx, baseTy.namePos, baseTy.nameLen)
    fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", basePtr, fIdx)
    Dim fpReg As Integer = CgNextReg()
    If fVol = 1 Then
      fprintf(cg_out, "  %%r%d = load volatile ptr, ptr %%r%d, align %d\n", fpReg, fPtr, cg_ptrAlign)
    Else
      fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", fpReg, fPtr, cg_ptrAlign)
    End If
    Return CgEmitIndirectCall(fpReg, fTy, g_nodes(id).firstChild, g_nodes(id).childCount, 0, ByRef outTy)
  End If
  If k = NdIndirectCall Then
    Dim fpTy As TypeInfo
    Dim fpReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef fpTy)
    Return CgEmitIndirectCall(fpReg, fpTy, g_nodes(id).firstChild, g_nodes(id).childCount, 1, ByRef outTy)
  End If
  If (k = NdIndexAccess) Or CgIsVarIndexCall(id) Then
    If k = NdIndexAccess Then
      Dim faNode As Integer = g_nodes(id).left
      If (faNode >= 0) And (g_nodes(faNode).kind = NdFieldAccess) Then
        Dim baseVar As Integer = g_nodes(faNode).left
        If (baseVar >= 0) And (g_nodes(baseVar).kind = NdVar) Then
          If (CgFindLocal(g_nodes(baseVar).intVal, g_nodes(baseVar).lenVal) < 0) And (CgFindGlobal(g_nodes(baseVar).intVal, g_nodes(baseVar).lenVal) < 0) Then
            Dim uIdx As Integer = CgFindUnion(g_nodes(baseVar).intVal, g_nodes(baseVar).lenVal)
            If uIdx >= 0 Then
              Dim vIdx As Integer = CgFindUnionVariant(uIdx, g_nodes(faNode).intVal, g_nodes(faNode).lenVal)
              If vIdx >= 0 Then
                Dim oneArg(1) As Integer
                oneArg(0) = g_nodes(id).right
                Return CgEmitUnionConstruct(uIdx, vIdx, oneArg, 1, ByRef outTy)
              End If
            End If
          End If
        End If
      End If
      If CgPeekExprIsFuncPtr(g_nodes(id).left) Then
        Dim fpTy As TypeInfo
        Dim fpReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef fpTy)
        Return CgEmitIndirectCallOne(fpReg, fpTy, g_nodes(id).right, ByRef outTy)
      End If
    End If
    Dim eTy As TypeInfo
    Dim isInd = 0, isVol = 0 As Integer
    Dim ePtr As Integer = 0
    If CgIsLValueNode(id) Then
      ePtr = CgEmitLValuePtr(id, ByRef eTy, ByRef isInd, ByRef isVol)
    Else
      ' Rvalue indexing (e.g. GetShip().tags(0), GetSlice()(i), GetName()(0))
      Dim idxTy As TypeInfo
      Dim idxReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef idxTy)
      Dim idx64 As Integer = CgWidenToI64(idxReg, idxTy)
      Dim baseTy As TypeInfo
      Dim baseVal As Integer = CgEmitExpr(g_nodes(id).left, ByRef baseTy)
      If baseTy.arrLen > 0 Then
        CgEmitBoundsCheck(idx64, baseTy.arrLen)
        eTy = CgElemType(baseTy)
        ePtr = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr inbounds ", ePtr)
        CgEmitLlvmType(baseTy)
        fprintf(cg_out, ", ptr %%r%d, i64 0, i64 %%r%d\n", baseVal, idx64)
      Else
        If baseTy.arrLen < 0 Then
          eTy = CgElemType(baseTy)
          ePtr = CgNextReg()
          fprintf(cg_out, "  %%r%d = getelementptr inbounds ", ePtr)
          CgEmitLlvmType(eTy)
          fprintf(cg_out, ", ptr %%r%d, i64 %%r%d\n", baseVal, idx64)
        Else
          eTy = TypeInfo With ( kind = TyByte, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
          ePtr = CgNextReg()
          fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%r%d, i64 %%r%d\n", ePtr, baseVal, idx64)
        End If
      End If
    End If
    outTy = eTy
    If CgIsAggregate(eTy) Then
      Return ePtr
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(eTy)
    If isVol = 1 Then
      fprintf(cg_out, "  %%r%d = load volatile ", r)
    Else
      fprintf(cg_out, "  %%r%d = load ", r)
    End If
    CgEmitLlvmType(eTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", ePtr, align)
    Return r
  End If
  If k = NdNeg Then
    Dim innerId As Integer = g_nodes(id).left
    If (innerId >= 0) And (g_nodes(innerId).kind = NdIntLit) Then
      Dim iv As Long = g_nodes(innerId).longVal
      If (iv > 2147483647) Or (iv < 0) Then
        Dim rLit As Integer = CgNextReg()
        Dim negVal As Long = iv
        If iv > 0 Then
          negVal = -iv
        End If
        fprintf(cg_out, "  %%r%d = add i64 0, %lld\n", rLit, negVal)
        outTy = TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Return rLit
      End If
    End If
    Dim t As TypeInfo
    Dim v As Integer = CgEmitExpr(innerId, ByRef t)
    If (t.arrLen = 0) And ((t.kind = TyStruct) Or (t.kind = TyUnion)) Then
      Dim uoi As Integer = CgFindUnaryOp(TkMinus, t)
      If uoi >= 0 Then
        Return CgEmitOpCall1(uoi, v, t, ByRef outTy)
      End If
    End If
    Dim r As Integer = CgNextReg()
    If CgIsFloat(t.kind) Then
      fprintf(cg_out, "  %%r%d = fneg ", r)
      CgEmitLlvmType(t)
      fprintf(cg_out, " %%r%d\n", v)
    Else
      fprintf(cg_out, "  %%r%d = sub nsw ", r)
      CgEmitLlvmType(t)
      fprintf(cg_out, " 0, %%r%d\n", v)
    End If
    outTy = t
    Return r
  End If
  If k = NdNot Then
    Dim t As TypeInfo
    Dim v As Integer = CgEmitExpr(g_nodes(id).left, ByRef t)
    If (t.arrLen = 0) And ((t.kind = TyStruct) Or (t.kind = TyUnion)) Then
      Dim uoi As Integer = CgFindUnaryOp(TkNot, t)
      If uoi >= 0 Then
        Return CgEmitOpCall1(uoi, v, t, ByRef outTy)
      End If
    End If
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = xor ", r)
    CgEmitLlvmType(t)
    fprintf(cg_out, " %%r%d, -1\n", v)
    outTy = t
    Return r
  End If
  Return CgEmitExpr2(id, ByRef outTy)
End Function
