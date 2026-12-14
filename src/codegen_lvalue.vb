Public Function CgCoerceScalar(valReg As Integer, fromTy As TypeInfo, toTy As TypeInfo) As Integer
  If (toTy.kind = TyPointer) Or (toTy.kind = TyTask) Or (toTy.kind = TyFuncPtr) Or (toTy.arrLen < 0) Then
    If (fromTy.kind = TyPointer) Or (fromTy.kind = TyTask) Or (fromTy.kind = TyFuncPtr) Or (fromTy.arrLen <> 0) Or (fromTy.kind = TyStruct) Or (fromTy.kind = TyUnion) Or (fromTy.kind = TyArena) Then
      Return valReg
    End If
    Dim fb As Integer = CgIntBits(fromTy.kind)
    If fb > 0 Then
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = inttoptr i%d %%r%d to ptr\n", r, fb, valReg)
      Return r
    End If
    Return valReg
  End If

  If (fromTy.kind = TyDouble) And (toTy.kind = TySingle) Then
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = fptrunc double %%r%d to float\n", r, valReg)
    Return r
  End If
  If (fromTy.kind = TySingle) And (toTy.kind = TyDouble) Then
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = fpext float %%r%d to double\n", r, valReg)
    Return r
  End If

  Dim fromBits As Integer = CgIntBits(fromTy.kind)
  Dim toBits As Integer = CgIntBits(toTy.kind)
  If (fromBits > 0) And CgIsFloat(toTy.kind) Then
    Dim r As Integer = CgNextReg()
    If CgIsUnsignedKind(fromTy.kind) Then
      fprintf(cg_out, "  %%r%d = uitofp i%d %%r%d to ", r, fromBits, valReg)
    Else
      fprintf(cg_out, "  %%r%d = sitofp i%d %%r%d to ", r, fromBits, valReg)
    End If
    CgEmitLlvmType(toTy)
    fprintf(cg_out, "\n")
    Return r
  End If
  If CgIsFloat(fromTy.kind) And (toBits > 0) Then
    If toBits < 32 Then
      Dim tmp As Integer = CgNextReg()
      If CgIsUnsignedKind(toTy.kind) Then
        fprintf(cg_out, "  %%r%d = fptoui ", tmp)
      Else
        fprintf(cg_out, "  %%r%d = fptosi ", tmp)
      End If
      CgEmitLlvmType(fromTy)
      fprintf(cg_out, " %%r%d to i32\n", valReg)
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = trunc i32 %%r%d to i%d\n", r, tmp, toBits)
      Return r
    End If
    Dim r As Integer = CgNextReg()
    If CgIsUnsignedKind(toTy.kind) Then
      fprintf(cg_out, "  %%r%d = fptoui ", r)
    Else
      fprintf(cg_out, "  %%r%d = fptosi ", r)
    End If
    CgEmitLlvmType(fromTy)
    fprintf(cg_out, " %%r%d to i%d\n", valReg, toBits)
    Return r
  End If

  If (fromBits > 0) And (toBits > 0) And (fromBits <> toBits) Then
    Dim r As Integer = CgNextReg()
    If toBits > fromBits Then
      If CgIsUnsignedKind(fromTy.kind) Then
        fprintf(cg_out, "  %%r%d = zext i%d %%r%d to i%d\n", r, fromBits, valReg, toBits)
      Else
        fprintf(cg_out, "  %%r%d = sext i%d %%r%d to i%d\n", r, fromBits, valReg, toBits)
      End If
    Else
      fprintf(cg_out, "  %%r%d = trunc i%d %%r%d to i%d\n", r, fromBits, valReg, toBits)
    End If
    Return r
  End If
  Return valReg
End Function
Public Function CgWidenToI64(valReg As Integer, fromTy As TypeInfo) As Integer
  Dim longTy As TypeInfo With ( kind = TyLong, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  Return CgCoerceScalar(valReg, fromTy, longTy)
End Function
Public Function CgPromoteVariadic(aReg As Integer, ByRef aTy As TypeInfo) As Integer
  If aTy.arrLen <> 0 Then
    Return aReg
  End If
  If aTy.kind = TySingle Then
    Dim dblTy As TypeInfo With ( kind = TyDouble, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim r As Integer = CgCoerceScalar(aReg, aTy, dblTy)
    aTy = dblTy
    Return r
  End If
  If aTy.kind = TyBoolean Then
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = zext i1 %%r%d to i32\n", r, aReg)
    aTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If (aTy.kind = TyByte) Or (aTy.kind = TyShort) Or (aTy.kind = TyUByte) Or (aTy.kind = TyUShort) Then
    Dim intTy As TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim r As Integer = CgCoerceScalar(aReg, aTy, intTy)
    aTy = intTy
    Return r
  End If
  Return aReg
End Function
Public Sub CgEmitStoreTypedEx(dstPtrReg As Integer, dstTy As TypeInfo, valReg As Integer, valTy As TypeInfo, isVol As Integer)
  If CgIsAggregate(dstTy) Then
    Dim sz As Integer = CgTypeSize(dstTy)
    Dim al As Integer = CgTypeAlign(dstTy)
    If isVol = 1 Then
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 true)\n", al, dstPtrReg, al, valReg, sz)
    Else
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", al, dstPtrReg, al, valReg, sz)
    End If
    Return
  End If
  Dim coerced As Integer = CgCoerceScalar(valReg, valTy, dstTy)
  Dim align As Integer = CgTypeAlign(dstTy)
  If isVol = 1 Then
    fprintf(cg_out, "  store volatile ")
  Else
    fprintf(cg_out, "  store ")
  End If
  CgEmitLlvmType(dstTy)
  fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", coerced, dstPtrReg, align)
End Sub
Public Sub CgEmitStoreTyped(dstPtrReg As Integer, dstTy As TypeInfo, valReg As Integer, valTy As TypeInfo)
  CgEmitStoreTypedEx(dstPtrReg, dstTy, valReg, valTy, 0)
End Sub
Public Function CgIsVarIndexCall(id As Integer) As Boolean
  If (g_nodes(id).kind <> NdCall) Or (g_nodes(id).childCount <> 1) Then
    Return False
  End If
  Dim argNode As Integer = g_kids(g_nodes(id).firstChild)
  If g_nodes(argNode).op <> 0 Then
    Return False
  End If
  Dim pos As Integer = g_nodes(id).intVal
  Dim slen As Integer = g_nodes(id).lenVal
  Dim lIdx As Integer = CgFindLocal(pos, slen)
  If lIdx >= 0 Then
    Return (cg_locals(lIdx).ty.arrLen <> 0) Or (cg_locals(lIdx).ty.kind = TyPointer)
  End If
  Dim gIdx As Integer = CgFindGlobal(pos, slen)
  If gIdx >= 0 Then
    Return (cg_globals(gIdx).ty.arrLen <> 0) Or (cg_globals(gIdx).ty.kind = TyPointer)
  End If
  Return False
End Function
Public Function CgEmitLValuePtr(id As Integer, ByRef outTy As TypeInfo, ByRef outIsIndirect, outIsVolatile As Integer) As Integer
  outIsIndirect = 0
  outIsVolatile = 0
  Dim k As Integer = g_nodes(id).kind

  If k = NdWithTarget Then
    outTy = cg_withTys(cg_withDepth - 1)
    outIsIndirect = 0
    outIsVolatile = cg_withVols(cg_withDepth - 1)
    Return cg_withPtrs(cg_withDepth - 1)
  End If

  If k = NdVar Then
    Dim pos As Integer = g_nodes(id).intVal
    Dim slen As Integer = g_nodes(id).lenVal
    Dim lIdx As Integer = CgFindLocal(pos, slen)
    If lIdx >= 0 Then
      outTy = cg_locals(lIdx).ty
      outIsIndirect = cg_locals(lIdx).isIndirect
      outIsVolatile = cg_locals(lIdx).isVolatile
      If cg_locals(lIdx).staticPlusOne > 0 Then
        Dim r As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr i8, ptr @__vb_static_%d, i64 0\n", r, cg_locals(lIdx).staticPlusOne - 1)
        Return r
      End If
      Dim sr As Integer = cg_locals(lIdx).slotReg
      If sr < 0 Then
        Dim pIdx As Integer = -(sr + 1)
        Dim r As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = getelementptr i8, ptr %%p%d, i64 0\n", r, pIdx)
        Return r
      End If
      Return sr
    End If
    Dim gIdx As Integer = CgFindGlobal(pos, slen)
    If gIdx >= 0 Then
      outTy = cg_globals(gIdx).ty
      outIsVolatile = cg_globals(gIdx).isVolatile
      If outTy.arrLen < 0 Then
        outIsIndirect = 1
      End If
      If cg_globals(gIdx).hasFixedAddr = 1 Then
        Dim r As Integer = CgNextReg()
        If cg_ptrSize = 4 Then
          fprintf(cg_out, "  %%r%d = inttoptr i32 %llu to ptr\n", r, cg_globals(gIdx).fixedAddr)
        Else
          fprintf(cg_out, "  %%r%d = inttoptr i64 %llu to ptr\n", r, cg_globals(gIdx).fixedAddr)
        End If
        Return r
      End If
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr i8, ptr @", r)
      CgEmitSymName(pos, slen, cg_globals(gIdx).modId, cg_globals(gIdx).isPrivate)
      fprintf(cg_out, ", i64 0\n")
      Return r
    End If
    Printf(MSG_CG_UNDEF_VAR)
    Return 0
  End If

  If k = NdFieldAccess Then
    Dim baseTy As TypeInfo
    Dim baseInd = 0, baseVol = 0 As Integer
    Dim basePtr As Integer = CgEmitLValuePtr(g_nodes(id).left, ByRef baseTy, ByRef baseInd, ByRef baseVol)
    Dim fTy As TypeInfo
    Dim fIdx As Integer = CgFindStructField(baseTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds ", r)
    CgEmitBaseLlvmType(baseTy.kind, baseTy.typeIdx, baseTy.namePos, baseTy.nameLen)
    fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", basePtr, fIdx)
    outTy = fTy
    outIsVolatile = baseVol
    Return r
  End If

  If (k = NdIndexAccess) Or CgIsVarIndexCall(id) Then
    Dim baseNode As Integer = -1
    Dim idxNode As Integer = -1
    If k = NdIndexAccess Then
      baseNode = g_nodes(id).left
      idxNode = g_nodes(id).right
    Else
      Dim argNode As Integer = g_kids(g_nodes(id).firstChild)
      idxNode = g_nodes(argNode).left
      baseNode = NewNode(NdVar)
      g_nodes(baseNode).intVal = g_nodes(id).intVal
      g_nodes(baseNode).lenVal = g_nodes(id).lenVal
    End If

    Dim idxTy As TypeInfo
    Dim idxReg As Integer = CgEmitExpr(idxNode, ByRef idxTy)
    Dim idx64 As Integer = CgWidenToI64(idxReg, idxTy)

    Dim baseTy As TypeInfo
    Dim baseInd = 0, baseVol = 0 As Integer
    Dim basePtr As Integer = CgEmitLValuePtr(baseNode, ByRef baseTy, ByRef baseInd, ByRef baseVol)
    outIsVolatile = baseVol

    If baseTy.arrLen > 0 Then
      CgEmitBoundsCheck(idx64, baseTy.arrLen)
      Dim elemTy As TypeInfo = CgElemType(baseTy)
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", r)
      CgEmitLlvmType(baseTy)
      fprintf(cg_out, ", ptr %%r%d, i64 0, i64 %%r%d\n", basePtr, idx64)
      outTy = elemTy
      Return r
    End If

    If baseTy.arrLen < 0 Then
      Dim rawPtr As Integer = basePtr
      If baseInd = 1 Then
        rawPtr = CgNextReg()
        fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", rawPtr, basePtr, cg_ptrAlign)
      End If
      Dim elemTy As TypeInfo = CgElemType(baseTy)
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", r)
      CgEmitLlvmType(elemTy)
      fprintf(cg_out, ", ptr %%r%d, i64 %%r%d\n", rawPtr, idx64)
      outTy = elemTy
      Return r
    End If

    If baseTy.kind = TyPointer Then
      Dim rawPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", rawPtr, basePtr, cg_ptrAlign)
      Dim r As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr %%r%d, i64 %%r%d\n", r, rawPtr, idx64)
      outTy = TypeInfo With ( kind = TyByte, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return r
    End If
  End If

  Printf(MSG_CG_INVALID_LVAL)
  Return 0
End Function
Public Function CgLookupVar(pos, slen As Integer, ByRef outTy As TypeInfo) As Boolean
  Dim li As Integer = CgFindLocal(pos, slen)
  If li >= 0 Then
    outTy = cg_locals(li).ty
    Return True
  End If
  Dim gi As Integer = CgFindGlobal(pos, slen)
  If gi >= 0 Then
    outTy = cg_globals(gi).ty
    Return True
  End If
  Return False
End Function
Public Function CgPeekExprType(id As Integer, ByRef outTy As TypeInfo) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdVar Then
    Return CgLookupVar(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef outTy)
  End If
  If k = NdWithTarget Then
    If cg_withDepth > 0 Then
      outTy = cg_withTys(cg_withDepth - 1)
      Return True
    End If
    Return False
  End If
  If k = NdFieldAccess Then
    Dim bTy As TypeInfo
    If CgPeekExprType(g_nodes(id).left, ByRef bTy) And (bTy.arrLen = 0) And (bTy.kind = TyStruct) And (bTy.typeIdx >= 0) Then
      Return CgFindStructField(bTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef outTy) >= 0
    End If
    Return False
  End If
  If k = NdIndexAccess Then
    Dim bTy As TypeInfo
    If CgPeekExprType(g_nodes(id).left, ByRef bTy) Then
      If bTy.arrLen <> 0 Then
        outTy = CgElemType(bTy)
        Return True
      End If
      If (bTy.kind = TyFuncPtr) And (bTy.typeIdx >= 0) Then
        outTy = cg_fpSigs(bTy.typeIdx).retTy
        Return True
      End If
    End If
    Return False
  End If
  If k = NdIndirectCall Then
    Dim cTy As TypeInfo
    If CgPeekExprType(g_nodes(id).left, ByRef cTy) And (cTy.arrLen = 0) And (cTy.kind = TyFuncPtr) And (cTy.typeIdx >= 0) Then
      outTy = cg_fpSigs(cTy.typeIdx).retTy
      Return True
    End If
    Return False
  End If
  If k = NdUnionInit Then
    Dim bTy As TypeInfo
    If CgPeekExprType(g_nodes(id).left, ByRef bTy) And (bTy.arrLen = 0) And (bTy.kind = TyStruct) And (bTy.typeIdx >= 0) Then
      Dim fTy As TypeInfo
      If (CgFindStructField(bTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy) >= 0) And (fTy.arrLen = 0) And (fTy.kind = TyFuncPtr) And (fTy.typeIdx >= 0) Then
        outTy = cg_fpSigs(fTy.typeIdx).retTy
        Return True
      End If
    End If
    Return False
  End If
  If k = NdCall Then
    Dim nPos = g_nodes(id).intVal, nLen = g_nodes(id).lenVal As Integer
    Dim vTy As TypeInfo
    If CgLookupVar(nPos, nLen, ByRef vTy) Then
      If (vTy.arrLen = 0) And (vTy.kind = TyFuncPtr) And (vTy.typeIdx >= 0) Then
        outTy = cg_fpSigs(vTy.typeIdx).retTy
        Return True
      End If
      If (vTy.arrLen <> 0) And (g_nodes(id).childCount = 1) Then
        outTy = CgElemType(vTy)
        Return True
      End If
    End If
    Dim fIdx As Integer = CgFindFunc(nPos, nLen)
    If fIdx >= 0 Then
      outTy = cg_funcs(fIdx).retTy
      Return True
    End If
    Return False
  End If
  If k = NdAddressOf Then
    Dim tgt As Integer = g_nodes(id).left
    If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
      Dim dummy As TypeInfo
      If Not CgLookupVar(g_nodes(tgt).intVal, g_nodes(tgt).lenVal, ByRef dummy) Then
        Dim fIdx As Integer = CgFindFunc(g_nodes(tgt).intVal, g_nodes(tgt).lenVal)
        If (fIdx >= 0) And (cg_funcs(fIdx).isVariadic = 0) Then
          outTy = TypeInfo With ( kind = TyFuncPtr, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
          Return True
        End If
      End If
    End If
    Return False
  End If
  If k = NdAwait Then
    Dim tTy As TypeInfo
    If CgPeekExprType(g_nodes(id).left, ByRef tTy) And (tTy.kind = TyTask) Then
      outTy = TypeInfo With ( kind = tTy.innerKind, typeIdx = tTy.typeIdx, arrLen = 0, namePos = tTy.namePos, nameLen = tTy.nameLen )
      Return True
    End If
    Return False
  End If
  Return False
End Function
Public Function CgPeekExprIsFuncPtr(id As Integer) As Boolean
  Dim ty As TypeInfo
  If CgPeekExprType(id, ByRef ty) Then
    Return (ty.arrLen = 0) And (ty.kind = TyFuncPtr)
  End If
  Return False
End Function
Public Function CgIsLValueNode(id As Integer) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If (k = NdVar) Or (k = NdWithTarget) Then
    Return True
  End If
  If k = NdCall Then
    Return CgIsVarIndexCall(id)
  End If
  If k = NdIndexAccess Then
    If CgPeekExprIsFuncPtr(g_nodes(id).left) Then
      Return False
    End If
    Return CgIsLValueNode(g_nodes(id).left)
  End If
  If k = NdFieldAccess Then
    Return CgIsLValueNode(g_nodes(id).left)
  End If
  Return False
End Function
Public Function CgEmitByRefArg(exprId As Integer) As Integer
  Dim ty As TypeInfo
  Dim isInd = 0, isVol = 0 As Integer
  Dim ptrReg As Integer = CgEmitLValuePtr(exprId, ByRef ty, ByRef isInd, ByRef isVol)
  If (g_nodes(exprId).kind = NdVar) And (isInd = 1) Then
    Dim loaded As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", loaded, ptrReg, cg_ptrAlign)
    Return loaded
  End If
  Return ptrReg
End Function
Public Function CgEmitUnionConstruct(uIdx, vIdx As Integer, argIds() As Integer, argCnt As Integer, ByRef outTy As TypeInfo) As Integer
  Dim uTy As TypeInfo With (
    kind = TyUnion,
    typeIdx = uIdx,
    arrLen = 0,
    namePos = cg_unions(uIdx).namePos,
    nameLen = cg_unions(uIdx).nameLen
  )
  Dim al As Integer = CgTypeAlign(uTy)
  Dim slot As Integer = CgNextReg()
  CgEmitHoistedAlloca(slot, uTy, al)
  fprintf(cg_out, "  store ")
  CgEmitLlvmType(uTy)
  fprintf(cg_out, " zeroinitializer, ptr %%r%d, align %d\n", slot, al)
  Dim tagPtr As Integer = CgNextReg()
  fprintf(cg_out, "  %%r%d = getelementptr inbounds ", tagPtr)
  CgEmitLlvmType(uTy)
  fprintf(cg_out, ", ptr %%r%d, i32 0, i32 0\n", slot)
  fprintf(cg_out, "  store i32 %d, ptr %%r%d, align 4\n", vIdx, tagPtr)
  Dim vInfo As CgUnionVar = cg_unionVars(cg_unions(uIdx).varStart + vIdx)
  If (vInfo.fieldCount > 0) And (argCnt > 0) Then
    Dim payPtr As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds ", payPtr)
    CgEmitLlvmType(uTy)
    fprintf(cg_out, ", ptr %%r%d, i32 0, i32 1\n", slot)
    For fi = 0 To argCnt - 1 Do
      Dim fTy As TypeInfo = cg_fields(vInfo.fieldStart + fi).ty
      Dim vTy As TypeInfo
      Dim vReg As Integer = CgEmitExpr(argIds(fi), ByRef vTy)
      Dim fPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
      CgEmitUnionPayloadLlvmType(uIdx, vIdx)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", payPtr, fi)
      CgEmitStoreTyped(fPtr, fTy, vReg, vTy)
    End For
  End If
  outTy = uTy
  Return slot
End Function
