Declare Function fprintf(fp As Pointer, fmt As Pointer, ...) As Integer
Declare Function fputc(c As Integer, fp As Pointer) As Integer
Declare Function fputs(s As Pointer, fp As Pointer) As Integer
Declare Function tmpfile() As Pointer
Declare Sub rewind(fp As Pointer)
Declare Function fwrite(buf As Pointer, size As Long, count As Long, fp As Pointer) As Long
Declare Function strtod(s As Pointer, endp As Pointer) As Double
Declare Function memcpy(ByRef dst As Long, ByRef src As Double, n As Long) As Pointer
Structure CgEnumInfo
  Dim namePos, nameLen, memStart, memCount, isPrivate, modId As Integer
End Structure
Structure CgEnumMem
  Dim namePos, nameLen, value As Integer
End Structure
Structure CgStructInfo
  Dim namePos, nameLen, fieldStart, fieldCount As Integer
End Structure
Structure CgUnionInfo
  Dim namePos, nameLen, varStart, varCount, isPrivate, modId As Integer
End Structure
Structure CgUnionVar
  Dim namePos, nameLen, fieldStart, fieldCount As Integer
End Structure
Structure CgFieldInfo
  Dim namePos, nameLen As Integer, ty As TypeInfo
End Structure
Structure CgGlobalInfo
  Dim namePos, nameLen, isPublic, isPrivate, modId, initNode, isVolatile, hasFixedAddr As Integer
  Dim fixedAddr As Long
  Dim ty As TypeInfo
End Structure
Structure CgParamInfo
  Dim isByRef, namePos, nameLen As Integer, ty As TypeInfo
End Structure
Structure CgFuncInfo
  Dim namePos, nameLen, isExtern, isVariadic, isPublic, isPrivate, isAsync, modId, paramStart, paramCount, needsFpWrap As Integer
  Dim retTy, bodyRetTy As TypeInfo
End Structure
Structure CgFpSig
  Dim isSub, paramStart, paramCount As Integer
  Dim retTy As TypeInfo
End Structure
Structure CgOpInfo
  Dim opTok, isPublic, isPrivate, modId, paramStart, paramCount As Integer
  Dim retTy As TypeInfo
End Structure
Structure CgLocalSym
  Dim namePos, nameLen, slotReg, isIndirect, staticPlusOne, isVolatile As Integer, ty As TypeInfo
End Structure
Structure CgStaticLocal
  Dim ty As TypeInfo, initNode, isVolatile As Integer
End Structure
Structure CgStrConst
  Dim srcPos, srcLen, byteLen As Integer
End Structure
Structure CgDeferEntry
  Dim nodeId, localCount, withDepth As Integer
End Structure
Structure CgLabelScope
  Dim namePos, nameLen, scopeId As Integer
End Structure
Structure CgDbgSub
  Dim metaId, fileId, line, isLocal, isOp, opIdx, testIdx, isAsyncBody, namePos, nameLen, modId, isPrivate, renameMain As Integer
End Structure
Structure CgDbgLoc
  Dim metaId, line, scopeId As Integer
End Structure
Public Static cg_out, cg_saved_out, cg_alloca_fp, cg_body_fp As Pointer, cg_curRetTy As TypeInfo
Public Static cg_reg = 1, cg_lbl = 1, cg_usesArena = 0, cg_usesAssert = 0, cg_usesStrConcat = 0, cg_usesStrInterp = 0, cg_usesStrEq = 0, cg_usesAsync = 0, cg_boundsCheck = 0, cg_usesBoundsCheck = 0, cg_debugInfo = 0, cg_emittedExit = 0, cg_emittedFflush = 0, cg_blockEnded = 0, cg_testMode = 0, cg_inTestFn = 0, cg_testCount = 0, cg_curModId = 0 As Integer
Public Static cg_target = 0, cg_ptrSize = 8, cg_ptrAlign = 8, cg_isFreestanding = 0 As Integer
Public Static cg_usesPrintf = 0, cg_usesMalloc = 0, cg_usesCalloc = 0, cg_usesRealloc = 0, cg_usesFree = 0, cg_usesFopen = 0, cg_usesGetc = 0, cg_usesPutc = 0 As Integer
Public Sub CgSetTestMode(enabled As Integer)
  cg_testMode = enabled
End Sub
Public Sub CgSetBoundsCheck(enabled As Integer)
  cg_boundsCheck = enabled
End Sub
Public Sub CgSetDebugInfo(enabled As Integer)
  cg_debugInfo = enabled
End Sub
Public Function CgUsesAsync() As Integer
  Return cg_usesAsync
End Function
Public Sub CgSetTarget(targetId As Integer)
  cg_target = targetId
  If targetId = TgtArmM Then
    cg_ptrSize = 4
    cg_ptrAlign = 4
    cg_isFreestanding = 1
  Else
    cg_ptrSize = 8
    cg_ptrAlign = 8
    cg_isFreestanding = 0
  End If
End Sub
Public Static cg_enums() As CgEnumInfo, cg_enumMems() As CgEnumMem
Public Static cg_structs() As CgStructInfo, cg_fields() As CgFieldInfo
Public Static cg_unions() As CgUnionInfo, cg_unionVars() As CgUnionVar
Public Static cg_globals() As CgGlobalInfo, cg_funcs() As CgFuncInfo
Public Static cg_ops() As CgOpInfo
Public Static cg_params() As CgParamInfo, cg_locals() As CgLocalSym, cg_savedLocals() As CgLocalSym
Public Static cg_fpSigs() As CgFpSig, cg_fpParams() As CgParamInfo
Public Static cg_strs() As CgStrConst, cg_staticLocals() As CgStaticLocal
Public Static cg_withPtrs(16), cg_withVols(16) As Integer, cg_withTys(16) As TypeInfo
Public Static cg_loopBreakLbls(64), cg_loopContLbls(64), cg_loopDeferBases(64) As Integer
Public Static cg_defers(256) As CgDeferEntry
Public Static cg_lblScopes(128) As CgLabelScope
Public Static cg_scopeIdStack(64), cg_scopeDeferBase(64) As Integer
Public Static cg_dbgSubs() As CgDbgSub, cg_dbgLocs() As CgDbgLoc
Public Static cg_dbgNextId = 0, cg_dbgEmptyTupleId = 0, cg_dbgSubTypeId = 0, cg_dbgSubCount = 0, cg_dbgLocCount = 0, cg_curDbgSub = -1, cg_curDbgFnLoc = -1 As Integer
Public Static cg_enumCount, cg_enumMemCount, cg_structCount, cg_fieldCount, cg_unionCount, cg_unionVarCount, cg_globalCount, cg_funcCount, cg_opCount, cg_paramCount, cg_fpSigCount, cg_fpParamCount, cg_localCount, cg_savedLocalSp, cg_strCount, cg_staticLocalCount, cg_withDepth, cg_loopDepth, cg_deferCount, cg_lblScopeCount, cg_scopeDepth, cg_nextScopeId, cg_inDeferEmit, cg_deferInnerBase As Integer = 0
Public Static cg_deferOuterTop As Integer = -1
Public Function CgNextReg() As Integer
  Dim r As Integer = cg_reg
  cg_reg = cg_reg + 1
  Return r
End Function
Public Function CgNextLbl() As Integer
  Dim l As Integer = cg_lbl
  cg_lbl = cg_lbl + 1
  Return l
End Function
Public Sub CgCopyFpRange(srcFp, dstFp As Pointer, nBytes As Long)
  Dim buf(4096) As Byte
  Dim rem As Long = nBytes
  While rem > 0 Do
    Dim chunk As Long = rem
    If chunk > 4096 Then
      chunk = 4096
    End If
    Dim got As Long = fread(buf, 1, chunk, srcFp)
    If got <= 0 Then
      Break
    End If
    fwrite(buf, 1, got, dstFp)
    rem = rem - got
  End While
End Sub
Public Sub CgBeginFuncBody()
  If IsNull(cg_alloca_fp) Or IsNull(cg_body_fp) Then
    Return
  End If
  rewind(cg_alloca_fp)
  rewind(cg_body_fp)
  cg_saved_out = cg_out
  cg_out = cg_body_fp
End Sub
Public Function CgDbgFileMetaId(modId As Integer) As Integer
  Dim nFiles As Integer = LexerFileCount()
  If (modId >= 0) And (modId < nFiles) Then
    Return modId + 1
  End If
  Return 1
End Function
Public Function CgDbgAllocSub(namePos, nameLen, modId, isPrivate, isLocal, isOp, opIdx, testIdx, isAsyncBody, renameMain, line As Integer) As Integer
  Dim ln As Integer = line
  If ln <= 0 Then
    ln = 1
  End If
  Dim mid As Integer = cg_dbgNextId
  cg_dbgNextId = cg_dbgNextId + 1
  If cg_dbgSubCount < 1024 Then
    cg_dbgSubs(cg_dbgSubCount) = CgDbgSub With (
      metaId = mid,
      fileId = CgDbgFileMetaId(modId),
      line = ln,
      isLocal = isLocal,
      isOp = isOp,
      opIdx = opIdx,
      testIdx = testIdx,
      isAsyncBody = isAsyncBody,
      namePos = namePos,
      nameLen = nameLen,
      modId = modId,
      isPrivate = isPrivate,
      renameMain = renameMain
    )
    cg_dbgSubCount = cg_dbgSubCount + 1
  End If
  Return mid
End Function
Public Function CgDbgAllocLoc(line, scopeMetaId As Integer) As Integer
  Dim ln As Integer = line
  If ln <= 0 Then
    ln = 1
  End If
  If cg_dbgLocCount > 0 Then
    Dim last As CgDbgLoc = cg_dbgLocs(cg_dbgLocCount - 1)
    If (last.line = ln) And (last.scopeId = scopeMetaId) Then
      Return last.metaId
    End If
  End If
  Dim mid As Integer = cg_dbgNextId
  cg_dbgNextId = cg_dbgNextId + 1
  If cg_dbgLocCount < 16384 Then
    cg_dbgLocs(cg_dbgLocCount) = CgDbgLoc With ( metaId = mid, line = ln, scopeId = scopeMetaId )
    cg_dbgLocCount = cg_dbgLocCount + 1
  End If
  Return mid
End Function
Public Sub CgEmitDbgEscapedSlice(pos, slen As Integer)
  For i = 0 To slen - 1 Do
    Dim ch As Integer = Integer(g_srcPool(pos + i)) And 255
    If (ch = 34) Or (ch = 92) Then
      fputc(92, cg_out)
    End If
    fputc(ch, cg_out)
  End For
End Sub
Public Sub CgEmitDebugMetadata()
  Dim nFiles As Integer = LexerFileCount()
  Dim fileCnt As Integer = nFiles
  If fileCnt < 1 Then
    fileCnt = 1
  End If
  Dim flagDwarfId As Integer = cg_dbgNextId
  cg_dbgNextId = cg_dbgNextId + 1
  Dim flagDbgVerId As Integer = cg_dbgNextId
  cg_dbgNextId = cg_dbgNextId + 1

  fprintf(cg_out, "!llvm.dbg.cu = !{!0}\n")
  fprintf(cg_out, "!llvm.module.flags = !{!%d, !%d}\n", flagDwarfId, flagDbgVerId)
  fprintf(cg_out, "!%d = !{i32 7, !\"Dwarf Version\", i32 4}\n", flagDwarfId)
  fprintf(cg_out, "!%d = !{i32 2, !\"Debug Info Version\", i32 3}\n", flagDbgVerId)
  fprintf(cg_out, "!0 = distinct !DICompileUnit(language: DW_LANG_C99, file: !1, producer: \"verbose\", isOptimized: false, runtimeVersion: 0, emissionKind: FullDebug, splitDebugInlining: false)\n")

  If nFiles < 1 Then
    fprintf(cg_out, "!1 = !DIFile(filename: \"<unknown>.vb\", directory: \".\")\n")
  Else
    For fi = 0 To nFiles - 1 Do
      Dim pPos = 0, pLen = 0 As Integer
      LexerGetFile(fi, ByRef pPos, ByRef pLen)
      Dim lastSep As Integer = -1
      For ci = 0 To pLen - 1 Do
        Dim ch As Integer = Integer(g_srcPool(pPos + ci)) And 255
        If (ch = 47) Or (ch = 92) Then
          lastSep = ci
        End If
      End For
      fprintf(cg_out, "!%d = !DIFile(filename: \"", fi + 1)
      If lastSep >= 0 Then
        CgEmitDbgEscapedSlice(pPos + lastSep + 1, pLen - lastSep - 1)
        fprintf(cg_out, "\", directory: \"")
        If lastSep = 0 Then
          fprintf(cg_out, "/")
        Else
          CgEmitDbgEscapedSlice(pPos, lastSep)
        End If
      Else
        CgEmitDbgEscapedSlice(pPos, pLen)
        fprintf(cg_out, "\", directory: \".")
      End If
      fprintf(cg_out, "\")\n")
    End For
  End If

  fprintf(cg_out, "!%d = !{null}\n", cg_dbgEmptyTupleId)
  fprintf(cg_out, "!%d = !DISubroutineType(types: !%d)\n", cg_dbgSubTypeId, cg_dbgEmptyTupleId)

  For si = 0 To cg_dbgSubCount - 1 Do
    Dim subInfo As CgDbgSub = cg_dbgSubs(si)
    fprintf(cg_out, "!%d = distinct !DISubprogram(name: \"", subInfo.metaId)
    If subInfo.testIdx >= 0 Then
      fprintf(cg_out, "__vb_test_%d", subInfo.testIdx)
    Else
      If subInfo.isOp = 1 Then
        CgEmitOpSymName(subInfo.opIdx)
      Else
        If subInfo.renameMain = 1 Then
          fprintf(cg_out, "__vb_user_main")
        Else
          If subInfo.isAsyncBody = 1 Then
            fprintf(cg_out, "__vb_async_body_")
          End If
          CgEmitDbgEscapedSlice(subInfo.namePos, subInfo.nameLen)
        End If
      End If
    End If
    fprintf(cg_out, "\", linkageName: \"")
    If subInfo.testIdx >= 0 Then
      fprintf(cg_out, "__vb_test_%d", subInfo.testIdx)
    Else
      If subInfo.isOp = 1 Then
        CgEmitOpSymName(subInfo.opIdx)
      Else
        If subInfo.renameMain = 1 Then
          fprintf(cg_out, "__vb_user_main")
        Else
          If subInfo.isAsyncBody = 1 Then
            fprintf(cg_out, "__vb_async_body_")
          End If
          CgEmitSymName(subInfo.namePos, subInfo.nameLen, subInfo.modId, subInfo.isPrivate)
        End If
      End If
    End If
    fprintf(cg_out, "\", scope: !%d, file: !%d, line: %d, type: !%d, scopeLine: %d, spFlags: ", subInfo.fileId, subInfo.fileId, subInfo.line, cg_dbgSubTypeId, subInfo.line)
    If subInfo.isLocal = 1 Then
      fprintf(cg_out, "DISPFlagLocalToUnit | DISPFlagDefinition")
    Else
      fprintf(cg_out, "DISPFlagDefinition")
    End If
    fprintf(cg_out, ", unit: !0)\n")
  End For

  For li = 0 To cg_dbgLocCount - 1 Do
    Dim loc As CgDbgLoc = cg_dbgLocs(li)
    fprintf(cg_out, "!%d = !DILocation(line: %d, column: 1, scope: !%d)\n", loc.metaId, loc.line, loc.scopeId)
  End For
End Sub
Public Sub CgCopyBodyWithDbg(srcFp, dstFp As Pointer, nBytes As Long, initLocId As Integer)
  Dim rbuf(4096), lbuf(4096) As Byte
  Dim lLen As Integer = 0
  Dim curLoc As Integer = initLocId
  Dim rem As Long = nBytes
  While rem > 0 Do
    Dim chunk As Long = rem
    If chunk > 4096 Then
      chunk = 4096
    End If
    Dim got As Long = fread(rbuf, 1, chunk, srcFp)
    If got <= 0 Then
      Break
    End If
    Dim gInt As Integer = Integer(got)
    For i = 0 To gInt - 1 Do
      Dim b As Integer = Integer(rbuf(i)) And 255
      If b = 10 Then
        If (lLen >= 7) And (lbuf(0) = 59) And (lbuf(1) = 64) And (lbuf(2) = 100) And (lbuf(3) = 98) And (lbuf(4) = 103) And (lbuf(5) = 58) Then
          Dim parsed As Integer = 0
          For pi = 6 To lLen - 1 Do
            Dim d As Integer = Integer(lbuf(pi)) And 255
            If (d >= 48) And (d <= 57) Then
              parsed = parsed * 10 + (d - 48)
            End If
          End For
          If parsed > 0 Then
            curLoc = parsed
          End If
        Else
          If (lLen >= 2) And (lbuf(0) = 32) And (lbuf(1) = 32) And (curLoc > 0) Then
            fwrite(lbuf, 1, Long(lLen), dstFp)
            fprintf(dstFp, ", !dbg !%d\n", curLoc)
          Else
            If lLen > 0 Then
              fwrite(lbuf, 1, Long(lLen), dstFp)
            End If
            fputc(10, dstFp)
          End If
        End If
        lLen = 0
      Else
        If lLen < 4095 Then
          lbuf(lLen) = b
          lLen = lLen + 1
        End If
      End If
    End For
    rem = rem - got
  End While
  If lLen > 0 Then
    fwrite(lbuf, 1, Long(lLen), dstFp)
  End If
End Sub
Public Sub CgEndFuncBody()
  If IsNull(cg_saved_out) Then
    Return
  End If
  Dim allocLen As Long = ftell(cg_alloca_fp)
  Dim bodyLen As Long = ftell(cg_body_fp)
  cg_out = cg_saved_out
  cg_saved_out = 0
  If allocLen > 0 Then
    rewind(cg_alloca_fp)
    CgCopyFpRange(cg_alloca_fp, cg_out, allocLen)
  End If
  If bodyLen > 0 Then
    rewind(cg_body_fp)
    If (cg_debugInfo = 1) And (cg_curDbgSub >= 0) Then
      CgCopyBodyWithDbg(cg_body_fp, cg_out, bodyLen, cg_curDbgFnLoc)
    Else
      CgCopyFpRange(cg_body_fp, cg_out, bodyLen)
    End If
  End If
End Sub
Public Sub CgEmitHoistedAlloca(slot As Integer, ty As TypeInfo, align As Integer)
  Dim prevOut As Pointer = cg_out
  If (Not IsNull(cg_saved_out)) And (Not IsNull(cg_alloca_fp)) Then
    cg_out = cg_alloca_fp
  End If
  fprintf(cg_out, "  %%r%d = alloca ", slot)
  CgEmitLlvmType(ty)
  fprintf(cg_out, ", align %d\n", align)
  cg_out = prevOut
End Sub
Public Sub CgEmitBoundsCheck(idx64, arrLen As Integer)
  If cg_boundsCheck = 0 Then
    Return
  End If
  cg_usesBoundsCheck = 1
  Dim okReg As Integer = CgNextReg()
  Dim okLbl As Integer = CgNextLbl()
  Dim failLbl As Integer = CgNextLbl()
  fprintf(cg_out, "  %%r%d = icmp ult i64 %%r%d, %d\n", okReg, idx64, arrLen)
  fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", okReg, okLbl, failLbl)
  fprintf(cg_out, "L%d:\n", failLbl)
  fprintf(cg_out, "  call void @__vb_bounds_fail(i64 %%r%d, i64 %d)\n", idx64, arrLen)
  fprintf(cg_out, "  unreachable\n")
  fprintf(cg_out, "L%d:\n", okLbl)
End Sub
Public Sub CgEmitHoistedAllocaRaw(slot As Integer, tyStr As Pointer, align As Integer)
  Dim prevOut As Pointer = cg_out
  If (Not IsNull(cg_saved_out)) And (Not IsNull(cg_alloca_fp)) Then
    cg_out = cg_alloca_fp
  End If
  fprintf(cg_out, "  %%r%d = alloca %s, align %d\n", slot, tyStr, align)
  cg_out = prevOut
End Sub
Public Sub CgEmitSlice(pos, slen As Integer)
  For i = 0 To slen - 1 Do
    Dim ch As Integer = g_srcPool(pos + i)
    fputc(ch, cg_out)
  End For
End Sub
Public Sub CgEmitSymName(pos, slen, modId, isPrivate As Integer)
  If (isPrivate = 1) And (modId > 0) Then
    fprintf(cg_out, "__mod%d_", modId)
  Else
    If (cg_target = TgtWindowsX64) And (isPrivate = 0) Then
      If SliceEqualsStr(pos, slen, "popen", 5) Then
        fprintf(cg_out, "_popen")
        Return
      End If
      If SliceEqualsStr(pos, slen, "pclose", 6) Then
        fprintf(cg_out, "_pclose")
        Return
      End If
    End If
  End If
  CgEmitSlice(pos, slen)
End Sub
Public Function CgFindEnum(pos, slen As Integer) As Integer
  For i = 0 To cg_enumCount - 1 Do
    If SlicesEqual(cg_enums(i).namePos, cg_enums(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindEnumVal(enumIdx, memPos, memLen As Integer, ByRef outVal As Integer) As Boolean
  Dim st = cg_enums(enumIdx).memStart, cnt = cg_enums(enumIdx).memCount, i = 0 As Integer
  While i < cnt Do
    If SlicesEqual(cg_enumMems(st + i).namePos, cg_enumMems(st + i).nameLen, memPos, memLen) Then
      outVal = cg_enumMems(st + i).value
      Return True
    End If
    i = i + 1
  End While
  Return False
End Function
Public Function CgFindUnqualEnumVal(memPos, memLen As Integer, ByRef outVal As Integer) As Boolean
  For i = 0 To cg_enumCount - 1 Do
    If (cg_enums(i).isPrivate = 1) And (cg_enums(i).modId = cg_curModId) Then
      If CgFindEnumVal(i, memPos, memLen, ByRef outVal) Then
        Return True
      End If
    End If
  End For
  For i = 0 To cg_enumCount - 1 Do
    If cg_enums(i).isPrivate = 0 Then
      If CgFindEnumVal(i, memPos, memLen, ByRef outVal) Then
        Return True
      End If
    End If
  End For
  Return False
End Function
Public Function CgFindUnion(pos, slen As Integer) As Integer
  For i = 0 To cg_unionCount - 1 Do
    If (cg_unions(i).isPrivate = 1) And (cg_unions(i).modId = cg_curModId) And SlicesEqual(cg_unions(i).namePos, cg_unions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To cg_unionCount - 1 Do
    If SlicesEqual(cg_unions(i).namePos, cg_unions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindUnionVariant(uIdx, vPos, vLen As Integer) As Integer
  Dim st = cg_unions(uIdx).varStart, cnt = cg_unions(uIdx).varCount As Integer
  For i = 0 To cnt - 1 Do
    If SlicesEqual(cg_unionVars(st + i).namePos, cg_unionVars(st + i).nameLen, vPos, vLen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindUnqualUnionVariant(vPos, vLen As Integer, ByRef outUIdx, outVIdx As Integer) As Boolean
  For i = 0 To cg_unionCount - 1 Do
    If (cg_unions(i).isPrivate = 1) And (cg_unions(i).modId = cg_curModId) Then
      Dim vi As Integer = CgFindUnionVariant(i, vPos, vLen)
      If vi >= 0 Then
        outUIdx = i
        outVIdx = vi
        Return True
      End If
    End If
  End For
  For i = 0 To cg_unionCount - 1 Do
    If cg_unions(i).isPrivate = 0 Then
      Dim vi As Integer = CgFindUnionVariant(i, vPos, vLen)
      If vi >= 0 Then
        outUIdx = i
        outVIdx = vi
        Return True
      End If
    End If
  End For
  Return False
End Function
Public Function CgFindStruct(pos, slen As Integer) As Integer
  For i = 0 To cg_structCount - 1 Do
    If SlicesEqual(cg_structs(i).namePos, cg_structs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindStructField(structIdx, fPos, fLen As Integer, ByRef outTy As TypeInfo) As Integer
  Dim st = cg_structs(structIdx).fieldStart, cnt = cg_structs(structIdx).fieldCount, i = 0 As Integer
  While i < cnt Do
    If SlicesEqual(cg_fields(st + i).namePos, cg_fields(st + i).nameLen, fPos, fLen) Then
      outTy = cg_fields(st + i).ty
      Return i
    End If
    i = i + 1
  End While
  Return -1
End Function
Public Function CgFindGlobal(pos, slen As Integer) As Integer
  For i = 0 To cg_globalCount - 1 Do
    If (cg_globals(i).isPrivate = 1) And (cg_globals(i).modId = cg_curModId) And SlicesEqual(cg_globals(i).namePos, cg_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To cg_globalCount - 1 Do
    If (cg_globals(i).isPrivate = 0) And SlicesEqual(cg_globals(i).namePos, cg_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindFunc(pos, slen As Integer) As Integer
  For i = 0 To cg_funcCount - 1 Do
    If (cg_funcs(i).isPrivate = 1) And (cg_funcs(i).modId = cg_curModId) And SlicesEqual(cg_funcs(i).namePos, cg_funcs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To cg_funcCount - 1 Do
    If (cg_funcs(i).isPrivate = 0) And SlicesEqual(cg_funcs(i).namePos, cg_funcs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function CgFindLocal(pos, slen As Integer) As Integer
  Dim i As Integer = cg_localCount - 1
  While i >= 0 Do
    If SlicesEqual(cg_locals(i).namePos, cg_locals(i).nameLen, pos, slen) Then
      Return i
    End If
    i = i - 1
  End While
  Return -1
End Function
Public Function CgNormKind(k As Integer) As Integer
  If k = TyEnum Then
    Return TyInt
  End If
  Return k
End Function
Public Function CgTypesMatch(t1 As TypeInfo, t2 As TypeInfo) As Boolean
  If t1.arrLen <> t2.arrLen Then
    Return False
  End If
  Dim k1 As Integer = CgNormKind(t1.kind)
  Dim k2 As Integer = CgNormKind(t2.kind)
  If k1 <> k2 Then
    Return False
  End If
  If (k1 = TyStruct) Or (k1 = TyUnion) Then
    Return t1.typeIdx = t2.typeIdx
  End If
  Return True
End Function
