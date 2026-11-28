Public Function CgEmitExpr2(id As Integer, ByRef outTy As TypeInfo) As Integer
  Dim k As Integer = g_nodes(id).kind
  If k = NdBinOp Then
    Dim op As Integer = g_nodes(id).op
    Dim t1 As TypeInfo
    Dim t2 As TypeInfo
    Dim v1 As Integer = CgEmitExpr(g_nodes(id).left, ByRef t1)
    ' Short-circuit boolean And / Or using stack-free trampoline phi blocks.
    ' Integer operands keep bitwise `and` / `or` semantics below.
    If ((op = TkAnd) Or (op = TkOr)) And (t1.kind = TyBoolean) And (t1.arrLen = 0) And (Not CgHasBoolStructOp(op)) Then
      Dim scLbl As Integer = CgNextLbl()
      If op = TkAnd Then
        fprintf(cg_out, "  br i1 %%r%d, label %%sc_rhs_%d, label %%sc_short_%d\n", v1, scLbl, scLbl)
      Else
        fprintf(cg_out, "  br i1 %%r%d, label %%sc_short_%d, label %%sc_rhs_%d\n", v1, scLbl, scLbl)
      End If
      fprintf(cg_out, "sc_short_%d:\n", scLbl)
      fprintf(cg_out, "  br label %%sc_end_%d\n", scLbl)
      fprintf(cg_out, "sc_rhs_%d:\n", scLbl)
      Dim v2Sc As Integer = CgEmitExpr(g_nodes(id).right, ByRef t2)
      If t2.kind <> TyBoolean Then
        Dim b2Bits As Integer = CgIntBits(t2.kind)
        If b2Bits > 0 Then
          Dim cv As Integer = CgNextReg()
          fprintf(cg_out, "  %%r%d = icmp ne i%d %%r%d, 0\n", cv, b2Bits, v2Sc)
          v2Sc = cv
        End If
      End If
      fprintf(cg_out, "  br label %%sc_rhs_end_%d\n", scLbl)
      fprintf(cg_out, "sc_rhs_end_%d:\n", scLbl)
      fprintf(cg_out, "  br label %%sc_end_%d\n", scLbl)
      fprintf(cg_out, "sc_end_%d:\n", scLbl)
      Dim scRes As Integer = CgNextReg()
      If op = TkAnd Then
        fprintf(cg_out, "  %%r%d = phi i1 [ false, %%sc_short_%d ], [ %%r%d, %%sc_rhs_end_%d ]\n", scRes, scLbl, v2Sc, scLbl)
      Else
        fprintf(cg_out, "  %%r%d = phi i1 [ true, %%sc_short_%d ], [ %%r%d, %%sc_rhs_end_%d ]\n", scRes, scLbl, v2Sc, scLbl)
      End If
      outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return scRes
    End If
    Dim v2 As Integer = CgEmitExpr(g_nodes(id).right, ByRef t2)
    If ((t1.arrLen = 0) And ((t1.kind = TyStruct) Or (t1.kind = TyUnion))) Or ((t2.arrLen = 0) And ((t2.kind = TyStruct) Or (t2.kind = TyUnion))) Then
      Dim boi As Integer = CgFindBinOp(op, t1, g_nodes(id).left, t2, g_nodes(id).right)
      If boi >= 0 Then
        Return CgEmitOpCall2(boi, v1, t1, v2, t2, ByRef outTy)
      End If
    End If
    Dim s1 As Boolean = ((t1.arrLen = 0) And (t1.kind = TyPointer)) Or ((t1.arrLen <> 0) And (t1.kind = TyByte))
    Dim s2 As Boolean = ((t2.arrLen = 0) And (t2.kind = TyPointer)) Or ((t2.arrLen <> 0) And (t2.kind = TyByte))
    If (op = TkAmp) Or ((op = TkPlus) And s1 And s2) Then
      cg_usesStrConcat = 1
      Dim sr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = call ptr @__vb_str_concat(ptr %%r%d, ptr %%r%d)\n", sr, v1, v2)
      outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Return sr
    End If
    Dim unified As TypeInfo = t1
    If ((op = TkEq) Or (op = TkNeq)) And ((t1.kind = TyFuncPtr) Or (t2.kind = TyFuncPtr)) Then
      If t1.kind = TyFuncPtr Then
        v2 = CgCoerceScalar(v2, t2, t1)
        unified = t1
      Else
        v1 = CgCoerceScalar(v1, t1, t2)
        unified = t2
      End If
    Else
    If CgIsFloat(t1.kind) Or CgIsFloat(t2.kind) Then
      If (t1.kind = TySingle) And (t2.kind = TyDouble) And (g_nodes(g_nodes(id).right).kind = NdFloatLit) Then
        v2 = CgCoerceScalar(v2, t2, t1)
        unified = t1
      Else
        If (t2.kind = TySingle) And (t1.kind = TyDouble) And (g_nodes(g_nodes(id).left).kind = NdFloatLit) Then
          v1 = CgCoerceScalar(v1, t1, t2)
          unified = t2
        Else
          If t1.kind <> t2.kind Then
            If (t1.kind = TyDouble) Or (t2.kind = TyDouble) Then
              unified = TypeInfo With ( kind = TyDouble, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
            Else
              unified = TypeInfo With ( kind = TySingle, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
            End If
            v1 = CgCoerceScalar(v1, t1, unified)
            v2 = CgCoerceScalar(v2, t2, unified)
          End If
        End If
      End If
    Else
      ' Contextual literal adaptation (e.g. Byte/Long op IntLit)
      Dim b1 As Integer = CgIntBits(t1.kind)
      Dim b2 As Integer = CgIntBits(t2.kind)
      If (b1 > 0) And (b2 > 0) And (b1 <> b2) Then
        If g_nodes(g_nodes(id).right).kind = NdIntLit Then
          v2 = CgCoerceScalar(v2, t2, t1)
          unified = t1
        Else
          If g_nodes(g_nodes(id).left).kind = NdIntLit Then
            v1 = CgCoerceScalar(v1, t1, t2)
            unified = t2
          Else
            If b2 > b1 Then
              v1 = CgCoerceScalar(v1, t1, t2)
              unified = t2
            Else
              v2 = CgCoerceScalar(v2, t2, t1)
              unified = t1
            End If
          End If
        End If
      End If
    End If
    End If

    Dim r As Integer = CgNextReg()
    outTy = unified
    If CgIsFloat(unified.kind) Then
      Match op With
        Case TkPlus Then
          fprintf(cg_out, "  %%r%d = fadd ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkMinus Then
          fprintf(cg_out, "  %%r%d = fsub ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkStar Then
          fprintf(cg_out, "  %%r%d = fmul ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkSlash Then
          fprintf(cg_out, "  %%r%d = fdiv ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkMod Then
          fprintf(cg_out, "  %%r%d = frem ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        Case TkEq Then
          fprintf(cg_out, "  %%r%d = fcmp oeq ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkNeq Then
          fprintf(cg_out, "  %%r%d = fcmp une ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkLt Then
          fprintf(cg_out, "  %%r%d = fcmp olt ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkGt Then
          fprintf(cg_out, "  %%r%d = fcmp ogt ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkLe Then
          fprintf(cg_out, "  %%r%d = fcmp ole ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
        Case TkGe Then
          fprintf(cg_out, "  %%r%d = fcmp oge ", r)
          CgEmitLlvmType(unified)
          fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
          outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      End Match
      Return r
    End If
    Match op With
      Case TkPlus Then
        fprintf(cg_out, "  %%r%d = add nsw ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkMinus Then
        fprintf(cg_out, "  %%r%d = sub nsw ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkStar Then
        fprintf(cg_out, "  %%r%d = mul nsw ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkSlash Then
        fprintf(cg_out, "  %%r%d = sdiv ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkMod Then
        fprintf(cg_out, "  %%r%d = srem ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkAnd Then
        fprintf(cg_out, "  %%r%d = and ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkOr Then
        fprintf(cg_out, "  %%r%d = or ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkXor Then
        fprintf(cg_out, "  %%r%d = xor ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkShl Then
        fprintf(cg_out, "  %%r%d = shl ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkShr Then
        fprintf(cg_out, "  %%r%d = lshr ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
      Case TkEq Then
        fprintf(cg_out, "  %%r%d = icmp eq ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkNeq Then
        fprintf(cg_out, "  %%r%d = icmp ne ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkLt Then
        fprintf(cg_out, "  %%r%d = icmp slt ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkGt Then
        fprintf(cg_out, "  %%r%d = icmp sgt ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkLe Then
        fprintf(cg_out, "  %%r%d = icmp sle ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
      Case TkGe Then
        fprintf(cg_out, "  %%r%d = icmp sge ", r)
        CgEmitLlvmType(unified)
        fprintf(cg_out, " %%r%d, %%r%d\n", v1, v2)
        outTy = TypeInfo With ( kind = TyBoolean, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    End Match
    Return r
  End If
  If k = NdSizeOf Then
    Dim ty As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim r As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = add i32 0, %d\n", r, CgTypeSize(ty))
    outTy = TypeInfo With ( kind = TyInt, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return r
  End If
  If k = NdCast Then
    Dim srcTy As TypeInfo
    Dim srcReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef srcTy)
    Dim dstKind As Integer = g_nodes(id).tyKind
    Dim dstTy As TypeInfo With ( kind = dstKind, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    outTy = dstTy

    If (srcTy.arrLen = 0) And (srcTy.kind = dstKind) Then
      Return srcReg
    End If

    If dstKind = TyBoolean Then
      Dim r As Integer = CgNextReg()
      If CgIsFloat(srcTy.kind) Then
        fprintf(cg_out, "  %%r%d = fcmp une ", r)
        CgEmitLlvmType(srcTy)
        fprintf(cg_out, " %%r%d, 0.0\n", srcReg)
        Return r
      End If
      If (srcTy.kind = TyPointer) Or (srcTy.kind = TyFuncPtr) Or (srcTy.arrLen <> 0) Then
        fprintf(cg_out, "  %%r%d = icmp ne ptr %%r%d, null\n", r, srcReg)
        Return r
      End If
      Dim sb As Integer = CgIntBits(srcTy.kind)
      If sb > 0 Then
        fprintf(cg_out, "  %%r%d = icmp ne i%d %%r%d, 0\n", r, sb, srcReg)
        Return r
      End If
      Return srcReg
    End If

    If (srcTy.arrLen = 0) And (srcTy.kind = TyBoolean) Then
      Dim r As Integer = CgNextReg()
      If CgIsFloat(dstKind) Then
        fprintf(cg_out, "  %%r%d = uitofp i1 %%r%d to ", r, srcReg)
        CgEmitLlvmType(dstTy)
        fprintf(cg_out, "\n")
        Return r
      End If
      Dim tb As Integer = CgIntBits(dstKind)
      If tb > 0 Then
        fprintf(cg_out, "  %%r%d = zext i1 %%r%d to i%d\n", r, srcReg, tb)
        Return r
      End If
      Return srcReg
    End If

    If (srcTy.kind = TyPointer) Or (srcTy.kind = TyFuncPtr) Or (srcTy.arrLen <> 0) Then
      If dstKind = TyPointer Then
        Return srcReg
      End If
      Dim tb As Integer = CgIntBits(dstKind)
      If tb > 0 Then
        Dim r As Integer = CgNextReg()
        fprintf(cg_out, "  %%r%d = ptrtoint ptr %%r%d to i%d\n", r, srcReg, tb)
        Return r
      End If
    End If

    Return CgCoerceScalar(srcReg, srcTy, dstTy)
  End If
  If k = NdStructInit Then
    Dim sIdx As Integer = CgFindStruct(g_nodes(id).intVal, g_nodes(id).lenVal)
    Dim sTy As TypeInfo With (
      kind = TyStruct,
      typeIdx = sIdx,
      arrLen = 0,
      namePos = g_nodes(id).intVal,
      nameLen = g_nodes(id).lenVal
    )
    Dim slot As Integer = CgNextReg()
    CgEmitHoistedAlloca(slot, sTy, 8)
    fprintf(cg_out, "  store ")
    CgEmitLlvmType(sTy)
    fprintf(cg_out, " zeroinitializer, ptr %%r%d, align 8\n", slot)

    Dim st As Integer = g_nodes(id).firstChild
    Dim cnt As Integer = g_nodes(id).childCount
    For i = 0 To cnt - 1 Do
      Dim fi As Integer = g_kids(st + i)
      Dim fTy As TypeInfo
      Dim fIdx As Integer = CgFindStructField(sIdx, g_nodes(fi).intVal, g_nodes(fi).lenVal, ByRef fTy)
      Dim valTy As TypeInfo
      Dim valReg As Integer = CgEmitExpr(g_nodes(fi).left, ByRef valTy)
      Dim fPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
      CgEmitLlvmType(sTy)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", slot, fIdx)
      CgEmitStoreTyped(fPtr, fTy, valReg, valTy)
    End For
    outTy = sTy
    Return slot
  End If
  If k = NdArenaAlloc Then
    cg_usesArena = 1
    Dim arenaPtr As Integer = CgEmitByRefArg(g_nodes(id).left)
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim bytesReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = mul i64 %%r%d, %d\n", bytesReg, cnt64, elemSz)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @__vb_arena_alloc(ptr %%r%d, i64 %%r%d)\n", resReg, arenaPtr, bytesReg)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdHeapAlloc Then
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @calloc(i64 %%r%d, i64 %d)\n", resReg, cnt64, elemSz)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdHeapRealloc Then
    Dim pTy As TypeInfo
    Dim pReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef pTy)
    Dim elemTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim elemSz As Integer = CgTypeSize(elemTy)
    Dim cntTy As TypeInfo
    Dim cntReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef cntTy)
    Dim cnt64 As Integer = CgWidenToI64(cntReg, cntTy)
    Dim bytesReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = mul i64 %%r%d, %d\n", bytesReg, cnt64, elemSz)
    Dim resReg As Integer = CgNextReg()
    fprintf(cg_out, "  %%r%d = call ptr @realloc(ptr %%r%d, i64 %%r%d)\n", resReg, pReg, bytesReg)
    outTy = TypeInfo With (
      kind = elemTy.kind,
      typeIdx = elemTy.typeIdx,
      arrLen = -1,
      namePos = elemTy.namePos,
      nameLen = elemTy.nameLen
    )
    Return resReg
  End If
  If k = NdVolatileLoad Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim valTy As TypeInfo = CgResolveType(g_nodes(id).tyKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    outTy = valTy
    If CgIsAggregate(valTy) Then
      Dim slot As Integer = CgNextReg()
      Dim al As Integer = CgTypeAlign(valTy)
      Dim sz As Integer = CgTypeSize(valTy)
      CgEmitHoistedAlloca(slot, valTy, al)
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 true)\n", al, slot, al, addrPtr, sz)
      Return slot
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(valTy)
    fprintf(cg_out, "  %%r%d = load volatile ", r)
    CgEmitLlvmType(valTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", addrPtr, align)
    Return r
  End If
  If k = NdVolatileStore Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim targetTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    CgEmitStoreTypedEx(addrPtr, targetTy, vReg, vTy, 1)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If
  If k = NdAddressOf Then
    Dim tgt As Integer = g_nodes(id).left
    outTy = TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
      Dim vp = g_nodes(tgt).intVal, vl = g_nodes(tgt).lenVal As Integer
      If (CgFindLocal(vp, vl) < 0) And (CgFindGlobal(vp, vl) < 0) Then
        Dim fIdx As Integer = CgFindFunc(vp, vl)
        If fIdx >= 0 Then
          If cg_funcs(fIdx).isVariadic = 0 Then
            outTy = TypeInfo With ( kind = TyFuncPtr, typeIdx = CgRegisterFpSigFromFunc(fIdx), arrLen = 0, namePos = 0, nameLen = 0 )
          End If
          Dim fr As Integer = CgNextReg()
          If CgFuncNeedsFpWrap(fIdx) Then
            cg_funcs(fIdx).needsFpWrap = 1
            fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr @__vb_fp_wrap_", fr)
            CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, 0, 0)
            fprintf(cg_out, ", i64 0\n")
          Else
            fprintf(cg_out, "  %%r%d = getelementptr inbounds i8, ptr @", fr)
            CgEmitSymName(cg_funcs(fIdx).namePos, cg_funcs(fIdx).nameLen, cg_funcs(fIdx).modId, cg_funcs(fIdx).isPrivate)
            fprintf(cg_out, ", i64 0\n")
          End If
          Return fr
        End If
      End If
    End If
    Dim lTy As TypeInfo
    Dim ind = 0, vol = 0 As Integer
    Return CgEmitLValuePtr(tgt, ByRef lTy, ByRef ind, ByRef vol)
  End If
  If k = NdPtrRead Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim valTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    outTy = valTy
    If CgIsAggregate(valTy) Then
      Dim slot As Integer = CgNextReg()
      Dim al = CgTypeAlign(valTy), sz = CgTypeSize(valTy) As Integer
      CgEmitHoistedAlloca(slot, valTy, al)
      fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", al, slot, al, addrPtr, sz)
      Return slot
    End If
    Dim r As Integer = CgNextReg()
    Dim align As Integer = CgTypeAlign(valTy)
    fprintf(cg_out, "  %%r%d = load ", r)
    CgEmitLlvmType(valTy)
    fprintf(cg_out, ", ptr %%r%d, align %d\n", addrPtr, align)
    Return r
  End If
  If k = NdPtrWrite Then
    Dim addrTy As TypeInfo
    Dim addrReg As Integer = CgEmitExpr(g_nodes(id).left, ByRef addrTy)
    Dim ptrTy As TypeInfo With ( kind = TyPointer, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Dim addrPtr As Integer = CgCoerceScalar(addrReg, addrTy, ptrTy)
    Dim targetTy As TypeInfo = CgResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    Dim vTy As TypeInfo
    Dim vReg As Integer = CgEmitExpr(g_nodes(id).right, ByRef vTy)
    CgEmitStoreTypedEx(addrPtr, targetTy, vReg, vTy, 0)
    outTy = TypeInfo With ( kind = TyNothing, typeIdx = -1, arrLen = 0, namePos = 0, nameLen = 0 )
    Return 0
  End If
  Return CgEmitExpr3(id, ByRef outTy)
End Function
