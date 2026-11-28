Public Structure GmType
  Dim kind, innerKind, arrLen, namePos, nameLen As Integer
End Structure
Structure GmStructTmpl
  Dim nodeId, namePos, nameLen, genStart, genCount, isPrivate, modId As Integer
End Structure
Structure GmFuncTmpl
  Dim nodeId, namePos, nameLen, genStart, genCount, isPrivate, isAsync, modId As Integer
End Structure
Structure GmOpTmpl
  Dim nodeId, opTok, genStart, genCount, isPrivate, modId As Integer
End Structure
Structure GmStructSpec
  Dim tmplIdx, argStart, argCount, mangledPos, mangledLen, defNodeId As Integer
End Structure
Structure GmFuncSpec
  Dim tmplIdx, argStart, argCount, mangledPos, mangledLen, defNodeId As Integer
End Structure
Structure GmOpSpec
  Dim tmplIdx, argStart, argCount, defNodeId As Integer
End Structure
Structure GmUnionTmpl
  Dim nodeId, namePos, nameLen, genStart, genCount, isPrivate, modId As Integer
End Structure
Structure GmUnionSpec
  Dim tmplIdx, argStart, argCount, mangledPos, mangledLen, defNodeId As Integer
End Structure
Structure GmConcreteUnion
  Dim namePos, nameLen, varStart, varCount, isPrivate, modId, nodeId As Integer
End Structure
Structure GmVariantInfo
  Dim namePos, nameLen, fieldStart, fieldCount As Integer
End Structure
Structure GmEnumInfo
  Dim namePos, nameLen, isPrivate, modId As Integer
End Structure
Structure GmConcreteStruct
  Dim namePos, nameLen, fieldStart, fieldCount, isPrivate, modId, nodeId As Integer
End Structure
Structure GmFieldInfo
  Dim namePos, nameLen As Integer, ty As GmType
End Structure
Structure GmGlobalInfo
  Dim namePos, nameLen, isPrivate, modId As Integer, ty As GmType
End Structure
Structure GmFuncInfo
  Dim namePos, nameLen, isPrivate, isAsync, modId, nodeId As Integer, retTy As GmType
End Structure
Structure GmOpInfo
  Dim opTok, isPrivate, modId, paramCount As Integer
  Dim p0, p1, retTy As GmType
End Structure
Structure GmLocalSym
  Dim namePos, nameLen As Integer, ty As GmType
End Structure
Structure GmSubstEntry
  Dim namePos, nameLen As Integer, ty As GmType
End Structure
Public Static gm_structTmpls() As GmStructTmpl, gm_funcTmpls() As GmFuncTmpl, gm_opTmpls() As GmOpTmpl, gm_unionTmpls() As GmUnionTmpl
Public Static gm_structSpecs() As GmStructSpec, gm_funcSpecs() As GmFuncSpec, gm_opSpecs() As GmOpSpec, gm_unionSpecs() As GmUnionSpec
Public Static gm_specArgs() As GmType
Public Static gm_enums() As GmEnumInfo, gm_cStructs() As GmConcreteStruct, gm_cFields() As GmFieldInfo
Public Static gm_cUnions() As GmConcreteUnion, gm_cVars() As GmVariantInfo
Public Static gm_globals() As GmGlobalInfo, gm_cFuncs() As GmFuncInfo, gm_cOps() As GmOpInfo
Public Static gm_locals() As GmLocalSym, gm_subst() As GmSubstEntry
Public Static gm_withTys(64) As GmType
Public Static gm_kidStack() As Integer, gm_newDefs() As Integer
Public Static gm_structTmplCount, gm_funcTmplCount, gm_opTmplCount, gm_unionTmplCount As Integer = 0
Public Static gm_structSpecCount, gm_funcSpecCount, gm_opSpecCount, gm_unionSpecCount, gm_specArgCount As Integer = 0
Public Static gm_enumCount, gm_cStructCount, gm_cFieldCount, gm_cUnionCount, gm_cVarCount, gm_globalCount, gm_cFuncCount, gm_cOpCount As Integer = 0
Public Static gm_localBase, gm_localCount, gm_substBase, gm_substCount, gm_withBase, gm_withDepth As Integer = 0
Public Static gm_kidSp, gm_newDefCount, gm_depth, gm_curModId, gm_errCount As Integer = 0
Public Static gm_altModId As Integer = -1
Public Sub GmPrintSlice(pos, slen As Integer)
  For i = 0 To slen - 1 Do
    Dim ch As Integer = g_srcPool(pos + i)
    Printf("%c", ch)
  End For
End Sub
Public Function GmMakePrim(k As Integer) As GmType
  Dim t As GmType With ( kind = k, innerKind = TyNothing, arrLen = 0, namePos = 0, nameLen = 0 )
  Return t
End Function
Public Function GmNodeToType(nodeId As Integer) As GmType
  Dim t As GmType With (
    kind = g_nodes(nodeId).tyKind,
    innerKind = g_nodes(nodeId).tyInnerKind,
    arrLen = g_nodes(nodeId).tyArrLen,
    namePos = g_nodes(nodeId).tyNamePos,
    nameLen = g_nodes(nodeId).tyNameLen
  )
  If t.kind = TyStruct Then
    If GmFindEnum(t.namePos, t.nameLen) >= 0 Then
      t.kind = TyEnum
    Else
      If GmFindConcreteUnion(t.namePos, t.nameLen) >= 0 Then
        t.kind = TyUnion
      End If
    End If
  Else
    If (t.kind = TyTask) And (t.innerKind = TyStruct) Then
      If GmFindEnum(t.namePos, t.nameLen) >= 0 Then
        t.innerKind = TyEnum
      Else
        If GmFindConcreteUnion(t.namePos, t.nameLen) >= 0 Then
          t.innerKind = TyUnion
        End If
      End If
    End If
  End If
  Return t
End Function
Public Function GmFuncPtrRetType(sigId As Integer) As GmType
  If (sigId < 0) Or (g_nodes(sigId).kind <> NdFuncPtrType) Then
    Return GmMakePrim(TyInt)
  End If
  If (g_nodes(sigId).op = 1) Or (g_nodes(sigId).left < 0) Then
    Return GmMakePrim(TyNothing)
  End If
  Return GmNodeToType(g_nodes(sigId).left)
End Function
Public Function GmFuncPtrSigsEqual(sig1, sig2 As Integer) As Boolean
  If sig1 = sig2 Then
    Return True
  End If
  If (sig1 < 0) Or (sig2 < 0) Then
    Return False
  End If
  If (g_nodes(sig1).kind <> NdFuncPtrType) Or (g_nodes(sig2).kind <> NdFuncPtrType) Then
    Return False
  End If
  If (g_nodes(sig1).op <> g_nodes(sig2).op) Or (g_nodes(sig1).childCount <> g_nodes(sig2).childCount) Then
    Return False
  End If
  If g_nodes(sig1).op = 0 Then
    If Not GmTypesEqual(GmFuncPtrRetType(sig1), GmFuncPtrRetType(sig2)) Then
      Return False
    End If
  End If
  For i = 0 To g_nodes(sig1).childCount - 1 Do
    Dim p1 As Integer = g_kids(g_nodes(sig1).firstChild + i)
    Dim p2 As Integer = g_kids(g_nodes(sig2).firstChild + i)
    If g_nodes(p1).op <> g_nodes(p2).op Then
      Return False
    End If
    If Not GmTypesEqual(GmNodeToType(p1), GmNodeToType(p2)) Then
      Return False
    End If
  End For
  Return True
End Function
Public Function GmTypesEqual(a As GmType, b As GmType) As Boolean
  If (a.kind <> b.kind) Or (a.arrLen <> b.arrLen) Then
    Return False
  End If
  If (a.kind = TyStruct) Or (a.kind = TyEnum) Or (a.kind = TyUnion) Then
    Return SlicesEqual(a.namePos, a.nameLen, b.namePos, b.nameLen)
  End If
  If a.kind = TyFuncPtr Then
    Return GmFuncPtrSigsEqual(a.namePos, b.namePos)
  End If
  If a.kind = TyTask Then
    If a.innerKind <> b.innerKind Then
      Return False
    End If
    If (a.innerKind = TyStruct) Or (a.innerKind = TyEnum) Or (a.innerKind = TyUnion) Then
      Return SlicesEqual(a.namePos, a.nameLen, b.namePos, b.nameLen)
    End If
    If a.innerKind = TyFuncPtr Then
      Return GmFuncPtrSigsEqual(a.namePos, b.namePos)
    End If
    Return True
  End If
  Return True
End Function
Public Function GmIsIntType(t As GmType) As Boolean
  If t.arrLen <> 0 Then
    Return False
  End If
  Return (t.kind = TyByte) Or (t.kind = TyShort) Or (t.kind = TyInt) Or (t.kind = TyLong) Or (t.kind = TyEnum)
End Function
Public Function GmIsFloatType(t As GmType) As Boolean
  If t.arrLen <> 0 Then
    Return False
  End If
  Return (t.kind = TySingle) Or (t.kind = TyDouble)
End Function
Public Function GmIsIntLitNode(id As Integer) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdIntLit Then
    Return True
  End If
  If (k = NdNeg) And (g_nodes(id).left >= 0) Then
    Return g_nodes(g_nodes(id).left).kind = NdIntLit
  End If
  Return False
End Function
Public Function GmIsFloatLitNode(id As Integer) As Boolean
  If id < 0 Then
    Return False
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdFloatLit Then
    Return True
  End If
  If (k = NdNeg) And (g_nodes(id).left >= 0) Then
    Return g_nodes(g_nodes(id).left).kind = NdFloatLit
  End If
  Return False
End Function
Public Sub GmAppendStr(lit As Pointer, litLen As Integer)
  For i = 0 To litLen - 1 Do
    If g_srcPoolLen < (g_srcPoolCap - 1) Then
      g_srcPool(g_srcPoolLen) = lit(i)
      g_srcPoolLen = g_srcPoolLen + 1
    End If
  End For
End Sub
Public Sub GmAppendSlice(pos, slen As Integer)
  For i = 0 To slen - 1 Do
    If g_srcPoolLen < (g_srcPoolCap - 1) Then
      g_srcPool(g_srcPoolLen) = g_srcPool(pos + i)
      g_srcPoolLen = g_srcPoolLen + 1
    End If
  End For
End Sub
Public Sub GmAppendTypeMangle(t As GmType)
  Match t.kind With
    Case TyNothing Then GmAppendStr("Nothing", 7)
    Case TyInt Then GmAppendStr("Integer", 7)
    Case TyByte Then GmAppendStr("Byte", 4)
    Case TyShort Then GmAppendStr("Short", 5)
    Case TyLong Then GmAppendStr("Long", 4)
    Case TySingle Then GmAppendStr("Single", 6)
    Case TyDouble Then GmAppendStr("Double", 6)
    Case TyBoolean Then GmAppendStr("Boolean", 7)
    Case TyPointer Then GmAppendStr("Pointer", 7)
    Case TyArena Then GmAppendStr("Arena", 5)
    Case TyStruct, TyEnum, TyUnion Then GmAppendSlice(t.namePos, t.nameLen)
    Case TyFuncPtr Then
      Dim sid As Integer = t.namePos
      If (sid >= 0) And (g_nodes(sid).kind = NdFuncPtrType) Then
        If g_nodes(sid).op = 1 Then
          GmAppendStr("Sp_", 3)
        Else
          GmAppendStr("Fp_", 3)
        End If
        For fi = 0 To g_nodes(sid).childCount - 1 Do
          If fi > 0 Then
            GmAppendStr("_", 1)
          End If
          Dim pn As Integer = g_kids(g_nodes(sid).firstChild + fi)
          If g_nodes(pn).op = 1 Then
            GmAppendStr("Ref_", 4)
          End If
          Dim pt As GmType = GmNodeToType(pn)
          If pt.arrLen < 0 Then
            GmAppendStr("Slc_", 4)
          Else
            If pt.arrLen > 0 Then
              GmAppendStr("Arr_", 4)
            End If
          End If
          GmAppendTypeMangle(pt)
        End For
        If g_nodes(sid).op = 0 Then
          GmAppendStr("_Ret_", 5)
          GmAppendTypeMangle(GmFuncPtrRetType(sid))
        End If
        GmAppendStr("_EndFp", 6)
      Else
        GmAppendStr("FuncPtr", 7)
      End If
    Case TyTask Then
      If t.innerKind = TyNothing Then
        GmAppendStr("Task", 4)
      Else
        GmAppendStr("Task_", 5)
        Dim innerT As GmType With ( kind = t.innerKind, innerKind = TyNothing, arrLen = 0, namePos = t.namePos, nameLen = t.nameLen )
        GmAppendTypeMangle(innerT)
      End If
    Case _ Then GmAppendStr("Unknown", 7)
  End Match
End Sub
Public Sub GmMangleName(basePos, baseLen As Integer, argTys() As GmType, argCnt As Integer, ByRef outPos, outLen As Integer)
  outPos = g_srcPoolLen
  GmAppendSlice(basePos, baseLen)
  GmAppendStr("__Of_", 5)
  For i = 0 To argCnt - 1 Do
    If i > 0 Then
      GmAppendStr("_And_", 5)
    End If
    GmAppendTypeMangle(argTys(i))
  End For
  GmAppendStr("_End", 4)
  outLen = g_srcPoolLen - outPos
End Sub
Public Function GmLookupSubst(pos, slen As Integer, ByRef outTy As GmType) As Boolean
  Dim i As Integer = gm_substCount - 1
  While i >= gm_substBase Do
    If SlicesEqual(gm_subst(i).namePos, gm_subst(i).nameLen, pos, slen) Then
      outTy = gm_subst(i).ty
      Return True
    End If
    i = i - 1
  End While
  Return False
End Function
Public Function GmFindStructTmpl(pos, slen As Integer) As Integer
  For i = 0 To gm_structTmplCount - 1 Do
    If (gm_structTmpls(i).isPrivate = 1) And ((gm_structTmpls(i).modId = gm_curModId) Or ((gm_altModId >= 0) And (gm_structTmpls(i).modId = gm_altModId))) And SlicesEqual(gm_structTmpls(i).namePos, gm_structTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_structTmplCount - 1 Do
    If (gm_structTmpls(i).isPrivate = 0) And SlicesEqual(gm_structTmpls(i).namePos, gm_structTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmHasPrivateStructTmplOther(pos, slen As Integer) As Boolean
  For i = 0 To gm_structTmplCount - 1 Do
    If (gm_structTmpls(i).isPrivate = 1) And (gm_structTmpls(i).modId <> gm_curModId) And SlicesEqual(gm_structTmpls(i).namePos, gm_structTmpls(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function GmFindFuncTmpl(pos, slen As Integer) As Integer
  For i = 0 To gm_funcTmplCount - 1 Do
    If (gm_funcTmpls(i).isPrivate = 1) And (gm_funcTmpls(i).modId = gm_curModId) And SlicesEqual(gm_funcTmpls(i).namePos, gm_funcTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_funcTmplCount - 1 Do
    If (gm_funcTmpls(i).isPrivate = 0) And SlicesEqual(gm_funcTmpls(i).namePos, gm_funcTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmHasPrivateFuncTmplOther(pos, slen As Integer) As Boolean
  For i = 0 To gm_funcTmplCount - 1 Do
    If (gm_funcTmpls(i).isPrivate = 1) And (gm_funcTmpls(i).modId <> gm_curModId) And SlicesEqual(gm_funcTmpls(i).namePos, gm_funcTmpls(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function GmFindEnum(pos, slen As Integer) As Integer
  For i = 0 To gm_enumCount - 1 Do
    If (gm_enums(i).isPrivate = 1) And ((gm_enums(i).modId = gm_curModId) Or ((gm_altModId >= 0) And (gm_enums(i).modId = gm_altModId))) And SlicesEqual(gm_enums(i).namePos, gm_enums(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_enumCount - 1 Do
    If (gm_enums(i).isPrivate = 0) And SlicesEqual(gm_enums(i).namePos, gm_enums(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindConcreteStruct(pos, slen As Integer) As Integer
  For i = 0 To gm_cStructCount - 1 Do
    If (gm_cStructs(i).isPrivate = 1) And ((gm_cStructs(i).modId = gm_curModId) Or ((gm_altModId >= 0) And (gm_cStructs(i).modId = gm_altModId))) And SlicesEqual(gm_cStructs(i).namePos, gm_cStructs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_cStructCount - 1 Do
    If (gm_cStructs(i).isPrivate = 0) And SlicesEqual(gm_cStructs(i).namePos, gm_cStructs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindStructField(sIdx, pos, slen As Integer, ByRef outTy As GmType) As Integer
  Dim st = gm_cStructs(sIdx).fieldStart, cnt = gm_cStructs(sIdx).fieldCount As Integer
  For i = 0 To cnt - 1 Do
    If SlicesEqual(gm_cFields(st + i).namePos, gm_cFields(st + i).nameLen, pos, slen) Then
      outTy = gm_cFields(st + i).ty
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindGlobal(pos, slen As Integer) As Integer
  For i = 0 To gm_globalCount - 1 Do
    If (gm_globals(i).isPrivate = 1) And (gm_globals(i).modId = gm_curModId) And SlicesEqual(gm_globals(i).namePos, gm_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_globalCount - 1 Do
    If (gm_globals(i).isPrivate = 0) And SlicesEqual(gm_globals(i).namePos, gm_globals(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindConcreteFunc(pos, slen As Integer) As Integer
  For i = 0 To gm_cFuncCount - 1 Do
    If (gm_cFuncs(i).isPrivate = 1) And (gm_cFuncs(i).modId = gm_curModId) And SlicesEqual(gm_cFuncs(i).namePos, gm_cFuncs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_cFuncCount - 1 Do
    If (gm_cFuncs(i).isPrivate = 0) And SlicesEqual(gm_cFuncs(i).namePos, gm_cFuncs(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindLocal(pos, slen As Integer) As Integer
  Dim i As Integer = gm_localCount - 1
  While i >= gm_localBase Do
    If SlicesEqual(gm_locals(i).namePos, gm_locals(i).nameLen, pos, slen) Then
      Return i
    End If
    i = i - 1
  End While
  Return -1
End Function
Public Function GmLookupVar(pos, slen As Integer, ByRef outTy As GmType) As Boolean
  Dim li As Integer = GmFindLocal(pos, slen)
  If li >= 0 Then
    outTy = gm_locals(li).ty
    Return True
  End If
  Dim gi As Integer = GmFindGlobal(pos, slen)
  If gi >= 0 Then
    outTy = gm_globals(gi).ty
    Return True
  End If
  Return False
End Function
Public Function GmFindUnionTmpl(pos, slen As Integer) As Integer
  For i = 0 To gm_unionTmplCount - 1 Do
    If (gm_unionTmpls(i).isPrivate = 1) And ((gm_unionTmpls(i).modId = gm_curModId) Or ((gm_altModId >= 0) And (gm_unionTmpls(i).modId = gm_altModId))) And SlicesEqual(gm_unionTmpls(i).namePos, gm_unionTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_unionTmplCount - 1 Do
    If (gm_unionTmpls(i).isPrivate = 0) And SlicesEqual(gm_unionTmpls(i).namePos, gm_unionTmpls(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmHasPrivateUnionTmplOther(pos, slen As Integer) As Boolean
  For i = 0 To gm_unionTmplCount - 1 Do
    If (gm_unionTmpls(i).isPrivate = 1) And (gm_unionTmpls(i).modId <> gm_curModId) And SlicesEqual(gm_unionTmpls(i).namePos, gm_unionTmpls(i).nameLen, pos, slen) Then
      Return True
    End If
  End For
  Return False
End Function
Public Function GmFindConcreteUnion(pos, slen As Integer) As Integer
  For i = 0 To gm_cUnionCount - 1 Do
    If (gm_cUnions(i).isPrivate = 1) And ((gm_cUnions(i).modId = gm_curModId) Or ((gm_altModId >= 0) And (gm_cUnions(i).modId = gm_altModId))) And SlicesEqual(gm_cUnions(i).namePos, gm_cUnions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  For i = 0 To gm_cUnionCount - 1 Do
    If (gm_cUnions(i).isPrivate = 0) And SlicesEqual(gm_cUnions(i).namePos, gm_cUnions(i).nameLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindUnionVariant(uIdx, vPos, vLen As Integer) As Integer
  Dim st = gm_cUnions(uIdx).varStart, cnt = gm_cUnions(uIdx).varCount As Integer
  For i = 0 To cnt - 1 Do
    If SlicesEqual(gm_cVars(st + i).namePos, gm_cVars(st + i).nameLen, vPos, vLen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindUnqualUnionVariant(vPos, vLen As Integer, ByRef outUIdx, outVIdx As Integer) As Integer
  Dim matches As Integer = 0
  For i = 0 To gm_cUnionCount - 1 Do
    If (gm_cUnions(i).isPrivate = 0) Or (gm_cUnions(i).modId = gm_curModId) Then
      Dim vi As Integer = GmFindUnionVariant(i, vPos, vLen)
      If vi >= 0 Then
        outUIdx = i
        outVIdx = vi
        matches = matches + 1
      End If
    End If
  End For
  Return matches
End Function
Public Function GmFindUnionSpec(tmplIdx As Integer, argTys() As GmType, argCnt As Integer) As Integer
  For i = 0 To gm_unionSpecCount - 1 Do
    If (gm_unionSpecs(i).tmplIdx = tmplIdx) And (gm_unionSpecs(i).argCount = argCnt) Then
      Dim ok As Boolean = True
      For k = 0 To argCnt - 1 Do
        If Not GmTypesEqual(gm_specArgs(gm_unionSpecs(i).argStart + k), argTys(k)) Then
          ok = False
        End If
      End For
      If ok Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function GmFindUnionSpecByName(pos, slen As Integer) As Integer
  For i = 0 To gm_unionSpecCount - 1 Do
    If SlicesEqual(gm_unionSpecs(i).mangledPos, gm_unionSpecs(i).mangledLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindStructSpec(tmplIdx As Integer, argTys() As GmType, argCnt As Integer) As Integer
  For i = 0 To gm_structSpecCount - 1 Do
    If (gm_structSpecs(i).tmplIdx = tmplIdx) And (gm_structSpecs(i).argCount = argCnt) Then
      Dim ok As Boolean = True
      For k = 0 To argCnt - 1 Do
        If Not GmTypesEqual(gm_specArgs(gm_structSpecs(i).argStart + k), argTys(k)) Then
          ok = False
        End If
      End For
      If ok Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function GmFindStructSpecByName(pos, slen As Integer) As Integer
  For i = 0 To gm_structSpecCount - 1 Do
    If SlicesEqual(gm_structSpecs(i).mangledPos, gm_structSpecs(i).mangledLen, pos, slen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function GmFindFuncSpec(tmplIdx As Integer, argTys() As GmType, argCnt As Integer) As Integer
  For i = 0 To gm_funcSpecCount - 1 Do
    If (gm_funcSpecs(i).tmplIdx = tmplIdx) And (gm_funcSpecs(i).argCount = argCnt) Then
      Dim ok As Boolean = True
      For k = 0 To argCnt - 1 Do
        If Not GmTypesEqual(gm_specArgs(gm_funcSpecs(i).argStart + k), argTys(k)) Then
          ok = False
        End If
      End For
      If ok Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function GmFindOpSpec(tmplIdx As Integer, argTys() As GmType, argCnt As Integer) As Integer
  For i = 0 To gm_opSpecCount - 1 Do
    If (gm_opSpecs(i).tmplIdx = tmplIdx) And (gm_opSpecs(i).argCount = argCnt) Then
      Dim ok As Boolean = True
      For k = 0 To argCnt - 1 Do
        If Not GmTypesEqual(gm_specArgs(gm_opSpecs(i).argStart + k), argTys(k)) Then
          ok = False
        End If
      End For
      If ok Then
        Return i
      End If
    End If
  End For
  Return -1
End Function
Public Function GmFindConcreteBinOp(opTok As Integer, t1 As GmType, e1 As Integer, t2 As GmType, e2 As Integer) As Integer
  For i = 0 To gm_cOpCount - 1 Do
    If (gm_cOps(i).opTok = opTok) And (gm_cOps(i).paramCount = 2) Then
      If (gm_cOps(i).isPrivate = 0) Or (gm_cOps(i).modId = gm_curModId) Then
        Dim m1 As Boolean = GmTypesEqual(gm_cOps(i).p0, t1) Or (GmIsIntType(gm_cOps(i).p0) And GmIsIntLitNode(e1)) Or (GmIsFloatType(gm_cOps(i).p0) And GmIsFloatLitNode(e1))
        Dim m2 As Boolean = GmTypesEqual(gm_cOps(i).p1, t2) Or (GmIsIntType(gm_cOps(i).p1) And GmIsIntLitNode(e2)) Or (GmIsFloatType(gm_cOps(i).p1) And GmIsFloatLitNode(e2))
        If m1 And m2 Then
          Return i
        End If
      End If
    End If
  End For
  Return -1
End Function
