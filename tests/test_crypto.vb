' std/crypto.vb — SHA-1 / HMAC-SHA1 / Base32 / TOTP test suite.
' Vectors: FIPS 180-1, RFC 2104 (HMAC-SHA1), RFC 4648 (Base32),
' RFC 6238/4226 (TOTP, SHA-1). Run: verbose test tests/test_crypto.vb

Include "../std/crypto.vb"
Include "../std/strings.vb"

Private Function TestHex(ByRef a As Arena, p As Pointer, n As Integer) As String
  Dim digits As String = "0123456789abcdef"
  Dim out As String = ""
  For i = 0 To n - 1 Do
    Dim b As Integer = Integer(p(i)) And 255
    out = StrConcat(ByRef a, out, StrSubstr(ByRef a, digits, (b Shr 4) And 15, 1))
    out = StrConcat(ByRef a, out, StrSubstr(ByRef a, digits, b And 15, 1))
  End For
  Return out
End Function

Test "sha1 fips-180-1 vectors"
  Dim a As Arena = ArenaCreate(65536)
  Dim out(20) As Byte
  Dim op As Pointer = AddressOf(out(0))
  CryptoSha1(ByRef a, "abc", 3, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "a9993e364706816aba3e25717850c26c9cd0d89d"), "sha1(abc)"
  CryptoSha1(ByRef a, "", 0, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "da39a3ee5e6b4b0d3255bfef95601890afd80709"), "sha1 empty"
  CryptoSha1(ByRef a, "abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq", 56, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "84983e441c3bd26ebaae4aa1f95129e5e54670f1"), "sha1 56-byte"
End Test

Test "hmac-sha1 vectors"
  Dim a As Arena = ArenaCreate(65536)
  Dim out(20) As Byte
  Dim op As Pointer = AddressOf(out(0))
  CryptoHmacSha1(ByRef a, "Key", 3, "Hi There", 8, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "70250bf456f76a9eeff3f17664f5db166a055007"), "hmac Key/Hi There"
  CryptoHmacSha1(ByRef a, "Jefe", 4, "what do ya want for lunch?", 26, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "f7969a6f7054fc3662f9ce4e3f1040349b25eea9"), "hmac Jefe"
  ' 19-byte key, 50x 0xcd message
  Dim k19(19) As Byte
  For i = 0 To 18 Do
    k19(i) = Byte(i + 1)
  End For
  Dim m50(50) As Byte
  For i = 0 To 49 Do
    m50(i) = Byte(0xcd)
  End For
  CryptoHmacSha1(ByRef a, AddressOf(k19(0)), 19, AddressOf(m50(0)), 50, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "31345f31a315597a7f479037340de3ca63ed6e82"), "hmac 19-byte key"
  ' key longer than one block (hashed down first)
  Dim k130(130) As Byte
  For i = 0 To 129 Do
    k130(i) = Byte(i)
  End For
  CryptoHmacSha1(ByRef a, AddressOf(k130(0)), 130, "test", 4, op)
  Assert StrEq(TestHex(ByRef a, op, 20), "cc06b73b2c75cf27f45182060f559f46196594d0"), "hmac 130-byte key"
End Test

Test "base32 rfc-4648 round trip"
  Dim a As Arena = ArenaCreate(65536)
  Dim enc(64) As Byte
  Dim ep As Pointer = AddressOf(enc(0))
  Dim n As Integer = CryptoBase32Encode(ByRef a, "12345678901234567890", 20, ep, 64)
  Assert n = 32, "encode length"
  Assert StrEq(ep, "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"), "encode value"
  Dim dec(32) As Byte
  Dim dp As Pointer = AddressOf(dec(0))
  Dim m As Integer = CryptoBase32Decode(ByRef a, "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", dp, 32)
  Assert m = 20, "decode length"
  Assert Integer(dec(0)) = 49, "decode first byte '1'"
  Assert Integer(dec(19)) = 48, "decode last byte '0'"
  ' lowercase + padding tolerance
  m = CryptoBase32Decode(ByRef a, "gezdgnbvgy3tqojqgezdgnbvgy3tqojq==", dp, 32)
  Assert m = 20, "decode lowercase+pad"
  Assert Integer(dp(0)) = 49, "decode lowercase first byte"
  ' invalid character rejected
  Assert CryptoBase32Decode(ByRef a, "!!!!", dp, 32) = -1, "reject invalid char"
End Test

Test "totp rfc-6238 sha-1 vectors"
  Dim a As Arena = ArenaCreate(65536)
  Dim out(16) As Byte
  Dim op As Pointer = AddressOf(out(0))
  Dim seed As String = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"
  Assert CryptoTotp(ByRef a, seed, 59, 6, op, 16), "totp ok t=59"
  Assert StrEq(op, "287082"), "totp t=59"
  Assert CryptoTotp(ByRef a, seed, 1111111109, 6, op, 16), "totp ok t=1111111109"
  Assert StrEq(op, "081804"), "totp t=1111111109"
  Assert CryptoTotp(ByRef a, seed, 1234567890, 6, op, 16), "totp ok t=1234567890"
  Assert StrEq(op, "005924"), "totp t=1234567890"
  Assert CryptoTotp(ByRef a, seed, 2000000000, 6, op, 16), "totp ok t=2000000000"
  Assert StrEq(op, "279037"), "totp t=2000000000"
  Assert CryptoTotp(ByRef a, seed, 4294967295, 8, op, 16), "totp ok 8-digit"
  Assert StrEq(op, "59791428"), "totp 8-digit t=4294967295"
  ' invalid inputs
  Assert (Not CryptoTotp(ByRef a, "!!!bad!!!", 59, 6, op, 16)), "reject bad secret"
  Assert (Not CryptoTotp(ByRef a, seed, 59, 0, op, 16)), "reject zero digits"
End Test

Test "totp verify windows"
  Dim a As Arena = ArenaCreate(65536)
  Dim seed As String = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"
  Assert CryptoTotpVerify(ByRef a, seed, "287082", 59, 6, 30, 1), "verify exact window"
  Assert CryptoTotpVerify(ByRef a, seed, "287082", 89, 6, 30, 1), "verify +1 drift"
  Assert CryptoTotpVerify(ByRef a, seed, "287082", 29, 6, 30, 1), "verify -1 drift (negative counter skipped)"
  Assert (Not CryptoTotpVerify(ByRef a, seed, "287082", 209, 6, 30, 1)), "reject far past"
  Assert (Not CryptoTotpVerify(ByRef a, seed, "000000", 59, 6, 30, 1)), "reject wrong code"
  Assert (Not CryptoTotpVerify(ByRef a, seed, "28708", 59, 6, 30, 1)), "reject short code"
  Assert (Not CryptoTotpVerify(ByRef a, seed, "287082x", 59, 6, 30, 1)), "reject non-digit"
  Assert (Not CryptoTotpVerify(ByRef a, "!!!bad!!!", "287082", 59, 6, 30, 1)), "reject bad secret"
End Test