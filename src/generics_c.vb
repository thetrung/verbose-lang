Public Sub GmInstantiateUnion(tmplIdx As Integer, argTys() As GmType, argCnt, callerModId As Integer, ByRef outPos, outLen As Integer)
  Dim existing As Integer = GmFindUnionSpec(tmplIdx, argTys, argCnt)
  If existing >= 0 Then
    outPos = gm_unionSpecs(existing).mangledPos
    outLen = gm_unionSpecs(existing).mangledLen
    Return
  End If
  If gm_depth >= 32 Then
    Printf(MSG_GM_MAX_DEPTH)
    gm_errCount = gm_errCount + 1
    outPos = gm_unionTmpls(tmplIdx).namePos
    outLen = gm_unionTmpls(tmplIdx).nameLen
    Return
  End If
  If gm_unionSpecCount >= 512 Then
    Printf(MSG_GM_MAX_SPECS)
    gm_errCount = gm_errCount + 1
    outPos = gm_unionTmpls(tmplIdx).namePos
    outLen = gm_unionTmpls(tmplIdx).nameLen
    Return
  End If

  Dim tmpl As GmUnionTmpl = gm_unionTmpls(tmplIdx)
  Dim mPos = 0, mLen = 0 As Integer
  GmMangleName(tmpl.namePos, tmpl.nameLen, argTys, argCnt, ByRef mPos, ByRef mLen)
  outPos = mPos
  outLen = mLen

  Dim aStart As Integer = gm_specArgCount
  For i = 0 To argCnt - 1 Do
    gm_specArgs(gm_specArgCount) = argTys(i)
    gm_specArgCount = gm_specArgCount + 1
  End For
  Dim specIdx As Integer = gm_unionSpecCount
  gm_unionSpecs(specIdx) = GmUnionSpec With (
    tmplIdx = tmplIdx,
    argStart = aStart,
    argCount = argCnt,
    mangledPos = mPos,
    mangledLen = mLen,
    defNodeId = -1
  )
  gm_unionSpecCount = gm_unionSpecCount + 1

  Dim cUnionIdx As Integer = gm_cUnionCount
  gm_cUnions(cUnionIdx) = GmConcreteUnion With (
    namePos = mPos,
    nameLen = mLen,
    varStart = 0,
    varCount = 0,
    isPrivate = tmpl.isPrivate,
    modId = tmpl.modId,
    nodeId = -1
  )
  gm_cUnionCount = gm_cUnionCount + 1

  Dim savedSubstBase = gm_substBase, savedSubstCount = gm_substCount As Integer
  Dim savedMod = gm_curModId, savedAlt = gm_altModId As Integer
  gm_substBase = gm_substCount
  For i = 0 To argCnt - 1 Do
    Dim tp As Integer = g_kids(tmpl.genStart + i)
    gm_subst(gm_substCount) = GmSubstEntry With ( namePos = g_nodes(tp).tyNamePos, nameLen = g_nodes(tp).tyNameLen, ty = argTys(i) )
    gm_substCount = gm_substCount + 1
  End For
  gm_curModId = tmpl.modId
  gm_altModId = callerModId
  gm_depth = gm_depth + 1

  Dim srcDef As Integer = tmpl.nodeId
  Dim vc As Integer = g_nodes(srcDef).childCount
  Dim savedVSp As Integer = gm_kidSp
  For vi = 0 To vc - 1 Do
    Dim srcV As Integer = g_kids(g_nodes(srcDef).firstChild + vi)
    Dim newV As Integer = GmCopyNode(srcV)
    Dim fc As Integer = g_nodes(srcV).childCount
    Dim savedFSp As Integer = gm_kidSp
    For fi = 0 To fc - 1 Do
      Dim srcF As Integer = g_kids(g_nodes(srcV).firstChild + fi)
      Dim newF As Integer = GmCopyNode(srcF)
      GmApplyResolvedType(newF)
      gm_kidStack(gm_kidSp) = newF
      gm_kidSp = gm_kidSp + 1
    End For
    g_nodes(newV).firstChild = g_kidCount
    g_nodes(newV).childCount = fc
    For fi = 0 To fc - 1 Do
      PushKid(gm_kidStack(savedFSp + fi))
    End For
    gm_kidSp = savedFSp
    gm_kidStack(gm_kidSp) = newV
    gm_kidSp = gm_kidSp + 1
  End For

  Dim newDef As Integer = GmCopyNode(srcDef)
  With g_nodes(newDef)
    .intVal = mPos
    .lenVal = mLen
    .genStart = 0
    .genCount = 0
    .third = callerModId
    .firstChild = g_kidCount
    .childCount = vc
  End With
  For vi = 0 To vc - 1 Do
    PushKid(gm_kidStack(savedVSp + vi))
  End For
  gm_kidSp = savedVSp

  Dim vStart As Integer = gm_cVarCount
  For vi = 0 To vc - 1 Do
    Dim vnId As Integer = g_kids(g_nodes(newDef).firstChild + vi)
    Dim fStart As Integer = gm_cFieldCount
    Dim fc As Integer = g_nodes(vnId).childCount
    For fi = 0 To fc - 1 Do
      Dim fnId As Integer = g_kids(g_nodes(vnId).firstChild + fi)
      Dim fty As GmType With (
        kind = g_nodes(fnId).tyKind,
        innerKind = g_nodes(fnId).tyInnerKind,
        arrLen = g_nodes(fnId).tyArrLen,
        namePos = g_nodes(fnId).tyNamePos,
        nameLen = g_nodes(fnId).tyNameLen
      )
      If fty.kind = TyStruct Then
        If GmFindEnum(fty.namePos, fty.nameLen) >= 0 Then
          fty.kind = TyEnum
        Else
          If GmFindConcreteUnion(fty.namePos, fty.nameLen) >= 0 Then
            fty.kind = TyUnion
          End If
        End If
      End If
      gm_cFields(gm_cFieldCount) = GmFieldInfo With ( namePos = g_nodes(fnId).intVal, nameLen = g_nodes(fnId).lenVal, ty = fty )
      gm_cFieldCount = gm_cFieldCount + 1
    End For
    gm_cVars(gm_cVarCount) = GmVariantInfo With ( namePos = g_nodes(vnId).intVal, nameLen = g_nodes(vnId).lenVal, fieldStart = fStart, fieldCount = fc )
    gm_cVarCount = gm_cVarCount + 1
  End For

  gm_cUnions(cUnionIdx).varStart = vStart
  gm_cUnions(cUnionIdx).varCount = vc
  gm_cUnions(cUnionIdx).nodeId = newDef
  gm_unionSpecs(specIdx).defNodeId = newDef

  gm_newDefs(gm_newDefCount) = newDef
  gm_newDefCount = gm_newDefCount + 1

  gm_depth = gm_depth - 1
  gm_curModId = savedMod
  gm_altModId = savedAlt
  gm_substCount = savedSubstCount
  gm_substBase = savedSubstBase
End Sub
Public Sub GmInstantiateFunc(tmplIdx As Integer, argTys() As GmType, argCnt, callerModId As Integer, ByRef outPos, outLen As Integer)
  Dim existing As Integer = GmFindFuncSpec(tmplIdx, argTys, argCnt)
  If existing >= 0 Then
    outPos = gm_funcSpecs(existing).mangledPos
    outLen = gm_funcSpecs(existing).mangledLen
    Return
  End If
  If gm_depth >= 32 Then
    Printf(MSG_GM_MAX_DEPTH)
    gm_errCount = gm_errCount + 1
    outPos = gm_funcTmpls(tmplIdx).namePos
    outLen = gm_funcTmpls(tmplIdx).nameLen
    Return
  End If
  If gm_funcSpecCount >= 1024 Then
    Printf(MSG_GM_MAX_SPECS)
    gm_errCount = gm_errCount + 1
    outPos = gm_funcTmpls(tmplIdx).namePos
    outLen = gm_funcTmpls(tmplIdx).nameLen
    Return
  End If

  Dim tmpl As GmFuncTmpl = gm_funcTmpls(tmplIdx)
  Dim mPos = 0, mLen = 0 As Integer
  GmMangleName(tmpl.namePos, tmpl.nameLen, argTys, argCnt, ByRef mPos, ByRef mLen)
  outPos = mPos
  outLen = mLen

  ' Pre-register specialization before cloning body (handles recursive generic calls!)
  Dim aStart As Integer = gm_specArgCount
  For i = 0 To argCnt - 1 Do
    gm_specArgs(gm_specArgCount) = argTys(i)
    gm_specArgCount = gm_specArgCount + 1
  End For
  Dim specIdx As Integer = gm_funcSpecCount
  gm_funcSpecs(specIdx) = GmFuncSpec With (
    tmplIdx = tmplIdx,
    argStart = aStart,
    argCount = argCnt,
    mangledPos = mPos,
    mangledLen = mLen,
    defNodeId = -1
  )
  gm_funcSpecCount = gm_funcSpecCount + 1

  ' Push isolated substitution, local, and With scopes
  Dim savedSubstBase = gm_substBase, savedSubstCount = gm_substCount As Integer
  Dim savedLocalBase = gm_localBase, savedLocalCount = gm_localCount As Integer
  Dim savedWithBase = gm_withBase, savedWithDepth = gm_withDepth As Integer
  Dim savedMod = gm_curModId, savedAlt = gm_altModId As Integer

  gm_substBase = gm_substCount
  For i = 0 To argCnt - 1 Do
    Dim tp As Integer = g_kids(tmpl.genStart + i)
    gm_subst(gm_substCount) = GmSubstEntry With ( namePos = g_nodes(tp).tyNamePos, nameLen = g_nodes(tp).tyNameLen, ty = argTys(i) )
    gm_substCount = gm_substCount + 1
  End For
  gm_localBase = gm_localCount
  gm_withBase = gm_withDepth
  gm_curModId = tmpl.modId
  gm_altModId = callerModId
  gm_depth = gm_depth + 1

  Dim srcDef As Integer = tmpl.nodeId
  Dim newDef As Integer = GmCopyNode(srcDef)
  Dim retTy As GmType = GmApplyResolvedType(newDef)
  Dim callRetTy As GmType = retTy
  If tmpl.isAsync = 1 Then
    callRetTy = GmType With ( kind = TyTask, innerKind = retTy.kind, arrLen = 0, namePos = retTy.namePos, nameLen = retTy.nameLen )
  End If

  ' Pre-register concrete function signature so recursive calls infer return type
  gm_cFuncs(gm_cFuncCount) = GmFuncInfo With (
    namePos = mPos,
    nameLen = mLen,
    isPrivate = tmpl.isPrivate,
    isAsync = tmpl.isAsync,
    modId = tmpl.modId,
    nodeId = newDef,
    retTy = callRetTy
  )
  gm_cFuncCount = gm_cFuncCount + 1

  ' Clone parameters and bind in local scope
  Dim pc As Integer = g_nodes(srcDef).extraCount
  Dim savedParamSp As Integer = gm_kidSp
  For i = 0 To pc - 1 Do
    Dim srcP As Integer = g_kids(g_nodes(srcDef).extraStart + i)
    Dim newP As Integer = GmCopyNode(srcP)
    Dim pTy As GmType = GmApplyResolvedType(newP)
    gm_locals(gm_localCount) = GmLocalSym With ( namePos = g_nodes(newP).intVal, nameLen = g_nodes(newP).lenVal, ty = pTy )
    gm_localCount = gm_localCount + 1
    gm_kidStack(gm_kidSp) = newP
    gm_kidSp = gm_kidSp + 1
  End For

  Dim pStartKid As Integer = g_kidCount
  For i = 0 To pc - 1 Do
    PushKid(gm_kidStack(savedParamSp + i))
  End For
  gm_kidSp = savedParamSp

  ' Clone body statements
  Dim bc As Integer = g_nodes(srcDef).childCount
  Dim savedBodySp As Integer = gm_kidSp
  For i = 0 To bc - 1 Do
    Dim srcS As Integer = g_kids(g_nodes(srcDef).firstChild + i)
    Dim newS As Integer = GmProcessStmt(srcS, 1)
    gm_kidStack(gm_kidSp) = newS
    gm_kidSp = gm_kidSp + 1
  End For

  Dim bStartKid As Integer = g_kidCount
  For i = 0 To bc - 1 Do
    PushKid(gm_kidStack(savedBodySp + i))
  End For
  gm_kidSp = savedBodySp

  With g_nodes(newDef)
    .intVal = mPos
    .lenVal = mLen
    .genStart = 0
    .genCount = 0
    .third = callerModId
    .extraStart = pStartKid
    .extraCount = pc
    .firstChild = bStartKid
    .childCount = bc
  End With
  gm_funcSpecs(specIdx).defNodeId = newDef
  gm_newDefs(gm_newDefCount) = newDef
  gm_newDefCount = gm_newDefCount + 1

  gm_depth = gm_depth - 1
  gm_curModId = savedMod
  gm_altModId = savedAlt
  gm_withDepth = savedWithDepth
  gm_withBase = savedWithBase
  gm_localCount = savedLocalCount
  gm_localBase = savedLocalBase
  gm_substCount = savedSubstCount
  gm_substBase = savedSubstBase
End Sub
Public Function GmInstantiateOp(tmplIdx As Integer, argTys() As GmType, argCnt, callerModId As Integer) As GmType
  Dim tmpl As GmOpTmpl = gm_opTmpls(tmplIdx)
  Dim existing As Integer = GmFindOpSpec(tmplIdx, argTys, argCnt)
  If existing >= 0 Then
    Dim defId As Integer = gm_opSpecs(existing).defNodeId
    If defId >= 0 Then
      Dim r As GmType With ( kind = g_nodes(defId).tyKind, innerKind = g_nodes(defId).tyInnerKind, arrLen = 0, namePos = g_nodes(defId).tyNamePos, nameLen = g_nodes(defId).tyNameLen )
      Return r
    End If
    Return GmMakePrim(TyInt)
  End If
  If gm_depth >= 32 Then
    Printf(MSG_GM_MAX_DEPTH)
    gm_errCount = gm_errCount + 1
    Return GmMakePrim(TyInt)
  End If
  If gm_opSpecCount >= 256 Then
    Printf(MSG_GM_MAX_SPECS)
    gm_errCount = gm_errCount + 1
    Return GmMakePrim(TyInt)
  End If

  Dim aStart As Integer = gm_specArgCount
  For i = 0 To argCnt - 1 Do
    gm_specArgs(gm_specArgCount) = argTys(i)
    gm_specArgCount = gm_specArgCount + 1
  End For
  Dim specIdx As Integer = gm_opSpecCount
  gm_opSpecs(specIdx) = GmOpSpec With ( tmplIdx = tmplIdx, argStart = aStart, argCount = argCnt, defNodeId = -1 )
  gm_opSpecCount = gm_opSpecCount + 1

  Dim savedSubstBase = gm_substBase, savedSubstCount = gm_substCount As Integer
  Dim savedLocalBase = gm_localBase, savedLocalCount = gm_localCount As Integer
  Dim savedWithBase = gm_withBase, savedWithDepth = gm_withDepth As Integer
  Dim savedMod = gm_curModId, savedAlt = gm_altModId As Integer

  gm_substBase = gm_substCount
  For i = 0 To argCnt - 1 Do
    Dim tp As Integer = g_kids(tmpl.genStart + i)
    gm_subst(gm_substCount) = GmSubstEntry With ( namePos = g_nodes(tp).tyNamePos, nameLen = g_nodes(tp).tyNameLen, ty = argTys(i) )
    gm_substCount = gm_substCount + 1
  End For
  gm_localBase = gm_localCount
  gm_withBase = gm_withDepth
  gm_curModId = tmpl.modId
  gm_altModId = callerModId
  gm_depth = gm_depth + 1

  Dim srcDef As Integer = tmpl.nodeId
  Dim newDef As Integer = GmCopyNode(srcDef)
  Dim retTy As GmType = GmApplyResolvedType(newDef)

  Dim pc As Integer = g_nodes(srcDef).extraCount
  Dim savedParamSp As Integer = gm_kidSp
  Dim p0Ty = GmMakePrim(TyNothing), p1Ty = GmMakePrim(TyNothing) As GmType
  For i = 0 To pc - 1 Do
    Dim srcP As Integer = g_kids(g_nodes(srcDef).extraStart + i)
    Dim newP As Integer = GmCopyNode(srcP)
    Dim pTy As GmType = GmApplyResolvedType(newP)
    If i = 0 Then
      p0Ty = pTy
    Else
      If i = 1 Then
        p1Ty = pTy
      End If
    End If
    gm_locals(gm_localCount) = GmLocalSym With ( namePos = g_nodes(newP).intVal, nameLen = g_nodes(newP).lenVal, ty = pTy )
    gm_localCount = gm_localCount + 1
    gm_kidStack(gm_kidSp) = newP
    gm_kidSp = gm_kidSp + 1
  End For

  Dim pStartKid As Integer = g_kidCount
  For i = 0 To pc - 1 Do
    PushKid(gm_kidStack(savedParamSp + i))
  End For
  gm_kidSp = savedParamSp

  ' Pre-register concrete operator for inference inside body
  gm_cOps(gm_cOpCount) = GmOpInfo With ( opTok = tmpl.opTok, isPrivate = tmpl.isPrivate, modId = tmpl.modId, paramCount = pc, p0 = p0Ty, p1 = p1Ty, retTy = retTy )
  gm_cOpCount = gm_cOpCount + 1
  gm_opSpecs(specIdx).defNodeId = newDef

  Dim bc As Integer = g_nodes(srcDef).childCount
  Dim savedBodySp As Integer = gm_kidSp
  For i = 0 To bc - 1 Do
    Dim srcS As Integer = g_kids(g_nodes(srcDef).firstChild + i)
    Dim newS As Integer = GmProcessStmt(srcS, 1)
    gm_kidStack(gm_kidSp) = newS
    gm_kidSp = gm_kidSp + 1
  End For

  Dim bStartKid As Integer = g_kidCount
  For i = 0 To bc - 1 Do
    PushKid(gm_kidStack(savedBodySp + i))
  End For
  gm_kidSp = savedBodySp

  With g_nodes(newDef)
    .genStart = 0
    .genCount = 0
    .third = callerModId
    .extraStart = pStartKid
    .extraCount = pc
    .firstChild = bStartKid
    .childCount = bc
  End With
  gm_newDefs(gm_newDefCount) = newDef
  gm_newDefCount = gm_newDefCount + 1

  gm_depth = gm_depth - 1
  gm_curModId = savedMod
  gm_altModId = savedAlt
  gm_withDepth = savedWithDepth
  gm_withBase = savedWithBase
  gm_localCount = savedLocalCount
  gm_localBase = savedLocalBase
  gm_substCount = savedSubstCount
  gm_substBase = savedSubstBase
  Return retTy
End Function
Public Function GmTryMatchGenericBinOp(opTok As Integer, t1 As GmType, e1 As Integer, t2 As GmType, e2 As Integer, ByRef outRet As GmType) As Boolean
  For i = 0 To gm_opTmplCount - 1 Do
    Dim tmpl As GmOpTmpl = gm_opTmpls(i)
    If (tmpl.opTok = opTok) And (g_nodes(tmpl.nodeId).extraCount = 2) Then
      If (tmpl.isPrivate = 0) Or (tmpl.modId = gm_curModId) Then
        Dim bound(16) As Integer
        Dim boundTy(16) As GmType
        For bi = 0 To tmpl.genCount - 1 Do
          bound(bi) = 0
        End For
        Dim p0 As Integer = g_kids(g_nodes(tmpl.nodeId).extraStart)
        Dim p1 As Integer = g_kids(g_nodes(tmpl.nodeId).extraStart + 1)
        GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(p0).tyKind, g_nodes(p0).tyInnerKind, g_nodes(p0).tyNamePos, g_nodes(p0).tyNameLen, g_nodes(p0).tyArgStart, g_nodes(p0).tyArgCount, g_nodes(p0).tyArrLen, t1, e1, bound, boundTy)
        GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(p1).tyKind, g_nodes(p1).tyInnerKind, g_nodes(p1).tyNamePos, g_nodes(p1).tyNameLen, g_nodes(p1).tyArgStart, g_nodes(p1).tyArgCount, g_nodes(p1).tyArrLen, t2, e2, bound, boundTy)
        Dim allBound As Boolean = True
        For bi = 0 To tmpl.genCount - 1 Do
          If bound(bi) = 0 Then
            allBound = False
          End If
        End For
        If allBound Then
          outRet = GmInstantiateOp(i, boundTy, tmpl.genCount, gm_curModId)
          Return True
        End If
      End If
    End If
  End For
  Return False
End Function
Public Function GmTryMatchGenericUnaryOp(opTok As Integer, t1 As GmType, e1 As Integer, ByRef outRet As GmType) As Boolean
  For i = 0 To gm_opTmplCount - 1 Do
    Dim tmpl As GmOpTmpl = gm_opTmpls(i)
    If (tmpl.opTok = opTok) And (g_nodes(tmpl.nodeId).extraCount = 1) Then
      If (tmpl.isPrivate = 0) Or (tmpl.modId = gm_curModId) Then
        Dim bound(16) As Integer
        Dim boundTy(16) As GmType
        For bi = 0 To tmpl.genCount - 1 Do
          bound(bi) = 0
        End For
        Dim p0 As Integer = g_kids(g_nodes(tmpl.nodeId).extraStart)
        GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(p0).tyKind, g_nodes(p0).tyInnerKind, g_nodes(p0).tyNamePos, g_nodes(p0).tyNameLen, g_nodes(p0).tyArgStart, g_nodes(p0).tyArgCount, g_nodes(p0).tyArrLen, t1, e1, bound, boundTy)
        Dim allBound As Boolean = True
        For bi = 0 To tmpl.genCount - 1 Do
          If bound(bi) = 0 Then
            allBound = False
          End If
        End For
        If allBound Then
          outRet = GmInstantiateOp(i, boundTy, tmpl.genCount, gm_curModId)
          Return True
        End If
      End If
    End If
  End For
  Return False
End Function
