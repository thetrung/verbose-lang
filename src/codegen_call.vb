Public Function CgEmitIndirectCall(fpReg As Integer, fpTy As TypeInfo, aStart, aCount, argsAreNdArg As Integer, ByRef outTy As TypeInfo) As Integer
  Dim fs As CgFpSig = cg_fpSigs(fpTy.typeIdx)
  Dim argRegs(64) As Integer
  Dim argTys(64) As TypeInfo
  Dim argIsPtr(64) As Integer

  For i = 0 To aCount - 1 Do
    Dim kid As Integer = g_kids(aStart + i)
    Dim isByRef As Integer = 0
    Dim exprId As Integer = kid
    Dim pInfo As CgParamInfo = cg_fpParams(fs.paramStart + i)
    If argsAreNdArg = 1 Then
      isByRef = g_nodes(kid).op
      exprId = g_nodes(kid).left
    Else
      If pInfo.isByRef = 1 Then
        ' v0.18.0: raw-arg indirect calls (struct-field FP) — the callee's
        ' ByRef mode drives address passing (implicit call-site binding).
        isByRef = 1
      End If
    End If
    If isByRef = 1 Then
      ' Unknown callee (function pointer): resolved-by-default edge so an
      ' unpaired create passed through an FP is not a hard error (v1 stays
      ' conservative against false positives).
      If g_nodes(exprId).kind = NdVar Then
        CgArenaRecordEdge(cg_curFuncTag, cg_curFuncAux, g_nodes(exprId).intVal, g_nodes(exprId).lenVal, -1, i)
      End If
      argRegs(i) = CgEmitByRefArg(exprId)
      argIsPtr(i) = 1
      argTys(i) = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Else
      Dim aTy As TypeInfo
      Dim aReg As Integer = CgEmitExpr(exprId, ByRef aTy)
      If (pInfo.ty.arrLen <> 0) Or (pInfo.ty.kind = TyStruct) Or (pInfo.ty.kind = TyUnion) Or (pInfo.ty.kind = TyArena) Then
        argRegs(i) = aReg
        argIsPtr(i) = 1
        argTys(i) = pInfo.ty
      Else
        argRegs(i) = CgCoerceScalar(aReg, aTy, pInfo.ty)
        argIsPtr(i) = 0
        argTys(i) = pInfo.ty
      End If
    End If
  End For

  Dim retTy As TypeInfo = fs.retTy
  Dim resReg As Integer = 0
  If retTy.kind = TyNothing Then
    fprintf(cg_out, "  call void %%r%d(", fpReg)
  Else
    resReg = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ", resReg)
    CgEmitLlvmType(retTy)
    fprintf(cg_out, " %%r%d(", fpReg)
  End If
  For j = 0 To aCount - 1 Do
    If j > 0 Then
      fprintf(cg_out, ", ")
    End If
    If argIsPtr(j) = 1 Then
      fprintf(cg_out, "ptr %%r%d", argRegs(j))
    Else
      CgEmitLlvmType(argTys(j))
      fprintf(cg_out, " %%r%d", argRegs(j))
    End If
  End For
  fprintf(cg_out, ")\n")

  outTy = retTy
  If CgIsAggregate(retTy) Then
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAlloca(tmp, retTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(retTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d, align 8\n", resReg, tmp)
    Return tmp
  End If
  Return resReg
End Function
Public Function CgEmitIndirectCallOne(fpReg As Integer, fpTy As TypeInfo, argExpr As Integer, ByRef outTy As TypeInfo) As Integer
  Dim fs As CgFpSig = cg_fpSigs(fpTy.typeIdx)
  Dim pInfo As CgParamInfo = cg_fpParams(fs.paramStart)
  Dim argIsPtr As Integer = 0
  Dim aReg As Integer = 0
  If pInfo.isByRef = 1 Then
    ' v0.18.0: implicit ByRef binding — pass the argument's address.
    If g_nodes(argExpr).kind = NdVar Then
      CgArenaRecordEdge(cg_curFuncTag, cg_curFuncAux, g_nodes(argExpr).intVal, g_nodes(argExpr).lenVal, -1, 0)
    End If
    aReg = CgEmitByRefArg(argExpr)
    argIsPtr = 1
  Else
    Dim aTy As TypeInfo
    aReg = CgEmitExpr(argExpr, ByRef aTy)
    If (pInfo.ty.arrLen <> 0) Or (pInfo.ty.kind = TyStruct) Or (pInfo.ty.kind = TyUnion) Or (pInfo.ty.kind = TyArena) Then
      argIsPtr = 1
    Else
      aReg = CgCoerceScalar(aReg, aTy, pInfo.ty)
    End If
  End If

  Dim retTy As TypeInfo = fs.retTy
  Dim resReg As Integer = 0
  If retTy.kind = TyNothing Then
    fprintf(cg_out, "  call void %%r%d(", fpReg)
  Else
    resReg = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ", resReg)
    CgEmitLlvmType(retTy)
    fprintf(cg_out, " %%r%d(", fpReg)
  End If
  If argIsPtr = 1 Then
    fprintf(cg_out, "ptr %%r%d", aReg)
  Else
    CgEmitLlvmType(pInfo.ty)
    fprintf(cg_out, " %%r%d", aReg)
  End If
  fprintf(cg_out, ")\n")

  outTy = retTy
  If CgIsAggregate(retTy) Then
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAlloca(tmp, retTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(retTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d, align 8\n", resReg, tmp)
    Return tmp
  End If
  Return resReg
End Function
Public Sub CgEmitExternFpWrap(fnIdx As Integer)
  Dim fi As CgFuncInfo = cg_funcs(fnIdx)
  cg_reg = 1
  fprintf(cg_out, "define internal ")
  CgEmitLlvmType(fi.retTy)
  fprintf(cg_out, " @__vb_fp_wrap_")
  CgEmitSymName(fi.namePos, fi.nameLen, 0, 0)
  fprintf(cg_out, "(")
  For i = 0 To fi.paramCount - 1 Do
    If i > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(fi.paramStart + i))
    fprintf(cg_out, " %%p%d", i)
  End For
  fprintf(cg_out, ") {\nentry:\n")

  Dim argRegs(64), argIsParam(64), argCAbi(64), argCStruct(64) As Integer
  Dim argTys(64) As TypeInfo
  Dim emitArgCnt As Integer = 0

  For i = 0 To fi.paramCount - 1 Do
    Dim pInfo As CgParamInfo = cg_params(fi.paramStart + i)
    If (pInfo.isByRef = 0) And (pInfo.ty.kind = TyStruct) And (pInfo.ty.arrLen = 0) And (pInfo.ty.typeIdx >= 0) Then
      Dim t0 = 0, t1 = 0 As Integer
      Dim mode As Integer = CgClassifyCStruct(pInfo.ty.typeIdx, ByRef t0, ByRef t1)
      If mode = 1 Then
        Dim r0 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = load ", r0)
        CgEmitCAbiCode(t0, pInfo.ty.typeIdx)
        fprintf(cg_out, ", ptr %%p%d, align 4\n", i)
        argRegs(emitArgCnt) = r0
        argIsParam(emitArgCnt) = 0
        argCAbi(emitArgCnt) = t0
        argCStruct(emitArgCnt) = pInfo.ty.typeIdx
        emitArgCnt = emitArgCnt + 1
      Else
        If mode = 2 Then
          Dim r0 As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = load ", r0)
          CgEmitCAbiCode(t0, pInfo.ty.typeIdx)
          fprintf(cg_out, ", ptr %%p%d, align 4\n", i)
          Dim p1 As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%p%d, i64 8\n", p1, i)
          Dim r1 As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = load ", r1)
          CgEmitCAbiCode(t1, pInfo.ty.typeIdx)
          fprintf(cg_out, ", ptr %%r%d, align 4\n", p1)
          argRegs(emitArgCnt) = r0
          argIsParam(emitArgCnt) = 0
          argCAbi(emitArgCnt) = t0
          argCStruct(emitArgCnt) = pInfo.ty.typeIdx
          emitArgCnt = emitArgCnt + 1
          argRegs(emitArgCnt) = r1
          argIsParam(emitArgCnt) = 0
          argCAbi(emitArgCnt) = t1
          argCStruct(emitArgCnt) = pInfo.ty.typeIdx
          emitArgCnt = emitArgCnt + 1
        Else
          If mode = 3 Then
            Dim r0 As Integer = CgNextReg()
            Dim al As Integer = CgTypeAlign(pInfo.ty)
            fprintf(cg_out, "  %%r%d = load ", r0)
            CgEmitLlvmType(pInfo.ty)
            fprintf(cg_out, ", ptr %%p%d, align %d\n", i, al)
            argRegs(emitArgCnt) = r0
            argIsParam(emitArgCnt) = 0
            argCAbi(emitArgCnt) = 0
            argCStruct(emitArgCnt) = -1
            argTys(emitArgCnt) = pInfo.ty
            emitArgCnt = emitArgCnt + 1
          Else
            If mode = 4 Then
              Dim al As Integer = CgTypeAlign(pInfo.ty)
              Dim cpPtr As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = alloca ", cpPtr)
              CgEmitLlvmType(pInfo.ty)
              fprintf(cg_out, ", align %d\n", al)
              Dim cpVal As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = load ", cpVal)
              CgEmitLlvmType(pInfo.ty)
              fprintf(cg_out, ", ptr %%p%d, align %d\n", i, al)
              fprintf(cg_out, "  store ")
              CgEmitLlvmType(pInfo.ty)
              fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", cpVal, cpPtr, al)
              argRegs(emitArgCnt) = cpPtr
              argIsParam(emitArgCnt) = 0
              argCAbi(emitArgCnt) = 9
              argCStruct(emitArgCnt) = pInfo.ty.typeIdx
              emitArgCnt = emitArgCnt + 1
            Else
              argRegs(emitArgCnt) = i
              argIsParam(emitArgCnt) = 1
              argCAbi(emitArgCnt) = 8
              argCStruct(emitArgCnt) = pInfo.ty.typeIdx
              emitArgCnt = emitArgCnt + 1
            End If
          End If
        End If
      End If
    Else
      argRegs(emitArgCnt) = i
      argIsParam(emitArgCnt) = 1
      argCAbi(emitArgCnt) = 0
      argCStruct(emitArgCnt) = -1
      argTys(emitArgCnt) = pInfo.ty
      emitArgCnt = emitArgCnt + 1
    End If
  End For

  Dim resReg As Integer = 0
  If fi.retTy.kind = TyNothing Then
    fprintf(cg_out, "  call void @")
  Else
    resReg = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ", resReg)
    CgEmitExternRetType(fi.retTy)
    fprintf(cg_out, " @")
  End If
  If fi.aliasLen > 0 Then
    CgEmitSlice(fi.aliasPos, fi.aliasLen)
  Else
    CgEmitSymName(fi.namePos, fi.nameLen, 0, 0)
  End If
  fprintf(cg_out, "(")
  For j = 0 To emitArgCnt - 1 Do
    If j > 0 Then
      fprintf(cg_out, ", ")
    End If
    If argCAbi(j) > 0 Then
      CgEmitCAbiCode(argCAbi(j), argCStruct(j))
      If argIsParam(j) = 1 Then
        fprintf(cg_out, " %%p%d", argRegs(j))
      Else
        fprintf(cg_out, " %%r%d", argRegs(j))
      End If
    Else
      If argIsParam(j) = 1 Then
        CgEmitParamLlvmType(cg_params(fi.paramStart + argRegs(j)))
        fprintf(cg_out, " %%p%d", argRegs(j))
      Else
        CgEmitLlvmType(argTys(j))
        fprintf(cg_out, " %%r%d", argRegs(j))
      End If
    End If
  End For
  fprintf(cg_out, ")\n")

  If fi.retTy.kind = TyNothing Then
    fprintf(cg_out, "  ret void\n}\n\n")
    Return
  End If
  If (fi.retTy.kind = TyStruct) And (fi.retTy.arrLen = 0) And (fi.retTy.typeIdx >= 0) Then
    Dim rt0 = 0, rt1 = 0 As Integer
    Dim rmode As Integer = CgClassifyCStruct(fi.retTy.typeIdx, ByRef rt0, ByRef rt1)
    If (rmode = 1) Or (rmode = 2) Then
      Dim tmp As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = alloca ", tmp)
      CgEmitLlvmType(fi.retTy)
      fprintf(cg_out, ", align 8\n")
      If rmode = 1 Then
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt0, fi.retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", resReg, tmp)
      Else
        Dim e0 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = extractvalue ", e0)
        CgEmitExternRetType(fi.retTy)
        fprintf(cg_out, " %%r%d, 0\n", resReg)
        Dim e1 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = extractvalue ", e1)
        CgEmitExternRetType(fi.retTy)
        fprintf(cg_out, " %%r%d, 1\n", resReg)
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt0, fi.retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", e0, tmp)
        Dim p1 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%r%d, i64 8\n", p1, tmp)
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt1, fi.retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", e1, p1)
      End If
      Dim outVal As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load ", outVal)
      CgEmitLlvmType(fi.retTy)
      fprintf(cg_out, ", ptr %%r%d, align 8\n", tmp)
      fprintf(cg_out, "  ret ")
      CgEmitLlvmType(fi.retTy)
      fprintf(cg_out, " %%r%d\n}\n\n", outVal)
      Return
    End If
  End If
  fprintf(cg_out, "  ret ")
  CgEmitLlvmType(fi.retTy)
  fprintf(cg_out, " %%r%d\n}\n\n", resReg)
End Sub
Public Function CgEmitCall(id As Integer, ByRef outTy As TypeInfo) As Integer
  Dim nPos As Integer = g_nodes(id).intVal
  Dim nLen As Integer = g_nodes(id).lenVal
  Dim aStart As Integer = g_nodes(id).firstChild
  Dim aCount As Integer = g_nodes(id).childCount

  ' Builtin: IsNull(p)
  If SliceEqualsStr(nPos, nLen, "IsNull", 6) Then
    Dim a0 As Integer = g_nodes(g_kids(aStart)).left
    Dim pt As TypeInfo
    Dim pv As Integer = CgEmitExpr(a0, ByRef pt)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = icmp eq ptr %%r%d, null\n", r, pv)
    outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: Len(arr)
  If SliceEqualsStr(nPos, nLen, "Len", 3) Then
    Dim a0 As Integer = g_nodes(g_kids(aStart)).left
    Dim aty As TypeInfo
    Dim ind = 0, vol = 0 As Integer
    CgEmitLValuePtr(a0, ByRef aty, ByRef ind, ByRef vol)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, aty.arrLen)
    outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: ArenaCreate(cap)
  If SliceEqualsStr(nPos, nLen, "ArenaCreate", 11) Then
    cg_usesArena = 1
    CgArenaRecordSite(id, g_nodes(g_kids(aStart)).left)
    Dim capTy As TypeInfo
    Dim capReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart)).left, ByRef capTy)
    Dim cap64 As Integer = CgWidenToI64(capReg, capTy)
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAllocaRaw(tmp, "%struct.__vb_arena", 8)
    fprintf(cg_out, "  call void @__vb_arena_init_heap(ptr %%r%d, i64 %%r%d)\n", tmp, cap64)
    outTy = TypeInfo With ( kind = TyArena, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return tmp
  End If

  ' Builtin: ArenaFromBuffer(ByRef buf, cap)
  If SliceEqualsStr(nPos, nLen, "ArenaFromBuffer", 15) Then
    cg_usesArena = 1
    Dim bufPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim capTy As TypeInfo
    Dim capReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart + 1)).left, ByRef capTy)
    Dim cap64 As Integer = CgWidenToI64(capReg, capTy)
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAllocaRaw(tmp, "%struct.__vb_arena", 8)
    fprintf(cg_out, "  call void @__vb_arena_init_buf(ptr %%r%d, ptr %%r%d, i64 %%r%d)\n", tmp, bufPtr, cap64)
    outTy = TypeInfo With ( kind = TyArena, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return tmp
  End If

  ' Builtin: ArenaAllocBytes(ByRef a, bytes)
  If SliceEqualsStr(nPos, nLen, "ArenaAllocBytes", 15) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim bTy As TypeInfo
    Dim bReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart + 1)).left, ByRef bTy)
    Dim b64 As Integer = CgWidenToI64(bReg, bTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @__vb_arena_alloc(ptr %%r%d, i64 %%r%d)\n", r, aPtr, b64)
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: ArenaReset(ByRef a)
  If SliceEqualsStr(nPos, nLen, "ArenaReset", 10) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    fprintf(cg_out, "  call void @__vb_arena_reset(ptr %%r%d)\n", aPtr)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If

  ' Builtin: ArenaDestroy(ByRef a)
  If SliceEqualsStr(nPos, nLen, "ArenaDestroy", 12) Then
    cg_usesArena = 1
    Dim dArgExpr As Integer = g_nodes(g_kids(aStart)).left
    Dim dVarPos As Integer = 0, dVarLen As Integer = 0
    If g_nodes(dArgExpr).kind = NdVar Then
      dVarPos = g_nodes(dArgExpr).intVal
      dVarLen = g_nodes(dArgExpr).lenVal
    End If
    CgArenaRecordDestroy(id, dVarPos, dVarLen)
    Dim aPtr As Integer = CgEmitByRefArg(dArgExpr)
    fprintf(cg_out, "  call void @__vb_arena_destroy(ptr %%r%d)\n", aPtr)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If

  ' Builtins: ArenaUsed / ArenaMark / ArenaRemaining / ArenaCapacity
  If SliceEqualsStr(nPos, nLen, "ArenaUsed", 9) Or SliceEqualsStr(nPos, nLen, "ArenaMark", 9) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call i64 @__vb_arena_used(ptr %%r%d)\n", r, aPtr)
    outTy = TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaRemaining", 14) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call i64 @__vb_arena_remaining(ptr %%r%d)\n", r, aPtr)
    outTy = TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaCapacity", 13) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call i64 @__vb_arena_capacity(ptr %%r%d)\n", r, aPtr)
    outTy = TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaRewind", 11) Then
    cg_usesArena = 1
    Dim aPtr As Integer = CgEmitByRefArg(g_nodes(g_kids(aStart)).left)
    Dim mTy As TypeInfo
    Dim mReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart + 1)).left, ByRef mTy)
    Dim m64 As Integer = CgWidenToI64(mReg, mTy)
    fprintf(cg_out, "  call void @__vb_arena_rewind(ptr %%r%d, i64 %%r%d)\n", aPtr, m64)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If

  ' Builtin: HeapAllocBytes(bytes)
  If SliceEqualsStr(nPos, nLen, "HeapAllocBytes", 14) Then
    Dim bTy As TypeInfo
    Dim bReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart)).left, ByRef bTy)
    Dim b64 As Integer = CgWidenToI64(bReg, bTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 1, i64 %%r%d)\n", r, b64)
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: HeapFree(p)
  If SliceEqualsStr(nPos, nLen, "HeapFree", 8) Then
    Dim pTy As TypeInfo
    Dim pReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart)).left, ByRef pTy)
    fprintf(cg_out, "  call void @free(ptr %%r%d)\n", pReg)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If

  ' Builtin: Printf
  If CgBuiltinId(nPos, nLen) = 1 Then
    Dim argRegs(64) As Integer
    Dim argTys(64) As TypeInfo
    Dim i As Integer = 0
    While i < aCount Do
      Dim aNode As Integer = g_kids(aStart + i)
      Dim aTy As TypeInfo
      Dim aReg As Integer = CgEmitExpr(g_nodes(aNode).left, ByRef aTy)
      If i > 0 Then
        aReg = CgPromoteVariadic(aReg, ByRef aTy)
      End If
      argRegs(i) = aReg
      argTys(i) = aTy
      i = i + 1
    End While
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call i32 (ptr, ...) @printf(", r)
    Dim j As Integer = 0
    While j < aCount Do
      If j > 0 Then
        fprintf(cg_out, ", ")
      End If
      If CgIsAggregate(argTys(j)) Or (argTys(j).arrLen < 0) Then
        fprintf(cg_out, "ptr %%r%d", argRegs(j))
      Else
        CgEmitLlvmType(argTys(j))
        fprintf(cg_out, " %%r%d", argRegs(j))
      End If
      j = j + 1
    End While
    fprintf(cg_out, ")\n")
    If (CgPrintfLitEndsNewline(id, 1) = 1) And (cg_isFreestanding = 0) Then
      fprintf(cg_out, "  call i32 @fflush(ptr null)\n")
    End If
    outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: Calloc(n, sz)
  If CgBuiltinId(nPos, nLen) = 3 Then
    Dim nTy As TypeInfo
    Dim nReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart)).left, ByRef nTy)
    Dim n64 As Integer = CgWidenToI64(nReg, nTy)
    Dim szTy As TypeInfo
    Dim szReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart + 1)).left, ByRef szTy)
    Dim sz64 As Integer = CgWidenToI64(szReg, szTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 %%r%d, i64 %%r%d)\n", r, n64, sz64)
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Builtin: Realloc(p, sz)
  If CgBuiltinId(nPos, nLen) = 4 Then
    Dim pTy As TypeInfo
    Dim pReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart)).left, ByRef pTy)
    Dim szTy As TypeInfo
    Dim szReg As Integer = CgEmitExpr(g_nodes(g_kids(aStart + 1)).left, ByRef szTy)
    Dim sz64 As Integer = CgWidenToI64(szReg, szTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @realloc(ptr %%r%d, i64 %%r%d)\n", r, pReg, sz64)
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If

  ' Typed function pointer variable call: fp(args...)
  Dim fpVarTy As TypeInfo
  If CgLookupVar(nPos, nLen, ByRef fpVarTy) And (fpVarTy.arrLen = 0) And (fpVarTy.kind = TyFuncPtr) Then
    Dim tmpVar As Integer = NewNode(NdVar)
    g_nodes(tmpVar).intVal = nPos
    g_nodes(tmpVar).lenVal = nLen
    Dim loadedTy As TypeInfo
    Dim fpReg As Integer = CgEmitExpr(tmpVar, ByRef loadedTy)
    Return CgEmitIndirectCall(fpReg, loadedTy, aStart, aCount, 1, ByRef outTy)
  End If

  ' Positional struct constructor: StructName(arg0, arg1, ...)
  Dim ctorStructIdx As Integer = CgFindStruct(nPos, nLen)
  If ctorStructIdx >= 0 Then
    Dim sTy As TypeInfo With (
      kind = TyStruct,
      typeIdx = ctorStructIdx,
      arrLen = 0,
      namePos = nPos,
      nameLen = nLen
    )
    Dim slot As Integer = CgNextReg()
    CgEmitHoistedAlloca(slot, sTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(sTy)
    fprintf(cg_out, " zeroinitializer, ptr %%r%d, align 8\n", slot)
    Dim fst As Integer = cg_structs(ctorStructIdx).fieldStart
    For ci = 0 To aCount - 1 Do
      Dim fTy As TypeInfo = cg_fields(fst + ci).ty
      Dim aNode As Integer = g_kids(aStart + ci)
      Dim valTy As TypeInfo
      Dim valReg As Integer = CgEmitExpr(g_nodes(aNode).left, ByRef valTy)
      Dim fPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
      CgEmitLlvmType(sTy)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", slot, ci)
      CgEmitStoreTyped(fPtr, fTy, valReg, valTy)
    End For
    outTy = sTy
    Return slot
  End If

  ' User Function / Sub / ExternDecl / C runtime builtin / Unqualified Union variant constructor
  Dim fnIdx As Integer = CgFindFunc(nPos, nLen)
  If fnIdx < 0 Then
    Dim uuIdx = -1, uvIdx = -1 As Integer
    If CgFindUnqualUnionVariant(nPos, nLen, ByRef uuIdx, ByRef uvIdx) Then
      Dim uArgs(64) As Integer
      For uai = 0 To aCount - 1 Do
        uArgs(uai) = g_nodes(g_kids(aStart + uai)).left
      End For
      Return CgEmitUnionConstruct(uuIdx, uvIdx, uArgs, aCount, ByRef outTy)
    End If
  End If
  Dim isExternFn As Boolean = (fnIdx >= 0) And (cg_funcs(fnIdx).isExtern = 1)
  If isExternFn And (nLen >= 8) And SliceEqualsStr(nPos, 8, "pthread_", 8) Then
    cg_usesAsync = 1
  End If

  ' Resolve return type / builtin id before emitting args (builtin C signatures may need i64 widening)
  Dim retTy As TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  Dim isVar As Integer = 0
  Dim cBuiltin As Integer = 0
  Dim wLongTy As TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  If fnIdx >= 0 Then
    retTy = cg_funcs(fnIdx).retTy
    isVar = cg_funcs(fnIdx).isVariadic
  Else
    Dim bid As Integer = CgBuiltinId(nPos, nLen)
    If bid <> 0 Then
      cBuiltin = bid
      If (bid = 2) Or (bid = 3) Or (bid = 4) Or (bid = 6) Or (bid = 16) Then
        retTy.kind = TyPointer
      End If
      If bid = 5 Then
        retTy.kind = TyNothing
      End If
      If (bid = 7) Or (bid = 8) Or (bid = 9) Or (bid = 10) Or (bid = 14) Then
        retTy.kind = TyInt
      End If
      If (bid <> 2) And (bid <> 3) And (bid <> 4) And (bid <> 5) And (bid <> 6) And (bid <> 7) And (bid <> 8) And (bid <> 9) And (bid <> 10) And (bid <> 14) And (bid <> 16) Then
        retTy.kind = TyLong
      End If
    End If
  End If
  Dim argRegs(64) As Integer
  Dim argTys(64) As TypeInfo
  Dim argIsPtr(64) As Integer
  Dim argCAbi(64) As Integer
  Dim argCStruct(64) As Integer
  Dim emitArgCnt As Integer = 0

  For i = 0 To aCount - 1 Do
    Dim aNode As Integer = g_kids(aStart + i)
    Dim isByRef As Integer = g_nodes(aNode).op
    Dim exprId As Integer = g_nodes(aNode).left
    If isByRef = 1 Then
      ' Arena ownership tracking: record the ByRef pass so --arena-strict can
      ' resolve whether the chain reaches a destroy/escape at a leaf. Known
      ' user callees only (extern = C borrow; builtins never reach here).
      If (fnIdx >= 0) And (Not isExternFn) And (i < cg_funcs(fnIdx).paramCount) And (g_nodes(exprId).kind = NdVar) Then
        CgArenaRecordEdge(cg_curFuncTag, cg_curFuncAux, g_nodes(exprId).intVal, g_nodes(exprId).lenVal, fnIdx, i)
      End If
      argRegs(emitArgCnt) = CgEmitByRefArg(exprId)
      argIsPtr(emitArgCnt) = 1
      argCAbi(emitArgCnt) = 0
      argCStruct(emitArgCnt) = -1
      argTys(emitArgCnt) = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      emitArgCnt = emitArgCnt + 1
    Else
      Dim aTy As TypeInfo
      Dim aReg As Integer = CgEmitExpr(exprId, ByRef aTy)
      If (fnIdx >= 0) And (i < cg_funcs(fnIdx).paramCount) Then
        Dim pInfo As CgParamInfo = cg_params(cg_funcs(fnIdx).paramStart + i)
        If isExternFn And (pInfo.isByRef = 0) And (pInfo.ty.kind = TyStruct) And (pInfo.ty.arrLen = 0) And (pInfo.ty.typeIdx >= 0) Then
          Dim t0 As Integer = 0
          Dim t1 As Integer = 0
          Dim mode As Integer = CgClassifyCStruct(pInfo.ty.typeIdx, ByRef t0, ByRef t1)
          If mode = 1 Then
            Dim r0 As Integer = CgNextReg()
            fprintf(cg_out, "  %%r%d = load ", r0)
            CgEmitCAbiCode(t0, pInfo.ty.typeIdx)
            fprintf(cg_out, ", ptr %%r%d, align 4\n", aReg)
            argRegs(emitArgCnt) = r0
            argIsPtr(emitArgCnt) = 0
            argCAbi(emitArgCnt) = t0
            argCStruct(emitArgCnt) = pInfo.ty.typeIdx
            emitArgCnt = emitArgCnt + 1
          Else
            If mode = 2 Then
              Dim r0 As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = load ", r0)
              CgEmitCAbiCode(t0, pInfo.ty.typeIdx)
              fprintf(cg_out, ", ptr %%r%d, align 4\n", aReg)
              Dim p1 As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%r%d, i64 8\n", p1, aReg)
              Dim r1 As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = load ", r1)
              CgEmitCAbiCode(t1, pInfo.ty.typeIdx)
              fprintf(cg_out, ", ptr %%r%d, align 4\n", p1)
              argRegs(emitArgCnt) = r0
              argIsPtr(emitArgCnt) = 0
              argCAbi(emitArgCnt) = t0
              argCStruct(emitArgCnt) = pInfo.ty.typeIdx
              emitArgCnt = emitArgCnt + 1
              argRegs(emitArgCnt) = r1
              argIsPtr(emitArgCnt) = 0
              argCAbi(emitArgCnt) = t1
              argCStruct(emitArgCnt) = pInfo.ty.typeIdx
              emitArgCnt = emitArgCnt + 1
            Else
              If mode = 3 Then
                Dim r0 As Integer = CgNextReg()
                Dim al As Integer = CgTypeAlign(pInfo.ty)
                fprintf(cg_out, "  %%r%d = load ", r0)
                CgEmitLlvmType(pInfo.ty)
                fprintf(cg_out, ", ptr %%r%d, align %d\n", aReg, al)
                argRegs(emitArgCnt) = r0
                argIsPtr(emitArgCnt) = 0
                argCAbi(emitArgCnt) = 0
                argCStruct(emitArgCnt) = -1
                argTys(emitArgCnt) = pInfo.ty
                emitArgCnt = emitArgCnt + 1
              Else
                If mode = 4 Then
                  Dim al As Integer = CgTypeAlign(pInfo.ty)
                  Dim cpPtr As Integer = CgNextReg()
                  CgEmitHoistedAlloca(cpPtr, pInfo.ty, al)
                  Dim cpVal As Integer = CgNextReg()
                  fprintf(cg_out, "  %%r%d = load ", cpVal)
                  CgEmitLlvmType(pInfo.ty)
                  fprintf(cg_out, ", ptr %%r%d, align %d\n", aReg, al)
                  fprintf(cg_out, "  store ")
                  CgEmitLlvmType(pInfo.ty)
                  fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", cpVal, cpPtr, al)
                  argRegs(emitArgCnt) = cpPtr
                  argIsPtr(emitArgCnt) = 0
                  argCAbi(emitArgCnt) = 9
                  argCStruct(emitArgCnt) = pInfo.ty.typeIdx
                  emitArgCnt = emitArgCnt + 1
                Else
                  argRegs(emitArgCnt) = aReg
                  argIsPtr(emitArgCnt) = 0
                  argCAbi(emitArgCnt) = 8
                  argCStruct(emitArgCnt) = pInfo.ty.typeIdx
                  emitArgCnt = emitArgCnt + 1
                End If
              End If
            End If
          End If
        Else
          If (pInfo.ty.arrLen <> 0) Or (pInfo.ty.kind = TyStruct) Or (pInfo.ty.kind = TyUnion) Or (pInfo.ty.kind = TyArena) Then
            argRegs(emitArgCnt) = aReg
            argIsPtr(emitArgCnt) = 1
            argCAbi(emitArgCnt) = 0
            argCStruct(emitArgCnt) = -1
            argTys(emitArgCnt) = pInfo.ty
            emitArgCnt = emitArgCnt + 1
          Else
            argRegs(emitArgCnt) = CgCoerceScalar(aReg, aTy, pInfo.ty)
            argIsPtr(emitArgCnt) = 0
            argCAbi(emitArgCnt) = 0
            argCStruct(emitArgCnt) = -1
            argTys(emitArgCnt) = pInfo.ty
            emitArgCnt = emitArgCnt + 1
          End If
        End If
      Else
        If (fnIdx >= 0) And (cg_funcs(fnIdx).isVariadic = 1) Then
          aReg = CgPromoteVariadic(aReg, ByRef aTy)
        End If
        If (cBuiltin > 0) And (CgIntBits(aTy.kind) > 0) And (aTy.arrLen = 0) Then
          If ((cBuiltin = 10) And (i = 1)) Or ((cBuiltin = 12) And ((i = 1) Or (i = 2))) Or ((cBuiltin = 13) And ((i = 1) Or (i = 2))) Then
            aReg = CgWidenToI64(aReg, aTy)
            aTy = wLongTy
          End If
        End If
        argRegs(emitArgCnt) = aReg
        If CgIsAggregate(aTy) Or (aTy.arrLen < 0) Then
          argIsPtr(emitArgCnt) = 1
        Else
          argIsPtr(emitArgCnt) = 0
        End If
        argCAbi(emitArgCnt) = 0
        argCStruct(emitArgCnt) = -1
        argTys(emitArgCnt) = aTy
        emitArgCnt = emitArgCnt + 1
      End If
    End If
  End For

  Dim resReg As Integer = 0
  If retTy.kind = TyNothing Then
    fprintf(cg_out, "  call void")
  Else
    resReg = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ", resReg)
    If isExternFn Then
      CgEmitExternRetType(retTy)
    Else
      CgEmitLlvmType(retTy)
    End If
  End If

  If (fnIdx >= 0) And (isVar = 1) Then
    fprintf(cg_out, " (")
    For pi = 0 To cg_funcs(fnIdx).paramCount - 1 Do
      If pi > 0 Then
        fprintf(cg_out, ", ")
      End If
      If isExternFn Then
        CgEmitExternParamType(cg_params(cg_funcs(fnIdx).paramStart + pi))
      Else
        CgEmitParamLlvmType(cg_params(cg_funcs(fnIdx).paramStart + pi))
      End If
    End For
    If cg_funcs(fnIdx).paramCount > 0 Then
      fprintf(cg_out, ", ...")
    Else
      fprintf(cg_out, "...")
    End If
    fprintf(cg_out, ")")
  End If

  fprintf(cg_out, " @")
  If fnIdx >= 0 Then
    If cg_funcs(fnIdx).aliasLen > 0 Then
      CgEmitSlice(cg_funcs(fnIdx).aliasPos, cg_funcs(fnIdx).aliasLen)
    Else
      CgEmitSymName(nPos, nLen, cg_funcs(fnIdx).modId, cg_funcs(fnIdx).isPrivate)
    End If
  Else
    Match cBuiltin With
      Case 1 Then fprintf(cg_out, "printf")
      Case 2 Then fprintf(cg_out, "malloc")
      Case 3 Then fprintf(cg_out, "calloc")
      Case 4 Then fprintf(cg_out, "realloc")
      Case 5 Then fprintf(cg_out, "free")
      Case 6 Then fprintf(cg_out, "fopen")
      Case 7 Then fprintf(cg_out, "getc")
      Case 8 Then fprintf(cg_out, "putc")
      Case 9 Then fprintf(cg_out, "fclose")
      Case 10 Then fprintf(cg_out, "fseek")
      Case 11 Then fprintf(cg_out, "ftell")
      Case 12 Then fprintf(cg_out, "fread")
      Case 13 Then fprintf(cg_out, "fwrite")
      Case 14 Then fprintf(cg_out, "remove")
      Case 15 Then fprintf(cg_out, "strlen")
      Case 16 Then fprintf(cg_out, "getenv")
      Case _ Then CgEmitSlice(nPos, nLen)
    End Match
  End If
  fprintf(cg_out, "(")
  For j = 0 To emitArgCnt - 1 Do
    If j > 0 Then
      fprintf(cg_out, ", ")
    End If
    If argCAbi(j) > 0 Then
      CgEmitCAbiCode(argCAbi(j), argCStruct(j))
      fprintf(cg_out, " %%r%d", argRegs(j))
    Else
      If argIsPtr(j) = 1 Then
        fprintf(cg_out, "ptr %%r%d", argRegs(j))
      Else
        CgEmitLlvmType(argTys(j))
        fprintf(cg_out, " %%r%d", argRegs(j))
      End If
    End If
  End For
  fprintf(cg_out, ")\n")

  ' v0.18.3 @not-tail-call: a volatile store/load round-trip of the result
  ' keeps this call out of tail position, so clang -O2 cannot fold it into a
  ' tail call (arm64 Darwin miscompiles tail calls into variadic libc
  ' functions like open()). Void and aggregate results carry no scalar to
  ' barrier; tagged prototypes are scalar fd-level libc calls in practice.
  If isExternFn And (cg_funcs(fnIdx).notTailCall = 1) And (retTy.kind <> TyNothing) And (Not CgIsAggregate(retTy)) Then
    Dim ntcSlot As Integer = CgNextReg()
    CgEmitHoistedAlloca(ntcSlot, retTy, 8)
    fprintf(cg_out, "  store volatile ")
    CgEmitExternRetType(retTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d\n", resReg, ntcSlot)
    Dim ntcRes As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = load volatile ", ntcRes)
    CgEmitExternRetType(retTy)
    fprintf(cg_out, ", ptr %%r%d\n", ntcSlot)
    resReg = ntcRes
  End If

  outTy = retTy
  If CgIsAggregate(retTy) Then
    Dim tmp As Integer = CgNextReg()
    CgEmitHoistedAlloca(tmp, retTy, 8)
    If isExternFn And (retTy.kind = TyStruct) And (retTy.arrLen = 0) And (retTy.typeIdx >= 0) Then
      Dim rt0 As Integer = 0
      Dim rt1 As Integer = 0
      Dim rmode As Integer = CgClassifyCStruct(retTy.typeIdx, ByRef rt0, ByRef rt1)
      If rmode = 1 Then
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt0, retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", resReg, tmp)
        Return tmp
      End If
      If rmode = 2 Then
        Dim e0 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = extractvalue ", e0)
        CgEmitExternRetType(retTy)
        fprintf(cg_out, " %%r%d, 0\n", resReg)
        Dim e1 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = extractvalue ", e1)
        CgEmitExternRetType(retTy)
        fprintf(cg_out, " %%r%d, 1\n", resReg)
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt0, retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", e0, tmp)
        Dim p1 As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%r%d, i64 8\n", p1, tmp)
        fprintf(cg_out, "  store ")
        CgEmitCAbiCode(rt1, retTy.typeIdx)
        fprintf(cg_out, " %%r%d, ptr %%r%d, align 4\n", e1, p1)
        Return tmp
      End If
    End If
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(retTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d, align 8\n", resReg, tmp)
    Return tmp
  End If
  Return resReg
End Function
Public Function CgEmitOpCall1(opIdx As Integer, v1 As Integer, t1 As TypeInfo, ByRef outTy As TypeInfo) As Integer
  Dim oi As CgOpInfo = cg_ops(opIdx)
  Dim p0 As CgParamInfo = cg_params(oi.paramStart)
  Dim a0Reg As Integer = v1
  Dim a0IsPtr As Integer = 0
  If (p0.ty.arrLen <> 0) Or (p0.ty.kind = TyStruct) Or (p0.ty.kind = TyUnion) Or (p0.ty.kind = TyArena) Then
    a0IsPtr = 1
  Else
    a0Reg = CgCoerceScalar(v1, t1, p0.ty)
  End If
  Dim resReg As Integer = CgNextReg()
  fprintf(cg_out, "  %%r%d = call ", resReg)
  CgEmitLlvmType(oi.retTy)
  fprintf(cg_out, " @")
  CgEmitOpSymName(opIdx)
  fprintf(cg_out, "(")
  If a0IsPtr = 1 Then
    fprintf(cg_out, "ptr %%r%d)\n", a0Reg)
  Else
    CgEmitLlvmType(p0.ty)
    fprintf(cg_out, " %%r%d)\n", a0Reg)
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
