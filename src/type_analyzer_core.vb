Structure TaEnumInfo
  Dim namePos, nameLen, memStart, memCount, isPrivate, modId As Integer
End Structure
Structure TaEnumMem
  Dim namePos, nameLen As Integer
End Structure
Structure TaStructInfo
  Dim namePos, nameLen, fieldStart, fieldCount, isPrivate, modId As Integer
End Structure
Structure TaUnionInfo
  Dim namePos, nameLen, varStart, varCount, isPrivate, modId As Integer
End Structure
Structure TaUnionVar
  Dim namePos, nameLen, fieldStart, fieldCount As Integer
End Structure
Structure TaFieldInfo
  Dim namePos, nameLen As Integer, ty As TypeInfo
End Structure
Structure TaGlobalInfo
  Dim namePos, nameLen, isPrivate, modId, initNode As Integer, ty As TypeInfo
End Structure
Structure TaParamInfo
  Dim isByRef As Integer, ty As TypeInfo
End Structure
Structure TaFuncInfo
  Dim namePos, nameLen, isExtern, isVariadic, isPrivate, isAsync, modId, paramStart, paramCount As Integer
  Dim aliasPos, aliasLen As Integer
  Dim retTy, bodyRetTy As TypeInfo
End Structure
Structure TaLocalSym
  Dim namePos, nameLen As Integer, ty As TypeInfo
  ' v0.19.0: function-level Dim scoping. scopeId = block scope the local was
  ' declared in (drives the shadow-vs-redeclare rule); isDim = 1 for Dim/Static
  ' declarations, which survive block ends (compacted to function scope) while
  ' loop variables and Match payload bindings stay block-local.
  Dim scopeId, isDim As Integer
End Structure
Structure TaLabelInfo
  Dim namePos, nameLen, scopeId, deferCnt, totalDefers As Integer
End Structure
Structure TaOpInfo
  Dim opTok, isPrivate, modId, paramStart, paramCount As Integer
  Dim retTy As TypeInfo
End Structure
Structure TaFpSig
  Dim isSub, paramStart, paramCount As Integer
  Dim retTy As TypeInfo
End Structure
Public Static ta_enums() As TaEnumInfo, ta_enumMems() As TaEnumMem
Public Static ta_structs() As TaStructInfo, ta_fields() As TaFieldInfo
Public Static ta_unions() As TaUnionInfo, ta_unionVars() As TaUnionVar
Public Static ta_globals() As TaGlobalInfo, ta_funcs() As TaFuncInfo
Public Static ta_ops() As TaOpInfo
Public Static ta_params() As TaParamInfo, ta_locals() As TaLocalSym
Public Static ta_fpSigs() As TaFpSig, ta_fpParams() As TaParamInfo
Public Static ta_scopeParent() As Integer, ta_scopeDeferCnt() As Integer
Public Static ta_labels(128) As TaLabelInfo
Public Static ta_withTys(16) As TypeInfo
Public Static ta_enumCount, ta_enumMemCount, ta_structCount, ta_fieldCount, ta_unionCount, ta_unionVarCount, ta_globalCount, ta_funcCount, ta_opCount, ta_paramCount, ta_fpSigCount, ta_fpParamCount, ta_localCount, ta_labelCount, ta_withDepth, ta_loopDepth, ta_deferDepth, ta_curScopeId, ta_nextScopeId, ta_curDeferTotal, ta_curModId, ta_errCount As Integer = 0
Public Static ta_altModId = -1, ta_ptrSize = 8, ta_curFrameReported = 0, ta_isFreestanding = 0 As Integer
Public Static ta_maxStackBytes = 65536, ta_curFrameBytes = 0 As Long
Public Static ta_curRetTy As TypeInfo
Public Sub TaSetTarget(targetId As Integer)
  If targetId = TgtArmM Then
    ta_ptrSize = 4
    ta_maxStackBytes = 4096
    ta_isFreestanding = 1
  Else
    ta_ptrSize = 8
    ta_maxStackBytes = 65536
    ta_isFreestanding = 0
  End If
End Sub
Public Sub TaSetMaxStack(bytes As Long)
  If bytes >= 0 Then
    ta_maxStackBytes = bytes
  End If
End Sub
Public Sub TaUnionLayout(uIdx As Integer, ByRef outMaxPaySz As Long, ByRef outMaxPayAl As Integer)
  outMaxPaySz = 0
  outMaxPayAl = 1
  If (uIdx < 0) Or (uIdx >= ta_unionCount) Then
    Return
  End If
  Dim vst = ta_unions(uIdx).varStart, vcnt = ta_unions(uIdx).varCount As Integer
  For vi = 0 To vcnt - 1 Do
    Dim fst = ta_unionVars(vst + vi).fieldStart, fcnt = ta_unionVars(vst + vi).fieldCount As Integer
    If fcnt > 0 Then
      Dim off As Long = 0
      Dim vAl As Integer = 1
      For fi = 0 To fcnt - 1 Do
        Dim fty As TypeInfo = ta_fields(fst + fi).ty
        Dim fal As Integer = TaTypeAlign(fty)
        If fal > vAl Then
          vAl = fal
        End If
        Dim rem As Long = off Mod Long(fal)
        If rem <> 0 Then
          off = off + (Long(fal) - rem)
        End If
        off = off + TaTypeSize(fty)
      End For
      Dim remEnd As Long = off Mod Long(vAl)
      If remEnd <> 0 Then
        off = off + (Long(vAl) - remEnd)
      End If
      If off > outMaxPaySz Then
        outMaxPaySz = off
      End If
      If vAl > outMaxPayAl Then
        outMaxPayAl = vAl
      End If
    End If
  End For
End Sub
Public Function TaTypeAlign(ty As TypeInfo) As Integer
  If ty.arrLen < 0 Then
    Return ta_ptrSize
  End If
  Match ty.kind With
    Case TyByte, TyBoolean Then Return 1
    Case TyShort Then Return 2
    Case TyInt, TySingle, TyEnum Then Return 4
    Case TyLong, TyDouble Then Return 8
    Case TyUByte Then Return 1
    Case TyUShort Then Return 2
    Case TyUInt Then Return 4
    Case TyULong Then Return 8
    Case TyPointer, TyTask, TyFuncPtr Then Return ta_ptrSize
    Case TyArena Then Return 8
    Case TyStruct Then
      If (ty.typeIdx < 0) Or (ty.typeIdx >= ta_structCount) Then
        Return 8
      End If
      Dim maxAl As Integer = 1
      Dim fst As Integer = ta_structs(ty.typeIdx).fieldStart
      Dim fcnt As Integer = ta_structs(ty.typeIdx).fieldCount
      For i = 0 To fcnt - 1 Do
        Dim fal As Integer = TaTypeAlign(ta_fields(fst + i).ty)
        If fal > maxAl Then
          maxAl = fal
        End If
      End For
      Return maxAl
    Case TyUnion Then
      Dim maxSz As Long = 0
      Dim maxAl As Integer = 1
      TaUnionLayout(ty.typeIdx, ByRef maxSz, ByRef maxAl)
      If maxAl < 4 Then
        Return 4
      End If
      Return maxAl
    Case _ Then Return 4
  End Match
End Function
Public Function TaTypeSize(ty As TypeInfo) As Long
  If ty.arrLen < 0 Then
    Return Long(ta_ptrSize)
  End If
  Dim elemSz As Long = 4
  Match ty.kind With
    Case TyNothing Then elemSz = 0
    Case TyByte, TyBoolean Then elemSz = 1
    Case TyShort Then elemSz = 2
    Case TyInt, TySingle, TyEnum Then elemSz = 4
    Case TyLong, TyDouble Then elemSz = 8
    Case TyUByte Then elemSz = 1
    Case TyUShort Then elemSz = 2
    Case TyUInt Then elemSz = 4
    Case TyULong Then elemSz = 8
    Case TyPointer, TyTask, TyFuncPtr Then elemSz = Long(ta_ptrSize)
    Case TyArena Then elemSz = Long(ta_ptrSize) + 24
    Case TyStruct Then
      If (ty.typeIdx < 0) Or (ty.typeIdx >= ta_structCount) Then
        elemSz = 8
      Else
        Dim off As Long = 0
        Dim maxAl As Long = 1
        Dim fst As Integer = ta_structs(ty.typeIdx).fieldStart
        Dim fcnt As Integer = ta_structs(ty.typeIdx).fieldCount
        For i = 0 To fcnt - 1 Do
          Dim fty As TypeInfo = ta_fields(fst + i).ty
          Dim fal As Long = Long(TaTypeAlign(fty))
          If fal > maxAl Then
            maxAl = fal
          End If
          Dim rem As Long = off Mod fal
          If rem <> 0 Then
            off = off + (fal - rem)
          End If
          off = off + TaTypeSize(fty)
        End For
        Dim remEnd As Long = off Mod maxAl
        If remEnd <> 0 Then
          off = off + (maxAl - remEnd)
        End If
        If off = 0 Then
          off = 1
        End If
        elemSz = off
      End If
    Case TyUnion Then
      Dim maxPaySz As Long = 0
      Dim maxPayAl As Integer = 1
      TaUnionLayout(ty.typeIdx, ByRef maxPaySz, ByRef maxPayAl)
      If maxPaySz = 0 Then
        elemSz = 4
      Else
        Dim pAl As Long = Long(maxPayAl)
        Dim off As Long = 4
        Dim rem1 As Long = off Mod pAl
        If rem1 <> 0 Then
          off = off + (pAl - rem1)
        End If
        Dim pSz As Long = maxPaySz
        Dim rem2 As Long = pSz Mod pAl
        If rem2 <> 0 Then
          pSz = pSz + (pAl - rem2)
        End If
        off = off + pSz
        Dim uAl As Long = pAl
        If uAl < 4 Then
          uAl = 4
        End If
        Dim rem3 As Long = off Mod uAl
        If rem3 <> 0 Then
          off = off + (uAl - rem3)
        End If
        elemSz = off
      End If
    Case _ Then elemSz = 4
  End Match
  If ty.arrLen > 0 Then
    Return elemSz * Long(ty.arrLen)
  End If
  Return elemSz
End Function
Public Sub TaAccountStackLocal(nPos, nLen As Integer, ty As TypeInfo)
  Dim sz As Long = TaTypeSize(ty)
  Dim alignedSz As Long = sz
  Dim rem As Long = alignedSz Mod 8
  If rem <> 0 Then
    alignedSz = alignedSz + (8 - rem)
  End If
  ta_curFrameBytes = ta_curFrameBytes + alignedSz
  If (ta_maxStackBytes > 0) And (sz > ta_maxStackBytes) Then
    Printf("Semantic Type Error: Local variable '")
    PrintSlice(nPos, nLen)
    Printf("' requires %lld bytes on the stack, exceeding max stack limit (%lld bytes); use HeapAlloc, ArenaAlloc, or Static instead\n", sz, ta_maxStackBytes)
    ta_errCount = ta_errCount + 1
    ta_curFrameReported = 1
  End If
End Sub
Public Sub TaCheckFrameBudget(kindLabel As Pointer, namePos, nameLen As Integer)
  If (ta_maxStackBytes > 0) And (ta_curFrameBytes > ta_maxStackBytes) And (ta_curFrameReported = 0) Then
    If nameLen > 0 Then
      Printf("Semantic Type Error: %s '", kindLabel)
      PrintSlice(namePos, nameLen)
      Printf("' stack frame requires %lld bytes, exceeding max stack limit (%lld bytes); move large locals to HeapAlloc, ArenaAlloc, or Static (or pass --max-stack)\n", ta_curFrameBytes, ta_maxStackBytes)
    Else
      Printf("Semantic Type Error: %s stack frame requires %lld bytes, exceeding max stack limit (%lld bytes); move large locals to HeapAlloc, ArenaAlloc, or Static (or pass --max-stack)\n", kindLabel, ta_curFrameBytes, ta_maxStackBytes)
    End If
    ta_errCount = ta_errCount + 1
  End If
End Sub
Public Sub TaPrintType(ty As TypeInfo)
  Match ty.kind With
    Case TyNothing Then Printf("Nothing")
    Case TyInt Then Printf("Integer")
    Case TyByte Then Printf("Byte")
    Case TyShort Then Printf("Short")
    Case TyLong Then Printf("Long")
    Case TyUByte Then Printf("UByte")
    Case TyUShort Then Printf("UShort")
    Case TyUInt Then Printf("UInt")
    Case TyULong Then Printf("ULong")
    Case TySingle Then Printf("Single")
    Case TyDouble Then Printf("Double")
    Case TyBoolean Then Printf("Boolean")
    Case TyPointer Then Printf("Pointer")
    Case TyArena Then Printf("Arena")
    Case TyTask Then
      If ty.innerKind = TyNothing Then
        Printf("Task")
      Else
        Printf("Task(")
        Dim innerT As TypeInfo With ( kind = ty.innerKind, typeIdx = ty.typeIdx, arrLen = 0, namePos = ty.namePos, nameLen = ty.nameLen, innerKind = 0 )
        TaPrintType(innerT)
        Printf(")")
      End If
    Case TyStruct, TyEnum, TyUnion Then PrintSlice(ty.namePos, ty.nameLen)
    Case TyFuncPtr Then
      If (ty.typeIdx >= 0) And (ty.typeIdx < ta_fpSigCount) Then
        Dim fs As TaFpSig = ta_fpSigs(ty.typeIdx)
        If fs.isSub = 1 Then
          Printf("SubPtr(")
        Else
          Printf("FuncPtr(")
        End If
        For fi = 0 To fs.paramCount - 1 Do
          If fi > 0 Then
            Printf(", ")
          End If
          Dim fp As TaParamInfo = ta_fpParams(fs.paramStart + fi)
          If fp.isByRef = 1 Then
            Printf("ByRef ")
          End If
          TaPrintType(fp.ty)
        End For
        Printf(")")
        If fs.isSub = 0 Then
          Printf(" As ")
          TaPrintType(fs.retTy)
        End If
      Else
        Printf("FuncPtr")
      End If
    Case _ Then Printf("Unknown")
  End Match
  If ty.arrLen > 0 Then
    Printf("(%d)", ty.arrLen)
  Else
    If ty.arrLen = -1 Then
      Printf("()")
    End If
  End If
End Sub
Public Function TaMakePrim(k As Integer) As TypeInfo
  Dim t As TypeInfo With ( kind = k, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  Return t
End Function
Public Function TaFindEnum(pos, slen As Integer) As Integer
  For i = 0 To ta_enumCount - 1 Do
    If (ta_enums(i).isPrivate = 1) And ((ta_enums(i).modId = ta_curModId) Or ((ta_altModId >= 0) And (ta_enums(i).modId = ta_altModId))) And SlicesEqual(ta_enums(i).namePos, ta_enums(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To ta_enumCount - 1 Do
    If (ta_enums(i).isPrivate = 0) And SlicesEqual(ta_enums(i).namePos, ta_enums(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaHasPrivateEnumOther(pos, slen As Integer) As Boolean
  For i = 0 To ta_enumCount - 1 Do
    If (ta_enums(i).isPrivate = 1) And (ta_enums(i).modId <> ta_curModId) And SlicesEqual(ta_enums(i).namePos, ta_enums(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function TaHasEnumMem(eIdx, pos, slen As Integer) As Boolean
  Dim st = ta_enums(eIdx).memStart, cnt = ta_enums(eIdx).memCount, i = 0 As Integer
  While i < cnt Do
    If SlicesEqual(ta_enumMems(st + i).namePos, ta_enumMems(st + i).nameLen, pos, slen) Then
      Return True
    End If
    i = i + 1
  End While
  Return False
End Function
Public Function TaFindUnqualEnumMem(pos, slen As Integer, ByRef outEnumIdx As Integer) As Integer
  Dim matches As Integer = 0
  For i = 0 To ta_enumCount - 1 Do
    If (ta_enums(i).isPrivate = 0) Or (ta_enums(i).modId = ta_curModId) Then
      If TaHasEnumMem(i, pos, slen) Then
        outEnumIdx = i
        matches = matches + 1
      End If
    End If
  End For
  Return matches
End Function
Public Function TaFindUnion(pos, slen As Integer) As Integer
  For i = 0 To ta_unionCount - 1 Do
    If (ta_unions(i).isPrivate = 1) And ((ta_unions(i).modId = ta_curModId) Or ((ta_altModId >= 0) And (ta_unions(i).modId = ta_altModId))) And SlicesEqual(ta_unions(i).namePos, ta_unions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To ta_unionCount - 1 Do
    If (ta_unions(i).isPrivate = 0) And SlicesEqual(ta_unions(i).namePos, ta_unions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaHasPrivateUnionOther(pos, slen As Integer) As Boolean
  For i = 0 To ta_unionCount - 1 Do
    If (ta_unions(i).isPrivate = 1) And (ta_unions(i).modId <> ta_curModId) And SlicesEqual(ta_unions(i).namePos, ta_unions(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function TaFindUnionVariant(uIdx, vPos, vLen As Integer) As Integer
  Dim st = ta_unions(uIdx).varStart, cnt = ta_unions(uIdx).varCount As Integer
  For i = 0 To cnt - 1 Do
    If SlicesEqual(ta_unionVars(st + i).namePos, ta_unionVars(st + i).nameLen, vPos, vLen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaFindUnqualUnionVariant(vPos, vLen As Integer, ByRef outUIdx, outVIdx As Integer) As Integer
  Dim matches As Integer = 0
  For i = 0 To ta_unionCount - 1 Do
    If (ta_unions(i).isPrivate = 0) Or (ta_unions(i).modId = ta_curModId) Then
      Dim vi As Integer = TaFindUnionVariant(i, vPos, vLen)
      If vi >= 0 Then
        outUIdx = i
        outVIdx = vi
        matches = matches + 1
      End If
    End If
  End For
  Return matches
End Function
Public Function TaFindStruct(pos, slen As Integer) As Integer
  For i = 0 To ta_structCount - 1 Do
    If (ta_structs(i).isPrivate = 1) And ((ta_structs(i).modId = ta_curModId) Or ((ta_altModId >= 0) And (ta_structs(i).modId = ta_altModId))) And SlicesEqual(ta_structs(i).namePos, ta_structs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To ta_structCount - 1 Do
    If (ta_structs(i).isPrivate = 0) And SlicesEqual(ta_structs(i).namePos, ta_structs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaHasPrivateStructOther(pos, slen As Integer) As Boolean
  For i = 0 To ta_structCount - 1 Do
    If (ta_structs(i).isPrivate = 1) And (ta_structs(i).modId <> ta_curModId) And SlicesEqual(ta_structs(i).namePos, ta_structs(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function TaFindStructField(sIdx, pos, slen As Integer, ByRef outTy As TypeInfo) As Integer
  Dim st = ta_structs(sIdx).fieldStart, cnt = ta_structs(sIdx).fieldCount, i = 0 As Integer
  While i < cnt Do
    If SlicesEqual(ta_fields(st + i).namePos, ta_fields(st + i).nameLen, pos, slen) Then
      outTy = ta_fields(st + i).ty
      Return i
    End If
    i = i + 1
  End While
  Return -1
End Function
Public Function TaFindGlobal(pos, slen As Integer) As Integer
  For i = 0 To ta_globalCount - 1 Do
    If (ta_globals(i).isPrivate = 1) And (ta_globals(i).modId = ta_curModId) And SlicesEqual(ta_globals(i).namePos, ta_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To ta_globalCount - 1 Do
    If (ta_globals(i).isPrivate = 0) And SlicesEqual(ta_globals(i).namePos, ta_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaHasPrivateGlobalOther(pos, slen As Integer) As Boolean
  For i = 0 To ta_globalCount - 1 Do
    If (ta_globals(i).isPrivate = 1) And (ta_globals(i).modId <> ta_curModId) And SlicesEqual(ta_globals(i).namePos, ta_globals(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function TaFindFunc(pos, slen As Integer) As Integer
  For i = 0 To ta_funcCount - 1 Do
    If (ta_funcs(i).isPrivate = 1) And (ta_funcs(i).modId = ta_curModId) And SlicesEqual(ta_funcs(i).namePos, ta_funcs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To ta_funcCount - 1 Do
    If (ta_funcs(i).isPrivate = 0) And SlicesEqual(ta_funcs(i).namePos, ta_funcs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function TaHasPrivateFuncOther(pos, slen As Integer) As Boolean
  For i = 0 To ta_funcCount - 1 Do
    If (ta_funcs(i).isPrivate = 1) And (ta_funcs(i).modId <> ta_curModId) And SlicesEqual(ta_funcs(i).namePos, ta_funcs(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function TaFindLocal(pos, slen As Integer) As Integer
  Dim i As Integer = ta_localCount - 1
  While i >= 0 Do
    If SlicesEqual(ta_locals(i).namePos, ta_locals(i).nameLen, pos, slen) Then
      Return i
    End If
    i = i - 1
  End While
  Return -1
End Function
Public Function TaLookupVar(pos, slen As Integer, ByRef outTy As TypeInfo) As Boolean
  Dim li As Integer = TaFindLocal(pos, slen)
  If li >= 0 Then
    outTy = ta_locals(li).ty
    Return True
  End If
  Dim gi As Integer = TaFindGlobal(pos, slen)
  If gi >= 0 Then
    outTy = ta_globals(gi).ty
    Return True
  End If
  Return False
End Function
Public Function TaRegisterFpSigFromNode(sigNodeId As Integer) As Integer
  If (sigNodeId < 0) Or (g_nodes(sigNodeId).kind <> NdFuncPtrType) Then
    Return -1
  End If
  Dim pc As Integer = g_nodes(sigNodeId).childCount
  Dim pBuf(64) As TaParamInfo
  For i = 0 To pc - 1 Do
    Dim pn As Integer = g_kids(g_nodes(sigNodeId).firstChild + i)
    Dim pty As TypeInfo = TaResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
    pBuf(i) = TaParamInfo With ( isByRef = g_nodes(pn).op, ty = pty )
  End For
  Dim rTy As TypeInfo = TaMakePrim(TyNothing)
  If (g_nodes(sigNodeId).op = 0) And (g_nodes(sigNodeId).left >= 0) Then
    Dim rn As Integer = g_nodes(sigNodeId).left
    rTy = TaResolveTypeEx(g_nodes(rn).tyKind, g_nodes(rn).tyInnerKind, 0, g_nodes(rn).tyNamePos, g_nodes(rn).tyNameLen)
  End If
  Dim pStart As Integer = ta_fpParamCount
  For i = 0 To pc - 1 Do
    If ta_fpParamCount < 4096 Then
      ta_fpParams(ta_fpParamCount) = pBuf(i)
      ta_fpParamCount = ta_fpParamCount + 1
    End If
  End For
  Dim idx As Integer = ta_fpSigCount
  If idx < 1024 Then
    ta_fpSigs(idx) = TaFpSig With ( isSub = g_nodes(sigNodeId).op, paramStart = pStart, paramCount = pc, retTy = rTy )
    ta_fpSigCount = ta_fpSigCount + 1
  End If
  Return idx
End Function
Public Function TaRegisterFpSigFromFunc(fnIdx As Integer) As Integer
  Dim fi As TaFuncInfo = ta_funcs(fnIdx)
  Dim pStart As Integer = ta_fpParamCount
  For i = 0 To fi.paramCount - 1 Do
    If ta_fpParamCount < 4096 Then
      ta_fpParams(ta_fpParamCount) = ta_params(fi.paramStart + i)
      ta_fpParamCount = ta_fpParamCount + 1
    End If
  End For
  Dim isSub As Integer = 0
  If fi.retTy.kind = TyNothing Then
    isSub = 1
  End If
  Dim idx As Integer = ta_fpSigCount
  If idx < 1024 Then
    ta_fpSigs(idx) = TaFpSig With ( isSub = isSub, paramStart = pStart, paramCount = fi.paramCount, retTy = fi.retTy )
    ta_fpSigCount = ta_fpSigCount + 1
  End If
  Return idx
End Function
Public Function TaFpSigsEqual(s1, s2 As Integer) As Boolean
  If s1 = s2 Then
    Return True
  End If
  If (s1 < 0) Or (s2 < 0) Or (s1 >= ta_fpSigCount) Or (s2 >= ta_fpSigCount) Then
    Return False
  End If
  Dim f1 As TaFpSig = ta_fpSigs(s1)
  Dim f2 As TaFpSig = ta_fpSigs(s2)
  If (f1.isSub <> f2.isSub) Or (f1.paramCount <> f2.paramCount) Then
    Return False
  End If
  If Not TaTypesEqual(f1.retTy, f2.retTy) Then
    Return False
  End If
  For i = 0 To f1.paramCount - 1 Do
    Dim p1 As TaParamInfo = ta_fpParams(f1.paramStart + i)
    Dim p2 As TaParamInfo = ta_fpParams(f2.paramStart + i)
    If p1.isByRef <> p2.isByRef Then
      Return False
    End If
    If Not TaTypesEqual(p1.ty, p2.ty) Then
      Return False
    End If
  End For
  Return True
End Function
