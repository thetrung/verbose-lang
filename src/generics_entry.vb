Public Function MonomorphizeProgram(ByRef arena As Arena, progRoot As Integer) As Integer
  Dim defStart As Integer = g_nodes(progRoot).firstChild
  Dim defCount As Integer = g_nodes(progRoot).childCount

  ' Fast-path check: if no generic templates and no type arguments exist anywhere, return immediately
  Dim hasGenerics As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).genCount > 0 Then
      hasGenerics = 1
    End If
  End For
  If hasGenerics = 0 Then
    For ni = 0 To g_nodeCount - 1 Do
      If g_nodes(ni).tyArgCount > 0 Then
        hasGenerics = 1
        Break
      End If
    End For
  End If
  If hasGenerics = 0 Then
    Return 0
  End If

  gm_structTmpls = ArenaAlloc(ByRef arena, GmStructTmpl, 256)
  gm_funcTmpls = ArenaAlloc(ByRef arena, GmFuncTmpl, 512)
  gm_opTmpls = ArenaAlloc(ByRef arena, GmOpTmpl, 128)
  gm_unionTmpls = ArenaAlloc(ByRef arena, GmUnionTmpl, 256)
  gm_structSpecs = ArenaAlloc(ByRef arena, GmStructSpec, 512)
  gm_funcSpecs = ArenaAlloc(ByRef arena, GmFuncSpec, 1024)
  gm_opSpecs = ArenaAlloc(ByRef arena, GmOpSpec, 256)
  gm_unionSpecs = ArenaAlloc(ByRef arena, GmUnionSpec, 512)
  gm_specArgs = ArenaAlloc(ByRef arena, GmType, 4096)
  gm_enums = ArenaAlloc(ByRef arena, GmEnumInfo, 128)
  gm_cStructs = ArenaAlloc(ByRef arena, GmConcreteStruct, 512)
  gm_cFields = ArenaAlloc(ByRef arena, GmFieldInfo, 4096)
  gm_cUnions = ArenaAlloc(ByRef arena, GmConcreteUnion, 512)
  gm_cVars = ArenaAlloc(ByRef arena, GmVariantInfo, 4096)
  gm_globals = ArenaAlloc(ByRef arena, GmGlobalInfo, 1024)
  gm_cFuncs = ArenaAlloc(ByRef arena, GmFuncInfo, 2048)
  gm_cOps = ArenaAlloc(ByRef arena, GmOpInfo, 512)
  gm_locals = ArenaAlloc(ByRef arena, GmLocalSym, 512)
  gm_subst = ArenaAlloc(ByRef arena, GmSubstEntry, 128)
  gm_kidStack = ArenaAlloc(ByRef arena, Integer, 65536)
  gm_newDefs = ArenaAlloc(ByRef arena, Integer, 4096)

  gm_structTmplCount = 0
  gm_funcTmplCount = 0
  gm_opTmplCount = 0
  gm_unionTmplCount = 0
  gm_structSpecCount = 0
  gm_funcSpecCount = 0
  gm_opSpecCount = 0
  gm_unionSpecCount = 0
  gm_specArgCount = 0
  gm_enumCount = 0
  gm_cStructCount = 0
  gm_cFieldCount = 0
  gm_cUnionCount = 0
  gm_cVarCount = 0
  gm_globalCount = 0
  gm_cFuncCount = 0
  gm_cOpCount = 0
  gm_localBase = 0
  gm_localCount = 0
  gm_substBase = 0
  gm_substCount = 0
  gm_withBase = 0
  gm_withDepth = 0
  gm_kidSp = 0
  gm_newDefCount = 0
  gm_depth = 0
  gm_curModId = 0
  gm_altModId = -1
  gm_errCount = 0

  ' Pass 1: Register templates (genCount > 0) and collect concrete defs
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    Dim isPriv As Integer = 0
    If g_nodes(d).op = 2 Then
      isPriv = 1
    End If

    If dk = NdEnumDef Then
      gm_enums(gm_enumCount) = GmEnumInfo With ( namePos = g_nodes(d).intVal, nameLen = g_nodes(d).lenVal, isPrivate = isPriv, modId = g_nodes(d).modId )
      gm_enumCount = gm_enumCount + 1
      gm_newDefs(gm_newDefCount) = d
      gm_newDefCount = gm_newDefCount + 1
    End If

    If dk = NdUnionDef Then
      If g_nodes(d).genCount > 0 Then
        GmValidateGenParams(g_nodes(d).genStart, g_nodes(d).genCount, g_nodes(d).intVal, g_nodes(d).lenVal)
        gm_unionTmpls(gm_unionTmplCount) = GmUnionTmpl With (
          nodeId = d,
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          genStart = g_nodes(d).genStart,
          genCount = g_nodes(d).genCount,
          isPrivate = isPriv,
          modId = g_nodes(d).modId
        )
        gm_unionTmplCount = gm_unionTmplCount + 1
      Else
        gm_cUnions(gm_cUnionCount) = GmConcreteUnion With (
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          varStart = 0,
          varCount = 0,
          isPrivate = isPriv,
          modId = g_nodes(d).modId,
          nodeId = d
        )
        gm_cUnionCount = gm_cUnionCount + 1
        gm_newDefs(gm_newDefCount) = d
        gm_newDefCount = gm_newDefCount + 1
      End If
    End If

    If dk = NdStructDef Then
      If g_nodes(d).genCount > 0 Then
        GmValidateGenParams(g_nodes(d).genStart, g_nodes(d).genCount, g_nodes(d).intVal, g_nodes(d).lenVal)
        gm_structTmpls(gm_structTmplCount) = GmStructTmpl With (
          nodeId = d,
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          genStart = g_nodes(d).genStart,
          genCount = g_nodes(d).genCount,
          isPrivate = isPriv,
          modId = g_nodes(d).modId
        )
        gm_structTmplCount = gm_structTmplCount + 1
      Else
        gm_cStructs(gm_cStructCount) = GmConcreteStruct With (
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          fieldStart = 0,
          fieldCount = 0,
          isPrivate = isPriv,
          modId = g_nodes(d).modId,
          nodeId = d
        )
        gm_cStructCount = gm_cStructCount + 1
        gm_newDefs(gm_newDefCount) = d
        gm_newDefCount = gm_newDefCount + 1
      End If
    End If

    If dk = NdFuncDef Then
      If g_nodes(d).genCount > 0 Then
        GmValidateGenParams(g_nodes(d).genStart, g_nodes(d).genCount, g_nodes(d).intVal, g_nodes(d).lenVal)
        gm_funcTmpls(gm_funcTmplCount) = GmFuncTmpl With (
          nodeId = d,
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          genStart = g_nodes(d).genStart,
          genCount = g_nodes(d).genCount,
          isPrivate = isPriv,
          isAsync = g_nodes(d).flags,
          modId = g_nodes(d).modId
        )
        gm_funcTmplCount = gm_funcTmplCount + 1
      Else
        gm_newDefs(gm_newDefCount) = d
        gm_newDefCount = gm_newDefCount + 1
      End If
    End If

    If dk = NdOpDef Then
      If g_nodes(d).genCount > 0 Then
        GmValidateGenParams(g_nodes(d).genStart, g_nodes(d).genCount, 0, 0)
        gm_opTmpls(gm_opTmplCount) = GmOpTmpl With (
          nodeId = d,
          opTok = g_nodes(d).intVal,
          genStart = g_nodes(d).genStart,
          genCount = g_nodes(d).genCount,
          isPrivate = isPriv,
          modId = g_nodes(d).modId
        )
        gm_opTmplCount = gm_opTmplCount + 1
      Else
        gm_newDefs(gm_newDefCount) = d
        gm_newDefCount = gm_newDefCount + 1
      End If
    End If

    If (dk = NdGlobalVar) Or (dk = NdExternDecl) Or (dk = NdTestDef) Then
      gm_newDefs(gm_newDefCount) = d
      gm_newDefCount = gm_newDefCount + 1
    End If
  End For

  Dim origConcreteCount As Integer = gm_newDefCount
  Dim origCStructCount As Integer = gm_cStructCount
  Dim origCUnionCount As Integer = gm_cUnionCount

  ' Pass 2a: Resolve concrete struct fields and concrete union variant fields
  For si = 0 To origCStructCount - 1 Do
    Dim sd As Integer = gm_cStructs(si).nodeId
    gm_curModId = g_nodes(sd).modId
    gm_altModId = -1
    Dim fs As Integer = gm_cFieldCount
    Dim fc As Integer = g_nodes(sd).childCount
    For j = 0 To fc - 1 Do
      Dim f As Integer = g_kids(g_nodes(sd).firstChild + j)
      Dim fty As GmType = GmApplyResolvedType(f)
      gm_cFields(gm_cFieldCount) = GmFieldInfo With ( namePos = g_nodes(f).intVal, nameLen = g_nodes(f).lenVal, ty = fty )
      gm_cFieldCount = gm_cFieldCount + 1
    End For
    gm_cStructs(si).fieldStart = fs
    gm_cStructs(si).fieldCount = fc
  End For

  For ui = 0 To origCUnionCount - 1 Do
    Dim ud As Integer = gm_cUnions(ui).nodeId
    gm_curModId = g_nodes(ud).modId
    gm_altModId = -1
    Dim vs As Integer = gm_cVarCount
    Dim vc As Integer = g_nodes(ud).childCount
    For vi = 0 To vc - 1 Do
      Dim vn As Integer = g_kids(g_nodes(ud).firstChild + vi)
      Dim fs As Integer = gm_cFieldCount
      Dim fc As Integer = g_nodes(vn).childCount
      For fi = 0 To fc - 1 Do
        Dim fn As Integer = g_kids(g_nodes(vn).firstChild + fi)
        Dim fty As GmType = GmApplyResolvedType(fn)
        gm_cFields(gm_cFieldCount) = GmFieldInfo With ( namePos = g_nodes(fn).intVal, nameLen = g_nodes(fn).lenVal, ty = fty )
        gm_cFieldCount = gm_cFieldCount + 1
      End For
      gm_cVars(gm_cVarCount) = GmVariantInfo With ( namePos = g_nodes(vn).intVal, nameLen = g_nodes(vn).lenVal, fieldStart = fs, fieldCount = fc )
      gm_cVarCount = gm_cVarCount + 1
    End For
    gm_cUnions(ui).varStart = vs
    gm_cUnions(ui).varCount = vc
  End For

  ' Pass 2b: Resolve concrete globals, function signatures, externs, and operator signatures
  For i = 0 To origConcreteCount - 1 Do
    Dim d As Integer = gm_newDefs(i)
    Dim dk As Integer = g_nodes(d).kind
    gm_curModId = g_nodes(d).modId
    gm_altModId = -1
    Dim isPriv As Integer = 0
    If g_nodes(d).op = 2 Then
      isPriv = 1
    End If

    If dk = NdGlobalVar Then
      Dim gty As GmType = GmApplyResolvedType(d)
      gm_globals(gm_globalCount) = GmGlobalInfo With ( namePos = g_nodes(d).intVal, nameLen = g_nodes(d).lenVal, isPrivate = isPriv, modId = g_nodes(d).modId, ty = gty )
      gm_globalCount = gm_globalCount + 1
    End If

    If (dk = NdFuncDef) Or (dk = NdExternDecl) Then
      Dim pc As Integer = g_nodes(d).extraCount
      For j = 0 To pc - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        GmApplyResolvedType(pn)
      End For
      Dim retTy As GmType = GmApplyResolvedType(d)
      Dim callRetTy As GmType = retTy
      Dim isAsy As Integer = 0
      If (dk = NdFuncDef) And (g_nodes(d).flags = 1) Then
        isAsy = 1
        callRetTy = GmType With ( kind = TyTask, innerKind = retTy.kind, arrLen = 0, namePos = retTy.namePos, nameLen = retTy.nameLen )
      End If
      Dim fnPriv As Integer = 0
      If (dk = NdFuncDef) And (g_nodes(d).op = 2) Then
        fnPriv = 1
      End If
      gm_cFuncs(gm_cFuncCount) = GmFuncInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        isPrivate = fnPriv,
        isAsync = isAsy,
        modId = g_nodes(d).modId,
        nodeId = d,
        retTy = callRetTy
      )
      gm_cFuncCount = gm_cFuncCount + 1
    End If

    If dk = NdOpDef Then
      Dim pc As Integer = g_nodes(d).extraCount
      Dim p0Ty = GmMakePrim(TyNothing), p1Ty = GmMakePrim(TyNothing) As GmType
      For j = 0 To pc - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        Dim pTy As GmType = GmApplyResolvedType(pn)
        If j = 0 Then
          p0Ty = pTy
        Else
          If j = 1 Then
            p1Ty = pTy
          End If
        End If
      End For
      Dim opRet As GmType = GmApplyResolvedType(d)
      gm_cOps(gm_cOpCount) = GmOpInfo With ( opTok = g_nodes(d).intVal, isPrivate = isPriv, modId = g_nodes(d).modId, paramCount = pc, p0 = p0Ty, p1 = p1Ty, retTy = opRet )
      gm_cOpCount = gm_cOpCount + 1
    End If
  End For

  ' Pass 3: Walk concrete global initializers, function bodies, operator bodies, and Test bodies
  For i = 0 To origConcreteCount - 1 Do
    Dim d As Integer = gm_newDefs(i)
    Dim dk As Integer = g_nodes(d).kind
    gm_curModId = g_nodes(d).modId
    gm_altModId = -1
    gm_localBase = 0
    gm_localCount = 0
    gm_withBase = 0
    gm_withDepth = 0

    If dk = NdGlobalVar Then
      If g_nodes(d).left >= 0 Then
        Dim initTy As GmType
        g_nodes(d).left = GmProcessExpr(g_nodes(d).left, 0, ByRef initTy)
      End If
    End If

    If (dk = NdFuncDef) Or (dk = NdOpDef) Then
      Dim pc As Integer = g_nodes(d).extraCount
      For j = 0 To pc - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        Dim pTy As GmType With ( kind = g_nodes(pn).tyKind, innerKind = g_nodes(pn).tyInnerKind, arrLen = g_nodes(pn).tyArrLen, namePos = g_nodes(pn).tyNamePos, nameLen = g_nodes(pn).tyNameLen )
        If pTy.kind = TyStruct Then
          If GmFindEnum(pTy.namePos, pTy.nameLen) >= 0 Then
            pTy.kind = TyEnum
          Else
            If GmFindConcreteUnion(pTy.namePos, pTy.nameLen) >= 0 Then
              pTy.kind = TyUnion
            End If
          End If
        End If
        gm_locals(gm_localCount) = GmLocalSym With ( namePos = g_nodes(pn).intVal, nameLen = g_nodes(pn).lenVal, ty = pTy )
        gm_localCount = gm_localCount + 1
      End For
      For j = 0 To g_nodes(d).childCount - 1 Do
        g_kids(g_nodes(d).firstChild + j) = GmProcessStmt(g_kids(g_nodes(d).firstChild + j), 0)
      End For
    End If

    If dk = NdTestDef Then
      For j = 0 To g_nodes(d).childCount - 1 Do
        g_kids(g_nodes(d).firstChild + j) = GmProcessStmt(g_kids(g_nodes(d).firstChild + j), 0)
      End For
    End If
  End For

  ' Rebuild NdProgram top-level children with all concrete + monomorphized definitions
  g_nodes(progRoot).firstChild = g_kidCount
  g_nodes(progRoot).childCount = gm_newDefCount
  For i = 0 To gm_newDefCount - 1 Do
    PushKid(gm_newDefs(i))
  End For

  Return gm_errCount
End Function
