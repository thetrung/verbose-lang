Declare Function fclose(fp As Pointer) As Integer
Declare Function fseek(fp As Pointer, offset As Long, whence As Integer) As Integer
Declare Function ftell(fp As Pointer) As Long
Declare Function fread(buf As Pointer, size As Long, count As Long, fp As Pointer) As Long
Public Static g_srcPool As Pointer, g_srcPoolLen, g_srcPoolCap As Integer
Public Static g_tokens() As Token, g_tokCount, g_tokCap As Integer
Structure LoadedFile
  Dim pathPos, pathLen, inProgress As Integer
End Structure
Public Static lx_loaded(64) As LoadedFile, lx_incDirs(32) As Pointer
Public Static lx_loadedCount = 0, lx_curModId = 0, lx_incDirCount = 0, lx_interpDepth = 0 As Integer
Public Sub LexerClearIncludeDirs()
  lx_incDirCount = 0
End Sub
Public Sub LexerAddIncludeDir(dirPtr As Pointer)
  If lx_incDirCount < 32 Then
    lx_incDirs(lx_incDirCount) = dirPtr
    lx_incDirCount = lx_incDirCount + 1
  End If
End Sub
Public Function LexerFileCount() As Integer
  Return lx_loadedCount
End Function
Public Sub LexerGetFile(idx As Integer, ByRef outPos, outLen As Integer)
  If (idx >= 0) And (idx < lx_loadedCount) Then
    outPos = lx_loaded(idx).pathPos
    outLen = lx_loaded(idx).pathLen
  Else
    outPos = 0
    outLen = 0
  End If
End Sub
Public Function LxIsAlpha(c As Integer) As Boolean
  Match With
    Case (c >= 65) And (c <= 90) Then Return True
    Case (c >= 97) And (c <= 122) Then Return True
    Case c = 95 Then Return True
    Case _ Then Return False
  End Match
End Function
Public Function LxIsDigit(c As Integer) As Boolean
  Return (c >= 48) And (c <= 57)
End Function
Public Function LxIsHexDigit(c As Integer) As Boolean
  Match With
    Case LxIsDigit(c) Then Return True
    Case (c >= 65) And (c <= 70) Then Return True
    Case (c >= 97) And (c <= 102) Then Return True
    Case _ Then Return False
  End Match
End Function
Public Function LxHexVal(c As Integer) As Integer
  Match With
    Case (c >= 48) And (c <= 57) Then Return c - 48
    Case (c >= 65) And (c <= 70) Then Return c - 55
    Case _ Then Return c - 87
  End Match
End Function
Public Function LxIsAlnum(c As Integer) As Boolean
  Return LxIsAlpha(c) Or LxIsDigit(c)
End Function
Public Function SliceEqualsStr(pos, slen As Integer, lit As Pointer, litLen As Integer) As Boolean
  If slen <> litLen Then
    Return False
  End If
  For i = 0 To slen - 1 Do
    Dim a = g_srcPool(pos + i), b = lit(i) As Integer
    If a <> b Then
      Return False
    End If
  End For
  Return True
End Function
Public Function SlicesEqual(p1, l1, p2, l2 As Integer) As Boolean
  If l1 <> l2 Then
    Return False
  End If
  For i = 0 To l1 - 1 Do
    Dim a = g_srcPool(p1 + i), b = g_srcPool(p2 + i) As Integer
    If a <> b Then
      Return False
    End If
  End For
  Return True
End Function
' Canonical hosted-only C-runtime builtin table (single source of truth).
' ids: 1 Printf, 2 Malloc, 3 Calloc, 4 Realloc, 5 Free, 6 Fopen,
' 7 Getc, 8 Putc, 9 Fclose, 10 Fseek, 11 Ftell, 12 Fread, 13 Fwrite,
' 14 Remove, 15 StrLen, 16 GetEnv. 0 = not a builtin. All are
' host-only (no libc provider on freestanding arm-m).
Public Function CgBuiltinId(pos, slen As Integer) As Integer
  If SliceEqualsStr(pos, slen, "Printf", 6) Then Return 1
  If SliceEqualsStr(pos, slen, "Malloc", 6) Then Return 2
  If SliceEqualsStr(pos, slen, "Calloc", 6) Then Return 3
  If SliceEqualsStr(pos, slen, "Realloc", 7) Then Return 4
  If SliceEqualsStr(pos, slen, "Free", 4) Then Return 5
  If SliceEqualsStr(pos, slen, "Fopen", 5) Then Return 6
  If SliceEqualsStr(pos, slen, "Getc", 4) Then Return 7
  If SliceEqualsStr(pos, slen, "Putc", 4) Then Return 8
  If SliceEqualsStr(pos, slen, "Fclose", 6) Then Return 9
  If SliceEqualsStr(pos, slen, "Fseek", 5) Then Return 10
  If SliceEqualsStr(pos, slen, "Ftell", 5) Then Return 11
  If SliceEqualsStr(pos, slen, "Fread", 5) Then Return 12
  If SliceEqualsStr(pos, slen, "Fwrite", 6) Then Return 13
  If SliceEqualsStr(pos, slen, "Remove", 6) Then Return 14
  If SliceEqualsStr(pos, slen, "StrLen", 6) Then Return 15
  If SliceEqualsStr(pos, slen, "GetEnv", 6) Then Return 16
  Return 0
End Function
Public Function LxClassifyKeyword(pos, slen As Integer) As Integer
  Match With
    Case SliceEqualsStr(pos, slen, "Include", 7) Then Return TkInclude
    Case SliceEqualsStr(pos, slen, "Import", 6) Then Return TkImport
    Case SliceEqualsStr(pos, slen, "Public", 6) Then Return TkPublic
    Case SliceEqualsStr(pos, slen, "Private", 7) Then Return TkPrivate
    Case SliceEqualsStr(pos, slen, "Internal", 8) Then Return TkInternal
    Case SliceEqualsStr(pos, slen, "Declare", 7) Then Return TkDeclare
    Case SliceEqualsStr(pos, slen, "Alias", 5) Then Return TkAlias
    Case SliceEqualsStr(pos, slen, "Extern", 6) Then Return TkExtern
    Case SliceEqualsStr(pos, slen, "Structure", 9) Then Return TkStructure
    Case SliceEqualsStr(pos, slen, "Enum", 4) Then Return TkEnum
    Case SliceEqualsStr(pos, slen, "Static", 6) Then Return TkStatic
    Case SliceEqualsStr(pos, slen, "Function", 8) Then Return TkFunction
    Case SliceEqualsStr(pos, slen, "Sub", 3) Then Return TkSub
    Case SliceEqualsStr(pos, slen, "End", 3) Then Return TkEnd
    Case SliceEqualsStr(pos, slen, "Dim", 3) Then Return TkDim
    Case SliceEqualsStr(pos, slen, "As", 2) Then Return TkAs
    Case SliceEqualsStr(pos, slen, "ByRef", 5) Then Return TkByRef
    Case SliceEqualsStr(pos, slen, "With", 4) Then Return TkWith
    Case SliceEqualsStr(pos, slen, "Return", 6) Then Return TkReturn
    Case SliceEqualsStr(pos, slen, "Test", 4) Then Return TkTest
    Case SliceEqualsStr(pos, slen, "Assert", 6) Then Return TkAssert
    Case SliceEqualsStr(pos, slen, "Volatile", 8) Then Return TkVolatile
    Case SliceEqualsStr(pos, slen, "VolatileLoad", 12) Then Return TkVolatileLoad
    Case SliceEqualsStr(pos, slen, "VolatileStore", 13) Then Return TkVolatileStore
    Case SliceEqualsStr(pos, slen, "AddressOf", 9) Then Return TkAddressOf
    Case SliceEqualsStr(pos, slen, "PtrRead", 7) Then Return TkPtrRead
    Case SliceEqualsStr(pos, slen, "PtrWrite", 8) Then Return TkPtrWrite
    Case SliceEqualsStr(pos, slen, "PtrAdd", 6) Then Return TkPtrAdd
    Case SliceEqualsStr(pos, slen, "Label", 5) Then Return TkLabel
    Case SliceEqualsStr(pos, slen, "GoTo", 4) Then Return TkGoTo
    Case SliceEqualsStr(pos, slen, "Async", 5) Then Return TkAsync
    Case SliceEqualsStr(pos, slen, "Await", 5) Then Return TkAwait
    Case SliceEqualsStr(pos, slen, "Task", 4) Then Return TkTask
    Case SliceEqualsStr(pos, slen, "Integer", 7) Then Return TkInteger
    Case SliceEqualsStr(pos, slen, "Byte", 4) Then Return TkByte
    Case SliceEqualsStr(pos, slen, "Short", 5) Then Return TkShort
    Case SliceEqualsStr(pos, slen, "Long", 4) Then Return TkLong
    Case SliceEqualsStr(pos, slen, "UByte", 5) Then Return TkUByte
    Case SliceEqualsStr(pos, slen, "UShort", 6) Then Return TkUShort
    Case SliceEqualsStr(pos, slen, "UInt", 4) Then Return TkUInt
    Case SliceEqualsStr(pos, slen, "ULong", 5) Then Return TkULong
    Case SliceEqualsStr(pos, slen, "Boolean", 7) Then Return TkBoolean
    Case SliceEqualsStr(pos, slen, "Pointer", 7) Then Return TkPointer
    Case SliceEqualsStr(pos, slen, "String", 6) Then Return TkString
    Case SliceEqualsStr(pos, slen, "Arena", 5) Then Return TkArena
    Case SliceEqualsStr(pos, slen, "Nothing", 7) Then Return TkNothing
    Case SliceEqualsStr(pos, slen, "Single", 6) Then Return TkSingle
    Case SliceEqualsStr(pos, slen, "Double", 6) Then Return TkDouble
    Case SliceEqualsStr(pos, slen, "True", 4) Then Return TkTrue
    Case SliceEqualsStr(pos, slen, "False", 5) Then Return TkFalse
    Case SliceEqualsStr(pos, slen, "SizeOf", 6) Then Return TkSizeOf
    Case SliceEqualsStr(pos, slen, "ArenaAlloc", 10) Then Return TkArenaAlloc
    Case SliceEqualsStr(pos, slen, "HeapAlloc", 9) Then Return TkHeapAlloc
    Case SliceEqualsStr(pos, slen, "HeapRealloc", 11) Then Return TkHeapRealloc
    Case SliceEqualsStr(pos, slen, "If", 2) Then Return TkIf
    Case SliceEqualsStr(pos, slen, "Then", 4) Then Return TkThen
    Case SliceEqualsStr(pos, slen, "Else", 4) Then Return TkElse
    Case SliceEqualsStr(pos, slen, "While", 5) Then Return TkWhile
    Case SliceEqualsStr(pos, slen, "Do", 2) Then Return TkDo
    Case SliceEqualsStr(pos, slen, "For", 3) Then Return TkFor
    Case SliceEqualsStr(pos, slen, "To", 2) Then Return TkTo
    Case SliceEqualsStr(pos, slen, "Select", 6) Then Return TkSelect
    Case SliceEqualsStr(pos, slen, "Case", 4) Then Return TkCase
    Case SliceEqualsStr(pos, slen, "Match", 5) Then Return TkMatch
    Case SliceEqualsStr(pos, slen, "When", 4) Then Return TkWhen
    Case SliceEqualsStr(pos, slen, "Break", 5) Then Return TkBreak
    Case SliceEqualsStr(pos, slen, "Continue", 8) Then Return TkContinue
    Case SliceEqualsStr(pos, slen, "Operator", 8) Then Return TkOperator
    Case SliceEqualsStr(pos, slen, "Of", 2) Then Return TkOf
    Case SliceEqualsStr(pos, slen, "Union", 5) Then Return TkUnion
    Case SliceEqualsStr(pos, slen, "Defer", 5) Then Return TkDefer
    Case SliceEqualsStr(pos, slen, "FuncPtr", 7) Then Return TkFuncPtr
    Case SliceEqualsStr(pos, slen, "SubPtr", 6) Then Return TkSubPtr
    Case SliceEqualsStr(pos, slen, "AtomicLoad", 10) Then Return TkAtomicLoad
    Case SliceEqualsStr(pos, slen, "AtomicStore", 11) Then Return TkAtomicStore
    Case SliceEqualsStr(pos, slen, "AtomicAdd", 9) Then Return TkAtomicAdd
    Case SliceEqualsStr(pos, slen, "AtomicSub", 9) Then Return TkAtomicSub
    Case SliceEqualsStr(pos, slen, "AtomicExchange", 14) Then Return TkAtomicExchange
    Case SliceEqualsStr(pos, slen, "AtomicCas", 9) Then Return TkAtomicCas
    Case SliceEqualsStr(pos, slen, "AtomicFence", 11) Then Return TkAtomicFence
    Case SliceEqualsStr(pos, slen, "Description", 11) Then Return TkDescription
    Case SliceEqualsStr(pos, slen, "And", 3) Then Return TkAnd
    Case SliceEqualsStr(pos, slen, "Or", 2) Then Return TkOr
    Case SliceEqualsStr(pos, slen, "Not", 3) Then Return TkNot
    Case SliceEqualsStr(pos, slen, "Mod", 3) Then Return TkMod
    Case SliceEqualsStr(pos, slen, "Xor", 3) Then Return TkXor
    Case SliceEqualsStr(pos, slen, "Shl", 3) Then Return TkShl
    Case SliceEqualsStr(pos, slen, "Shr", 3) Then Return TkShr
    Case _ Then Return TkIdent
  End Match
End Function
Public Sub LxEmitTok(kind, pos, slen As Integer, ival As Long, line As Integer)
  If g_tokCount < g_tokCap Then
    g_tokens(g_tokCount) = Token With (
      kind = kind,
      pos = pos,
      len = slen,
      intVal = Integer(ival),
      longVal = ival,
      line = line,
      modId = lx_curModId
    )
    g_tokCount = g_tokCount + 1
  End If
End Sub
Public Function LxLexInterpChunk(ByRef pos As Integer, fileEnd As Integer, line As Integer) As Integer
  Dim chunkStart As Integer = g_srcPoolLen
  While pos < fileEnd Do
    Dim sc As Integer = g_srcPool(pos)
    If sc = 34 Then
      Dim cLen As Integer = g_srcPoolLen - chunkStart
      If cLen > 0 Then
        LxEmitTok(TkStrLit, chunkStart, cLen, 0, line)
      End If
      LxEmitTok(TkInterpEnd, pos, 1, 0, line)
      pos = pos + 1
      Return 0
    End If
    If (sc = 92) And ((pos + 1) < fileEnd) Then
      If g_srcPoolLen < (g_srcPoolCap - 2) Then
        g_srcPool(g_srcPoolLen) = sc
        g_srcPool(g_srcPoolLen + 1) = g_srcPool(pos + 1)
        g_srcPoolLen = g_srcPoolLen + 2
      End If
      pos = pos + 2
    Else
      If sc = 123 Then
        If ((pos + 1) < fileEnd) And (g_srcPool(pos + 1) = 123) Then
          If g_srcPoolLen < (g_srcPoolCap - 1) Then
            g_srcPool(g_srcPoolLen) = 123
            g_srcPoolLen = g_srcPoolLen + 1
          End If
          pos = pos + 2
        Else
          Dim cLen As Integer = g_srcPoolLen - chunkStart
          If cLen > 0 Then
            LxEmitTok(TkStrLit, chunkStart, cLen, 0, line)
          End If
          LxEmitTok(TkInterpExprStart, pos, 1, 0, line)
          pos = pos + 1
          lx_interpDepth = lx_interpDepth + 1
          Return 0
        End If
      Else
        If sc = 125 Then
          If ((pos + 1) < fileEnd) And (g_srcPool(pos + 1) = 125) Then
            If g_srcPoolLen < (g_srcPoolCap - 1) Then
              g_srcPool(g_srcPoolLen) = 125
              g_srcPoolLen = g_srcPoolLen + 1
            End If
            pos = pos + 2
          Else
            If g_srcPoolLen < (g_srcPoolCap - 1) Then
              g_srcPool(g_srcPoolLen) = 125
              g_srcPoolLen = g_srcPoolLen + 1
            End If
            pos = pos + 1
          End If
        Else
          If g_srcPoolLen < (g_srcPoolCap - 1) Then
            g_srcPool(g_srcPoolLen) = sc
            g_srcPoolLen = g_srcPoolLen + 1
          End If
          pos = pos + 1
        End If
      End If
    End If
  End While
  Printf(MSG_LEX_UNTERM_INTERP, line)
  Return -1
End Function
Public Function LxFindLoaded(pPos, pLen As Integer) As Integer
  For i = 0 To lx_loadedCount - 1 Do
    If SlicesEqual(lx_loaded(i).pathPos, lx_loaded(i).pathLen, pPos, pLen) Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function LxFileExists(pPos, pLen As Integer) As Boolean
  Dim pathBuf(512) As Byte
  Dim pi As Integer = 0
  While (pi < pLen) And (pi < 511) Do
    pathBuf(pi) = g_srcPool(pPos + pi)
    pi = pi + 1
  End While
  pathBuf(pi) = 0
  Dim fp As Pointer = Fopen(pathBuf, "rb")
  If IsNull(fp) Then
    Return False
  End If
  fclose(fp)
  Return True
End Function
Public Function LxCopyCStringToPool(s As Pointer) As Integer
  Dim startPos As Integer = g_srcPoolLen
  Dim i As Integer = 0
  Dim going As Boolean = True
  While going Do
    Dim ch As Integer = s(i)
    If ch = 0 Then
      going = False
    Else
      g_srcPool(g_srcPoolLen) = ch
      g_srcPoolLen = g_srcPoolLen + 1
      i = i + 1
    End If
  End While
  g_srcPool(g_srcPoolLen) = 0
  g_srcPoolLen = g_srcPoolLen + 1
  Return startPos
End Function
Public Function LxNormalizePath(rawPos, rawLen As Integer, ByRef outLen As Integer) As Integer
  Dim segPos(64), segLen(64) As Integer
  Dim segCnt = 0 As Integer, isAbs = False As Boolean, isDrive = False As Boolean
  If rawLen > 0 Then
    Dim c0 As Integer = g_srcPool(rawPos)
    If (c0 = 47) Or (c0 = 92) Then
      isAbs = True
    End If
  End If
  If (rawLen >= 2) And (g_srcPool(rawPos + 1) = 58) Then
    isDrive = True
  End If
  Dim i As Integer = 0
  While i < rawLen Do
    While (i < rawLen) And ((g_srcPool(rawPos + i) = 47) Or (g_srcPool(rawPos + i) = 92)) Do
      i = i + 1
    End While
    Dim sStart As Integer = i
    While (i < rawLen) And (g_srcPool(rawPos + i) <> 47) And (g_srcPool(rawPos + i) <> 92) Do
      i = i + 1
    End While
    Dim sLen As Integer = i - sStart
    If sLen > 0 Then
      Dim isDot As Boolean = (sLen = 1) And (g_srcPool(rawPos + sStart) = 46)
      Dim isDotDot As Boolean = (sLen = 2) And (g_srcPool(rawPos + sStart) = 46) And (g_srcPool(rawPos + sStart + 1) = 46)
      If Not isDot Then
        If isDotDot Then
          Dim canPop As Boolean = False
          If segCnt > 0 Then
            Dim topLen As Integer = segLen(segCnt - 1)
            Dim topPos As Integer = segPos(segCnt - 1)
            Dim topIsDD As Boolean = (topLen = 2) And (g_srcPool(topPos) = 46) And (g_srcPool(topPos + 1) = 46)
            Dim topIsDrive As Boolean = isDrive And (segCnt = 1)
            If (Not topIsDD) And (Not topIsDrive) Then
              canPop = True
            End If
          End If
          If canPop Then
            segCnt = segCnt - 1
          Else
            If (Not isAbs) And (Not isDrive) Then
              segPos(segCnt) = rawPos + sStart
              segLen(segCnt) = sLen
              segCnt = segCnt + 1
            End If
          End If
        Else
          segPos(segCnt) = rawPos + sStart
          segLen(segCnt) = sLen
          segCnt = segCnt + 1
        End If
      End If
    End If
  End While

  Dim startPos As Integer = g_srcPoolLen
  If isAbs Then
    g_srcPool(g_srcPoolLen) = 47
    g_srcPoolLen = g_srcPoolLen + 1
  End If
  For k = 0 To segCnt - 1 Do
    If k > 0 Then
      g_srcPool(g_srcPoolLen) = 47
      g_srcPoolLen = g_srcPoolLen + 1
    End If
    For j = 0 To segLen(k) - 1 Do
      g_srcPool(g_srcPoolLen) = g_srcPool(segPos(k) + j)
      g_srcPoolLen = g_srcPoolLen + 1
    End For
  End For
  outLen = g_srcPoolLen - startPos
  g_srcPool(g_srcPoolLen) = 0
  g_srcPoolLen = g_srcPoolLen + 1
  Return startPos
End Function
Public Function LxResolveRelPath(curPos, curLen, relPos, relLen As Integer, ByRef outLen As Integer) As Integer
  Dim startPos As Integer = g_srcPoolLen
  Dim isRelAbs As Boolean = False
  If relLen > 0 Then
    Dim firstRel As Integer = g_srcPool(relPos)
    If (firstRel = 47) Or (firstRel = 92) Then
      isRelAbs = True
    End If
  End If
  If (relLen >= 2) And (g_srcPool(relPos + 1) = 58) Then
    isRelAbs = True
  End If
  If Not isRelAbs Then
    ' Find last '/' or '\' in curPath
    Dim lastSlash As Integer = -1
    For i = 0 To curLen - 1 Do
      Dim ch As Integer = g_srcPool(curPos + i)
      If (ch = 47) Or (ch = 92) Then
        lastSlash = i
      End If
    End For
    If lastSlash >= 0 Then
      For j = 0 To lastSlash Do
        g_srcPool(g_srcPoolLen) = g_srcPool(curPos + j)
        g_srcPoolLen = g_srcPoolLen + 1
      End For
    End If
  End If
  For k = 0 To relLen - 1 Do
    g_srcPool(g_srcPoolLen) = g_srcPool(relPos + k)
    g_srcPoolLen = g_srcPoolLen + 1
  End For
  Dim rawLen As Integer = g_srcPoolLen - startPos
  g_srcPool(g_srcPoolLen) = 0
  g_srcPoolLen = g_srcPoolLen + 1
  Return LxNormalizePath(startPos, rawLen, ByRef outLen)
End Function
Public Function LxResolveIncludePath(curPos, curLen, incPos, incLen As Integer, ByRef outLen As Integer) As Integer
  Dim candLen As Integer = 0
  Dim candPos As Integer = LxResolveRelPath(curPos, curLen, incPos, incLen, ByRef candLen)
  If LxFileExists(candPos, candLen) Then
    outLen = candLen
    Return candPos
  End If

  ' Try -I search directories in order
  For d = 0 To lx_incDirCount - 1 Do
    Dim dirPtr As Pointer = lx_incDirs(d)
    Dim startPos As Integer = g_srcPoolLen
    Dim j As Integer = 0
    Dim reading As Boolean = True
    While reading Do
      Dim ch As Integer = dirPtr(j)
      If ch = 0 Then
        reading = False
      Else
        g_srcPool(g_srcPoolLen) = ch
        g_srcPoolLen = g_srcPoolLen + 1
        j = j + 1
      End If
    End While
    If g_srcPoolLen > startPos Then
      Dim lastCh As Integer = g_srcPool(g_srcPoolLen - 1)
      If (lastCh <> 47) And (lastCh <> 92) Then
        g_srcPool(g_srcPoolLen) = 47
        g_srcPoolLen = g_srcPoolLen + 1
      End If
    End If
    For k = 0 To incLen - 1 Do
      g_srcPool(g_srcPoolLen) = g_srcPool(incPos + k)
      g_srcPoolLen = g_srcPoolLen + 1
    End For
    Dim rawLen As Integer = g_srcPoolLen - startPos
    g_srcPool(g_srcPoolLen) = 0
    g_srcPoolLen = g_srcPoolLen + 1
    Dim normLen As Integer = 0
    Dim normPos As Integer = LxNormalizePath(startPos, rawLen, ByRef normLen)
    If LxFileExists(normPos, normLen) Then
      outLen = normLen
      Return normPos
    End If
  End For

  ' Lowest-priority fallback: resolve relative to current working directory (.) so Include "std/..." works from subdirs
  Dim cwdLen As Integer = 0
  Dim cwdPos As Integer = LxNormalizePath(incPos, incLen, ByRef cwdLen)
  If LxFileExists(cwdPos, cwdLen) Then
    outLen = cwdLen
    Return cwdPos
  End If

  Dim incBuf(512) As Byte
  Dim ii As Integer = 0
  While (ii < incLen) And (ii < 511) Do
    incBuf(ii) = g_srcPool(incPos + ii)
    ii = ii + 1
  End While
  incBuf(ii) = 0
  Printf(MSG_LEX_INC_NOT_FOUND, incBuf)
  Return -1
End Function
