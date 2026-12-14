Public Function PParsePrimary() As Integer
  Dim k As Integer = PPeekKind()

  If k = TkIntLit Then
    Dim id As Integer = NewNode(NdIntLit)
    g_nodes(id).intVal = g_tokens(p_pos).intVal
    g_nodes(id).longVal = g_tokens(p_pos).longVal
    PAdvance()
    Return id
  End If

  If k = TkFloatLit Then
    Dim id As Integer = NewNode(NdFloatLit)
    g_nodes(id).intVal = g_tokens(p_pos).pos
    g_nodes(id).lenVal = g_tokens(p_pos).len
    PAdvance()
    Return id
  End If

  If k = TkTrue Then
    Dim id As Integer = NewNode(NdBoolLit)
    g_nodes(id).intVal = 1
    PAdvance()
    Return id
  End If

  If k = TkFalse Then
    Dim id As Integer = NewNode(NdBoolLit)
    g_nodes(id).intVal = 0
    PAdvance()
    Return id
  End If

  If k = TkStrLit Then
    Dim id As Integer = NewNode(NdStrLit)
    g_nodes(id).intVal = g_tokens(p_pos).pos
    g_nodes(id).lenVal = g_tokens(p_pos).len
    PAdvance()
    Return id
  End If

  If k = TkInterpStart Then
    PAdvance()
    Dim partBuf(64) As Integer
    Dim partCount As Integer = 0
    While (PPeekKind() <> TkInterpEnd) And (PPeekKind() <> TkEof) Do
      If PPeekKind() = TkStrLit Then
        Dim sId As Integer = NewNode(NdStrLit)
        g_nodes(sId).intVal = g_tokens(p_pos).pos
        g_nodes(sId).lenVal = g_tokens(p_pos).len
        PAdvance()
        If partCount < 64 Then
          partBuf(partCount) = sId
          partCount = partCount + 1
        End If
      Else
        If PPeekKind() = TkInterpExprStart Then
          PAdvance()
          PSkipNewlines()
          Dim eId As Integer = ParseExpr()
          PSkipNewlines()
          PExpect(TkInterpExprEnd)
          If partCount < 64 Then
            partBuf(partCount) = eId
            partCount = partCount + 1
          End If
        Else
          Printf(MSG_PARSE_UNEXPECTED_PRIMARY, TokenKindName(PPeekKind()), g_tokens(p_pos).line)
          p_errors = p_errors + 1
          PAdvance()
        End If
      End If
    End While
    PExpect(TkInterpEnd)
    If partCount = 0 Then
      Dim emptyId As Integer = NewNode(NdStrLit)
      g_nodes(emptyId).intVal = 0
      g_nodes(emptyId).lenVal = 0
      Return emptyId
    End If
    If (partCount = 1) And (g_nodes(partBuf(0)).kind = NdStrLit) Then
      Return partBuf(0)
    End If
    Dim id As Integer = NewNode(NdStrInterp)
    g_nodes(id).firstChild = g_kidCount
    g_nodes(id).childCount = partCount
    For pi = 0 To partCount - 1 Do
      PushKid(partBuf(pi))
    End For
    Return id
  End If

  If k = TkLParen Then
    PAdvance()
    PSkipNewlines()
    If PPeekKind() = TkRParen Then
      PAdvance()
      Dim emptyLit As Integer = NewNode(NdArrayLit)
      Return emptyLit
    End If
    Dim first As Integer = ParseExpr()
    PSkipNewlines()
    If PPeekKind() = TkComma Then
      Dim elBuf(64) As Integer
      elBuf(0) = first
      Dim elCount As Integer = 1
      While PPeekKind() = TkComma Do
        PAdvance()
        PSkipNewlines()
        elBuf(elCount) = ParseExpr()
        elCount = elCount + 1
        PSkipNewlines()
      End While
      PExpect(TkRParen)
      Dim litId As Integer = NewNode(NdArrayLit)
      g_nodes(litId).firstChild = g_kidCount
      g_nodes(litId).childCount = elCount
      Dim i As Integer = 0
      While i < elCount Do
        PushKid(elBuf(i))
        i = i + 1
      End While
      Return litId
    End If
    PExpect(TkRParen)
    Return first
  End If

  If k = TkSizeOf Then
    PAdvance()
    PExpect(TkLParen)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdSizeOf)
    With g_nodes(id)
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  Dim castTy As Integer = 0
  Match k With
    Case TkByte Then castTy = TyByte
    Case TkShort Then castTy = TyShort
    Case TkInteger Then castTy = TyInt
    Case TkLong Then castTy = TyLong
    Case TkUByte Then castTy = TyUByte
    Case TkUShort Then castTy = TyUShort
    Case TkUInt Then castTy = TyUInt
    Case TkULong Then castTy = TyULong
    Case TkSingle Then castTy = TySingle
    Case TkDouble Then castTy = TyDouble
    Case TkBoolean Then castTy = TyBoolean
    Case TkPointer, TkString Then castTy = TyPointer
  End Match
  If castTy <> 0 Then
    PAdvance()
    PExpect(TkLParen)
    PSkipNewlines()
    Dim inner As Integer = ParseExpr()
    PSkipNewlines()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdCast)
    g_nodes(id).tyKind = castTy
    g_nodes(id).left = inner
    Return id
  End If

  If k = TkArenaAlloc Then
    PAdvance()
    PExpect(TkLParen)
    Dim arenaArg As Integer = PParseCallArg()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    Dim cntExpr As Integer = -1
    If PPeekKind() = TkComma Then
      PAdvance()
      cntExpr = ParseExpr()
    Else
      cntExpr = NewNode(NdIntLit)
      g_nodes(cntExpr).intVal = 1
      g_nodes(cntExpr).longVal = 1
    End If
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdArenaAlloc)
    With g_nodes(id)
      .op = g_nodes(arenaArg).op
      .left = g_nodes(arenaArg).left
      .right = cntExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkHeapAlloc Then
    PAdvance()
    PExpect(TkLParen)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    Dim cntExpr As Integer = -1
    If PPeekKind() = TkComma Then
      PAdvance()
      cntExpr = ParseExpr()
    Else
      cntExpr = NewNode(NdIntLit)
      g_nodes(cntExpr).intVal = 1
      g_nodes(cntExpr).longVal = 1
    End If
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdHeapAlloc)
    With g_nodes(id)
      .left = cntExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkHeapRealloc Then
    PAdvance()
    PExpect(TkLParen)
    Dim ptrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkComma)
    Dim cntExpr As Integer = ParseExpr()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdHeapRealloc)
    With g_nodes(id)
      .left = ptrExpr
      .right = cntExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkVolatileLoad Then
    PAdvance()
    PExpect(TkLParen)
    Dim addrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdVolatileLoad)
    With g_nodes(id)
      .left = addrExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkVolatileStore Then
    PAdvance()
    PExpect(TkLParen)
    Dim addrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkComma)
    Dim valExpr As Integer = ParseExpr()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdVolatileStore)
    With g_nodes(id)
      .left = addrExpr
      .right = valExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkAddressOf Then
    PAdvance()
    PExpect(TkLParen)
    Dim targetExpr As Integer = ParseExpr()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdAddressOf)
    g_nodes(id).left = targetExpr
    Return id
  End If

  If k = TkPtrRead Then
    PAdvance()
    PExpect(TkLParen)
    Dim addrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdPtrRead)
    With g_nodes(id)
      .left = addrExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkPtrWrite Then
    PAdvance()
    PExpect(TkLParen)
    Dim addrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    PExpect(TkComma)
    Dim valExpr As Integer = ParseExpr()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdPtrWrite)
    With g_nodes(id)
      .left = addrExpr
      .right = valExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If k = TkPtrAdd Then
    PAdvance()
    PExpect(TkLParen)
    Dim ptrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim offExpr As Integer = ParseExpr()
    PExpect(TkRParen)
    Dim id As Integer = NewNode(NdPtrAdd)
    g_nodes(id).left = ptrExpr
    g_nodes(id).right = offExpr
    Return id
  End If

  If (k = TkAtomicLoad) Or (k = TkAtomicStore) Or (k = TkAtomicAdd) Or (k = TkAtomicSub) Or (k = TkAtomicExchange) Or (k = TkAtomicCas) Or (k = TkAtomicFence) Then
    Dim aop As Integer = 0
    Match k With
      Case TkAtomicLoad Then aop = 0
      Case TkAtomicStore Then aop = 1
      Case TkAtomicAdd Then aop = 2
      Case TkAtomicSub Then aop = 3
      Case TkAtomicExchange Then aop = 4
      Case TkAtomicCas Then aop = 5
      Case TkAtomicFence Then aop = 6
    End Match
    PAdvance()
    PExpect(TkLParen)
    Dim id As Integer = NewNode(NdAtomic)
    g_nodes(id).op = aop
    If aop = 6 Then
      PExpect(TkRParen)
      Return id
    End If
    Dim addrExpr As Integer = ParseExpr()
    PExpect(TkComma)
    Dim tk, tik, tnPos, tnLen, taStart, taCount As Integer = 0
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
    Dim valExpr As Integer = -1
    Dim desExpr As Integer = -1
    If aop >= 1 Then
      PExpect(TkComma)
      valExpr = ParseExpr()
    End If
    If aop = 5 Then
      PExpect(TkComma)
      desExpr = ParseExpr()
    End If
    PExpect(TkRParen)
    With g_nodes(id)
      .left = addrExpr
      .right = valExpr
      .third = desExpr
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = taStart
      .tyArgCount = taCount
    End With
    Return id
  End If

  If (k = TkDot) And (p_withDepth > 0) Then
    Return NewNode(NdWithTarget)
  End If

  If k = TkIdent Then
    Dim namePos As Integer = g_tokens(p_pos).pos
    Dim nameLen As Integer = g_tokens(p_pos).len
    Dim nameLine As Integer = g_tokens(p_pos).line
    Dim nameMod As Integer = g_tokens(p_pos).modId
    PAdvance()
    Dim taStart = 0, taCount = 0 As Integer
    If (PPeekKind() = TkLParen) And (PPeekNextKind() = TkOf) Then
      PParseGenericArgs(ByRef taStart, ByRef taCount)
    End If
    If (PPeekKind() = TkWith) And (PPeekNextKind() = TkLParen) Then
      Return PParseWithInit(namePos, nameLen, taStart, taCount)
    End If
    If PPeekKind() = TkLParen Then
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
        .intVal = namePos
        .lenVal = nameLen
        .line = nameLine
        .modId = nameMod
        .firstChild = g_kidCount
        .childCount = argCount
        .tyArgStart = taStart
        .tyArgCount = taCount
      End With
      For i = 0 To argCount - 1 Do
        PushKid(argBuf(i))
      End For
      Return callId
    Else
      Dim varId As Integer = NewNode(NdVar)
      g_nodes(varId).intVal = namePos
      g_nodes(varId).lenVal = nameLen
      g_nodes(varId).line = nameLine
      g_nodes(varId).modId = nameMod
      g_nodes(varId).tyArgStart = taStart
      g_nodes(varId).tyArgCount = taCount
      Return varId
    End If
  End If

  Printf(MSG_PARSE_UNEXPECTED_PRIMARY, TokenKindName(k), g_tokens(p_pos).line)
  p_errors = p_errors + 1
  PAdvance()
  Return NewNode(NdIntLit)
End Function
Public Function PParsePostfix() As Integer
  Dim cur As Integer = PParsePrimary()
  While (PPeekKind() = TkDot) Or (PPeekKind() = TkLParen) Do
    If PPeekKind() = TkDot Then
      PAdvance()
      Dim fPos As Integer = g_tokens(p_pos).pos
      Dim fLen As Integer = g_tokens(p_pos).len
      PExpect(TkIdent)
      Dim fa As Integer = NewNode(NdFieldAccess)
      g_nodes(fa).left = cur
      g_nodes(fa).intVal = fPos
      g_nodes(fa).lenVal = fLen
      cur = fa
    Else
      PAdvance()
      PSkipNewlines()
      Dim argBuf(64) As Integer
      Dim argCnt As Integer = 0
      Dim hasByRef As Boolean = False
      If PPeekKind() <> TkRParen Then
        Dim reading As Boolean = True
        While reading Do
          Dim an As Integer = PParseCallArg()
          If g_nodes(an).op = 1 Then
            hasByRef = True
          End If
          argBuf(argCnt) = an
          argCnt = argCnt + 1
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
      If g_nodes(cur).kind = NdFieldAccess Then
        Dim baseNode As Integer = g_nodes(cur).left
        Dim hasGenBase As Boolean = (baseNode >= 0) And (g_nodes(baseNode).tyArgCount > 0)
        If (argCnt = 1) And (Not hasGenBase) And (Not hasByRef) Then
          Dim ia As Integer = NewNode(NdIndexAccess)
          g_nodes(ia).left = cur
          g_nodes(ia).right = g_nodes(argBuf(0)).left
          cur = ia
        Else
          If hasByRef Then
            Dim ic As Integer = NewNode(NdIndirectCall)
            With g_nodes(ic)
              .left = cur
              .firstChild = g_kidCount
              .childCount = argCnt
            End With
            For ai = 0 To argCnt - 1 Do
              PushKid(argBuf(ai))
            End For
            cur = ic
          Else
            Dim ui As Integer = NewNode(NdUnionInit)
            With g_nodes(ui)
              .left = baseNode
              .intVal = g_nodes(cur).intVal
              .lenVal = g_nodes(cur).lenVal
              .firstChild = g_kidCount
              .childCount = argCnt
            End With
            For ai = 0 To argCnt - 1 Do
              PushKid(g_nodes(argBuf(ai)).left)
            End For
            cur = ui
          End If
        End If
      Else
        If (argCnt = 1) And (Not hasByRef) Then
          Dim ia As Integer = NewNode(NdIndexAccess)
          g_nodes(ia).left = cur
          g_nodes(ia).right = g_nodes(argBuf(0)).left
          cur = ia
        Else
          Dim ic As Integer = NewNode(NdIndirectCall)
          With g_nodes(ic)
            .left = cur
            .firstChild = g_kidCount
            .childCount = argCnt
          End With
          For ai = 0 To argCnt - 1 Do
            PushKid(argBuf(ai))
          End For
          cur = ic
        End If
      End If
    End If
  End While
  Return cur
End Function
Public Function PParseUnary() As Integer
  If PPeekKind() = TkMinus Then
    PAdvance()
    Dim inner As Integer = PParseUnary()
    Dim id As Integer = NewNode(NdNeg)
    g_nodes(id).left = inner
    Return id
  End If
  If PPeekKind() = TkAwait Then
    PAdvance()
    Dim inner As Integer = PParseUnary()
    Dim id As Integer = NewNode(NdAwait)
    g_nodes(id).left = inner
    Return id
  End If
  Return PParsePostfix()
End Function
