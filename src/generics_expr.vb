Public Function GmProcessExpr(srcId, doClone As Integer, ByRef outTy As GmType) As Integer
  If srcId < 0 Then
    outTy = GmMakePrim(TyInt)
    Return -1
  End If
  Dim id As Integer = srcId
  If doClone = 1 Then
    id = GmCopyNode(srcId)
  End If
  Dim k As Integer = g_nodes(id).kind

  If k = NdIntLit Then
    Dim v As Long = g_nodes(id).longVal
    If (v > 2147483647) Or (v < 0) Then
      outTy = GmMakePrim(TyLong)
    Else
      outTy = GmMakePrim(TyInt)
    End If
    Return id
  End If
  If k = NdFloatLit Then
    outTy = GmMakePrim(TyDouble)
    Return id
  End If
  If k = NdBoolLit Then
    outTy = GmMakePrim(TyBoolean)
    Return id
  End If
  If k = NdStrLit Then
    outTy = GmMakePrim(TyPointer)
    Return id
  End If
  If k = NdStrInterp Then
    Dim cnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To cnt - 1 Do
        Dim chTy As GmType
        gm_kidStack(gm_kidSp) = GmProcessExpr(g_kids(g_nodes(srcId).firstChild + i), 1, ByRef chTy)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To cnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To cnt - 1 Do
        Dim chTy As GmType
        g_kids(g_nodes(id).firstChild + i) = GmProcessExpr(g_kids(g_nodes(id).firstChild + i), 0, ByRef chTy)
      End For
    End If
    outTy = GmMakePrim(TyPointer)
    Return id
  End If
  If k = NdWithTarget Then
    If gm_withDepth > gm_withBase Then
      outTy = gm_withTys(gm_withDepth - 1)
    Else
      outTy = GmMakePrim(TyInt)
    End If
    Return id
  End If
  If k = NdVar Then
    Dim nPos = g_nodes(id).intVal, nLen = g_nodes(id).lenVal As Integer
    If g_nodes(id).tyArgCount > 0 Then
      Dim taCnt As Integer = g_nodes(id).tyArgCount
      Dim argTys(16) As GmType
      For i = 0 To taCnt - 1 Do
        Dim tr As Integer = g_kids(g_nodes(id).tyArgStart + i)
        argTys(i) = GmResolveTypeSpec(g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, 0, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount)
      End For
      Dim ftIdx As Integer = GmFindFuncTmpl(nPos, nLen)
      If ftIdx < 0 Then
        If GmHasPrivateFuncTmplOther(nPos, nLen) Then
          Printf("Generic Error: Cannot instantiate Private generic function '")
          PrintSlice(nPos, nLen)
          Printf("' from included module (mark it Internal to share across files)\n")
        Else
          Printf("Generic Error: Unknown generic function '")
          PrintSlice(nPos, nLen)
          Printf("'\n")
        End If
        gm_errCount = gm_errCount + 1
      Else
        If gm_funcTmpls(ftIdx).genCount <> taCnt Then
          Printf("Generic Error: Function '")
          PrintSlice(nPos, nLen)
          Printf("' expects %d type argument(s), got %d\n", gm_funcTmpls(ftIdx).genCount, taCnt)
          gm_errCount = gm_errCount + 1
        Else
          Dim mPos = 0, mLen = 0 As Integer
          GmInstantiateFunc(ftIdx, argTys, taCnt, gm_curModId, ByRef mPos, ByRef mLen)
          g_nodes(id).intVal = mPos
          g_nodes(id).lenVal = mLen
        End If
      End If
      g_nodes(id).tyArgStart = 0
      g_nodes(id).tyArgCount = 0
      outTy = GmMakePrim(TyPointer)
      Return id
    End If
    Dim vTy As GmType
    If GmLookupVar(nPos, nLen, ByRef vTy) Then
      outTy = vTy
      Return id
    End If
    If GmFindEnum(nPos, nLen) >= 0 Then
      outTy = GmType With ( kind = TyEnum, innerKind = TyNothing, arrLen = 0, namePos = nPos, nameLen = nLen )
      Return id
    End If
    Dim uuIdx = -1, uvIdx = -1 As Integer
    If GmFindUnqualUnionVariant(nPos, nLen, ByRef uuIdx, ByRef uvIdx) = 1 Then
      outTy = GmType With ( kind = TyUnion, innerKind = TyNothing, arrLen = 0, namePos = gm_cUnions(uuIdx).namePos, nameLen = gm_cUnions(uuIdx).nameLen )
      Return id
    End If
    outTy = GmMakePrim(TyInt)
    Return id
  End If
  If (k = NdNeg) Or (k = NdNot) Then
    Dim inTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef inTy)
    If (inTy.arrLen = 0) And ((inTy.kind = TyStruct) Or (inTy.kind = TyUnion)) Then
      Dim opTok As Integer = TkMinus
      If k = NdNot Then
        opTok = TkNot
      End If
      Dim coi As Integer = GmFindConcreteUnaryOp(opTok, inTy)
      If coi >= 0 Then
        outTy = gm_cOps(coi).retTy
        Return id
      End If
      Dim opRet As GmType
      If GmTryMatchGenericUnaryOp(opTok, inTy, g_nodes(id).left, ByRef opRet) Then
        outTy = opRet
        Return id
      End If
    End If
    outTy = inTy
    Return id
  End If
  If k = NdBinOp Then
    Dim t1 = GmMakePrim(TyInt), t2 = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef t1)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef t2)
    Dim op As Integer = g_nodes(id).op
    Dim hasStruct As Boolean = ((t1.arrLen = 0) And ((t1.kind = TyStruct) Or (t1.kind = TyUnion))) Or ((t2.arrLen = 0) And ((t2.kind = TyStruct) Or (t2.kind = TyUnion)))
    If hasStruct Then
      Dim coi As Integer = GmFindConcreteBinOp(op, t1, g_nodes(id).left, t2, g_nodes(id).right)
      If coi >= 0 Then
        outTy = gm_cOps(coi).retTy
        Return id
      End If
      Dim opRet As GmType
      If GmTryMatchGenericBinOp(op, t1, g_nodes(id).left, t2, g_nodes(id).right, ByRef opRet) Then
        outTy = opRet
        Return id
      End If
      outTy = t1
      Return id
    End If
    If (op = TkAmp) Or ((op = TkPlus) And (((t1.arrLen = 0) And (t1.kind = TyPointer)) Or ((t1.arrLen <> 0) And (t1.kind = TyByte)))) Then
      outTy = GmMakePrim(TyPointer)
      Return id
    End If
    If (op = TkEq) Or (op = TkNeq) Or (op = TkLt) Or (op = TkGt) Or (op = TkLe) Or (op = TkGe) Then
      outTy = GmMakePrim(TyBoolean)
      Return id
    End If
    If GmIsIntType(t2) And IsIntLitNode(g_nodes(id).left) Then
      outTy = t2
      Return id
    End If
    If GmIsFloatType(t2) And IsFloatLitNode(g_nodes(id).left) Then
      outTy = t2
      Return id
    End If
    outTy = t1
    Return id
  End If
  If k = NdFieldAccess Then
    Dim baseNode As Integer = g_nodes(id).left
    If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
      Dim bPos = g_nodes(baseNode).intVal, bLen = g_nodes(baseNode).lenVal As Integer
      If g_nodes(baseNode).tyArgCount > 0 Then
        Dim newBase As Integer = baseNode
        If doClone = 1 Then
          newBase = GmCopyNode(baseNode)
        End If
        Dim uRes As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, bPos, bLen, g_nodes(baseNode).tyArgStart, g_nodes(baseNode).tyArgCount)
        g_nodes(newBase).intVal = uRes.namePos
        g_nodes(newBase).lenVal = uRes.nameLen
        g_nodes(newBase).tyArgStart = 0
        g_nodes(newBase).tyArgCount = 0
        g_nodes(id).left = newBase
        outTy = uRes
        Return id
      End If
      Dim subTy As GmType
      If GmLookupSubst(bPos, bLen, ByRef subTy) And (subTy.kind = TyUnion) Then
        Dim newBase As Integer = baseNode
        If doClone = 1 Then
          newBase = GmCopyNode(baseNode)
        End If
        g_nodes(newBase).intVal = subTy.namePos
        g_nodes(newBase).lenVal = subTy.nameLen
        g_nodes(id).left = newBase
        outTy = subTy
        Return id
      End If
      Dim dummyVarTy As GmType
      If (Not GmLookupVar(bPos, bLen, ByRef dummyVarTy)) And (GmFindConcreteUnion(bPos, bLen) >= 0) Then
        If doClone = 1 Then
          g_nodes(id).left = GmCopyNode(baseNode)
        End If
        outTy = GmType With ( kind = TyUnion, innerKind = TyNothing, arrLen = 0, namePos = bPos, nameLen = bLen )
        Return id
      End If
    End If
    Dim baseTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef baseTy)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyStruct) Then
      Dim sIdx As Integer = GmFindConcreteStruct(baseTy.namePos, baseTy.nameLen)
      If sIdx >= 0 Then
        Dim fTy As GmType
        If GmFindStructField(sIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy) >= 0 Then
          outTy = fTy
          Return id
        End If
      End If
    End If
    outTy = GmMakePrim(TyInt)
    Return id
  End If
  If k = NdIndexAccess Then
    Dim faNode As Integer = g_nodes(id).left
    If (faNode >= 0) And (g_nodes(faNode).kind = NdFieldAccess) Then
      Dim baseVar As Integer = g_nodes(faNode).left
      If (baseVar >= 0) And (g_nodes(baseVar).kind = NdVar) Then
        Dim bPos = g_nodes(baseVar).intVal, bLen = g_nodes(baseVar).lenVal As Integer
        Dim dummyVarTy As GmType
        Dim subTy As GmType
        Dim isSubstU As Boolean = GmLookupSubst(bPos, bLen, ByRef subTy) And (subTy.kind = TyUnion)
        Dim isConcU As Boolean = (Not GmLookupVar(bPos, bLen, ByRef dummyVarTy)) And (GmFindConcreteUnion(bPos, bLen) >= 0)
        If isSubstU Or isConcU Then
          Dim argTy As GmType
          g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef argTy)
          Dim newFa As Integer = faNode
          Dim newBase As Integer = baseVar
          If doClone = 1 Then
            newFa = GmCopyNode(faNode)
            newBase = GmCopyNode(baseVar)
            g_nodes(newFa).left = newBase
            g_nodes(id).left = newFa
          End If
          If isSubstU Then
            g_nodes(newBase).intVal = subTy.namePos
            g_nodes(newBase).lenVal = subTy.nameLen
            outTy = subTy
          Else
            outTy = GmType With ( kind = TyUnion, innerKind = TyNothing, arrLen = 0, namePos = bPos, nameLen = bLen )
          End If
          Return id
        End If
      End If
    End If
    Dim baseTy = GmMakePrim(TyInt), idxTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef baseTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef idxTy)
    If baseTy.arrLen <> 0 Then
      outTy = baseTy
      outTy.arrLen = 0
    Else
      If baseTy.kind = TyFuncPtr Then
        outTy = GmFuncPtrRetType(baseTy.namePos)
      Else
        outTy = GmMakePrim(TyByte)
      End If
    End If
    Return id
  End If
  If k = NdIndirectCall Then
    Dim cTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef cTy)
    Dim aCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To aCnt - 1 Do
        Dim srcA As Integer = g_kids(g_nodes(srcId).firstChild + i)
        Dim newA As Integer = GmCopyNode(srcA)
        Dim aTy As GmType
        g_nodes(newA).left = GmProcessExpr(g_nodes(srcA).left, 1, ByRef aTy)
        gm_kidStack(gm_kidSp) = newA
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To aCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To aCnt - 1 Do
        Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
        Dim aTy As GmType
        g_nodes(aNode).left = GmProcessExpr(g_nodes(aNode).left, 0, ByRef aTy)
      End For
    End If
    If (cTy.arrLen = 0) And (cTy.kind = TyFuncPtr) Then
      outTy = GmFuncPtrRetType(cTy.namePos)
    Else
      outTy = GmMakePrim(TyInt)
    End If
    Return id
  End If
  If k = NdUnionInit Then
    Dim aCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To aCnt - 1 Do
        Dim aTy As GmType
        gm_kidStack(gm_kidSp) = GmProcessExpr(g_kids(g_nodes(srcId).firstChild + i), 1, ByRef aTy)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To aCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To aCnt - 1 Do
        Dim aTy As GmType
        g_kids(g_nodes(id).firstChild + i) = GmProcessExpr(g_kids(g_nodes(id).firstChild + i), 0, ByRef aTy)
      End For
    End If
    Dim baseNode As Integer = g_nodes(id).left
    If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
      Dim bPos = g_nodes(baseNode).intVal, bLen = g_nodes(baseNode).lenVal As Integer
      Dim dummyVarTy As GmType
      Dim isVarShadow As Boolean = GmLookupVar(bPos, bLen, ByRef dummyVarTy)
      If (Not isVarShadow) And ((g_nodes(baseNode).tyArgCount > 0) Or (GmFindConcreteUnion(bPos, bLen) >= 0) Or (GmFindUnionTmpl(bPos, bLen) >= 0)) Then
        Dim newBase As Integer = baseNode
        If doClone = 1 Then
          newBase = GmCopyNode(baseNode)
          g_nodes(id).left = newBase
        End If
        If g_nodes(baseNode).tyArgCount > 0 Then
          Dim uRes As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, bPos, bLen, g_nodes(baseNode).tyArgStart, g_nodes(baseNode).tyArgCount)
          g_nodes(newBase).intVal = uRes.namePos
          g_nodes(newBase).lenVal = uRes.nameLen
          g_nodes(newBase).tyArgStart = 0
          g_nodes(newBase).tyArgCount = 0
          outTy = uRes
          Return id
        End If
        outTy = GmType With ( kind = TyUnion, innerKind = TyNothing, arrLen = 0, namePos = bPos, nameLen = bLen )
        Return id
      End If
      Dim subTy As GmType
      If (Not isVarShadow) And GmLookupSubst(bPos, bLen, ByRef subTy) Then
        Dim newBase As Integer = baseNode
        If doClone = 1 Then
          newBase = GmCopyNode(baseNode)
          g_nodes(id).left = newBase
        End If
        g_nodes(newBase).intVal = subTy.namePos
        g_nodes(newBase).lenVal = subTy.nameLen
        outTy = subTy
        Return id
      End If
    End If
    ' Indirect call on a struct field (e.g. obj.cb() or obj.cb(a, b) or .cb(a, b))
    Dim baseTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef baseTy)
    If (baseTy.arrLen = 0) And (baseTy.kind = TyStruct) Then
      Dim sIdx As Integer = GmFindConcreteStruct(baseTy.namePos, baseTy.nameLen)
      If sIdx >= 0 Then
        Dim fTy As GmType
        If GmFindStructField(sIdx, g_nodes(id).intVal, g_nodes(id).lenVal, ByRef fTy) >= 0 Then
          If (fTy.arrLen = 0) And (fTy.kind = TyFuncPtr) Then
            outTy = GmFuncPtrRetType(fTy.namePos)
            Return id
          End If
        End If
      End If
    End If
    outTy = GmMakePrim(TyInt)
    Return id
  End If
  If k = NdArrayLit Then
    Dim cnt As Integer = g_nodes(id).childCount
    Dim firstTy As GmType = GmMakePrim(TyInt)
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To cnt - 1 Do
        Dim eTy As GmType
        gm_kidStack(gm_kidSp) = GmProcessExpr(g_kids(g_nodes(srcId).firstChild + i), 1, ByRef eTy)
        If i = 0 Then
          firstTy = eTy
        End If
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To cnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To cnt - 1 Do
        Dim eTy As GmType
        g_kids(g_nodes(id).firstChild + i) = GmProcessExpr(g_kids(g_nodes(id).firstChild + i), 0, ByRef eTy)
        If i = 0 Then
          firstTy = eTy
        End If
      End For
    End If
    outTy = firstTy
    outTy.arrLen = cnt
    Return id
  End If
  If k = NdStructInit Then
    Dim cnt As Integer = g_nodes(id).childCount
    Dim fiTys(64) As GmType
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To cnt - 1 Do
        Dim srcFi As Integer = g_kids(g_nodes(srcId).firstChild + i)
        Dim newFi As Integer = GmCopyNode(srcFi)
        g_nodes(newFi).left = GmProcessExpr(g_nodes(srcFi).left, 1, ByRef fiTys(i))
        gm_kidStack(gm_kidSp) = newFi
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To cnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To cnt - 1 Do
        Dim fi As Integer = g_kids(g_nodes(id).firstChild + i)
        g_nodes(fi).left = GmProcessExpr(g_nodes(fi).left, 0, ByRef fiTys(i))
      End For
    End If

    Dim sPos = g_nodes(id).intVal, sLen = g_nodes(id).lenVal As Integer
    If g_nodes(id).tyArgCount > 0 Then
      Dim res As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, sPos, sLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
      g_nodes(id).intVal = res.namePos
      g_nodes(id).lenVal = res.nameLen
      g_nodes(id).tyArgStart = 0
      g_nodes(id).tyArgCount = 0
      outTy = res
      Return id
    End If
    Dim subTy As GmType
    If GmLookupSubst(sPos, sLen, ByRef subTy) Then
      g_nodes(id).intVal = subTy.namePos
      g_nodes(id).lenVal = subTy.nameLen
      outTy = subTy
      Return id
    End If
    ' Try inferring generic struct from named field initializers (e.g., Box With ( value = 42 ))
    Dim stIdx As Integer = GmFindStructTmpl(sPos, sLen)
    If (stIdx >= 0) And (GmFindConcreteStruct(sPos, sLen) < 0) Then
      Dim tmpl As GmStructTmpl = gm_structTmpls(stIdx)
      Dim bound(16) As Integer
      Dim boundTy(16) As GmType
      For bi = 0 To tmpl.genCount - 1 Do
        bound(bi) = 0
      End For
      Dim tFc As Integer = g_nodes(tmpl.nodeId).childCount
      For i = 0 To cnt - 1 Do
        Dim fi As Integer = g_kids(g_nodes(id).firstChild + i)
        For fj = 0 To tFc - 1 Do
          Dim fd As Integer = g_kids(g_nodes(tmpl.nodeId).firstChild + fj)
          If SlicesEqual(g_nodes(fd).intVal, g_nodes(fd).lenVal, g_nodes(fi).intVal, g_nodes(fi).lenVal) Then
            GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(fd).tyKind, g_nodes(fd).tyInnerKind, g_nodes(fd).tyNamePos, g_nodes(fd).tyNameLen, g_nodes(fd).tyArgStart, g_nodes(fd).tyArgCount, g_nodes(fd).tyArrLen, fiTys(i), g_nodes(fi).left, bound, boundTy)
          End If
        End For
      End For
      Dim allBound As Boolean = True
      For bi = 0 To tmpl.genCount - 1 Do
        If bound(bi) = 0 Then
          allBound = False
        End If
      End For
      If allBound Then
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateStruct(stIdx, boundTy, tmpl.genCount, gm_curModId, ByRef mPos, ByRef mLen)
        g_nodes(id).intVal = mPos
        g_nodes(id).lenVal = mLen
        outTy = GmType With ( kind = TyStruct, innerKind = TyNothing, arrLen = 0, namePos = mPos, nameLen = mLen )
        Return id
      End If
      Printf("Generic Error: Cannot infer type arguments for generic structure '")
      PrintSlice(sPos, sLen)
      Printf("'; specify explicit (Of ...)\n")
      gm_errCount = gm_errCount + 1
    End If
    outTy = GmType With ( kind = TyStruct, innerKind = TyNothing, arrLen = 0, namePos = sPos, nameLen = sLen )
    Return id
  End If
  If k = NdSizeOf Then
    GmApplyResolvedType(id)
    outTy = GmMakePrim(TyInt)
    Return id
  End If
  Return GmProcessExpr2(srcId, doClone, id, ByRef outTy)
End Function
Public Function GmProcessExpr2(srcId As Integer, doClone As Integer, id As Integer, ByRef outTy As GmType) As Integer
  Dim k As Integer = g_nodes(id).kind
  If k = NdCast Then
    Dim inTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef inTy)
    outTy = GmMakePrim(g_nodes(id).tyKind)
    Return id
  End If
  If k = NdArenaAlloc Then
    Dim aTy = GmMakePrim(TyArena), cTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef aTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef cTy)
    Dim eTy As GmType = GmApplyResolvedType(id)
    eTy.arrLen = -1
    outTy = eTy
    Return id
  End If
  If k = NdHeapAlloc Then
    Dim cTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef cTy)
    Dim eTy As GmType = GmApplyResolvedType(id)
    eTy.arrLen = -1
    outTy = eTy
    Return id
  End If
  If k = NdHeapRealloc Then
    Dim pTy = GmMakePrim(TyPointer), cTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef pTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef cTy)
    Dim eTy As GmType = GmApplyResolvedType(id)
    eTy.arrLen = -1
    outTy = eTy
    Return id
  End If
  If (k = NdVolatileLoad) Or (k = NdPtrRead) Then
    Dim aTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef aTy)
    outTy = GmApplyResolvedType(id)
    Return id
  End If
  If (k = NdVolatileStore) Or (k = NdPtrWrite) Then
    Dim aTy = GmMakePrim(TyPointer), vTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef aTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef vTy)
    GmApplyResolvedType(id)
    outTy = GmMakePrim(TyNothing)
    Return id
  End If
  If k = NdPtrAdd Then
    Dim pTy = GmMakePrim(TyPointer), oTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef pTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef oTy)
    outTy = GmMakePrim(TyPointer)
    Return id
  End If
  If k = NdAtomic Then
    Dim aop As Integer = g_nodes(id).op
    If aop = 6 Then
      outTy = GmMakePrim(TyNothing)
      Return id
    End If
    Dim aTy = GmMakePrim(TyPointer), vTy = GmMakePrim(TyInt), dTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef aTy)
    If g_nodes(id).right >= 0 Then
      g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef vTy)
    End If
    If g_nodes(id).third >= 0 Then
      g_nodes(id).third = GmProcessExpr(g_nodes(id).third, doClone, ByRef dTy)
    End If
    Dim tRes As GmType = GmApplyResolvedType(id)
    If aop = 1 Then
      outTy = GmMakePrim(TyNothing)
    Else
      If aop = 5 Then
        outTy = GmMakePrim(TyBoolean)
      Else
        outTy = tRes
      End If
    End If
    Return id
  End If
  If k = NdAddressOf Then
    Dim tTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef tTy)
    Dim tgt As Integer = g_nodes(id).left
    If (tgt >= 0) And (g_nodes(tgt).kind = NdVar) Then
      Dim vp = g_nodes(tgt).intVal, vl = g_nodes(tgt).lenVal As Integer
      Dim dummyVarTy As GmType
      If Not GmLookupVar(vp, vl, ByRef dummyVarTy) Then
        Dim cfIdx As Integer = GmFindConcreteFunc(vp, vl)
        If (cfIdx >= 0) And (gm_cFuncs(cfIdx).isAsync = 0) Then
          Dim sigId As Integer = GmMakeSigFromFuncNode(gm_cFuncs(cfIdx).nodeId)
          If sigId >= 0 Then
            outTy = GmType With ( kind = TyFuncPtr, innerKind = TyNothing, arrLen = 0, namePos = sigId, nameLen = 0 )
            Return id
          End If
        End If
      End If
    End If
    outTy = GmMakePrim(TyPointer)
    Return id
  End If
  If k = NdAwait Then
    Dim tTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef tTy)
    If tTy.kind = TyTask Then
      outTy = GmType With ( kind = tTy.innerKind, innerKind = TyNothing, arrLen = 0, namePos = tTy.namePos, nameLen = tTy.nameLen )
    Else
      outTy = GmMakePrim(TyInt)
    End If
    Return id
  End If
  If k = NdCall Then
    Dim aCnt As Integer = g_nodes(id).childCount
    Dim aTys(64) As GmType
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To aCnt - 1 Do
        Dim srcA As Integer = g_kids(g_nodes(srcId).firstChild + i)
        Dim newA As Integer = GmCopyNode(srcA)
        g_nodes(newA).left = GmProcessExpr(g_nodes(srcA).left, 1, ByRef aTys(i))
        gm_kidStack(gm_kidSp) = newA
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To aCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To aCnt - 1 Do
        Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
        g_nodes(aNode).left = GmProcessExpr(g_nodes(aNode).left, 0, ByRef aTys(i))
      End For
    End If

    Dim nPos = g_nodes(id).intVal, nLen = g_nodes(id).lenVal As Integer

    ' Case 1: Explicit generic arguments Name(Of T1, T2)(args...)
    If g_nodes(id).tyArgCount > 0 Then
      Dim taCnt As Integer = g_nodes(id).tyArgCount
      Dim argTys(16) As GmType
      For i = 0 To taCnt - 1 Do
        Dim tr As Integer = g_kids(g_nodes(id).tyArgStart + i)
        argTys(i) = GmResolveTypeSpec(g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, 0, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount)
      End For
      g_nodes(id).tyArgStart = 0
      g_nodes(id).tyArgCount = 0

      Dim stIdx As Integer = GmFindStructTmpl(nPos, nLen)
      If stIdx >= 0 Then
        If gm_structTmpls(stIdx).genCount <> taCnt Then
          Printf("Generic Error: Structure '")
          PrintSlice(nPos, nLen)
          Printf("' expects %d type argument(s), got %d\n", gm_structTmpls(stIdx).genCount, taCnt)
          gm_errCount = gm_errCount + 1
          outTy = GmMakePrim(TyInt)
          Return id
        End If
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateStruct(stIdx, argTys, taCnt, gm_curModId, ByRef mPos, ByRef mLen)
        g_nodes(id).intVal = mPos
        g_nodes(id).lenVal = mLen
        outTy = GmType With ( kind = TyStruct, innerKind = TyNothing, arrLen = 0, namePos = mPos, nameLen = mLen )
        Return id
      End If

      Dim ftIdx As Integer = GmFindFuncTmpl(nPos, nLen)
      If ftIdx >= 0 Then
        If gm_funcTmpls(ftIdx).genCount <> taCnt Then
          Printf("Generic Error: Function '")
          PrintSlice(nPos, nLen)
          Printf("' expects %d type argument(s), got %d\n", gm_funcTmpls(ftIdx).genCount, taCnt)
          gm_errCount = gm_errCount + 1
          outTy = GmMakePrim(TyInt)
          Return id
        End If
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateFunc(ftIdx, argTys, taCnt, gm_curModId, ByRef mPos, ByRef mLen)
        g_nodes(id).intVal = mPos
        g_nodes(id).lenVal = mLen
        Dim cfIdx As Integer = GmFindConcreteFunc(mPos, mLen)
        If cfIdx >= 0 Then
          outTy = gm_cFuncs(cfIdx).retTy
        Else
          outTy = GmMakePrim(TyInt)
        End If
        Return id
      End If

      If GmHasPrivateStructTmplOther(nPos, nLen) Or GmHasPrivateFuncTmplOther(nPos, nLen) Then
        Printf("Generic Error: Cannot instantiate Private generic symbol '")
        PrintSlice(nPos, nLen)
        Printf("' from included module (mark it Internal to share across files)\n")
      Else
        Printf("Generic Error: Unknown generic function or structure '")
        PrintSlice(nPos, nLen)
        Printf("'\n")
      End If
      gm_errCount = gm_errCount + 1
      outTy = GmMakePrim(TyInt)
      Return id
    End If

    ' Case 2: Type parameter used as cast or struct constructor: T(x)
    Dim subTy As GmType
    If GmLookupSubst(nPos, nLen, ByRef subTy) Then
      If (subTy.kind = TyStruct) And (subTy.arrLen = 0) Then
        g_nodes(id).intVal = subTy.namePos
        g_nodes(id).lenVal = subTy.nameLen
        outTy = subTy
        Return id
      End If
      If (aCnt = 1) And (subTy.arrLen = 0) Then
        Dim a0 As Integer = g_kids(g_nodes(id).firstChild)
        If (g_nodes(a0).op = 0) And ((subTy.kind = TyByte) Or (subTy.kind = TyShort) Or (subTy.kind = TyInt) Or (subTy.kind = TyLong) Or (subTy.kind = TyUByte) Or (subTy.kind = TyUShort) Or (subTy.kind = TyUInt) Or (subTy.kind = TyULong) Or (subTy.kind = TySingle) Or (subTy.kind = TyDouble) Or (subTy.kind = TyBoolean) Or (subTy.kind = TyPointer)) Then
          Dim castId As Integer = NewNode(NdCast)
          g_nodes(castId).tyKind = subTy.kind
          g_nodes(castId).left = g_nodes(a0).left
          outTy = subTy
          Return castId
        End If
      End If
    End If

    ' Case 3: Builtin calls
    If GmIsBuiltinName(nPos, nLen) Then
      If SliceEqualsStr(nPos, nLen, "IsNull", 6) Then
        outTy = GmMakePrim(TyBoolean)
      Else
        If SliceEqualsStr(nPos, nLen, "ArenaCreate", 11) Or SliceEqualsStr(nPos, nLen, "ArenaFromBuffer", 15) Then
          outTy = GmMakePrim(TyArena)
        Else
          If SliceEqualsStr(nPos, nLen, "ArenaMark", 9) Or SliceEqualsStr(nPos, nLen, "ArenaUsed", 9) Or SliceEqualsStr(nPos, nLen, "ArenaRemaining", 14) Or SliceEqualsStr(nPos, nLen, "ArenaCapacity", 13) Or SliceEqualsStr(nPos, nLen, "Ftell", 5) Or SliceEqualsStr(nPos, nLen, "Fread", 5) Or SliceEqualsStr(nPos, nLen, "Fwrite", 6) Or SliceEqualsStr(nPos, nLen, "StrLen", 6) Then
            outTy = GmMakePrim(TyLong)
          Else
            If SliceEqualsStr(nPos, nLen, "ArenaAllocBytes", 15) Or SliceEqualsStr(nPos, nLen, "HeapAllocBytes", 14) Or SliceEqualsStr(nPos, nLen, "Malloc", 6) Or SliceEqualsStr(nPos, nLen, "Calloc", 6) Or SliceEqualsStr(nPos, nLen, "Realloc", 7) Or SliceEqualsStr(nPos, nLen, "Fopen", 5) Or SliceEqualsStr(nPos, nLen, "GetEnv", 6) Then
              outTy = GmMakePrim(TyPointer)
            Else
              outTy = GmMakePrim(TyInt)
            End If
          End If
        End If
      End If
      Return id
    End If

    ' Case 4: Array / Pointer indexing or FuncPtr variable call parsed as Call
    Dim varCallTy As GmType
    If GmLookupVar(nPos, nLen, ByRef varCallTy) Then
      If (varCallTy.arrLen = 0) And (varCallTy.kind = TyFuncPtr) Then
        outTy = GmFuncPtrRetType(varCallTy.namePos)
        Return id
      End If
      If aCnt = 1 Then
        Dim a0 As Integer = g_kids(g_nodes(id).firstChild)
        If g_nodes(a0).op = 0 Then
          If varCallTy.arrLen <> 0 Then
            outTy = varCallTy
            outTy.arrLen = 0
            Return id
          End If
          If varCallTy.kind = TyPointer Then
            outTy = GmMakePrim(TyByte)
            Return id
          End If
        End If
      End If
    End If

    ' Case 5: Concrete struct constructor
    Dim csIdx As Integer = GmFindConcreteStruct(nPos, nLen)
    If csIdx >= 0 Then
      outTy = GmType With ( kind = TyStruct, innerKind = TyNothing, arrLen = 0, namePos = nPos, nameLen = nLen )
      Return id
    End If

    ' Case 6: Concrete function call
    Dim cfIdx2 As Integer = GmFindConcreteFunc(nPos, nLen)
    If cfIdx2 >= 0 Then
      outTy = gm_cFuncs(cfIdx2).retTy
      Return id
    End If

    ' Case 7: Call-site type inference for generic function
    Dim ftIdx2 As Integer = GmFindFuncTmpl(nPos, nLen)
    If ftIdx2 >= 0 Then
      Dim tmpl As GmFuncTmpl = gm_funcTmpls(ftIdx2)
      Dim bound(16) As Integer
      Dim boundTy(16) As GmType
      For bi = 0 To tmpl.genCount - 1 Do
        bound(bi) = 0
      End For
      Dim pCnt As Integer = g_nodes(tmpl.nodeId).extraCount
      Dim lim As Integer = aCnt
      If pCnt < lim Then
        lim = pCnt
      End If
      For i = 0 To lim - 1 Do
        Dim pNode As Integer = g_kids(g_nodes(tmpl.nodeId).extraStart + i)
        Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
        GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(pNode).tyKind, g_nodes(pNode).tyInnerKind, g_nodes(pNode).tyNamePos, g_nodes(pNode).tyNameLen, g_nodes(pNode).tyArgStart, g_nodes(pNode).tyArgCount, g_nodes(pNode).tyArrLen, aTys(i), g_nodes(aNode).left, bound, boundTy)
      End For
      Dim missingIdx As Integer = -1
      For bi = 0 To tmpl.genCount - 1 Do
        If (bound(bi) = 0) And (missingIdx < 0) Then
          missingIdx = bi
        End If
      End For
      If missingIdx >= 0 Then
        Dim mp As Integer = g_kids(tmpl.genStart + missingIdx)
        Printf("Generic Error: Cannot infer type parameter '")
        PrintSlice(g_nodes(mp).tyNamePos, g_nodes(mp).tyNameLen)
        Printf("' for '")
        PrintSlice(nPos, nLen)
        Printf("'; specify explicit type arguments with (Of ...)\n")
        gm_errCount = gm_errCount + 1
        outTy = GmMakePrim(TyInt)
        Return id
      End If
      Dim mPos = 0, mLen = 0 As Integer
      GmInstantiateFunc(ftIdx2, boundTy, tmpl.genCount, gm_curModId, ByRef mPos, ByRef mLen)
      g_nodes(id).intVal = mPos
      g_nodes(id).lenVal = mLen
      Dim cfNew As Integer = GmFindConcreteFunc(mPos, mLen)
      If cfNew >= 0 Then
        outTy = gm_cFuncs(cfNew).retTy
      Else
        outTy = GmMakePrim(TyInt)
      End If
      Return id
    End If

    ' Case 8: Call-site type inference for generic struct positional constructor
    Dim stIdx2 As Integer = GmFindStructTmpl(nPos, nLen)
    If stIdx2 >= 0 Then
      Dim tmpl As GmStructTmpl = gm_structTmpls(stIdx2)
      Dim bound(16) As Integer
      Dim boundTy(16) As GmType
      For bi = 0 To tmpl.genCount - 1 Do
        bound(bi) = 0
      End For
      Dim fCnt As Integer = g_nodes(tmpl.nodeId).childCount
      Dim lim As Integer = aCnt
      If fCnt < lim Then
        lim = fCnt
      End If
      For i = 0 To lim - 1 Do
        Dim fNode As Integer = g_kids(g_nodes(tmpl.nodeId).firstChild + i)
        Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
        GmUnifyType(tmpl.genStart, tmpl.genCount, g_nodes(fNode).tyKind, g_nodes(fNode).tyInnerKind, g_nodes(fNode).tyNamePos, g_nodes(fNode).tyNameLen, g_nodes(fNode).tyArgStart, g_nodes(fNode).tyArgCount, g_nodes(fNode).tyArrLen, aTys(i), g_nodes(aNode).left, bound, boundTy)
      End For
      Dim allBound As Boolean = True
      For bi = 0 To tmpl.genCount - 1 Do
        If bound(bi) = 0 Then
          allBound = False
        End If
      End For
      If allBound Then
        Dim mPos = 0, mLen = 0 As Integer
        GmInstantiateStruct(stIdx2, boundTy, tmpl.genCount, gm_curModId, ByRef mPos, ByRef mLen)
        g_nodes(id).intVal = mPos
        g_nodes(id).lenVal = mLen
        outTy = GmType With ( kind = TyStruct, innerKind = TyNothing, arrLen = 0, namePos = mPos, nameLen = mLen )
        Return id
      End If
      Printf("Generic Error: Cannot infer type arguments for generic structure '")
      PrintSlice(nPos, nLen)
      Printf("'; specify explicit (Of ...)\n")
      gm_errCount = gm_errCount + 1
      outTy = GmMakePrim(TyInt)
      Return id
    End If

    ' Case 9: Unqualified concrete union variant constructor
    Dim uuIdx2 = -1, uvIdx2 = -1 As Integer
    If GmFindUnqualUnionVariant(nPos, nLen, ByRef uuIdx2, ByRef uvIdx2) = 1 Then
      outTy = GmType With ( kind = TyUnion, innerKind = TyNothing, arrLen = 0, namePos = gm_cUnions(uuIdx2).namePos, nameLen = gm_cUnions(uuIdx2).nameLen )
      Return id
    End If

    outTy = GmMakePrim(TyInt)
    Return id
  End If

  outTy = GmMakePrim(TyInt)
  Return id
End Function
Public Function GmProcessUnionPattern(srcPe, doClone, uIdx, bindLocals As Integer) As Integer
  Dim pe As Integer = srcPe
  If doClone = 1 Then
    pe = GmCopyNode(srcPe)
  End If
  Dim pk As Integer = g_nodes(pe).kind
  Dim vPos = 0, vLen = 0 As Integer
  Dim bindNodes(32) As Integer
  Dim bindCnt As Integer = 0

  If pk = NdVar Then
    vPos = g_nodes(pe).intVal
    vLen = g_nodes(pe).lenVal
  Else
    If pk = NdCall Then
      vPos = g_nodes(pe).intVal
      vLen = g_nodes(pe).lenVal
      Dim ac As Integer = g_nodes(pe).childCount
      If doClone = 1 Then
        Dim sp As Integer = gm_kidSp
        For i = 0 To ac - 1 Do
          Dim srcA As Integer = g_kids(g_nodes(srcPe).firstChild + i)
          Dim newA As Integer = GmCopyNode(srcA)
          If g_nodes(srcA).left >= 0 Then
            g_nodes(newA).left = GmCopyNode(g_nodes(srcA).left)
          End If
          gm_kidStack(gm_kidSp) = newA
          gm_kidSp = gm_kidSp + 1
        End For
        g_nodes(pe).firstChild = g_kidCount
        For i = 0 To ac - 1 Do
          PushKid(gm_kidStack(sp + i))
        End For
        gm_kidSp = sp
      End If
      For i = 0 To ac - 1 Do
        Dim aNode As Integer = g_kids(g_nodes(pe).firstChild + i)
        If bindCnt < 32 Then
          bindNodes(bindCnt) = g_nodes(aNode).left
          bindCnt = bindCnt + 1
        End If
      End For
    Else
      If pk = NdFieldAccess Then
        vPos = g_nodes(pe).intVal
        vLen = g_nodes(pe).lenVal
        Dim baseNode As Integer = g_nodes(pe).left
        If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
          Dim newBase As Integer = baseNode
          If doClone = 1 Then
            newBase = GmCopyNode(baseNode)
            g_nodes(pe).left = newBase
          End If
          If g_nodes(baseNode).tyArgCount > 0 Then
            Dim uRes As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal, g_nodes(baseNode).tyArgStart, g_nodes(baseNode).tyArgCount)
            g_nodes(newBase).intVal = uRes.namePos
            g_nodes(newBase).lenVal = uRes.nameLen
            g_nodes(newBase).tyArgStart = 0
            g_nodes(newBase).tyArgCount = 0
          Else
            Dim subTy As GmType
            If GmLookupSubst(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal, ByRef subTy) Then
              g_nodes(newBase).intVal = subTy.namePos
              g_nodes(newBase).lenVal = subTy.nameLen
            End If
          End If
        End If
      Else
        If pk = NdIndexAccess Then
          Dim faNode As Integer = g_nodes(pe).left
          If (faNode >= 0) And (g_nodes(faNode).kind = NdFieldAccess) Then
            Dim newFa As Integer = GmProcessUnionPattern(faNode, doClone, uIdx, 0)
            g_nodes(pe).left = newFa
            vPos = g_nodes(newFa).intVal
            vLen = g_nodes(newFa).lenVal
            If (doClone = 1) And (g_nodes(pe).right >= 0) Then
              g_nodes(pe).right = GmCopyNode(g_nodes(pe).right)
            End If
            bindNodes(0) = g_nodes(pe).right
            bindCnt = 1
          End If
        Else
          If pk = NdUnionInit Then
            vPos = g_nodes(pe).intVal
            vLen = g_nodes(pe).lenVal
            Dim baseNode As Integer = g_nodes(pe).left
            If (baseNode >= 0) And (g_nodes(baseNode).kind = NdVar) Then
              Dim newBase As Integer = baseNode
              If doClone = 1 Then
                newBase = GmCopyNode(baseNode)
                g_nodes(pe).left = newBase
              End If
              If g_nodes(baseNode).tyArgCount > 0 Then
                Dim uRes As GmType = GmResolveTypeSpec(TyStruct, TyNothing, 0, g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal, g_nodes(baseNode).tyArgStart, g_nodes(baseNode).tyArgCount)
                g_nodes(newBase).intVal = uRes.namePos
                g_nodes(newBase).lenVal = uRes.nameLen
                g_nodes(newBase).tyArgStart = 0
                g_nodes(newBase).tyArgCount = 0
              Else
                Dim subTy As GmType
                If GmLookupSubst(g_nodes(baseNode).intVal, g_nodes(baseNode).lenVal, ByRef subTy) Then
                  g_nodes(newBase).intVal = subTy.namePos
                  g_nodes(newBase).lenVal = subTy.nameLen
                End If
              End If
            End If
            Dim ac As Integer = g_nodes(pe).childCount
            If doClone = 1 Then
              Dim sp As Integer = gm_kidSp
              For i = 0 To ac - 1 Do
                gm_kidStack(gm_kidSp) = GmCopyNode(g_kids(g_nodes(srcPe).firstChild + i))
                gm_kidSp = gm_kidSp + 1
              End For
              g_nodes(pe).firstChild = g_kidCount
              For i = 0 To ac - 1 Do
                PushKid(gm_kidStack(sp + i))
              End For
              gm_kidSp = sp
            End If
            For i = 0 To ac - 1 Do
              If bindCnt < 32 Then
                bindNodes(bindCnt) = g_kids(g_nodes(pe).firstChild + i)
                bindCnt = bindCnt + 1
              End If
            End For
          End If
        End If
      End If
    End If
  End If

  If (bindLocals = 1) And (uIdx >= 0) And (vLen > 0) Then
    Dim vIdx As Integer = GmFindUnionVariant(uIdx, vPos, vLen)
    If vIdx >= 0 Then
      Dim vInfo As GmVariantInfo = gm_cVars(gm_cUnions(uIdx).varStart + vIdx)
      Dim lim As Integer = bindCnt
      If vInfo.fieldCount < lim Then
        lim = vInfo.fieldCount
      End If
      For bi = 0 To lim - 1 Do
        Dim bn As Integer = bindNodes(bi)
        If (bn >= 0) And (g_nodes(bn).kind = NdVar) Then
          Dim bp = g_nodes(bn).intVal, bl = g_nodes(bn).lenVal As Integer
          If Not ((bl = 1) And (g_srcPool(bp) = 95)) Then
            gm_locals(gm_localCount) = GmLocalSym With ( namePos = bp, nameLen = bl, ty = gm_cFields(vInfo.fieldStart + bi).ty )
            gm_localCount = gm_localCount + 1
          End If
        End If
      End For
    End If
  End If
  Return pe
End Function
