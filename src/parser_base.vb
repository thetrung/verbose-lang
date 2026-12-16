Public Static p_pos = 0, p_errors = 0, p_withDepth = 0, p_target = 0, p_blockIfDepth = 0 As Integer
Public Sub PSetTarget(targetId As Integer)
  p_target = targetId
End Sub
Public Function PPeekKind() As Integer
  If p_pos >= g_tokCount Then
    Return TkEof
  End If
  Return g_tokens(p_pos).kind
End Function
Public Function PPeekNextKind() As Integer
  If (p_pos + 1) >= g_tokCount Then
    Return TkEof
  End If
  Return g_tokens(p_pos + 1).kind
End Function
Public Sub PAdvance()
  If p_pos < g_tokCount Then
    p_pos = p_pos + 1
  End If
End Sub
Public Sub PSkipNewlines()
  While PPeekKind() = TkNewline Do
    PAdvance()
  End While
End Sub
Public Sub PExpect(k As Integer)
  If PPeekKind() <> k Then
    ' The Do miss is the repeat-offender grammar rule (While/For headers end
    ' with Do) — name the rule and show the shape instead of a bare token
    ' mismatch, so every failure teaches it. Only loop headers expect Do.
    If k = TkDo Then
      Printf(MSG_PARSE_EXPECT_DO, TokenKindName(PPeekKind()), g_tokens(p_pos).line)
    Else
      Printf(MSG_PARSE_EXPECT, TokenKindName(k), TokenKindName(PPeekKind()), g_tokens(p_pos).line)
    End If
    p_errors = p_errors + 1
  End If
  PAdvance()
End Sub
' v0.18.0: per-target C type aliases — pure parse-time sugar, disappears before TA.
' Returns the mapped TypeKind, or -1 when the name is not a c_* alias.
Public Function PCTypeOf(namePos, nameLen As Integer) As Integer
  If SliceEqualsStr(namePos, nameLen, "c_int", 5) Then Return TyInt
  If SliceEqualsStr(namePos, nameLen, "c_uint", 6) Then Return TyUInt
  If SliceEqualsStr(namePos, nameLen, "c_char", 6) Then Return TyByte
  If SliceEqualsStr(namePos, nameLen, "c_void_ptr", 10) Then Return TyPointer
  If SliceEqualsStr(namePos, nameLen, "c_long", 6) Then
    If (p_target = TgtLinuxX64) Or (p_target = TgtMacosArm64) Or (p_target = TgtLinuxArm64) Then
      Return TyLong
    End If
    Return TyInt
  End If
  If SliceEqualsStr(namePos, nameLen, "c_size_t", 8) Then
    If p_target = TgtArmM Then
      Return TyUInt
    End If
    Return TyULong
  End If
  If SliceEqualsStr(namePos, nameLen, "c_ssize_t", 9) Then
    If p_target = TgtArmM Then
      Return TyInt
    End If
    Return TyLong
  End If
  Return -1
End Function
Public Sub PParseBaseType(ByRef outKind, outNamePos, outNameLen As Integer)
  outNamePos = 0
  outNameLen = 0
  Dim k As Integer = PPeekKind()
  Match k With
    Case TkInteger Then outKind = TyInt
    Case TkByte Then outKind = TyByte
    Case TkShort Then outKind = TyShort
    Case TkLong Then outKind = TyLong
    Case TkUByte Then outKind = TyUByte
    Case TkUShort Then outKind = TyUShort
    Case TkUInt Then outKind = TyUInt
    Case TkULong Then outKind = TyULong
    Case TkBoolean Then outKind = TyBoolean
    Case TkPointer, TkString Then outKind = TyPointer
    Case TkArena Then outKind = TyArena
    Case TkNothing Then outKind = TyNothing
    Case TkSingle Then outKind = TySingle
    Case TkDouble Then outKind = TyDouble
    Case TkIdent Then
      Dim cK As Integer = PCTypeOf(g_tokens(p_pos).pos, g_tokens(p_pos).len)
      If cK >= 0 Then
        outKind = cK
      Else
        outKind = TyStruct
        outNamePos = g_tokens(p_pos).pos
        outNameLen = g_tokens(p_pos).len
      End If
    Case _ Then
      Printf(MSG_PARSE_EXPECT_TYPE, TokenKindName(k), g_tokens(p_pos).line)
      p_errors = p_errors + 1
      outKind = TyInt
  End Match
  PAdvance()
End Sub
Public Sub PParseGenericParams(ByRef outStart, outCount As Integer)
  outStart = 0
  outCount = 0
  If (PPeekKind() <> TkLParen) Or (PPeekNextKind() <> TkOf) Then
    Return
  End If
  PAdvance()
  PAdvance()
  PSkipNewlines()
  Dim pBuf(16) As Integer
  Dim pCnt As Integer = 0
  Dim reading As Boolean = True
  While reading And (PPeekKind() <> TkEof) Do
    Dim nPos = g_tokens(p_pos).pos, nLen = g_tokens(p_pos).len As Integer
    PExpect(TkIdent)
    Dim tr As Integer = NewNode(NdTypeRef)
    g_nodes(tr).tyKind = TyStruct
    g_nodes(tr).tyNamePos = nPos
    g_nodes(tr).tyNameLen = nLen
    If pCnt < 16 Then
      pBuf(pCnt) = tr
      pCnt = pCnt + 1
    End If
    PSkipNewlines()
    If PPeekKind() = TkComma Then
      PAdvance()
      PSkipNewlines()
    Else
      reading = False
    End If
  End While
  PExpect(TkRParen)
  outStart = g_kidCount
  outCount = pCnt
  For i = 0 To pCnt - 1 Do
    PushKid(pBuf(i))
  End For
End Sub
Public Sub PParseGenericArgs(ByRef outStart, outCount As Integer)
  outStart = 0
  outCount = 0
  If (PPeekKind() <> TkLParen) Or (PPeekNextKind() <> TkOf) Then
    Return
  End If
  PAdvance()
  PAdvance()
  PSkipNewlines()
  Dim aBuf(16) As Integer
  Dim aCnt As Integer = 0
  Dim reading As Boolean = True
  While reading And (PPeekKind() <> TkEof) Do
    Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, subStart = 0, subCount = 0 As Integer
    PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef subStart, ByRef subCount)
    Dim tr As Integer = NewNode(NdTypeRef)
    With g_nodes(tr)
      .tyKind = tk
      .tyInnerKind = tik
      .tyNamePos = tnPos
      .tyNameLen = tnLen
      .tyArgStart = subStart
      .tyArgCount = subCount
    End With
    If aCnt < 16 Then
      aBuf(aCnt) = tr
      aCnt = aCnt + 1
    End If
    PSkipNewlines()
    If PPeekKind() = TkComma Then
      PAdvance()
      PSkipNewlines()
    Else
      reading = False
    End If
  End While
  PExpect(TkRParen)
  outStart = g_kidCount
  outCount = aCnt
  For i = 0 To aCnt - 1 Do
    PushKid(aBuf(i))
  End For
End Sub
Public Function PPeekAt(offset As Integer) As Integer
  If (p_pos + offset) >= g_tokCount Then
    Return TkEof
  End If
  Return g_tokens(p_pos + offset).kind
End Function
Public Function PIsNamedFpParam() As Boolean
  If PPeekKind() <> TkIdent Then
    Return False
  End If
  Dim k1 As Integer = PPeekAt(1)
  If k1 = TkAs Then
    Return True
  End If
  If k1 = TkLParen Then
    If PPeekAt(2) = TkOf Then
      Return False
    End If
    Dim off As Integer = 2
    If PPeekAt(off) = TkIntLit Then
      off = off + 1
    End If
    If PPeekAt(off) = TkRParen Then
      Return PPeekAt(off + 1) = TkAs
    End If
    Return False
  End If
  If k1 = TkComma Then
    Dim off As Integer = 1
    While PPeekAt(off) = TkComma Do
      off = off + 1
      While PPeekAt(off) = TkNewline Do
        off = off + 1
      End While
      If PPeekAt(off) <> TkIdent Then
        Return False
      End If
      off = off + 1
      If PPeekAt(off) = TkLParen Then
        off = off + 1
        If PPeekAt(off) = TkIntLit Then
          off = off + 1
        End If
        If PPeekAt(off) <> TkRParen Then
          Return False
        End If
        off = off + 1
      End If
    End While
    Return PPeekAt(off) = TkAs
  End If
  Return False
End Function
Public Function PParseFuncPtrType(isSub As Integer) As Integer
  PAdvance()
  PExpect(TkLParen)
  PSkipNewlines()
  Dim pBuf(64) As Integer
  Dim pCnt As Integer = 0
  If PPeekKind() <> TkRParen Then
    Dim grpStart As Integer = 0
    Dim grpByRef As Integer = 0
    Dim reading As Boolean = True
    While reading And (PPeekKind() <> TkEof) Do
      PSkipNewlines()
      Dim isByRef As Integer = grpByRef
      If PPeekKind() = TkByRef Then
        isByRef = 1
        grpByRef = 1
        PAdvance()
      End If
      If PIsNamedFpParam() Then
        Dim pPos As Integer = g_tokens(p_pos).pos
        Dim pLen As Integer = g_tokens(p_pos).len
        PAdvance()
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
        Dim pn As Integer = NewNode(NdParam)
        With g_nodes(pn)
          .op = isByRef
          .intVal = pPos
          .lenVal = pLen
          .tyArrLen = arrLen
        End With
        pBuf(pCnt) = pn
        pCnt = pCnt + 1
        If PPeekKind() = TkAs Then
          PAdvance()
          Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, taStart = 0, taCount = 0 As Integer
          PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
          For gi = grpStart To pCnt - 1 Do
            With g_nodes(pBuf(gi))
              .tyKind = tk
              .tyInnerKind = tik
              .tyNamePos = tnPos
              .tyNameLen = tnLen
              .tyArgStart = taStart
              .tyArgCount = taCount
            End With
          End For
          grpStart = pCnt
          grpByRef = 0
        End If
      Else
        Dim tk = 0, tik = 0, tnPos = 0, tnLen = 0, taStart = 0, taCount = 0 As Integer
        PParseTypeSpec(ByRef tk, ByRef tik, ByRef tnPos, ByRef tnLen, ByRef taStart, ByRef taCount)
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
        Dim pn As Integer = NewNode(NdParam)
        With g_nodes(pn)
          .op = isByRef
          .tyKind = tk
          .tyInnerKind = tik
          .tyArrLen = arrLen
          .tyNamePos = tnPos
          .tyNameLen = tnLen
          .tyArgStart = taStart
          .tyArgCount = taCount
        End With
        pBuf(pCnt) = pn
        pCnt = pCnt + 1
        grpStart = pCnt
        grpByRef = 0
      End If
      PSkipNewlines()
      If PPeekKind() = TkComma Then
        PAdvance()
        PSkipNewlines()
      Else
        reading = False
      End If
    End While
    If pCnt > grpStart Then
      PExpect(TkAs)
    End If
  End If
  PExpect(TkRParen)
  Dim retNode As Integer = -1
  If isSub = 0 Then
    PExpect(TkAs)
    Dim rk = 0, rik = 0, rnPos = 0, rnLen = 0, rTaStart = 0, rTaCount = 0 As Integer
    PParseTypeSpec(ByRef rk, ByRef rik, ByRef rnPos, ByRef rnLen, ByRef rTaStart, ByRef rTaCount)
    retNode = NewNode(NdTypeRef)
    With g_nodes(retNode)
      .tyKind = rk
      .tyInnerKind = rik
      .tyNamePos = rnPos
      .tyNameLen = rnLen
      .tyArgStart = rTaStart
      .tyArgCount = rTaCount
    End With
  End If
  Dim sigId As Integer = NewNode(NdFuncPtrType)
  With g_nodes(sigId)
    .op = isSub
    .left = retNode
    .firstChild = g_kidCount
    .childCount = pCnt
  End With
  For i = 0 To pCnt - 1 Do
    PushKid(pBuf(i))
  End For
  Return sigId
End Function
Public Sub PParseTypeSpec(ByRef outKind, outInnerKind, outNamePos, outNameLen, outTaStart, outTaCount As Integer)
  outInnerKind = TyNothing
  outNamePos = 0
  outNameLen = 0
  outTaStart = 0
  outTaCount = 0
  If PPeekKind() = TkFuncPtr Then
    outKind = TyFuncPtr
    outNamePos = PParseFuncPtrType(0)
    Return
  End If
  If PPeekKind() = TkSubPtr Then
    outKind = TyFuncPtr
    outNamePos = PParseFuncPtrType(1)
    Return
  End If
  If PPeekKind() = TkTask Then
    outKind = TyTask
    PAdvance()
    If PPeekKind() = TkLParen Then
      PAdvance()
      If PPeekKind() = TkFuncPtr Then
        outInnerKind = TyFuncPtr
        outNamePos = PParseFuncPtrType(0)
      Else
        If PPeekKind() = TkSubPtr Then
          outInnerKind = TyFuncPtr
          outNamePos = PParseFuncPtrType(1)
        Else
          PParseBaseType(ByRef outInnerKind, ByRef outNamePos, ByRef outNameLen)
          If (outInnerKind = TyStruct) And (PPeekKind() = TkLParen) And (PPeekNextKind() = TkOf) Then
            PParseGenericArgs(ByRef outTaStart, ByRef outTaCount)
          End If
        End If
      End If
      PExpect(TkRParen)
    End If
    Return
  End If
  PParseBaseType(ByRef outKind, ByRef outNamePos, ByRef outNameLen)
  If (outKind = TyStruct) And (PPeekKind() = TkLParen) And (PPeekNextKind() = TkOf) Then
    PParseGenericArgs(ByRef outTaStart, ByRef outTaCount)
  End If
End Sub
Public Function PParseCallArg() As Integer
  Dim isByRef As Integer = 0
  If PPeekKind() = TkByRef Then
    isByRef = 1
    PAdvance()
  End If
  Dim eId As Integer = ParseExpr()
  Dim argId As Integer = NewNode(NdArg)
  g_nodes(argId).op = isByRef
  g_nodes(argId).left = eId
  Return argId
End Function
Public Function PParseWithInit(structNamePos, structNameLen, taStart, taCount As Integer) As Integer
  PExpect(TkWith)
  PExpect(TkLParen)
  PSkipNewlines()
  Dim fiBuf(64) As Integer, fiCount = 0 As Integer
  While (PPeekKind() <> TkRParen) And (PPeekKind() <> TkEof) Do
    Dim fPos = g_tokens(p_pos).pos, fLen = g_tokens(p_pos).len As Integer
    PExpect(TkIdent)
    PExpect(TkEq)
    Dim valExpr As Integer = ParseExpr()
    Dim fiId As Integer = NewNode(NdFieldInit)
    g_nodes(fiId).intVal = fPos
    g_nodes(fiId).lenVal = fLen
    g_nodes(fiId).left = valExpr
    fiBuf(fiCount) = fiId
    fiCount = fiCount + 1
    PSkipNewlines()
    If PPeekKind() = TkComma Then
      PAdvance()
      PSkipNewlines()
    End If
  End While
  PExpect(TkRParen)

  Dim initId As Integer = NewNode(NdStructInit)
  With g_nodes(initId)
    .intVal = structNamePos
    .lenVal = structNameLen
    .firstChild = g_kidCount
    .childCount = fiCount
    .tyArgStart = taStart
    .tyArgCount = taCount
  End With
  For i = 0 To fiCount - 1 Do
    PushKid(fiBuf(i))
  End For
  Return initId
End Function
Public Function PParseArrayLit() As Integer
  PExpect(TkLParen)
  PSkipNewlines()
  Dim elBuf(64) As Integer
  Dim elCount As Integer = 0
  If PPeekKind() <> TkRParen Then
    Dim reading As Boolean = True
    While reading Do
      elBuf(elCount) = ParseExpr()
      elCount = elCount + 1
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
  Dim litId As Integer = NewNode(NdArrayLit)
  g_nodes(litId).firstChild = g_kidCount
  g_nodes(litId).childCount = elCount
  For i = 0 To elCount - 1 Do
    PushKid(elBuf(i))
  End For
  Return litId
End Function
