Public Function ParseStmt() As Integer
  Dim k As Integer = PPeekKind()

  ' Return [expr]
  If k = TkReturn Then
    PAdvance()
    Dim id As Integer = NewNode(NdReturn)
    Dim nk As Integer = PPeekKind()
    If (nk <> TkNewline) And (nk <> TkEof) And (nk <> TkEnd) Then
      g_nodes(id).left = ParseExpr()
    End If
    Return id
  End If

  ' Label name
  If k = TkLabel Then
    PAdvance()
    Dim lPos As Integer = g_tokens(p_pos).pos
    Dim lLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    Dim id As Integer = NewNode(NdLabel)
    g_nodes(id).intVal = lPos
    g_nodes(id).lenVal = lLen
    Return id
  End If

  ' GoTo name
  If k = TkGoTo Then
    PAdvance()
    Dim lPos As Integer = g_tokens(p_pos).pos
    Dim lLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    Dim id As Integer = NewNode(NdGoTo)
    g_nodes(id).intVal = lPos
    g_nodes(id).lenVal = lLen
    Return id
  End If

  ' Break
  If k = TkBreak Then
    PAdvance()
    Return NewNode(NdBreak)
  End If

  ' Continue
  If k = TkContinue Then
    PAdvance()
    Return NewNode(NdContinue)
  End If

  ' Defer <stmt> | Defer ... End Defer
  If k = TkDefer Then
    PAdvance()
    Dim isInline As Integer = 0
    Dim bStart = 0, bCount = 0 As Integer
    If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
      isInline = 1
      Dim sBuf(32) As Integer
      Dim sCnt As Integer = 0
      PParseStmtInto(sBuf, ByRef sCnt)
      bStart = g_kidCount
      bCount = sCnt
      For si = 0 To sCnt - 1 Do
        PushKid(sBuf(si))
      End For
    Else
      PParseBlock(0, ByRef bStart, ByRef bCount)
      PExpect(TkEnd)
      PExpect(TkDefer)
    End If
    Dim id As Integer = NewNode(NdDefer)
    With g_nodes(id)
      .op = isInline
      .firstChild = bStart
      .childCount = bCount
    End With
    Return id
  End If

  ' Await expr (statement form for Async Sub / Task)
  If k = TkAwait Then
    Dim awExpr As Integer = PParseUnary()
    Dim stmtId As Integer = NewNode(NdExprStmt)
    g_nodes(stmtId).left = awExpr
    Return stmtId
  End If

  ' Assert cond [, msg]
  If k = TkAssert Then
    Dim lineNum As Integer = g_tokens(p_pos).line
    PAdvance()
    Dim condId As Integer = ParseExpr()
    Dim msgId As Integer = -1
    If PPeekKind() = TkComma Then
      PAdvance()
      msgId = ParseExpr()
    End If
    Dim id As Integer = NewNode(NdAssert)
    g_nodes(id).intVal = lineNum
    g_nodes(id).left = condId
    g_nodes(id).right = msgId
    Return id
  End If

  ' If cond Then ... [Else ...] End If
  '   (single-line form: If cond Then stmt [Else stmt] — no End If needed)
  If k = TkIf Then
    PAdvance()
    Dim condId As Integer = ParseExpr()
    PExpect(TkThen)
    Dim thenStart As Integer = 0
    Dim thenCount As Integer = 0
    Dim elseStart As Integer = 0
    Dim elseCount As Integer = 0
    If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
      ' The Then body starts on the same line as Then: parse exactly one statement.
      ' This enables the single-line form `If c Then stmt [Else stmt]` (no End If)
      ' while keeping the legacy one-line form `If c Then stmt [Else stmt] End If`.
      Dim sBuf(32) As Integer
      Dim sCnt As Integer = 0
      PParseStmtInto(sBuf, ByRef sCnt)
      thenStart = g_kidCount
      thenCount = sCnt
      For si = 0 To sCnt - 1 Do
        PushKid(sBuf(si))
      End For
      ' Remember whether the next meaningful token sits on the same line: a
      ' same-line trailing End If always binds to this single-line If (legacy
      ' form); a next-line End If binds here only when no block-form If is open.
      Dim sameLineEnd As Integer = 0
      If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
        sameLineEnd = 1
      End If
      ' Move to the next meaningful token (past any newline) to decide whether
      ' an Else or a trailing End If follows on the same line or the next line.
      PSkipNewlines()
      If PPeekKind() = TkElse Then
        PAdvance()
        If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
          ' Same-line Else: one statement, optionally followed by a trailing End If
          Dim eBuf(32) As Integer
          Dim eCnt As Integer = 0
          PParseStmtInto(eBuf, ByRef eCnt)
          elseStart = g_kidCount
          elseCount = eCnt
          For ei = 0 To eCnt - 1 Do
            PushKid(eBuf(ei))
          End For
          ' Consume a trailing End If if present: a same-line End If always
          ' binds here (legacy form); a next-line End If binds here only when
          ' no block-form If is open — inside a block If it closes that If.
          Dim savePos As Integer = p_pos
          Dim endIfSameLine As Integer = 0
          If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
            endIfSameLine = 1
          End If
          PSkipNewlines()
          Dim endIfHere As Integer = 0
          If (PPeekKind() = TkEnd) And (PPeekNextKind() = TkIf) Then
            endIfHere = 1
          End If
          If (endIfHere = 1) And ((endIfSameLine = 1) Or (p_blockIfDepth = 0)) Then
            PExpect(TkEnd)
            PExpect(TkIf)
          Else
            p_pos = savePos
          End If
        Else
          ' Next-line Else: block body, End If required
          PParseBlock(0, ByRef elseStart, ByRef elseCount)
          PExpect(TkEnd)
          PExpect(TkIf)
        End If
      Else
        ' No Else: consume a trailing End If if present (legacy one-line form).
        ' A next-line End If binds here only when no block-form If is open;
        ' inside a block If it closes that enclosing If instead (fix 2026-12-17).
        Dim endIfHere As Integer = 0
        If (PPeekKind() = TkEnd) And (PPeekNextKind() = TkIf) Then
          endIfHere = 1
        End If
        If (endIfHere = 1) And ((sameLineEnd = 1) Or (p_blockIfDepth = 0)) Then
          PExpect(TkEnd)
          PExpect(TkIf)
        End If
      End If
    Else
      p_blockIfDepth = p_blockIfDepth + 1
      PParseBlock(1, ByRef thenStart, ByRef thenCount)
      If PPeekKind() = TkElse Then
        PAdvance()
        PParseBlock(0, ByRef elseStart, ByRef elseCount)
      End If
      PExpect(TkEnd)
      PExpect(TkIf)
      p_blockIfDepth = p_blockIfDepth - 1
    End If
    Dim id As Integer = NewNode(NdIf)
    With g_nodes(id)
      .left = condId
      .firstChild = thenStart
      .childCount = thenCount
      .extraStart = elseStart
      .extraCount = elseCount
    End With
    Return id
  End If

  ' While [Do] cond [Do] ... End While — trailing Do is optional (v0.18.0);
  ' the MSG_PARSE_EXPECT_DO diagnostic in PExpect stays as a safety net.
  If k = TkWhile Then
    PAdvance()
    Dim condId As Integer = ParseExpr()
    If PPeekKind() = TkDo Then
      PAdvance()
    End If
    Dim bodyStart As Integer = 0
    Dim bodyCount As Integer = 0
    PParseBlock(0, ByRef bodyStart, ByRef bodyCount)
    PExpect(TkEnd)
    PExpect(TkWhile)
    Dim id As Integer = NewNode(NdWhile)
    g_nodes(id).left = condId
    g_nodes(id).firstChild = bodyStart
    g_nodes(id).childCount = bodyCount
    Return id
  End If

  ' With target ... End With
  If k = TkWith Then
    PAdvance()
    Dim tgtExpr As Integer = ParseExpr()
    p_withDepth = p_withDepth + 1
    Dim bodyStart As Integer = 0
    Dim bodyCount As Integer = 0
    PParseBlock(0, ByRef bodyStart, ByRef bodyCount)
    p_withDepth = p_withDepth - 1
    PExpect(TkEnd)
    PExpect(TkWith)
    Dim id As Integer = NewNode(NdWith)
    g_nodes(id).left = tgtExpr
    g_nodes(id).firstChild = bodyStart
    g_nodes(id).childCount = bodyCount
    Return id
  End If

  ' For var = start To [finish] [Do] ... End For — trailing Do optional
  If k = TkFor Then
    PAdvance()
    Dim varPos As Integer = g_tokens(p_pos).pos
    Dim varLen As Integer = g_tokens(p_pos).len
    PExpect(TkIdent)
    PExpect(TkEq)
    Dim startE As Integer = ParseExpr()
    PExpect(TkTo)
    Dim finishE As Integer = ParseExpr()
    If PPeekKind() = TkDo Then
      PAdvance()
    End If
    Dim bodyStart As Integer = 0
    Dim bodyCount As Integer = 0
    PParseBlock(0, ByRef bodyStart, ByRef bodyCount)
    PExpect(TkEnd)
    PExpect(TkFor)
    Dim id As Integer = NewNode(NdFor)
    With g_nodes(id)
      .intVal = varPos
      .lenVal = varLen
      .left = startE
      .right = finishE
      .firstChild = bodyStart
      .childCount = bodyCount
    End With
    Return id
  End If

  ' Select Case target ... Case e1, e2 ... [Case Else ...] End Select (desugared to NdMatch)
  If k = TkSelect Then
    PAdvance()
    PExpect(TkCase)
    Dim targetE As Integer = ParseExpr()
    PSkipNewlines()
    Dim armBuf(64) As Integer
    Dim armCount As Integer = 0
    While PPeekKind() = TkCase Do
      PAdvance()
      Dim isWild As Integer = 0
      Dim valBuf(32) As Integer
      Dim valCount As Integer = 0
      Dim bStart As Integer = 0
      Dim bCount As Integer = 0
      If PPeekKind() = TkElse Then
        PAdvance()
        isWild = 1
        PParseBlock(0, ByRef bStart, ByRef bCount)
      Else
        Dim reading As Boolean = True
        While reading Do
          valBuf(valCount) = ParseExpr()
          valCount = valCount + 1
          If PPeekKind() = TkComma Then
            PAdvance()
          Else
            reading = False
          End If
        End While
        PParseBlock(2, ByRef bStart, ByRef bCount)
      End If
      Dim armId As Integer = NewNode(NdMatchArm)
      With g_nodes(armId)
        .op = isWild
        .flags = 0
        .left = -1
        .firstChild = bStart
        .childCount = bCount
        .extraStart = g_kidCount
        .extraCount = valCount
      End With
      Dim vi As Integer = 0
      While vi < valCount Do
        PushKid(valBuf(vi))
        vi = vi + 1
      End While
      armBuf(armCount) = armId
      armCount = armCount + 1
      PSkipNewlines()
    End While
    PExpect(TkEnd)
    PExpect(TkSelect)
    Dim matchId As Integer = NewNode(NdMatch)
    With g_nodes(matchId)
      .op = 0
      .left = targetE
      .firstChild = g_kidCount
      .childCount = armCount
    End With
    For bi = 0 To armCount - 1 Do
      PushKid(armBuf(bi))
    End For
    Return matchId
  End If

  ' Match [expr] With
  '   Case pat1 [, pat2 ...] [When guard] Then <stmt> | <block>
  '   Case _ [When guard] Then <stmt> | <block>
  '   Case Else [When guard] [Then] <stmt> | <block>
  ' End Match
  If k = TkMatch Then
    PAdvance()
    Dim isCondMatch As Integer = 0
    Dim scrutinee As Integer = -1
    If PPeekKind() = TkWith Then
      isCondMatch = 1
      scrutinee = NewNode(NdBoolLit)
      g_nodes(scrutinee).intVal = 1
    Else
      scrutinee = ParseExpr()
    End If
    PExpect(TkWith)
    PSkipNewlines()
    Dim armBuf(128) As Integer
    Dim armCount As Integer = 0
    While PPeekKind() = TkCase Do
      PAdvance()
      Dim isWild As Integer = 0
      Dim valBuf(32) As Integer
      Dim valCount As Integer = 0
      If PPeekKind() = TkElse Then
        isWild = 1
        PAdvance()
      Else
        If (PPeekKind() = TkIdent) And (g_tokens(p_pos).len = 1) And (g_srcPool(g_tokens(p_pos).pos) = 95) Then
          isWild = 1
          PAdvance()
        Else
          Dim reading As Boolean = True
          While reading Do
            valBuf(valCount) = ParseExpr()
            valCount = valCount + 1
            If PPeekKind() = TkComma Then
              PAdvance()
              PSkipNewlines()
            Else
              reading = False
            End If
          End While
        End If
      End If

      Dim guardExpr As Integer = -1
      If PPeekKind() = TkWhen Then
        PAdvance()
        guardExpr = ParseExpr()
      End If

      If PPeekKind() = TkThen Then
        PAdvance()
      Else
        If isWild = 0 Then
          PExpect(TkThen)
        End If
      End If

      Dim isInline As Integer = 0
      Dim bStart = 0, bCount = 0 As Integer
      If (PPeekKind() <> TkNewline) And (PPeekKind() <> TkEof) Then
        isInline = 1
        Dim sBuf(32) As Integer
        Dim sCnt As Integer = 0
        PParseStmtInto(sBuf, ByRef sCnt)
        bStart = g_kidCount
        bCount = sCnt
        For si = 0 To sCnt - 1 Do
          PushKid(sBuf(si))
        End For
      Else
        PParseBlock(2, ByRef bStart, ByRef bCount)
      End If

      Dim armId As Integer = NewNode(NdMatchArm)
      With g_nodes(armId)
        .op = isWild
        .flags = isInline
        .left = guardExpr
        .firstChild = bStart
        .childCount = bCount
        .extraStart = g_kidCount
        .extraCount = valCount
      End With
      For vi = 0 To valCount - 1 Do
        PushKid(valBuf(vi))
      End For
      If armCount < 128 Then
        armBuf(armCount) = armId
        armCount = armCount + 1
      End If
      PSkipNewlines()
    End While
    PExpect(TkEnd)
    PExpect(TkMatch)
    Dim matchId As Integer = NewNode(NdMatch)
    With g_nodes(matchId)
      .op = isCondMatch
      .left = scrutinee
      .firstChild = g_kidCount
      .childCount = armCount
    End With
    For ai = 0 To armCount - 1 Do
      PushKid(armBuf(ai))
    End For
    Return matchId
  End If

  ' Postfix expression or Assignment (id = e, a.b = e, arr(i) = e, r.data(i) = e)
  Dim lhs As Integer = PParsePostfix()
  If PPeekKind() = TkEq Then
    PAdvance()
    Dim rhs As Integer = ParseExpr()
    Dim lk As Integer = g_nodes(lhs).kind
    If lk = NdVar Then
      Dim id As Integer = NewNode(NdAssign)
      g_nodes(id).intVal = g_nodes(lhs).intVal
      g_nodes(id).lenVal = g_nodes(lhs).lenVal
      g_nodes(id).left = rhs
      Return id
    End If
    If lk = NdFieldAccess Then
      Dim id As Integer = NewNode(NdFieldAssign)
      With g_nodes(id)
        .left = g_nodes(lhs).left
        .intVal = g_nodes(lhs).intVal
        .lenVal = g_nodes(lhs).lenVal
        .right = rhs
      End With
      Return id
    End If
    If lk = NdIndexAccess Then
      Dim id As Integer = NewNode(NdIndexAssign)
      g_nodes(id).left = g_nodes(lhs).left
      g_nodes(id).right = g_nodes(lhs).right
      g_nodes(id).third = rhs
      Return id
    End If
    If (lk = NdCall) And (g_nodes(lhs).childCount = 1) Then
      Dim baseVar As Integer = NewNode(NdVar)
      g_nodes(baseVar).intVal = g_nodes(lhs).intVal
      g_nodes(baseVar).lenVal = g_nodes(lhs).lenVal
      Dim argNode As Integer = g_kids(g_nodes(lhs).firstChild)
      Dim id As Integer = NewNode(NdIndexAssign)
      g_nodes(id).left = baseVar
      g_nodes(id).right = g_nodes(argNode).left
      g_nodes(id).third = rhs
      Return id
    End If
    Printf(MSG_PARSE_INVALID_ASSIGN, g_tokens(p_pos).line)
    p_errors = p_errors + 1
  End If

  Dim stmtId As Integer = NewNode(NdExprStmt)
  g_nodes(stmtId).left = lhs
  Return stmtId
End Function
Public Sub PParseParamList(allowEllipsis As Integer, paramBuf() As Integer, ByRef paramCount, outIsVar As Integer)
  paramCount = 0
  outIsVar = 0
  PSkipNewlines()
  If PPeekKind() = TkRParen Then
    Return
  End If
  Dim grpStart As Integer = 0
  Dim grpByRef As Integer = 0
  Dim reading As Boolean = True
  While reading Do
    PSkipNewlines()
    If (allowEllipsis = 1) And (PPeekKind() = TkEllipsis) Then
      If paramCount > grpStart Then
        PExpect(TkAs)
      End If
      outIsVar = 1
      PAdvance()
      reading = False
    Else
      Dim isByRef As Integer = grpByRef
      If PPeekKind() = TkByRef Then
        isByRef = 1
        grpByRef = 1
        PAdvance()
      End If
      Dim pPos As Integer = g_tokens(p_pos).pos
      Dim pLen As Integer = g_tokens(p_pos).len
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
        End If
      End If
      Dim pNode As Integer = NewNode(NdParam)
      With g_nodes(pNode)
        .op = isByRef
        .intVal = pPos
        .lenVal = pLen
        .tyArrLen = arrLen
      End With
      paramBuf(paramCount) = pNode
      paramCount = paramCount + 1

      If PPeekKind() = TkAs Then
        PAdvance()
        Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, taStart = 0, taCount = 0 As Integer
        PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
        For gi = grpStart To paramCount - 1 Do
          Dim pn As Integer = paramBuf(gi)
          With g_nodes(pn)
            .tyKind = tk
            .tyInnerKind = tik
            .tyNamePos = tnPos
            .tyNameLen = tnLen
            .tyArgStart = taStart
            .tyArgCount = taCount
          End With
        End For
        grpStart = paramCount
        grpByRef = 0
      End If

      PSkipNewlines()
      If PPeekKind() = TkComma Then
        PAdvance()
        PSkipNewlines()
      Else
        reading = False
      End If
    End If
  End While
  If paramCount > grpStart Then
    PExpect(TkAs)
  End If
End Sub
Public Function PIsOverloadableOp(k As Integer) As Boolean
  Match k With
    Case TkPlus, TkMinus, TkStar, TkSlash, TkMod, TkAmp, TkEq, TkNeq, TkLt, TkGt, TkLe, TkGe, TkAnd, TkOr, TkXor, TkShl, TkShr, TkNot Then Return True
    Case _ Then Return False
  End Match
End Function
