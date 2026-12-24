Public Function TaCheckUnionConstruct(uIdx, vPos, vLen As Integer, argIds() As Integer, argCnt As Integer) As TypeInfo
  Dim uTy As TypeInfo With ( kind = TyUnion, typeIdx = uIdx, arrLen = 0, namePos = ta_unions(uIdx).namePos, nameLen = ta_unions(uIdx).nameLen )
  Dim vIdx As Integer = TaFindUnionVariant(uIdx, vPos, vLen)
  If vIdx < 0 Then
    Printf("Semantic Type Error: Union '")
    PrintSlice(ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)
    Printf("' has no variant named '")
    PrintSlice(vPos, vLen)
    Printf("'\n")
    ta_errCount = ta_errCount + 1
    Return uTy
  End If
  Dim vInfo As TaUnionVar = ta_unionVars(ta_unions(uIdx).varStart + vIdx)
  If argCnt <> vInfo.fieldCount Then
    Printf("Semantic Type Error: Union variant '")
    PrintSlice(ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)
    Printf(".")
    PrintSlice(vPos, vLen)
    Printf("' expects %d argument(s), got %d\n", vInfo.fieldCount, argCnt)
    ta_errCount = ta_errCount + 1
  End If
  Dim lim As Integer = argCnt
  If vInfo.fieldCount < lim Then
    lim = vInfo.fieldCount
  End If
  For i = 0 To lim - 1 Do
    Dim aTy As TypeInfo = TaTypeOfExpr(argIds(i))
    Dim fTy As TypeInfo = ta_fields(vInfo.fieldStart + i).ty
    If Not TaIsAssignable(fTy, aTy, argIds(i)) Then
      Printf("Semantic Type Error: Type mismatch for argument %d of union variant '", i + 1)
      PrintSlice(vPos, vLen)
      Printf("': expected ")
      TaPrintType(fTy)
      Printf(", got ")
      TaPrintType(aTy)
      Printf("\n")
      ta_errCount = ta_errCount + 1
    End If
  End For
  Return uTy
End Function
Public Function TaTypeOfExpr(id As Integer) As TypeInfo
  If id < 0 Then
    Return TaMakePrim(TyInt)
  End If
  Dim k As Integer = g_nodes(id).kind

  If k = NdIntLit Then
    Dim v As Long = g_nodes(id).longVal
    If (v > 2147483647) Or (v < 0) Then
      Return TaMakePrim(TyLong)
    End If
    Return TaMakePrim(TyInt)
  End If
  If k = NdFloatLit Then
    Return TaMakePrim(TyDouble)
  End If
  If k = NdBoolLit Then
    Return TaMakePrim(TyBoolean)
  End If
  If k = NdStrLit Then
    Return TaMakePrim(TyPointer)
  End If
  If k = NdStrInterp Then
    For ii = 0 To g_nodes(id).childCount - 1 Do
      Dim ch As Integer = g_kids(g_nodes(id).firstChild + ii)
      If g_nodes(ch).kind <> NdStrLit Then
        Dim ct As TypeInfo = TaTypeOfExpr(ch)
        Dim okPart As Boolean = TaIsIntType(ct) Or TaIsFloatType(ct) Or ((ct.arrLen = 0) And (ct.kind = TyBoolean)) Or TaIsStrLike(ct)
        If Not okPart Then
          Printf(MSG_TA_INTERP_TYPE)
          ta_errCount = ta_errCount + 1
        End If
      End If
    End For
    Return TaMakePrim(TyPointer)
  End If
  If k = NdWithTarget Then
    If ta_withDepth > 0 Then
      Return ta_withTys(ta_withDepth - 1)
    End If
    Printf("Semantic Type Error: Leading '.' member access used outside With block\n")
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If
  If k = NdVar Then
    Dim nPos As Integer = g_nodes(id).intVal
    Dim nLen As Integer = g_nodes(id).lenVal
    Dim vTy As TypeInfo
    If TaLookupVar(nPos, nLen, ByRef vTy) Then
      Return vTy
    End If
    Dim eIdx As Integer = TaFindEnum(nPos, nLen)
    If eIdx >= 0 Then
      Dim et As TypeInfo With ( kind = TyEnum, typeIdx = eIdx, arrLen = 0, namePos = nPos, nameLen = nLen )
      Return et
    End If
    Dim uEnumIdx As Integer = -1
    Dim uCnt As Integer = TaFindUnqualEnumMem(nPos, nLen, ByRef uEnumIdx)
    If uCnt = 1 Then
      Dim et As TypeInfo With ( kind = TyEnum, typeIdx = uEnumIdx, arrLen = 0, namePos = ta_enums(uEnumIdx).namePos, nameLen = ta_enums(uEnumIdx).nameLen )
      Return et
    End If
    If uCnt > 1 Then
      Printf("Semantic Type Error: Ambiguous enum member '")
      PrintSlice(nPos, nLen)
      Printf("' (qualify with EnumName.Member)\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Dim uuIdx = -1, uvIdx = -1 As Integer
    Dim uvCnt As Integer = TaFindUnqualUnionVariant(nPos, nLen, ByRef uuIdx, ByRef uvIdx)
    If uvCnt = 1 Then
      Dim emptyArgs(1) As Integer
      Return TaCheckUnionConstruct(uuIdx, nPos, nLen, emptyArgs, 0)
    End If
    If uvCnt > 1 Then
      Printf("Semantic Type Error: Ambiguous union variant '")
      PrintSlice(nPos, nLen)
      Printf("' (qualify with UnionName.Variant)\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    If TaHasPrivateGlobalOther(nPos, nLen) Or TaHasPrivateFuncOther(nPos, nLen) Then
      Printf("Semantic Type Error: Cannot access Private symbol '")
      PrintSlice(nPos, nLen)
      Printf("' from included module (mark it Internal to share across files)\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Printf("Semantic Type Error: Undefined variable or constant reference: ")
    PrintSlice(nPos, nLen)
    Printf("\n")
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If
  If k = NdNot Then
    Dim t As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (t.arrLen = 0) And ((t.kind = TyStruct) Or (t.kind = TyUnion)) Then
      Dim uoi As Integer = TaFindUnaryOp(TkNot, t)
      If uoi >= 0 Then
        Return ta_ops(uoi).retTy
      End If
    End If
    If ((t.arrLen = 0) And (t.kind = TyBoolean)) Or TaIsIntType(t) Then
      Return t
    End If
    Printf("Semantic Type Error: Invalid unary operation 'Not'\n")
    ta_errCount = ta_errCount + 1
    Return t
  End If
  If k = NdNeg Then
    Dim t As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (t.arrLen = 0) And ((t.kind = TyStruct) Or (t.kind = TyUnion)) Then
      Dim uoi As Integer = TaFindUnaryOp(TkMinus, t)
      If uoi >= 0 Then
        Return ta_ops(uoi).retTy
      End If
    End If
    If TaIsIntType(t) Or TaIsFloatType(t) Then
      Return t
    End If
    Printf("Semantic Type Error: Invalid unary operation 'Neg'\n")
    ta_errCount = ta_errCount + 1
    Return t
  End If
  If k = NdBinOp Then
    Dim e1 As Integer = g_nodes(id).left
    Dim e2 As Integer = g_nodes(id).right
    Dim op As Integer = g_nodes(id).op
    Dim t1 As TypeInfo = TaTypeOfExpr(e1)
    Dim t2 As TypeInfo = TaTypeOfExpr(e2)
    Dim hasStructOp As Boolean = ((t1.arrLen = 0) And ((t1.kind = TyStruct) Or (t1.kind = TyUnion))) Or ((t2.arrLen = 0) And ((t2.kind = TyStruct) Or (t2.kind = TyUnion)))
    If hasStructOp Then
      Dim boi As Integer = TaFindBinOp(op, t1, e1, t2, e2)
      If boi >= 0 Then
        Return ta_ops(boi).retTy
      End If
      Printf(MSG_TA_OP_NO_OVERLOAD)
      ta_errCount = ta_errCount + 1
      Return t1
    End If
    If op = TkAmp Then
      If TaIsStrLike(t1) And TaIsStrLike(t2) Then
        Return TaMakePrim(TyPointer)
      End If
      Printf(MSG_TA_STR_CONCAT_ERR)
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyPointer)
    End If
    If (op = TkPlus) And TaIsStrLike(t1) And TaIsStrLike(t2) Then
      Return TaMakePrim(TyPointer)
    End If
    Dim unified As TypeInfo = t1
    Dim okUnify As Boolean = False
    If ((op = TkEq) Or (op = TkNeq)) And ((((t1.arrLen = 0) And (t1.kind = TyFuncPtr)) And (g_nodes(e2).kind = NdIntLit) And (g_nodes(e2).longVal = 0)) Or (((t2.arrLen = 0) And (t2.kind = TyFuncPtr)) And (g_nodes(e1).kind = NdIntLit) And (g_nodes(e1).longVal = 0))) Then
      Return TaMakePrim(TyBoolean)
    End If
    If TaTypesEqual(t1, t2) Then
      unified = t1
      okUnify = True
    Else
      If TaIsIntType(t1) And IsIntLitNode(e2) Then
        unified = t1
        okUnify = True
      Else
        If TaIsIntType(t2) And IsIntLitNode(e1) Then
          unified = t2
          okUnify = True
        Else
          If TaIsFloatType(t1) And IsFloatLitNode(e2) Then
            unified = t1
            okUnify = True
          Else
            If TaIsFloatType(t2) And IsFloatLitNode(e1) Then
              unified = t2
              okUnify = True
            End If
          End If
        End If
      End If
    End If
    If Not okUnify Then
      Printf(MSG_TA_BINOP_MISMATCH)
      TaPrintType(t1)
      Printf(" vs ")
      TaPrintType(t2)
      Printf("\n")
      ta_errCount = ta_errCount + 1
      Return t1
    End If
    Dim isCmp As Boolean = (op = TkEq) Or (op = TkNeq) Or (op = TkLt) Or (op = TkGt) Or (op = TkLe) Or (op = TkGe)
    If (unified.arrLen = 0) And (unified.kind = TyFuncPtr) Then
      If (op = TkEq) Or (op = TkNeq) Then
        Return TaMakePrim(TyBoolean)
      End If
      Printf(MSG_TA_BINOP_MISMATCH)
      TaPrintType(t1)
      Printf(" vs ")
      TaPrintType(t2)
      Printf("\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyBoolean)
    End If
    If TaIsFloatType(unified) Then
      If (op = TkAnd) Or (op = TkOr) Or (op = TkXor) Or (op = TkShl) Or (op = TkShr) Then
        Printf(MSG_TA_FLOAT_BITWISE)
        ta_errCount = ta_errCount + 1
        Return unified
      End If
      If isCmp Then
        Return TaMakePrim(TyBoolean)
      End If
      Return unified
    End If
    If isCmp Then
      Return TaMakePrim(TyBoolean)
    End If
    Return unified
  End If
  If k = NdFieldAccess Then
    Dim baseId As Integer = g_nodes(id).left
    Dim fPos As Integer = g_nodes(id).intVal
    Dim fLen As Integer = g_nodes(id).lenVal
    If (baseId >= 0) And (g_nodes(baseId).kind = NdVar) Then
      Dim eIdx As Integer = TaFindEnum(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
      If eIdx >= 0 Then
        If TaHasEnumMem(eIdx, fPos, fLen) Then
          Return TaMakePrim(TyInt)
        End If
        Printf("Semantic Type Error: Enum '")
        PrintSlice(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
        Printf("' has no member variant: ")
        PrintSlice(fPos, fLen)
        Printf("\n")
        ta_errCount = ta_errCount + 1
        Return TaMakePrim(TyInt)
      End If
      Dim dummyVarTy As TypeInfo
      If Not TaLookupVar(g_nodes(baseId).intVal, g_nodes(baseId).lenVal, ByRef dummyVarTy) Then
        Dim uIdx As Integer = TaFindUnion(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
        If uIdx >= 0 Then
          Dim emptyArgs(1) As Integer
          Return TaCheckUnionConstruct(uIdx, fPos, fLen, emptyArgs, 0)
        End If
      End If
    End If
    Dim baseTy As TypeInfo = TaTypeOfExpr(baseId)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyStruct) And (baseTy.typeIdx >= 0) Then
      Dim fTy As TypeInfo
      Dim fIdx As Integer = TaFindStructField(baseTy.typeIdx, fPos, fLen, ByRef fTy)
      If fIdx >= 0 Then
        Return fTy
      End If
      Printf("Semantic Type Error: Structure '")
      PrintSlice(baseTy.namePos, baseTy.nameLen)
      Printf("' has no field named '")
      PrintSlice(fPos, fLen)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Printf("Semantic Type Error: Field access requires a structure value before .")
    PrintSlice(fPos, fLen)
    Printf("\n")
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If
  If k = NdIndexAccess Then
    Dim faNode As Integer = g_nodes(id).left
    If (faNode >= 0) And (g_nodes(faNode).kind = NdFieldAccess) Then
      Dim baseVar As Integer = g_nodes(faNode).left
      If (baseVar >= 0) And (g_nodes(baseVar).kind = NdVar) Then
        Dim dummyVarTy As TypeInfo
        If Not TaLookupVar(g_nodes(baseVar).intVal, g_nodes(baseVar).lenVal, ByRef dummyVarTy) Then
          Dim uIdx As Integer = TaFindUnion(g_nodes(baseVar).intVal, g_nodes(baseVar).lenVal)
          If uIdx >= 0 Then
            Dim oneArg(1) As Integer
            oneArg(0) = g_nodes(id).right
            Return TaCheckUnionConstruct(uIdx, g_nodes(faNode).intVal, g_nodes(faNode).lenVal, oneArg, 1)
          End If
        End If
      End If
    End If
    Dim baseTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyFuncPtr) And (baseTy.typeIdx >= 0) Then
      Return TaCheckIndirectCallOne(baseTy, g_nodes(id).right)
    End If
    Return TaCheckIndex(baseTy, g_nodes(id).right)
  End If
  If k = NdIndirectCall Then
    Dim calleeTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Return TaCheckIndirectCall(calleeTy, g_nodes(id).firstChild, g_nodes(id).childCount, 1)
  End If
  If k = NdUnionInit Then
    Dim baseNode As Integer = g_nodes(id).left
    If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
      Dim dummyVarTy As TypeInfo
      If Not TaLookupVar(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal, ByRef dummyVarTy) Then
        Dim uIdx As Integer = TaFindUnion(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal)
        If uIdx >= 0 Then
          Dim argIds(64) As Integer
          Dim aCnt As Integer = g_nodes(id).childCount
          For i = 0 To aCnt - 1 Do
            argIds(i) = g_kids(g_nodes(id).firstChild + i)
          End For
          Return TaCheckUnionConstruct(uIdx, g_nodes(id).intVal, g_nodes(id).lenVal, argIds, aCnt)
        End If
        If TaHasPrivateUnionOther(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal) Then
          Printf(MSG_TA_PRIVATE_TYPE)
          PrintSlice(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal)
          Printf(MSG_TA_FROM_MOD_SUFFIX)
          ta_errCount = ta_errCount + 1
          Return TaMakePrim(TyInt)
        End If
        Printf("Semantic Type Error: Unknown Union type '")
        PrintSlice(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal)
        Printf("'\n")
        ta_errCount = ta_errCount + 1
        Return TaMakePrim(TyInt)
      End If
    End If
    ' Indirect call on a struct field (e.g. obj.cb() or obj.cb(a, b) or .cb(a, b))
    Dim baseTy As TypeInfo = TaTypeOfExpr(baseNode)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyStruct) And (baseTy.typeIdx >= 0) Then
      Dim fTy As TypeInfo
      If TaFindStructField(baseTy.typeIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy) >= 0 Then
        Return TaCheckIndirectCall(fTy, g_nodes(id).firstChild, g_nodes(id).childCount, 0)
      End If
      Printf("Semantic Type Error: Structure '")
      PrintSlice(baseTy.namePos, baseTy.nameLen)
      Printf("' has no field named '")
      PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Printf(MSG_TA_FP_CALL_NON_FP)
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If
  If k = NdArrayLit Then
    Dim cnt As Integer = g_nodes(id).childCount
    If cnt = 0 Then
      Dim emptyArr As TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return emptyArr
    End If
    Dim firstTy As TypeInfo = TaTypeOfExpr(g_kids(g_nodes(id).firstChild))
    Dim i As Integer = 1
    While i < cnt Do
      TaTypeOfExpr(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    Dim arrTy As TypeInfo With ( kind = firstTy.kind, typeIdx = firstTy.typeIdx, arrLen = cnt, namePos = firstTy.namePos, nameLen = firstTy.nameLen, innerKind = firstTy.innerKind )
    Return arrTy
  End If
  If k = NdStructInit Then
    Dim sPos As Integer = g_nodes(id).intVal
    Dim sLen As Integer = g_nodes(id).lenVal
    Dim sIdx As Integer = TaFindStruct(sPos, sLen)
    If sIdx < 0 Then
      Printf("Semantic Type Error: Unknown structure in With initializer: ")
      PrintSlice(sPos, sLen)
      Printf("\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Dim st As Integer = g_nodes(id).firstChild
    Dim cnt As Integer = g_nodes(id).childCount
    For i = 0 To cnt - 1 Do
      Dim fi As Integer = g_kids(st + i)
      Dim fnPos As Integer = g_nodes(fi).intVal
      Dim fnLen As Integer = g_nodes(fi).lenVal
      ' Check duplicate field in With initializer
      For prev = 0 To i - 1 Do
        Dim pfi As Integer = g_kids(st + prev)
        If SlicesEqual(g_nodes(pfi).intVal, g_nodes(pfi).lenVal, fnPos, fnLen) Then
          Printf("Semantic Type Error: Duplicate field '")
          PrintSlice(fnPos, fnLen)
          Printf("' in '")
          PrintSlice(sPos, sLen)
          Printf("' With initializer\n")
          ta_errCount = ta_errCount + 1
        End If
      End For
      Dim fTy As TypeInfo
      Dim fIdx As Integer = TaFindStructField(sIdx, fnPos, fnLen, ByRef fTy)
      If fIdx < 0 Then
        Printf("Semantic Type Error: Structure '")
        PrintSlice(sPos, sLen)
        Printf("' has no field named '")
        PrintSlice(fnPos, fnLen)
        Printf("'\n")
        ta_errCount = ta_errCount + 1
      Else
        Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(fi).left)
        If Not TaIsAssignable(fTy, valTy, g_nodes(fi).left) Then
          Printf("Semantic Type Error: Type mismatch for field '")
          PrintSlice(fnPos, fnLen)
          Printf("' in '")
          PrintSlice(sPos, sLen)
          Printf("' With initializer\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
    End For
    Dim res As TypeInfo With ( kind = TyStruct, typeIdx = sIdx, arrLen = 0, namePos = sPos, nameLen = sLen )
    Return res
  End If
  If k = NdSizeOf Then
    Dim ty As TypeInfo = TaResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(ty)
    Return TaMakePrim(TyInt)
  End If
  If k = NdCast Then
    Dim srcTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim dstKind As Integer = g_nodes(id).tyKind
    Dim dstTy As TypeInfo = TaMakePrim(dstKind)
    Dim srcNum As Boolean = TaIsIntType(srcTy) Or TaIsFloatType(srcTy)
    Dim srcBool As Boolean = (srcTy.arrLen = 0) And (srcTy.kind = TyBoolean)
    Dim srcPtr As Boolean = ((srcTy.arrLen = 0) And ((srcTy.kind = TyPointer) Or (srcTy.kind = TyFuncPtr))) Or (srcTy.arrLen <> 0)
    Dim dstNum As Boolean = TaIsIntType(dstTy) Or TaIsFloatType(dstTy)
    Dim ok As Boolean = False
    If dstNum And (srcNum Or srcBool) Then
      ok = True
    End If
    If TaIsIntType(dstTy) And srcPtr Then
      ok = True
    End If
    If (dstKind = TyBoolean) And (srcNum Or srcBool Or srcPtr) Then
      ok = True
    End If
    If (dstKind = TyPointer) And (srcPtr Or TaIsIntType(srcTy)) Then
      ok = True
    End If
    If Not ok Then
      Dim tname As String = "primitive"
      Match dstKind With
        Case TyByte Then tname = "Byte"
        Case TyShort Then tname = "Short"
        Case TyInt Then tname = "Integer"
        Case TyLong Then tname = "Long"
        Case TyUByte Then tname = "UByte"
        Case TyUShort Then tname = "UShort"
        Case TyUInt Then tname = "UInt"
        Case TyULong Then tname = "ULong"
        Case TySingle Then tname = "Single"
        Case TyDouble Then tname = "Double"
        Case TyBoolean Then tname = "Boolean"
        Case TyPointer Then tname = "Pointer"
      End Match
      Printf("Semantic Type Error: Cannot convert expression to %s\n", tname)
      ta_errCount = ta_errCount + 1
    End If
    Return dstTy
  End If
  If k = NdHeapAlloc Then
    Dim elemTy As TypeInfo = TaResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(elemTy)
    If elemTy.kind = TyNothing Then
      Printf("Semantic Type Error: HeapAlloc requires a non-empty element type\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim cntTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If Not TaIsIntType(cntTy) Then
      Printf("Semantic Type Error: HeapAlloc count must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim res As TypeInfo With ( kind = elemTy.kind, typeIdx = elemTy.typeIdx, arrLen = -1, namePos = elemTy.namePos, nameLen = elemTy.nameLen )
    Return res
  End If
  If k = NdHeapRealloc Then
    Dim elemTy As TypeInfo = TaResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(elemTy)
    Dim pt As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (pt.arrLen = 0) And (pt.kind <> TyPointer) Then
      Printf("Semantic Type Error: HeapRealloc expects a Pointer or heap array\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim cntTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsIntType(cntTy) Then
      Printf("Semantic Type Error: HeapRealloc count must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim res As TypeInfo With ( kind = elemTy.kind, typeIdx = elemTy.typeIdx, arrLen = -1, namePos = elemTy.namePos, nameLen = elemTy.nameLen )
    Return res
  End If
  If k = NdVolatileLoad Then
    Dim addrTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim addrOk As Boolean = ((addrTy.arrLen = 0) And (addrTy.kind = TyPointer)) Or (addrTy.arrLen <> 0) Or TaIsIntType(addrTy)
    If Not addrOk Then
      Printf(MSG_TA_VOLATILE_ADDR)
      ta_errCount = ta_errCount + 1
    End If
    Dim valTy As TypeInfo = TaResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(valTy)
    If valTy.kind = TyNothing Then
      Printf(MSG_TA_VOLATILE_TYPE)
      ta_errCount = ta_errCount + 1
    End If
    Return valTy
  End If
  Return TaTypeOfExpr2(id)
End Function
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
          PrintSlice(vp, vl)
          Printf("' from included module (mark it Internal to share across files)\n")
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
