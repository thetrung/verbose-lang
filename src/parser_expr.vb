Public Function PParseMulDiv() As Integer
  Dim lhs As Integer = PParseUnary()
  Dim going As Boolean = True
  While going Do
    Dim k As Integer = PPeekKind()
    If (k = TkStar) Or (k = TkSlash) Or (k = TkMod) Then
      PAdvance()
      Dim rhs As Integer = PParseUnary()
      Dim bin As Integer = NewNode(NdBinOp)
      g_nodes(bin).op = k
      g_nodes(bin).left = lhs
      g_nodes(bin).right = rhs
      lhs = bin
    Else
      going = False
    End If
  End While
  Return lhs
End Function
Public Function PFoldStrLit(lhs, rhs As Integer) As Integer
  Dim p1 = g_nodes(lhs).intVal, l1 = g_nodes(lhs).lenVal, p2 = g_nodes(rhs).intVal, l2 = g_nodes(rhs).lenVal As Integer
  If (g_srcPoolLen + l1 + l2 + 1) >= g_srcPoolCap Then
    Dim bin As Integer = NewNode(NdBinOp)
    g_nodes(bin).op = TkAmp
    g_nodes(bin).left = lhs
    g_nodes(bin).right = rhs
    Return bin
  End If
  Dim startPos As Integer = g_srcPoolLen
  For i = 0 To l1 - 1 Do
    g_srcPool(g_srcPoolLen) = g_srcPool(p1 + i)
    g_srcPoolLen = g_srcPoolLen + 1
  End For
  For j = 0 To l2 - 1 Do
    g_srcPool(g_srcPoolLen) = g_srcPool(p2 + j)
    g_srcPoolLen = g_srcPoolLen + 1
  End For
  Dim id As Integer = NewNode(NdStrLit)
  g_nodes(id).intVal = startPos
  g_nodes(id).lenVal = l1 + l2
  Return id
End Function
Public Function PParseAddSub() As Integer
  Dim lhs As Integer = PParseMulDiv()
  Dim going As Boolean = True
  While going Do
    Dim k As Integer = PPeekKind()
    If (k = TkPlus) Or (k = TkMinus) Then
      PAdvance()
      Dim rhs As Integer = PParseMulDiv()
      If (k = TkPlus) And (g_nodes(lhs).kind = NdStrLit) And (g_nodes(rhs).kind = NdStrLit) Then
        lhs = PFoldStrLit(lhs, rhs)
      Else
        Dim bin As Integer = NewNode(NdBinOp)
        g_nodes(bin).op = k
        g_nodes(bin).left = lhs
        g_nodes(bin).right = rhs
        lhs = bin
      End If
    Else
      going = False
    End If
  End While
  Return lhs
End Function
Public Function PParseConcat() As Integer
  Dim lhs As Integer = PParseAddSub()
  While PPeekKind() = TkAmp Do
    PAdvance()
    PSkipNewlines()
    Dim rhs As Integer = PParseAddSub()
    If (g_nodes(lhs).kind = NdStrLit) And (g_nodes(rhs).kind = NdStrLit) Then
      lhs = PFoldStrLit(lhs, rhs)
    Else
      Dim bin As Integer = NewNode(NdBinOp)
      g_nodes(bin).op = TkAmp
      g_nodes(bin).left = lhs
      g_nodes(bin).right = rhs
      lhs = bin
    End If
  End While
  Return lhs
End Function
Public Function PParseShift() As Integer
  Dim lhs As Integer = PParseConcat()
  Dim going As Boolean = True
  While going Do
    Dim k As Integer = PPeekKind()
    If (k = TkShl) Or (k = TkShr) Then
      PAdvance()
      Dim rhs As Integer = PParseConcat()
      Dim bin As Integer = NewNode(NdBinOp)
      g_nodes(bin).op = k
      g_nodes(bin).left = lhs
      g_nodes(bin).right = rhs
      lhs = bin
    Else
      going = False
    End If
  End While
  Return lhs
End Function
Public Function PParseCmp() As Integer
  Dim lhs As Integer = PParseShift()
  Dim k As Integer = PPeekKind()
  If (k = TkEq) Or (k = TkNeq) Or (k = TkLt) Or (k = TkGt) Or (k = TkLe) Or (k = TkGe) Then
    PAdvance()
    Dim rhs As Integer = PParseShift()
    Dim bin As Integer = NewNode(NdBinOp)
    g_nodes(bin).op = k
    g_nodes(bin).left = lhs
    g_nodes(bin).right = rhs
    Return bin
  End If
  Return lhs
End Function
Public Function PParseNot() As Integer
  If PPeekKind() = TkNot Then
    PAdvance()
    Dim inner As Integer = PParseNot()
    Dim id As Integer = NewNode(NdNot)
    g_nodes(id).left = inner
    Return id
  End If
  Return PParseCmp()
End Function
Public Function PParseAnd() As Integer
  Dim lhs As Integer = PParseNot()
  While PPeekKind() = TkAnd Do
    PAdvance()
    Dim rhs As Integer = PParseNot()
    Dim bin As Integer = NewNode(NdBinOp)
    g_nodes(bin).op = TkAnd
    g_nodes(bin).left = lhs
    g_nodes(bin).right = rhs
    lhs = bin
  End While
  Return lhs
End Function
Public Function ParseExpr() As Integer
  Dim lhs As Integer = PParseAnd()
  Dim going As Boolean = True
  While going Do
    Dim k As Integer = PPeekKind()
    If (k = TkOr) Or (k = TkXor) Then
      PAdvance()
      Dim rhs As Integer = PParseAnd()
      Dim bin As Integer = NewNode(NdBinOp)
      g_nodes(bin).op = k
      g_nodes(bin).left = lhs
      g_nodes(bin).right = rhs
      lhs = bin
    Else
      going = False
    End If
  End While
  Return lhs
End Function
Public Sub PParseVarDeclGroup(ndKind, vis, isVolatile, defModId, descPos, descLen As Integer, outBuf() As Integer, ByRef outCnt As Integer)
  Dim moreClauses As Boolean = True
  While moreClauses Do
    Dim nPos(64), nLen(64), aLen(64), iInit(64) As Integer
    Dim itemCnt = 0 As Integer, moreItems = True As Boolean
    While moreItems Do
      nPos(itemCnt) = g_tokens(p_pos).pos
      nLen(itemCnt) = g_tokens(p_pos).len
      PExpect(TkIdent)
      Dim arrLen As Integer = 0
      If PPeekKind() = TkLParen Then
        PAdvance()
        If PPeekKind() = TkRParen Then
          arrLen = -1
          PAdvance()
        Else
          arrLen = g_tokens(p_pos).intVal
          PExpect(TkIntLit)
          PExpect(TkRParen)
          If arrLen <= 0 Then
            arrLen = -2
          End If
        End If
      End If
      Dim itemInit As Integer = -1
      If PPeekKind() = TkEq Then
        PAdvance()
        If (arrLen <> 0) And (PPeekKind() = TkLParen) Then
          itemInit = PParseArrayLit()
        Else
          itemInit = ParseExpr()
        End If
        If (arrLen = -1) And (g_nodes(itemInit).kind = NdArrayLit) Then
          arrLen = g_nodes(itemInit).childCount
        End If
      End If
      aLen(itemCnt) = arrLen
      iInit(itemCnt) = itemInit
      itemCnt = itemCnt + 1
      If PPeekKind() = TkComma Then
        PAdvance()
        PSkipNewlines()
      Else
        moreItems = False
      End If
    End While

    PExpect(TkAs)
    Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, taStart = 0, taCount = 0 As Integer
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)

    Dim atExpr As Integer = -1
    If PPeekKind() = TkIdent Then
      If SliceEqualsStr(g_tokens(p_pos).pos, g_tokens(p_pos).len, "At", 2) Then
        PAdvance()
        atExpr = PParseUnary()
      End If
    End If

    Dim sharedInit As Integer = -1
    Dim firstArrLen As Integer = 0
    If itemCnt > 0 Then
      firstArrLen = aLen(0)
    End If
    If PPeekKind() = TkWith Then
      sharedInit = PParseWithInit(tnPos, tnLen, taStart, taCount)
    Else
      If (firstArrLen = 0) And (tk = TyStruct) And (PPeekKind() = TkLParen) Then
        PAdvance()
        PSkipNewlines()
        Dim argBuf(64) As Integer
        Dim argCount As Integer = 0
        If PPeekKind() <> TkRParen Then
          Dim reading As Boolean = True
          While reading Do
            argBuf(argCount) = PParseCallArg()
            argCount = argCount + 1
            PSkipNewlines()
            If PPeekKind() = TkComma Then
              PAdvance()
              PSkipNewlines()
            Else
              reading = False
            End If
          End While
        End If
        PExpect(TkRParen)
        Dim callId As Integer = NewNode(NdCall)
        With g_nodes(callId)
          .intVal = tnPos
          .lenVal = tnLen
          .firstChild = g_kidCount
          .childCount = argCount
          .tyArgStart = taStart
          .tyArgCount = taCount
        End With
        For ci = 0 To argCount - 1 Do
          PushKid(argBuf(ci))
        End For
        sharedInit = callId
      Else
        If PPeekKind() = TkEq Then
          PAdvance()
          If (firstArrLen <> 0) And (PPeekKind() = TkLParen) Then
            sharedInit = PParseArrayLit()
          Else
            sharedInit = ParseExpr()
          End If
        End If
      End If
    End If

    For vi = 0 To itemCnt - 1 Do
      Dim curArrLen As Integer = aLen(vi)
      Dim curInit As Integer = iInit(vi)
      If curInit < 0 Then
        curInit = sharedInit
      End If
      If (curArrLen = -1) And (curInit >= 0) And (g_nodes(curInit).kind = NdArrayLit) Then
        curArrLen = g_nodes(curInit).childCount
      End If
      Dim id As Integer = NewNode(ndKind)
      If ndKind = NdGlobalVar Then
        g_nodes(id).op = vis
        g_nodes(id).modId = defModId
      End If
      With g_nodes(id)
        .intVal = nPos(vi)
        .lenVal = nLen(vi)
        .left = curInit
        .right = atExpr
        .flags = isVolatile
        .tyKind = tk
        .tyInnerKind = tik
        .tyArrLen = curArrLen
        .tyNamePos = tnPos
        .tyNameLen = tnLen
        .tyArgStart = taStart
        .tyArgCount = taCount
        .descPos = descPos
        .descLen = descLen
      End With
      outBuf(outCnt) = id
      outCnt = outCnt + 1
    End For

    If PPeekKind() = TkComma Then
      PAdvance()
      PSkipNewlines()
    Else
      moreClauses = False
    End If
  End While
End Sub
Public Sub PParseBlock(stopMode As Integer, ByRef outStart, outCount As Integer)
  Dim buf(512) As Integer
  Dim cnt As Integer = 0
  Dim running As Boolean = True
  While running Do
    PSkipNewlines()
    Dim k As Integer = PPeekKind()
    Match With
      Case (k = TkEnd) Or (k = TkEof) Then running = False
      Case (stopMode = 1) And (k = TkElse) Then running = False
      Case (stopMode = 2) And (k = TkCase) Then running = False
      Case _ Then PParseStmtInto(buf, ByRef cnt)
    End Match
  End While
  outStart = g_kidCount
  outCount = cnt
  For i = 0 To cnt - 1 Do
    PushKid(buf(i))
  End For
End Sub
Public Sub PParseStmtInto(outBuf() As Integer, ByRef outCnt As Integer)
  Dim stmtLine As Integer = g_tokens(p_pos).line
  Dim startCnt As Integer = outCnt
  Dim k As Integer = PPeekKind()

  ' Description "..." — attaches to the Dim/Static that follows; standalone is a no-op statement
  Dim descPos As Integer = 0
  Dim descLen As Integer = 0
  If k = TkDescription Then
    PAdvance()
    PExpect(TkStrLit)
    descPos = g_tokens(p_pos - 1).pos
    descLen = g_tokens(p_pos - 1).len
    PAdvance()
    PSkipNewlines()
    k = PPeekKind()
  End If

  ' [Volatile] Dim / Static name[(N | )] [= init], ... As Type [At addr] [= expr | With ( ... ) | (args)], ...
  Dim isVol As Integer = 0
  If k = TkVolatile Then
    isVol = 1
    PAdvance()
    k = PPeekKind()
  End If
  If (k = TkDim) Or (k = TkStatic) Then
    Dim ndKind As Integer = NdDim
    If k = TkStatic Then
      ndKind = NdStaticDim
    End If
    PAdvance()
    PParseVarDeclGroup(ndKind, 0, isVol, 0, descPos, descLen, outBuf, ByRef outCnt)
    For si = startCnt To outCnt - 1 Do
      g_nodes(outBuf(si)).line = stmtLine
    End For
    Return
  End If

  If descLen > 0 Then
    Dim dn As Integer = NewNode(NdDescription)
    g_nodes(dn).intVal = descPos
    g_nodes(dn).lenVal = descLen
    g_nodes(dn).line = stmtLine
    outBuf(outCnt) = dn
    outCnt = outCnt + 1
    Return
  End If

  Dim sid As Integer = ParseStmt()
  g_nodes(sid).line = stmtLine
  outBuf(outCnt) = sid
  outCnt = outCnt + 1
End Sub
