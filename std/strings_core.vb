Public Structure StrView
  Dim data As Pointer
  Dim length As Integer
End Structure
Public Structure StrBuilder
  Dim buf As Pointer
  Dim length, cap As Integer
  ' v0.18.0: growable mode (SbGrowNew) — `arena` is a PRIVATE arena owned
  ' by the builder; `owned` guards growth/destroy. SbNew builders keep the
  ' fixed-capacity contract (arena untouched, owned = False).
  Dim arena As Arena
  Dim owned As Boolean
End Structure
Public Function ByteAt(s As Pointer, i As Integer) As Integer
  Dim b As Integer = s(i)
  Return b And 255
End Function
Public Function IsSpaceByte(c As Integer) As Boolean
  If c = 32 Then
    Return True
  End If
  If c = 9 Then
    Return True
  End If
  If c = 10 Then
    Return True
  End If
  If c = 13 Then
    Return True
  End If
  Return False
End Function
Public Function StrLen(s As Pointer) As Integer
  If IsNull(s) Then
    Return 0
  End If
  Dim i As Integer = 0
  While ByteAt(s, i) <> 0 Do
    i = i + 1
  End While
  Return i
End Function
Public Function StrCmp(a As Pointer, b As Pointer) As Integer
  If IsNull(a) Then
    If IsNull(b) Then
      Return 0
    End If
    Return 0 - ByteAt(b, 0)
  End If
  If IsNull(b) Then
    Return ByteAt(a, 0)
  End If
  Dim i As Integer = 0
  Dim done As Boolean = False
  Dim res As Integer = 0
  While Not done Do
    Dim ca As Integer = ByteAt(a, i)
    Dim cb As Integer = ByteAt(b, i)
    If ca <> cb Then
      res = ca - cb
      done = True
    Else
      If ca = 0 Then
        res = 0
        done = True
      Else
        i = i + 1
      End If
    End If
  End While
  Return res
End Function
Public Function StrEq(a As Pointer, b As Pointer) As Boolean
  Return StrCmp(a, b) = 0
End Function
Public Function StrStartsWith(s As Pointer, prefix As Pointer) As Boolean
  If IsNull(prefix) Then
    Return True
  End If
  If IsNull(s) Then
    Return ByteAt(prefix, 0) = 0
  End If
  Dim i As Integer = 0
  Dim cp As Integer = ByteAt(prefix, 0)
  While cp <> 0 Do
    Dim cs As Integer = ByteAt(s, i)
    If cs <> cp Then
      Return False
    End If
    i = i + 1
    cp = ByteAt(prefix, i)
  End While
  Return True
End Function
Public Function StrEndsWith(s As Pointer, suffix As Pointer) As Boolean
  If IsNull(suffix) Then
    Return True
  End If
  Dim sufLen As Integer = StrLen(suffix)
  If sufLen = 0 Then
    Return True
  End If
  Dim sLen As Integer = StrLen(s)
  If sufLen > sLen Then
    Return False
  End If
  Dim off As Integer = sLen - sufLen
  For i = 0 To sufLen - 1 Do
    Dim cs As Integer = ByteAt(s, off + i)
    Dim cp As Integer = ByteAt(suffix, i)
    If cs <> cp Then
      Return False
    End If
  End For
  Return True
End Function
Public Function StrIndexOf(s As Pointer, ch As Integer) As Integer
  If IsNull(s) Then
    Return -1
  End If
  Dim target As Integer = ch And 255
  Dim i As Integer = 0
  Dim c As Integer = ByteAt(s, 0)
  While c <> 0 Do
    If c = target Then
      Return i
    End If
    i = i + 1
    c = ByteAt(s, i)
  End While
  Return -1
End Function
Public Function StrFind(haystack As Pointer, needle As Pointer) As Integer
  If IsNull(needle) Then
    Return 0
  End If
  Dim nLen As Integer = StrLen(needle)
  If nLen = 0 Then
    Return 0
  End If
  If IsNull(haystack) Then
    Return -1
  End If
  Dim hLen As Integer = StrLen(haystack)
  If nLen > hLen Then
    Return -1
  End If
  For i = 0 To hLen - nLen Do
    Dim j As Integer = 0
    Dim matched As Boolean = True
    While j < nLen Do
      Dim ch As Integer = ByteAt(haystack, i + j)
      Dim cn As Integer = ByteAt(needle, j)
      If ch <> cn Then
        matched = False
        j = nLen
      Else
        j = j + 1
      End If
    End While
    If matched Then
      Return i
    End If
  End For
  Return -1
End Function
Public Function StrCopy(ByRef a As Arena, s As Pointer) As Pointer
  Dim n As Integer = StrLen(s)
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, n + 1)
  If IsNull(dst) Then
    Return 0
  End If
  If Not IsNull(s) Then
    For i = 0 To n - 1 Do
      dst(i) = s(i)
    End For
  End If
  dst(n) = 0
  Return dst
End Function
Public Function StrSubstr(ByRef a As Arena, s As Pointer, start As Integer, length As Integer) As Pointer
  Dim st As Integer = start
  If st < 0 Then
    st = 0
  End If
  Dim sLen As Integer = StrLen(s)
  If st >= sLen Then
    Return StrCopy(ByRef a, "")
  End If
  If length <= 0 Then
    Return StrCopy(ByRef a, "")
  End If
  Dim avail As Integer = sLen - st
  Dim take As Integer = length
  If take > avail Then
    take = avail
  End If
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, take + 1)
  If IsNull(dst) Then
    Return 0
  End If
  For i = 0 To take - 1 Do
    dst(i) = s(st + i)
  End For
  dst(take) = 0
  Return dst
End Function
Public Function StrConcat(ByRef a As Arena, aStr As Pointer, bStr As Pointer) As Pointer
  Dim lenA As Integer = StrLen(aStr)
  Dim lenB As Integer = StrLen(bStr)
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, lenA + lenB + 1)
  If IsNull(dst) Then
    Return 0
  End If
  If Not IsNull(aStr) Then
    For i = 0 To lenA - 1 Do
      dst(i) = aStr(i)
    End For
  End If
  If Not IsNull(bStr) Then
    For i = 0 To lenB - 1 Do
      dst(lenA + i) = bStr(i)
    End For
  End If
  dst(lenA + lenB) = 0
  Return dst
End Function
Public Function StrTrim(ByRef a As Arena, s As Pointer) As Pointer
  If IsNull(s) Then
    Return StrCopy(ByRef a, "")
  End If
  Dim n As Integer = StrLen(s)
  Dim lo As Integer = 0
  Dim scanning As Boolean = True
  While scanning Do
    If lo >= n Then
      scanning = False
    Else
      If IsSpaceByte(ByteAt(s, lo)) Then
        lo = lo + 1
      Else
        scanning = False
      End If
    End If
  End While
  Dim hi As Integer = n
  scanning = True
  While scanning Do
    If hi <= lo Then
      scanning = False
    Else
      If IsSpaceByte(ByteAt(s, hi - 1)) Then
        hi = hi - 1
      Else
        scanning = False
      End If
    End If
  End While
  Return StrSubstr(ByRef a, s, lo, hi - lo)
End Function
Public Function StrToUpper(ByRef a As Arena, s As Pointer) As Pointer
  Dim n As Integer = StrLen(s)
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, n + 1)
  If IsNull(dst) Then
    Return 0
  End If
  If Not IsNull(s) Then
    For i = 0 To n - 1 Do
      Dim c As Integer = ByteAt(s, i)
      If c >= 97 Then
        If c <= 122 Then
          c = c - 32
        End If
      End If
      dst(i) = c
    End For
  End If
  dst(n) = 0
  Return dst
End Function
Public Function StrToLower(ByRef a As Arena, s As Pointer) As Pointer
  Dim n As Integer = StrLen(s)
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, n + 1)
  If IsNull(dst) Then
    Return 0
  End If
  If Not IsNull(s) Then
    For i = 0 To n - 1 Do
      Dim c As Integer = ByteAt(s, i)
      If c >= 65 Then
        If c <= 90 Then
          c = c + 32
        End If
      End If
      dst(i) = c
    End For
  End If
  dst(n) = 0
  Return dst
End Function
Public Function StrToInt(s As Pointer) As Integer
  If IsNull(s) Then
    Return 0
  End If
  Dim i As Integer = 0
  Dim skipping As Boolean = True
  While skipping Do
    Dim c As Integer = ByteAt(s, i)
    If IsSpaceByte(c) Then
      i = i + 1
    Else
      skipping = False
    End If
  End While
  Dim neg As Boolean = False
  Dim first As Integer = ByteAt(s, i)
  If first = 45 Then
    neg = True
    i = i + 1
  Else
    If first = 43 Then
      i = i + 1
    End If
  End If
  Dim acc As Integer = 0
  Dim parsing As Boolean = True
  While parsing Do
    Dim c As Integer = ByteAt(s, i)
    If c >= 48 Then
      If c <= 57 Then
        acc = acc * 10 - (c - 48)
        i = i + 1
      Else
        parsing = False
      End If
    Else
      parsing = False
    End If
  End While
  If neg Then
    Return acc
  End If
  Return 0 - acc
End Function
' 10^exp by fast exponentiation. Mirrors the JSON module's pow10 but is kept
' private here so std/strings.vb stays self-contained (no json dependency).
Private Function StrPow10(exp As Integer) As Double
  Dim e As Integer = exp
  Dim negFlag As Boolean = False
  If e < 0 Then
    negFlag = True
    e = 0 - e
  End If
  If e > 308 Then
    If negFlag Then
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
  If negFlag Then
    Return 1.0 / res
  End If
  Return res
End Function
' Parse the leading double in s: optional leading whitespace, sign, integer
' digits, optional .fraction, and optional e/E exponent. Lenient like StrToInt:
' a null pointer or a string with no digits yields 0.0, and trailing junk after
' a valid number is ignored ("12abc" -> 12.0). Leading zeros are accepted
' ("007" -> 7.0), unlike the strict JSON number scanner. Fraction digits are
' capped at 300 and the exponent at 10000 so a pathological input cannot spin.
Public Function StrToDouble(s As Pointer) As Double
  If IsNull(s) Then
    Return 0.0
  End If
  Dim i As Integer = 0
  Dim c As Integer = ByteAt(s, 0)
  Dim skipping As Boolean = True
  While skipping Do
    If IsSpaceByte(c) Then
      i = i + 1
      c = ByteAt(s, i)
    Else
      skipping = False
    End If
  End While
  Dim neg As Boolean = False
  If c = 45 Then
    neg = True
    i = i + 1
    c = ByteAt(s, i)
  Else
    If c = 43 Then
      i = i + 1
      c = ByteAt(s, i)
    End If
  End If
  Dim mant As Double = 0.0
  Dim fracScale As Integer = 0
  Dim sawDigit As Boolean = False
  While (c >= 48) And (c <= 57) Do
    mant = mant * 10.0 + Double(c - 48)
    sawDigit = True
    i = i + 1
    c = ByteAt(s, i)
  End While
  If c = 46 Then
    i = i + 1
    c = ByteAt(s, i)
    While (c >= 48) And (c <= 57) Do
      If fracScale < 300 Then
        mant = mant * 10.0 + Double(c - 48)
        fracScale = fracScale + 1
      End If
      sawDigit = True
      i = i + 1
      c = ByteAt(s, i)
    End While
  End If
  If Not sawDigit Then
    Return 0.0
  End If
  Dim expVal As Integer = 0
  If (c = 101) Or (c = 69) Then
    i = i + 1
    c = ByteAt(s, i)
    Dim expNeg As Boolean = False
    If c = 45 Then
      expNeg = True
      i = i + 1
      c = ByteAt(s, i)
    Else
      If c = 43 Then
        i = i + 1
        c = ByteAt(s, i)
      End If
    End If
    While (c >= 48) And (c <= 57) Do
      If expVal < 10000 Then
        expVal = expVal * 10 + (c - 48)
      End If
      i = i + 1
      c = ByteAt(s, i)
    End While
    If expNeg Then
      expVal = 0 - expVal
    End If
  End If
  Dim netExp As Integer = expVal - fracScale
  Dim val As Double = mant
  If val <> 0.0 Then
    If netExp < 0 Then
      ' Divide by an exact power of ten: IEEE division rounds once, so
      ' small decimals land on the correctly rounded double. Multiplying
      ' by StrPow10(netExp) instead computes mant times 1 over 10 to the
      ' k (two roundings), 1 ulp off for values like 2.675.
      val = val / StrPow10(0 - netExp)
    End If
    If netExp > 0 Then
      val = val * StrPow10(netExp)
    End If
  End If
  If neg Then
    Return 0.0 - val
  End If
  Return val
End Function
Public Function IntToStr(ByRef a As Arena, n As Integer) As Pointer
  If n = 0 Then
    Return StrCopy(ByRef a, "0")
  End If
  Dim v As Integer = n
  Dim neg As Boolean = False
  If v < 0 Then
    neg = True
  Else
    v = 0 - v
  End If
  Dim rev(32) As Byte
  Dim count As Integer = 0
  While v < 0 Do
    Dim digit As Integer = 0 - (v Mod 10)
    rev(count) = 48 + digit
    count = count + 1
    v = v / 10
  End While
  Dim total As Integer = count
  If neg Then
    total = total + 1
  End If
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, total + 1)
  If IsNull(dst) Then
    Return 0
  End If
  Dim pos As Integer = 0
  If neg Then
    dst(0) = 45
    pos = 1
  End If
  For i = 0 To count - 1 Do
    dst(pos + i) = rev(count - 1 - i)
  End For
  dst(total) = 0
  Return dst
End Function
Public Function StrViewFrom(s As Pointer) As StrView
  Return StrView(s, StrLen(s))
End Function
Public Function StrViewEq(a As StrView, b As StrView) As Boolean
  If a.length <> b.length Then
    Return False
  End If
  If a.length <= 0 Then
    Return True
  End If
  If IsNull(a.data) Then
    Return False
  End If
  If IsNull(b.data) Then
    Return False
  End If
  For i = 0 To a.length - 1 Do
    Dim ca As Integer = ByteAt(a.data, i)
    Dim cb As Integer = ByteAt(b.data, i)
    If ca <> cb Then
      Return False
    End If
  End For
  Return True
End Function
Public Function SbNew(ByRef a As Arena, cap As Integer) As StrBuilder
  Dim c As Integer = cap
  If c < 1 Then
    c = 1
  End If
  Dim buf As Pointer = ArenaAllocBytes(ByRef a, c)
  buf(0) = 0
  Dim sb As StrBuilder = StrBuilder With (buf = buf, length = 0, cap = c)
  Return sb
End Function
Public Function SbGrowNew(cap As Integer) As StrBuilder
  ' v0.18.0: growable builder — owns a PRIVATE arena; appends auto-grow
  ' (double, min needed) instead of failing at capacity. Reclaim with
  ' ArenaDestroy(ByRef sb.arena). Do not copy the builder after use.
  Dim c As Integer = cap
  If c < 1 Then
    c = 16
  End If
  Dim ar As Arena = ArenaCreate(c + 16)
  Dim buf As Pointer = ArenaAllocBytes(ByRef ar, c)
  buf(0) = 0
  Dim sb As StrBuilder = StrBuilder With (buf = buf, length = 0, cap = c, arena = ar, owned = True)
  Return sb
End Function
Public Sub SbEnsureCap(ByRef sb As StrBuilder, need As Integer)
  ' v0.18.0: grow owned (SbGrowNew) builders to fit `need` more bytes plus
  ' the NUL terminator. Growth reallocates in a fresh private arena and
  ' releases the old one (peak ≈ 2× capacity). No-op for fixed-capacity
  ' SbNew builders (their append functions then fail loudly at capacity).
  If sb.length + need < sb.cap Then
    Return
  End If
  If Not sb.owned Then
    Return
  End If
  Dim newCap As Integer = sb.cap * 2
  Dim needed As Integer = sb.length + need + 1
  If newCap < needed Then
    newCap = needed
  End If
  Dim ar2 As Arena = ArenaCreate(newCap + 16)
  Dim fresh As Pointer = ArenaAllocBytes(ByRef ar2, newCap)
  For i = 0 To sb.length - 1 Do
    fresh(i) = sb.buf(i)
  End For
  fresh(sb.length) = 0
  ArenaDestroy(ByRef sb.arena)
  sb.arena = ar2
  sb.buf = fresh
  sb.cap = newCap
End Sub
Public Sub SbAppendChar(ByRef sb As StrBuilder, ch As Integer)
  Assert Not IsNull(sb.buf), "SbAppendChar: builder not initialized"
  SbEnsureCap(ByRef sb, 1)
  Assert sb.length + 1 < sb.cap, "SbAppendChar: builder capacity exceeded"
  sb.buf(sb.length) = ch And 255
  sb.length = sb.length + 1
  sb.buf(sb.length) = 0
End Sub
Public Sub SbAppend(ByRef sb As StrBuilder, s As Pointer)
  Assert Not IsNull(sb.buf), "SbAppend: builder not initialized"
  If IsNull(s) Then
    Return
  End If
  Dim slen As Integer = StrLen(s)
  SbEnsureCap(ByRef sb, slen)
  Assert sb.length + slen < sb.cap, "SbAppend: builder capacity exceeded"
  For i = 0 To slen - 1 Do
    sb.buf(sb.length) = ByteAt(s, i)
    sb.length = sb.length + 1
  End For
  sb.buf(sb.length) = 0
End Sub
Public Sub SbAppendInt(ByRef sb As StrBuilder, n As Integer)
  If n = 0 Then
    SbAppendChar(ByRef sb, 48)
    Return
  End If
  Dim v As Integer = n
  If v < 0 Then
    SbAppendChar(ByRef sb, 45)
  Else
    v = 0 - v
  End If
  Dim rev(32) As Byte
  Dim count As Integer = 0
  While v < 0 Do
    Dim digit As Integer = 0 - (v Mod 10)
    rev(count) = 48 + digit
    count = count + 1
    v = v / 10
  End While
  For i = 0 To count - 1 Do
    SbAppendChar(ByRef sb, rev(count - 1 - i) And 255)
  End For
End Sub
Public Function SbFinish(ByRef sb As StrBuilder) As Pointer
  Assert Not IsNull(sb.buf), "SbFinish: builder not initialized"
  sb.buf(sb.length) = 0
  Return sb.buf
End Function
Public Sub SbReset(ByRef sb As StrBuilder)
  sb.length = 0
  If Not IsNull(sb.buf) Then
    sb.buf(0) = 0
  End If
End Sub
Public Sub SbAppendSlice(ByRef sb As StrBuilder, s As Pointer, length As Integer)
  Assert Not IsNull(sb.buf), "SbAppendSlice: builder not initialized"
  If IsNull(s) Then
    Return
  End If
  If length <= 0 Then
    Return
  End If
  SbEnsureCap(ByRef sb, length)
  Assert sb.length + length < sb.cap, "SbAppendSlice: builder capacity exceeded"
  For i = 0 To length - 1 Do
    sb.buf(sb.length) = ByteAt(s, i)
    sb.length = sb.length + 1
  End For
  sb.buf(sb.length) = 0
End Sub
Public Sub SbAppendLine(ByRef sb As StrBuilder, s As Pointer)
  SbAppend(ByRef sb, s)
  SbAppendChar(ByRef sb, 10)
End Sub
Public Sub SbAppendBool(ByRef sb As StrBuilder, b As Boolean)
  If b Then
    SbAppend(ByRef sb, "True")
  Else
    SbAppend(ByRef sb, "False")
  End If
End Sub
Public Sub SbAppendLong(ByRef sb As StrBuilder, n As Long)
  If n = 0 Then
    SbAppendChar(ByRef sb, 48)
    Return
  End If
  Dim v As Long = n
  If v < 0 Then
    SbAppendChar(ByRef sb, 45)
  Else
    v = 0 - v
  End If
  Dim rev(32) As Byte
  Dim count As Integer = 0
  While v < 0 Do
    Dim digit As Long = 0 - (v Mod 10)
    rev(count) = 48 + Integer(digit)
    count = count + 1
    v = v / 10
  End While
  For i = 0 To count - 1 Do
    SbAppendChar(ByRef sb, rev(count - 1 - i) And 255)
  End For
End Sub
Public Sub SbAppendUByte(ByRef sb As StrBuilder, n As UByte)
  SbAppendInt(ByRef sb, Integer(n))
End Sub
Public Sub SbAppendUShort(ByRef sb As StrBuilder, n As UShort)
  SbAppendInt(ByRef sb, Integer(n))
End Sub
Public Sub SbAppendUInt(ByRef sb As StrBuilder, n As UInt)
  SbAppendLong(ByRef sb, Long(n))
End Sub
Public Sub SbAppendULong(ByRef sb As StrBuilder, n As ULong)
  If n = 0 Then
    SbAppendChar(ByRef sb, 48)
    Return
  End If
  Dim rev(20) As Byte
  Dim count As Integer = 0
  Dim v As ULong = n
  While v <> 0 Do
    Dim digit As ULong = v Mod 10
    rev(count) = 48 + Integer(digit)
    count = count + 1
    v = v / 10
  End While
  For i = 0 To count - 1 Do
    SbAppendChar(ByRef sb, rev(count - 1 - i) And 255)
  End For
End Sub
Public Sub SbAppendHex(ByRef sb As StrBuilder, n As Long)
  If n = 0 Then
    SbAppendChar(ByRef sb, 48)
    Return
  End If
  Dim rev(20) As Byte
  Dim count As Integer = 0
  Dim v As Long = n
  While v <> 0 Do
    Dim nib As Integer = Integer(v And 15)
    If nib < 10 Then
      rev(count) = 48 + nib
    Else
      rev(count) = 87 + nib
    End If
    count = count + 1
    v = v Shr 4
  End While
  For i = 0 To count - 1 Do
    SbAppendChar(ByRef sb, rev(count - 1 - i) And 255)
  End For
End Sub
Public Sub SbAppendDouble(ByRef sb As StrBuilder, v As Double, decimals As Integer)
  If v <> v Then
    SbAppend(ByRef sb, "NaN")
    Return
  End If
  Dim prec As Integer = decimals
  If prec < 0 Then
    prec = 0
  End If
  If prec > 9 Then
    prec = 9
  End If
  Dim val As Double = v
  If val < 0.0 Then
    SbAppendChar(ByRef sb, 45)
    val = 0.0 - val
  End If
  If val > 0.0 And val * 2.0 = val Then
    SbAppend(ByRef sb, "Infinity")' sign already written for -inf
    Return
  End If
  If val < Double(9223372036854775807) Then
    ' Long range: split BEFORE scaling. Scaling the whole value (val * 10^prec)
    ' overflows Long past ~9.2e16 at decimals=2 (fptosi wraps -> garbage), and
    ' even in range the product loses the fraction once ulp > 1 (ulp grows with
    ' magnitude). Splitting first keeps frac < 1, so frac * 10^prec stays exact.
    Dim intPart As Long = Long(val)
    Dim frac As Double = val - Double(intPart)
    Dim scale As Long = 1
    For pi = 0 To prec - 1 Do
      scale = scale * 10
    End For
    Dim fracDigits As Long = Long(frac * Double(scale) + 0.5)
    If fracDigits >= scale Then
      intPart = intPart + 1' carry (e.g. 9.999 -> 10.00)
      fracDigits = fracDigits - scale
    End If
    SbAppendLong(ByRef sb, intPart)
    If prec > 0 Then
      SbAppendChar(ByRef sb, 46)
      Dim div As Long = scale / 10
      While div > 0 Do
        Dim d As Long = (fracDigits / div) Mod 10
        SbAppendChar(ByRef sb, 48 + Integer(d))
        div = div / 10
      End While
    End If
  Else
    ' Beyond Long range: Double spacing here is >= 2048, so val is an integer
    ' and the fraction is always zero; extract integer digits by repeated
    ' power-of-10 division (exact for <= 15 significant digits, which is all
    ' a Double carries anyway).
    Dim pow As Double = 1.0
    While pow * 10.0 <= val Do
      pow = pow * 10.0
    End While
    While pow >= 1.0 Do
      Dim dg As Integer = Integer(val / pow)
      If dg > 9 Then
        dg = 9
      End If
      SbAppendChar(ByRef sb, 48 + dg)
      val = val - Double(dg) * pow
      pow = pow / 10.0
    End While
    If prec > 0 Then
      SbAppendChar(ByRef sb, 46)
      For fi = 0 To prec - 1 Do
        SbAppendChar(ByRef sb, 48)
      End For
    End If
  End If
End Sub
Public Function BoolToStr(b As Boolean) As Pointer
  If b Then
    Return "True"
  End If
  Return "False"
End Function
Public Function LongToStr(ByRef a As Arena, n As Long) As Pointer
  Dim sb As StrBuilder = SbNew(ByRef a, 32)
  SbAppendLong(ByRef sb, n)
  Return SbFinish(ByRef sb)
End Function
Public Function HexToStr(ByRef a As Arena, n As Long) As Pointer
  Dim sb As StrBuilder = SbNew(ByRef a, 24)
  SbAppend(ByRef sb, "0x")
  SbAppendHex(ByRef sb, n)
  Return SbFinish(ByRef sb)
End Function
Public Function DoubleToStr(ByRef a As Arena, v As Double, decimals As Integer) As Pointer
  Dim prec As Integer = decimals
  If prec < 0 Then
    prec = 0
  End If
  If prec > 9 Then
    prec = 9
  End If
  Dim av As Double = v
  If av < 0.0 Then
    av = 0.0 - av
  End If
  Dim cap As Integer = 48' sign + 19 digits + '.' + 9 frac + NUL fits with room
  If av >= Double(9223372036854775807) And av * 2.0 <> av Then
    ' Beyond Long range: count integer digits (up to 309) so the builder fits.
    Dim digits As Integer = 1
    Dim p As Double = 10.0
    While p <= av Do
      digits = digits + 1
      p = p * 10.0
    End While
    cap = digits + prec + 4
  End If
  Dim sb As StrBuilder = SbNew(ByRef a, cap)
  SbAppendDouble(ByRef sb, v, decimals)
  Return SbFinish(ByRef sb)
End Function
