Public Sub JwPutDoubleRaw(ByRef w As JsonWriter, val As Double)
  ' Reject NaN and +/-Inf per RFC 8259 (ordered == 0.0 is true iff val is finite)
  If Not ((val - val) = 0.0) Then
    JwPutStr(ByRef w, "null")
    Return
  End If
  If val = 0.0 Then
    JwPutStr(ByRef w, "0.0")
    Return
  End If
  Dim x As Double = val
  If x < 0.0 Then
    JwPutByte(ByRef w, 45)
    x = 0.0 - x
  End If

  If (x >= 1000000000000000.0) Or (x < 0.0001) Then
    ' Scientific notation: normalize x into [1.0, 10.0)
    Dim exp As Integer = 0
    While x >= 10.0 Do
      x = x / 10.0
      exp = exp + 1
    End While
    While x < 1.0 Do
      x = x * 10.0
      exp = exp - 1
    End While
    Dim lead As Integer = Integer(x)
    If lead > 9 Then
      lead = 9
    End If
    JwPutByte(ByRef w, 48 + lead)
    Dim rem As Double = x - Double(lead)
    Dim digits(16) As Byte
    Dim lastNonZero As Integer = -1
    For i = 0 To 11 Do
      rem = rem * 10.0
      Dim d As Integer = Integer(rem)
      If d < 0 Then
        d = 0
      End If
      If d > 9 Then
        d = 9
      End If
      digits(i) = Byte(48 + d)
      If d <> 0 Then
        lastNonZero = i
      End If
      rem = rem - Double(d)
    End For
    If lastNonZero >= 0 Then
      JwPutByte(ByRef w, 46)
      For i = 0 To lastNonZero Do
        JwPutByte(ByRef w, digits(i) And 255)
      End For
    End If
    JwPutByte(ByRef w, 101)
    If exp >= 0 Then
      JwPutByte(ByRef w, 43)
    End If
    JwPutLongRaw(ByRef w, Long(exp))
    Return
  End If

  ' Fixed-point decimal formatting
  Dim intPart As Long = Long(x)
  Dim frac As Double = x - Double(intPart)
  Dim scale As Double = 1000000000000.0
  Dim ten12 As Long = Long(1000000) * Long(1000000)
  Dim fracScaled As Long = Long(frac * scale + 0.5)
  If fracScaled >= ten12 Then
    intPart = intPart + 1
    fracScaled = 0
  End If
  JwPutLongRaw(ByRef w, intPart)
  JwPutByte(ByRef w, 46)
  If fracScaled = 0 Then
    JwPutByte(ByRef w, 48)
    Return
  End If
  Dim fbuf(16) As Byte
  Dim tmp As Long = fracScaled
  For i = 0 To 11 Do
    Dim d As Integer = Integer(tmp Mod 10)
    fbuf(11 - i) = Byte(48 + d)
    tmp = tmp / 10
  End For
  Dim lastNz As Integer = 11
  While (lastNz > 0) And (fbuf(lastNz) = 48) Do
    lastNz = lastNz - 1
  End While
  For i = 0 To lastNz Do
    JwPutByte(ByRef w, fbuf(i) And 255)
  End For
End Sub
Public Sub JwBeginObj(ByRef w As JsonWriter)
  JwBeforeValue(ByRef w)
  JwPutByte(ByRef w, 123)
  If w.depth < 64 Then
    w.stackKind(w.depth) = 1
    w.stackCount(w.depth) = 0
    w.depth = w.depth + 1
  Else
    w.overflow = True
  End If
End Sub
Public Sub JwEndObj(ByRef w As JsonWriter)
  If w.depth > 0 Then
    w.depth = w.depth - 1
  End If
  w.expectVal = False
  JwPutByte(ByRef w, 125)
End Sub
Public Sub JwBeginArr(ByRef w As JsonWriter)
  JwBeforeValue(ByRef w)
  JwPutByte(ByRef w, 91)
  If w.depth < 64 Then
    w.stackKind(w.depth) = 0
    w.stackCount(w.depth) = 0
    w.depth = w.depth + 1
  Else
    w.overflow = True
  End If
End Sub
Public Sub JwEndArr(ByRef w As JsonWriter)
  If w.depth > 0 Then
    w.depth = w.depth - 1
  End If
  w.expectVal = False
  JwPutByte(ByRef w, 93)
End Sub
Public Sub JwKey(ByRef w As JsonWriter, key As Pointer)
  If w.depth > 0 Then
    Dim top As Integer = w.depth - 1
    If w.stackCount(top) > 0 Then
      JwPutByte(ByRef w, 44)
    End If
    w.stackCount(top) = w.stackCount(top) + 1
  End If
  JwPutEscapedBytes(ByRef w, key, StrLen(key))
  JwPutByte(ByRef w, 58)
  w.expectVal = True
End Sub
Public Sub JwNull(ByRef w As JsonWriter)
  JwBeforeValue(ByRef w)
  JwPutStr(ByRef w, "null")
End Sub
Public Sub JwBool(ByRef w As JsonWriter, val As Boolean)
  JwBeforeValue(ByRef w)
  If val Then
    JwPutStr(ByRef w, "true")
  Else
    JwPutStr(ByRef w, "false")
  End If
End Sub
Public Sub JwInt(ByRef w As JsonWriter, val As Integer)
  JwBeforeValue(ByRef w)
  JwPutLongRaw(ByRef w, Long(val))
End Sub
Public Sub JwLong(ByRef w As JsonWriter, val As Long)
  JwBeforeValue(ByRef w)
  JwPutLongRaw(ByRef w, val)
End Sub
Public Sub JwDouble(ByRef w As JsonWriter, val As Double)
  JwBeforeValue(ByRef w)
  JwPutDoubleRaw(ByRef w, val)
End Sub
Public Sub JwString(ByRef w As JsonWriter, s As Pointer)
  JwBeforeValue(ByRef w)
  JwPutEscapedBytes(ByRef w, s, StrLen(s))
End Sub
Public Sub JwStringBytes(ByRef w As JsonWriter, s As Pointer, n As Integer)
  JwBeforeValue(ByRef w)
  JwPutEscapedBytes(ByRef w, s, n)
End Sub
Public Sub JwRaw(ByRef w As JsonWriter, rawJson As Pointer)
  JwBeforeValue(ByRef w)
  JwPutStr(ByRef w, rawJson)
End Sub
Public Sub JwFieldNull(ByRef w As JsonWriter, key As Pointer)
  JwKey(ByRef w, key)
  JwNull(ByRef w)
End Sub
Public Sub JwFieldBool(ByRef w As JsonWriter, key As Pointer, val As Boolean)
  JwKey(ByRef w, key)
  JwBool(ByRef w, val)
End Sub
Public Sub JwFieldInt(ByRef w As JsonWriter, key As Pointer, val As Integer)
  JwKey(ByRef w, key)
  JwInt(ByRef w, val)
End Sub
Public Sub JwFieldLong(ByRef w As JsonWriter, key As Pointer, val As Long)
  JwKey(ByRef w, key)
  JwLong(ByRef w, val)
End Sub
Public Sub JwFieldDouble(ByRef w As JsonWriter, key As Pointer, val As Double)
  JwKey(ByRef w, key)
  JwDouble(ByRef w, val)
End Sub
Public Sub JwFieldString(ByRef w As JsonWriter, key As Pointer, val As Pointer)
  JwKey(ByRef w, key)
  JwString(ByRef w, val)
End Sub
Public Sub JwFieldRaw(ByRef w As JsonWriter, key As Pointer, rawJson As Pointer)
  JwKey(ByRef w, key)
  JwRaw(ByRef w, rawJson)
End Sub
Public Function JwFinish(ByRef w As JsonWriter) As Pointer
  If IsNull(w.buf) Then
    Return 0
  End If
  w.buf(w.length) = 0
  Return w.buf
End Function
Public Function JsonEscapedByteLen(s As Pointer, n As Integer) As Integer
  Dim total As Integer = 2
  If (Not IsNull(s)) And (n > 0) Then
    For i = 0 To n - 1 Do
      Dim c As Integer = JsonByteAt(s, i)
      If (c = 34) Or (c = 92) Or (c = 8) Or (c = 12) Or (c = 10) Or (c = 13) Or (c = 9) Then
        total = total + 2
      Else
        If c < 32 Then
          total = total + 6
        Else
          total = total + 1
        End If
      End If
    End For
  End If
  Return total
End Function
Public Function JsonMeasureNode(ByRef doc As JsonDoc, id As Integer, depth As Integer) As Integer
  If (Not JsonIsValid(ByRef doc, id)) Or (depth > 64) Then
    Return 4
  End If
  Dim arr() As JsonNode = doc.nodes
  Dim k As Integer = arr(id).kind
  Match k With
    Case JsonNull Then
      Return 4
    Case JsonBool Then
      Return 5
    Case JsonInt Then
      Return 24
    Case JsonFloat Then
      Return 32
    Case JsonString Then
      Return JsonEscapedByteLen(arr(id).strVal, arr(id).strLen)
    Case JsonArray Then
      Dim total As Integer = 2
      Dim cur As Integer = arr(id).firstChild
      While cur >= 0 Do
        total = total + JsonMeasureNode(ByRef doc, cur, depth + 1) + 1
        cur = arr(cur).nextSibling
      End While
      Return total
    Case JsonObject Then
      Dim total As Integer = 2
      Dim cur As Integer = arr(id).firstChild
      While cur >= 0 Do
        total = total + JsonEscapedByteLen(arr(cur).key, arr(cur).keyLen) + 1
        total = total + JsonMeasureNode(ByRef doc, cur, depth + 1) + 1
        cur = arr(cur).nextSibling
      End While
      Return total
    Case _ Then
      Return 4
  End Match
End Function
Public Sub JsonWriteNode(ByRef w As JsonWriter, ByRef doc As JsonDoc, id As Integer, depth As Integer)
  If (Not JsonIsValid(ByRef doc, id)) Or (depth > 64) Then
    JwNull(ByRef w)
    Return
  End If
  Dim arr() As JsonNode = doc.nodes
  Dim k As Integer = arr(id).kind
  Match k With
    Case JsonNull Then
      JwNull(ByRef w)
    Case JsonBool Then
      JwBool(ByRef w, arr(id).boolVal)
    Case JsonInt Then
      JwLong(ByRef w, arr(id).intVal)
    Case JsonFloat Then
      JwDouble(ByRef w, arr(id).floatVal)
    Case JsonString Then
      JwStringBytes(ByRef w, arr(id).strVal, arr(id).strLen)
    Case JsonArray Then
      JwBeginArr(ByRef w)
      Dim cur As Integer = arr(id).firstChild
      While cur >= 0 Do
        JsonWriteNode(ByRef w, ByRef doc, cur, depth + 1)
        cur = arr(cur).nextSibling
      End While
      JwEndArr(ByRef w)
    Case JsonObject Then
      JwBeginObj(ByRef w)
      Dim cur As Integer = arr(id).firstChild
      While cur >= 0 Do
        If w.depth > 0 Then
          Dim top As Integer = w.depth - 1
          If w.stackCount(top) > 0 Then
            JwPutByte(ByRef w, 44)
          End If
          w.stackCount(top) = w.stackCount(top) + 1
        End If
        JwPutEscapedBytes(ByRef w, arr(cur).key, arr(cur).keyLen)
        JwPutByte(ByRef w, 58)
        w.expectVal = True
        JsonWriteNode(ByRef w, ByRef doc, cur, depth + 1)
        cur = arr(cur).nextSibling
      End While
      JwEndObj(ByRef w)
    Case _ Then
      JwNull(ByRef w)
  End Match
End Sub
Public Function JsonStringify(ByRef a As Arena, ByRef doc As JsonDoc, id As Integer) As Pointer
  Dim need As Integer = JsonMeasureNode(ByRef doc, id, 0) + 16
  Dim w As JsonWriter = JwNew(ByRef a, need)
  If w.overflow Then
    Return 0
  End If
  JsonWriteNode(ByRef w, ByRef doc, id, 0)
  Return JwFinish(ByRef w)
End Function
