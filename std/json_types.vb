Public Enum JsonKind
  JsonInvalid = 0
  JsonNull = 1
  JsonBool = 2
  JsonInt = 3
  JsonFloat = 4
  JsonString = 5
  JsonArray = 6
  JsonObject = 7
End Enum
Public Structure JsonNode
  Dim kind As Integer
  Dim boolVal As Boolean
  Dim intVal As Long
  Dim floatVal As Double
  Dim strVal As Pointer
  Dim strLen As Integer
  Dim key As Pointer
  Dim keyLen As Integer
  Dim firstChild, lastChild, nextSibling, childCount As Integer
End Structure
Public Structure JsonDoc
  Dim nodes As Pointer
  Dim count, cap, root As Integer
  Dim ok As Boolean
  Dim errPos As Integer
  Dim errMsg As Pointer
End Structure
Public Structure JsonWriter
  Dim buf As Pointer
  Dim length, cap, depth As Integer
  Dim expectVal, overflow As Boolean
  Dim stackKind(64) As Byte
  Dim stackCount(64) As Integer
End Structure
Public Structure JsonParser
  Dim src As Pointer
  Dim srcLen, pos, depth, maxDepth As Integer
End Structure
Public Function JsonByteAt(p As Pointer, idx As Integer) As Integer
  Dim b As Integer = p(idx)
  Return b And 255
End Function
Public Function JsonIsWs(c As Integer) As Boolean
  Return (c = 32) Or (c = 9) Or (c = 10) Or (c = 13)
End Function
Public Function JsonIsDigit(c As Integer) As Boolean
  Return (c >= 48) And (c <= 57)
End Function
Public Function JsonHexVal(c As Integer) As Integer
  If (c >= 48) And (c <= 57) Then
    Return c - 48
  End If
  If (c >= 65) And (c <= 70) Then
    Return c - 55
  End If
  If (c >= 97) And (c <= 102) Then
    Return c - 87
  End If
  Return -1
End Function
Public Function JsonHexChar(n As Integer) As Integer
  Dim d As Integer = n And 15
  If d < 10 Then
    Return 48 + d
  End If
  Return 87 + d
End Function
Public Function JsonStrEqBytes(a As Pointer, aLen As Integer, b As Pointer, bLen As Integer) As Boolean
  If aLen <> bLen Then
    Return False
  End If
  If aLen <= 0 Then
    Return True
  End If
  If IsNull(a) Or IsNull(b) Then
    Return False
  End If
  For i = 0 To aLen - 1 Do
    If JsonByteAt(a, i) <> JsonByteAt(b, i) Then
      Return False
    End If
  End For
  Return True
End Function
Public Function JsonCopyBytes(ByRef a As Arena, src As Pointer, n As Integer) As Pointer
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, n + 1)
  If IsNull(dst) Then
    Return 0
  End If
  If (Not IsNull(src)) And (n > 0) Then
    For i = 0 To n - 1 Do
      dst(i) = src(i)
    End For
  End If
  dst(n) = 0
  Return dst
End Function
Public Function JsonAllocNode(ByRef doc As JsonDoc, kind As Integer) As Integer
  If IsNull(doc.nodes) Or (doc.count >= doc.cap) Then
    doc.ok = False
    doc.errMsg = "json node pool capacity exceeded"
    Return -1
  End If
  Dim id As Integer = doc.count
  doc.count = doc.count + 1
  Dim arr() As JsonNode = doc.nodes
  Dim empty As JsonNode With (
    kind = kind,
    boolVal = False,
    intVal = 0,
    floatVal = 0.0,
    strVal = 0,
    strLen = 0,
    key = 0,
    keyLen = 0,
    firstChild = -1,
    lastChild = -1,
    nextSibling = -1,
    childCount = 0
  )
  arr(id) = empty
  Return id
End Function
Public Sub JsonLinkChild(ByRef doc As JsonDoc, parentId As Integer, childId As Integer)
  Dim arr() As JsonNode = doc.nodes
  Dim prevLast As Integer = arr(parentId).lastChild
  If prevLast < 0 Then
    arr(parentId).firstChild = childId
    arr(parentId).lastChild = childId
  Else
    arr(prevLast).nextSibling = childId
    arr(parentId).lastChild = childId
  End If
  arr(parentId).childCount = arr(parentId).childCount + 1
End Sub
Public Function JpPeek(ByRef p As JsonParser) As Integer
  If p.pos >= p.srcLen Then
    Return -1
  End If
  Return JsonByteAt(p.src, p.pos)
End Function
Public Sub JpSkipWs(ByRef p As JsonParser)
  While (p.pos < p.srcLen) And JsonIsWs(JsonByteAt(p.src, p.pos)) Do
    p.pos = p.pos + 1
  End While
End Sub
Public Function JpFail(ByRef doc As JsonDoc, ByRef p As JsonParser, msg As Pointer) As Integer
  If doc.ok Then
    doc.ok = False
    doc.errPos = p.pos
    doc.errMsg = msg
  End If
  Return -1
End Function
Public Function JpParseHex4(ByRef p As JsonParser, ByRef outCode As Integer) As Boolean
  If p.pos + 4 > p.srcLen Then
    Return False
  End If
  Dim v As Integer = 0
  For i = 0 To 3 Do
    Dim d As Integer = JsonHexVal(JsonByteAt(p.src, p.pos + i))
    If d < 0 Then
      Return False
    End If
    v = (v Shl 4) Or d
  End For
  p.pos = p.pos + 4
  outCode = v
  Return True
End Function
Public Function JpEncodeUtf8(dst As Pointer, outPos As Integer, cp As Integer) As Integer
  If cp <= 127 Then
    dst(outPos) = Byte(cp)
    Return outPos + 1
  End If
  If cp <= 2047 Then
    dst(outPos) = Byte(192 Or (cp Shr 6))
    dst(outPos + 1) = Byte(128 Or (cp And 63))
    Return outPos + 2
  End If
  If cp <= 65535 Then
    dst(outPos) = Byte(224 Or (cp Shr 12))
    dst(outPos + 1) = Byte(128 Or ((cp Shr 6) And 63))
    dst(outPos + 2) = Byte(128 Or (cp And 63))
    Return outPos + 3
  End If
  dst(outPos) = Byte(240 Or (cp Shr 18))
  dst(outPos + 1) = Byte(128 Or ((cp Shr 12) And 63))
  dst(outPos + 2) = Byte(128 Or ((cp Shr 6) And 63))
  dst(outPos + 3) = Byte(128 Or (cp And 63))
  Return outPos + 4
End Function
Public Function JpParseRawString(ByRef a As Arena, ByRef doc As JsonDoc, ByRef p As JsonParser, ByRef outPtr As Pointer, ByRef outLen As Integer) As Boolean
  If JpPeek(ByRef p) <> 34 Then
    JpFail(ByRef doc, ByRef p, "expected opening quote")
    Return False
  End If
  p.pos = p.pos + 1
  Dim startPos As Integer = p.pos

  ' Fast scan to find closing unescaped quote and verify raw bounds
  Dim scan As Integer = startPos
  Dim closed As Boolean = False
  While scan < p.srcLen Do
    Dim c As Integer = JsonByteAt(p.src, scan)
    If c = 34 Then
      closed = True
      Break
    End If
    If c < 32 Then
      p.pos = scan
      JpFail(ByRef doc, ByRef p, "unescaped control character in string")
      Return False
    End If
    If c = 92 Then
      scan = scan + 2
    Else
      scan = scan + 1
    End If
  End While

  If Not closed Then
    p.pos = p.srcLen
    JpFail(ByRef doc, ByRef p, "unterminated string")
    Return False
  End If

  Dim rawLen As Integer = scan - startPos
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, rawLen + 1)
  If IsNull(dst) Then
    JpFail(ByRef doc, ByRef p, "arena out of memory")
    Return False
  End If

  Dim w As Integer = 0
  While p.pos < scan Do
    Dim c As Integer = JsonByteAt(p.src, p.pos)
    p.pos = p.pos + 1
    If c <> 92 Then
      dst(w) = Byte(c)
      w = w + 1
    Else
      If p.pos >= scan Then
        JpFail(ByRef doc, ByRef p, "incomplete escape sequence")
        Return False
      End If
      Dim esc As Integer = JsonByteAt(p.src, p.pos)
      p.pos = p.pos + 1
      Match esc With
        Case 34 Then
          dst(w) = 34
          w = w + 1
        Case 92 Then
          dst(w) = 92
          w = w + 1
        Case 47 Then
          dst(w) = 47
          w = w + 1
        Case 98 Then
          dst(w) = 8
          w = w + 1
        Case 102 Then
          dst(w) = 12
          w = w + 1
        Case 110 Then
          dst(w) = 10
          w = w + 1
        Case 114 Then
          dst(w) = 13
          w = w + 1
        Case 116 Then
          dst(w) = 9
          w = w + 1
        Case 117 Then
          Dim code As Integer = 0
          If Not JpParseHex4(ByRef p, ByRef code) Then
            JpFail(ByRef doc, ByRef p, "invalid unicode escape")
            Return False
          End If
          If (code >= 55296) And (code <= 56319) Then
            ' High surrogate: must be followed by \uXXXX low surrogate
            If (p.pos + 6 > scan) Or (JsonByteAt(p.src, p.pos) <> 92) Or (JsonByteAt(p.src, p.pos + 1) <> 117) Then
              JpFail(ByRef doc, ByRef p, "unpaired high surrogate")
              Return False
            End If
            p.pos = p.pos + 2
            Dim low As Integer = 0
            If Not JpParseHex4(ByRef p, ByRef low) Then
              JpFail(ByRef doc, ByRef p, "invalid low surrogate escape")
              Return False
            End If
            If (low < 56320) Or (low > 57343) Then
              JpFail(ByRef doc, ByRef p, "invalid low surrogate range")
              Return False
            End If
            Dim fullCp As Integer = 65536 + ((code - 55296) Shl 10) + (low - 56320)
            w = JpEncodeUtf8(dst, w, fullCp)
          Else
            If (code >= 56320) And (code <= 57343) Then
              JpFail(ByRef doc, ByRef p, "unpaired low surrogate")
              Return False
            End If
            w = JpEncodeUtf8(dst, w, code)
          End If
        Case _ Then
          JpFail(ByRef doc, ByRef p, "unknown escape sequence")
          Return False
      End Match
    End If
  End While

  ' Consume closing quote
  p.pos = scan + 1
  dst(w) = 0
  outPtr = dst
  outLen = w
  Return True
End Function
Public Function JpPow10(exp As Integer) As Double
  Dim e As Integer = exp
  Dim neg As Boolean = False
  If e < 0 Then
    neg = True
    e = 0 - e
  End If
  If e > 308 Then
    If neg Then
      Return 0.0
    End If
    Dim z As Double = 0.0
    Return 1.0 / z
  End If
  Dim res As Double = 1.0
  Dim base As Double = 10.0
  While e > 0 Do
    If (e And 1) = 1 Then
      res = res * base
    End If
    e = e Shr 1
    If e > 0 Then
      base = base * base
    End If
  End While
  If neg Then
    Return 1.0 / res
  End If
  Return res
End Function
Public Function JpParseNumber(ByRef doc As JsonDoc, ByRef p As JsonParser) As Integer
  Dim neg As Boolean = False
  If JpPeek(ByRef p) = 45 Then
    neg = True
    p.pos = p.pos + 1
  End If

  Dim first As Integer = JpPeek(ByRef p)
  If Not JsonIsDigit(first) Then
    Return JpFail(ByRef doc, ByRef p, "expected digit in number")
  End If

  ' Accumulate integer negatively so INT64_MIN (-9223372036854775808) fits cleanly
  Dim minLong As Long = Long(1) Shl 63
  Dim intAcc As Long = 0
  Dim intOverflow As Boolean = False
  Dim dblAcc As Double = 0.0

  If first = 48 Then
    p.pos = p.pos + 1
    If JsonIsDigit(JpPeek(ByRef p)) Then
      Return JpFail(ByRef doc, ByRef p, "leading zeros not allowed in JSON number")
    End If
  Else
    While JsonIsDigit(JpPeek(ByRef p)) Do
      Dim d As Integer = JpPeek(ByRef p) - 48
      p.pos = p.pos + 1
      dblAcc = dblAcc * 10.0 + Double(d)
      If Not intOverflow Then
        Dim limit As Long = (minLong + Long(d)) / 10
        If intAcc < limit Then
          intOverflow = True
        Else
          intAcc = intAcc * 10 - Long(d)
        End If
      End If
    End While
  End If

  Dim isFloat As Boolean = False
  Dim fracScale As Integer = 0

  ' Optional fractional part
  If JpPeek(ByRef p) = 46 Then
    isFloat = True
    p.pos = p.pos + 1
    If Not JsonIsDigit(JpPeek(ByRef p)) Then
      Return JpFail(ByRef doc, ByRef p, "expected digit after decimal point")
    End If
    While JsonIsDigit(JpPeek(ByRef p)) Do
      Dim d As Integer = JpPeek(ByRef p) - 48
      p.pos = p.pos + 1
      If fracScale < 300 Then
        dblAcc = dblAcc * 10.0 + Double(d)
        fracScale = fracScale + 1
      End If
    End While
  End If

  ' Optional exponent part
  Dim expVal As Integer = 0
  Dim ec As Integer = JpPeek(ByRef p)
  If (ec = 101) Or (ec = 69) Then
    isFloat = True
    p.pos = p.pos + 1
    Dim expNeg As Boolean = False
    Dim sc As Integer = JpPeek(ByRef p)
    If sc = 45 Then
      expNeg = True
      p.pos = p.pos + 1
    Else
      If sc = 43 Then
        p.pos = p.pos + 1
      End If
    End If
    If Not JsonIsDigit(JpPeek(ByRef p)) Then
      Return JpFail(ByRef doc, ByRef p, "expected digit in exponent")
    End If
    While JsonIsDigit(JpPeek(ByRef p)) Do
      Dim d As Integer = JpPeek(ByRef p) - 48
      p.pos = p.pos + 1
      If expVal < 10000 Then
        expVal = expVal * 10 + d
      End If
    End While
    If expNeg Then
      expVal = 0 - expVal
    End If
  End If

  If (Not isFloat) And (Not intOverflow) Then
    If (Not neg) And (intAcc = minLong) Then
      intOverflow = True
    End If
  End If

  If (Not isFloat) And (Not intOverflow) Then
    Dim id As Integer = JsonAllocNode(ByRef doc, JsonInt)
    If id < 0 Then
      Return -1
    End If
    Dim val As Long = intAcc
    If Not neg Then
      val = 0 - intAcc
    End If
    Dim arr() As JsonNode = doc.nodes
    arr(id).intVal = val
    arr(id).floatVal = Double(val)
    Return id
  End If

  ' Floating-point value
  Dim netExp As Integer = expVal - fracScale
  Dim fVal As Double = dblAcc
  If fVal <> 0.0 Then
    If netExp < -308 Then
      ' Two-step scaling avoids subnormal underflow via 1/1e308
      fVal = fVal * JpPow10(-300)
      Dim remExp As Integer = netExp + 300
      If remExp < -308 Then
        fVal = 0.0
      Else
        fVal = fVal * JpPow10(remExp)
      End If
    Else
      fVal = fVal * JpPow10(netExp)
    End If
  End If
  If neg Then
    fVal = 0.0 - fVal
  End If

  Dim fid As Integer = JsonAllocNode(ByRef doc, JsonFloat)
  If fid < 0 Then
    Return -1
  End If
  Dim farr() As JsonNode = doc.nodes
  farr(fid).floatVal = fVal
  farr(fid).intVal = Long(fVal)
  Return fid
End Function
Public Function JpMatchLit(ByRef p As JsonParser, lit As Pointer, n As Integer) As Boolean
  If p.pos + n > p.srcLen Then
    Return False
  End If
  For i = 0 To n - 1 Do
    If JsonByteAt(p.src, p.pos + i) <> JsonByteAt(lit, i) Then
      Return False
    End If
  End For
  p.pos = p.pos + n
  Return True
End Function
