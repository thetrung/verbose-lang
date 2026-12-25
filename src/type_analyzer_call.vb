Public Function TaCheckIndex(baseTy As TypeInfo, idxExpr As Integer) As TypeInfo
  Dim idxTy As TypeInfo = TaTypeOfExpr(idxExpr)
  If Not TaIsIntType(idxTy) Then
    Printf("Semantic Type Error: Array index must be an integer type\n")
    ta_errCount = ta_errCount + 1
  End If
  If baseTy.arrLen > 0 Then
    Dim cIdx As Long = 0
    If TaTryEvalConstInt(idxExpr, ByRef cIdx) Then
      If (cIdx < 0) Or (cIdx >= Long(baseTy.arrLen)) Then
        Printf("Semantic Type Error: Array index %lld out of bounds for fixed array of length %d (valid: 0..%d)\n", cIdx, baseTy.arrLen, baseTy.arrLen - 1)
        ta_errCount = ta_errCount + 1
      End If
    End If
  End If
  If baseTy.arrLen <> 0 Then
    Dim elemTy As TypeInfo With ( kind = baseTy.kind, typeIdx = baseTy.typeIdx, arrLen = 0, namePos = baseTy.namePos, nameLen = baseTy.nameLen, innerKind = baseTy.innerKind )
    Return elemTy
  End If
  If baseTy.kind = TyPointer Then
    Return TaMakePrim(TyByte)
  End If
  Printf("Semantic Type Error: Cannot index non-array, non-pointer expression\n")
  ta_errCount = ta_errCount + 1
  Return TaMakePrim(TyInt)
End Function
Public Sub TaCheckBuiltinArgs(aStart As Integer, aCount As Integer)
  ' Shared arg walk for C-runtime builtins: reject ByRef, type-check each arg.
  Dim bi As Integer = 0
  While bi < aCount Do
    Dim aNode As Integer = g_kids(aStart + bi)
    If g_nodes(aNode).op = 1 Then
      Printf(MSG_TA_BUILTIN_NO_BYREF)
      ta_errCount = ta_errCount + 1
    End If
    TaTypeOfExpr(g_nodes(aNode).left)
    bi = bi + 1
  End While
End Sub
' Hosted-only C-runtime builtins (no provider on freestanding arm-m).
' Single canonical list for the TA gate; Arena/HeapAlloc* are heap-runtime
' paths and stay allowed on arm-m. User-defined functions of the same name
' resolve before the builtin tiers below, so shadowing still works.
Public Function TaIsHostOnlyBuiltin(nPos, nLen As Integer) As Boolean
  If SliceEqualsStr(nPos, nLen, "Printf", 6) Or SliceEqualsStr(nPos, nLen, "Malloc", 6) Or SliceEqualsStr(nPos, nLen, "Calloc", 6) Or SliceEqualsStr(nPos, nLen, "Realloc", 7) Or SliceEqualsStr(nPos, nLen, "Free", 4) Then
    Return True
  End If
  If SliceEqualsStr(nPos, nLen, "Fopen", 5) Or SliceEqualsStr(nPos, nLen, "Getc", 4) Or SliceEqualsStr(nPos, nLen, "Putc", 4) Or SliceEqualsStr(nPos, nLen, "Fclose", 6) Or SliceEqualsStr(nPos, nLen, "Fseek", 5) Or SliceEqualsStr(nPos, nLen, "Ftell", 5) Then
    Return True
  End If
  If SliceEqualsStr(nPos, nLen, "Fread", 5) Or SliceEqualsStr(nPos, nLen, "Fwrite", 6) Or SliceEqualsStr(nPos, nLen, "Remove", 6) Or SliceEqualsStr(nPos, nLen, "StrLen", 6) Or SliceEqualsStr(nPos, nLen, "GetEnv", 6) Then
    Return True
  End If
  Return False
End Function
Public Sub TaRejectHostOnlyBuiltin(nPos, nLen As Integer)
  If ta_isFreestanding = 1 Then
    Printf("Semantic Type Error: hosted-only builtin '")
    PrintSlice(nPos, nLen)
    Printf("' is not available on freestanding target arm-m (no libc provider)\n")
    ta_errCount = ta_errCount + 1
  End If
End Sub
Public Function TaTypeOfCall(id As Integer) As TypeInfo
  Dim nPos As Integer = g_nodes(id).intVal
  Dim nLen As Integer = g_nodes(id).lenVal
  Dim aStart As Integer = g_nodes(id).firstChild
  Dim aCount As Integer = g_nodes(id).childCount

  ' IsNull(p)
  If SliceEqualsStr(nPos, nLen, "IsNull", 6) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: IsNull() expects exactly one ByVal pointer/slice argument\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyBoolean)
    End If
    Dim a0 As Integer = g_kids(aStart)
    If g_nodes(a0).op = 1 Then
      Printf("Semantic Type Error: IsNull() expects exactly one ByVal pointer/slice argument\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyBoolean)
    End If
    Dim pt As TypeInfo = TaTypeOfExpr(g_nodes(a0).left)
    If (pt.arrLen = 0) And (pt.kind <> TyPointer) And (pt.kind <> TyTask) And (pt.kind <> TyFuncPtr) Then
      Printf("Semantic Type Error: IsNull expects a Pointer or slice argument\n")
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyBoolean)
  End If

  ' Len(arr)
  If SliceEqualsStr(nPos, nLen, "Len", 3) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: Len() expects exactly one ByVal fixed-size array argument\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Dim a0 As Integer = g_kids(aStart)
    If (g_nodes(a0).op = 1) Or (Not TaIsLValue(g_nodes(a0).left)) Then
      Printf("Semantic Type Error: Len() requires a fixed-size array\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyInt)
    End If
    Dim aty As TypeInfo = TaTypeOfExpr(g_nodes(a0).left)
    If aty.arrLen <= 0 Then
      Printf("Semantic Type Error: Len() requires a fixed-size array\n")
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyInt)
  End If

  ' ArenaCreate(cap)
  If SliceEqualsStr(nPos, nLen, "ArenaCreate", 11) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaCreate() expects exactly one ByVal capacity argument\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyArena)
    End If
    Dim a0 As Integer = g_kids(aStart)
    If g_nodes(a0).op = 1 Then
      Printf("Semantic Type Error: ArenaCreate() expects exactly one ByVal capacity argument\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyArena)
    End If
    Dim ct As TypeInfo = TaTypeOfExpr(g_nodes(a0).left)
    If Not TaIsIntType(ct) Then
      Printf("Semantic Type Error: ArenaCreate capacity must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyArena)
  End If

  ' ArenaFromBuffer(ByRef buf, cap)
  If SliceEqualsStr(nPos, nLen, "ArenaFromBuffer", 15) Then
    If aCount <> 2 Then
      Printf("Semantic Type Error: ArenaFromBuffer() expects (ByRef buffer, capacity)\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyArena)
    End If
    Dim a0 As Integer = g_kids(aStart)
    Dim a1 As Integer = g_kids(aStart + 1)
    If g_nodes(a0).op <> 1 Then
      Printf("Semantic Type Error: ArenaFromBuffer expects ByRef buffer as argument 1\n")
      ta_errCount = ta_errCount + 1
    Else
      If Not TaIsLValue(g_nodes(a0).left) Then
        Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
        ta_errCount = ta_errCount + 1
      Else
        TaTypeOfExpr(g_nodes(a0).left)
      End If
    End If
    Dim ct As TypeInfo = TaTypeOfExpr(g_nodes(a1).left)
    If Not TaIsIntType(ct) Then
      Printf("Semantic Type Error: ArenaFromBuffer capacity must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyArena)
  End If

  ' ArenaAllocBytes(ByRef arena, bytes)
  If SliceEqualsStr(nPos, nLen, "ArenaAllocBytes", 15) Then
    If aCount <> 2 Then
      Printf("Semantic Type Error: ArenaAllocBytes() expects (ByRef arena, byteCount)\n")
      ta_errCount = ta_errCount + 1
      Return TaMakePrim(TyPointer)
    End If
    Dim a0 As Integer = g_kids(aStart)
    Dim a1 As Integer = g_kids(aStart + 1)
    TaCheckArenaArg("ArenaAllocBytes", g_nodes(a0).op, g_nodes(a0).left)
    Dim bt As TypeInfo = TaTypeOfExpr(g_nodes(a1).left)
    If Not TaIsIntType(bt) Then
      Printf("Semantic Type Error: ArenaAllocBytes size must be an integer type\n")
      ta_errCount = ta_errCount + 1
    End If
    Return TaMakePrim(TyPointer)
  End If

  ' ArenaReset / ArenaDestroy
  If SliceEqualsStr(nPos, nLen, "ArenaReset", 10) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaReset() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaReset", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyNothing)
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaDestroy", 12) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaDestroy() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaDestroy", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyNothing)
  End If

  ' ArenaMark / ArenaUsed / ArenaRemaining / ArenaCapacity
  If SliceEqualsStr(nPos, nLen, "ArenaMark", 9) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaMark() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaMark", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyLong)
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaUsed", 9) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaUsed() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaUsed", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyLong)
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaRemaining", 14) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaRemaining() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaRemaining", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyLong)
  End If

  If SliceEqualsStr(nPos, nLen, "ArenaCapacity", 13) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: ArenaCapacity() expects (ByRef arena)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      TaCheckArenaArg("ArenaCapacity", g_nodes(a0).op, g_nodes(a0).left)
    End If
    Return TaMakePrim(TyLong)
  End If

  ' ArenaRewind(ByRef arena, mark)
  If SliceEqualsStr(nPos, nLen, "ArenaRewind", 11) Then
    If aCount <> 2 Then
      Printf("Semantic Type Error: ArenaRewind() expects (ByRef arena, mark)\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      Dim a1 As Integer = g_kids(aStart + 1)
      TaCheckArenaArg("ArenaRewind", g_nodes(a0).op, g_nodes(a0).left)
      Dim mt As TypeInfo = TaTypeOfExpr(g_nodes(a1).left)
      If Not TaIsIntType(mt) Then
        Printf("Semantic Type Error: ArenaRewind mark must be an integer type\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    Return TaMakePrim(TyNothing)
  End If

  ' HeapAllocBytes(size)
  If SliceEqualsStr(nPos, nLen, "HeapAllocBytes", 14) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: HeapAllocBytes() expects exactly one ByVal byte-count argument\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      Dim st As TypeInfo = TaTypeOfExpr(g_nodes(a0).left)
      If Not TaIsIntType(st) Then
        Printf("Semantic Type Error: HeapAllocBytes size must be an integer type\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    Return TaMakePrim(TyPointer)
  End If

  ' HeapFree(ptr)
  If SliceEqualsStr(nPos, nLen, "HeapFree", 8) Then
    If aCount <> 1 Then
      Printf("Semantic Type Error: HeapFree() expects exactly one ByVal pointer/array argument\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim a0 As Integer = g_kids(aStart)
      Dim pt As TypeInfo = TaTypeOfExpr(g_nodes(a0).left)
      If (pt.arrLen = 0) And (pt.kind <> TyPointer) Then
        Printf("Semantic Type Error: HeapFree expects a Pointer or heap array\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    Return TaMakePrim(TyNothing)
  End If

  ' Printf(...)
  If SliceEqualsStr(nPos, nLen, "Printf", 6) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    For i = 0 To aCount - 1 Do
      Dim aNode As Integer = g_kids(aStart + i)
      If g_nodes(aNode).op = 1 Then
        Printf("Semantic Type Error: Printf does not accept ByRef arguments\n")
        ta_errCount = ta_errCount + 1
      End If
      TaTypeOfExpr(g_nodes(aNode).left)
    End For
    Return TaMakePrim(TyInt)
  End If

  ' Function pointer variable call parsed as Call: fp(args...)
  Dim fpVarTy As TypeInfo
  If TaLookupVar(nPos, nLen, ByRef fpVarTy) And (fpVarTy.arrLen = 0) And (fpVarTy.kind = TyFuncPtr) Then
    Return TaCheckIndirectCall(fpVarTy, aStart, aCount, 1)
  End If

  ' Array / pointer variable indexing parsed as Call: var(idx)
  If TaIsVarIndexCall(id) Then
    Dim vTy As TypeInfo
    TaLookupVar(nPos, nLen, ByRef vTy)
    Dim idxNode As Integer = g_nodes(g_kids(aStart)).left
    Return TaCheckIndex(vTy, idxNode)
  End If

  ' Positional struct constructor: StructName(arg0, ...)
  Dim sIdx As Integer = TaFindStruct(nPos, nLen)
  If sIdx >= 0 Then
    Dim fCnt As Integer = ta_structs(sIdx).fieldCount
    Dim fStart As Integer = ta_structs(sIdx).fieldStart
    If aCount > fCnt Then
      Printf("Semantic Type Error: Too many arguments to struct constructor '")
      PrintSlice(nPos, nLen)
      Printf("': expected at most %d, got %d\n", fCnt, aCount)
      ta_errCount = ta_errCount + 1
    End If
    Dim ci As Integer = 0
    While (ci < aCount) And (ci < fCnt) Do
      Dim aNode As Integer = g_kids(aStart + ci)
      If g_nodes(aNode).op = 1 Then
        Printf("Semantic Type Error: Struct constructor does not accept ByRef arguments\n")
        ta_errCount = ta_errCount + 1
      End If
      Dim fTy As TypeInfo = ta_fields(fStart + ci).ty
      Dim argTy As TypeInfo = TaTypeOfExpr(g_nodes(aNode).left)
      If Not TaIsAssignable(fTy, argTy, g_nodes(aNode).left) Then
        Printf("Semantic Type Error: Type mismatch for field '")
        PrintSlice(ta_fields(fStart + ci).namePos, ta_fields(fStart + ci).nameLen)
        Printf("' in '")
        PrintSlice(nPos, nLen)
        Printf("' constructor\n")
        ta_errCount = ta_errCount + 1
      End If
      ci = ci + 1
    End While
    Dim res As TypeInfo With ( kind = TyStruct, typeIdx = sIdx, arrLen = 0, namePos = nPos, nameLen = nLen )
    Return res
  End If

  ' User Function / Sub / ExternDecl
  Dim fnIdx As Integer = TaFindFunc(nPos, nLen)
  If fnIdx >= 0 Then
    Dim expectedN As Integer = ta_funcs(fnIdx).paramCount
    Dim isVar As Integer = ta_funcs(fnIdx).isVariadic
    If ((isVar = 0) And (aCount <> expectedN)) Or ((isVar = 1) And (aCount < expectedN)) Then
      Printf("Semantic Type Error: Function '")
      PrintSlice(nPos, nLen)
      If isVar = 1 Then
        Printf("' expects at least %d argument(s), got %d\n", expectedN, aCount)
      Else
        Printf("' expects %d argument(s), got %d\n", expectedN, aCount)
      End If
      ta_errCount = ta_errCount + 1
    End If
    Dim pStart As Integer = ta_funcs(fnIdx).paramStart
    For ai = 0 To aCount - 1 Do
      Dim aNode As Integer = g_kids(aStart + ai)
      Dim argMode As Integer = g_nodes(aNode).op
      Dim argExpr As Integer = g_nodes(aNode).left
      Dim actualTy As TypeInfo = TaTypeOfExpr(argExpr)
      If ai < expectedN Then
        Dim pInfo As TaParamInfo = ta_params(pStart + ai)
        If pInfo.isByRef = 1 Then
          If argMode <> 1 Then
            ' v0.18.0: implicit ByRef binding — a bare lvalue argument binds
            ' to the callee's ByRef parameter; normalize the call site so
            ' codegen passes the address. Non-lvalues stay an error.
            If TaIsLValue(argExpr) Then
              g_nodes(aNode).op = 1
            Else
              Printf("Semantic Type Error: Argument %d of '", ai + 1)
              PrintSlice(nPos, nLen)
              Printf("' is ByRef; argument must be a variable, struct field, or array element\n")
              ta_errCount = ta_errCount + 1
            End If
          Else
            If Not TaIsLValue(argExpr) Then
              Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
              ta_errCount = ta_errCount + 1
            End If
          End If
          If Not TaIsAssignable(pInfo.ty, actualTy, argExpr) Then
            Printf("Semantic Type Error: Argument %d of '", ai + 1)
            PrintSlice(nPos, nLen)
            Printf("' type mismatch: expected ")
            TaPrintType(pInfo.ty)
            Printf(", got ")
            TaPrintType(actualTy)
            Printf("\n")
            ta_errCount = ta_errCount + 1
          End If
        Else
          If argMode = 1 Then
            Printf("Semantic Type Error: Argument %d of '", ai + 1)
            PrintSlice(nPos, nLen)
            Printf("' is ByVal and cannot be passed ByRef\n")
            ta_errCount = ta_errCount + 1
          End If
          If Not TaIsAssignable(pInfo.ty, actualTy, argExpr) Then
            Printf("Semantic Type Error: Argument %d of '", ai + 1)
            PrintSlice(nPos, nLen)
            Printf("' type mismatch: expected ")
            TaPrintType(pInfo.ty)
            Printf(", got ")
            TaPrintType(actualTy)
            Printf("\n")
            ta_errCount = ta_errCount + 1
          End If
        End If
      Else
        If (isVar = 1) And (argMode = 1) Then
          If Not TaIsLValue(argExpr) Then
            Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
            ta_errCount = ta_errCount + 1
          End If
        Else
          If argMode = 1 Then
            Printf("Semantic Type Error: Argument %d of '", ai + 1)
            PrintSlice(nPos, nLen)
            Printf("' is ByVal and cannot be passed ByRef\n")
            ta_errCount = ta_errCount + 1
          End If
        End If
      End If
    End For
    Return ta_funcs(fnIdx).retTy
  End If

  ' Built-in C runtime defaults: Malloc, Fopen, Calloc, Realloc, Free, Getc, Putc
  If SliceEqualsStr(nPos, nLen, "Malloc", 6) Or SliceEqualsStr(nPos, nLen, "Fopen", 5) Or SliceEqualsStr(nPos, nLen, "Calloc", 6) Or SliceEqualsStr(nPos, nLen, "Realloc", 7) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyPointer)
  End If

  If SliceEqualsStr(nPos, nLen, "Free", 4) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyNothing)
  End If

  If SliceEqualsStr(nPos, nLen, "Getc", 4) Or SliceEqualsStr(nPos, nLen, "Putc", 4) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyInt)
  End If

  ' Built-in stdio FILE* tier: Fclose, Fseek, Remove (int) / Ftell, Fread, Fwrite, StrLen (long) / GetEnv (pointer)
  If SliceEqualsStr(nPos, nLen, "Fclose", 6) Or SliceEqualsStr(nPos, nLen, "Fseek", 5) Or SliceEqualsStr(nPos, nLen, "Remove", 6) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyInt)
  End If
  If SliceEqualsStr(nPos, nLen, "Ftell", 5) Or SliceEqualsStr(nPos, nLen, "Fread", 5) Or SliceEqualsStr(nPos, nLen, "Fwrite", 6) Or SliceEqualsStr(nPos, nLen, "StrLen", 6) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyLong)
  End If
  If SliceEqualsStr(nPos, nLen, "GetEnv", 6) Then
    TaRejectHostOnlyBuiltin(nPos, nLen)
    TaCheckBuiltinArgs(aStart, aCount)
    Return TaMakePrim(TyPointer)
  End If

  Dim uIdx = -1, vIdx = -1 As Integer
  Dim uMatch As Integer = TaFindUnqualUnionVariant(nPos, nLen, ByRef uIdx, ByRef vIdx)
  If uMatch = 1 Then
    Dim argIds(64) As Integer
    For ai = 0 To aCount - 1 Do
      Dim aNode As Integer = g_kids(aStart + ai)
      If g_nodes(aNode).op = 1 Then
        Printf(MSG_TA_UNION_BYREF)
        ta_errCount = ta_errCount + 1
      End If
      argIds(ai) = g_nodes(aNode).left
    End For
    Return TaCheckUnionConstruct(uIdx, nPos, nLen, argIds, aCount)
  End If
  If uMatch > 1 Then
    Printf("Semantic Type Error: Ambiguous union variant '")
    PrintSlice(nPos, nLen)
    Printf("' (qualify with UnionName.Variant)\n")
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If

  If TaHasPrivateFuncOther(nPos, nLen) Then
    Printf("Semantic Type Error: Cannot access Private function '")
    PrintSlice(nPos, nLen)
    Printf("' from included module (mark it Internal to share across files)\n")
    ta_errCount = ta_errCount + 1
    Return TaMakePrim(TyInt)
  End If

  Printf("Semantic Type Error: Undefined function or constructor: ")
  PrintSlice(nPos, nLen)
  Printf("\n")
  ta_errCount = ta_errCount + 1
  Return TaMakePrim(TyInt)
End Function
Public Function TaCheckIndirectCall(fpTy As TypeInfo, aStart, aCount, argsAreNdArg As Integer) As TypeInfo
  If (fpTy.arrLen <> 0) Or (fpTy.kind <> TyFuncPtr) Or (fpTy.typeIdx < 0) Or (fpTy.typeIdx >= ta_fpSigCount) Then
    Printf(MSG_TA_FP_CALL_NON_FP)
    ta_errCount = ta_errCount + 1
    For ai = 0 To aCount - 1 Do
      Dim kid As Integer = g_kids(aStart + ai)
      If argsAreNdArg = 1 Then
        TaTypeOfExpr(g_nodes(kid).left)
      Else
        TaTypeOfExpr(kid)
      End If
    End For
    Return TaMakePrim(TyInt)
  End If
  Dim fs As TaFpSig = ta_fpSigs(fpTy.typeIdx)
  If aCount <> fs.paramCount Then
    Printf("Semantic Type Error: Function pointer call expects %d argument(s), got %d\n", fs.paramCount, aCount)
    ta_errCount = ta_errCount + 1
  End If
  For ai = 0 To aCount - 1 Do
    Dim kid As Integer = g_kids(aStart + ai)
    Dim argMode As Integer = 0
    Dim argExpr As Integer = kid
    If argsAreNdArg = 1 Then
      argMode = g_nodes(kid).op
      argExpr = g_nodes(kid).left
    End If
    Dim actualTy As TypeInfo = TaTypeOfExpr(argExpr)
    If ai < fs.paramCount Then
      Dim pInfo As TaParamInfo = ta_fpParams(fs.paramStart + ai)
      If pInfo.isByRef = 1 Then
        If argMode <> 1 Then
          ' v0.18.0: implicit ByRef binding — a bare lvalue binds to the
          ' callee's ByRef parameter. NdArg-wrapped args are normalized
          ' (op=1) so codegen passes the address; raw-arg calls (struct
          ' fields) rely on codegen consulting the callee's param mode.
          If TaIsLValue(argExpr) Then
            If argsAreNdArg = 1 Then
              g_nodes(kid).op = 1
            End If
          Else
            Printf("Semantic Type Error: Argument %d of function pointer call is ByRef; argument must be a variable, struct field, or array element\n", ai + 1)
            ta_errCount = ta_errCount + 1
          End If
        Else
          If Not TaIsLValue(argExpr) Then
            Printf("Semantic Type Error: ByRef argument must be a variable, struct field, or array element\n")
            ta_errCount = ta_errCount + 1
          End If
        End If
      Else
        If argMode = 1 Then
          Printf("Semantic Type Error: Argument %d of function pointer call is ByVal and cannot be passed ByRef\n", ai + 1)
          ta_errCount = ta_errCount + 1
        End If
      End If
      If Not TaIsAssignable(pInfo.ty, actualTy, argExpr) Then
        Printf("Semantic Type Error: Argument %d of function pointer call type mismatch: expected ", ai + 1)
        TaPrintType(pInfo.ty)
        Printf(", got ")
        TaPrintType(actualTy)
        Printf("\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
  End For
  Return fs.retTy
End Function
Public Function TaCheckIndirectCallOne(fpTy As TypeInfo, argExpr As Integer) As TypeInfo
  Dim fs As TaFpSig = ta_fpSigs(fpTy.typeIdx)
  Dim actualTy As TypeInfo = TaTypeOfExpr(argExpr)
  If fs.paramCount <> 1 Then
    Printf("Semantic Type Error: Function pointer call expects %d argument(s), got 1\n", fs.paramCount)
    ta_errCount = ta_errCount + 1
    Return fs.retTy
  End If
  Dim pInfo As TaParamInfo = ta_fpParams(fs.paramStart)
  If (pInfo.isByRef = 1) And (Not TaIsLValue(argExpr)) Then
    ' v0.18.0: implicit ByRef binding for single-arg FuncPtr/SubPtr calls
    ' (codegen passes the address via the callee's param mode).
    Printf("Semantic Type Error: Argument 1 of function pointer call is ByRef; argument must be a variable, struct field, or array element\n")
    ta_errCount = ta_errCount + 1
  End If
  If Not TaIsAssignable(pInfo.ty, actualTy, argExpr) Then
    Printf("Semantic Type Error: Argument 1 of function pointer call type mismatch: expected ")
    TaPrintType(pInfo.ty)
    Printf(", got ")
    TaPrintType(actualTy)
    Printf("\n")
    ta_errCount = ta_errCount + 1
  End If
  Return fs.retTy
End Function
