Public Function LexerLoadFile(ByRef arena As Arena, pathPos, pathLen As Integer) As Integer
  Dim loadedIdx As Integer = LxFindLoaded(pathPos, pathLen)
  If loadedIdx >= 0 Then
    If lx_loaded(loadedIdx).inProgress = 1 Then
      Dim cycBuf(512) As Byte
      Dim ci2 As Integer = 0
      While (ci2 < pathLen) And (ci2 < 511) Do
        cycBuf(ci2) = g_srcPool(pathPos + ci2)
        ci2 = ci2 + 1
      End While
      cycBuf(ci2) = 0
      Printf(MSG_LEX_CIRCULAR_INC, cycBuf)
      Return -1
    End If
    Return 0
  End If
  Dim savedModId As Integer = lx_curModId
  Dim mySlot As Integer = lx_loadedCount
  lx_curModId = mySlot
  lx_loaded(mySlot) = LoadedFile With ( pathPos = pathPos, pathLen = pathLen, inProgress = 1 )
  lx_loadedCount = lx_loadedCount + 1

  ' Copy path to small null-terminated stack buffer for Fopen
  Dim pathBuf(512) As Byte
  For pi = 0 To pathLen - 1 Do
    pathBuf(pi) = g_srcPool(pathPos + pi)
  End For
  pathBuf(pathLen) = 0

  Dim fp As Pointer = Fopen(pathBuf, "rb")
  If IsNull(fp) Then
    Printf(MSG_LEX_OPEN_FAIL, pathBuf)
    Return -1
  End If

  fseek(fp, 0, 2)
  Dim fsizeLong As Long = ftell(fp)
  fseek(fp, 0, 0)
  Dim fsize As Integer = fsizeLong

  ' Read into temp arena buffer and copy into g_srcPool
  Dim tmpBuf As Pointer = ArenaAllocBytes(ByRef arena, fsize + 1)
  If IsNull(tmpBuf) Then
    fclose(fp)
    Printf(MSG_LEX_OOM)
    Return -1
  End If
  fread(tmpBuf, 1, fsizeLong, fp)
  fclose(fp)

  Dim fileBase As Integer = g_srcPoolLen
  For ci = 0 To fsize - 1 Do
    g_srcPool(g_srcPoolLen) = tmpBuf(ci)
    g_srcPoolLen = g_srcPoolLen + 1
  End For
  g_srcPool(g_srcPoolLen) = 10
  g_srcPoolLen = g_srcPoolLen + 1
  Dim fileEnd As Integer = fileBase + fsize

  Dim pos As Integer = fileBase
  Dim line As Integer = 1

  While pos < fileEnd Do
    Dim c As Integer = g_srcPool(pos)
    Match With
      Case (c = 32) Or (c = 9) Or (c = 13) Then
        pos = pos + 1
      Case c = 10 Then
        LxEmitTok(TkNewline, pos, 1, 0, line)
        pos = pos + 1
        line = line + 1
      Case c = 39 Then
        While (pos < fileEnd) And (g_srcPool(pos) <> 10) Do
          pos = pos + 1
        End While
      Case (c = 36) And ((pos + 1) < fileEnd) And (g_srcPool(pos + 1) = 34) Then
        LxEmitTok(TkInterpStart, pos, 2, 0, line)
        pos = pos + 2
        If LxLexInterpChunk(ByRef pos, fileEnd, line) < 0 Then
          Return -1
        End If
      Case (c = 125) And (lx_interpDepth > 0) Then
        LxEmitTok(TkInterpExprEnd, pos, 1, 0, line)
        pos = pos + 1
        lx_interpDepth = lx_interpDepth - 1
        If LxLexInterpChunk(ByRef pos, fileEnd, line) < 0 Then
          Return -1
        End If
      Case c = 34 Then
        pos = pos + 1
        Dim sStart As Integer = pos
        While (pos < fileEnd) And (g_srcPool(pos) <> 34) Do
          Dim sc As Integer = g_srcPool(pos)
          If (sc = 92) And ((pos + 1) < fileEnd) Then
            pos = pos + 2
          Else
            pos = pos + 1
          End If
        End While
        Dim sLen As Integer = pos - sStart
        If pos < fileEnd Then
          pos = pos + 1
        End If
        LxEmitTok(TkStrLit, sStart, sLen, 0, line)
      Case LxIsAlpha(c) Then
        Dim idStart As Integer = pos
        While (pos < fileEnd) And LxIsAlnum(g_srcPool(pos)) Do
          pos = pos + 1
        End While
        Dim idLen As Integer = pos - idStart
        Dim kw As Integer = LxClassifyKeyword(idStart, idLen)
        If kw = TkInclude Then
          While (pos < fileEnd) And ((g_srcPool(pos) = 32) Or (g_srcPool(pos) = 9)) Do
            pos = pos + 1
          End While
          If (pos < fileEnd) And (g_srcPool(pos) = 34) Then
            pos = pos + 1
            Dim incStart As Integer = pos
            While (pos < fileEnd) And (g_srcPool(pos) <> 34) Do
              pos = pos + 1
            End While
            Dim incLen As Integer = pos - incStart
            If pos < fileEnd Then
              pos = pos + 1
            End If
            Dim resLen As Integer = 0
            Dim resPos As Integer = LxResolveIncludePath(pathPos, pathLen, incStart, incLen, ByRef resLen)
            If resPos < 0 Then
              Return -1
            End If
            If LexerLoadFile(ByRef arena, resPos, resLen) < 0 Then
              Return -1
            End If
            LxEmitTok(TkNewline, pos, 1, 0, line)
          End If
        Else
          If kw = TkImport Then
          ' Import ModuleA (v0.21.0): bare module name, .vb appended.
          ' Same resolution order as Include (current file dir, -I dirs, CWD)
          ' and same load (diamond-once, circular detection, modId).
          ' Explicit module boundary marker on top of raw Include; visibility
          ' rules are unchanged (Public/Internal program-wide, Private file-local).
          While (pos < fileEnd) And ((g_srcPool(pos) = 32) Or (g_srcPool(pos) = 9)) Do
            pos = pos + 1
          End While
          Dim modStart As Integer = pos
          While (pos < fileEnd) And LxIsAlnum(g_srcPool(pos)) Do
            pos = pos + 1
          End While
          Dim modLen As Integer = pos - modStart
          If modLen > 0 Then
            Dim candStart As Integer = g_srcPoolLen
            Dim ci As Integer = 0
            While ci < modLen Do
              g_srcPool(g_srcPoolLen) = g_srcPool(modStart + ci)
              g_srcPoolLen = g_srcPoolLen + 1
              ci = ci + 1
            End While
            g_srcPool(g_srcPoolLen) = 46
            g_srcPoolLen = g_srcPoolLen + 1
            g_srcPool(g_srcPoolLen) = 118
            g_srcPoolLen = g_srcPoolLen + 1
            g_srcPool(g_srcPoolLen) = 98
            g_srcPoolLen = g_srcPoolLen + 1
            Dim candLen As Integer = modLen + 3
            Dim resLen As Integer = 0
            Dim resPos As Integer = LxResolveIncludePath(pathPos, pathLen, candStart, candLen, ByRef resLen)
            If resPos < 0 Then
              Return -1
            End If
            If LexerLoadFile(ByRef arena, resPos, resLen) < 0 Then
              Return -1
            End If
            LxEmitTok(TkNewline, pos, 1, 0, line)
          Else
            Printf(MSG_LEX_INC_NOT_FOUND, "")
            Return -1
          End If
        Else
          ' Line continuation: a trailing "_" at end of line joins with the next line
          Dim isCont As Boolean = False
          If (idLen = 1) And (g_srcPool(idStart) = 95) Then
            Dim p2 As Integer = pos
            While p2 < fileEnd Do
              Dim c2 As Integer = g_srcPool(p2)
              Match With
                Case (c2 = 32) Or (c2 = 9) Or (c2 = 13) Then
                  p2 = p2 + 1
                Case c2 = 39 Then
                  While (p2 < fileEnd) And (g_srcPool(p2) <> 10) Do
                    p2 = p2 + 1
                  End While
                Case _ Then
                  Break
              End Match
            End While
            If p2 < fileEnd And g_srcPool(p2) = 10 Then
              isCont = True
              pos = p2 + 1
              line = line + 1
            End If
          End If
          If Not isCont Then
            LxEmitTok(kw, idStart, idLen, 0, line)
          End If
        End If
        End If
      Case LxIsDigit(c) Then
        Dim nStart As Integer = pos
        Dim acc As Long = 0
        Dim nextC As Integer = 0
        If (pos + 1) < fileEnd Then
          nextC = g_srcPool(pos + 1)
        End If
        If (c = 48) And ((nextC = 120) Or (nextC = 88)) Then
          pos = pos + 2
          While (pos < fileEnd) And LxIsHexDigit(g_srcPool(pos)) Do
            acc = acc * 16 + Long(LxHexVal(g_srcPool(pos)))
            pos = pos + 1
          End While
          LxEmitTok(TkIntLit, nStart, pos - nStart, acc, line)
        Else
          While (pos < fileEnd) And LxIsDigit(g_srcPool(pos)) Do
            Dim d As Integer = g_srcPool(pos)
            acc = acc * 10 + Long(d - 48)
            pos = pos + 1
          End While
          Dim isFloat As Boolean = False
          If (pos + 1 < fileEnd) And (g_srcPool(pos) = 46) And LxIsDigit(g_srcPool(pos + 1)) Then
            isFloat = True
            pos = pos + 1
            While (pos < fileEnd) And LxIsDigit(g_srcPool(pos)) Do
              pos = pos + 1
            End While
          End If
          If (pos < fileEnd) And ((g_srcPool(pos) = 101) Or (g_srcPool(pos) = 69)) Then
            Dim ePos As Integer = pos + 1
            If (ePos < fileEnd) And ((g_srcPool(ePos) = 43) Or (g_srcPool(ePos) = 45)) Then
              ePos = ePos + 1
            End If
            If (ePos < fileEnd) And LxIsDigit(g_srcPool(ePos)) Then
              isFloat = True
              pos = ePos
              While (pos < fileEnd) And LxIsDigit(g_srcPool(pos)) Do
                pos = pos + 1
              End While
            End If
          End If
          If isFloat Then
            LxEmitTok(TkFloatLit, nStart, pos - nStart, 0, line)
          Else
            LxEmitTok(TkIntLit, nStart, pos - nStart, acc, line)
          End If
        End If
      Case (c = 64) Then
        ' v0.18.3 codegen tag: @not-tail-call on Declare prototypes — the
        ' parser consumes it; any other '@...' is a lex error.
        Dim tagLen As Integer = fileEnd - (pos + 1)
        If tagLen > 13 Then
          tagLen = 13
        End If
        If (tagLen = 13) And SliceEqualsStr(pos + 1, 13, "not-tail-call", 13) Then
          LxEmitTok(TkNotTailCall, pos, 14, 0, line)
          pos = pos + 14
        Else
          Printf(MSG_LEX_UNEXPECTED_CHAR, c, line)
          Return -1
        End If
      Case _ Then
        Dim nc1 = 0, nc2 = 0 As Integer
        If (pos + 1) < fileEnd Then
          nc1 = g_srcPool(pos + 1)
        End If
        If (pos + 2) < fileEnd Then
          nc2 = g_srcPool(pos + 2)
        End If
        Match With
          Case (c = 46) And (nc1 = 46) And (nc2 = 46) Then
            LxEmitTok(TkEllipsis, pos, 3, 0, line)
            pos = pos + 3
          Case (c = 60) And (nc1 = 62) Then
            LxEmitTok(TkNeq, pos, 2, 0, line)
            pos = pos + 2
          Case (c = 60) And (nc1 = 61) Then
            LxEmitTok(TkLe, pos, 2, 0, line)
            pos = pos + 2
          Case (c = 62) And (nc1 = 61) Then
            LxEmitTok(TkGe, pos, 2, 0, line)
            pos = pos + 2
          Case (c = 60) And (nc1 = 60) Then
            ' v0.19.0 C-style bitwise shift operators: << -> Shl, >> -> Shr
            LxEmitTok(TkShl, pos, 2, 0, line)
            pos = pos + 2
          Case (c = 62) And (nc1 = 62) Then
            LxEmitTok(TkShr, pos, 2, 0, line)
            pos = pos + 2
          Case _ Then
            Match c With
              Case 40 Then LxEmitTok(TkLParen, pos, 1, 0, line)
              Case 41 Then LxEmitTok(TkRParen, pos, 1, 0, line)
              Case 44 Then LxEmitTok(TkComma, pos, 1, 0, line)
              Case 46 Then LxEmitTok(TkDot, pos, 1, 0, line)
              Case 61 Then LxEmitTok(TkEq, pos, 1, 0, line)
              Case 60 Then LxEmitTok(TkLt, pos, 1, 0, line)
              Case 62 Then LxEmitTok(TkGt, pos, 1, 0, line)
              Case 43 Then LxEmitTok(TkPlus, pos, 1, 0, line)
              Case 45 Then LxEmitTok(TkMinus, pos, 1, 0, line)
              Case 42 Then LxEmitTok(TkStar, pos, 1, 0, line)
              Case 47 Then LxEmitTok(TkSlash, pos, 1, 0, line)
              Case 38 Then LxEmitTok(TkAmp, pos, 1, 0, line)
              ' v0.19.0 C-style bitwise operator sugar (lexer-level desugar onto
              ' the existing And/Or/Xor/Not/Shl/Shr semantics; '&' stays string
              ' concatenation as in VB, bitwise AND is the 'And' keyword)
              Case 124 Then LxEmitTok(TkOr, pos, 1, 0, line)
              Case 94 Then LxEmitTok(TkXor, pos, 1, 0, line)
              Case 126 Then LxEmitTok(TkNot, pos, 1, 0, line)
              Case _ Then
                Printf(MSG_LEX_UNEXPECTED_CHAR, c, line)
                Return -1
            End Match
            pos = pos + 1
        End Match
    End Match
  End While

  LxEmitTok(TkNewline, fileEnd, 1, 0, line)
  lx_loaded(mySlot).inProgress = 0
  lx_curModId = savedModId
  Return 0
End Function
Public Function LexerLoadEntry(ByRef arena As Arena, entryPath As Pointer) As Integer
  g_srcPoolCap = 2097152
  g_srcPoolLen = 0
  g_srcPool = ArenaAllocBytes(ByRef arena, g_srcPoolCap)
  g_tokCap = 262144
  g_tokCount = 0
  g_tokens = ArenaAlloc(ByRef arena, Token, g_tokCap)
  lx_loadedCount = 0
  lx_curModId = 0
  lx_interpDepth = 0

  Dim rawPos As Integer = LxCopyCStringToPool(entryPath)
  Dim rawLen As Integer = g_srcPoolLen - rawPos - 1
  Dim pLen As Integer = 0
  Dim pPos As Integer = LxNormalizePath(rawPos, rawLen, ByRef pLen)
  Dim rc As Integer = LexerLoadFile(ByRef arena, pPos, pLen)
  If rc < 0 Then
    Return -1
  End If
  LxEmitTok(TkEof, g_srcPoolLen, 0, 0, 0)
  Return g_tokCount
End Function
