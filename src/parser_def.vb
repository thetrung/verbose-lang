Public Function PParseOneExtern(descPos, descLen As Integer) As Integer
  PSkipNewlines()
  ' v0.18.3 codegen tag: @not-tail-call — every call to this prototype gets a
  ' volatile barrier so clang -O2 cannot form a tail call (arm64 Darwin
  ' miscompiles tail calls into variadic libc functions like open()).
  Dim ntc As Integer = 0
  If PPeekKind() = TkNotTailCall Then
    ntc = 1
    PAdvance()
  End If
  Dim isSub As Integer = 0
  If PPeekKind() = TkSub Then
    isSub = 1
    PAdvance()
  Else
    PExpect(TkFunction)
  End If
  Dim nPos As Integer = g_tokens(p_pos).pos
  Dim nLen As Integer = g_tokens(p_pos).len
  PExpect(TkIdent)
  Dim aPos As Integer = 0
  Dim aLen As Integer = 0
  If PPeekKind() = TkAlias Then
    PAdvance()
    PExpect(TkStrLit)
    aPos = g_tokens(p_pos - 1).pos
    aLen = g_tokens(p_pos - 1).len
  End If
  PExpect(TkLParen)
  Dim paramBuf(64) As Integer
  Dim paramCount As Integer = 0
  Dim isVar As Integer = 0
  PParseParamList(1, paramBuf, ByRef paramCount, ByRef isVar)
  PExpect(TkRParen)
  Dim rKind = TyNothing, rInnerKind = TyNothing, rnPos = 0, rnLen = 0, rTaStart = 0, rTaCount = 0 As Integer
  If isSub = 0 Then
    PExpect(TkAs)
    PParseTypeSpec(ByRef rKind, ByRef rInnerKind, ByRef rnPos, ByRef rnLen, ByRef rTaStart, ByRef rTaCount)
  End If
  Dim ex As Integer = NewNode(NdExternDecl)
  With g_nodes(ex)
    .op = isVar
    .intVal = nPos
    .lenVal = nLen
    .tyKind = rKind
    .tyInnerKind = rInnerKind
    .tyNamePos = rnPos
    .tyNameLen = rnLen
    .tyArgStart = rTaStart
    .tyArgCount = rTaCount
    .extraStart = g_kidCount
    .extraCount = paramCount
    .descPos = descPos
    .descLen = descLen
    .aliasPos = aPos
    .aliasLen = aLen
    .flags = ntc
  End With
  Dim i As Integer = 0
  While i < paramCount Do
    PushKid(paramBuf(i))
    i = i + 1
  End While
  Return ex
End Function
Public Sub PParseDefInto(defBuf() As Integer, ByRef defCount As Integer)
  Dim defModId As Integer = g_tokens(p_pos).modId
  Dim defLine As Integer = g_tokens(p_pos).line
  Dim descPos As Integer = 0
  Dim descLen As Integer = 0
  ' Description "..." — attaches to the declaration that follows; standalone is a no-op statement
  If PPeekKind() = TkDescription Then
    PAdvance()
    PExpect(TkStrLit)
    descPos = g_tokens(p_pos - 1).pos
    descLen = g_tokens(p_pos - 1).len
    PAdvance()
    PSkipNewlines()
    Dim dK As Integer = PPeekKind()
    If (dK = TkStructure) Or (dK = TkEnum) Or (dK = TkStatic) Or (dK = TkDeclare) Or (dK = TkFunction) Or (dK = TkSub) Or (dK = TkOperator) Or (dK = TkPublic) Or (dK = TkPrivate) Or (dK = TkInternal) Or (dK = TkAsync) Or (dK = TkVolatile) Then
      defLine = g_tokens(p_pos).line
    Else
      Dim dn As Integer = NewNode(NdDescription)
      g_nodes(dn).intVal = descPos
      g_nodes(dn).lenVal = descLen
      g_nodes(dn).line = defLine
      defBuf(defCount) = dn
      defCount = defCount + 1
      Return
    End If
  End If
  Dim vis As Integer = 0
  If PPeekKind() = TkPublic Then
    vis = 1
    PAdvance()
  Else
    If PPeekKind() = TkPrivate Then
      vis = 2
      PAdvance()
    Else
      ' v0.19.0: Internal — third visibility level. Mechanically Public today
      ' (no package boundary exists yet; everything is Include), but marks the
      ' intent "shared across the files of this program". Private stays
      ' file-local; a future vpm/Import boundary will enforce it.
      If PPeekKind() = TkInternal Then
        vis = 3
        PAdvance()
      End If
    End If
  End If

  Dim k As Integer = PPeekKind()

  ' Structure Name[(Of T, ...)] ... End Structure (supports grouped Dim a, b As T, c As U)
  If k = TkStructure Then
    PAdvance()
    Dim sPos As Integer = g_tokens(p_pos).pos
    Dim sLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    Dim gStart = 0, gCount = 0 As Integer
    PParseGenericParams(ByRef gStart, ByRef gCount)
    PSkipNewlines()
    Dim fBuf(128) As Integer
    Dim fCount As Integer = 0
    While (PPeekKind() <> TkEnd) And (PPeekKind() <> TkEof) Do
      PExpect(TkDim)
      Dim moreClauses As Boolean = True
      While moreClauses Do
        Dim fnPos(32) As Integer
        Dim fnLen(32) As Integer
        Dim faLen(32) As Integer
        Dim itemCnt As Integer = 0
        Dim moreItems As Boolean = True
        While moreItems Do
          fnPos(itemCnt) = g_tokens(p_pos).pos
          fnLen(itemCnt) = g_tokens(p_pos).len
          PExpect(TkIdent)
          Dim arrLen As Integer = 0
          If PPeekKind() = TkLParen Then
            PAdvance()
            arrLen = g_tokens(p_pos).intVal
            PExpect(TkIntLit)
            PExpect(TkRParen)
            If arrLen <= 0 Then
              arrLen = -2
            End If
          End If
          faLen(itemCnt) = arrLen
          itemCnt = itemCnt + 1
          If PPeekKind() = TkComma Then
            PAdvance()
            PSkipNewlines()
          Else
            moreItems = False
          End If
        End While
        PExpect(TkAs)
        Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, fTaStart = 0, fTaCount = 0 As Integer
        PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef fTaStart, ByRef fTaCount)
        For fi = 0 To itemCnt - 1 Do
          Dim fd As Integer = NewNode(NdFieldDecl)
          With g_nodes(fd)
            .intVal = fnPos(fi)
            .lenVal = fnLen(fi)
            .tyKind = tk
            .tyInnerKind = tik
            .tyArrLen = faLen(fi)
            .tyNamePos = tnPos
            .tyNameLen = tnLen
            .tyArgStart = fTaStart
            .tyArgCount = fTaCount
          End With
          fBuf(fCount) = fd
          fCount = fCount + 1
        End For
        If PPeekKind() = TkComma Then
          PAdvance()
          PSkipNewlines()
        Else
          moreClauses = False
        End If
      End While
      PSkipNewlines()
    End While
    PExpect(TkEnd)
    PExpect(TkStructure)
    Dim sd As Integer = NewNode(NdStructDef)
    With g_nodes(sd)
      .op = vis
      .modId = defModId
      .intVal = sPos
      .lenVal = sLen
      .firstChild = g_kidCount
      .childCount = fCount
      .genStart = gStart
      .genCount = gCount
      .descPos = descPos
      .descLen = descLen
    End With
    Dim i As Integer = 0
    While i < fCount Do
      PushKid(fBuf(i))
      i = i + 1
    End While
    defBuf(defCount) = sd
    defCount = defCount + 1
    Return
  End If

  ' Union Name[(Of T, ...)] ... Case Variant[(params)] ... End Union
  If k = TkUnion Then
    PAdvance()
    Dim uPos As Integer = g_tokens(p_pos).pos
    Dim uLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    Dim uGStart = 0, uGCount = 0 As Integer
    PParseGenericParams(ByRef uGStart, ByRef uGCount)
    PSkipNewlines()
    Dim vBuf(128) As Integer
    Dim vCount As Integer = 0
    While (PPeekKind() <> TkEnd) And (PPeekKind() <> TkEof) Do
      PExpect(TkCase)
      Dim vnPos As Integer = g_tokens(p_pos).pos
      Dim vnLen As Integer = g_tokens(p_pos).len
      PExpect(TkIdent)
      Dim pBuf(32) As Integer
      Dim pCnt As Integer = 0
      Dim uDummyVar As Integer = 0
      If PPeekKind() = TkLParen Then
        PAdvance()
        PParseParamList(0, pBuf, ByRef pCnt, ByRef uDummyVar)
        PExpect(TkRParen)
      End If
      PSkipNewlines()
      Dim vd As Integer = NewNode(NdUnionVariant)
      With g_nodes(vd)
        .intVal = vnPos
        .lenVal = vnLen
        .firstChild = g_kidCount
        .childCount = pCnt
      End With
      For pi = 0 To pCnt - 1 Do
        PushKid(pBuf(pi))
      End For
      If vCount < 128 Then
        vBuf(vCount) = vd
        vCount = vCount + 1
      End If
    End While
    PExpect(TkEnd)
    PExpect(TkUnion)
    Dim ud As Integer = NewNode(NdUnionDef)
    With g_nodes(ud)
      .op = vis
      .modId = defModId
      .intVal = uPos
      .lenVal = uLen
      .firstChild = g_kidCount
      .childCount = vCount
      .genStart = uGStart
      .genCount = uGCount
    End With
    For vi = 0 To vCount - 1 Do
      PushKid(vBuf(vi))
    End For
    defBuf(defCount) = ud
    defCount = defCount + 1
    Return
  End If

  ' Enum Name ... Member = Val ... End Enum
  If k = TkEnum Then
    PAdvance()
    Dim ePos As Integer = g_tokens(p_pos).pos
    Dim eLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    PSkipNewlines()
    Dim mBuf(128) As Integer
    Dim mCount As Integer = 0
    While (PPeekKind() <> TkEnd) And (PPeekKind() <> TkEof) Do
      Dim mPos As Integer = g_tokens(p_pos).pos
      Dim mLen As Integer = g_tokens(p_pos).len
      PExpect(TkIdent)
      PExpect(TkEq)
      Dim sign As Integer = 1
      If PPeekKind() = TkMinus Then
        sign = -1
        PAdvance()
      End If
      Dim mVal As Integer = sign * g_tokens(p_pos).intVal
      PExpect(TkIntLit)
      PSkipNewlines()
      Dim md As Integer = NewNode(NdEnumMember)
      g_nodes(md).intVal = mPos
      g_nodes(md).lenVal = mLen
      g_nodes(md).op = mVal
      mBuf(mCount) = md
      mCount = mCount + 1
    End While
    PExpect(TkEnd)
    PExpect(TkEnum)
    Dim ed As Integer = NewNode(NdEnumDef)
    With g_nodes(ed)
      .op = vis
      .modId = defModId
      .intVal = ePos
      .lenVal = eLen
      .firstChild = g_kidCount
      .childCount = mCount
      .descPos = descPos
      .descLen = descLen
    End With
    Dim i As Integer = 0
    While i < mCount Do
      PushKid(mBuf(i))
      i = i + 1
    End While
    defBuf(defCount) = ed
    defCount = defCount + 1
    Return
  End If

  ' [Public | Private] [Volatile] Static name[(N | )] [= init], ... As T [At addr] [= expr | With ( ... )], ...
  Dim isVol As Integer = 0
  If k = TkVolatile Then
    isVol = 1
    PAdvance()
    k = PPeekKind()
  End If
  If k = TkStatic Then
    PAdvance()
    PParseVarDeclGroup(NdGlobalVar, vis, isVol, defModId, descPos, descLen, defBuf, ByRef defCount)
    Return
  End If

  ' v0.18.0 FFI sugar: Declare [Extern] Function/Sub name [Alias "cName"](params) [As T]
  ' Grouped block: Declare Extern <prototypes> End Declare
  If k = TkDeclare Then
    PAdvance()
    If PPeekKind() = TkExtern Then
      PAdvance()
      PSkipNewlines()
      Dim eBuf(256) As Integer
      Dim eCount As Integer = 0
      Dim closed As Boolean = False
      While (Not closed) And (PPeekKind() <> TkEof) Do
        PSkipNewlines()
        If PPeekKind() = TkEnd Then
          PAdvance()
          PExpect(TkDeclare)
          closed = True
        Else
          If eCount >= 256 Then
            Printf(MSG_PARSE_EXTERN_FULL, g_tokens(p_pos).line)
            p_errors = p_errors + 1
            While (PPeekKind() <> TkEnd) And (PPeekKind() <> TkEof) Do
              PAdvance()
            End While
            If PPeekKind() = TkEnd Then
              PAdvance()
              PExpect(TkDeclare)
            End If
            closed = True
          Else
            Dim dPos = 0, dLen = 0 As Integer
            If eCount = 0 Then
              dPos = descPos
              dLen = descLen
            End If
            eBuf(eCount) = PParseOneExtern(dPos, dLen)
            eCount = eCount + 1
          End If
        End If
      End While
      If Not closed Then
        Printf(MSG_PARSE_EXTERN_UNCLOSED, g_tokens(p_pos).line)
        p_errors = p_errors + 1
      End If
      Dim e As Integer = 0
      While e < eCount Do
        defBuf(defCount) = eBuf(e)
        defCount = defCount + 1
        e = e + 1
      End While
      Return
    End If
    Dim one As Integer = PParseOneExtern(descPos, descLen)
    defBuf(defCount) = one
    defCount = defCount + 1
    Return
  End If

  ' Test "name" ... End Test
  If k = TkTest Then
    PAdvance()
    Dim tPos As Integer = g_tokens(p_pos).pos
    Dim tLen As Integer = g_tokens(p_pos).len
    PExpect(TkStrLit)
    Dim bodyStart As Integer = 0
    Dim bodyCount As Integer = 0
    PParseBlock(0, ByRef bodyStart, ByRef bodyCount)
    PExpect(TkEnd)
    PExpect(TkTest)
    Dim td As Integer = NewNode(NdTestDef)
    With g_nodes(td)
      .modId = defModId
      .line = defLine
      .intVal = tPos
      .lenVal = tLen
      .firstChild = bodyStart
      .childCount = bodyCount
    End With
    defBuf(defCount) = td
    defCount = defCount + 1
    Return
  End If

  ' [Public | Private] Operator <op>[(Of T, ...)](params) As RetType ... End Operator
  If k = TkOperator Then
    PAdvance()
    Dim opTok As Integer = PPeekKind()
    If Not PIsOverloadableOp(opTok) Then
      Printf(MSG_PARSE_EXPECT, TokenKindName(TkPlus), TokenKindName(opTok), g_tokens(p_pos).line)
      p_errors = p_errors + 1
    End If
    PAdvance()
    Dim opGStart = 0, opGCount = 0 As Integer
    PParseGenericParams(ByRef opGStart, ByRef opGCount)
    PExpect(TkLParen)
    Dim opParamBuf(32) As Integer
    Dim opParamCount As Integer = 0
    Dim opDummyVar As Integer = 0
    PParseParamList(0, opParamBuf, ByRef opParamCount, ByRef opDummyVar)
    PExpect(TkRParen)
    PExpect(TkAs)
    Dim opRetKind = TyNothing, opRetInner = TyNothing, opRetNPos = 0, opRetNLen = 0, opRetTaStart = 0, opRetTaCount = 0 As Integer
    PParseTypeSpec(ByRef opRetKind, ByRef opRetInner, ByRef opRetNPos, ByRef opRetNLen, ByRef opRetTaStart, ByRef opRetTaCount)
    Dim opBodyStart = 0, opBodyCount = 0 As Integer
    PParseBlock(0, ByRef opBodyStart, ByRef opBodyCount)
    PExpect(TkEnd)
    PExpect(TkOperator)
    Dim opId As Integer = NewNode(NdOpDef)
    With g_nodes(opId)
      .op = vis
      .intVal = opTok
      .modId = defModId
      .line = defLine
      .tyKind = opRetKind
      .tyInnerKind = opRetInner
      .tyNamePos = opRetNPos
      .tyNameLen = opRetNLen
      .tyArgStart = opRetTaStart
      .tyArgCount = opRetTaCount
      .genStart = opGStart
      .genCount = opGCount
      .firstChild = opBodyStart
      .childCount = opBodyCount
      .extraStart = g_kidCount
      .extraCount = opParamCount
      .descPos = descPos
      .descLen = descLen
    End With
    For oi = 0 To opParamCount - 1 Do
      PushKid(opParamBuf(oi))
    End For
    defBuf(defCount) = opId
    defCount = defCount + 1
    Return
  End If

  ' [Async] Function / Sub definition
  Dim isAsync As Integer = 0
  If k = TkAsync Then
    isAsync = 1
    PAdvance()
    k = PPeekKind()
  End If
  Dim isSub As Integer = 0
  If k = TkSub Then
    isSub = 1
    PAdvance()
  Else
    PExpect(TkFunction)
  End If
  Dim namePos As Integer = g_tokens(p_pos).pos
  Dim nameLen As Integer = g_tokens(p_pos).len
  PExpect(TkIdent)
  Dim fnGStart = 0, fnGCount = 0 As Integer
  PParseGenericParams(ByRef fnGStart, ByRef fnGCount)
  PExpect(TkLParen)
  Dim paramBuf(64) As Integer
  Dim paramCount As Integer = 0
  Dim dummyVar As Integer = 0
  PParseParamList(0, paramBuf, ByRef paramCount, ByRef dummyVar)
  PExpect(TkRParen)

  Dim retKind = TyNothing, retInnerKind = TyNothing, retNamePos = 0, retNameLen = 0, retTaStart = 0, retTaCount = 0 As Integer
  If isSub = 0 Then
    PExpect(TkAs)
    PParseTypeSpec(ByRef retKind, ByRef retInnerKind, ByRef retNamePos, ByRef retNameLen, ByRef retTaStart, ByRef retTaCount)
  End If

  Dim bodyStart As Integer = 0
  Dim bodyCount As Integer = 0
  PParseBlock(0, ByRef bodyStart, ByRef bodyCount)

  PExpect(TkEnd)
  If isSub = 1 Then
    PExpect(TkSub)
  Else
    PExpect(TkFunction)
  End If

  Dim fnId As Integer = NewNode(NdFuncDef)
  With g_nodes(fnId)
    .op = vis
    .flags = isAsync
    .modId = defModId
    .line = defLine
    .intVal = namePos
    .lenVal = nameLen
    .tyKind = retKind
    .tyInnerKind = retInnerKind
    .tyNamePos = retNamePos
    .tyNameLen = retNameLen
    .tyArgStart = retTaStart
    .tyArgCount = retTaCount
    .genStart = fnGStart
    .genCount = fnGCount
    .firstChild = bodyStart
    .childCount = bodyCount
    .extraStart = g_kidCount
    .extraCount = paramCount
    .descPos = descPos
    .descLen = descLen
  End With
  For i = 0 To paramCount - 1 Do
    PushKid(paramBuf(i))
  End For
  defBuf(defCount) = fnId
  defCount = defCount + 1
End Sub
