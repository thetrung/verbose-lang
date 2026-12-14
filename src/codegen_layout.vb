Public Function CgOpParamMatchesLit(paramTy As TypeInfo, argTy As TypeInfo, argNode As Integer) As Boolean
  If CgTypesMatch(paramTy, argTy) Then
    Return True
  End If
  If (paramTy.arrLen = 0) And ((paramTy.kind = TySingle) Or (paramTy.kind = TyDouble)) And IsFloatLitNode(argNode) Then
    Return True
  End If
  Dim pk As Integer = NormKind(paramTy.kind)
  If (paramTy.arrLen = 0) And ((pk = TyByte) Or (pk = TyShort) Or (pk = TyInt) Or (pk = TyLong) Or (pk = TyUByte) Or (pk = TyUShort) Or (pk = TyUInt) Or (pk = TyULong)) And IsIntLitNode(argNode) Then
    Return True
  End If
  Return False
End Function
Public Function CgFindUnaryOp(opTok As Integer, t As TypeInfo) As Integer
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 1) And (cg_ops(i).modId = cg_curModId) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 1) Then
      If CgTypesMatch(cg_params(cg_ops(i).paramStart).ty, t) Then
        Return i
      End If
    End If
  End For
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 0) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 1) Then
      If CgTypesMatch(cg_params(cg_ops(i).paramStart).ty, t) Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function CgFindBinOp(opTok As Integer, t1 As TypeInfo, e1 As Integer, t2 As TypeInfo, e2 As Integer) As Integer
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 1) And (cg_ops(i).modId = cg_curModId) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = cg_params(cg_ops(i).paramStart).ty
      Dim p1 As TypeInfo = cg_params(cg_ops(i).paramStart + 1).ty
      If CgTypesMatch(p0, t1) And CgTypesMatch(p1, t2) Then
        Return i
      End If
    End If
  End For
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 0) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = cg_params(cg_ops(i).paramStart).ty
      Dim p1 As TypeInfo = cg_params(cg_ops(i).paramStart + 1).ty
      If CgTypesMatch(p0, t1) And CgTypesMatch(p1, t2) Then
        Return i
      End If
    End If
  End For
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 1) And (cg_ops(i).modId = cg_curModId) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = cg_params(cg_ops(i).paramStart).ty
      Dim p1 As TypeInfo = cg_params(cg_ops(i).paramStart + 1).ty
      If CgOpParamMatchesLit(p0, t1, e1) And CgOpParamMatchesLit(p1, t2, e2) Then
        Return i
      End If
    End If
  End For
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).isPrivate = 0) And (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = cg_params(cg_ops(i).paramStart).ty
      Dim p1 As TypeInfo = cg_params(cg_ops(i).paramStart + 1).ty
      If CgOpParamMatchesLit(p0, t1, e1) And CgOpParamMatchesLit(p1, t2, e2) Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function CgHasBoolStructOp(opTok As Integer) As Boolean
  For i = 0 To cg_opCount - 1 Do
    If (cg_ops(i).opTok = opTok) And (cg_ops(i).paramCount = 2) Then
      Dim p0 As TypeInfo = cg_params(cg_ops(i).paramStart).ty
      If (p0.arrLen = 0) And (p0.kind = TyBoolean) Then
        Return True
      End If
    End If
  End For
  Return False
End Function
Public Sub CgEmitOpName(opTok, arity As Integer)
  Match opTok With
    Case TkPlus Then fprintf(cg_out, "add")
    Case TkMinus Then
      If arity = 1 Then
        fprintf(cg_out, "neg")
      Else
        fprintf(cg_out, "sub")
      End If
    Case TkStar Then fprintf(cg_out, "mul")
    Case TkSlash Then fprintf(cg_out, "div")
    Case TkMod Then fprintf(cg_out, "mod")
    Case TkAmp Then fprintf(cg_out, "amp")
    Case TkEq Then fprintf(cg_out, "eq")
    Case TkNeq Then fprintf(cg_out, "neq")
    Case TkLt Then fprintf(cg_out, "lt")
    Case TkGt Then fprintf(cg_out, "gt")
    Case TkLe Then fprintf(cg_out, "le")
    Case TkGe Then fprintf(cg_out, "ge")
    Case TkAnd Then fprintf(cg_out, "and")
    Case TkOr Then fprintf(cg_out, "or")
    Case TkXor Then fprintf(cg_out, "xor")
    Case TkShl Then fprintf(cg_out, "shl")
    Case TkShr Then fprintf(cg_out, "shr")
    Case TkNot Then fprintf(cg_out, "not")
    Case _ Then fprintf(cg_out, "op%d", opTok)
  End Match
End Sub
Public Sub CgEmitTypeTag(ty As TypeInfo)
  Match ty.kind With
    Case TyInt, TyEnum Then fprintf(cg_out, "i32")
    Case TyByte Then fprintf(cg_out, "i8")
    Case TyShort Then fprintf(cg_out, "i16")
    Case TyLong Then fprintf(cg_out, "i64")
    Case TyUByte Then fprintf(cg_out, "ui8")
    Case TyUShort Then fprintf(cg_out, "ui16")
    Case TyUInt Then fprintf(cg_out, "ui32")
    Case TyULong Then fprintf(cg_out, "ui64")
    Case TySingle Then fprintf(cg_out, "f32")
    Case TyDouble Then fprintf(cg_out, "f64")
    Case TyBoolean Then fprintf(cg_out, "bool")
    Case TyPointer, TyTask, TyFuncPtr Then fprintf(cg_out, "ptr")
    Case TyArena Then fprintf(cg_out, "arena")
    Case TyStruct Then
      If ty.typeIdx >= 0 Then
        CgEmitSlice(cg_structs(ty.typeIdx).namePos, cg_structs(ty.typeIdx).nameLen)
      Else
        CgEmitSlice(ty.namePos, ty.nameLen)
      End If
    Case TyUnion Then
      If ty.typeIdx >= 0 Then
        CgEmitSlice(cg_unions(ty.typeIdx).namePos, cg_unions(ty.typeIdx).nameLen)
      Else
        CgEmitSlice(ty.namePos, ty.nameLen)
      End If
    Case _ Then fprintf(cg_out, "unk")
  End Match
End Sub
Public Sub CgEmitOpSymName(opIdx As Integer)
  Dim oi As CgOpInfo = cg_ops(opIdx)
  If (oi.isPrivate = 1) And (oi.modId > 0) Then
    fprintf(cg_out, "__mod%d_", oi.modId)
  End If
  fprintf(cg_out, "__vb_op_")
  CgEmitOpName(oi.opTok, oi.paramCount)
  For pi = 0 To oi.paramCount - 1 Do
    fprintf(cg_out, "_")
    CgEmitTypeTag(cg_params(oi.paramStart + pi).ty)
  End For
End Sub
Public Function CgRegisterFpSigFromNode(sigNodeId As Integer) As Integer
  If (sigNodeId < 0) Or (g_nodes(sigNodeId).kind <> NdFuncPtrType) Then
    Return -1
  End If
  Dim pc As Integer = g_nodes(sigNodeId).childCount
  Dim pBuf(64) As CgParamInfo
  For i = 0 To pc - 1 Do
    Dim pn As Integer = g_kids(g_nodes(sigNodeId).firstChild + i)
    Dim pty As TypeInfo = CgResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
    pBuf(i) = CgParamInfo With ( isByRef = g_nodes(pn).op, namePos = g_nodes(pn).intVal, nameLen = g_nodes(pn).lenVal, ty = pty )
  End For
  Dim rTy As TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  If (g_nodes(sigNodeId).op = 0) And (g_nodes(sigNodeId).left >= 0) Then
    Dim rn As Integer = g_nodes(sigNodeId).left
    rTy = CgResolveTypeEx(g_nodes(rn).tyKind, g_nodes(rn).tyInnerKind, 0, g_nodes(rn).tyNamePos, g_nodes(rn).tyNameLen)
  End If
  Dim pStart As Integer = cg_fpParamCount
  For i = 0 To pc - 1 Do
    If cg_fpParamCount < 4096 Then
      cg_fpParams(cg_fpParamCount) = pBuf(i)
      cg_fpParamCount = cg_fpParamCount + 1
    End If
  End For
  Dim idx As Integer = cg_fpSigCount
  If idx < 1024 Then
    cg_fpSigs(idx) = CgFpSig With ( isSub = g_nodes(sigNodeId).op, paramStart = pStart, paramCount = pc, retTy = rTy )
    cg_fpSigCount = cg_fpSigCount + 1
  End If
  Return idx
End Function
Public Function CgRegisterFpSigFromFunc(fnIdx As Integer) As Integer
  Dim fi As CgFuncInfo = cg_funcs(fnIdx)
  Dim pStart As Integer = cg_fpParamCount
  For i = 0 To fi.paramCount - 1 Do
    If cg_fpParamCount < 4096 Then
      cg_fpParams(cg_fpParamCount) = cg_params(fi.paramStart + i)
      cg_fpParamCount = cg_fpParamCount + 1
    End If
  End For
  Dim isSub As Integer = 0
  If fi.retTy.kind = TyNothing Then
    isSub = 1
  End If
  Dim idx As Integer = cg_fpSigCount
  If idx < 1024 Then
    cg_fpSigs(idx) = CgFpSig With ( isSub = isSub, paramStart = pStart, paramCount = fi.paramCount, retTy = fi.retTy )
    cg_fpSigCount = cg_fpSigCount + 1
  End If
  Return idx
End Function
Public Function CgFuncNeedsFpWrap(fnIdx As Integer) As Boolean
  If (fnIdx < 0) Or (cg_funcs(fnIdx).isExtern = 0) Or (cg_funcs(fnIdx).isVariadic = 1) Then
    Return False
  End If
  Dim rTy As TypeInfo = cg_funcs(fnIdx).retTy
  If (rTy.kind = TyStruct) And (rTy.arrLen = 0) And (rTy.typeIdx >= 0) Then
    Return True
  End If
  For i = 0 To cg_funcs(fnIdx).paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(cg_funcs(fnIdx).paramStart + i)
    If (p.isByRef = 0) And (p.ty.kind = TyStruct) And (p.ty.arrLen = 0) And (p.ty.typeIdx >= 0) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function CgResolveTypeEx(rawKind, rawInnerKind, arrLen, nPos, nLen As Integer) As TypeInfo
  Dim res As TypeInfo With (
    kind = rawKind,
    typeIdx = -1,
    arrLen = arrLen,
    namePos = nPos,
    nameLen = nLen,
    innerKind = rawInnerKind
  )
  If rawKind = TyArena Then
    cg_usesArena = 1
  End If
  If rawKind = TyFuncPtr Then
    res.typeIdx = CgRegisterFpSigFromNode(nPos)
    Return res
  End If
  If rawKind = TyStruct Then
    Dim eIdx As Integer = CgFindEnum(nPos, nLen)
    If eIdx >= 0 Then
      res.kind = TyEnum
      res.typeIdx = eIdx
    Else
      Dim uIdx As Integer = CgFindUnion(nPos, nLen)
      If uIdx >= 0 Then
        res.kind = TyUnion
        res.typeIdx = uIdx
      Else
        Dim sIdx As Integer = CgFindStruct(nPos, nLen)
        res.typeIdx = sIdx
      End If
    End If
  Else
    If (rawKind = TyTask) And (rawInnerKind = TyFuncPtr) Then
      res.typeIdx = CgRegisterFpSigFromNode(nPos)
    Else
      If (rawKind = TyTask) And (rawInnerKind = TyStruct) Then
        Dim eIdx As Integer = CgFindEnum(nPos, nLen)
        If eIdx >= 0 Then
          res.innerKind = TyEnum
          res.typeIdx = eIdx
        Else
          Dim uIdx As Integer = CgFindUnion(nPos, nLen)
          If uIdx >= 0 Then
            res.innerKind = TyUnion
            res.typeIdx = uIdx
          Else
            Dim sIdx As Integer = CgFindStruct(nPos, nLen)
            res.typeIdx = sIdx
          End If
        End If
      End If
    End If
  End If
  Return res
End Function
Public Function CgResolveType(rawKind, arrLen, nPos, nLen As Integer) As TypeInfo
  Return CgResolveTypeEx(rawKind, TyNothing, arrLen, nPos, nLen)
End Function
Public Function CgIsAggregate(ty As TypeInfo) As Boolean
  If ty.arrLen > 0 Then
    Return True
  End If
  If ty.arrLen < 0 Then
    Return False
  End If
  If (ty.kind = TyArena) Or (ty.kind = TyStruct) Or (ty.kind = TyUnion) Then
    Return True
  End If
  Return False
End Function
Public Function CgElemType(ty As TypeInfo) As TypeInfo
  Dim e As TypeInfo With (
    kind = ty.kind,
    typeIdx = ty.typeIdx,
    arrLen = 0,
    namePos = ty.namePos,
    nameLen = ty.nameLen,
    innerKind = ty.innerKind
  )
  Return e
End Function
Public Sub CgComputeUnionLayout(uIdx As Integer, ByRef outMaxSz, outMaxAl As Integer)
  outMaxSz = 0
  outMaxAl = 1
  If (uIdx < 0) Or (uIdx >= cg_unionCount) Then
    Return
  End If
  Dim vst = cg_unions(uIdx).varStart, vcnt = cg_unions(uIdx).varCount As Integer
  For vi = 0 To vcnt - 1 Do
    Dim fst = cg_unionVars(vst + vi).fieldStart, fcnt = cg_unionVars(vst + vi).fieldCount As Integer
    If fcnt > 0 Then
      Dim off As Integer = 0
      Dim vAl As Integer = 1
      For fi = 0 To fcnt - 1 Do
        Dim fty As TypeInfo = cg_fields(fst + fi).ty
        Dim fal As Integer = CgTypeAlign(fty)
        If fal > vAl Then
          vAl = fal
        End If
        off = CgAlignUp(off, fal) + CgTypeSize(fty)
      End For
      off = CgAlignUp(off, vAl)
      If off > outMaxSz Then
        outMaxSz = off
      End If
      If vAl > outMaxAl Then
        outMaxAl = vAl
      End If
    End If
  End For
End Sub
Public Function CgUnionSize(uIdx As Integer) As Integer
  Dim maxSz = 0, maxAl = 1 As Integer
  CgComputeUnionLayout(uIdx, ByRef maxSz, ByRef maxAl)
  If maxSz = 0 Then
    Return 4
  End If
  Dim off As Integer = CgAlignUp(4, maxAl) + CgAlignUp(maxSz, maxAl)
  Dim uAl As Integer = maxAl
  If uAl < 4 Then
    uAl = 4
  End If
  Return CgAlignUp(off, uAl)
End Function
Public Sub CgEmitUnionPayloadLlvmType(uIdx, vIdx As Integer)
  Dim vInfo As CgUnionVar = cg_unionVars(cg_unions(uIdx).varStart + vIdx)
  fprintf(cg_out, "{ ")
  For fi = 0 To vInfo.fieldCount - 1 Do
    If fi > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitLlvmType(cg_fields(vInfo.fieldStart + fi).ty)
  End For
  fprintf(cg_out, " }")
End Sub
Public Function CgBaseAlign(kind As Integer, typeIdx As Integer) As Integer
  Match kind With
    Case TyByte, TyBoolean, TyNothing Then Return 1
    Case TyShort Then Return 2
    Case TyInt, TyEnum, TySingle Then Return 4
    Case TyPointer, TyTask, TyFuncPtr Then Return cg_ptrAlign
    Case TyLong, TyArena, TyDouble Then Return 8
    Case TyUByte Then Return 1
    Case TyUShort Then Return 2
    Case TyUInt Then Return 4
    Case TyULong Then Return 8
    Case TyStruct Then
      If typeIdx < 0 Then
        Return 8
      End If
      Dim st As Integer = cg_structs(typeIdx).fieldStart
      Dim cnt As Integer = cg_structs(typeIdx).fieldCount
      Dim mx As Integer = 1
      For i = 0 To cnt - 1 Do
        Dim fa As Integer = CgTypeAlign(cg_fields(st + i).ty)
        If fa > mx Then
          mx = fa
        End If
      End For
      Return mx
    Case TyUnion Then
      Dim maxSz = 0, maxAl = 1 As Integer
      CgComputeUnionLayout(typeIdx, ByRef maxSz, ByRef maxAl)
      If maxAl < 4 Then
        Return 4
      End If
      Return maxAl
    Case _ Then Return 8
  End Match
End Function
Public Function CgTypeAlign(ty As TypeInfo) As Integer
  If ty.arrLen < 0 Then
    Return cg_ptrAlign
  End If
  Return CgBaseAlign(ty.kind, ty.typeIdx)
End Function
Public Function CgAlignUp(off As Integer, a As Integer) As Integer
  If a <= 1 Then
    Return off
  End If
  Return ((off + a - 1) / a) * a
End Function
Public Function CgStructSize(structIdx As Integer) As Integer
  If structIdx < 0 Then
    Return 16
  End If
  Dim st As Integer = cg_structs(structIdx).fieldStart
  Dim cnt As Integer = cg_structs(structIdx).fieldCount
  Dim off As Integer = 0
  Dim mx As Integer = 1
  For i = 0 To cnt - 1 Do
    Dim fty As TypeInfo = cg_fields(st + i).ty
    Dim a As Integer = CgTypeAlign(fty)
    If a > mx Then
      mx = a
    End If
    off = CgAlignUp(off, a) + CgTypeSize(fty)
  End For
  Dim total As Integer = CgAlignUp(off, mx)
  If total = 0 Then
    Return 8
  End If
  Return total
End Function
Public Function CgTypeSize(ty As TypeInfo) As Integer
  If ty.arrLen < 0 Then
    Return cg_ptrSize
  End If
  Dim elemSz As Integer = 0
  Match ty.kind With
    Case TyByte, TyBoolean Then elemSz = 1
    Case TyShort Then elemSz = 2
    Case TyInt, TyEnum, TySingle Then elemSz = 4
    Case TyPointer, TyTask, TyFuncPtr Then elemSz = cg_ptrSize
    Case TyLong, TyDouble Then elemSz = 8
    Case TyUByte Then elemSz = 1
    Case TyUShort Then elemSz = 2
    Case TyUInt Then elemSz = 4
    Case TyULong Then elemSz = 8
    Case TyArena Then elemSz = 24
    Case TyStruct Then elemSz = CgStructSize(ty.typeIdx)
    Case TyUnion Then elemSz = CgUnionSize(ty.typeIdx)
    Case _ Then elemSz = 0
  End Match
  If ty.arrLen > 0 Then
    Return ty.arrLen * elemSz
  End If
  Return elemSz
End Function
Public Sub CgEmitBaseLlvmType(kind As Integer, typeIdx As Integer, nPos As Integer, nLen As Integer)
  Match kind With
    Case TyNothing Then fprintf(cg_out, "void")
    Case TyInt, TyEnum Then fprintf(cg_out, "i32")
    Case TyByte Then fprintf(cg_out, "i8")
    Case TyShort Then fprintf(cg_out, "i16")
    Case TyLong Then fprintf(cg_out, "i64")
    Case TyUByte Then fprintf(cg_out, "i8")
    Case TyUShort Then fprintf(cg_out, "i16")
    Case TyUInt Then fprintf(cg_out, "i32")
    Case TyULong Then fprintf(cg_out, "i64")
    Case TySingle Then fprintf(cg_out, "float")
    Case TyDouble Then fprintf(cg_out, "double")
    Case TyBoolean Then fprintf(cg_out, "i1")
    Case TyPointer, TyTask, TyFuncPtr Then fprintf(cg_out, "ptr")
    Case TyArena Then
      cg_usesArena = 1
      fprintf(cg_out, "%%struct.__vb_arena")
    Case TyStruct Then
      fprintf(cg_out, "%%struct.")
      If typeIdx >= 0 Then
        CgEmitSlice(cg_structs(typeIdx).namePos, cg_structs(typeIdx).nameLen)
      Else
        CgEmitSlice(nPos, nLen)
      End If
    Case TyUnion Then
      fprintf(cg_out, "%%union.")
      If typeIdx >= 0 Then
        CgEmitSlice(cg_unions(typeIdx).namePos, cg_unions(typeIdx).nameLen)
      Else
        CgEmitSlice(nPos, nLen)
      End If
    Case _ Then fprintf(cg_out, "i32")
  End Match
End Sub
Public Sub CgEmitLlvmType(ty As TypeInfo)
  If ty.arrLen < 0 Then
    fprintf(cg_out, "ptr")
    Return
  End If
  If ty.arrLen > 0 Then
    fprintf(cg_out, "[%d x ", ty.arrLen)
    CgEmitBaseLlvmType(ty.kind, ty.typeIdx, ty.namePos, ty.nameLen)
    fprintf(cg_out, "]")
    Return
  End If
  CgEmitBaseLlvmType(ty.kind, ty.typeIdx, ty.namePos, ty.nameLen)
End Sub
Public Sub CgEmitParamLlvmType(p As CgParamInfo)
  If (p.isByRef = 1) Or (p.ty.arrLen <> 0) Or (p.ty.kind = TyStruct) Or (p.ty.kind = TyUnion) Or (p.ty.kind = TyArena) Then
    fprintf(cg_out, "ptr")
  Else
    CgEmitLlvmType(p.ty)
  End If
End Sub
Public Sub CgFlattenStruct(baseOff As Integer, ty As TypeInfo, leafOffs() As Integer, leafKinds() As Integer, leafSizes() As Integer, ByRef leafCount As Integer)
  If ty.arrLen > 0 Then
    Dim elemTy As TypeInfo = CgElemType(ty)
    Dim esz As Integer = CgTypeSize(elemTy)
    Dim i As Integer = 0
    While i < ty.arrLen Do
      CgFlattenStruct(baseOff + i * esz, elemTy, leafOffs, leafKinds, leafSizes, ByRef leafCount)
      i = i + 1
    End While
    Return
  End If
  If (ty.kind = TyStruct) And (ty.typeIdx >= 0) Then
    Dim st As Integer = cg_structs(ty.typeIdx).fieldStart
    Dim cnt As Integer = cg_structs(ty.typeIdx).fieldCount
    Dim off As Integer = baseOff
    For i = 0 To cnt - 1 Do
      Dim fty As TypeInfo = cg_fields(st + i).ty
      Dim a As Integer = CgTypeAlign(fty)
      off = CgAlignUp(off, a)
      CgFlattenStruct(off, fty, leafOffs, leafKinds, leafSizes, ByRef leafCount)
      off = off + CgTypeSize(fty)
    End For
    Return
  End If
  If leafCount < 64 Then
    leafOffs(leafCount) = baseOff
    leafKinds(leafCount) = ty.kind
    Dim sz As Integer = CgTypeSize(ty)
    If sz < 1 Then
      sz = 1
    End If
    leafSizes(leafCount) = sz
    leafCount = leafCount + 1
  End If
End Sub
Public Function CgClassifyChunk(startOff As Integer, chunkBytes As Integer, leafOffs() As Integer, leafKinds() As Integer, leafSizes() As Integer, leafCount As Integer) As Integer
  Dim inCnt As Integer = 0
  Dim allSse As Boolean = True
  Dim singleCnt As Integer = 0
  Dim doubleCnt As Integer = 0
  For i = 0 To leafCount - 1 Do
    Dim o As Integer = leafOffs(i)
    Dim sz As Integer = leafSizes(i)
    If (o < startOff + 8) And (o + sz > startOff) Then
      inCnt = inCnt + 1
      If leafKinds(i) = TySingle Then
        singleCnt = singleCnt + 1
      Else
        If leafKinds(i) = TyDouble Then
          doubleCnt = doubleCnt + 1
        Else
          allSse = False
        End If
      End If
    End If
  End For
  If (inCnt > 0) And allSse Then
    If (inCnt = 1) And (singleCnt = 1) Then
      Return 5
    End If
    If (inCnt = 1) And (doubleCnt = 1) Then
      Return 6
    End If
    If (inCnt = 2) And (singleCnt = 2) Then
      Return 7
    End If
    If chunkBytes <= 4 Then
      Return 5
    End If
    Return 7
  End If
  If chunkBytes <= 1 Then
    Return 1
  End If
  If chunkBytes <= 2 Then
    Return 2
  End If
  If chunkBytes <= 4 Then
    Return 3
  End If
  Return 4
End Function
