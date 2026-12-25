Public Sub CgEmitAsyncFunc(fnNodeId As Integer, fnIdx As Integer)
  Dim fi As CgFuncInfo = cg_funcs(fnIdx)
  cg_curFuncIdx = fnIdx
  cg_curFuncTag = 1
  cg_curFuncAux = fnIdx
  Dim hasRes As Integer = 0
  If fi.bodyRetTy.kind <> TyNothing Then
    hasRes = 1
  End If
  Dim pBase As Integer = 2 + hasRes

  ' 1) Emit internal body function @__vb_async_body_<sym>
  cg_reg = 1
  cg_localCount = 0
  cg_blockEnded = 0
  cg_loopDepth = 0
  cg_deferCount = 0
  cg_lblScopeCount = 0
  cg_inDeferEmit = 0
  cg_deferInnerBase = 0
  cg_deferOuterTop = -1
  cg_curRetTy = fi.bodyRetTy
  cg_curModId = fi.modId
  CgResetScopes()
  CgCollectLabelScopes(g_nodes(fnNodeId).firstChild, g_nodes(fnNodeId).childCount)
  CgResetScopes()

  fprintf(cg_out, "define internal ")
  CgEmitLlvmType(fi.bodyRetTy)
  fprintf(cg_out, " @__vb_async_body_")
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, "(")
  For i = 0 To fi.paramCount - 1 Do
    If i > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(fi.paramStart + i))
    fprintf(cg_out, " %%p%d", i)
  End For
  If cg_debugInfo = 1 Then
    cg_curDbgSub = CgDbgAllocSub(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate, 1, 0, -1, -1, 1, 0, g_nodes(fnNodeId).line)
    cg_curDbgFnLoc = CgDbgAllocLoc(g_nodes(fnNodeId).line, cg_curDbgSub)
    fprintf(cg_out, ") !dbg !%d {\nentry:\n", cg_curDbgSub)
  Else
    cg_curDbgSub = -1
    cg_curDbgFnLoc = -1
    fprintf(cg_out, ") {\nentry:\n")
  End If
  CgBeginFuncBody()

  For j = 0 To fi.paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(fi.paramStart + j)
    Dim directPtr As Boolean = (p.isByRef = 1) Or (p.ty.arrLen < 0)
    If directPtr Then
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = -(j + 1),
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    Else
      Dim slot As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = alloca ", slot)
      CgEmitLlvmType(p.ty)
      fprintf(cg_out, ", align 8\n")
      If CgIsAggregate(p.ty) Then
        Dim sz As Integer = CgTypeSize(p.ty)
        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align 8 %%r%d, ptr align 8 %%p%d, i64 %d, i1 false)\n", slot, j, sz)
      Else
        Dim align As Integer = CgTypeAlign(p.ty)
        fprintf(cg_out, "  store ")
        CgEmitLlvmType(p.ty)
        fprintf(cg_out, " %%p%d, ptr %%r%d, align %d\n", j, slot, align)
      End If
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = slot,
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    End If
  End For

  Dim bStart = g_nodes(fnNodeId).firstChild, bCount = g_nodes(fnNodeId).childCount, k = 0 As Integer
  While k < bCount Do
    CgEmitStmt(g_kids(bStart + k))
    k = k + 1
  End While
  If cg_blockEnded = 0 Then
    CgEmitDefersDownTo(0)
    If fi.bodyRetTy.kind = TyNothing Then
      fprintf(cg_out, "  ret void\n")
    Else
      fprintf(cg_out, "  ret ")
      CgEmitLlvmType(fi.bodyRetTy)
      fprintf(cg_out, " ")
      CgEmitZeroVal(fi.bodyRetTy)
      fprintf(cg_out, "\n")
    End If
  End If
  cg_deferCount = 0
  CgEndFuncBody()
  cg_curDbgSub = -1
  cg_curDbgFnLoc = -1
  fprintf(cg_out, "}\n\n")

  ' 2) Emit pthread/deferred thunk @__vb_async_thunk_<sym>(ptr %frame) -> ptr
  cg_reg = 1
  fprintf(cg_out, "define internal ptr @__vb_async_thunk_")
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, "(ptr %%frame) {\nentry:\n")
  Dim argRegs(64) As Integer
  For j = 0 To fi.paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(fi.paramStart + j)
    Dim fpReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds %%struct.__vb_async_", fpReg)
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
    fprintf(cg_out, ", ptr %%frame, i32 0, i32 %d\n", pBase + j)
    If (p.isByRef = 1) Or (p.ty.arrLen < 0) Then
      Dim lv As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load ptr, ptr %%r%d, align %d\n", lv, fpReg, cg_ptrAlign)
      argRegs(j) = lv
    Else
      If CgIsAggregate(p.ty) Then
        argRegs(j) = fpReg
      Else
        Dim lv As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = load ", lv)
        CgEmitLlvmType(p.ty)
        fprintf(cg_out, ", ptr %%r%d, align %d\n", fpReg, CgTypeAlign(p.ty))
        argRegs(j) = lv
      End If
    End If
  End For
  Dim resReg As Integer = 0
  If hasRes = 1 Then
    resReg = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ", resReg)
    CgEmitLlvmType(fi.bodyRetTy)
  Else
    fprintf(cg_out, "  call void")
  End If
  fprintf(cg_out, " @__vb_async_body_")
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, "(")
  For j = 0 To fi.paramCount - 1 Do
    If j > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(fi.paramStart + j))
    fprintf(cg_out, " %%r%d", argRegs(j))
  End For
  fprintf(cg_out, ")\n")
  If hasRes = 1 Then
    Dim rpReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds %%struct.__vb_async_", rpReg)
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
    fprintf(cg_out, ", ptr %%frame, i32 0, i32 2\n")
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(fi.bodyRetTy)
    fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", resReg, rpReg, CgTypeAlign(fi.bodyRetTy))
  End If
  fprintf(cg_out, "  ret ptr null\n}\n\n")

  ' 3) Emit launcher @<sym>(params...) -> ptr (Task(T))
  cg_reg = 1
  If fi.isPublic = 1 Then
    fprintf(cg_out, "define ptr @")
  Else
    fprintf(cg_out, "define internal ptr @")
  End If
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, "(")
  For i = 0 To fi.paramCount - 1 Do
    If i > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(fi.paramStart + i))
    fprintf(cg_out, " %%p%d", i)
  End For
  fprintf(cg_out, ") {\nentry:\n")
  Dim szp = CgNextReg(), sz = CgNextReg(), frm = CgNextReg(), thkSlot = CgNextReg() As Integer
  fprintf(cg_out, "  %%r%d = getelementptr %%struct.__vb_async_", szp)
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, ", ptr null, i32 1\n")
  fprintf(cg_out, "  %%r%d = ptrtoint ptr %%r%d to i64\n", sz, szp)
  fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 1, i64 %%r%d)\n", frm, sz)
  fprintf(cg_out, "  %%r%d = getelementptr inbounds %%struct.__vb_async_", thkSlot)
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, ", ptr %%r%d, i32 0, i32 1\n", frm)
  fprintf(cg_out, "  store ptr @__vb_async_thunk_")
  CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  fprintf(cg_out, ", ptr %%r%d, align %d\n", thkSlot, cg_ptrAlign)

  For j = 0 To fi.paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(fi.paramStart + j)
    Dim dstReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds %%struct.__vb_async_", dstReg)
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
    fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", frm, pBase + j)
    If (p.isByRef = 1) Or (p.ty.arrLen < 0) Then
      fprintf(cg_out, "  store ptr %%p%d, ptr %%r%d, align %d\n", j, dstReg, cg_ptrAlign)
    Else
      If CgIsAggregate(p.ty) Then
        Dim al = CgTypeAlign(p.ty), psz = CgTypeSize(p.ty) As Integer
        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%p%d, i64 %d, i1 false)\n", al, dstReg, al, j, psz)
      Else
        fprintf(cg_out, "  store ")
        CgEmitLlvmType(p.ty)
        fprintf(cg_out, " %%p%d, ptr %%r%d, align %d\n", j, dstReg, CgTypeAlign(p.ty))
      End If
    End If
  End For

  If cg_isFreestanding = 0 Then
    Dim tidSlot As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = getelementptr inbounds %%struct.__vb_async_", tidSlot)
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
    fprintf(cg_out, ", ptr %%r%d, i32 0, i32 0\n", frm)
    fprintf(cg_out, "  call i32 @pthread_create(ptr %%r%d, ptr null, ptr @__vb_async_thunk_", tidSlot)
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
    fprintf(cg_out, ", ptr %%r%d)\n", frm)
  End If
  fprintf(cg_out, "  ret ptr %%r%d\n}\n\n", frm)
End Sub
Public Sub CgEmitFunc(fnNodeId As Integer, fnIdx As Integer)
  Dim fi As CgFuncInfo = cg_funcs(fnIdx)
  cg_curFuncIdx = fnIdx
  cg_curFuncTag = 1
  cg_curFuncAux = fnIdx
  If fi.isAsync = 1 Then
    CgEmitAsyncFunc(fnNodeId, fnIdx)
    Return
  End If
  cg_reg = 1
  cg_localCount = 0
  cg_blockEnded = 0
  cg_loopDepth = 0
  cg_deferCount = 0
  cg_lblScopeCount = 0
  cg_inDeferEmit = 0
  cg_deferInnerBase = 0
  cg_deferOuterTop = -1
  cg_curRetTy = fi.retTy
  cg_curModId = fi.modId
  CgResetScopes()
  CgCollectLabelScopes(g_nodes(fnNodeId).firstChild, g_nodes(fnNodeId).childCount)
  CgResetScopes()

  Dim renameMain As Boolean = (cg_testMode = 1) And (cg_testCount > 0) And SliceEqualsStr(fi.namePos, fi.nameLen, "main", 4)
  If (fi.isPublic = 1) And (Not renameMain) Then
    fprintf(cg_out, "define ")
  Else
    fprintf(cg_out, "define internal ")
  End If
  CgEmitLlvmType(fi.retTy)
  fprintf(cg_out, " @")
  If renameMain Then
    fprintf(cg_out, "__vb_user_main")
  Else
    CgEmitSymName(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate)
  End If
  fprintf(cg_out, "(")
  For i = 0 To fi.paramCount - 1 Do
    If i > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(fi.paramStart + i))
    fprintf(cg_out, " %%p%d", i)
  End For
  If cg_debugInfo = 1 Then
    Dim isLoc As Integer = 1
    If (fi.isPublic = 1) And (Not renameMain) Then
      isLoc = 0
    End If
    Dim rMainInt As Integer = 0
    If renameMain Then
      rMainInt = 1
    End If
    cg_curDbgSub = CgDbgAllocSub(fi.namePos, fi.nameLen, fi.modId, fi.isPrivate, isLoc, 0, -1, -1, 0, rMainInt, g_nodes(fnNodeId).line)
    cg_curDbgFnLoc = CgDbgAllocLoc(g_nodes(fnNodeId).line, cg_curDbgSub)
    fprintf(cg_out, ") !dbg !%d {\nentry:\n", cg_curDbgSub)
  Else
    cg_curDbgSub = -1
    cg_curDbgFnLoc = -1
    fprintf(cg_out, ") {\nentry:\n")
  End If
  CgBeginFuncBody()

  ' Bind parameters to local slots
  For j = 0 To fi.paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(fi.paramStart + j)
    Dim directPtr As Boolean = (p.isByRef = 1) Or (p.ty.arrLen < 0)
    If directPtr Then
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = -(j + 1),
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    Else
      Dim slot As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = alloca ", slot)
      CgEmitLlvmType(p.ty)
      fprintf(cg_out, ", align 8\n")
      If CgIsAggregate(p.ty) Then
        Dim sz As Integer = CgTypeSize(p.ty)
        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align 8 %%r%d, ptr align 8 %%p%d, i64 %d, i1 false)\n", slot, j, sz)
      Else
        Dim align As Integer = CgTypeAlign(p.ty)
        fprintf(cg_out, "  store ")
        CgEmitLlvmType(p.ty)
        fprintf(cg_out, " %%p%d, ptr %%r%d, align %d\n", j, slot, align)
      End If
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = slot,
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    End If
  End For

  Dim bStart As Integer = g_nodes(fnNodeId).firstChild
  Dim bCount As Integer = g_nodes(fnNodeId).childCount
  For k = 0 To bCount - 1 Do
    CgEmitStmt(g_kids(bStart + k))
  End For

  If cg_blockEnded = 0 Then
    CgEmitDefersDownTo(0)
    If fi.retTy.kind = TyNothing Then
      fprintf(cg_out, "  ret void\n")
    Else
      fprintf(cg_out, "  ret ")
      CgEmitLlvmType(fi.retTy)
      fprintf(cg_out, " ")
      CgEmitZeroVal(fi.retTy)
      fprintf(cg_out, "\n")
    End If
  End If
  cg_deferCount = 0
  CgEndFuncBody()
  cg_curDbgSub = -1
  cg_curDbgFnLoc = -1
  fprintf(cg_out, "}\n\n")
End Sub
Public Sub CgEmitOpDef(opNodeId As Integer, opIdx As Integer)
  Dim oi As CgOpInfo = cg_ops(opIdx)
  cg_curFuncIdx = -1
  cg_curFuncTag = 3
  cg_curFuncAux = opIdx
  cg_reg = 1
  cg_localCount = 0
  cg_blockEnded = 0
  cg_loopDepth = 0
  cg_deferCount = 0
  cg_lblScopeCount = 0
  cg_inDeferEmit = 0
  cg_deferInnerBase = 0
  cg_deferOuterTop = -1
  cg_curRetTy = oi.retTy
  cg_curModId = oi.modId
  CgResetScopes()
  CgCollectLabelScopes(g_nodes(opNodeId).firstChild, g_nodes(opNodeId).childCount)
  CgResetScopes()

  If oi.isPublic = 1 Then
    fprintf(cg_out, "define ")
  Else
    fprintf(cg_out, "define internal ")
  End If
  CgEmitLlvmType(oi.retTy)
  fprintf(cg_out, " @")
  CgEmitOpSymName(opIdx)
  fprintf(cg_out, "(")
  For i = 0 To oi.paramCount - 1 Do
    If i > 0 Then
      fprintf(cg_out, ", ")
    End If
    CgEmitParamLlvmType(cg_params(oi.paramStart + i))
    fprintf(cg_out, " %%p%d", i)
  End For
  If cg_debugInfo = 1 Then
    Dim isLoc As Integer = 1
    If oi.isPublic = 1 Then
      isLoc = 0
    End If
    cg_curDbgSub = CgDbgAllocSub(0, 0, oi.modId, oi.isPrivate, isLoc, 1, opIdx, -1, 0, 0, g_nodes(opNodeId).line)
    cg_curDbgFnLoc = CgDbgAllocLoc(g_nodes(opNodeId).line, cg_curDbgSub)
    fprintf(cg_out, ") !dbg !%d {\nentry:\n", cg_curDbgSub)
  Else
    cg_curDbgSub = -1
    cg_curDbgFnLoc = -1
    fprintf(cg_out, ") {\nentry:\n")
  End If
  CgBeginFuncBody()

  For j = 0 To oi.paramCount - 1 Do
    Dim p As CgParamInfo = cg_params(oi.paramStart + j)
    Dim directPtr As Boolean = (p.isByRef = 1) Or (p.ty.arrLen < 0)
    If directPtr Then
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = -(j + 1),
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    Else
      Dim slot As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = alloca ", slot)
      CgEmitLlvmType(p.ty)
      fprintf(cg_out, ", align 8\n")
      If CgIsAggregate(p.ty) Then
        Dim sz As Integer = CgTypeSize(p.ty)
        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align 8 %%r%d, ptr align 8 %%p%d, i64 %d, i1 false)\n", slot, j, sz)
      Else
        Dim align As Integer = CgTypeAlign(p.ty)
        fprintf(cg_out, "  store ")
        CgEmitLlvmType(p.ty)
        fprintf(cg_out, " %%p%d, ptr %%r%d, align %d\n", j, slot, align)
      End If
      cg_locals(cg_localCount) = CgLocalSym With (
        namePos = p.namePos,
        nameLen = p.nameLen,
        slotReg = slot,
        isIndirect = 0,
        ty = p.ty
      )
      cg_localCount = cg_localCount + 1
    End If
  End For

  Dim bStart As Integer = g_nodes(opNodeId).firstChild
  Dim bCount As Integer = g_nodes(opNodeId).childCount
  For k = 0 To bCount - 1 Do
    CgEmitStmt(g_kids(bStart + k))
  End For

  If cg_blockEnded = 0 Then
    CgEmitDefersDownTo(0)
    fprintf(cg_out, "  ret ")
    CgEmitLlvmType(oi.retTy)
    fprintf(cg_out, " ")
    CgEmitZeroVal(oi.retTy)
    fprintf(cg_out, "\n")
  End If
  cg_deferCount = 0
  CgEndFuncBody()
  cg_curDbgSub = -1
  cg_curDbgFnLoc = -1
  fprintf(cg_out, "}\n\n")
End Sub
Public Sub CgEmitTestFn(tdNodeId As Integer, testIdx As Integer)
  cg_curFuncIdx = -1
  cg_curFuncTag = 2
  cg_curFuncAux = testIdx
  cg_reg = 1
  cg_localCount = 0
  cg_blockEnded = 0
  cg_loopDepth = 0
  cg_deferCount = 0
  cg_lblScopeCount = 0
  cg_inDeferEmit = 0
  cg_deferInnerBase = 0
  cg_deferOuterTop = -1
  cg_curModId = g_nodes(tdNodeId).modId
  cg_curRetTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
  cg_inTestFn = 1
  CgResetScopes()
  CgCollectLabelScopes(g_nodes(tdNodeId).firstChild, g_nodes(tdNodeId).childCount)
  CgResetScopes()

  If cg_debugInfo = 1 Then
    cg_curDbgSub = CgDbgAllocSub(0, 0, g_nodes(tdNodeId).modId, 1, 1, 0, -1, testIdx, 0, 0, g_nodes(tdNodeId).line)
    cg_curDbgFnLoc = CgDbgAllocLoc(g_nodes(tdNodeId).line, cg_curDbgSub)
    fprintf(cg_out, "define internal void @__vb_test_%d() !dbg !%d {\nentry:\n", testIdx, cg_curDbgSub)
  Else
    cg_curDbgSub = -1
    cg_curDbgFnLoc = -1
    fprintf(cg_out, "define internal void @__vb_test_%d() {\nentry:\n", testIdx)
  End If
  CgBeginFuncBody()
  Dim bStart As Integer = g_nodes(tdNodeId).firstChild
  Dim bCount As Integer = g_nodes(tdNodeId).childCount
  For k = 0 To bCount - 1 Do
    CgEmitStmt(g_kids(bStart + k))
  End For
  If cg_blockEnded = 0 Then
    CgEmitDefersDownTo(0)
    fprintf(cg_out, "  ret void\n")
  End If
  cg_deferCount = 0
  CgEndFuncBody()
  cg_curDbgSub = -1
  cg_curDbgFnLoc = -1
  fprintf(cg_out, "}\n\n")
  cg_inTestFn = 0
End Sub
Public Sub CgEmitTrapDecl()
  ' llvm.trap is declared once per compile: the freestanding assert, bounds,
  ' and arena-OOM runtimes all call it, and duplicate declares are a hard
  ' clang error ("invalid redefinition of function").
  If cg_trapDeclEmitted = 0 Then
    fputs("declare void @llvm.trap()\n", cg_out)
    cg_trapDeclEmitted = 1
  End If
End Sub
Public Sub CgEmitAssertRuntime()
  If (cg_testMode = 1) And (cg_testCount > 0) Then
    If (cg_emittedFflush = 0) And (Not CgHasExtern("fflush", 6)) Then
      fputs("declare i32 @fflush(ptr)\n", cg_out)
      cg_emittedFflush = 1
    End If
    fputs(IR_ASSERT_TEST_DECLS, cg_out)
    fputs(IR_ASSERT_TEST_FN, cg_out)
    Return
  End If

  If cg_usesAssert = 1 Then
    If cg_isFreestanding = 1 Then
      CgEmitTrapDecl()
      fputs(IR_ASSERT_FREESTANDING_FN, cg_out)
      Return
    End If
    If (cg_emittedExit = 0) And (Not CgHasExtern("exit", 4)) Then
      fputs("declare void @exit(i32)\n", cg_out)
      cg_emittedExit = 1
    End If
    If (cg_emittedFflush = 0) And (Not CgHasExtern("fflush", 6)) Then
      fputs("declare i32 @fflush(ptr)\n", cg_out)
      cg_emittedFflush = 1
    End If
    fputs(IR_ASSERT_NORM_DECLS, cg_out)
    fputs(IR_ASSERT_NORM_FN, cg_out)
  End If
End Sub
Public Sub CgEmitBoundsRuntime()
  If cg_isFreestanding = 1 Then
    CgEmitTrapDecl()
    fputs(IR_BOUNDS_FREESTANDING_FN, cg_out)
    Return
  End If
  If (cg_emittedExit = 0) And (Not CgHasExtern("exit", 4)) Then
    fputs("declare void @exit(i32)\n", cg_out)
    cg_emittedExit = 1
  End If
  If (cg_emittedFflush = 0) And (Not CgHasExtern("fflush", 6)) Then
    fputs("declare i32 @fflush(ptr)\n", cg_out)
    cg_emittedFflush = 1
  End If
  fputs(IR_BOUNDS_HOSTED_FN, cg_out)
End Sub
Public Sub CgEmitTestMain(progRoot As Integer)
  Dim defStart As Integer = g_nodes(progRoot).firstChild
  Dim defCount As Integer = g_nodes(progRoot).childCount
  fputs(IR_TEST_MAIN_PROLOGUE, cg_out)

  Dim tIdx As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).kind = NdTestDef Then
      Dim nameStrId As Integer = g_nodes(d).op
      fprintf(cg_out, "  store i32 0, ptr @__vb_test_cur_fail, align 4\n  call void @__vb_test_%d()\n  %%tf_%d = load i32, ptr @__vb_test_cur_fail, align 4\n  %%tok_%d = icmp eq i32 %%tf_%d, 0\n  br i1 %%tok_%d, label %%tpass_%d, label %%tfail_%d\ntpass_%d:\n", tIdx, tIdx, tIdx, tIdx, tIdx, tIdx, tIdx, tIdx)
      fprintf(cg_out, "  call i32 (ptr, ...) @printf(ptr @__vb_test_pass_fmt, ptr @.str_%d)\n  call i32 @fflush(ptr null)\n  %%p0_%d = load i32, ptr %%passed, align 4\n  %%p1_%d = add i32 %%p0_%d, 1\n  store i32 %%p1_%d, ptr %%passed, align 4\n  br label %%tnext_%d\ntfail_%d:\n", nameStrId, tIdx, tIdx, tIdx, tIdx, tIdx, tIdx)
      fprintf(cg_out, "  call i32 (ptr, ...) @printf(ptr @__vb_test_fail_fmt, ptr @.str_%d)\n  call i32 @fflush(ptr null)\n  %%f0_%d = load i32, ptr %%failed, align 4\n  %%f1_%d = add i32 %%f0_%d, 1\n  store i32 %%f1_%d, ptr %%failed, align 4\n  br label %%tnext_%d\ntnext_%d:\n", nameStrId, tIdx, tIdx, tIdx, tIdx, tIdx, tIdx)
      tIdx = tIdx + 1
    End If
  End For

  fputs(IR_TEST_MAIN_EPILOGUE, cg_out)
End Sub
Public Sub CgEmitArenaRuntime()
  fputs(IR_ARENA_RT_INIT_HEAP, cg_out)
  fputs(IR_ARENA_RT_INIT_BUF, cg_out)
  fputs(IR_ARENA_RT_ALLOC, cg_out)
  If cg_isFreestanding = 1 Then
    CgEmitTrapDecl()
    fputs(IR_ARENA_RT_OOM_FREESTANDING, cg_out)
  Else
    If (cg_emittedExit = 0) And (Not CgHasExtern("exit", 4)) Then
      fputs("declare void @exit(i32)\n", cg_out)
      cg_emittedExit = 1
    End If
    If (cg_emittedFflush = 0) And (Not CgHasExtern("fflush", 6)) Then
      fputs("declare i32 @fflush(ptr)\n", cg_out)
      cg_emittedFflush = 1
    End If
    fputs(IR_ARENA_RT_OOM_HOSTED, cg_out)
  End If
  fputs(IR_ARENA_RT_OPS, cg_out)
  fputs(IR_ARENA_RT_REWIND_DESTROY, cg_out)
End Sub
Public Sub CgEmitStrConcatRuntime()
  ' Dedup: the module preamble (codegen_entry.vb) may have already emitted
  ' the strlen extern (hosted mode or a StrLen built-in call site); clang
  ' rejects a second identical declare as an invalid redefinition.
  If (cg_emittedStrLen = 0) And (Not CgHasExtern("strlen", 6)) Then
    fputs("declare i64 @strlen(ptr)\n", cg_out)
  End If
  If (cg_isFreestanding = 1) And (cg_usesCalloc = 0) And (Not CgHasExtern("calloc", 6)) Then
    fputs("declare ptr @calloc(i64, i64)\n", cg_out)
  End If
  fputs(IR_STR_CONCAT_RT, cg_out)
End Sub
Public Sub CgEmitStrEqRuntime()
  If Not CgHasExtern("strcmp", 6) Then
    fputs("declare i32 @strcmp(ptr, ptr)\n", cg_out)
  End If
  fputs(IR_STR_EQ_RT, cg_out)
End Sub
