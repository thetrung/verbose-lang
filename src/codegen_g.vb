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
Public Function CgEmitIndirectCall(fpReg As Integer, fpTy As TypeInfo, aStart, aCount, argsAreNdArg As Integer, ByRef outTy As TypeInfo) As Integer
  Dim fs As CgFpSig = cg_fpSigs(fpTy.typeIdx)
  Dim argRegs(64) As Integer
  Dim argTys(64) As TypeInfo
  Dim argIsPtr(64) As Integer

  For i = 0 To aCount - 1 Do
    Dim kid As Integer = g_kids(aStart + i)
    Dim isByRef As Integer = 0
    Dim exprId As Integer = kid
    If argsAreNdArg = 1 Then
      isByRef = g_nodes(kid).op
      exprId = g_nodes(kid).left
    End If
    Dim pInfo As CgParamInfo = cg_fpParams(fs.paramStart + i)
    If isByRef = 1 Then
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
  Dim aTy As TypeInfo
  Dim aReg As Integer = CgEmitExpr(argExpr, ByRef aTy)
  Dim argIsPtr As Integer = 0
  If (pInfo.ty.arrLen <> 0) Or (pInfo.ty.kind = TyStruct) Or (pInfo.ty.kind = TyUnion) Or (pInfo.ty.kind = TyArena) Then
    argIsPtr = 1
  Else
    aReg = CgCoerceScalar(aReg, aTy, pInfo.ty)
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
  CgEmitSymName(fi.namePos, fi.nameLen, 0, 0)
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
