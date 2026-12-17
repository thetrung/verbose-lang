Public Function AnalyzeProgram(ByRef arena As Arena, progRoot As Integer) As Integer
  ta_enums = ArenaAlloc(ByRef arena, TaEnumInfo, 128)
  ta_enumMems = ArenaAlloc(ByRef arena, TaEnumMem, 1024)
  ta_structs = ArenaAlloc(ByRef arena, TaStructInfo, 512)
  ta_fields = ArenaAlloc(ByRef arena, TaFieldInfo, 4096)
  ta_unions = ArenaAlloc(ByRef arena, TaUnionInfo, 512)
  ta_unionVars = ArenaAlloc(ByRef arena, TaUnionVar, 4096)
  ta_globals = ArenaAlloc(ByRef arena, TaGlobalInfo, 1024)
  ta_funcs = ArenaAlloc(ByRef arena, TaFuncInfo, 2048)
  ta_ops = ArenaAlloc(ByRef arena, TaOpInfo, 512)
  ta_params = ArenaAlloc(ByRef arena, TaParamInfo, 8192)
  ta_fpSigs = ArenaAlloc(ByRef arena, TaFpSig, 1024)
  ta_fpParams = ArenaAlloc(ByRef arena, TaParamInfo, 4096)
  ta_locals = ArenaAlloc(ByRef arena, TaLocalSym, 512)
  ta_scopeParent = ArenaAlloc(ByRef arena, Integer, 4096)
  ta_scopeDeferCnt = ArenaAlloc(ByRef arena, Integer, 4096)

  ta_enumCount = 0
  ta_enumMemCount = 0
  ta_structCount = 0
  ta_fieldCount = 0
  ta_unionCount = 0
  ta_unionVarCount = 0
  ta_globalCount = 0
  ta_funcCount = 0
  ta_opCount = 0
  ta_paramCount = 0
  ta_fpSigCount = 0
  ta_fpParamCount = 0
  ta_localCount = 0
  ta_withDepth = 0
  ta_loopDepth = 0
  ta_errCount = 0

  Dim defStart As Integer = g_nodes(progRoot).firstChild
  Dim defCount As Integer = g_nodes(progRoot).childCount

  ' Pass 1a: Register Enums and Struct headers
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    If dk = NdEnumDef Then
      Dim ms As Integer = ta_enumMemCount
      Dim mc As Integer = g_nodes(d).childCount
      Dim j As Integer = 0
      While j < mc Do
        Dim m As Integer = g_kids(g_nodes(d).firstChild + j)
        ta_enumMems(ta_enumMemCount) = TaEnumMem With ( namePos = g_nodes(m).intVal, nameLen = g_nodes(m).lenVal )
        ta_enumMemCount = ta_enumMemCount + 1
        j = j + 1
      End While
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      ta_enums(ta_enumCount) = TaEnumInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        memStart = ms,
        memCount = mc,
        isPrivate = isPriv,
        modId = g_nodes(d).modId
      )
      ta_enumCount = ta_enumCount + 1
    End If
    If dk = NdStructDef Then
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      ta_structs(ta_structCount) = TaStructInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        fieldStart = 0,
        fieldCount = 0,
        isPrivate = isPriv,
        modId = g_nodes(d).modId
      )
      ta_structCount = ta_structCount + 1
    End If
    If dk = NdUnionDef Then
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      If g_nodes(d).childCount <= 0 Then
        Printf(MSG_TA_UNION_EMPTY)
        ta_errCount = ta_errCount + 1
      End If
      ta_unions(ta_unionCount) = TaUnionInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        varStart = 0,
        varCount = 0,
        isPrivate = isPriv,
        modId = g_nodes(d).modId
      )
      ta_unionCount = ta_unionCount + 1
    End If
  End For

  ' Pass 1b: Resolve Struct fields and Union variant fields
  Dim si As Integer = 0
  Dim ui As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).kind = NdStructDef Then
      ta_curModId = g_nodes(d).modId
      ta_altModId = g_nodes(d).third
      Dim fs As Integer = ta_fieldCount
      Dim fc As Integer = g_nodes(d).childCount
      Dim j As Integer = 0
      While j < fc Do
        Dim f As Integer = g_kids(g_nodes(d).firstChild + j)
        Dim fty As TypeInfo = TaResolveTypeEx(g_nodes(f).tyKind, g_nodes(f).tyInnerKind, g_nodes(f).tyArrLen, g_nodes(f).tyNamePos, g_nodes(f).tyNameLen)
        TaValidateType(fty)
        ta_fields(ta_fieldCount) = TaFieldInfo With (
          namePos = g_nodes(f).intVal,
          nameLen = g_nodes(f).lenVal,
          ty = fty
        )
        ta_fieldCount = ta_fieldCount + 1
        j = j + 1
      End While
      ta_structs(si).fieldStart = fs
      ta_structs(si).fieldCount = fc
      si = si + 1
    End If
    If g_nodes(d).kind = NdUnionDef Then
      ta_curModId = g_nodes(d).modId
      ta_altModId = g_nodes(d).third
      Dim vs As Integer = ta_unionVarCount
      Dim vc As Integer = g_nodes(d).childCount
      For vi = 0 To vc - 1 Do
        Dim vn As Integer = g_kids(g_nodes(d).firstChild + vi)
        For prevV = 0 To vi - 1 Do
          Dim pvn As Integer = g_kids(g_nodes(d).firstChild + prevV)
          If SlicesEqual(g_nodes(pvn).intVal, g_nodes(pvn).lenVal, g_nodes(vn).intVal, g_nodes(vn).lenVal) Then
            Printf(MSG_TA_UNION_DUP_VAR)
            ta_errCount = ta_errCount + 1
          End If
        End For
        Dim fs As Integer = ta_fieldCount
        Dim fc As Integer = g_nodes(vn).childCount
        For fi2 = 0 To fc - 1 Do
          Dim f As Integer = g_kids(g_nodes(vn).firstChild + fi2)
          If g_nodes(f).op = 1 Then
            Printf(MSG_TA_UNION_BYREF)
            ta_errCount = ta_errCount + 1
          End If
          Dim fty As TypeInfo = TaResolveTypeEx(g_nodes(f).tyKind, g_nodes(f).tyInnerKind, g_nodes(f).tyArrLen, g_nodes(f).tyNamePos, g_nodes(f).tyNameLen)
          TaValidateType(fty)
          ta_fields(ta_fieldCount) = TaFieldInfo With (
            namePos = g_nodes(f).intVal,
            nameLen = g_nodes(f).lenVal,
            ty = fty
          )
          ta_fieldCount = ta_fieldCount + 1
        End For
        ta_unionVars(ta_unionVarCount) = TaUnionVar With (
          namePos = g_nodes(vn).intVal,
          nameLen = g_nodes(vn).lenVal,
          fieldStart = fs,
          fieldCount = fc
        )
        ta_unionVarCount = ta_unionVarCount + 1
      End For
      ta_unions(ui).varStart = vs
      ta_unions(ui).varCount = vc
      ui = ui + 1
    End If
  End For
  ta_altModId = -1

  ' Pass 1c: Register Globals, Functions, and ExternDecls
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    ta_curModId = g_nodes(d).modId
    ta_altModId = g_nodes(d).third
    If dk = NdGlobalVar Then
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      Dim gty As TypeInfo = TaResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, g_nodes(d).tyArrLen, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen)
      ta_globals(ta_globalCount) = TaGlobalInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        isPrivate = isPriv,
        modId = g_nodes(d).modId,
        ty = gty,
        initNode = g_nodes(d).left
      )
      ta_globalCount = ta_globalCount + 1
    End If
    If (dk = NdFuncDef) Or (dk = NdExternDecl) Then
      Dim ps As Integer = ta_paramCount
      Dim pc As Integer = g_nodes(d).extraCount
      Dim j As Integer = 0
      While j < pc Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        Dim pty As TypeInfo = TaResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
        ta_params(ta_paramCount) = TaParamInfo With ( isByRef = g_nodes(pn).op, ty = pty )
        ta_paramCount = ta_paramCount + 1
        j = j + 1
      End While
      Dim isExt = 0, isVar = 0, isPriv = 0, isAsy = 0 As Integer
      If dk = NdExternDecl Then
        isExt = 1
        isVar = g_nodes(d).op
      Else
        If g_nodes(d).op = 2 Then
          isPriv = 1
        End If
        If g_nodes(d).flags = 1 Then
          isAsy = 1
        End If
      End If
      Dim bRetTy As TypeInfo = TaResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen)
      Dim cRetTy As TypeInfo = bRetTy
      If isAsy = 1 Then
        If SliceEqualsStr(g_nodes(d).intVal, g_nodes(d).lenVal, "main", 4) Then
          Printf(MSG_TA_ASYNC_MAIN)
          ta_errCount = ta_errCount + 1
        End If
        cRetTy = TypeInfo With (
          kind = TyTask,
          typeIdx = bRetTy.typeIdx,
          arrLen = 0,
          namePos = bRetTy.namePos,
          nameLen = bRetTy.nameLen,
          innerKind = bRetTy.kind
        )
      End If
      ' v0.18.3+: reject conflicting duplicate Declare prototypes bound to the
      ' same C symbol (name or Alias). First-wins used to hide signature
      ' mismatches — include order alone decided whether a program compiled
      ' (e.g. a 2-param open() declare shadowed by std/io.vb's variadic one).
      ' Identical duplicates stay legal: modules may restate the same prototype.
      If isExt = 1 Then
        Dim mySymPos As Integer, mySymLen As Integer
        If g_nodes(d).aliasLen > 0 Then
          mySymPos = g_nodes(d).aliasPos
          mySymLen = g_nodes(d).aliasLen
        Else
          mySymPos = g_nodes(d).intVal
          mySymLen = g_nodes(d).lenVal
        End If
        Dim ei As Integer = 0
        While ei < ta_funcCount Do
          If ta_funcs(ei).isExtern = 1 Then
            Dim oSymPos As Integer, oSymLen As Integer
            If ta_funcs(ei).aliasLen > 0 Then
              oSymPos = ta_funcs(ei).aliasPos
              oSymLen = ta_funcs(ei).aliasLen
            Else
              oSymPos = ta_funcs(ei).namePos
              oSymLen = ta_funcs(ei).nameLen
            End If
            If SlicesEqual(oSymPos, oSymLen, mySymPos, mySymLen) Then
              Dim conflict As Boolean = (ta_funcs(ei).retTy.kind <> cRetTy.kind) Or (ta_funcs(ei).paramCount <> pc) Or (ta_funcs(ei).isVariadic <> isVar)
              Dim pi As Integer = 0
              While (Not conflict) And (pi < pc) Do
                If ta_params(ta_funcs(ei).paramStart + pi).ty.kind <> ta_params(ps + pi).ty.kind Then
                  conflict = True
                End If
                pi = pi + 1
              End While
              If conflict Then
                Printf("Semantic Type Error: conflicting Declare prototypes for C symbol '")
                PrintSlice(mySymPos, mySymLen)
                Printf("' — return type / parameter list / variadic mismatch; an earlier declaration wins, so align or remove this one\n")
                ta_errCount = ta_errCount + 1
              End If
            End If
          End If
          ei = ei + 1
        End While
      End If
      ta_funcs(ta_funcCount) = TaFuncInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        isExtern = isExt,
        isVariadic = isVar,
        isPrivate = isPriv,
        isAsync = isAsy,
        modId = g_nodes(d).modId,
        retTy = cRetTy,
        bodyRetTy = bRetTy,
        paramStart = ps,
        paramCount = pc,
        aliasPos = g_nodes(d).aliasPos,
        aliasLen = g_nodes(d).aliasLen
      )
      ta_funcCount = ta_funcCount + 1
    End If
    If dk = NdOpDef Then
      Dim ops As Integer = ta_paramCount
      Dim opc As Integer = g_nodes(d).extraCount
      Dim opTok As Integer = g_nodes(d).intVal
      Dim hasStructParam As Boolean = False
      For j = 0 To opc - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        If g_nodes(pn).op = 1 Then
          Printf(MSG_TA_OP_BYREF)
          ta_errCount = ta_errCount + 1
        End If
        Dim pty As TypeInfo = TaResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
        If (pty.arrLen = 0) And ((pty.kind = TyStruct) Or (pty.kind = TyUnion)) Then
          hasStructParam = True
        End If
        ta_params(ta_paramCount) = TaParamInfo With ( isByRef = g_nodes(pn).op, ty = pty )
        ta_paramCount = ta_paramCount + 1
      End For
      Dim arityOk As Boolean = False
      If (opTok = TkNot) And (opc = 1) Then
        arityOk = True
      Else
        If (opTok = TkMinus) And ((opc = 1) Or (opc = 2)) Then
          arityOk = True
        Else
          If (opTok <> TkNot) And (opc = 2) Then
            arityOk = True
          End If
        End If
      End If
      If Not arityOk Then
        Printf(MSG_TA_OP_ARITY)
        ta_errCount = ta_errCount + 1
      End If
      If Not hasStructParam Then
        Printf(MSG_TA_OP_STRUCT)
        ta_errCount = ta_errCount + 1
      End If
      Dim opRetTy As TypeInfo = TaResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen)
      If opRetTy.kind = TyNothing Then
        Printf(MSG_TA_OP_RET)
        ta_errCount = ta_errCount + 1
      End If
      Dim opPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        opPriv = 1
      End If
      If TaHasDupOp(opTok, opPriv, g_nodes(d).modId, ops, opc) Then
        Printf(MSG_TA_OP_DUP)
        ta_errCount = ta_errCount + 1
      End If
      ta_ops(ta_opCount) = TaOpInfo With (
        opTok = opTok,
        isPrivate = opPriv,
        modId = g_nodes(d).modId,
        paramStart = ops,
        paramCount = opc,
        retTy = opRetTy
      )
      ta_opCount = ta_opCount + 1
    End If
  End For

  ' Pass 2: Validate Global initializers, ExternDecl types, and Function bodies
  Dim gi As Integer = 0
  Dim fi As Integer = 0
  Dim oi2 As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    ta_curModId = g_nodes(d).modId
    ta_altModId = g_nodes(d).third
    If dk = NdGlobalVar Then
      Dim gty As TypeInfo = ta_globals(gi).ty
      TaValidateType(gty)
      Dim initId As Integer = ta_globals(gi).initNode
      Dim atNode As Integer = g_nodes(d).right
      If atNode >= 0 Then
        If initId >= 0 Then
          Printf(MSG_TA_AT_WITH_INIT)
          ta_errCount = ta_errCount + 1
        End If
        If g_nodes(atNode).kind <> NdIntLit Then
          Printf(MSG_TA_AT_CONST_ADDR)
          ta_errCount = ta_errCount + 1
        End If
      End If
      If initId >= 0 Then
        If (gty.arrLen > 0) And (g_nodes(initId).kind = NdArrayLit) Then
          If g_nodes(initId).childCount > gty.arrLen Then
            Printf("Semantic Type Error: Static array initializer has %d elements, exceeding size %d\n", g_nodes(initId).childCount, gty.arrLen)
            ta_errCount = ta_errCount + 1
          Else
            Dim elemTy As TypeInfo With ( kind = gty.kind, typeIdx = gty.typeIdx, arrLen = 0, namePos = gty.namePos, nameLen = gty.nameLen, innerKind = gty.innerKind )
            For ei = 0 To g_nodes(initId).childCount - 1 Do
              Dim el As Integer = g_kids(g_nodes(initId).firstChild + ei)
              Dim elTy As TypeInfo = TaTypeOfExpr(el)
              If Not TaIsAssignable(elemTy, elTy, el) Then
                Printf("Semantic Type Error: Static array element type mismatch\n")
                ta_errCount = ta_errCount + 1
              End If
            End For
          End If
        Else
          Dim actualTy As TypeInfo = TaTypeOfExpr(initId)
          If Not TaIsAssignable(gty, actualTy, initId) Then
            Printf("Semantic Type Error: Static global initializer type mismatch\n")
            ta_errCount = ta_errCount + 1
          End If
        End If
        If Not TaIsConstExpr(gty, initId) Then
          Printf("Semantic Type Error: Static variable initializer must be a compile-time constant\n")
          ta_errCount = ta_errCount + 1
        End If
      End If
      gi = gi + 1
    End If
    If dk = NdExternDecl Then
      TaValidateType(ta_funcs(fi).retTy)
      Dim j As Integer = 0
      While j < ta_funcs(fi).paramCount Do
        TaValidateType(ta_params(ta_funcs(fi).paramStart + j).ty)
        j = j + 1
      End While
      fi = fi + 1
    End If
    If dk = NdFuncDef Then
      ta_curRetTy = ta_funcs(fi).bodyRetTy
      TaValidateType(ta_curRetTy)
      ta_localCount = 0
      ta_labelCount = 0
      ta_loopDepth = 0
      ta_deferDepth = 0
      ta_curFrameBytes = 0
      ta_curFrameReported = 0
      Dim j As Integer = 0
      While j < g_nodes(d).extraCount Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        Dim pInfo As TaParamInfo = ta_params(ta_funcs(fi).paramStart + j)
        Dim pty As TypeInfo = pInfo.ty
        TaValidateType(pty)
        If (pInfo.isByRef = 0) And (pty.arrLen >= 0) Then
          TaAccountStackLocal(g_nodes(pn).intVal, g_nodes(pn).lenVal, pty)
        End If
        ta_locals(ta_localCount) = TaLocalSym With ( namePos = g_nodes(pn).intVal, nameLen = g_nodes(pn).lenVal, ty = pty )
        ta_localCount = ta_localCount + 1
        j = j + 1
      End While
      TaResetScopes()
      TaCollectLabels(g_nodes(d).firstChild, g_nodes(d).childCount)
      TaResetScopes()
      j = 0
      While j < g_nodes(d).childCount Do
        TaCheckStmt(g_kids(g_nodes(d).firstChild + j))
        j = j + 1
      End While
      TaCheckFrameBudget("Function", ta_funcs(fi).namePos, ta_funcs(fi).nameLen)
      fi = fi + 1
    End If
    If dk = NdOpDef Then
      ta_curRetTy = ta_ops(oi2).retTy
      TaValidateType(ta_curRetTy)
      ta_localCount = 0
      ta_labelCount = 0
      ta_loopDepth = 0
      ta_deferDepth = 0
      ta_curFrameBytes = 0
      ta_curFrameReported = 0
      For j = 0 To g_nodes(d).extraCount - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        Dim pInfo As TaParamInfo = ta_params(ta_ops(oi2).paramStart + j)
        Dim pty As TypeInfo = pInfo.ty
        TaValidateType(pty)
        If (pInfo.isByRef = 0) And (pty.arrLen >= 0) Then
          TaAccountStackLocal(g_nodes(pn).intVal, g_nodes(pn).lenVal, pty)
        End If
        ta_locals(ta_localCount) = TaLocalSym With ( namePos = g_nodes(pn).intVal, nameLen = g_nodes(pn).lenVal, ty = pty )
        ta_localCount = ta_localCount + 1
      End For
      TaResetScopes()
      TaCollectLabels(g_nodes(d).firstChild, g_nodes(d).childCount)
      TaResetScopes()
      For j = 0 To g_nodes(d).childCount - 1 Do
        TaCheckStmt(g_kids(g_nodes(d).firstChild + j))
      End For
      TaCheckFrameBudget("Operator", 0, 0)
      oi2 = oi2 + 1
    End If
    If dk = NdTestDef Then
      ta_curRetTy = TaMakePrim(TyNothing)
      ta_localCount = 0
      ta_labelCount = 0
      ta_loopDepth = 0
      ta_deferDepth = 0
      ta_curFrameBytes = 0
      ta_curFrameReported = 0
      TaResetScopes()
      TaCollectLabels(g_nodes(d).firstChild, g_nodes(d).childCount)
      TaResetScopes()
      For j = 0 To g_nodes(d).childCount - 1 Do
        TaCheckStmt(g_kids(g_nodes(d).firstChild + j))
      End For
      TaCheckFrameBudget("Test", 0, 0)
    End If
  End For

  Return ta_errCount
End Function
