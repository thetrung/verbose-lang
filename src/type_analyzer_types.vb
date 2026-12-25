Public Function TaResolveTypeEx(rawKind As Integer, rawInnerKind As Integer, arrLen As Integer, nPos As Integer, nLen As Integer) As TypeInfo
  Dim res As TypeInfo With (
    kind = rawKind,
    typeIdx = -1,
    arrLen = arrLen,
    namePos = nPos,
    nameLen = nLen,
    innerKind = rawInnerKind
  )
  If rawKind = TyFuncPtr Then
    res.typeIdx = TaRegisterFpSigFromNode(nPos)
    Return res
  End If
  If rawKind = TyStruct Then
    Dim eIdx As Integer = TaFindEnum(nPos, nLen)
    If eIdx >= 0 Then
      res.kind = TyEnum
      res.typeIdx = eIdx
    Else
      Dim uIdx As Integer = TaFindUnion(nPos, nLen)
      If uIdx >= 0 Then
        res.kind = TyUnion
        res.typeIdx = uIdx
      Else
        Dim sIdx As Integer = TaFindStruct(nPos, nLen)
        res.typeIdx = sIdx
      End If
    End If
  Else
    If (rawKind = TyTask) And (rawInnerKind = TyFuncPtr) Then
      res.typeIdx = TaRegisterFpSigFromNode(nPos)
    Else
      If (rawKind = TyTask) And (rawInnerKind = TyStruct) Then
        Dim eIdx As Integer = TaFindEnum(nPos, nLen)
        If eIdx >= 0 Then
          res.innerKind = TyEnum
          res.typeIdx = eIdx
        Else
          Dim uIdx As Integer = TaFindUnion(nPos, nLen)
          If uIdx >= 0 Then
            res.innerKind = TyUnion
            res.typeIdx = uIdx
          Else
            Dim sIdx As Integer = TaFindStruct(nPos, nLen)
            res.typeIdx = sIdx
          End If
        End If
      End If
    End If
  End If
  Return res
End Function
Public Function TaResolveType(rawKind As Integer, arrLen As Integer, nPos As Integer, nLen As Integer) As TypeInfo
  Return TaResolveTypeEx(rawKind, TyNothing, arrLen, nPos, nLen)
End Function
Public Sub TaValidateType(ty As TypeInfo)
  If ty.arrLen = -2 Then
    Printf(MSG_TA_ARRAY_SIZE_POS)
    ta_errCount = ta_errCount + 1
  End If
  If ((ty.kind = TyFuncPtr) Or ((ty.kind = TyTask) And (ty.innerKind = TyFuncPtr))) And (ty.typeIdx >= 0) And (ty.typeIdx < ta_fpSigCount) Then
    Dim fs As TaFpSig = ta_fpSigs(ty.typeIdx)
    For fi = 0 To fs.paramCount - 1 Do
      TaValidateType(ta_fpParams(fs.paramStart + fi).ty)
    End For
    If fs.isSub = 0 Then
      TaValidateType(fs.retTy)
    End If
    Return
  End If
  Dim badStruct As Boolean = (((ty.kind = TyStruct) Or (ty.kind = TyUnion)) And (ty.typeIdx < 0)) Or ((ty.kind = TyTask) And ((ty.innerKind = TyStruct) Or (ty.innerKind = TyUnion)) And (ty.typeIdx < 0))
  If badStruct Then
    If TaHasPrivateStructOther(ty.namePos, ty.nameLen) Or TaHasPrivateEnumOther(ty.namePos, ty.nameLen) Or TaHasPrivateUnionOther(ty.namePos, ty.nameLen) Then
      Printf(MSG_TA_PRIVATE_TYPE)
      PrintSlice(ty.namePos, ty.nameLen)
      Printf(MSG_TA_FROM_MOD_SUFFIX)
      ta_errCount = ta_errCount + 1
    Else
      Printf(MSG_TA_UNKNOWN_TYPE)
      PrintSlice(ty.namePos, ty.nameLen)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
    End If
  End If
End Sub
Public Function TaIsStrLike(t As TypeInfo) As Boolean
  If (t.arrLen = 0) And (t.kind = TyPointer) Then
    Return True
  End If
  If (t.arrLen <> 0) And (t.kind = TyByte) Then
    Return True
  End If
  Return False
End Function
Public Function TaIsUnsignedKind(k As Integer) As Boolean
  Return (k = TyUByte) Or (k = TyUShort) Or (k = TyUInt) Or (k = TyULong)
End Function
Public Function TaIsIntType(ty As TypeInfo) As Boolean
  If ty.arrLen <> 0 Then
    Return False
  End If
  Dim k As Integer = NormKind(ty.kind)
  Return (k = TyByte) Or (k = TyShort) Or (k = TyInt) Or (k = TyLong) Or TaIsUnsignedKind(k)
End Function
Public Function TaIsFloatType(ty As TypeInfo) As Boolean
  If ty.arrLen <> 0 Then
    Return False
  End If
  Return (ty.kind = TySingle) Or (ty.kind = TyDouble)
End Function
Public Function TaBaseTypesEqual(t1 As TypeInfo, t2 As TypeInfo) As Boolean
  Dim k1 As Integer = NormKind(t1.kind)
  Dim k2 As Integer = NormKind(t2.kind)
  If k1 <> k2 Then
    Return False
  End If
  If (k1 = TyStruct) Or (k1 = TyUnion) Then
    Return t1.typeIdx = t2.typeIdx
  End If
  If k1 = TyFuncPtr Then
    Return TaFpSigsEqual(t1.typeIdx, t2.typeIdx)
  End If
  If k1 = TyTask Then
    Dim ik1 As Integer = NormKind(t1.innerKind)
    Dim ik2 As Integer = NormKind(t2.innerKind)
    If ik1 <> ik2 Then
      Return False
    End If
    If (ik1 = TyStruct) Or (ik1 = TyUnion) Then
      Return t1.typeIdx = t2.typeIdx
    End If
    If ik1 = TyFuncPtr Then
      Return TaFpSigsEqual(t1.typeIdx, t2.typeIdx)
    End If
    Return True
  End If
  Return True
End Function
Public Function TaTypesEqual(t1 As TypeInfo, t2 As TypeInfo) As Boolean
  If t1.arrLen <> t2.arrLen Then
    Return False
  End If
  Return TaBaseTypesEqual(t1, t2)
End Function
' Integer literal range check (v0.21.x hardening): NdIntLit carries the
' lexed value in longVal. Literal adaptation must never silently truncate
' (invariant #4: no silent conversions) — out-of-range literals are a hard
' compile error. Note: literals above Long.MaxValue wrap at lex time (lexer
' limitation); for ULong such a value surfaces as a range error.
Public Function TaLitFitsIntKind(v As Long, targetKind As Integer) As Boolean
  Dim k As Integer = NormKind(targetKind)
  If k = TyByte Then Return (v >= -128) And (v <= 127)
  If k = TyShort Then Return (v >= -32768) And (v <= 32767)
  If k = TyInt Then Return (v >= -2147483648) And (v <= 2147483647)
  If k = TyLong Then Return True
  If k = TyUByte Then Return (v >= 0) And (v <= 255)
  If k = TyUShort Then Return (v >= 0) And (v <= 65535)
  If k = TyUInt Then Return (v >= 0) And (v <= 4294967295)
  If k = TyULong Then Return v >= 0
  Return True
End Function
Public Sub TaReportLitRange(v As Long, target As TypeInfo)
  Dim lo As Long = 0
  Dim hi As Long = 0
  Dim k As Integer = NormKind(target.kind)
  Match k With
    Case TyByte Then
      lo = -128
      hi = 127
    Case TyShort Then
      lo = -32768
      hi = 32767
    Case TyInt Then
      lo = -2147483648
      hi = 2147483647
    Case TyUByte Then
      hi = 255
    Case TyUShort Then
      hi = 65535
    Case TyUInt Then
      hi = 4294967295
    Case _ Then
      hi = 9223372036854775807
  End Match
  Printf("Semantic Type Error: integer literal ")
  Printf("%lld", v)
  Printf(" does not fit in ")
  TaPrintType(target)
  Printf(" (valid range %lld..%lld)\n", lo, hi)
  ta_errCount = ta_errCount + 1
End Sub
Public Function TaIsAssignable(target As TypeInfo, actual As TypeInfo, rhsNode As Integer) As Boolean
  If TaTypesEqual(target, actual) Then
    Return True
  End If
  If TaIsIntType(target) And TaIsIntType(actual) Then
    ' Integer literals must fit the target width — no silent truncation.
    ' Checked before tier adaptation so same-tier wrapping (e.g. Integer =
    ' 3000000000) is caught too. The error is reported here; returning True
    ' suppresses the caller's generic mismatch message (ta_errCount fails
    ' the compile either way).
    If (rhsNode >= 0) And (g_nodes(rhsNode).kind = NdIntLit) Then
      Dim lv As Long = g_nodes(rhsNode).longVal
      If Not TaLitFitsIntKind(lv, target.kind) Then
        TaReportLitRange(lv, target)
        Return True
      End If
    End If
    ' Same signedness tier only: signed<->signed and unsigned<->unsigned may
    ' convert implicitly; crossing tiers requires an explicit cast.
    If TaIsUnsignedKind(target.kind) = TaIsUnsignedKind(actual.kind) Then
      Return True
    End If
    ' Integer literals adapt to any integer target (e.g. Dim u As UByte = 5).
    If (rhsNode >= 0) And (g_nodes(rhsNode).kind = NdIntLit) Then
      Return True
    End If
  End If
  If TaIsFloatType(target) And TaIsFloatType(actual) Then
    Return True
  End If
  ' Pointer <- Array, FuncPtr, or Integer
  If (target.arrLen = 0) And (target.kind = TyPointer) Then
    If actual.arrLen <> 0 Then
      Return True
    End If
    If actual.kind = TyFuncPtr Then
      Return True
    End If
    If TaIsIntType(actual) Then
      Return True
    End If
  End If
  ' Unsized slice <- Pointer, same-element Array, or literal 0
  If target.arrLen = -1 Then
    If (actual.arrLen = 0) And (actual.kind = TyPointer) Then
      Return True
    End If
    If (actual.arrLen <> 0) And TaBaseTypesEqual(target, actual) Then
      Return True
    End If
    If (rhsNode >= 0) And (g_nodes(rhsNode).kind = NdIntLit) And (g_nodes(rhsNode).longVal = 0) Then
      Return True
    End If
  End If
  ' Task(T) or FuncPtr <- literal 0 (null handle / null function pointer)
  If (target.arrLen = 0) And ((target.kind = TyTask) Or (target.kind = TyFuncPtr)) Then
    If (rhsNode >= 0) And (g_nodes(rhsNode).kind = NdIntLit) And (g_nodes(rhsNode).longVal = 0) Then
      Return True
    End If
  End If
  Return False
End Function
Public Function TaOpParamMatchesLit(paramTy As TypeInfo, argTy As TypeInfo, argNode As Integer) As Boolean
  If TaTypesEqual(paramTy, argTy) Then
    Return True
  End If
  If TaIsFloatType(paramTy) And IsFloatLitNode(argNode) Then
    Return True
  End If
  If TaIsIntType(paramTy) And IsIntLitNode(argNode) Then
    Return TaLitFitsIntKind(g_nodes(argNode).longVal, paramTy.kind)
  End If
  Return False
End Function
Public Function TaFindUnaryOp(opTok As Integer, t As TypeInfo) As Integer
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 1) And (ta_ops(i).modId = ta_curModId) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 1) Then
      If TaTypesEqual(ta_params(ta_ops(i).paramStart).ty, t) Then
        Return i
      End If
    End If
  End For
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 0) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 1) Then
      If TaTypesEqual(ta_params(ta_ops(i).paramStart).ty, t) Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function TaFindBinOp(opTok As Integer, t1 As TypeInfo, e1 As Integer, t2 As TypeInfo, e2 As Integer) As Integer
  ' Pass 1: exact match (private in current module first, then public)
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 1) And (ta_ops(i).modId = ta_curModId) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = ta_params(ta_ops(i).paramStart).ty
      Dim p1 As TypeInfo = ta_params(ta_ops(i).paramStart + 1).ty
      If TaTypesEqual(p0, t1) And TaTypesEqual(p1, t2) Then
        Return i
      End If
    End If
  End For
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 0) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = ta_params(ta_ops(i).paramStart).ty
      Dim p1 As TypeInfo = ta_params(ta_ops(i).paramStart + 1).ty
      If TaTypesEqual(p0, t1) And TaTypesEqual(p1, t2) Then
        Return i
      End If
    End If
  End For
  ' Pass 2: contextual numeric literal match (e.g. Vec3 * 2.0 -> Operator *(Vec3, Single))
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 1) And (ta_ops(i).modId = ta_curModId) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = ta_params(ta_ops(i).paramStart).ty
      Dim p1 As TypeInfo = ta_params(ta_ops(i).paramStart + 1).ty
      If TaOpParamMatchesLit(p0, t1, e1) And TaOpParamMatchesLit(p1, t2, e2) Then
        Return i
      End If
    End If
  End For
  For i = 0 To ta_opCount - 1 Do
    If (ta_ops(i).isPrivate = 0) And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = ta_params(ta_ops(i).paramStart).ty
      Dim p1 As TypeInfo = ta_params(ta_ops(i).paramStart + 1).ty
      If TaOpParamMatchesLit(p0, t1, e1) And TaOpParamMatchesLit(p1, t2, e2) Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function TaHasDupOp(opTok, isPriv, modId, ps, pc As Integer) As Boolean
  For i = 0 To ta_opCount - 1 Do
    Dim sameScope As Boolean = (ta_ops(i).isPrivate = 0) And (isPriv = 0)
    If (ta_ops(i).isPrivate = 1) And (isPriv = 1) And (ta_ops(i).modId = modId) Then
      sameScope = True
    End If
    If sameScope And (ta_ops(i).opTok = opTok) And (ta_ops(i).paramCount = pc) Then
      Dim allEq As Boolean = True
      For pi = 0 To pc - 1 Do
        If Not TaTypesEqual(ta_params(ta_ops(i).paramStart + pi).ty, ta_params(ps + pi).ty) Then
          allEq = False
        End If
      End For
      If allEq Then
        Return True
      End If
    End If
  End For
  Return False
End Function
Public Function TaIsVarIndexCall(callId As Integer) As Boolean
  If g_nodes(callId).childCount <> 1 Then
    Return False
  End If
  Dim aNode As Integer = g_kids(g_nodes(callId).firstChild)
  If g_nodes(aNode).op <> 0 Then
    Return False
  End If
  Dim nPos As Integer = g_nodes(callId).intVal
  Dim nLen As Integer = g_nodes(callId).lenVal
  Dim vTy As TypeInfo
  If Not TaLookupVar(nPos, nLen, ByRef vTy) Then
    Return False
  End If
  If (vTy.arrLen = 0) And (vTy.kind = TyFuncPtr) Then
    Return False
  End If
  If (vTy.arrLen <> 0) Or (vTy.kind = TyPointer) Then
    Return True
  End If
  If (TaFindFunc(nPos, nLen) < 0) And (TaFindStruct(nPos, nLen) < 0) And (TaFindUnion(nPos, nLen) < 0) Then
    Return True
  End If
  Return False
End Function
Public Function TaPeekExprIsFuncPtr(id As Integer) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdVar Then
    Dim vTy As TypeInfo
    If TaLookupVar(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef vTy) Then
      Return (vTy.arrLen = 0) And (vTy.kind = TyFuncPtr)
    End If
    Return False
  End If
  If k = NdFieldAccess Then
    Dim baseId As Integer = g_nodes(id).left
    If baseId < 0 Then
      Return False
    End If
    Dim bTy As TypeInfo
    Dim haveBase As Boolean = False
    If g_nodes(baseId).kind = NdWithTarget Then
      If ta_withDepth > 0 Then
        bTy = ta_withTys(ta_withDepth - 1)
        haveBase = True
      End If
    Else
      If g_nodes(baseId).kind = NdVar Then
        haveBase = TaLookupVar(g_nodes(baseId).intVal, g_nodes(baseId).lenVal, ByRef bTy)
      End If
    End If
    If haveBase And (bTy.arrLen = 0) And (bTy.kind = TyStruct) And (bTy.typeIdx >= 0) Then
      Dim fTy As TypeInfo
      If TaFindStructField(bTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy) >= 0 Then
        Return (fTy.arrLen = 0) And (fTy.kind = TyFuncPtr)
      End If
    End If
    Return False
  End If
  If (k = NdCall) And TaIsVarIndexCall(id) Then
    Dim vTy As TypeInfo
    If TaLookupVar(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef vTy) Then
      Return (vTy.arrLen <> 0) And (vTy.kind = TyFuncPtr)
    End If
    Return False
  End If
  If k = NdCall Then
    Dim fIdx As Integer = TaFindFunc(g_nodes(id).intVal, g_nodes(id).lenVal)
    If fIdx >= 0 Then
      Return (ta_funcs(fIdx).retTy.arrLen = 0) And (ta_funcs(fIdx).retTy.kind = TyFuncPtr)
    End If
  End If
  Return False
End Function
Public Function TaIsLValue(id As Integer) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdVar Then
    Dim tmpTy As TypeInfo
    If TaLookupVar(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef tmpTy) Then
      Return True
    End If
    Dim dummyE = -1, dummyU = -1, dummyV = -1 As Integer
    If (TaFindEnum(g_nodes(id).intVal, g_nodes(id).lenVal) >= 0) Or (TaFindUnqualEnumMem(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef dummyE) > 0) Or (TaFindUnion(g_nodes(id).intVal, g_nodes(id).lenVal) >= 0) Or (TaFindUnqualUnionVariant(g_nodes(id).intVal, g_nodes(id).lenVal, ByRef dummyU, ByRef dummyV) > 0) Then
      Return False
    End If
    Return True
  End If
  If k = NdIndexAccess Then
    If TaPeekExprIsFuncPtr(g_nodes(id).left) Then
      Return False
    End If
    Return True
  End If
  If (k = NdFieldAccess) Or (k = NdWithTarget) Then
    Return True
  End If
  If k = NdCall Then
    Return TaIsVarIndexCall(id)
  End If
  Return False
End Function
Public Function TaIsConstExpr(ty As TypeInfo, exprId As Integer) As Boolean
  If exprId < 0 Then
    Return True
  End If
  Dim k As Integer = g_nodes(exprId).kind
  ' Typed FuncPtr initialized to 0 (null) or AddressOf(non-Async function)
  If (ty.arrLen = 0) And (ty.kind = TyFuncPtr) Then
    If (k = NdIntLit) And (g_nodes(exprId).longVal = 0) Then
      Return True
    End If
    If k = NdAddressOf Then
      Dim tgt As Integer = g_nodes(exprId).left
      If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
        Dim fi As Integer = TaFindFunc(g_nodes(tgt).intVal, g_nodes(tgt).lenVal)
        If (fi >= 0) And (ta_funcs(fi).isAsync = 0) Then
          Return True
        End If
      End If
    End If
    Return False
  End If
  ' Pointer or unsized slice initialized to integer address / 0, StringLit, or AddressOf(func/global)
  If ((ty.arrLen = 0) And (ty.kind = TyPointer)) Or (ty.arrLen = -1) Then
    If (k = NdIntLit) And ((g_nodes(exprId).longVal = 0) Or ((ty.arrLen = 0) And (ty.kind = TyPointer))) Then
      Return True
    End If
    If (ty.arrLen = 0) And (k = NdStrLit) Then
      Return True
    End If
    If (ty.arrLen = 0) And (k = NdAddressOf) Then
      Dim tgt As Integer = g_nodes(exprId).left
      If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
        If (TaFindFunc(g_nodes(tgt).intVal, g_nodes(tgt).lenVal) >= 0) Or (TaFindGlobal(g_nodes(tgt).intVal, g_nodes(tgt).lenVal) >= 0) Then
          Return True
        End If
      End If
    End If
    Return False
  End If
  If (ty.arrLen = 0) And (ty.kind = TyTask) Then
    Return (k = NdIntLit) And (g_nodes(exprId).longVal = 0)
  End If
  If TaIsIntType(ty) Then
    If IsIntLitNode(exprId) Then
      ' Const literals must fit the declared width — same hard error as
      ' assignments (reported here; True keeps the caller from double-reporting).
      If Not TaLitFitsIntKind(g_nodes(exprId).longVal, ty.kind) Then
        TaReportLitRange(g_nodes(exprId).longVal, ty)
        Return True
      End If
      Return True
    End If
    If k = NdFieldAccess Then
      Dim baseId As Integer = g_nodes(exprId).left
      If (baseId >= 0) And (g_nodes(baseId).kind = NdVar) Then
        Dim eIdx As Integer = TaFindEnum(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
        If (eIdx >= 0) And TaHasEnumMem(eIdx, g_nodes(exprId).intVal, g_nodes(exprId).lenVal) Then
          Return True
        End If
      End If
    End If
    If k = NdVar Then
      Dim dummyTy As TypeInfo
      If Not TaLookupVar(g_nodes(exprId).intVal, g_nodes(exprId).lenVal, ByRef dummyTy) Then
        Dim ueIdx As Integer = -1
        If TaFindUnqualEnumMem(g_nodes(exprId).intVal, g_nodes(exprId).lenVal, ByRef ueIdx) = 1 Then
          Return True
        End If
      End If
    End If
    Return False
  End If
  If TaIsFloatType(ty) Then
    Return IsFloatLitNode(exprId)
  End If
  If (ty.arrLen = 0) And (ty.kind = TyBoolean) Then
    Return k = NdBoolLit
  End If
  If (ty.arrLen > 0) And (k = NdArrayLit) Then
    If g_nodes(exprId).childCount > ty.arrLen Then
      Printf("Semantic Type Error: Static array initializer has %d elements, exceeding size %d\n", g_nodes(exprId).childCount, ty.arrLen)
      ta_errCount = ta_errCount + 1
      Return True
    End If
    Dim elemTy As TypeInfo With ( kind = ty.kind, typeIdx = ty.typeIdx, arrLen = 0, namePos = ty.namePos, nameLen = ty.nameLen, innerKind = ty.innerKind )
    Dim i As Integer = 0
    While i < g_nodes(exprId).childCount Do
      If Not TaIsConstExpr(elemTy, g_kids(g_nodes(exprId).firstChild + i)) Then
        Return False
      End If
      i = i + 1
    End While
    Return True
  End If
  If (ty.arrLen = 0) And (ty.kind = TyStruct) And (ty.typeIdx >= 0) And (k = NdStructInit) Then
    Dim initSIdx As Integer = TaFindStruct(g_nodes(exprId).intVal, g_nodes(exprId).lenVal)
    If initSIdx <> ty.typeIdx Then
      Printf("Semantic Type Error: Static struct type mismatch\n")
      ta_errCount = ta_errCount + 1
      Return True
    End If
    For i = 0 To g_nodes(exprId).childCount - 1 Do
      Dim fi As Integer = g_kids(g_nodes(exprId).firstChild + i)
      Dim fTy As TypeInfo
      Dim fIdx As Integer = TaFindStructField(ty.typeIdx, g_nodes(fi).intVal, g_nodes(fi).lenVal, ByRef fTy)
      If fIdx >= 0 Then
        If Not TaIsConstExpr(fTy, g_nodes(fi).left) Then
          Return False
        End If
      End If
    End For
    Return True
  End If
  Return False
End Function
Public Function TaCheckArenaArg(fnName As Pointer, mode As Integer, argExpr As Integer) As Boolean
  If mode <> 1 Then
    Printf("Semantic Type Error: %s expects ByRef arena\n", fnName)
    ta_errCount = ta_errCount + 1
    Return False
  End If
  If Not TaIsLValue(argExpr) Then
    Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
    ta_errCount = ta_errCount + 1
    Return False
  End If
  Dim dt As TypeInfo = TaTypeOfExpr(argExpr)
  If (dt.arrLen <> 0) Or (dt.kind <> TyArena) Then
    Printf("Semantic Type Error: %s argument must be an Arena variable\n", fnName)
    ta_errCount = ta_errCount + 1
    Return False
  End If
  Return True
End Function
Public Function TaTryEvalConstInt(exprId As Integer, ByRef outVal As Long) As Boolean
  If exprId < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(exprId).kind
  If k = NdIntLit Then
    outVal = g_nodes(exprId).longVal
    Return True
  End If
  If k = NdNeg Then
    Dim subVal As Long = 0
    If TaTryEvalConstInt(g_nodes(exprId).left, ByRef subVal) Then
      outVal = -subVal
      Return True
    End If
    Return False
  End If
  If k = NdBinOp Then
    Dim lv = Long(0), rv = Long(0) As Long
    If TaTryEvalConstInt(g_nodes(exprId).left, ByRef lv) And TaTryEvalConstInt(g_nodes(exprId).right, ByRef rv) Then
      Match g_nodes(exprId).op With
        Case TkPlus Then
          outVal = lv + rv
          Return True
        Case TkMinus Then
          outVal = lv - rv
          Return True
        Case TkStar Then
          outVal = lv * rv
          Return True
      End Match
    End If
  End If
  Return False
End Function
