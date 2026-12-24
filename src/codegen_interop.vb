Public Function CgClassifyCStruct(structIdx As Integer, ByRef outT0 As Integer, ByRef outT1 As Integer) As Integer
  outT0 = 0
  outT1 = 0
  Dim totalSz As Integer = CgStructSize(structIdx)
  If cg_target = TgtWindowsX64 Then
    Match totalSz With
      Case 1 Then
        outT0 = 1
        Return 1
      Case 2 Then
        outT0 = 2
        Return 1
      Case 4 Then
        outT0 = 3
        Return 1
      Case 8 Then
        outT0 = 4
        Return 1
      Case _ Then Return 4
    End Match
  End If
  If cg_target = TgtArmM Then
    If totalSz > 16 Then
      Return 0
    End If
    Return 3
  End If
  If (cg_target = TgtLinuxArm64) Or (cg_target = TgtMacosArm64) Then
    Dim aOffs(64), aKinds(64), aSizes(64) As Integer
    Dim aCnt As Integer = 0
    Dim aTy As TypeInfo With (
      kind = TyStruct,
      typeIdx = structIdx,
      arrLen = 0,
      namePos = cg_structs(structIdx).namePos,
      nameLen = cg_structs(structIdx).nameLen
    )
    CgFlattenStruct(0, aTy, aOffs, aKinds, aSizes, ByRef aCnt)
    If (aCnt >= 1) And (aCnt <= 4) Then
      Dim k0 As Integer = aKinds(0)
      If (k0 = TySingle) Or (k0 = TyDouble) Then
        Dim isHfa As Boolean = True
        For hi = 1 To aCnt - 1 Do
          If aKinds(hi) <> k0 Then
            isHfa = False
          End If
        End For
        If isHfa Then
          Return 3
        End If
      End If
    End If
    If totalSz > 16 Then
      Return 4
    End If
    If totalSz <= 8 Then
      If totalSz <= 1 Then
        outT0 = 1
      Else
        If totalSz <= 2 Then
          outT0 = 2
        Else
          If totalSz <= 4 Then
            outT0 = 3
          Else
            outT0 = 4
          End If
        End If
      End If
      Return 1
    End If
    outT0 = 4
    outT1 = 4
    Return 2
  End If
  If totalSz > 16 Then
    Return 0
  End If
  Dim leafOffs(64) As Integer
  Dim leafKinds(64) As Integer
  Dim leafSizes(64) As Integer
  Dim leafCount As Integer = 0
  Dim sTy As TypeInfo With (
    kind = TyStruct,
    typeIdx = structIdx,
    arrLen = 0,
    namePos = cg_structs(structIdx).namePos,
    nameLen = cg_structs(structIdx).nameLen
  )
  CgFlattenStruct(0, sTy, leafOffs, leafKinds, leafSizes, ByRef leafCount)
  If totalSz <= 8 Then
    outT0 = CgClassifyChunk(0, totalSz, leafOffs, leafKinds, leafSizes, leafCount)
    Return 1
  End If
  outT0 = CgClassifyChunk(0, 8, leafOffs, leafKinds, leafSizes, leafCount)
  outT1 = CgClassifyChunk(8, totalSz - 8, leafOffs, leafKinds, leafSizes, leafCount)
  Return 2
End Function
Public Sub CgEmitCAbiCode(code As Integer, structIdx As Integer)
  Match code With
    Case 1 Then fprintf(cg_out, "i8")
    Case 2 Then fprintf(cg_out, "i16")
    Case 3 Then fprintf(cg_out, "i32")
    Case 4 Then fprintf(cg_out, "i64")
    Case 5 Then fprintf(cg_out, "float")
    Case 6 Then fprintf(cg_out, "double")
    Case 7 Then fprintf(cg_out, "<2 x float>")
    Case 8 Then
      fprintf(cg_out, "ptr byval(%%struct.")
      CgEmitSlice(cg_structs(structIdx).namePos, cg_structs(structIdx).nameLen)
      fprintf(cg_out, ")")
    Case 9 Then fprintf(cg_out, "ptr")
  End Match
End Sub
Public Sub CgEmitExternRetType(retTy As TypeInfo)
  If (retTy.kind = TyStruct) And (retTy.arrLen = 0) And (retTy.typeIdx >= 0) Then
    Dim t0 As Integer = 0
    Dim t1 As Integer = 0
    Dim mode As Integer = CgClassifyCStruct(retTy.typeIdx, ByRef t0, ByRef t1)
    If mode = 1 Then
      CgEmitCAbiCode(t0, retTy.typeIdx)
      Return
    End If
    If mode = 2 Then
      fprintf(cg_out, "{ ")
      CgEmitCAbiCode(t0, retTy.typeIdx)
      fprintf(cg_out, ", ")
      CgEmitCAbiCode(t1, retTy.typeIdx)
      fprintf(cg_out, " }")
      Return
    End If
  End If
  CgEmitLlvmType(retTy)
End Sub
Public Sub CgEmitExternParamType(p As CgParamInfo)
  If (p.isByRef = 0) And (p.ty.kind = TyStruct) And (p.ty.arrLen = 0) And (p.ty.typeIdx >= 0) Then
    Dim t0 As Integer = 0
    Dim t1 As Integer = 0
    Dim mode As Integer = CgClassifyCStruct(p.ty.typeIdx, ByRef t0, ByRef t1)
    If mode = 1 Then
      CgEmitCAbiCode(t0, p.ty.typeIdx)
      Return
    End If
    If mode = 2 Then
      CgEmitCAbiCode(t0, p.ty.typeIdx)
      fprintf(cg_out, ", ")
      CgEmitCAbiCode(t1, p.ty.typeIdx)
      Return
    End If
    If mode = 3 Then
      CgEmitLlvmType(p.ty)
      Return
    End If
    If mode = 4 Then
      CgEmitCAbiCode(9, p.ty.typeIdx)
      Return
    End If
    CgEmitCAbiCode(8, p.ty.typeIdx)
    Return
  End If
  CgEmitParamLlvmType(p)
End Sub
Public Sub CgEmitZeroVal(ty As TypeInfo)
  If ty.arrLen < 0 Then
    fprintf(cg_out, "null")
    Return
  End If
  If ty.arrLen > 0 Then
    fprintf(cg_out, "zeroinitializer")
    Return
  End If
  Match ty.kind With
    Case TyInt, TyByte, TyShort, TyLong, TyEnum, TyUByte, TyUShort, TyUInt, TyULong Then fprintf(cg_out, "0")
    Case TySingle, TyDouble Then fprintf(cg_out, "0.0")
    Case TyBoolean Then fprintf(cg_out, "false")
    Case TyPointer, TyTask, TyFuncPtr Then fprintf(cg_out, "null")
    Case TyArena, TyStruct, TyUnion Then fprintf(cg_out, "zeroinitializer")
    Case _ Then fprintf(cg_out, "0")
  End Match
End Sub
Public Function CgTryUniEscape(pos As Integer, endPos As Integer) As Integer
  ' v0.18.0 point 7: \uXXXX (BMP code point) inside a string literal decodes to
  ' UTF-8 at materialization time. pos points at the backslash, endPos is the
  ' exclusive end of the literal span in g_srcPool. Returns the code point,
  ' or -1 when the escape is not a well-formed \uXXXX (falls back to the
  ' legacy backslash-pair behavior). Lone surrogates encode as 3-byte UTF-8
  ' (WTF-8 bytes pass through the \XX escapes verbatim).
  If (pos + 5) >= endPos Then
    Return -1
  End If
  Dim bs As Integer = g_srcPool(pos)
  Dim bu As Integer = g_srcPool(pos + 1)
  If (bs <> 92) Or (bu <> 117) Then
    Return -1
  End If
  Dim h0 As Integer = g_srcPool(pos + 2)
  Dim h1 As Integer = g_srcPool(pos + 3)
  Dim h2 As Integer = g_srcPool(pos + 4)
  Dim h3 As Integer = g_srcPool(pos + 5)
  If Not (LxIsHexDigit(h0) And LxIsHexDigit(h1) And LxIsHexDigit(h2) And LxIsHexDigit(h3)) Then
    Return -1
  End If
  Return ((LxHexVal(h0) * 16 + LxHexVal(h1)) * 16 + LxHexVal(h2)) * 16 + LxHexVal(h3)
End Function
Public Function CgRegisterString(srcPos As Integer, srcLen As Integer) As Integer
  For k = 0 To cg_strCount - 1 Do
    If SlicesEqual(cg_strs(k).srcPos, cg_strs(k).srcLen, srcPos, srcLen) Then
      Return k
    End If
  End For
  Dim idx As Integer = cg_strCount
  Dim i As Integer = 0
  Dim bytes As Integer = 0
  While i < srcLen Do
    Dim ch As Integer = g_srcPool(srcPos + i)
    If (ch = 92) And ((i + 1) < srcLen) Then
      Dim cp As Integer = CgTryUniEscape(srcPos + i, srcPos + srcLen)
      If cp >= 0 Then
        If cp < 128 Then
          bytes = bytes + 1
        Else
          If cp < 2048 Then
            bytes = bytes + 2
          Else
            bytes = bytes + 3
          End If
        End If
        i = i + 6
      Else
        bytes = bytes + 1
        i = i + 2
      End If
    Else
      bytes = bytes + 1
      i = i + 1
    End If
  End While
  cg_strs(idx) = CgStrConst With (
    srcPos = srcPos,
    srcLen = srcLen,
    byteLen = bytes + 1
  )
  cg_strCount = cg_strCount + 1
  Return idx
End Function
' True when a Printf call's format is a string literal ending in \n
' (or a raw newline byte). useOp=1 reads the registered string table
' (emission phase); useOp=0 reads the raw token fields (prescan phase).
Public Function CgPrintfLitEndsNewline(callId As Integer, useOp As Integer) As Integer
  If g_nodes(callId).childCount < 1 Then
    Return 0
  End If
  Dim first As Integer = g_kids(g_nodes(callId).firstChild)
  If g_nodes(first).kind <> NdStrLit Then
    first = g_nodes(first).left
  End If
  If g_nodes(first).kind <> NdStrLit Then
    Return 0
  End If
  Dim sp As Integer = g_nodes(first).intVal
  Dim sl As Integer = g_nodes(first).lenVal
  If useOp = 1 Then
    sp = cg_strs(g_nodes(first).op).srcPos
    sl = cg_strs(g_nodes(first).op).srcLen
  End If
  If (sl >= 2) And ((g_srcPool(sp + sl - 2) And 255) = 92) And ((g_srcPool(sp + sl - 1) And 255) = 110) Then
    Return 1
  End If
  If (sl >= 1) And ((g_srcPool(sp + sl - 1) And 255) = 10) Then
    Return 1
  End If
  Return 0
End Function

Public Sub CgCollectStrings(id As Integer)
  If id < 0 Then
    Return
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdTestDef Then
    If cg_testMode = 0 Then
      Return
    End If
    g_nodes(id).op = CgRegisterString(g_nodes(id).intVal, g_nodes(id).lenVal)
    cg_testCount = cg_testCount + 1
    cg_usesPrintf = 1
  End If
  If k = NdAssert Then
    cg_usesAssert = 1
    If cg_isFreestanding = 0 Then
      cg_usesPrintf = 1
    End If
  End If
  If k = NdStrLit Then
    Dim sid As Integer = CgRegisterString(g_nodes(id).intVal, g_nodes(id).lenVal)
    g_nodes(id).op = sid
    Return
  End If
  If k = NdStrInterp Then
    cg_usesStrInterp = 1
    cg_usesCalloc = 1
    For ii = 0 To g_nodes(id).childCount - 1 Do
      Dim ch As Integer = g_kids(g_nodes(id).firstChild + ii)
      If g_nodes(ch).kind <> NdStrLit Then
        CgCollectStrings(ch)
      End If
    End For
    Return
  End If
  If k = NdStaticDim Then
    Dim sid As Integer = cg_staticLocalCount
    g_nodes(id).op = sid
    Dim isVol As Integer = 0
    If g_nodes(id).flags = 1 Then
      isVol = 1
    End If
    cg_staticLocals(sid) = CgStaticLocal With (
      ty = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, g_nodes(id).tyArrLen, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen),
      initNode = g_nodes(id).left,
      isVolatile = isVol
    )
    cg_staticLocalCount = cg_staticLocalCount + 1
  End If
  If (k = NdFuncDef) And (g_nodes(id).flags = 1) Then
    cg_usesAsync = 1
    cg_usesCalloc = 1
    cg_usesFree = 1
  End If
  If k = NdAwait Then
    cg_usesAsync = 1
    cg_usesFree = 1
  End If
  If k = NdArenaAlloc Then
    cg_usesArena = 1
  End If
  If k = NdHeapAlloc Then
    cg_usesCalloc = 1
  End If
  If k = NdHeapRealloc Then
    cg_usesRealloc = 1
  End If
  If k = NdCall Then
    Dim cnPos As Integer = g_nodes(id).intVal
    Dim cnLen As Integer = g_nodes(id).lenVal
    If SliceEqualsStr(cnPos, cnLen, "ArenaCreate", 11) Then
      cg_usesArena = 1
      cg_usesCalloc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "ArenaFromBuffer", 15) Then
      cg_usesArena = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "ArenaDestroy", 12) Then
      cg_usesArena = 1
      cg_usesFree = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Printf", 6) Then
      cg_usesPrintf = 1
      If CgPrintfLitEndsNewline(id, 0) = 1 Then
        cg_usesPrintfFlush = 1
      End If
    End If
    If SliceEqualsStr(cnPos, cnLen, "Malloc", 6) Then
      cg_usesMalloc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Calloc", 6) Or SliceEqualsStr(cnPos, cnLen, "HeapAllocBytes", 14) Then
      cg_usesCalloc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Realloc", 7) Then
      cg_usesRealloc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Free", 4) Or SliceEqualsStr(cnPos, cnLen, "HeapFree", 8) Then
      cg_usesFree = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Fopen", 5) Then
      cg_usesFopen = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Getc", 4) Then
      cg_usesGetc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Putc", 4) Then
      cg_usesPutc = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Fclose", 6) Then
      cg_usesFclose = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Fseek", 5) Then
      cg_usesFseek = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Ftell", 5) Then
      cg_usesFtell = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Fread", 5) Then
      cg_usesFread = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Fwrite", 6) Then
      cg_usesFwrite = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "Remove", 6) Then
      cg_usesRemove = 1
    End If
    ' StrLen/GetEnv have pure-VerBose std counterparts (strings_core.vb, env.vb);
    ' when a user function shadows the builtin, no C extern is emitted, so the
    ' usage flag must stay off (And short-circuits: CgFindFunc only runs on a name hit).
    If SliceEqualsStr(cnPos, cnLen, "StrLen", 6) And (CgFindFunc(cnPos, cnLen) < 0) Then
      cg_usesStrLen = 1
    End If
    If SliceEqualsStr(cnPos, cnLen, "GetEnv", 6) And (CgFindFunc(cnPos, cnLen) < 0) Then
      cg_usesGetEnv = 1
    End If
  End If
  CgCollectStrings(g_nodes(id).left)
  CgCollectStrings(g_nodes(id).right)
  ' NdFuncDef/NdExternDecl/NdOpDef repurpose .third to store their func/op
  ' index (codegen_entry.vb pass 1c) BEFORE this walk runs, so recursing into
  ' it as a node id walks the graph backwards and can cycle (stack overflow).
  ' Those kinds never keep a child node in .third; skip it for them.
  If (k <> NdFuncDef) And (k <> NdExternDecl) And (k <> NdOpDef) Then
    CgCollectStrings(g_nodes(id).third)
  End If
  For i = 0 To g_nodes(id).childCount - 1 Do
    CgCollectStrings(g_kids(g_nodes(id).firstChild + i))
  End For
  For j = 0 To g_nodes(id).extraCount - 1 Do
    CgCollectStrings(g_kids(g_nodes(id).extraStart + j))
  End For
End Sub
Public Sub CgEmitStringGlobalsRange(startIdx, endIdx As Integer)
  For i = startIdx To endIdx - 1 Do
    Dim sp As Integer = cg_strs(i).srcPos
    Dim sl As Integer = cg_strs(i).srcLen
    Dim bl As Integer = cg_strs(i).byteLen
    fprintf(cg_out, "@.str_%d = private unnamed_addr constant [%d x i8] c\"", i, bl)
    Dim j As Integer = 0
    While j < sl Do
      Dim chRaw As Integer = g_srcPool(sp + j)
      Dim ch As Integer = chRaw And 255
      If (ch = 92) And ((j + 1) < sl) Then
        Dim cp As Integer = CgTryUniEscape(sp + j, sp + sl)
        If cp >= 0 Then
          If cp < 128 Then
            fprintf(cg_out, "\\%02X", cp)
          Else
            If cp < 2048 Then
              fprintf(cg_out, "\\%02X\\%02X", 192 Or (cp Shr 6), 128 Or (cp And 63))
            Else
              fprintf(cg_out, "\\%02X\\%02X\\%02X", 224 Or (cp Shr 12), 128 Or ((cp Shr 6) And 63), 128 Or (cp And 63))
            End If
          End If
          j = j + 6
        Else
          Dim ncRaw As Integer = g_srcPool(sp + j + 1)
          Dim nc As Integer = ncRaw And 255
          Match nc With
            Case 110 Then fprintf(cg_out, "\\0A")
            Case 114 Then fprintf(cg_out, "\\0D")
            Case 116 Then fprintf(cg_out, "\\09")
            Case 48 Then fprintf(cg_out, "\\00")
            Case _ Then fprintf(cg_out, "\\%02X", nc)
          End Match
          j = j + 2
        End If
      Else
        If (ch >= 32) And (ch <= 126) And (ch <> 34) And (ch <> 92) Then
          fputc(ch, cg_out)
        Else
          fprintf(cg_out, "\\%02X", ch)
        End If
        j = j + 1
      End If
    End While
    fprintf(cg_out, "\\00\", align 1\n")
  End For
End Sub
Public Sub CgEmitStringGlobals()
  CgEmitStringGlobalsRange(0, cg_strCount)
End Sub
Public Sub CgAppendPoolChar(ch As Integer)
  If g_srcPoolLen < (g_srcPoolCap - 1) Then
    g_srcPool(g_srcPoolLen) = ch
    g_srcPoolLen = g_srcPoolLen + 1
  End If
End Sub
Public Sub CgAppendPoolStr(s As Pointer, slen As Integer)
  For i = 0 To slen - 1 Do
    CgAppendPoolChar(s(i))
  End For
End Sub
Public Sub CgEmitSingleHexConst(pos As Integer, slen As Integer, isNeg As Integer)
  Dim buf(64) As Byte
  Dim bi As Integer = 0
  If isNeg = 1 Then
    buf(0) = 45
    bi = 1
  End If
  Dim i As Integer = 0
  While (i < slen) And (bi < 62) Do
    buf(bi) = g_srcPool(pos + i)
    bi = bi + 1
    i = i + 1
  End While
  buf(bi) = 0
  Dim nullP As Pointer
  Dim d As Double = strtod(buf, nullP)
  Dim f As Single = d
  Dim d2 As Double = f
  Dim bits As Long = 0
  memcpy(ByRef bits, ByRef d2, 8)
  fprintf(cg_out, "0x%016llX", bits)
End Sub
Public Sub CgEmitDoubleLit(pos, slen, isNeg As Integer)
  If isNeg = 1 Then
    fputc(45, cg_out)
  End If
  Dim hasDot As Boolean = False
  Dim i As Integer = 0
  While i < slen Do
    Dim ch As Integer = g_srcPool(pos + i)
    If ch = 46 Then
      hasDot = True
      fputc(ch, cg_out)
    Else
      If (ch = 101) Or (ch = 69) Then
        If Not hasDot Then
          fputs(".0", cg_out)
          hasDot = True
        End If
        fputc(ch, cg_out)
        If ((i + 1) < slen) And (g_srcPool(pos + i + 1) <> 43) And (g_srcPool(pos + i + 1) <> 45) Then
          fputc(43, cg_out)
        End If
      Else
        fputc(ch, cg_out)
      End If
    End If
    i = i + 1
  End While
End Sub
Public Sub CgEmitConstInit(ty As TypeInfo, exprId As Integer)
  If exprId < 0 Then
    CgEmitZeroVal(ty)
    Return
  End If
  Dim k As Integer = g_nodes(exprId).kind
  If k = NdFloatLit Then
    If ty.kind = TySingle Then
      CgEmitSingleHexConst(g_nodes(exprId).intVal, g_nodes(exprId).lenVal, 0)
    Else
      CgEmitDoubleLit(g_nodes(exprId).intVal, g_nodes(exprId).lenVal, 0)
    End If
    Return
  End If
  If k = NdIntLit Then
    If (ty.kind = TyPointer) Or (ty.kind = TyTask) Or (ty.kind = TyFuncPtr) Or (ty.arrLen < 0) Then
      If g_nodes(exprId).longVal = 0 Then
        fprintf(cg_out, "null")
      Else
        If cg_ptrSize = 4 Then
          fprintf(cg_out, "inttoptr (i32 %llu to ptr)", g_nodes(exprId).longVal)
        Else
          fprintf(cg_out, "inttoptr (i64 %llu to ptr)", g_nodes(exprId).longVal)
        End If
      End If
    Else
      If (ty.kind = TySingle) Or (ty.kind = TyDouble) Then
        fprintf(cg_out, "%lld.0", g_nodes(exprId).longVal)
      Else
        fprintf(cg_out, "%lld", g_nodes(exprId).longVal)
      End If
    End If
    Return
  End If
  If (k = NdNeg) And (g_nodes(exprId).left >= 0) Then
    Dim inner As Integer = g_nodes(exprId).left
    If g_nodes(inner).kind = NdFloatLit Then
      If ty.kind = TySingle Then
        CgEmitSingleHexConst(g_nodes(inner).intVal, g_nodes(inner).lenVal, 1)
      Else
        CgEmitDoubleLit(g_nodes(inner).intVal, g_nodes(inner).lenVal, 1)
      End If
      Return
    End If
    Dim negV As Long = -g_nodes(inner).longVal
    If (ty.kind = TySingle) Or (ty.kind = TyDouble) Then
      fprintf(cg_out, "%lld.0", negV)
    Else
      fprintf(cg_out, "%lld", negV)
    End If
    Return
  End If
  If k = NdBoolLit Then
    If g_nodes(exprId).intVal <> 0 Then
      fprintf(cg_out, "true")
    Else
      fprintf(cg_out, "false")
    End If
    Return
  End If
  If k = NdStrLit Then
    fprintf(cg_out, "@.str_%d", g_nodes(exprId).op)
    Return
  End If
  If k = NdAddressOf Then
    Dim tgt As Integer = g_nodes(exprId).left
    If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
      Dim fIdx As Integer = CgFindFunc(g_nodes(tgt).intVal, g_nodes(tgt).lenVal)
      If fIdx >= 0 Then
        If CgFuncNeedsFpWrap(fIdx) Then
          cg_funcs(fIdx).needsFpWrap = 1
          fprintf(cg_out, "@__vb_fp_wrap_")
          CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, 0, 0)
        Else
          fprintf(cg_out, "@")
          If cg_funcs(fIdx).aliasLen > 0 Then
            CgEmitSlice(cg_funcs(fIdx).aliasPos, cg_funcs(fIdx).aliasLen)
          Else
            CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, cg_funcs(fIdx).modId, cg_funcs(fIdx).isPrivate)
          End If
        End If
        Return
      End If
      Dim gIdx As Integer = CgFindGlobal(g_nodes(tgt).intVal, g_nodes(tgt).lenVal)
      If gIdx >= 0 Then
        If cg_globals(gIdx).hasFixedAddr = 1 Then
          If cg_ptrSize = 4 Then
            fprintf(cg_out, "inttoptr (i32 %llu to ptr)", cg_globals(gIdx).fixedAddr)
          Else
            fprintf(cg_out, "inttoptr (i64 %llu to ptr)", cg_globals(gIdx).fixedAddr)
          End If
        Else
          fprintf(cg_out, "@")
          CgEmitSymName(cg_globals(gIdx).namePos, cg_globals(gIdx).nameLen, cg_globals(gIdx).modId, cg_globals(gIdx).isPrivate)
        End If
        Return
      End If
    End If
  End If
  If k = NdFieldAccess Then
    Dim baseId As Integer = g_nodes(exprId).left
    If g_nodes(baseId).kind = NdVar Then
      Dim eIdx As Integer = CgFindEnum(g_nodes(baseId).intVal, g_nodes(baseId).lenVal)
      If eIdx >= 0 Then
        Dim ev As Integer = 0
        If CgFindEnumVal(eIdx, g_nodes(exprId).intVal, g_nodes(exprId).lenVal, ByRef ev) Then
          fprintf(cg_out, "%d", ev)
          Return
        End If
      End If
    End If
  End If
  If k = NdVar Then
    Dim ev As Integer = 0
    If CgFindUnqualEnumVal(g_nodes(exprId).intVal, g_nodes(exprId).lenVal, ByRef ev) Then
      fprintf(cg_out, "%d", ev)
      Return
    End If
  End If
  If (k = NdArrayLit) And (ty.arrLen > 0) Then
    Dim elemTy As TypeInfo = CgElemType(ty)
    Dim cnt As Integer = g_nodes(exprId).childCount
    Dim st As Integer = g_nodes(exprId).firstChild
    fprintf(cg_out, "[")
    Dim i As Integer = 0
    While i < ty.arrLen Do
      If i > 0 Then
        fprintf(cg_out, ", ")
      End If
      CgEmitLlvmType(elemTy)
      fprintf(cg_out, " ")
      If i < cnt Then
        CgEmitConstInit(elemTy, g_kids(st + i))
      Else
        CgEmitZeroVal(elemTy)
      End If
      i = i + 1
    End While
    fprintf(cg_out, "]")
    Return
  End If
  If (k = NdStructInit) And (ty.kind = TyStruct) And (ty.typeIdx >= 0) Then
    Dim fst As Integer = cg_structs(ty.typeIdx).fieldStart
    Dim fcnt As Integer = cg_structs(ty.typeIdx).fieldCount
    Dim ist As Integer = g_nodes(exprId).firstChild
    Dim icnt As Integer = g_nodes(exprId).childCount
    fprintf(cg_out, "{ ")
    For i = 0 To fcnt - 1 Do
      If i > 0 Then
        fprintf(cg_out, ", ")
      End If
      Dim fty As TypeInfo = cg_fields(fst + i).ty
      CgEmitLlvmType(fty)
      fprintf(cg_out, " ")
      Dim foundExpr As Integer = -1
      For j = 0 To icnt - 1 Do
        Dim fi As Integer = g_kids(ist + j)
        If SlicesEqual(g_nodes(fi).intVal, g_nodes(fi).lenVal, cg_fields(fst + i).namePos, cg_fields(fst + i).nameLen) Then
          foundExpr = g_nodes(fi).left
        End If
      End For
      CgEmitConstInit(fty, foundExpr)
    End For
    fprintf(cg_out, " }")
    Return
  End If
  CgEmitZeroVal(ty)
End Sub
Public Function CgIntBits(kind As Integer) As Integer
  Match kind With
    Case TyByte Then Return 8
    Case TyShort Then Return 16
    Case TyInt, TyEnum Then Return 32
    Case TyLong Then Return 64
    Case TyUByte Then Return 8
    Case TyUShort Then Return 16
    Case TyUInt Then Return 32
    Case TyULong Then Return 64
    Case _ Then Return 0
  End Match
End Function
Public Function CgIsUnsignedKind(kind As Integer) As Boolean
  Return (kind = TyUByte) Or (kind = TyUShort) Or (kind = TyUInt) Or (kind = TyULong)
End Function
Public Function CgIsFloat(kind As Integer) As Boolean
  Return (kind = TySingle) Or (kind = TyDouble)
End Function
