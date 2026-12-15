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
Public Function CgEmitExpr2(id As Integer, ByRef outTy As TypeInfo) As Integer
  Dim k As Integer = g_nodes(id).kind
  If k = NdBinOp Then
    Dim op As Integer = g_nodes(id).op
    Dim t1 As TypeInfo
    Dim t2 As TypeInfo
    Dim v1 As Integer = CgEmitExpr(g_nodes(id).left, ByRef t1)
    ' Short-circuit boolean And / Or using stack-free trampoline phi blocks.
    ' Integer operands keep bitwise `and` / `or` semantics below.
    If ((op = TkAnd) Or (op = TkOr)) And (t1.kind = TyBoolean) And (t1.arrLen = 0) And (Not CgHasBoolStructOp(op)) Then
      Dim scLbl As Integer = CgNextLbl()
      If op = TkAnd Then
        fprintf(cg_out, "  br i1 %%r%d, label %%sc_rhs_%d, label %%sc_short_%d\n", v1, scLbl, scLbl)
      Else
        fprintf(cg_out, "  br i1 %%r%d, label %%sc_short_%d, label %%sc_rhs_%d\n", v1, scLbl, scLbl)
      End If
      fprintf(cg_out, "sc_short_%d:\n", scLbl)
      fprintf(cg_out, "  br label %%sc_end_%d\n", scLbl)
      fprintf(cg_out, "sc_rhs_%d:\n", scLbl)
      Dim v2Sc As Integer = CgEmitExpr(g_nodes(id).right, ByRef t2)
      If t2.kind <> TyBoolean Then
        Dim b2Bits As Integer = CgIntBits(t2.kind)
        If b2Bits > 0 Then
          Dim cv As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = icmp ne i%d %%r%d, 0\n", cv, b2Bits, v2Sc)
          v2Sc = cv
        End If
      End If
      fprintf(cg_out, "  br label %%sc_rhs_end_%d\n", scLbl)
      fprintf(cg_out, "sc_rhs_end_%d:\n", scLbl)
      fprintf(cg_out, "  br label %%sc_end_%d\n", scLbl)
      fprintf(cg_out, "sc_end_%d:\n", scLbl)
      Dim scRes As Integer = CgNextReg()
      If op = TkAnd Then
        fprintf(cg_out, "  %%r%d = phi i1 [ false, %%sc_short_%d ], [ %%r%d, %%sc_rhs_end_%d ]\n", scRes, scLbl, v2Sc, scLbl)
      Else
        fprintf(cg_out, "  %%r%d = phi i1 [ true, %%sc_short_%d ], [ %%r%d, %%sc_rhs_end_%d ]\n", scRes, scLbl, v2Sc, scLbl)
      End If
      outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return scRes
    End If
    Dim v2 As Integer = CgEmitExpr(g_nodes(id).right, ByRef t2)
    If ((t1.arrLen = 0) And ((t1.kind = TyStruct) Or (t1.kind = TyUnion))) Or ((t2.arrLen = 0) And ((t2.kind = TyStruct) Or (t2.kind = TyUnion))) Then
      Dim boi As Integer = CgFindBinOp(op, t1, g_nodes(id).left, t2, g_nodes(id).right)
      If boi >= 0 Then
        Return CgEmitOpCall2(boi, v1, t1, v2, t2, ByRef outTy)
      End If
    End If
    Dim s1 As Boolean = ((t1.arrLen = 0) And (t1.kind = TyPointer)) Or ((t1.arrLen <> 0) And (t1.kind = TyByte))
    Dim s2 As Boolean = ((t2.arrLen = 0) And (t2.kind = TyPointer)) Or ((t2.arrLen <> 0) And (t2.kind = TyByte))
    If (op = TkAmp) Or ((op = TkPlus) And s1 And s2) Then
      cg_usesStrConcat = 1
      Dim sr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = call ptr @__vb_str_concat(ptr %%r%d, ptr %%r%d)\n", sr, v1, v2)
      outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return sr
    End If
    Dim unified As TypeInfo = t1
    If ((op = TkEq) Or (op = TkNeq)) And ((t1.kind = TyFuncPtr) Or (t2.kind = TyFuncPtr)) Then
      If t1.kind = TyFuncPtr Then
        v2 = CgCoerceScalar(v2, t2, t1)
        unified = t1
      Else
        v1 = CgCoerceScalar(v1, t1, t2)
        unified = t2
      End If
    Else
    If CgIsFloat(t1.kind) Or CgIsFloat(t2.kind) Then
      If (t1.kind = TySingle) And (t2.kind = TyDouble) And (g_nodes(g_nodes(id).right).kind = NdFloatLit) Then
        v2 = CgCoerceScalar(v2, t2, t1)
        unified = t1
      Else
        If (t2.kind = TySingle) And (t1.kind = TyDouble) And (g_nodes(g_nodes(id).left).kind = NdFloatLit) Then
          v1 = CgCoerceScalar(v1, t1, t2)
          unified = t2
        Else
          If t1.kind <> t2.kind Then
            If (t1.kind = TyDouble) Or (t2.kind = TyDouble) Then
              unified = TypeInfo With ( kind = TyDouble, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
            Else
              unified = TypeInfo With ( kind = TySingle, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
            End If
            v1 = CgCoerceScalar(v1, t1, unified)
            v2 = CgCoerceScalar(v2, t2, unified)
          End If
        End If
      End If
    Else
      ' Contextual literal adaptation (e.g. Byte/Long op IntLit)
      Dim b1 As Integer = CgIntBits(t1.kind)
      Dim b2 As Integer = CgIntBits(t2.kind)
      If (b1 > 0) And (b2 > 0) And (b1 <> b2) Then
        If g_nodes(g_nodes(id).right).kind = NdIntLit Then
          v2 = CgCoerceScalar(v2, t2, t1)
          unified = t1
        Else
          If g_nodes(g_nodes(id).left).kind = NdIntLit Then
            v1 = CgCoerceScalar(v1, t1, t2)
            unified = t2
          Else
            If b2 > b1 Then
              v1 = CgCoerceScalar(v1, t1, t2)
              unified = t2
            Else
              v2 = CgCoerceScalar(v2, t2, t1)
              unified = t1
            End If
          End If
        End If
      End If
    End If
    End If

    Dim r As Integer = CgNextReg()
    outTy = unified
    If CgIsFloat(unified.kind) Then
      Match op With
        Case TkPlus Then
          fprintf(cg_out, "  %%r%d = fadd ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkMinus Then
          fprintf(cg_out, "  %%r%d = fsub ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkStar Then
          fprintf(cg_out, "  %%r%d = fmul ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkSlash Then
          fprintf(cg_out, "  %%r%d = fdiv ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkMod Then
          fprintf(cg_out, "  %%r%d = frem ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkEq Then
          fprintf(cg_out, "  %%r%d = fcmp oeq ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkNeq Then
          fprintf(cg_out, "  %%r%d = fcmp une ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkLt Then
          fprintf(cg_out, "  %%r%d = fcmp olt ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkGt Then
          fprintf(cg_out, "  %%r%d = fcmp ogt ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkLe Then
          fprintf(cg_out, "  %%r%d = fcmp ole ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkGe Then
          fprintf(cg_out, "  %%r%d = fcmp oge ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      End Match
      Return r
    End If
    Dim isU As Boolean = CgIsUnsignedKind(unified.kind)
    Match op With
      Case TkPlus Then
        If isU Then
          fprintf(cg_out, "  %%r%d = add ", r)
        Else
          fprintf(cg_out, "  %%r%d = add nsw ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkMinus Then
        If isU Then
          fprintf(cg_out, "  %%r%d = sub ", r)
        Else
          fprintf(cg_out, "  %%r%d = sub nsw ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkStar Then
        If isU Then
          fprintf(cg_out, "  %%r%d = mul ", r)
        Else
          fprintf(cg_out, "  %%r%d = mul nsw ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkSlash Then
        If isU Then
          fprintf(cg_out, "  %%r%d = udiv ", r)
        Else
          fprintf(cg_out, "  %%r%d = sdiv ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkMod Then
        If isU Then
          fprintf(cg_out, "  %%r%d = urem ", r)
        Else
          fprintf(cg_out, "  %%r%d = srem ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkAnd Then
        fprintf(cg_out, "  %%r%d = and ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkOr Then
        fprintf(cg_out, "  %%r%d = or ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkXor Then
        fprintf(cg_out, "  %%r%d = xor ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkShl Then
        fprintf(cg_out, "  %%r%d = shl ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkShr Then
        fprintf(cg_out, "  %%r%d = lshr ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkEq Then
        fprintf(cg_out, "  %%r%d = icmp eq ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkNeq Then
        fprintf(cg_out, "  %%r%d = icmp ne ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkLt Then
        If isU Then
          fprintf(cg_out, "  %%r%d = icmp ult ", r)
        Else
          fprintf(cg_out, "  %%r%d = icmp slt ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkGt Then
        If isU Then
          fprintf(cg_out, "  %%r%d = icmp ugt ", r)
        Else
          fprintf(cg_out, "  %%r%d = icmp sgt ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkLe Then
        If isU Then
          fprintf(cg_out, "  %%r%d = icmp ule ", r)
        Else
          fprintf(cg_out, "  %%r%d = icmp sle ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkGe Then
        If isU Then
          fprintf(cg_out, "  %%r%d = icmp uge ", r)
        Else
          fprintf(cg_out, "  %%r%d = icmp sge ", r)
        End If
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    End Match
    Return r
  End If
  If k = NdSizeOf Then
    Dim ty As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, CgTypeSize(ty))
    outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If k = NdCast Then
    Dim srcTy As TypeInfo
    Dim srcReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef srcTy)
    Dim dstKind As Integer = g_nodes(id).tyKind
    Dim dstTy As TypeInfo With ( kind = dstKind, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    outTy = dstTy

    If (srcTy.arrLen = 0) And (srcTy.kind = dstKind) Then
      Return srcReg
    End If

    If dstKind = TyBoolean Then
      Dim r As Integer = CgNextReg()
      If CgIsFloat(srcTy.kind) Then
        fprintf(cg_out, "  %%r%d = fcmp une ", r)
        CgEmitLlvmType(srcTy)
        fprintf(cg_out, " %%r%d, 0.0\n", srcReg)
        Return r
      End If
      If (srcTy.kind = TyPointer) Or (srcTy.kind = TyFuncPtr) Or (srcTy.arrLen <> 0) Then
        fprintf(cg_out, "  %%r%d = icmp ne ptr %%r%d, null\n", r, srcReg)
        Return r
      End If
      Dim sb As Integer = CgIntBits(srcTy.kind)
      If sb > 0 Then
        fprintf(cg_out, "  %%r%d = icmp ne i%d %%r%d, 0\n", r, sb, srcReg)
        Return r
      End If
      Return srcReg
    End If

    If (srcTy.arrLen = 0) And (srcTy.kind = TyBoolean) Then
      Dim r As Integer = CgNextReg()
      If CgIsFloat(dstKind) Then
        fprintf(cg_out, "  %%r%d = uitofp i1 %%r%d to ", r, srcReg)
        CgEmitLlvmType(dstTy)
        fprintf(cg_out, "\n")
        Return r
      End If
      Dim tb As Integer = CgIntBits(dstKind)
      If tb > 0 Then
        fprintf(cg_out, "  %%r%d = zext i1 %%r%d to i%d\n", r, srcReg, tb)
        Return r
      End If
      Return srcReg
    End If

    If (srcTy.kind = TyPointer) Or (srcTy.kind = TyFuncPtr) Or (srcTy.arrLen <> 0) Then
      If dstKind = TyPointer Then
        Return srcReg
      End If
      Dim tb As Integer = CgIntBits(dstKind)
      If tb > 0 Then
        Dim r As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = ptrtoint ptr %%r%d to i%d\n", r, srcReg, tb)
        Return r
      End If
    End If

    Return CgCoerceScalar(srcReg, srcTy, dstTy)
  End If
  If k = NdStructInit Then
    Dim sIdx As Integer = CgFindStruct(g_nodes(id).intVal, g_nodes(id).lenVal)
    Dim sTy As TypeInfo With (
      kind = TyStruct,
      typeIdx = sIdx,
      arrLen = 0,
      namePos = g_nodes(id).intVal,
      nameLen = g_nodes(id).lenVal
    )
    Dim slot As Integer = CgNextReg()
    CgEmitHoistedAlloca(slot, sTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(sTy)
    fprintf(cg_out, " zeroinitializer, ptr %%r%d, align 8\n", slot)

    Dim st As Integer = g_nodes(id).firstChild
    Dim cnt As Integer = g_nodes(id).childCount
    For i = 0 To cnt - 1 Do
      Dim fi As Integer = g_kids(st + i)
      Dim fTy As TypeInfo
      Dim fIdx As Integer = CgFindStructField(sIdx, g_nodes(fi).intVal, g_nodes(fi).lenVal, ByRef fTy)
      If g_nodes(g_nodes(fi).left).kind = NdVar Then
        CgArenaMarkTransferred(g_nodes(g_nodes(fi).left).intVal, g_nodes(g_nodes(fi).left).lenVal)
      End If
      Dim valTy As TypeInfo
      Dim valReg As Integer = CgEmitExpr(g_nodes(fi).left, ByRef valTy)
      Dim fPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
      CgEmitLlvmType(sTy)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", slot, fIdx)
      CgEmitStoreTyped(fPtr, fTy, valReg, valTy)
    End For
    outTy = sTy
    Return slot
  End If
  If k = NdArenaAlloc Then
    cg_usesArena = 1
    Dim arenaPtr As Integer = CgEmitByRefArg(g_nodes(id).left)
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim bytesReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = mul i64 %%r%d, %d\n", bytesReg, cnt64, elemSz)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @__vb_arena_alloc(ptr %%r%d, i64 %%r%d)\n", resReg, arenaPtr, bytesReg)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdHeapAlloc Then
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 %%r%d, i64 %d)\n", resReg, cnt64, elemSz)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdHeapRealloc Then
    Dim pTy As TypeInfo
    Dim pReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef pTy)
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim bytesReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = mul i64 %%r%d, %d\n", bytesReg, cnt64, elemSz)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @realloc(ptr %%r%d, i64 %%r%d)\n", resReg, pReg, bytesReg)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdVolatileLoad Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim valTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    outTy = valTy
    If CgIsAggregate(valTy) Then
      Dim slot As Integer = CgNextReg()
      Dim al As Integer = CgTypeAlign(valTy)
      Dim sz As Integer = CgTypeSize(valTy)
      CgEmitHoistedAlloca(slot, valTy, al)
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 true)\n", al, slot, al, addrPtr, sz)
      Return slot
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(valTy)
    fprintf(cg_out, "  %%r%d = load volatile ", r)
    CgEmitLlvmType(valTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", addrPtr, align)
    Return r
  End If
  If k = NdVolatileStore Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim targetTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    CgEmitStoreTypedEx(addrPtr, targetTy, vReg, vTy, 1)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If
  If k = NdAddressOf Then
    Dim tgt As Integer = g_nodes(id).left
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
      Dim vp = g_nodes(tgt).intVal, vl = g_nodes(tgt).lenVal As Integer
      If (CgFindLocal(vp, vl) < 0) And (CgFindGlobal(vp, vl) < 0) Then
        Dim fIdx As Integer = CgFindFunc(vp, vl)
        If fIdx >= 0 Then
          If cg_funcs(fIdx).isVariadic = 0 Then
            outTy = TypeInfo With ( kind = TyFuncPtr, typeIdx = CgRegisterFpSigFromFunc(fIdx), arrLen = 0, namePos = 0, nameLen = 0 )
          End If
          Dim fr As Integer = CgNextReg()
          If CgFuncNeedsFpWrap(fIdx) Then
            cg_funcs(fIdx).needsFpWrap = 1
            fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr @__vb_fp_wrap_", fr)
            CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, 0, 0)
            fprintf(cg_out, ", i64 0\n")
          Else
            fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr @", fr)
            If cg_funcs(fIdx).aliasLen > 0 Then
              CgEmitSlice(cg_funcs(fIdx).aliasPos, cg_funcs(fIdx).aliasLen)
            Else
              CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, cg_funcs(fIdx).modId, cg_funcs(fIdx).isPrivate)
            End If
            fprintf(cg_out, ", i64 0\n")
          End If
          Return fr
        End If
      End If
    End If
    Dim lTy As TypeInfo
    Dim ind = 0, vol = 0 As Integer
    Return CgEmitLValuePtr(tgt, ByRef lTy, ByRef ind, ByRef vol)
  End If
  If k = NdPtrRead Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim valTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    outTy = valTy
    If CgIsAggregate(valTy) Then
      Dim slot As Integer = CgNextReg()
      Dim al = CgTypeAlign(valTy), sz = CgTypeSize(valTy) As Integer
      CgEmitHoistedAlloca(slot, valTy, al)
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", al, slot, al, addrPtr, sz)
      Return slot
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(valTy)
    fprintf(cg_out, "  %%r%d = load ", r)
    CgEmitLlvmType(valTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", addrPtr, align)
    Return r
  End If
  If k = NdPtrWrite Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim targetTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    CgEmitStoreTypedEx(addrPtr, targetTy, vReg, vTy, 0)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If
  Return CgEmitExpr3(id, ByRef outTy)
End Function
Public Function CgEmitExpr3(id As Integer, ByRef outTy As TypeInfo) As Integer
  Dim k As Integer = g_nodes(id).kind
  If k = NdPtrAdd Then
    Dim addrTy, offTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim offReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef offTy)
    Dim off64 As Integer = CgWidenToI64(offReg, offTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr i8, ptr %%r%d, i64 %%r%d\n", r, addrPtr, off64)
    outTy = ptrTy
    Return r
  End If
  If k = NdAtomic Then
    Dim aop As Integer = g_nodes(id).op
    If aop = 6 Then
      fprintf(cg_out, "  fence seq_cst\n")
      outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return 0
    End If
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim valTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim align As Integer = CgTypeAlign(valTy)
    If aop = 0 Then
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load atomic ", r)
      CgEmitLlvmType(valTy)
      fprintf(cg_out, ", ptr %%r%d seq_cst, align %d\n", addrPtr, align)
      outTy = valTy
      Return r
    End If
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    Dim vCoerced As Integer = CgCoerceScalar(vReg, vTy, valTy)
    If aop = 1 Then
      fprintf(cg_out, "  store atomic ")
      CgEmitLlvmType(valTy)
      fprintf(cg_out, " %%r%d, ptr %%r%d seq_cst, align %d\n", vCoerced, addrPtr, align)
      outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return 0
    End If
    If (aop = 2) Or (aop = 3) Or (aop = 4) Then
      Dim r As Integer = CgNextReg()
      If aop = 2 Then
        fprintf(cg_out, "  %%r%d = atomicrmw add ptr %%r%d, ", r, addrPtr)
      Else
        If aop = 3 Then
          fprintf(cg_out, "  %%r%d = atomicrmw sub ptr %%r%d, ", r, addrPtr)
        Else
          fprintf(cg_out, "  %%r%d = atomicrmw xchg ptr %%r%d, ", r, addrPtr)
        End If
      End If
      CgEmitLlvmType(valTy)
      fprintf(cg_out, " %%r%d seq_cst, align %d\n", vCoerced, align)
      outTy = valTy
      Return r
    End If
    If aop = 5 Then
      Dim dTy As TypeInfo
      Dim dReg As Integer = CgEmitExpr(g_nodes(id).third, ByRef dTy)
      Dim dCoerced As Integer = CgCoerceScalar(dReg, dTy, valTy)
      Dim pairReg As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = cmpxchg ptr %%r%d, ", pairReg, addrPtr)
      CgEmitLlvmType(valTy)
      fprintf(cg_out, " %%r%d, ", vCoerced)
      CgEmitLlvmType(valTy)
      fprintf(cg_out, " %%r%d seq_cst seq_cst, align %d\n", dCoerced, align)
      Dim okReg As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = extractvalue { ", okReg)
      CgEmitLlvmType(valTy)
      fprintf(cg_out, ", i1 } %%r%d, 1\n", pairReg)
      outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return okReg
    End If
    outTy = valTy
    Return 0
  End If
  If k = NdAwait Then
    cg_usesAsync = 1
    cg_usesFree = 1
    Dim taskTy As TypeInfo
    Dim taskReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef taskTy)
    Dim resTy As TypeInfo With (
      kind = taskTy.innerKind,
      typeIdx = taskTy.typeIdx,
      arrLen = 0,
      namePos = taskTy.namePos,
      nameLen = taskTy.nameLen,
      innerKind = 0
    )
    If cg_isFreestanding = 0 Then
      Dim tidPtr = CgNextReg(), tidVal = CgNextReg() As Integer
      fprintf(cg_out, "  %%r%d = getelementptr inbounds { i64, ptr }, ptr %%r%d, i32 0, i32 0\n", tidPtr, taskReg)
      fprintf(cg_out, "  %%r%d = load i64, ptr %%r%d, align 8\n", tidVal, tidPtr)
      fprintf(cg_out, "  call i32 @pthread_join(i64 %%r%d, ptr null)\n", tidVal)
    Else
      Dim thkPtr = CgNextReg(), thkVal = CgNextReg() As Integer
      fprintf(cg_out, "  %%r%d = getelementptr inbounds { i64, ptr }, ptr %%r%d, i32 0, i32 1\n", thkPtr, taskReg)
      fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", thkVal, thkPtr, cg_ptrAlign)
      fprintf(cg_out, "  call ptr %%r%d(ptr %%r%d)\n", thkVal, taskReg)
    End If
    outTy = resTy
    If resTy.kind = TyNothing Then
      fprintf(cg_out, "  call void @free(ptr %%r%d)\n", taskReg)
      Return 0
    End If
    Dim resPtr As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds { i64, ptr, ", resPtr)
    CgEmitLlvmType(resTy)
    fprintf(cg_out, " }, ptr %%r%d, i32 0, i32 2\n", taskReg)
    If CgIsAggregate(resTy) Then
      Dim slot = CgNextReg(), al = CgTypeAlign(resTy), sz = CgTypeSize(resTy) As Integer
      CgEmitHoistedAlloca(slot, resTy, al)
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", al, slot, al, resPtr, sz)
      fprintf(cg_out, "  call void @free(ptr %%r%d)\n", taskReg)
      Return slot
    End If
    Dim resVal = CgNextReg(), align = CgTypeAlign(resTy) As Integer
    fprintf(cg_out, "  %%r%d = load ", resVal)
    CgEmitLlvmType(resTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", resPtr, align)
    fprintf(cg_out, "  call void @free(ptr %%r%d)\n", taskReg)
    Return resVal
  End If
  If k = NdCall Then
    Return CgEmitCall(id, ByRef outTy)
  End If

  outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  Return 0
End Function
