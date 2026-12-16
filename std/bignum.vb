' std/bignum.vb — fixed-capacity signed big integers (512 bits, sign-magnitude).
' Pure VerBose, zero libc, zero arena: the whole value lives inside the struct
' (16 x u32 limbs + limb count + sign), so it copies by value like any struct.
'
' Range: -(2^512) < v < 2^512 (magnitude limited to 512 bits). Arithmetic that
' exceeds 512 bits WRAPS (high limbs are dropped) — there is no overflow trap;
' check magnitudes yourself if you need overflow detection. Division by zero
' returns 0 (documented; no trap facility exists).
'
' Typical use — fib(200), which overflows Long past n = 93:
'   Dim f0 As BigNum = BnFromLong(0), f1 As BigNum = BnFromLong(1)
'   For i = 0 To 198
'     Dim t As BigNum = f0 + f1
'     f0 = f1
'     f1 = t
'   End For
'   ' f1 = fib(200) = 280571172992510140037611932413038677189525
'
' Decimal I/O goes through your own buffer:
'   Dim buf(160) As Byte
'   Dim n As Integer = BnToString(f1, buf, 160)   ' n < 0 = buffer too small

Public Structure BigNum
  Dim limbs(16) As UInt   ' little-endian 32-bit magnitude limbs
  Dim n As Integer        ' significant limb count (0 = zero)
  Dim neg As Boolean      ' sign; always False when n = 0
End Structure

Public Function BnZero() As BigNum
  Dim z As BigNum
  Return z
End Function

Public Function BnLimb(a As BigNum, i As Integer) As UInt
  If i < 0 Or i >= a.n Then
    Return UInt(0)
  End If
  Return a.limbs(i)
End Function

Public Sub BnTrimRef(ByRef r As BigNum)
  ' Strip trailing zero limbs; a zero magnitude always carries neg = False.
  Dim done As Boolean = False
  While Not done Do
    If r.n > 0 Then
      If r.limbs(r.n - 1) = UInt(0) Then
        r.n = r.n - 1
      Else
        done = True
      End If
    Else
      done = True
    End If
  End While
  If r.n = 0 Then
    r.neg = False
  End If
End Sub

Public Function BnFromULong(v As ULong) As BigNum
  Dim r As BigNum
  r.limbs(0) = UInt(v)
  r.limbs(1) = UInt(v Shr 32)
  r.n = 2
  BnTrimRef(r)
  Return r
End Function

Public Function BnFromLong(v As Long) As BigNum
  Dim r As BigNum
  Dim m As ULong
  If v < 0 Then
    m = ULong(0) - ULong(v)   ' u64 two's-complement negate (safe for Long.MinValue)
    r.neg = True
  Else
    m = ULong(v)
  End If
  r.limbs(0) = UInt(m)
  r.limbs(1) = UInt(m Shr 32)
  r.n = 2
  BnTrimRef(r)
  Return r
End Function

Public Function BnMagCmp(a As BigNum, b As BigNum) As Integer
  ' Unsigned magnitude compare: 1 if |a| > |b|, -1 if |a| < |b|, 0 if equal.
  Dim m As Integer = a.n
  If b.n > m Then
    m = b.n
  End If
  For t = 0 To m - 1
    Dim i As Integer = m - 1 - t
    Dim av As UInt = BnLimb(a, i)
    Dim bv As UInt = BnLimb(b, i)
    If av > bv Then
      Return 1
    End If
    If av < bv Then
      Return -1
    End If
  End For
  Return 0
End Function

Public Sub BnMagSub(x As BigNum, y As BigNum, ByRef r As BigNum)
  ' Magnitude subtract; caller guarantees |x| >= |y|. Result in r (limbs and
  ' count; r is assumed zero-initialized above x.n).
  Dim borrow As UInt = 0
  For i = 0 To x.n - 1
    Dim xv As ULong = ULong(BnLimb(x, i))
    Dim yv As ULong = ULong(BnLimb(y, i)) + ULong(borrow)
    If xv < yv Then
      borrow = 1
      r.limbs(i) = UInt(ULong(4294967296) + xv - yv)
    Else
      borrow = 0
      r.limbs(i) = UInt(xv - yv)
    End If
  End For
  r.n = x.n
End Sub

Public Function BnAdd(a As BigNum, b As BigNum) As BigNum
  If a.neg = b.neg Then
    Dim r As BigNum
    Dim m As Integer = a.n
    If b.n > m Then
      m = b.n
    End If
    Dim carry As UInt = 0
    For i = 0 To m - 1
      Dim s As ULong = ULong(BnLimb(a, i)) + ULong(BnLimb(b, i)) + ULong(carry)
      r.limbs(i) = UInt(s)
      carry = UInt(s Shr 32)
    End For
    If m < 16 Then
      r.n = m
      If carry <> UInt(0) Then
        r.limbs(m) = carry
        r.n = m + 1
      End If
    Else
      r.n = 16   ' overflow: top carry dropped (documented wrap)
    End If
    r.neg = a.neg
    BnTrimRef(r)
    Return r
  End If
  Dim c As Integer = BnMagCmp(a, b)
  If c = 0 Then
    Return BnZero()
  End If
  Dim r2 As BigNum
  If c > 0 Then
    BnMagSub(a, b, ByRef r2)
    r2.neg = a.neg
  Else
    BnMagSub(b, a, ByRef r2)
    r2.neg = b.neg
  End If
  BnTrimRef(r2)
  Return r2
End Function

Public Function BnSub(a As BigNum, b As BigNum) As BigNum
  Dim nb As BigNum = b
  If nb.n > 0 Then
    nb.neg = Not nb.neg
  End If
  Return BnAdd(a, nb)
End Function

Public Function BnMul(a As BigNum, b As BigNum) As BigNum
  Dim r As BigNum
  If a.n = 0 Or b.n = 0 Then
    Return r
  End If
  For i = 0 To a.n - 1
    Dim carry As UInt = 0
    Dim ai As ULong = ULong(a.limbs(i))
    For j = 0 To b.n - 1
      Dim k As Integer = i + j
      If k < 16 Then
        ' limbs stay < 2^32, products < 2^64 - 2^33 + 1, carry < 2^32:
        ' the sum always fits in ULong (max 2^64 - 1).
        Dim s As ULong = ULong(r.limbs(k)) + ai * ULong(b.limbs(j)) + ULong(carry)
        r.limbs(k) = UInt(s)
        carry = UInt(s Shr 32)
      End If
    End For
    Dim k2 As Integer = i + b.n
    While carry <> UInt(0) Do
      If k2 < 16 Then
        Dim s2 As ULong = ULong(r.limbs(k2)) + ULong(carry)
        r.limbs(k2) = UInt(s2)
        carry = UInt(s2 Shr 32)
      Else
        carry = 0   ' overflow: dropped (documented wrap)
      End If
      k2 = k2 + 1
    End While
  End For
  r.n = 16
  BnTrimRef(r)
  If a.neg <> b.neg Then
    r.neg = True
  End If
  Return r
End Function

Public Sub BnDivMod(a As BigNum, b As BigNum, ByRef q As BigNum, ByRef r As BigNum)
  ' Unsigned magnitude division by shift-and-subtract (512 iterations).
  ' Caller guarantees b.n > 0. q receives |a| / |b|, r receives |a| Mod |b|.
  Dim rr(17) As UInt
  Dim qq(16) As UInt
  For t = 0 To 511
    Dim bit As Integer = 511 - t
    ' rr = rr * 2
    Dim prev As UInt = 0
    For i = 0 To 16
      Dim cur As UInt = rr(i)
      rr(i) = (cur Shl 1) Or (prev Shr 31)
      prev = cur
    End For
    ' bring down the next bit of a into rr's LSB
    ' (shift amounts cast to UInt: unsigned Shl/Shr require a same-type operand)
    Dim shAmt As UInt = UInt(bit And 31)
    If bit < a.n * 32 Then
      Dim bitVal As UInt = (BnLimb(a, bit Shr 5) Shr shAmt) And UInt(1)
      rr(0) = rr(0) Or bitVal
    End If
    ' rr >= b ?  (scan from the top limb down)
    Dim ge As Boolean = True
    Dim decided As Boolean = False
    For t2 = 0 To 16
      If Not decided Then
        Dim i2 As Integer = 16 - t2
        Dim av As UInt = rr(i2)
        Dim bv As UInt = BnLimb(b, i2)
        If av > bv Then
          ge = True
          decided = True
        Else
          If av < bv Then
            ge = False
            decided = True
          End If
        End If
      End If
    End For
    If ge Then
      Dim borrow As UInt = 0
      For i = 0 To 16
        Dim xv As ULong = ULong(rr(i))
        Dim yv As ULong = ULong(BnLimb(b, i)) + ULong(borrow)
        If xv < yv Then
          borrow = 1
          rr(i) = UInt(ULong(4294967296) + xv - yv)
        Else
          borrow = 0
          rr(i) = UInt(xv - yv)
        End If
      End For
      qq(bit Shr 5) = qq(bit Shr 5) Or (UInt(1) Shl shAmt)
    End If
  End For
  For i = 0 To 15
    q.limbs(i) = qq(i)
    r.limbs(i) = rr(i)   ' final remainder < b < 2^512, so rr(16) = 0
  End For
  q.n = 16
  r.n = 16
  BnTrimRef(q)
  BnTrimRef(r)
End Sub

Public Function BnDiv(a As BigNum, b As BigNum) As BigNum
  ' Truncating division (toward zero). Zero divisor returns 0 (documented).
  Dim z As BigNum
  If b.n = 0 Then
    Return z
  End If
  Dim q As BigNum, r As BigNum
  BnDivMod(a, b, ByRef q, ByRef r)
  BnTrimRef(q)
  If q.n > 0 Then
    If a.neg <> b.neg Then
      q.neg = True
    End If
  End If
  Return q
End Function

Public Function BnMod(a As BigNum, b As BigNum) As BigNum
  ' Remainder; its sign follows the dividend (VB Mod semantics).
  ' Zero divisor returns 0 (documented).
  Dim z As BigNum
  If b.n = 0 Then
    Return z
  End If
  Dim q As BigNum, r As BigNum
  BnDivMod(a, b, ByRef q, ByRef r)
  BnTrimRef(r)
  If r.n > 0 Then
    If a.neg Then
      r.neg = True
    End If
  End If
  Return r
End Function

Public Function BnCmp(a As BigNum, b As BigNum) As Integer
  ' Full compare: -1 if a < b, 0 if a = b, 1 if a > b.
  If a.n = 0 And b.n = 0 Then
    Return 0
  End If
  If a.neg <> b.neg Then
    If a.neg Then
      Return -1
    End If
    Return 1
  End If
  Dim c As Integer = BnMagCmp(a, b)
  If a.neg Then
    c = -c
  End If
  Return c
End Function

Public Function BnFromString(s As Pointer) As BigNum
  ' Parse a decimal string (optional leading '+'/'-', then digits). Parsing
  ' stops at the first non-digit; a string with no digits yields zero.
  ' `s` must be a valid NUL-terminated string.
  Dim z As BigNum
  Dim neg As Boolean = False
  Dim i As Integer = 0
  If Not IsNull(s) Then
    Dim c0 As Integer = s(0) And 255
    If c0 = 45 Then
      neg = True
      i = 1
    End If
    If c0 = 43 Then
      i = 1
    End If
  End If
  Dim r As BigNum
  Dim ten As BigNum = BnFromLong(10)
  Dim done As Boolean = False
  While Not done Do
    Dim c As Integer = 0
    If Not IsNull(s) Then
      c = s(i) And 255
    End If
    If c < 48 Or c > 57 Then
      done = True
    Else
      r = BnAdd(BnMul(r, ten), BnFromLong(c - 48))
      i = i + 1
    End If
  End While
  If r.n = 0 Then
    Return z
  End If
  If neg Then
    r.neg = True
  End If
  BnTrimRef(r)
  Return r
End Function

Public Function BnToString(a As BigNum, buf As Pointer, cap As Integer) As Integer
  ' Write the decimal form (plus NUL) into buf; returns the length written,
  ' or -1 (writing nothing) when buf is null or cap < len + 1. Max output is
  ' 157 bytes ("-" + 155 digits + NUL for the full 512-bit range).
  Dim digits(160) As Byte
  Dim cnt As Integer = 0
  If a.n = 0 Then
    If cap < 2 Then
      Return -1
    End If
    buf(0) = 48
    buf(1) = 0
    Return 1
  End If
  Dim ten As BigNum = BnFromLong(10)
  Dim v As BigNum = a
  While v.n > 0 Do
    Dim q As BigNum, r As BigNum
    BnDivMod(v, ten, ByRef q, ByRef r)
    digits(cnt) = Byte(UInt(48) + r.limbs(0))
    cnt = cnt + 1
    v = q
  End While
  Dim total As Integer = cnt
  If a.neg Then
    total = total + 1
  End If
  If cap < total + 1 Then
    Return -1
  End If
  Dim idx As Integer = 0
  If a.neg Then
    buf(0) = 45
    idx = 1
  End If
  For k = 0 To cnt - 1
    buf(idx + k) = digits(cnt - 1 - k)
  End For
  buf(total) = 0
  Return total
End Function

Public Operator +(a As BigNum, b As BigNum) As BigNum
  Return BnAdd(a, b)
End Operator

Public Operator -(a As BigNum, b As BigNum) As BigNum
  Return BnSub(a, b)
End Operator

Public Operator -(v As BigNum) As BigNum
  Dim r As BigNum = v
  If r.n > 0 Then
    r.neg = Not r.neg
  End If
  Return r
End Operator

Public Operator *(a As BigNum, b As BigNum) As BigNum
  Return BnMul(a, b)
End Operator

Public Operator /(a As BigNum, b As BigNum) As BigNum
  Return BnDiv(a, b)
End Operator

Public Operator Mod(a As BigNum, b As BigNum) As BigNum
  Return BnMod(a, b)
End Operator

Public Operator =(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) = 0
End Operator

Public Operator <>(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) <> 0
End Operator

Public Operator <(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) < 0
End Operator

Public Operator >(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) > 0
End Operator

Public Operator <=(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) <= 0
End Operator

Public Operator >=(a As BigNum, b As BigNum) As Boolean
  Return BnCmp(a, b) >= 0
End Operator