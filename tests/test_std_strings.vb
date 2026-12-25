' Standard Library String, StrView, and StrBuilder test suite.

Include "harness.vb"
Include "../std/strings.vb"

Test "StrLen, StrCmp, StrEq, and null safety"
  Dim np As Pointer = 0
  Assert StrLen(np) = 0
  Assert StrLen("") = 0
  Assert StrLen("hello") = 5

  Assert StrCmp(np, np) = 0
  Assert StrCmp(np, "") = 0
  Assert StrCmp("", np) = 0
  Assert StrCmp(np, "a") < 0
  Assert StrCmp("a", np) > 0
  Assert StrCmp("abc", "abc") = 0
  Assert StrCmp("abc", "abd") < 0
  Assert StrCmp("abd", "abc") > 0
  Assert StrCmp("ab", "abc") < 0
  Assert StrCmp("abc", "ab") > 0

  ' High-bit unsigned byte comparison (200 > 65)
  Dim hi(2) As UByte
  hi(0) = 200
  hi(1) = 0
  Assert StrCmp(hi, "A") > 0

  Assert StrEq("VerBose", "VerBose")
  Assert Not StrEq("VerBose", "verbose")
  Assert StrEq(np, "")
End Test

Test "StrStartsWith, StrEndsWith, StrIndexOf, StrFind"
  Dim np As Pointer = 0
  Assert StrStartsWith("hello world", "hello")
  Assert StrStartsWith("hello", "")
  Assert StrStartsWith("hello", np)
  Assert Not StrStartsWith("hi", "hello")
  Assert Not StrStartsWith(np, "a")
  Assert StrStartsWith(np, "")

  Assert StrEndsWith("hello.vb", ".vb")
  Assert StrEndsWith("hello.vb", "")
  Assert StrEndsWith("hello.vb", np)
  Assert Not StrEndsWith("vb", ".vb")
  Assert Not StrEndsWith(np, "a")
  Assert StrEndsWith(np, "")

  Assert StrIndexOf(np, 65) = -1
  Assert StrIndexOf("", 65) = -1
  Assert StrIndexOf("banana", 98) = 0
  Assert StrIndexOf("banana", 97) = 1
  Assert StrIndexOf("banana", 122) = -1

  Assert StrFind("hello world", "world") = 6
  Assert StrFind("hello world", "hello") = 0
  Assert StrFind("aaaaa", "aab") = -1
  Assert StrFind("abc", "") = 0
  Assert StrFind("abc", np) = 0
  Assert StrFind(np, "a") = -1
  Assert StrFind("ab", "abcd") = -1
End Test

Test "StrCopy, StrSubstr, StrConcat, StrTrim, StrToUpper, StrToLower"
  Dim a As Arena = ArenaCreate(4096)
  Dim np As Pointer = 0

  Dim c1 As Pointer = StrCopy(ByRef a, "VerBose")
  Assert StrEq(c1, "VerBose")
  Dim cEmpty As Pointer = StrCopy(ByRef a, np)
  Assert StrEq(cEmpty, "")

  Assert StrEq(StrSubstr(ByRef a, "abcdef", 2, 3), "cde")
  Assert StrEq(StrSubstr(ByRef a, "abcdef", 4, 10), "ef")
  Assert StrEq(StrSubstr(ByRef a, "abcdef", -2, 2), "ab")
  Assert StrEq(StrSubstr(ByRef a, "abcdef", 10, 2), "")
  Assert StrEq(StrSubstr(ByRef a, "abcdef", 1, 0), "")
  Assert StrEq(StrSubstr(ByRef a, np, 0, 5), "")

  Assert StrEq(StrConcat(ByRef a, "std-", "strings"), "std-strings")
  Assert StrEq(StrConcat(ByRef a, np, "ok"), "ok")
  Assert StrEq(StrConcat(ByRef a, "ok", np), "ok")
  Assert StrEq(StrConcat(ByRef a, "", ""), "")

  Assert StrEq(StrTrim(ByRef a, "  \t\n hello world \r\n "), "hello world")
  Assert StrEq(StrTrim(ByRef a, "   \t\n "), "")
  Assert StrEq(StrTrim(ByRef a, "clean"), "clean")
  Assert StrEq(StrTrim(ByRef a, np), "")

  Assert StrEq(StrToUpper(ByRef a, "Abc-123!xyz"), "ABC-123!XYZ")
  Assert StrEq(StrToLower(ByRef a, "Abc-123!XYZ"), "abc-123!xyz")
  Assert StrEq(StrToUpper(ByRef a, np), "")
  Assert StrEq(StrToLower(ByRef a, np), "")

  ArenaDestroy(ByRef a)
End Test

Test "StrToInt and IntToStr edge cases"
  Dim a As Arena = ArenaCreate(2048)
  Dim np As Pointer = 0

  Assert StrToInt(np) = 0
  Assert StrToInt("") = 0
  Assert StrToInt("0") = 0
  Assert StrToInt("42") = 42
  Assert StrToInt("  \t -123abc") = -123
  Assert StrToInt("+789") = 789
  Assert StrToInt("-2147483648") = -2147483648
  Assert StrToInt("2147483647") = 2147483647

  Assert StrEq(IntToStr(ByRef a, 0), "0")
  Assert StrEq(IntToStr(ByRef a, 42), "42")
  Assert StrEq(IntToStr(ByRef a, -98765), "-98765")
  Assert StrEq(IntToStr(ByRef a, 2147483647), "2147483647")
  Assert StrEq(IntToStr(ByRef a, -2147483648), "-2147483648")

  ArenaDestroy(ByRef a)
End Test

Test "StrViewFrom and StrViewEq"
  Dim np As Pointer = 0
  Dim v1 As StrView = StrViewFrom("alpha")
  Dim v2 As StrView = StrViewFrom("alpha")
  Dim v3 As StrView = StrViewFrom("beta")
  Dim vSlice As StrView = StrView("alpha-extra", 5)
  Dim vEmpty As StrView = StrViewFrom("")
  Dim vNull As StrView = StrViewFrom(np)

  Assert v1.length = 5
  Assert StrViewEq(v1, v2)
  Assert StrViewEq(v1, vSlice)
  Assert Not StrViewEq(v1, v3)
  Assert StrViewEq(vEmpty, vNull)
  Assert vNull.length = 0
End Test

Test "StrBuilder append, int formatting, capacity overflow and arena OOM fail loudly"
  Dim a As Arena = ArenaCreate(1024)
  Dim sb As StrBuilder = SbNew(ByRef a, 32)
  SbAppend(ByRef sb, "val=")
  SbAppendInt(ByRef sb, -42)
  SbAppendChar(ByRef sb, 44)
  SbAppend(ByRef sb, "ok=")
  SbAppendInt(ByRef sb, 0)
  Dim out As Pointer = SbFinish(ByRef sb)
  Assert StrEq(out, "val=-42,ok=0")
  Assert sb.length = 12

  ' cap=0 clamped to 1; appending a null string is a safe no-op
  Dim sbTiny As StrBuilder = SbNew(ByRef a, 0)
  Assert sbTiny.cap = 1
  Dim np As Pointer = 0
  SbAppend(ByRef sbTiny, np)
  Assert sbTiny.length = 0

  ArenaDestroy(ByRef a)

  ' Capacity overflow must fail loudly (subprocess)
  Dim p(256) As Byte
  snprintf(p, 256, "%s/vb_sb_oom_%d.vb", GetTempDir(), getpid())
  Dim srcOver As String = "Include \"std/strings.vb\"\n" &
    "Public Function main() As Integer\n" &
    "  Dim a As Arena = ArenaCreate(1024)\n" &
    "  Dim sb As StrBuilder = SbNew(ByRef a, 6)\n" &
    "  SbAppend(ByRef sb, \"123456789\")\n" &
    "  Return 0\n" &
    "End Function\n"
  Assert WriteTextFile(p, srcOver)
  Dim rcOver As Integer = RunVb(p, "")
  Assert rcOver <> 0, "SbAppend past builder capacity must abort"
  Assert OutHas("SbAppend: builder capacity exceeded"), "Error must name the overflow"
  unlink(p)

  ' Arena exhaustion must fail loudly (subprocess)
  Dim srcArena As String = "Include \"std/strings.vb\"\n" &
    "Public Function main() As Integer\n" &
    "  Dim a As Arena = ArenaCreate(64)\n" &
    "  Dim sb As StrBuilder = SbNew(ByRef a, 16384)\n" &
    "  Return 0\n" &
    "End Function\n"
  Assert WriteTextFile(p, srcArena)
  Dim rcArena As Integer = RunVb(p, "")
  Assert rcArena <> 0, "ArenaAllocBytes past capacity must abort"
  Assert OutHas("verbose error: arena OOM"), "Error must report arena OOM"
  Assert OutHas("alloc 16384 bytes, 0 of 64 used"), "Error must show alloc size and used/cap"
  unlink(p)
End Test

Test "Arena-backed formatting, Long/Hex/Double/Bool conversions, Join, Repeat, and StrFmt*"
  Dim a As Arena = ArenaCreate(4096)
  Defer ArenaDestroy(ByRef a)

  Assert StrEq(BoolToStr(True), "True")
  Assert StrEq(BoolToStr(False), "False")
  Assert StrEq(LongToStr(ByRef a, 9223372036854775807), "9223372036854775807")
  Assert StrEq(LongToStr(ByRef a, -9223372036854775808), "-9223372036854775808")
  Assert StrEq(HexToStr(ByRef a, 0), "0x0")
  Assert StrEq(HexToStr(ByRef a, 3735928559), "0xdeadbeef")
  Assert StrEq(DoubleToStr(ByRef a, 3.14159, 2), "3.14")
  Assert StrEq(DoubleToStr(ByRef a, -0.05, 2), "-0.05")
  Assert StrEq(DoubleToStr(ByRef a, 42.0, 0), "42")
  Assert StrEq(DoubleToStr(ByRef a, 9.999, 2), "10.00")' carry into int part
  Assert StrEq(DoubleToStr(ByRef a, 1234567890123456.10, 2), "1234567890123456.00")
  Assert StrEq(DoubleToStr(ByRef a, 12345678901234567.10, 2), "12345678901234568.00")' literal rounds at 2^53
  Assert StrEq(DoubleToStr(ByRef a, 123456789012345678.90, 2), "123456789012345680.00")' 18+2: old code overflowed Long
  Assert StrEq(DoubleToStr(ByRef a, -123456789012345678.90, 2), "-123456789012345680.00")
  Assert StrEq(DoubleToStr(ByRef a, 1234567890123456789.10, 2), "1234567890123456768.00")' 19+2
  Assert StrEq(DoubleToStr(ByRef a, 100000000000000000000.0, 2), "100000000000000000000.00")' beyond Long: digit extraction

  Assert StrEq(StrConcat3(ByRef a, "a", "-", "b"), "a-b")
  Assert StrEq(StrConcat4(ByRef a, "v", "0.", "11.", "0"), "v0.11.0")
  Assert StrEq(StrRepeat(ByRef a, "ab", 3), "ababab")
  Assert StrEq(StrRepeat(ByRef a, "ab", 0), "")

  Dim parts(3) As Pointer = ("alpha", "beta", "gamma")
  Assert StrEq(StrJoin(ByRef a, parts, 3, ", "), "alpha, beta, gamma")
  Assert StrEq(StrJoin(ByRef a, parts, 0, ", "), "")

  Assert StrEq(StrFmt1(ByRef a, "Hello, {}!", "VerBose"), "Hello, VerBose!")
  Assert StrEq(StrFmt2(ByRef a, "{} + {} = {{sum}}", IntToStr(ByRef a, 2), IntToStr(ByRef a, 3)), "2 + 3 = {sum}")
  Assert StrEq(StrFmt3(ByRef a, "[{}] {}: {}", "INFO", "count", LongToStr(ByRef a, 123456789012)), "[INFO] count: 123456789012")

  Dim sb As StrBuilder = SbNew(ByRef a, 128)
  SbAppend(ByRef sb, "flag=")
  SbAppendBool(ByRef sb, True)
  SbAppend(ByRef sb, " hex=")
  SbAppendHex(ByRef sb, 255)
  SbAppend(ByRef sb, " pi=")
  SbAppendDouble(ByRef sb, 3.14, 2)
  Assert StrEq(SbFinish(ByRef sb), "flag=True hex=ff pi=3.14")

  SbReset(ByRef sb)
  SbAppendSlice(ByRef sb, "abcdef", 3)
  SbAppendLine(ByRef sb, "!")
  Assert StrEq(SbFinish(ByRef sb), "abc!\n")
End Test

Private Function StrToDoubleNear(a, b As Double) As Boolean
  Dim d As Double = a - b
  If d < 0.0 Then
    d = -d
  End If
  Return d < 0.000000001
End Function

Test "StrToDouble parses signs, fractions, exponents, and junk leniently"
  Dim np As Pointer = 0
  Assert StrToDoubleNear(StrToDouble("0"), 0.0), "zero"
  Assert StrToDoubleNear(StrToDouble("42"), 42.0), "integer"
  Assert StrToDoubleNear(StrToDouble("  -2.5"), -2.5), "leading space + negative fraction"
  Assert StrToDoubleNear(StrToDouble("+3.75"), 3.75), "explicit plus"
  Assert StrToDoubleNear(StrToDouble("0.5"), 0.5), "half"
  Assert StrToDoubleNear(StrToDouble("1.01"), 1.01), "repetition-penalty style"
  Assert StrToDoubleNear(StrToDouble("1e3"), 1000.0), "positive exponent"
  Assert StrToDoubleNear(StrToDouble("1.5e-3"), 0.0015), "negative exponent"
  Assert StrToDoubleNear(StrToDouble(".5"), 0.5), "no integer part"
  Assert StrToDoubleNear(StrToDouble("007"), 7.0), "leading zeros accepted"
  Assert StrToDoubleNear(StrToDouble("12abc"), 12.0), "lenient trailing junk"
  Assert StrToDoubleNear(StrToDouble(""), 0.0), "empty string"
  Assert StrToDoubleNear(StrToDouble("abc"), 0.0), "no digits"
  Assert StrToDoubleNear(StrToDouble(np), 0.0), "null pointer"
End Test

Test "Growable StrBuilder (SbGrowNew) auto-grows past capacity"
  Dim sb As StrBuilder = SbGrowNew(4)
  SbAppend(ByRef sb, "abc")
  Assert sb.length = 3
  SbAppend(ByRef sb, "defghijklmnop")
  Assert sb.length = 16
  Assert sb.cap > 4
  Assert StrEq(SbFinish(ByRef sb), "abcdefghijklmnop")
  SbAppendChar(ByRef sb, 33)
  Assert StrEq(SbFinish(ByRef sb), "abcdefghijklmnop!")
  For i = 0 To 199 Do
    SbAppendChar(ByRef sb, 97)
  End For
  Assert sb.length = 217
  Dim tailOk As Boolean = True
  Dim lastAsByte As Integer = ByteAt(sb.buf, 216)
  If lastAsByte <> 97 Then
    tailOk = False
  End If
  Assert tailOk
  ArenaDestroy(ByRef sb.arena)
End Test

Test "Unsigned SbAppend* variants (UByte/UShort/UInt/ULong)"
  Dim sb As StrBuilder = SbGrowNew(8)
  SbAppendUByte(ByRef sb, 255)
  SbAppendChar(ByRef sb, 44)
  SbAppendUShort(ByRef sb, 65535)
  SbAppendChar(ByRef sb, 44)
  SbAppendUInt(ByRef sb, 4294967295)
  SbAppendChar(ByRef sb, 44)
  ' ULLONG_MAX cannot be written as a literal (lexer wraps above
  ' Long.MaxValue); ULong(-1) is the identical bit pattern.
  SbAppendULong(ByRef sb, ULong(-1))
  Assert StrEq(SbFinish(ByRef sb), "255,65535,4294967295,18446744073709551615")
  ArenaDestroy(ByRef sb.arena)
End Test
