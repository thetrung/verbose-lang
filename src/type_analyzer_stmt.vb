Public Sub TaCheckStmt(id As Integer)
  Dim k As Integer = g_nodes(id).kind

  If k = NdDescription Then
    Return
  End If
  If k = NdLabel Then
    If ta_deferDepth > 0 Then
      Printf(MSG_TA_DEFER_LABEL)
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdGoTo Then
    If ta_deferDepth > 0 Then
      Printf(MSG_TA_DEFER_GOTO)
      ta_errCount = ta_errCount + 1
      Return
    End If
    Dim li As Integer = TaFindLabel(g_nodes(id).intVal, g_nodes(id).lenVal)
    If li < 0 Then
      Printf(MSG_TA_UNDEF_LABEL)
      PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
    Else
      Dim targetScope As Integer = ta_labels(li).scopeId
      Dim targetDefCnt As Integer = ta_labels(li).deferCnt
      Dim walk As Integer = ta_curScopeId
      Dim isAnc As Boolean = False
      While walk >= 0 Do
        If walk = targetScope Then
          isAnc = True
          Break
        End If
        walk = ta_scopeParent(walk)
      End While
      If isAnc Then
        If ta_scopeDeferCnt(targetScope) <> targetDefCnt Then
          Printf(MSG_TA_DEFER_GOTO_CROSS)
          ta_errCount = ta_errCount + 1
        End If
      Else
        If (ta_curDeferTotal > 0) Or (ta_labels(li).totalDefers > 0) Then
          Printf(MSG_TA_DEFER_GOTO_CROSS)
          ta_errCount = ta_errCount + 1
        End If
      End If
    End If
    Return
  End If
  If k = NdBreak Then
    If ta_loopDepth <= 0 Then
      If ta_deferDepth > 0 Then
        Printf(MSG_TA_DEFER_BREAK)
      Else
        Printf(MSG_TA_BREAK_LOOP)
      End If
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdContinue Then
    If ta_loopDepth <= 0 Then
      If ta_deferDepth > 0 Then
        Printf(MSG_TA_DEFER_CONTINUE)
      Else
        Printf(MSG_TA_CONTINUE_LOOP)
      End If
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdDefer Then
    ta_scopeDeferCnt(ta_curScopeId) = ta_scopeDeferCnt(ta_curScopeId) + 1
    ta_curDeferTotal = ta_curDeferTotal + 1
    Dim savedLocals = ta_localCount, savedLoop = ta_loopDepth, savedScope = ta_curScopeId, savedTot = ta_curDeferTotal As Integer
    ta_loopDepth = 0
    ta_deferDepth = ta_deferDepth + 1
    For di = 0 To g_nodes(id).childCount - 1 Do
      TaCheckStmt(g_kids(g_nodes(id).firstChild + di))
    End For
    ta_deferDepth = ta_deferDepth - 1
    ta_loopDepth = savedLoop
    ta_localCount = savedLocals
    ta_curScopeId = savedScope
    ta_curDeferTotal = savedTot
    Return
  End If
  If k = NdDim Then
    Dim nPos As Integer = g_nodes(id).intVal
    Dim nLen As Integer = g_nodes(id).lenVal
    If TaFindSameScopeLocal(nPos, nLen) >= 0 Then
      Printf("Semantic Type Error: Variable '")
      PrintSlice(nPos, nLen)
      Printf("' is already declared\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim ty As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, g_nodes(id).tyArrLen, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    If g_nodes(id).right >= 0 Then
      Printf(MSG_TA_AT_NON_STATIC)
      ta_errCount = ta_errCount + 1
    End If
    Dim initId As Integer = g_nodes(id).left
    If (ty.arrLen = 0) And (ty.kind = TyPointer) And (initId >= 0) Then
      Dim ik As Integer = g_nodes(initId).kind
      If (ik = NdCall) Or (ik = NdStructInit) Then
        Dim sIdx As Integer = TaFindStruct(g_nodes(initId).intVal, g_nodes(initId).lenVal)
        If sIdx >= 0 Then
          ty = TypeInfo With ( kind = TyStruct, typeIdx = sIdx, arrLen = 0, namePos = g_nodes(initId).intVal, nameLen = g_nodes(initId).lenVal )
        End If
      End If
    End If
    TaValidateType(ty)
    If initId >= 0 Then
      If g_nodes(initId).kind = NdArrayLit Then
        If ty.arrLen > 0 Then
          Dim litCnt As Integer = g_nodes(initId).childCount
          If litCnt > ty.arrLen Then
            Printf("Semantic Type Error: Array initializer for '")
            PrintSlice(nPos, nLen)
            Printf("' has %d elements, exceeding size %d\n", litCnt, ty.arrLen)
            ta_errCount = ta_errCount + 1
          End If
          Dim elemTy As TypeInfo With ( kind = ty.kind, typeIdx = ty.typeIdx, arrLen = 0, namePos = ty.namePos, nameLen = ty.nameLen, innerKind = ty.innerKind )
          For ei = 0 To litCnt - 1 Do
            Dim eNode As Integer = g_kids(g_nodes(initId).firstChild + ei)
            Dim eTy As TypeInfo = TaTypeOfExpr(eNode)
            If Not TaIsAssignable(elemTy, eTy, eNode) Then
              Printf("Semantic Type Error: Array element type mismatch for '")
              PrintSlice(nPos, nLen)
              Printf("'\n")
              ta_errCount = ta_errCount + 1
            End If
          End For
        Else
          Printf("Semantic Type Error: Array literal can only initialize a fixed-size array\n")
          ta_errCount = ta_errCount + 1
        End If
      Else
        Dim actualTy As TypeInfo = TaTypeOfExpr(initId)
        If Not TaIsAssignable(ty, actualTy, initId) Then
          Printf("Semantic Type Error: Variable declaration assignment mismatch for '")
          PrintSlice(nPos, nLen)
          Printf("'\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
    End If
    TaAccountStackLocal(nPos, nLen, ty)
    ta_locals(ta_localCount) = TaLocalSym With ( namePos = nPos, nameLen = nLen, ty = ty, scopeId = ta_curScopeId, isDim = 1 )
    ta_localCount = ta_localCount + 1
    Return
  End If
  If k = NdStaticDim Then
    Dim nPos As Integer = g_nodes(id).intVal
    Dim nLen As Integer = g_nodes(id).lenVal
    If TaFindSameScopeLocal(nPos, nLen) >= 0 Then
      Printf("Semantic Type Error: Variable '")
      PrintSlice(nPos, nLen)
      Printf("' is already declared\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim ty As TypeInfo = TaResolveTypeEx(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, g_nodes(id).tyArrLen, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen)
    TaValidateType(ty)
    If g_nodes(id).right >= 0 Then
      Printf(MSG_TA_AT_NON_STATIC)
      ta_errCount = ta_errCount + 1
    End If
    Dim initId As Integer = g_nodes(id).left
    If initId >= 0 Then
      TaTypeOfExpr(initId)
      If Not TaIsConstExpr(ty, initId) Then
        Printf("Semantic Type Error: Static variable initializer must be a compile-time constant\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    ta_locals(ta_localCount) = TaLocalSym With ( namePos = nPos, nameLen = nLen, ty = ty, scopeId = ta_curScopeId, isDim = 1 )
    ta_localCount = ta_localCount + 1
    Return
  End If
  If k = NdAssign Then
    Dim nPos As Integer = g_nodes(id).intVal
    Dim nLen As Integer = g_nodes(id).lenVal
    Dim targetTy As TypeInfo
    If Not TaLookupVar(nPos, nLen, ByRef targetTy) Then
      Printf("Semantic Type Error: Assignment target variable '")
      PrintSlice(nPos, nLen)
      Printf("' is undefined\n")
      ta_errCount = ta_errCount + 1
      Return
    End If
    Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If Not TaIsAssignable(targetTy, valTy, g_nodes(id).left) Then
      Printf("Semantic Type Error: Type mismatch assignment on variable '")
      PrintSlice(nPos, nLen)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdFieldAssign Then
    Dim baseTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim fPos As Integer = g_nodes(id).intVal
    Dim fLen As Integer = g_nodes(id).lenVal
    Dim targetTy As TypeInfo = TaMakePrim(TyInt)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyStruct) And (baseTy.typeIdx >= 0) Then
      Dim fIdx As Integer = TaFindStructField(baseTy.typeIdx, fPos, fLen, ByRef targetTy)
      If fIdx < 0 Then
        Printf("Semantic Type Error: Structure '")
        PrintSlice(baseTy.namePos, baseTy.nameLen)
        Printf("' has no field named '")
        PrintSlice(fPos, fLen)
        Printf("'\n")
        ta_errCount = ta_errCount + 1
        Return
      End If
    Else
      Printf("Semantic Type Error: Field access requires a structure value before .")
      PrintSlice(fPos, fLen)
      Printf("\n")
      ta_errCount = ta_errCount + 1
      Return
    End If
    Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If Not TaIsAssignable(targetTy, valTy, g_nodes(id).right) Then
      Printf("Semantic Type Error: Type assignment mismatch inside field '")
      PrintSlice(fPos, fLen)
      Printf("'\n")
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdIndexAssign Then
    Dim baseTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim elemTy As TypeInfo = TaCheckIndex(baseTy, g_nodes(id).right)
    Dim valTy As TypeInfo = TaTypeOfExpr(g_nodes(id).third)
    ' Raw pointer store (p(i) = lit where p is a Pointer): a byte of memory
    ' has no signed interpretation — every value whose bit pattern is a byte
    ' (-128..255, i.e. i8 ∪ u8) is a valid store, and 128..255 is exactly
    ' what raw-byte code (UTF-8 sequences, binary buffers) writes. Only
    ' genuinely out-of-byte literals are errors. Typed arrays keep the
    ' strict per-kind range check (Byte = -128..127 etc.).
    If (baseTy.arrLen = 0) And (baseTy.kind = TyPointer) Then
      Dim vNode As Integer = g_nodes(id).third
      If (vNode >= 0) And (g_nodes(vNode).kind = NdIntLit) Then
        Dim lv As Long = g_nodes(vNode).longVal
        If (lv >= -128) And (lv <= 255) Then
          Return
        End If
        Printf("Semantic Type Error: integer literal ")
        Printf("%lld", lv)
        Printf(" does not fit in a byte store (valid range -128..255)\n")
        ta_errCount = ta_errCount + 1
        Return
      End If
    End If
    If Not TaIsAssignable(elemTy, valTy, g_nodes(id).third) Then
      Printf("Semantic Type Error: Type assignment mismatch in array index assignment\n")
      ta_errCount = ta_errCount + 1
    End If
    Return
  End If
  If k = NdExprStmt Then
    TaTypeOfExpr(g_nodes(id).left)
    Return
  End If
  If k = NdReturn Then
    If ta_deferDepth > 0 Then
      Printf(MSG_TA_DEFER_RETURN)
      ta_errCount = ta_errCount + 1
      Return
    End If
    Dim exprId As Integer = g_nodes(id).left
    If exprId < 0 Then
      If ta_curRetTy.kind <> TyNothing Then
        Printf("Semantic Type Error: Function must return a value of type ")
        TaPrintType(ta_curRetTy)
        Printf("\n")
        ta_errCount = ta_errCount + 1
      End If
    Else
      Dim actualTy As TypeInfo = TaTypeOfExpr(exprId)
      If ta_curRetTy.kind = TyNothing Then
        Printf("Semantic Type Error: Sub cannot return a value\n")
        ta_errCount = ta_errCount + 1
      Else
        If Not TaIsAssignable(ta_curRetTy, actualTy, exprId) Then
          Printf("Semantic Type Error: Return type mismatch: expected ")
          TaPrintType(ta_curRetTy)
          Printf(", got ")
          TaPrintType(actualTy)
          Printf("\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
    End If
    Return
  End If
  If k = NdAssert Then
    Dim condTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If Not ((condTy.arrLen = 0) And (condTy.kind = TyBoolean)) Then
      ' v0.18.0: bare integers are not truth values (the Assert 0 reads-as-false
      ' inverted-logic trap) — require an explicit Boolean comparison instead.
      If TaIsIntType(condTy) Then
        Printf("Semantic Type Error: Assert condition must be Boolean — bare integers are not truth values; write an explicit comparison such as `x <> 0` or `x = 0`, got ")
      Else
        Printf("Semantic Type Error: Assert condition must be Boolean, got ")
      End If
      TaPrintType(condTy)
      Printf("\n")
      ta_errCount = ta_errCount + 1
    End If
    If g_nodes(id).right >= 0 Then
      Dim msgTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
      If Not ((msgTy.arrLen = 0) And (msgTy.kind = TyPointer)) Then
        Printf("Semantic Type Error: Assert message must be a string Pointer, got ")
        TaPrintType(msgTy)
        Printf("\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    Return
  End If
  If k = NdIf Then
    Dim condTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If Not (((condTy.arrLen = 0) And (condTy.kind = TyBoolean)) Or TaIsIntType(condTy)) Then
      Printf("Semantic Type Error: If condition must be Boolean, got ")
      TaPrintType(condTy)
      Printf("\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim savedLocals As Integer = ta_localCount
    Dim savedTot1 As Integer = ta_curDeferTotal
    Dim prevScope1 As Integer = TaPushScope()
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      TaCheckStmt(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    ta_curScopeId = prevScope1
    ta_curDeferTotal = savedTot1
    TaCompactLocals(savedLocals)
    Dim savedTot2 As Integer = ta_curDeferTotal
    Dim prevScope2 As Integer = TaPushScope()
    i = 0
    While i < g_nodes(id).extraCount Do
      TaCheckStmt(g_kids(g_nodes(id).extraStart + i))
      i = i + 1
    End While
    ta_curScopeId = prevScope2
    ta_curDeferTotal = savedTot2
    TaCompactLocals(savedLocals)
    Return
  End If
  If k = NdWhile Then
    Dim condTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If Not (((condTy.arrLen = 0) And (condTy.kind = TyBoolean)) Or TaIsIntType(condTy)) Then
      Printf("Semantic Type Error: While condition must be Boolean, got ")
      TaPrintType(condTy)
      Printf("\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim savedLocals As Integer = ta_localCount
    Dim savedTot As Integer = ta_curDeferTotal
    Dim prevScope As Integer = TaPushScope()
    ta_loopDepth = ta_loopDepth + 1
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      TaCheckStmt(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    ta_loopDepth = ta_loopDepth - 1
    ta_curScopeId = prevScope
    ta_curDeferTotal = savedTot
    TaCompactLocals(savedLocals)
    Return
  End If
  If k = NdFor Then
    Dim stTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    Dim enTy As TypeInfo = TaTypeOfExpr(g_nodes(id).right)
    If (Not TaIsIntType(stTy)) Or (Not TaIsIntType(enTy)) Then
      Printf("Semantic Type Error: For loop bounds must be integer types\n")
      ta_errCount = ta_errCount + 1
    End If
    Dim savedLocals As Integer = ta_localCount
    Dim savedTot As Integer = ta_curDeferTotal
    Dim prevScope As Integer = TaPushScope()
    ta_locals(ta_localCount) = TaLocalSym With ( namePos = g_nodes(id).intVal, nameLen = g_nodes(id).lenVal, ty = TaMakePrim(TyInt), scopeId = ta_curScopeId )
    ta_localCount = ta_localCount + 1
    ta_loopDepth = ta_loopDepth + 1
    For i = 0 To g_nodes(id).childCount - 1 Do
      TaCheckStmt(g_kids(g_nodes(id).firstChild + i))
    End For
    ta_loopDepth = ta_loopDepth - 1
    ta_curScopeId = prevScope
    ta_curDeferTotal = savedTot
    TaCompactLocals(savedLocals)
    Return
  End If
  If k = NdWith Then
    Dim tgt As Integer = g_nodes(id).left
    Dim tgtTy As TypeInfo = TaTypeOfExpr(tgt)
    If Not TaIsLValue(tgt) Then
      Printf("Semantic Type Error: With target must be a variable, struct field, or array element\n")
      ta_errCount = ta_errCount + 1
    Else
      If (tgtTy.arrLen <> 0) Or (tgtTy.kind <> TyStruct) Then
        Printf("Semantic Type Error: With target must be a Structure, got ")
        TaPrintType(tgtTy)
        Printf("\n")
        ta_errCount = ta_errCount + 1
      End If
    End If
    If ta_withDepth < 16 Then
      ta_withTys(ta_withDepth) = tgtTy
      ta_withDepth = ta_withDepth + 1
      Dim savedLocals As Integer = ta_localCount
      Dim savedTot As Integer = ta_curDeferTotal
      Dim prevScope As Integer = TaPushScope()
      For wi = 0 To g_nodes(id).childCount - 1 Do
        TaCheckStmt(g_kids(g_nodes(id).firstChild + wi))
      End For
      ta_curScopeId = prevScope
      ta_curDeferTotal = savedTot
      TaCompactLocals(savedLocals)
      ta_withDepth = ta_withDepth - 1
    End If
    Return
  End If
  TaCheckStmt2(id)
End Sub
Public Sub TaCheckStmt2(id As Integer)
  Dim k As Integer = g_nodes(id).kind
  If k = NdMatch Then
    Dim targetTy As TypeInfo = TaTypeOfExpr(g_nodes(id).left)
    If (g_nodes(id).op = 0) And (targetTy.arrLen = 0) And (targetTy.kind = TyUnion) And (targetTy.typeIdx >= 0) Then
      Dim uIdx As Integer = targetTy.typeIdx
      Dim vCount As Integer = ta_unions(uIdx).varCount
      Dim covered(128) As Integer
      For ci = 0 To 127 Do
        covered(ci) = 0
      End For
      Dim hasWild As Boolean = False

      For bi = 0 To g_nodes(id).childCount - 1 Do
        Dim arm As Integer = g_kids(g_nodes(id).firstChild + bi)
        Dim hasGuard As Boolean = (g_nodes(arm).left >= 0)
        Dim savedLocals As Integer = ta_localCount

        If g_nodes(arm).op = 1 Then
          If Not hasGuard Then
            hasWild = True
          End If
        Else
          Dim pCount As Integer = g_nodes(arm).extraCount
          For vi = 0 To pCount - 1 Do
            Dim pe As Integer = g_kids(g_nodes(arm).extraStart + vi)
            Dim pk As Integer = g_nodes(pe).kind
            Dim qPos = 0, qLen = 0, vPos = 0, vLen = 0 As Integer
            Dim bindNodes(32) As Integer
            Dim bindCnt As Integer = 0
            Dim patOk As Boolean = True

            If pk = NdVar Then
              vPos = g_nodes(pe).intVal
              vLen = g_nodes(pe).lenVal
            Else
              If pk = NdCall Then
                vPos = g_nodes(pe).intVal
                vLen = g_nodes(pe).lenVal
                Dim ac As Integer = g_nodes(pe).childCount
                For ai = 0 To ac - 1 Do
                  Dim aNode As Integer = g_kids(g_nodes(pe).firstChild + ai)
                  If g_nodes(aNode).op = 1 Then
                    Printf("Semantic Type Error: Match variant pattern binding cannot use ByRef\n")
                    ta_errCount = ta_errCount + 1
                  End If
                  If bindCnt < 32 Then
                    bindNodes(bindCnt) = g_nodes(aNode).left
                    bindCnt = bindCnt + 1
                  End If
                End For
              Else
                If pk = NdFieldAccess Then
                  Dim bNode As Integer = g_nodes(pe).left
                  If (bNode >= 0) And (g_nodes(bNode).kind = NdVar) Then
                    qPos = g_nodes(bNode).intVal
                    qLen = g_nodes(bNode).lenVal
                    vPos = g_nodes(pe).intVal
                    vLen = g_nodes(pe).lenVal
                  Else
                    patOk = False
                  End If
                Else
                  If pk = NdIndexAccess Then
                    Dim faNode As Integer = g_nodes(pe).left
                    If (faNode >= 0) And (g_nodes(faNode).kind = NdFieldAccess) Then
                      Dim bNode As Integer = g_nodes(faNode).left
                      If (bNode >= 0) And (g_nodes(bNode).kind = NdVar) Then
                        qPos = g_nodes(bNode).intVal
                        qLen = g_nodes(bNode).lenVal
                        vPos = g_nodes(faNode).intVal
                        vLen = g_nodes(faNode).lenVal
                        bindNodes(0) = g_nodes(pe).right
                        bindCnt = 1
                      Else
                        patOk = False
                      End If
                    Else
                      patOk = False
                    End If
                  Else
                    If pk = NdUnionInit Then
                      Dim bNode As Integer = g_nodes(pe).left
                      If (bNode >= 0) And (g_nodes(bNode).kind = NdVar) Then
                        qPos = g_nodes(bNode).intVal
                        qLen = g_nodes(bNode).lenVal
                        vPos = g_nodes(pe).intVal
                        vLen = g_nodes(pe).lenVal
                        Dim ac As Integer = g_nodes(pe).childCount
                        For ai = 0 To ac - 1 Do
                          If bindCnt < 32 Then
                            bindNodes(bindCnt) = g_kids(g_nodes(pe).firstChild + ai)
                            bindCnt = bindCnt + 1
                          End If
                        End For
                      Else
                        patOk = False
                      End If
                    Else
                      patOk = False
                    End If
                  End If
                End If
              End If
            End If

            If Not patOk Then
              Printf("Semantic Type Error: Invalid Union Case pattern in Match\n")
              ta_errCount = ta_errCount + 1
            Else
              If (qLen > 0) And (Not SlicesEqual(qPos, qLen, ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)) Then
                Printf("Semantic Type Error: Match Case union '")
                PrintSlice(qPos, qLen)
                Printf("' does not match scrutinee union '")
                PrintSlice(ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)
                Printf("'\n")
                ta_errCount = ta_errCount + 1
              End If
              Dim vIdx As Integer = TaFindUnionVariant(uIdx, vPos, vLen)
              If vIdx < 0 Then
                Printf("Semantic Type Error: Union '")
                PrintSlice(ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)
                Printf("' has no variant named '")
                PrintSlice(vPos, vLen)
                Printf("'\n")
                ta_errCount = ta_errCount + 1
              Else
                Dim vInfo As TaUnionVar = ta_unionVars(ta_unions(uIdx).varStart + vIdx)
                If bindCnt <> vInfo.fieldCount Then
                  Printf("Semantic Type Error: Variant '")
                  PrintSlice(vPos, vLen)
                  Printf("' expects %d payload binding(s), got %d (use '_' to ignore)\n", vInfo.fieldCount, bindCnt)
                  ta_errCount = ta_errCount + 1
                End If
                Dim lim As Integer = bindCnt
                If vInfo.fieldCount < lim Then
                  lim = vInfo.fieldCount
                End If
                For pbi = 0 To lim - 1 Do
                  Dim bn As Integer = bindNodes(pbi)
                  If (bn < 0) Or (g_nodes(bn).kind <> NdVar) Then
                    Printf("Semantic Type Error: Match variant payload binding must be an identifier or '_'\n")
                    ta_errCount = ta_errCount + 1
                  Else
                    Dim bp = g_nodes(bn).intVal, bl = g_nodes(bn).lenVal As Integer
                    Dim isIgnore As Boolean = (bl = 1) And (g_srcPool(bp) = 95)
                    If Not isIgnore Then
                      If pCount > 1 Then
                        Printf(MSG_TA_UNION_PAT_MULTI_BIND)
                        ta_errCount = ta_errCount + 1
                      Else
                        For prevB = 0 To pbi - 1 Do
                          Dim pbn As Integer = bindNodes(prevB)
                          If (pbn >= 0) And (g_nodes(pbn).kind = NdVar) Then
                            If SlicesEqual(g_nodes(pbn).intVal, g_nodes(pbn).lenVal, bp, bl) Then
                              Printf("Semantic Type Error: Duplicate binding name '")
                              PrintSlice(bp, bl)
                              Printf("' in Match Case pattern\n")
                              ta_errCount = ta_errCount + 1
                            End If
                          End If
                        End For
                        Dim fTy As TypeInfo = ta_fields(vInfo.fieldStart + pbi).ty
                        TaAccountStackLocal(bp, bl, fTy)
                        ta_locals(ta_localCount) = TaLocalSym With ( namePos = bp, nameLen = bl, ty = fTy )
                        ta_localCount = ta_localCount + 1
                      End If
                    End If
                  End If
                End For
                If (Not hasGuard) And (vIdx < 128) Then
                  covered(vIdx) = 1
                End If
              End If
            End If
          End For
        End If

        If hasGuard Then
          Dim gTy As TypeInfo = TaTypeOfExpr(g_nodes(arm).left)
          If Not (((gTy.arrLen = 0) And (gTy.kind = TyBoolean)) Or TaIsIntType(gTy)) Then
            Printf(MSG_TA_MATCH_GUARD)
            ta_errCount = ta_errCount + 1
          End If
        End If
        Dim savedTot As Integer = ta_curDeferTotal
        Dim prevScope As Integer = TaPushScope()
        For si = 0 To g_nodes(arm).childCount - 1 Do
          TaCheckStmt(g_kids(g_nodes(arm).firstChild + si))
        End For
        ta_curScopeId = prevScope
        ta_curDeferTotal = savedTot
        TaCompactLocals(savedLocals)
      End For

      If Not hasWild Then
        Dim missCnt As Integer = 0
        For vi = 0 To vCount - 1 Do
          If (vi < 128) And (covered(vi) = 0) Then
            If missCnt = 0 Then
              Printf("Semantic Type Error: Non-exhaustive Match on Union '")
              PrintSlice(ta_unions(uIdx).namePos, ta_unions(uIdx).nameLen)
              Printf("'; missing variant(s): ")
            Else
              Printf(", ")
            End If
            Dim mv As TaUnionVar = ta_unionVars(ta_unions(uIdx).varStart + vi)
            PrintSlice(mv.namePos, mv.nameLen)
            missCnt = missCnt + 1
          End If
        End For
        If missCnt > 0 Then
          Printf("\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
      Return
    End If

    For bi = 0 To g_nodes(id).childCount - 1 Do
      Dim arm As Integer = g_kids(g_nodes(id).firstChild + bi)
      If g_nodes(arm).op = 0 Then
        For vi = 0 To g_nodes(arm).extraCount - 1 Do
          Dim pe As Integer = g_kids(g_nodes(arm).extraStart + vi)
          Dim pTy As TypeInfo = TaTypeOfExpr(pe)
          Dim okPat As Boolean = TaIsAssignable(targetTy, pTy, pe) Or (TaIsStrLike(targetTy) And TaIsStrLike(pTy))
          If Not okPat Then
            Printf(MSG_TA_MATCH_TYPE)
            ta_errCount = ta_errCount + 1
          End If
        End For
      End If
      If g_nodes(arm).left >= 0 Then
        Dim gTy As TypeInfo = TaTypeOfExpr(g_nodes(arm).left)
        If Not (((gTy.arrLen = 0) And (gTy.kind = TyBoolean)) Or TaIsIntType(gTy)) Then
          Printf(MSG_TA_MATCH_GUARD)
          ta_errCount = ta_errCount + 1
        End If
      End If
      Dim savedLocals As Integer = ta_localCount
      Dim savedTot As Integer = ta_curDeferTotal
      Dim prevScope As Integer = TaPushScope()
      For si = 0 To g_nodes(arm).childCount - 1 Do
        TaCheckStmt(g_kids(g_nodes(arm).firstChild + si))
      End For
      ta_curScopeId = prevScope
      ta_curDeferTotal = savedTot
      TaCompactLocals(savedLocals)
    End For
    Return
  End If
End Sub
