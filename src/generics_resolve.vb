Public Function GmFindConcreteUnaryOp(opTok As Integer, t1 As GmType) As Integer
  For i = 0 To gm_cOpCount - 1 Do
    If (gm_cOps(i).opTok = opTok) And (gm_cOps(i).paramCount = 1) Then
      If (gm_cOps(i).isPrivate = 0) Or (gm_cOps(i).modId = gm_curModId) Then
        If GmTypesEqual(gm_cOps(i).p0, t1) Then
          Return i
        End If
      End If
    End If
  End For
  Return -1
End Function
Public Function GmIsBuiltinName(pos, slen As Integer) As Boolean
  If SliceEqualsStr(pos, slen, "IsNull", 6) Or SliceEqualsStr(pos, slen, "Len", 3) Or SliceEqualsStr(pos, slen, "Printf", 6) Then
    Return True
  End If
  If SliceEqualsStr(pos, slen, "ArenaCreate", 11) Or SliceEqualsStr(pos, slen, "ArenaFromBuffer", 15) Or SliceEqualsStr(pos, slen, "ArenaAllocBytes", 15) Or SliceEqualsStr(pos, slen, "ArenaReset", 10) Or SliceEqualsStr(pos, slen, "ArenaDestroy", 12) Or SliceEqualsStr(pos, slen, "ArenaMark", 9) Or SliceEqualsStr(pos, slen, "ArenaRewind", 11) Or SliceEqualsStr(pos, slen, "ArenaUsed", 9) Or SliceEqualsStr(pos, slen, "ArenaRemaining", 14) Or SliceEqualsStr(pos, slen, "ArenaCapacity", 13) Then
    Return True
  End If
  If SliceEqualsStr(pos, slen, "HeapAllocBytes", 14) Or SliceEqualsStr(pos, slen, "HeapFree", 8) Or SliceEqualsStr(pos, slen, "Malloc", 6) Or SliceEqualsStr(pos, slen, "Calloc", 6) Or SliceEqualsStr(pos, slen, "Realloc", 7) Or SliceEqualsStr(pos, slen, "Free", 4) Or SliceEqualsStr(pos, slen, "Fopen", 5) Or SliceEqualsStr(pos, slen, "Getc", 4) Or SliceEqualsStr(pos, slen, "Putc", 4) Or SliceEqualsStr(pos, slen, "Fclose", 6) Or SliceEqualsStr(pos, slen, "Fseek", 5) Or SliceEqualsStr(pos, slen, "Ftell", 5) Or SliceEqualsStr(pos, slen, "Fread", 5) Or SliceEqualsStr(pos, slen, "Fwrite", 6) Or SliceEqualsStr(pos, slen, "Remove", 6) Or SliceEqualsStr(pos, slen, "StrLen", 6) Or SliceEqualsStr(pos, slen, "GetEnv", 6) Then
    Return True
  End If
  Return False
End Function
Public Function GmResolveFuncPtrSig(sigId As Integer, doClone As Integer) As Integer
  If (sigId < 0) Or (g_nodes(sigId).kind <> NdFuncPtrType) Then
    Return sigId
  End If
  Dim dstId As Integer = sigId
  If doClone = 1 Then
    dstId = GmCopyNode(sigId)
  End If
  Dim pc As Integer = g_nodes(sigId).childCount
  If doClone = 1 Then
    Dim sp As Integer = gm_kidSp
    For i = 0 To pc - 1 Do
      Dim newP As Integer = GmCopyNode(g_kids(g_nodes(sigId).firstChild + i))
      GmApplyResolvedType(newP)
      gm_kidStack(gm_kidSp) = newP
      gm_kidSp = gm_kidSp + 1
    End For
    g_nodes(dstId).firstChild = g_kidCount
    For i = 0 To pc - 1 Do
      PushKid(gm_kidStack(sp + i))
    End For
    gm_kidSp = sp
  Else
    For i = 0 To pc - 1 Do
      GmApplyResolvedType(g_kids(g_nodes(sigId).firstChild + i))
    End For
  End If
  If (g_nodes(sigId).op = 0) And (g_nodes(sigId).left >= 0) Then
    Dim rn As Integer = g_nodes(sigId).left
    If doClone = 1 Then
      rn = GmCopyNode(rn)
      g_nodes(dstId).left = rn
    End If
    GmApplyResolvedType(rn)
  End If
  Return dstId
End Function
Public Function GmMakeSigFromFuncNode(fnNodeId As Integer) As Integer
  If fnNodeId < 0 Then
    Return -1
  End If
  Dim isSub As Integer = 0
  Dim retNode As Integer = -1
  If g_nodes(fnNodeId).tyKind = TyNothing Then
    isSub = 1
  Else
    retNode = NewNode(NdTypeRef)
    With g_nodes(retNode)
      .tyKind = g_nodes(fnNodeId).tyKind
      .tyInnerKind = g_nodes(fnNodeId).tyInnerKind
      .tyNamePos = g_nodes(fnNodeId).tyNamePos
      .tyNameLen = g_nodes(fnNodeId).tyNameLen
    End With
  End If
  Dim pc As Integer = g_nodes(fnNodeId).extraCount
  Dim sigId As Integer = NewNode(NdFuncPtrType)
  With g_nodes(sigId)
    .op = isSub
    .left = retNode
    .firstChild = g_kidCount
    .childCount = pc
  End With
  For i = 0 To pc - 1 Do
    PushKid(g_kids(g_nodes(fnNodeId).extraStart + i))
  End For
  Return sigId
End Function
Public Function GmResolveTypeSpec(rawKind, rawInner, arrLen, nPos, nLen, taStart, taCount As Integer) As GmType
  Dim res As GmType With ( kind = rawKind, innerKind = rawInner, arrLen = arrLen, namePos = nPos, nameLen = nLen )
  Dim needClone As Integer = 0
  If gm_substCount > gm_substBase Then
    needClone = 1
  End If
  If rawKind = TyFuncPtr Then
    res.namePos = GmResolveFuncPtrSig(nPos, needClone)
    res.nameLen = 0
    Return res
  End If
  If rawKind = TyTask Then
    If rawInner = TyFuncPtr Then
      res.namePos = GmResolveFuncPtrSig(nPos, needClone)
      res.nameLen = 0
      Return res
    End If
    If rawInner = TyStruct Then
      Dim innerRes As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, nPos, nLen, taStart, taCount)
      If innerRes.kind = TyTask Then
        Printf(MSG_GM_NESTED_TASK)
        gm_errCount = gm_errCount + 1
        Return res
      End If
      res.innerKind = innerRes.kind
      res.namePos = innerRes.namePos
      res.nameLen = innerRes.nameLen
    End If
    Return res
  End If

  If rawKind = TyStruct Then
    If taCount = 0 Then
      Dim subTy As GmType
      If GmLookupSubst(nPos, nLen, ByRef subTy) Then
        subTy.arrLen = arrLen
        Return subTy
      End If
      If GmFindEnum(nPos, nLen) >= 0 Then
        res.kind = TyEnum
        Return res
      End If
      If GmFindConcreteUnion(nPos, nLen) >= 0 Then
        res.kind = TyUnion
        Return res
      End If
      If (GmFindStructTmpl(nPos, nLen) >= 0) And (GmFindConcreteStruct(nPos, nLen) < 0) Then
        Printf("Generic Error: Generic structure '")
        PrintSlice(nPos, nLen)
        Printf("' requires type arguments (Of ...)\n")
        gm_errCount = gm_errCount + 1
      Else
        If (GmFindUnionTmpl(nPos, nLen) >= 0) And (GmFindConcreteUnion(nPos, nLen) < 0) Then
          Printf("Generic Error: Generic union '")
          PrintSlice(nPos, nLen)
          Printf("' requires type arguments (Of ...)\n")
          gm_errCount = gm_errCount + 1
        End If
      End If
      Return res
    Else
      Dim argTys(16) As GmType
      For i = 0 To taCount - 1 Do
        Dim tr As Integer = g_kids(taStart + i)
        argTys(i) = GmResolveTypeSpec(g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, 0, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount)
      End For
      Dim tIdx As Integer = GmFindStructTmpl(nPos, nLen)
      If tIdx >= 0 Then
        If gm_structTmpls(tIdx).genCount <> taCount Then
          Printf("Generic Error: Structure '")
          PrintSlice(nPos, nLen)
          Printf("' expects %d type argument(s), got %d\n", gm_structTmpls(tIdx).genCount, taCount)
          gm_errCount = gm_errCount + 1
          Return res
        End If
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateStruct(tIdx, argTys, taCount, gm_curModId, ByRef mPos, ByRef mLen)
        res.kind = TyStruct
        res.innerKind = TyNothing
        res.namePos = mPos
        res.nameLen = mLen
        Return res
      End If
      Dim utIdx As Integer = GmFindUnionTmpl(nPos, nLen)
      If utIdx >= 0 Then
        If gm_unionTmpls(utIdx).genCount <> taCount Then
          Printf("Generic Error: Union '")
          PrintSlice(nPos, nLen)
          Printf("' expects %d type argument(s), got %d\n", gm_unionTmpls(utIdx).genCount, taCount)
          gm_errCount = gm_errCount + 1
          Return res
        End If
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateUnion(utIdx, argTys, taCount, gm_curModId, ByRef mPos, ByRef mLen)
        res.kind = TyUnion
        res.innerKind = TyNothing
        res.namePos = mPos
        res.nameLen = mLen
        Return res
      End If
      If GmHasPrivateStructTmplOther(nPos, nLen) Then
        Printf("Generic Error: Cannot instantiate Private generic structure '")
        PrintSlice(nPos, nLen)
        Printf("' from included module (mark it Internal to share across files)\n")
      Else
        If GmHasPrivateUnionTmplOther(nPos, nLen) Then
          Printf("Generic Error: Cannot instantiate Private generic union '")
          PrintSlice(nPos, nLen)
          Printf("' from included module (mark it Internal to share across files)\n")
        Else
          Printf("Generic Error: Unknown generic structure or union '")
          PrintSlice(nPos, nLen)
          Printf("'\n")
        End If
      End If
      gm_errCount = gm_errCount + 1
      Return res
    End If
  End If

  Return res
End Function
Public Function GmApplyResolvedType(nodeId As Integer) As GmType
  Dim r As GmType = GmResolveTypeSpec(g_nodes(nodeId).tyKind, g_nodes(nodeId).tyInnerKind, g_nodes(nodeId).tyArrLen, g_nodes(nodeId).tyNamePos, g_nodes(nodeId).tyNameLen, g_nodes(nodeId).tyArgStart, g_nodes(nodeId).tyArgCount)
  With g_nodes(nodeId)
    .tyKind = r.kind
    .tyInnerKind = r.innerKind
    .tyNamePos = r.namePos
    .tyNameLen = r.nameLen
    .tyArgStart = 0
    .tyArgCount = 0
  End With
  If (g_nodes(nodeId).tyKind = TyEnum) Or (g_nodes(nodeId).tyKind = TyUnion) Then
    g_nodes(nodeId).tyKind = TyStruct
  End If
  If (g_nodes(nodeId).tyKind = TyTask) And ((g_nodes(nodeId).tyInnerKind = TyEnum) Or (g_nodes(nodeId).tyInnerKind = TyUnion)) Then
    g_nodes(nodeId).tyInnerKind = TyStruct
  End If
  Return r
End Function
Public Function GmFindGenParamIdx(genStart, genCount, pos, slen As Integer) As Integer
  For i = 0 To genCount - 1 Do
    Dim tp As Integer = g_kids(genStart + i)
    If SlicesEqual(g_nodes(tp).tyNamePos, g_nodes(tp).tyNameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Sub GmUnifyType(genStart, genCount, patKind, patInner, patNPos, patNLen, patTaStart, patTaCount, patArrLen As Integer, actTy As GmType, actExprNode As Integer, bound() As Integer, boundTy() As GmType)
  If (patArrLen <> 0) And (actTy.arrLen = 0) Then
    If (patArrLen <> -1) Or (actTy.kind <> TyPointer) Then
      Return
    End If
  End If
  If (patArrLen = 0) And (actTy.arrLen <> 0) Then
    Return
  End If

  If patKind = TyFuncPtr Then
    If (actTy.kind = TyFuncPtr) And (patNPos >= 0) And (actTy.namePos >= 0) Then
      Dim pSig As Integer = patNPos
      Dim aSig As Integer = actTy.namePos
      If (g_nodes(pSig).kind = NdFuncPtrType) And (g_nodes(aSig).kind = NdFuncPtrType) And (g_nodes(pSig).op = g_nodes(aSig).op) And (g_nodes(pSig).childCount = g_nodes(aSig).childCount) Then
        For pi = 0 To g_nodes(pSig).childCount - 1 Do
          Dim pp As Integer = g_kids(g_nodes(pSig).firstChild + pi)
          Dim ap As Integer = g_kids(g_nodes(aSig).firstChild + pi)
          Dim apTy As GmType = GmNodeToType(ap)
          GmUnifyType(genStart, genCount, g_nodes(pp).tyKind, g_nodes(pp).tyInnerKind, g_nodes(pp).tyNamePos, g_nodes(pp).tyNameLen, g_nodes(pp).tyArgStart, g_nodes(pp).tyArgCount, g_nodes(pp).tyArrLen, apTy, -1, bound, boundTy)
        End For
        If (g_nodes(pSig).op = 0) And (g_nodes(pSig).left >= 0) Then
          Dim pr As Integer = g_nodes(pSig).left
          Dim arTy As GmType = GmFuncPtrRetType(aSig)
          GmUnifyType(genStart, genCount, g_nodes(pr).tyKind, g_nodes(pr).tyInnerKind, g_nodes(pr).tyNamePos, g_nodes(pr).tyNameLen, g_nodes(pr).tyArgStart, g_nodes(pr).tyArgCount, 0, arTy, -1, bound, boundTy)
        End If
      End If
    End If
    Return
  End If

  If patKind = TyTask Then
    If actTy.kind = TyTask Then
      If patInner = TyStruct Then
        Dim actInner As GmType With ( kind = actTy.innerKind, innerKind = TyNothing, arrLen = 0, namePos = actTy.namePos, nameLen = actTy.nameLen )
        GmUnifyType(genStart, genCount, TyStruct, TyNothing, patNPos, patNLen, patTaStart, patTaCount, 0, actInner, -1, bound, boundTy)
      Else
        If (patInner = TyFuncPtr) And (actTy.innerKind = TyFuncPtr) Then
          Dim actInner As GmType With ( kind = TyFuncPtr, innerKind = TyNothing, arrLen = 0, namePos = actTy.namePos, nameLen = 0 )
          GmUnifyType(genStart, genCount, TyFuncPtr, TyNothing, patNPos, 0, 0, 0, 0, actInner, -1, bound, boundTy)
        End If
      End If
    End If
    Return
  End If

  If patKind <> TyStruct Then
    Return
  End If

  If patTaCount = 0 Then
    Dim gpIdx As Integer = GmFindGenParamIdx(genStart, genCount, patNPos, patNLen)
    If gpIdx >= 0 Then
      Dim elemAct As GmType = actTy
      elemAct.arrLen = 0
      Dim prio As Integer = 2
      If (actExprNode >= 0) And (IsIntLitNode(actExprNode) Or IsFloatLitNode(actExprNode)) Then
        prio = 1
      End If
      If bound(gpIdx) = 0 Then
        bound(gpIdx) = prio
        boundTy(gpIdx) = elemAct
      Else
        If (bound(gpIdx) = 1) And (prio = 2) Then
          If (GmIsIntType(boundTy(gpIdx)) And GmIsIntType(elemAct)) Or (GmIsFloatType(boundTy(gpIdx)) And GmIsFloatType(elemAct)) Or GmTypesEqual(boundTy(gpIdx), elemAct) Then
            bound(gpIdx) = 2
            boundTy(gpIdx) = elemAct
          End If
        End If
      End If
    End If
    Return
  End If

  ' Generic struct/union pattern: S(Of P1, P2, ...) matched against concrete monomorphized S__Of_A1_And_A2_End
  If actTy.kind = TyStruct Then
    Dim sSpecIdx As Integer = GmFindStructSpecByName(actTy.namePos, actTy.nameLen)
    Dim tIdx As Integer = GmFindStructTmpl(patNPos, patNLen)
    If (sSpecIdx >= 0) And (tIdx >= 0) And (gm_structSpecs(sSpecIdx).tmplIdx = tIdx) And (gm_structSpecs(sSpecIdx).argCount = patTaCount) Then
      For i = 0 To patTaCount - 1 Do
        Dim tr As Integer = g_kids(patTaStart + i)
        Dim subAct As GmType = gm_specArgs(gm_structSpecs(sSpecIdx).argStart + i)
        GmUnifyType(genStart, genCount, g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount, 0, subAct, -1, bound, boundTy)
      End For
    End If
  End If
  If actTy.kind = TyUnion Then
    Dim uSpecIdx As Integer = GmFindUnionSpecByName(actTy.namePos, actTy.nameLen)
    Dim utIdx As Integer = GmFindUnionTmpl(patNPos, patNLen)
    If (uSpecIdx >= 0) And (utIdx >= 0) And (gm_unionSpecs(uSpecIdx).tmplIdx = utIdx) And (gm_unionSpecs(uSpecIdx).argCount = patTaCount) Then
      For i = 0 To patTaCount - 1 Do
        Dim tr As Integer = g_kids(patTaStart + i)
        Dim subAct As GmType = gm_specArgs(gm_unionSpecs(uSpecIdx).argStart + i)
        GmUnifyType(genStart, genCount, g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount, 0, subAct, -1, bound, boundTy)
      End For
    End If
  End If
End Sub
Public Function GmCopyNode(srcId As Integer) As Integer
  Dim dstId As Integer = g_nodeCount
  g_nodes(dstId) = g_nodes(srcId)
  g_nodeCount = g_nodeCount + 1
  Return dstId
End Function
Public Sub GmInstantiateStruct(tmplIdx As Integer, argTys() As GmType, argCnt, callerModId As Integer, ByRef outPos, outLen As Integer)
  Dim existing As Integer = GmFindStructSpec(tmplIdx, argTys, argCnt)
  If existing >= 0 Then
    outPos = gm_structSpecs(existing).mangledPos
    outLen = gm_structSpecs(existing).mangledLen
    Return
  End If
  If gm_depth >= 32 Then
    Printf(MSG_GM_MAX_DEPTH)
    gm_errCount = gm_errCount + 1
    outPos = gm_structTmpls(tmplIdx).namePos
    outLen = gm_structTmpls(tmplIdx).nameLen
    Return
  End If
  If gm_structSpecCount >= 512 Then
    Printf(MSG_GM_MAX_SPECS)
    gm_errCount = gm_errCount + 1
    outPos = gm_structTmpls(tmplIdx).namePos
    outLen = gm_structTmpls(tmplIdx).nameLen
    Return
  End If

  Dim tmpl As GmStructTmpl = gm_structTmpls(tmplIdx)
  Dim mPos = 0, mLen = 0 As Integer
  GmMangleName(tmpl.namePos, tmpl.nameLen, argTys, argCnt, ByRef mPos, ByRef mLen)
  outPos = mPos
  outLen = mLen

  ' Pre-register specialization before cloning fields (supports self-reference via Pointer)
  Dim aStart As Integer = gm_specArgCount
  For i = 0 To argCnt - 1 Do
    gm_specArgs(gm_specArgCount) = argTys(i)
    gm_specArgCount = gm_specArgCount + 1
  End For
  Dim specIdx As Integer = gm_structSpecCount
  gm_structSpecs(specIdx) = GmStructSpec With (
    tmplIdx = tmplIdx,
    argStart = aStart,
    argCount = argCnt,
    mangledPos = mPos,
    mangledLen = mLen,
    defNodeId = -1
  )
  gm_structSpecCount = gm_structSpecCount + 1

  ' Pre-register concrete struct header
  Dim cStructIdx As Integer = gm_cStructCount
  gm_cStructs(cStructIdx) = GmConcreteStruct With (
    namePos = mPos,
    nameLen = mLen,
    fieldStart = 0,
    fieldCount = 0,
    isPrivate = tmpl.isPrivate,
    modId = tmpl.modId,
    nodeId = -1
  )
  gm_cStructCount = gm_cStructCount + 1

  ' Push isolated substitution frame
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
  Dim fc As Integer = g_nodes(srcDef).childCount
  Dim savedSp As Integer = gm_kidSp
  For i = 0 To fc - 1 Do
    Dim srcF As Integer = g_kids(g_nodes(srcDef).firstChild + i)
    Dim newF As Integer = GmCopyNode(srcF)
    GmApplyResolvedType(newF)
    gm_kidStack(gm_kidSp) = newF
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
    .childCount = fc
  End With
  Dim fStart As Integer = gm_cFieldCount
  For i = 0 To fc - 1 Do
    Dim fnId As Integer = gm_kidStack(savedSp + i)
    PushKid(fnId)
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
  gm_kidSp = savedSp

  gm_cStructs(cStructIdx).fieldStart = fStart
  gm_cStructs(cStructIdx).fieldCount = fc
  gm_cStructs(cStructIdx).nodeId = newDef
  gm_structSpecs(specIdx).defNodeId = newDef

  gm_newDefs(gm_newDefCount) = newDef
  gm_newDefCount = gm_newDefCount + 1

  gm_depth = gm_depth - 1
  gm_curModId = savedMod
  gm_altModId = savedAlt
  gm_substCount = savedSubstCount
  gm_substBase = savedSubstBase
End Sub
