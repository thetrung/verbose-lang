' std/crypto.vb — SHA-1, HMAC-SHA1, Base32, TOTP.
'
' Zero-dependency pure VerBose implementations (no libc, no includes):
'   CryptoSha1            — SHA-1 message digest (FIPS 180-1)
'   CryptoHmacSha1        — HMAC-SHA1 (RFC 2104)
'   CryptoBase32Encode    — Base32 encode (RFC 4648, uppercase, no padding)
'   CryptoBase32Decode    — Base32 decode (case-insensitive, '=' padding ok)
'   CryptoTotp            — TOTP code (RFC 6238 / RFC 4226, SHA-1, 30s period)
'   CryptoTotpVerify      — verify a code with ±window periods of drift
'
' Bytes are signed in VerBose: every byte read is masked (And 255) and every
' byte written is truncated (Byte(x)), so callers pass and receive plain byte
' buffers. All scratch space comes from the caller's arena; nothing is
' heap-allocated or freed. Length/offset values that describe buffers are
' Integer (32-bit) — these primitives target short inputs (keys, counters,
' codes), not multi-gigabyte streams.

Private Function CryptoByteAt(p As Pointer, i As Integer) As UInt
  Return UInt(p(i)) And UInt(255)
End Function

Private Sub CryptoPutByte(p As Pointer, i As Integer, v As UInt)
  p(i) = Byte(v And UInt(255))
End Sub

Private Function CryptoRotl32(x As UInt, n As UInt) As UInt
  Return (x Shl n) Or (x Shr ((UInt(32)) - n))
End Function

Private Function CryptoStrLen(s As Pointer) As Integer
  Dim n As Integer = 0
  While s(n) <> 0 Do
    n = n + 1
  End While
  Return n
End Function

' SHA-1: dataLen bytes at data -> 20 bytes at out (FIPS 180-1).
Public Sub CryptoSha1(ByRef a As Arena, data As Pointer, dataLen As Integer, out As Pointer)
  Dim h(5) As UInt
  h(0) = UInt(0x67452301)
  h(1) = UInt(0xEFCDAB89)
  h(2) = UInt(0x98BADCFE)
  h(3) = UInt(0x10325476)
  h(4) = UInt(0xC3D2E1F0)

  ' Pad: message || 0x80 || zero bytes || 64-bit big-endian bit length.
  ' Total length must be a multiple of 64 with the length field in the last 8.
  Dim paddedLen As Long = Long((dataLen + 8) / 64 + 1) * 64
  Dim buf As Pointer = ArenaAllocBytes(ByRef a, paddedLen)
  For i = 0 To dataLen - 1 Do
    buf(i) = data(i)
  End For
  CryptoPutByte(buf, dataLen, UInt(128))
  For i = dataLen + 1 To Integer(paddedLen) - 1 Do
    CryptoPutByte(buf, i, UInt(0))
  End For
  Dim v As Long = Long(dataLen) * 8
  Dim idx As Integer = Integer(paddedLen) - 8
  Dim j As Integer = 7
  While j >= 0 Do
    CryptoPutByte(buf, idx + j, UInt(v Mod 256))
    v = v / 256
    j = j - 1
  End While

  ' Process 64-byte chunks.
  Dim w(80) As UInt
  Dim off As Long = 0
  While off < paddedLen Do
    For i = 0 To 15 Do
      w(i) = (CryptoByteAt(buf, Integer(off) + 4 * i) Shl 24) Or (CryptoByteAt(buf, Integer(off) + 4 * i + 1) Shl 16) Or (CryptoByteAt(buf, Integer(off) + 4 * i + 2) Shl 8) Or CryptoByteAt(buf, Integer(off) + 4 * i + 3)
    End For
    For i = 16 To 79 Do
      w(i) = CryptoRotl32(w(i - 3) Xor w(i - 8) Xor w(i - 14) Xor w(i - 16), UInt(1))
    End For
    Dim aa As UInt = h(0)
    Dim bb As UInt = h(1)
    Dim cc As UInt = h(2)
    Dim dd As UInt = h(3)
    Dim ee As UInt = h(4)
    For r = 0 To 79 Do
      Dim f As UInt
      Dim k As UInt
      If r < 20 Then
        f = (bb And cc) Or ((Not bb) And dd)
        k = UInt(0x5A827999)
      Else
        If r < 40 Then
          f = bb Xor cc Xor dd
          k = UInt(0x6ED9EBA1)
        Else
          If r < 60 Then
            f = (bb And cc) Or (bb And dd) Or (cc And dd)
            k = UInt(0x8F1BBCDC)
          Else
            f = bb Xor cc Xor dd
            k = UInt(0xCA62C1D6)
          End If
        End If
      End If
      Dim tmp As UInt = CryptoRotl32(aa, UInt(5)) + f + ee + k + w(r)
      ee = dd
      dd = cc
      cc = CryptoRotl32(bb, UInt(30))
      bb = aa
      aa = tmp
    End For
    h(0) = h(0) + aa
    h(1) = h(1) + bb
    h(2) = h(2) + cc
    h(3) = h(3) + dd
    h(4) = h(4) + ee
    off = off + 64
  End While

  ' Big-endian digest.
  For i = 0 To 4 Do
    CryptoPutByte(out, 4 * i, h(i) Shr UInt(24))
    CryptoPutByte(out, 4 * i + 1, h(i) Shr UInt(16))
    CryptoPutByte(out, 4 * i + 2, h(i) Shr UInt(8))
    CryptoPutByte(out, 4 * i + 3, h(i))
  End For
End Sub

' HMAC-SHA1 (RFC 2104): key/keyLen, msg/msgLen -> 20 bytes at out.
' Keys longer than one block (64 bytes) are hashed down first.
Public Sub CryptoHmacSha1(ByRef a As Arena, key As Pointer, keyLen As Integer, msg As Pointer, msgLen As Integer, out As Pointer)
  Dim kptr As Pointer = key
  Dim klen As Integer = keyLen
  If keyLen > 64 Then
    Dim tmp As Pointer = ArenaAllocBytes(ByRef a, 20)
    CryptoSha1(ByRef a, key, keyLen, tmp)
    kptr = tmp
    klen = 20
  End If
  ' Zero-pad the key to the block size.
  Dim kp As Pointer = ArenaAllocBytes(ByRef a, 64)
  For i = 0 To klen - 1 Do
    kp(i) = kptr(i)
  End For
  For i = klen To 63 Do
    CryptoPutByte(kp, i, UInt(0))
  End For
  ' Inner: H(ipad || msg).
  Dim innerLen As Integer = 64 + msgLen
  Dim buf As Pointer = ArenaAllocBytes(ByRef a, innerLen)
  For i = 0 To 63 Do
    CryptoPutByte(buf, i, (CryptoByteAt(kp, i) Xor UInt(0x36)))
  End For
  For i = 0 To msgLen - 1 Do
    buf(64 + i) = msg(i)
  End For
  Dim inner As Pointer = ArenaAllocBytes(ByRef a, 20)
  CryptoSha1(ByRef a, buf, innerLen, inner)
  ' Outer: H(opad || inner).
  Dim buf2 As Pointer = ArenaAllocBytes(ByRef a, 84)
  For i = 0 To 63 Do
    CryptoPutByte(buf2, i, (CryptoByteAt(kp, i) Xor UInt(0x5C)))
  End For
  For i = 0 To 19 Do
    buf2(64 + i) = inner(i)
  End For
  CryptoSha1(ByRef a, buf2, 84, out)
End Sub

' Base32 encode (RFC 4648): dataLen bytes -> uppercase, no padding, into out
' (at most outCap chars). Returns chars written, or -1 if outCap is too small.
Public Function CryptoBase32Encode(ByRef a As Arena, data As Pointer, dataLen As Integer, out As Pointer, outCap As Integer) As Integer
  Dim alphabet As String = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"
  Dim n As Integer = 0
  Dim acc As Integer = 0
  Dim nbits As Integer = 0
  For i = 0 To dataLen - 1 Do
    acc = ((acc Shl 8) Or (Integer(data(i)) And 255)) And 4095
    nbits = nbits + 8
    While nbits >= 5 Do
      nbits = nbits - 5
      If n >= outCap Then
        Return -1
      End If
      out(n) = alphabet(((acc Shr nbits) And 31))
      n = n + 1
    End While
  End For
  If nbits > 0 Then
    If n >= outCap Then
      Return -1
    End If
    out(n) = alphabet(((acc Shl (5 - nbits)) And 31))
    n = n + 1
  End If
  Return n
End Function

' Base32 decode (RFC 4648): s (upper/lower case, trailing '=' ignored) ->
' bytes into out (at most outCap). Returns bytes written, or -1 for invalid
' characters / insufficient capacity.
Public Function CryptoBase32Decode(ByRef a As Arena, s As Pointer, out As Pointer, outCap As Integer) As Integer
  Dim n As Integer = 0
  Dim acc As Integer = 0
  Dim nbits As Integer = 0
  Dim slen As Integer = CryptoStrLen(s)
  Dim i As Integer = 0
  While i < slen Do
    Dim c As Integer = Integer(s(i))
    Dim v As Integer = -1
    If c >= 65 And c <= 90 Then
      v = c - 65
    Else
      If c >= 97 And c <= 122 Then
        v = c - 97
      Else
        If c >= 50 And c <= 55 Then
          v = c - 24
        Else
          If c = 61 Then
            i = slen ' padding: stop here
          Else
            Return -1
          End If
        End If
      End If
    End If
    If v >= 0 Then
      acc = ((acc Shl 5) Or v) And 4095
      nbits = nbits + 5
      While nbits >= 8 Do
        nbits = nbits - 8
        If n >= outCap Then
          Return -1
        End If
        out(n) = Byte(((acc Shr nbits) And 255))
        n = n + 1
      End While
    End If
    i = i + 1
  End While
  Return n
End Function

' Shared TOTP core (RFC 4226): HMAC-SHA1 over the 8-byte big-endian counter,
' dynamic truncation, mod 10^digits, zero-padded into out (digits+1 bytes).
Private Function CryptoTotpCounter(ByRef a As Arena, seed As Pointer, seedLen As Integer, counter As Long, digits As Integer, out As Pointer) As Boolean
  Dim msg(8) As Byte
  Dim v As Long = counter
  Dim i As Integer = 7
  While i >= 0 Do
    msg(i) = Byte(v Mod 256)
    v = v / 256
    i = i - 1
  End While
  Dim mac(20) As Byte
  CryptoHmacSha1(ByRef a, seed, seedLen, AddressOf(msg(0)), 8, AddressOf(mac(0)))
  Dim mp As Pointer = AddressOf(mac(0))
  Dim off As Integer = Integer(mac(19)) And 15
  Dim bin As UInt = ((CryptoByteAt(mp, off) And UInt(127)) Shl 24) Or ((CryptoByteAt(mp, off + 1) And UInt(255)) Shl 16) Or ((CryptoByteAt(mp, off + 2) And UInt(255)) Shl 8) Or CryptoByteAt(mp, off + 3)
  Dim modv As Long = 1
  For i = 1 To digits Do
    modv = modv * 10
  End For
  Dim value As Long = Long(bin) Mod modv
  For i = 0 To digits - 1 Do
    out(digits - 1 - i) = Byte((value Mod 10) + 48)
    value = value / 10
  End For
  out(digits) = 0
  Return True
End Function

' TOTP (RFC 6238, SHA-1, 30s period): derive the code for unixTime from the
' base32 secret. Writes digits + NUL into out (outCap >= digits + 1).
' Returns false for invalid arguments or an undecodable secret.
Public Function CryptoTotp(ByRef a As Arena, secretB32 As Pointer, unixTime As Long, digits As Integer, out As Pointer, outCap As Integer) As Boolean
  If digits < 1 Or digits > 9 Or outCap < digits + 1 Then
    Return False
  End If
  Dim seed As Pointer = ArenaAllocBytes(ByRef a, 64)
  Dim seedLen As Integer = CryptoBase32Decode(ByRef a, secretB32, seed, 64)
  If seedLen <= 0 Then
    Return False
  End If
  Return CryptoTotpCounter(ByRef a, seed, seedLen, unixTime / 30, digits, out)
End Function

' Verify a candidate code allowing ±window periods of clock drift. The code
' must be exactly `digits` ASCII digits. Negative counters are skipped (they
' never occur for real timestamps; keeps behavior identical to RFC packers).
Public Function CryptoTotpVerify(ByRef a As Arena, secretB32 As Pointer, code As Pointer, unixTime As Long, digits As Integer, periodSec As Integer, window As Integer) As Boolean
  Dim clen As Integer = CryptoStrLen(code)
  If clen <> digits Then
    Return False
  End If
  For i = 0 To clen - 1 Do
    Dim c As Integer = Integer(code(i))
    If c < 48 Or c > 57 Then
      Return False
    End If
  End For
  Dim seed As Pointer = ArenaAllocBytes(ByRef a, 64)
  Dim seedLen As Integer = CryptoBase32Decode(ByRef a, secretB32, seed, 64)
  If seedLen <= 0 Then
    Return False
  End If
  Dim base As Long = unixTime / Long(periodSec)
  Dim cand(16) As Byte
  Dim cp As Pointer = AddressOf(cand(0))
  Dim w As Integer = -window
  While w <= window Do
    Dim ctr As Long = base + Long(w)
    If ctr >= 0 Then
      If CryptoTotpCounter(ByRef a, seed, seedLen, ctr, digits, cp) Then
        Dim ok As Boolean = True
        Dim k As Integer = 0
        While k < digits Do
          If cp(k) <> code(k) Then
            ok = False
          End If
          k = k + 1
        End While
        If ok Then
          Return True
        End If
      End If
    End If
    w = w + 1
  End While
  Return False
End Function