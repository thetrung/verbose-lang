Public Function JpParseValue(ByRef a As Arena, ByRef doc As JsonDoc, ByRef p As JsonParser) As Integer
  JpSkipWs(ByRef p)
  Dim c As Integer = JpPeek(ByRef p)
  If c < 0 Then
    Return JpFail(ByRef doc, ByRef p, "unexpected end of JSON input")
  End If

  ' String
  If c = 34 Then
    Dim sp As Pointer = 0
    Dim sl As Integer = 0
    If Not JpParseRawString(ByRef a, ByRef doc, ByRef p, ByRef sp, ByRef sl) Then
      Return -1
    End If
    Dim sid As Integer = JsonAllocNode(ByRef doc, JsonString)
    If sid < 0 Then
      Return -1
    End If
    Dim sarr() As JsonNode = doc.nodes
    sarr(sid).strVal = sp
    sarr(sid).strLen = sl
    Return sid
  End If

  ' Object
  If c = 123 Then
    If p.depth >= p.maxDepth Then
      Return JpFail(ByRef doc, ByRef p, "maximum JSON nesting depth exceeded")
    End If
    p.pos = p.pos + 1
    p.depth = p.depth + 1
    Dim oid As Integer = JsonAllocNode(ByRef doc, JsonObject)
    If oid < 0 Then
      Return -1
    End If
    JpSkipWs(ByRef p)
    If JpPeek(ByRef p) = 125 Then
      p.pos = p.pos + 1
      p.depth = p.depth - 1
      Return oid
    End If
    While True Do
      JpSkipWs(ByRef p)
      Dim kp As Pointer = 0
      Dim kl As Integer = 0
      If Not JpParseRawString(ByRef a, ByRef doc, ByRef p, ByRef kp, ByRef kl) Then
        Return -1
      End If
      JpSkipWs(ByRef p)
      If JpPeek(ByRef p) <> 58 Then
        Return JpFail(ByRef doc, ByRef p, "expected ':' after object key")
      End If
      p.pos = p.pos + 1
      Dim vid As Integer = JpParseValue(ByRef a, ByRef doc, ByRef p)
      If vid < 0 Then
        Return -1
      End If
      Dim arr() As JsonNode = doc.nodes
      arr(vid).key = kp
      arr(vid).keyLen = kl
      JsonLinkChild(ByRef doc, oid, vid)
      JpSkipWs(ByRef p)
      Dim sep As Integer = JpPeek(ByRef p)
      If sep = 44 Then
        p.pos = p.pos + 1
      Else
        If sep = 125 Then
          p.pos = p.pos + 1
          p.depth = p.depth - 1
          Return oid
        End If
        Return JpFail(ByRef doc, ByRef p, "expected ',' or '}' in object")
      End If
    End While
  End If

  ' Array
  If c = 91 Then
    If p.depth >= p.maxDepth Then
      Return JpFail(ByRef doc, ByRef p, "maximum JSON nesting depth exceeded")
    End If
    p.pos = p.pos + 1
    p.depth = p.depth + 1
    Dim aid As Integer = JsonAllocNode(ByRef doc, JsonArray)
    If aid < 0 Then
      Return -1
    End If
    JpSkipWs(ByRef p)
    If JpPeek(ByRef p) = 93 Then
      p.pos = p.pos + 1
      p.depth = p.depth - 1
      Return aid
    End If
    While True Do
      Dim eid As Integer = JpParseValue(ByRef a, ByRef doc, ByRef p)
      If eid < 0 Then
        Return -1
      End If
      JsonLinkChild(ByRef doc, aid, eid)
      JpSkipWs(ByRef p)
      Dim sep As Integer = JpPeek(ByRef p)
      If sep = 44 Then
        p.pos = p.pos + 1
      Else
        If sep = 93 Then
          p.pos = p.pos + 1
          p.depth = p.depth - 1
          Return aid
        End If
        Return JpFail(ByRef doc, ByRef p, "expected ',' or ']' in array")
      End If
    End While
  End If

  ' true
  If c = 116 Then
    If Not JpMatchLit(ByRef p, "true", 4) Then
      Return JpFail(ByRef doc, ByRef p, "invalid literal (expected 'true')")
    End If
    Dim tid As Integer = JsonAllocNode(ByRef doc, JsonBool)
    If tid < 0 Then
      Return -1
    End If
    Dim tarr() As JsonNode = doc.nodes
    tarr(tid).boolVal = True
    tarr(tid).intVal = 1
    Return tid
  End If

  ' false
  If c = 102 Then
    If Not JpMatchLit(ByRef p, "false", 5) Then
      Return JpFail(ByRef doc, ByRef p, "invalid literal (expected 'false')")
    End If
    Dim fid As Integer = JsonAllocNode(ByRef doc, JsonBool)
    If fid < 0 Then
      Return -1
    End If
    Return fid
  End If

  ' null
  If c = 110 Then
    If Not JpMatchLit(ByRef p, "null", 4) Then
      Return JpFail(ByRef doc, ByRef p, "invalid literal (expected 'null')")
    End If
    Return JsonAllocNode(ByRef doc, JsonNull)
  End If

  ' Number
  If (c = 45) Or JsonIsDigit(c) Then
    Return JpParseNumber(ByRef doc, ByRef p)
  End If

  Return JpFail(ByRef doc, ByRef p, "unexpected character in JSON")
End Function
Public Function JsonDocNew(ByRef a As Arena, maxNodes As Integer) As JsonDoc
  Dim doc As JsonDoc With (
    nodes = 0,
    count = 0,
    cap = 0,
    root = -1,
    ok = False,
    errPos = 0,
    errMsg = ""
  )
  Dim cap As Integer = maxNodes
  If cap < 4 Then
    cap = 4
  End If
  Dim pool() As JsonNode = ArenaAlloc(ByRef a, JsonNode, cap)
  doc.nodes = pool
  doc.cap = cap
  doc.ok = True
  Return doc
End Function
Public Function JsonParseWithCap(ByRef a As Arena, src As Pointer, maxNodes As Integer) As JsonDoc
  Dim doc As JsonDoc = JsonDocNew(ByRef a, maxNodes)
  If Not doc.ok Then
    Return doc
  End If
  If IsNull(src) Then
    doc.ok = False
    doc.errMsg = "null JSON input"
    Return doc
  End If
  Dim p As JsonParser With (
    src = src,
    srcLen = StrLen(src),
    pos = 0,
    depth = 0,
    maxDepth = 64
  )
  Dim rootId As Integer = JpParseValue(ByRef a, ByRef doc, ByRef p)
  If (rootId < 0) Or (Not doc.ok) Then
    doc.ok = False
    doc.root = -1
    Return doc
  End If
  JpSkipWs(ByRef p)
  If p.pos <> p.srcLen Then
    JpFail(ByRef doc, ByRef p, "trailing data after JSON root value")
    doc.root = -1
    Return doc
  End If
  doc.root = rootId
  Return doc
End Function
Public Function JsonParse(ByRef a As Arena, src As Pointer) As JsonDoc
  Dim n As Integer = StrLen(src)
  Dim est As Integer = (n / 2) + 8
  If est < 16 Then
    est = 16
  End If
  Return JsonParseWithCap(ByRef a, src, est)
End Function

' JsonFindValueEnd: find the end of the JSON value starting at the first
' non-whitespace character at or after start. Returns the offset just past
' the value's last character, or -1 if the value is malformed or
' unterminated. Pure byte scan (no DOM, no allocation); handles strings
' with escapes and bracket nesting.
Public Function JsonFindValueEnd(src As Pointer, start As Integer) As Integer
  If IsNull(src) Or (start < 0) Then
    Return -1
  End If
  Dim len As Integer = StrLen(src)
  Dim i As Integer = start
  While (i < len) And (ByteAt(src, i) = 32 Or ByteAt(src, i) = 9 Or ByteAt(src, i) = 10 Or ByteAt(src, i) = 13) Do
    i = i + 1
  End While
  If i >= len Then
    Return -1
  End If
  Dim c As Integer = ByteAt(src, i)
  If c = 34 Then
    ' String value: scan to the closing quote, honouring backslash escapes.
    i = i + 1
    While i < len Do
      Dim b As Integer = ByteAt(src, i)
      If b = 92 Then
        i = i + 2
      Else
        If b = 34 Then
          Return i + 1
        End If
        i = i + 1
      End If
    End While
    Return -1
  End If
  If (c = 123) Or (c = 91) Then
    ' Bracketed value: track depth, skipping string contents.
    Dim depth As Integer = 0
    Dim inStr As Boolean = False
    While i < len Do
      Dim b As Integer = ByteAt(src, i)
      If inStr Then
        If b = 92 Then
          i = i + 2
        Else
          If b = 34 Then
            inStr = False
          End If
          i = i + 1
        End If
      Else
        If b = 34 Then
          inStr = True
          i = i + 1
        Else
          If (b = 123) Or (b = 91) Then
            depth = depth + 1
            i = i + 1
          Else
            If (b = 125) Or (b = 93) Then
              depth = depth - 1
              i = i + 1
              If depth = 0 Then
                Return i
              End If
            Else
              i = i + 1
            End If
          End If
        End If
      End If
    End While
    Return -1
  End If
  If (c = 45) Or (c >= 48) And (c <= 57) Or (c = 116) Or (c = 102) Or (c = 110) Then
    ' Scalar (number / true / false / null): scan until a value terminator.
    While (i < len) And (ByteAt(src, i) <> 32) And (ByteAt(src, i) <> 9) And (ByteAt(src, i) <> 10) And (ByteAt(src, i) <> 13) And (ByteAt(src, i) <> 44) And (ByteAt(src, i) <> 125) And (ByteAt(src, i) <> 93) Do
      i = i + 1
    End While
    Return i
  End If
  Return -1
End Function

' JsonParseSlice: parse exactly one JSON value from src[start..endPos)
' (endPos = the result of JsonFindValueEnd, or any position where the value
' ends exactly). The node cap is proportional to the slice, so a huge
' document with one small slice of interest parses without a whole-document
' cap (the JsonParseWithCap 400k-node workaround). Trailing content
' outside the slice is ignored; the value must consume the slice exactly.
Public Function JsonParseSlice(ByRef a As Arena, src As Pointer, start, endPos As Integer) As JsonDoc
  Dim doc As JsonDoc = JsonDocNew(ByRef a, ((endPos - start) / 2) + 8)
  If Not doc.ok Then
    Return doc
  End If
  If IsNull(src) Or (start < 0) Or (endPos < start) Or (endPos > StrLen(src)) Then
    doc.ok = False
    doc.errMsg = "invalid slice range"
    Return doc
  End If
  Dim p As JsonParser With (
    src = src,
    srcLen = endPos,
    pos = start,
    depth = 0,
    maxDepth = 64
  )
  Dim rootId As Integer = JpParseValue(ByRef a, ByRef doc, ByRef p)
  If (rootId < 0) Or (Not doc.ok) Then
    doc.ok = False
    doc.root = -1
    Return doc
  End If
  JpSkipWs(ByRef p)
  If p.pos <> endPos Then
    JpFail(ByRef doc, ByRef p, "slice does not end at value boundary")
    doc.root = -1
    Return doc
  End If
  doc.root = rootId
  Return doc
End Function

' JsonParseFlatMap: parse a top-level flat object { "key": value, ... } into
' a regular JsonDoc, bounded by maxEntries instead of a whole-document node
' guess (the JsonParseWithCap 400k workaround). Values parse with the same
' value parser, so arrays/objects nest normally — but every nested node
' counts against the pool, so maxEntries must also cover container values;
' for scalar-valued maps (vocab tables, configs) maxEntries = entry count is
' exact. Keys are arena-owned; the result is a normal JsonDoc object
' (JsonLen/JsonFirst/JsonNext/JsonKey/JsonGet as usual). Fails loudly on a
' non-object root, malformed separators, trailing data, extra entries, or
' pool overflow — never silently truncates.
Public Function JsonParseFlatMap(ByRef a As Arena, src As Pointer, maxEntries As Integer) As JsonDoc
  Dim doc As JsonDoc = JsonDocNew(ByRef a, maxEntries + 4)
  If Not doc.ok Then
    Return doc
  End If
  If IsNull(src) Then
    doc.ok = False
    doc.errMsg = "null JSON input"
    Return doc
  End If
  Dim p As JsonParser With (
    src = src,
    srcLen = StrLen(src),
    pos = 0,
    depth = 0,
    maxDepth = 64
  )
  JpSkipWs(ByRef p)
  If JpPeek(ByRef p) <> 123 Then
    JpFail(ByRef doc, ByRef p, "flat map: expected '{' at top level")
    doc.root = -1
    Return doc
  End If
  p.pos = p.pos + 1
  Dim rootId As Integer = JsonAllocNode(ByRef doc, JsonObject)
  If rootId < 0 Then
    doc.root = -1
    Return doc
  End If
  doc.root = rootId
  JpSkipWs(ByRef p)
  If JpPeek(ByRef p) = 125 Then
    p.pos = p.pos + 1
    Return doc
  End If
  Dim entryCount As Integer = 0
  While True Do
    JpSkipWs(ByRef p)
    If JpPeek(ByRef p) <> 34 Then
      JpFail(ByRef doc, ByRef p, "flat map: expected a string key")
      doc.root = -1
      Return doc
    End If
    Dim kp As Pointer = 0
    Dim kl As Integer = 0
    If Not JpParseRawString(ByRef a, ByRef doc, ByRef p, ByRef kp, ByRef kl) Then
      doc.root = -1
      Return doc
    End If
    JpSkipWs(ByRef p)
    If JpPeek(ByRef p) <> 58 Then
      JpFail(ByRef doc, ByRef p, "flat map: expected ':' after key")
      doc.root = -1
      Return doc
    End If
    p.pos = p.pos + 1
    Dim vid As Integer = JpParseValue(ByRef a, ByRef doc, ByRef p)
    If vid < 0 Then
      doc.root = -1
      Return doc
    End If
    If entryCount >= maxEntries Then
      JpFail(ByRef doc, ByRef p, "flat map: more than maxEntries entries")
      doc.root = -1
      Return doc
    End If
    entryCount = entryCount + 1
    Dim arr() As JsonNode = doc.nodes
    arr(vid).key = kp
    arr(vid).keyLen = kl
    JsonLinkChild(ByRef doc, rootId, vid)
    JpSkipWs(ByRef p)
    Dim sep As Integer = JpPeek(ByRef p)
    If sep = 44 Then
      p.pos = p.pos + 1
    Else
      If sep = 125 Then
        p.pos = p.pos + 1
        Break
      End If
      JpFail(ByRef doc, ByRef p, "flat map: expected ',' or '}' between entries")
      doc.root = -1
      Return doc
    End If
  End While
  JpSkipWs(ByRef p)
  If p.pos <> p.srcLen Then
    JpFail(ByRef doc, ByRef p, "trailing data after flat map")
    doc.root = -1
    Return doc
  End If
  Return doc
End Function
Public Function JsonIsValid(ByRef doc As JsonDoc, id As Integer) As Boolean
  If IsNull(doc.nodes) Then
    Return False
  End If
  Return (id >= 0) And (id < doc.count)
End Function
Public Function JsonKindOf(ByRef doc As JsonDoc, id As Integer) As Integer
  If Not JsonIsValid(ByRef doc, id) Then
    Return JsonInvalid
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).kind
End Function
Public Function JsonIsNull(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonNull
End Function
Public Function JsonIsBool(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonBool
End Function
Public Function JsonIsInt(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonInt
End Function
Public Function JsonIsFloat(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonFloat
End Function
Public Function JsonIsNumber(ByRef doc As JsonDoc, id As Integer) As Boolean
  Dim k As Integer = JsonKindOf(ByRef doc, id)
  Return (k = JsonInt) Or (k = JsonFloat)
End Function
Public Function JsonIsString(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonString
End Function
Public Function JsonIsArray(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonArray
End Function
Public Function JsonIsObject(ByRef doc As JsonDoc, id As Integer) As Boolean
  Return JsonKindOf(ByRef doc, id) = JsonObject
End Function
Public Function JsonAsBool(ByRef doc As JsonDoc, id As Integer, fallback As Boolean) As Boolean
  If JsonKindOf(ByRef doc, id) <> JsonBool Then
    Return fallback
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).boolVal
End Function
Public Function JsonAsLong(ByRef doc As JsonDoc, id As Integer, fallback As Long) As Long
  Dim k As Integer = JsonKindOf(ByRef doc, id)
  If (k <> JsonInt) And (k <> JsonFloat) Then
    Return fallback
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).intVal
End Function
Public Function JsonAsInt(ByRef doc As JsonDoc, id As Integer, fallback As Integer) As Integer
  Dim k As Integer = JsonKindOf(ByRef doc, id)
  If (k <> JsonInt) And (k <> JsonFloat) Then
    Return fallback
  End If
  Dim arr() As JsonNode = doc.nodes
  Return Integer(arr(id).intVal)
End Function
Public Function JsonAsDouble(ByRef doc As JsonDoc, id As Integer, fallback As Double) As Double
  Dim k As Integer = JsonKindOf(ByRef doc, id)
  If (k <> JsonInt) And (k <> JsonFloat) Then
    Return fallback
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).floatVal
End Function
Public Function JsonAsString(ByRef doc As JsonDoc, id As Integer, fallback As Pointer) As Pointer
  If JsonKindOf(ByRef doc, id) <> JsonString Then
    Return fallback
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).strVal
End Function
Public Function JsonStrLen(ByRef doc As JsonDoc, id As Integer) As Integer
  If JsonKindOf(ByRef doc, id) <> JsonString Then
    Return 0
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).strLen
End Function
Public Function JsonLen(ByRef doc As JsonDoc, id As Integer) As Integer
  Dim k As Integer = JsonKindOf(ByRef doc, id)
  If (k <> JsonArray) And (k <> JsonObject) Then
    Return 0
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(id).childCount
End Function
Public Function JsonFirst(ByRef doc As JsonDoc, parentId As Integer) As Integer
  Dim k As Integer = JsonKindOf(ByRef doc, parentId)
  If (k <> JsonArray) And (k <> JsonObject) Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(parentId).firstChild
End Function
Public Function JsonNext(ByRef doc As JsonDoc, nodeId As Integer) As Integer
  If Not JsonIsValid(ByRef doc, nodeId) Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(nodeId).nextSibling
End Function
Public Function JsonKey(ByRef doc As JsonDoc, nodeId As Integer) As Pointer
  If Not JsonIsValid(ByRef doc, nodeId) Then
    Return 0
  End If
  Dim arr() As JsonNode = doc.nodes
  Return arr(nodeId).key
End Function
Public Function JsonAt(ByRef doc As JsonDoc, arrId As Integer, idx As Integer) As Integer
  If (JsonKindOf(ByRef doc, arrId) <> JsonArray) Or (idx < 0) Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  If idx >= arr(arrId).childCount Then
    Return -1
  End If
  Dim cur As Integer = arr(arrId).firstChild
  Dim i As Integer = 0
  While (cur >= 0) And (i < idx) Do
    cur = arr(cur).nextSibling
    i = i + 1
  End While
  Return cur
End Function
Public Function JsonGet(ByRef doc As JsonDoc, objId As Integer, key As Pointer) As Integer
  If (JsonKindOf(ByRef doc, objId) <> JsonObject) Or IsNull(key) Then
    Return -1
  End If
  Dim kLen As Integer = StrLen(key)
  Dim arr() As JsonNode = doc.nodes
  Dim cur As Integer = arr(objId).firstChild
  Dim found As Integer = -1
  While cur >= 0 Do
    If JsonStrEqBytes(arr(cur).key, arr(cur).keyLen, key, kLen) Then
      found = cur
    End If
    cur = arr(cur).nextSibling
  End While
  Return found
End Function
Public Function JsonHas(ByRef doc As JsonDoc, objId As Integer, key As Pointer) As Boolean
  Return JsonGet(ByRef doc, objId, key) >= 0
End Function
Public Function JsonGetString(ByRef doc As JsonDoc, objId As Integer, key As Pointer, fallback As Pointer) As Pointer
  Return JsonAsString(ByRef doc, JsonGet(ByRef doc, objId, key), fallback)
End Function
Public Function JsonGetInt(ByRef doc As JsonDoc, objId As Integer, key As Pointer, fallback As Integer) As Integer
  Return JsonAsInt(ByRef doc, JsonGet(ByRef doc, objId, key), fallback)
End Function
Public Function JsonGetLong(ByRef doc As JsonDoc, objId As Integer, key As Pointer, fallback As Long) As Long
  Return JsonAsLong(ByRef doc, JsonGet(ByRef doc, objId, key), fallback)
End Function
Public Function JsonGetDouble(ByRef doc As JsonDoc, objId As Integer, key As Pointer, fallback As Double) As Double
  Return JsonAsDouble(ByRef doc, JsonGet(ByRef doc, objId, key), fallback)
End Function
Public Function JsonGetBool(ByRef doc As JsonDoc, objId As Integer, key As Pointer, fallback As Boolean) As Boolean
  Return JsonAsBool(ByRef doc, JsonGet(ByRef doc, objId, key), fallback)
End Function
Public Function JsonNewNull(ByRef doc As JsonDoc) As Integer
  Return JsonAllocNode(ByRef doc, JsonNull)
End Function
Public Function JsonNewBool(ByRef doc As JsonDoc, val As Boolean) As Integer
  Dim id As Integer = JsonAllocNode(ByRef doc, JsonBool)
  If id < 0 Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  arr(id).boolVal = val
  If val Then
    arr(id).intVal = 1
  End If
  Return id
End Function
Public Function JsonNewInt(ByRef doc As JsonDoc, val As Long) As Integer
  Dim id As Integer = JsonAllocNode(ByRef doc, JsonInt)
  If id < 0 Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  arr(id).intVal = val
  arr(id).floatVal = Double(val)
  Return id
End Function
Public Function JsonNewDouble(ByRef doc As JsonDoc, val As Double) As Integer
  Dim id As Integer = JsonAllocNode(ByRef doc, JsonFloat)
  If id < 0 Then
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  arr(id).floatVal = val
  arr(id).intVal = Long(val)
  Return id
End Function
Public Function JsonNewString(ByRef a As Arena, ByRef doc As JsonDoc, s As Pointer) As Integer
  Dim id As Integer = JsonAllocNode(ByRef doc, JsonString)
  If id < 0 Then
    Return -1
  End If
  Dim n As Integer = StrLen(s)
  Dim cp As Pointer = JsonCopyBytes(ByRef a, s, n)
  If IsNull(cp) Then
    doc.ok = False
    doc.errMsg = "arena out of memory"
    Return -1
  End If
  Dim arr() As JsonNode = doc.nodes
  arr(id).strVal = cp
  arr(id).strLen = n
  Return id
End Function
Public Function JsonNewArray(ByRef doc As JsonDoc) As Integer
  Return JsonAllocNode(ByRef doc, JsonArray)
End Function
Public Function JsonNewObject(ByRef doc As JsonDoc) As Integer
  Return JsonAllocNode(ByRef doc, JsonObject)
End Function
Public Function JsonArrayPush(ByRef doc As JsonDoc, arrId As Integer, elemId As Integer) As Boolean
  If (JsonKindOf(ByRef doc, arrId) <> JsonArray) Or (Not JsonIsValid(ByRef doc, elemId)) Then
    Return False
  End If
  JsonLinkChild(ByRef doc, arrId, elemId)
  Return True
End Function
Public Function JsonObjectSet(ByRef a As Arena, ByRef doc As JsonDoc, objId As Integer, key As Pointer, valId As Integer) As Boolean
  If (JsonKindOf(ByRef doc, objId) <> JsonObject) Or IsNull(key) Or (Not JsonIsValid(ByRef doc, valId)) Then
    Return False
  End If
  Dim kLen As Integer = StrLen(key)
  Dim kCopy As Pointer = JsonCopyBytes(ByRef a, key, kLen)
  If IsNull(kCopy) Then
    doc.ok = False
    doc.errMsg = "arena out of memory"
    Return False
  End If
  Dim arr() As JsonNode = doc.nodes
  arr(valId).key = kCopy
  arr(valId).keyLen = kLen
  JsonLinkChild(ByRef doc, objId, valId)
  Return True
End Function
Public Function JwNew(ByRef a As Arena, cap As Integer) As JsonWriter
  Dim c As Integer = cap
  If c < 1 Then
    c = 1
  End If
  Dim buf As Pointer = ArenaAllocBytes(ByRef a, c)
  Dim w As JsonWriter
  w.buf = buf
  w.length = 0
  w.cap = 0
  w.depth = 0
  w.expectVal = False
  w.overflow = False
  If Not IsNull(buf) Then
    w.cap = c
    buf(0) = 0
  Else
    w.overflow = True
  End If
  Return w
End Function
Public Sub JwPutByte(ByRef w As JsonWriter, ch As Integer)
  If IsNull(w.buf) Then
    w.overflow = True
    Return
  End If
  If w.length + 1 >= w.cap Then
    w.overflow = True
    Return
  End If
  w.buf(w.length) = Byte(ch And 255)
  w.length = w.length + 1
  w.buf(w.length) = 0
End Sub
Public Sub JwPutBytes(ByRef w As JsonWriter, s As Pointer, n As Integer)
  If IsNull(s) Or (n <= 0) Then
    Return
  End If
  For i = 0 To n - 1 Do
    JwPutByte(ByRef w, JsonByteAt(s, i))
  End For
End Sub
Public Sub JwPutStr(ByRef w As JsonWriter, s As Pointer)
  If IsNull(s) Then
    Return
  End If
  JwPutBytes(ByRef w, s, StrLen(s))
End Sub
Public Sub JwPutEscapedBytes(ByRef w As JsonWriter, s As Pointer, n As Integer)
  JwPutByte(ByRef w, 34)
  If (Not IsNull(s)) And (n > 0) Then
    For i = 0 To n - 1 Do
      Dim c As Integer = JsonByteAt(s, i)
      Match c With
        Case 34 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 34)
        Case 92 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 92)
        Case 8 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 98)
        Case 12 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 102)
        Case 10 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 110)
        Case 13 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 114)
        Case 9 Then
          JwPutByte(ByRef w, 92)
          JwPutByte(ByRef w, 116)
        Case _ Then
          If c < 32 Then
            JwPutStr(ByRef w, "\\u00")
            JwPutByte(ByRef w, JsonHexChar(c Shr 4))
            JwPutByte(ByRef w, JsonHexChar(c))
          Else
            JwPutByte(ByRef w, c)
          End If
      End Match
    End For
  End If
  JwPutByte(ByRef w, 34)
End Sub
Public Sub JwBeforeValue(ByRef w As JsonWriter)
  If w.expectVal Then
    w.expectVal = False
    Return
  End If
  If w.depth > 0 Then
    Dim top As Integer = w.depth - 1
    If w.stackCount(top) > 0 Then
      JwPutByte(ByRef w, 44)
    End If
    w.stackCount(top) = w.stackCount(top) + 1
  End If
End Sub
Public Sub JwPutLongRaw(ByRef w As JsonWriter, n As Long)
  If n = 0 Then
    JwPutByte(ByRef w, 48)
    Return
  End If
  Dim v As Long = n
  If v < 0 Then
    JwPutByte(ByRef w, 45)
  Else
    v = 0 - v
  End If
  Dim rev(32) As Byte
  Dim cnt As Integer = 0
  While v < 0 Do
    Dim digit As Integer = Integer(0 - (v Mod 10))
    rev(cnt) = Byte(48 + digit)
    cnt = cnt + 1
    v = v / 10
  End While
  For i = 0 To cnt - 1 Do
    JwPutByte(ByRef w, rev(cnt - 1 - i) And 255)
  End For
End Sub
