Declare Function system(cmd As Pointer) As Integer
Declare Function strcmp(a, b As Pointer) As Integer
Declare Function strncmp(a, b As Pointer, n As Long) As Integer
Declare Function strlen(s As Pointer) As Long
Declare Function getpid() As Integer
Declare Function popen(cmd, mode As Pointer) As Pointer
Declare Function pclose(fp As Pointer) As Integer
Declare Function unlink(path As Pointer) As Integer
Declare Function fflush(fp As Pointer) As Integer
Declare Function snprintf(buf As Pointer, sz As Long, fmt As Pointer, ...) As Integer
Declare Function getenv(name As Pointer) As Pointer
Declare Function strstr(haystack, needle As Pointer) As Pointer
Declare Function fwrite(buf As Pointer, size As Long, count As Long, fp As Pointer) As Long
Public Static cli_hostTarget As Integer = -1
Public Static cli_maxStackOverride As Long = -1
Public Static cli_boundsCheck As Integer = 0
Public Static cli_debugInfo As Integer = 0
Public Static cli_arenaReport As Integer = 0
Public Static cli_arenaStrict As Integer = 0
Public Static cli_incremental As Integer = 0
Public Function CliParseNonNegLong(s As Pointer) As Long
  If IsNull(s) Or (s(0) = 0) Then
    Return -1
  End If
  Dim val As Long = 0
  Dim idx As Integer = 0
  While s(idx) <> 0 Do
    Dim ch As Integer = Integer(s(idx)) And 255
    If (ch < 48) Or (ch > 57) Then
      Return -1
    End If
    val = val * 10 + Long(ch - 48)
    idx = idx + 1
  End While
  Return val
End Function
Public Sub PrintUsage()
  Printf(MSG_CLI_USAGE)
End Sub
Public Function CliResolveTarget(name As Pointer) As Integer
  Match name With
    Case "linux-x86_64", "linux-x64", "x86_64-pc-linux-gnu", "x86_64-linux-gnu" Then Return TgtLinuxX64
    Case "linux-arm64", "linux-aarch64", "aarch64-unknown-linux-gnu", "aarch64-linux-gnu" Then Return TgtLinuxArm64
    Case "macos-arm64", "darwin-arm64", "arm64-apple-darwin", "arm64-apple-macosx", "arm64-apple-macosx11.0.0" Then Return TgtMacosArm64
    Case "windows-x86_64", "windows-x64", "win64", "x86_64-w64-windows-gnu", "x86_64-pc-windows-msvc" Then Return TgtWindowsX64
    Case "arm-m", "cortex-m", "cortex-m4", "thumbv7em-none-eabi", "thumbv7em-unknown-none-eabi" Then Return TgtArmM
    Case _ Then Return -1
  End Match
End Function
Public Function CliTargetTriple(targetId As Integer) As Pointer
  Match targetId With
    Case TgtLinuxArm64 Then Return CLANG_TRIPLE_LINUX_ARM64
    Case TgtMacosArm64 Then Return CLANG_TRIPLE_MACOS_ARM64
    Case TgtWindowsX64 Then Return CLANG_TRIPLE_WINDOWS_X64
    Case TgtArmM Then Return CLANG_TRIPLE_ARM_M
    Case _ Then Return CLANG_TRIPLE_LINUX_X64
  End Match
End Function
Public Function CliDetectHostTarget() As Integer
  If cli_hostTarget >= 0 Then
    Return cli_hostTarget
  End If
  Dim envT As Pointer = getenv("VERBOSE_TARGET")
  If Not IsNull(envT) Then
    Dim et As Integer = CliResolveTarget(envT)
    If et >= 0 Then
      cli_hostTarget = et
      Return cli_hostTarget
    End If
  End If
  Dim envOs As Pointer = getenv("OS")
  If Not IsNull(envOs) Then
    If strcmp(envOs, "Windows_NT") = 0 Then
      cli_hostTarget = TgtWindowsX64
      Return cli_hostTarget
    End If
  End If
  Dim fp As Pointer = popen("uname -sm 2>/dev/null", "r")
  If Not IsNull(fp) Then
    Dim ubuf(128) As Byte
    Dim ulen As Integer = 0
    Dim ch As Integer = Getc(fp)
    While (ch >= 0) And (ulen < 126) Do
      ubuf(ulen) = ch
      ulen = ulen + 1
      ch = Getc(fp)
    End While
    ubuf(ulen) = 0
    pclose(fp)
    If Not IsNull(strstr(ubuf, "Darwin")) Then
      cli_hostTarget = TgtMacosArm64
      Return cli_hostTarget
    End If
    If (Not IsNull(strstr(ubuf, "MINGW"))) Or (Not IsNull(strstr(ubuf, "MSYS"))) Or (Not IsNull(strstr(ubuf, "CYGWIN"))) Then
      cli_hostTarget = TgtWindowsX64
      Return cli_hostTarget
    End If
    If (Not IsNull(strstr(ubuf, "aarch64"))) Or (Not IsNull(strstr(ubuf, "arm64"))) Then
      cli_hostTarget = TgtLinuxArm64
      Return cli_hostTarget
    End If
  End If
  cli_hostTarget = TgtLinuxX64
  Return cli_hostTarget
End Function
Public Function CliTempDir() As Pointer
  If CliDetectHostTarget() = TgtWindowsX64 Then
    Dim t1 As Pointer = getenv("TEMP")
    If (Not IsNull(t1)) And (t1(0) <> 0) Then
      Return t1
    End If
    Dim t2 As Pointer = getenv("TMP")
    If (Not IsNull(t2)) And (t2(0) <> 0) Then
      Return t2
    End If
    Return "."
  End If
  Return "/tmp"
End Function
Public Function CliHasSuffix(s, suf As Pointer) As Boolean
  Dim slen = strlen(s), flen = strlen(suf) As Long
  If slen < flen Then
    Return False
  End If
  Dim start = slen - flen, i = 0, fInt = flen As Integer
  While i < fInt Do
    If s(start + i) <> suf(i) Then
      Return False
    End If
    i = i + 1
  End While
  Return True
End Function
Public Function CliHasSlash(s As Pointer) As Boolean
  Dim slen = strlen(s), i = 0 As Integer
  While i < slen Do
    If (s(i) = 47) Or (s(i) = 92) Then
      Return True
    End If
    i = i + 1
  End While
  Return False
End Function
Public Sub CliAppendChar(buf As Pointer, ByRef pos As Integer, cap, ch As Integer)
  If pos < (cap - 1) Then
    buf(pos) = ch
    pos = pos + 1
    buf(pos) = 0
  End If
End Sub
Public Sub CliAppendStr(buf As Pointer, ByRef pos As Integer, cap As Integer, s As Pointer)
  Dim slen = strlen(s), i = 0 As Integer
  While i < slen Do
    CliAppendChar(buf, ByRef pos, cap, s(i))
    i = i + 1
  End While
End Sub
Public Sub CliAppendQuoted(buf As Pointer, ByRef pos As Integer, cap As Integer, s As Pointer)
  If CliDetectHostTarget() = TgtWindowsX64 Then
    CliAppendChar(buf, ByRef pos, cap, 34)
    Dim wlen = strlen(s), wi = 0 As Integer
    While wi < wlen Do
      Dim wch As Integer = s(wi)
      If wch = 34 Then
        CliAppendStr(buf, ByRef pos, cap, "\\\"")
      Else
        CliAppendChar(buf, ByRef pos, cap, wch)
      End If
      wi = wi + 1
    End While
    CliAppendChar(buf, ByRef pos, cap, 34)
    Return
  End If
  CliAppendChar(buf, ByRef pos, cap, 39)
  Dim slen = strlen(s), i = 0 As Integer
  While i < slen Do
    Dim ch As Integer = s(i)
    If ch = 39 Then
      CliAppendStr(buf, ByRef pos, cap, "'\\''")
    Else
      CliAppendChar(buf, ByRef pos, cap, ch)
    End If
    i = i + 1
  End While
  CliAppendChar(buf, ByRef pos, cap, 39)
End Sub
Public Sub CliStripVbExt(src, dst As Pointer, cap As Integer)
  Dim slen = strlen(src), copyLen = slen As Integer
  If CliHasSuffix(src, ".vb") Then
    copyLen = slen - 3
  End If
  Dim pos = 0, i = 0 As Integer
  While i < copyLen Do
    CliAppendChar(dst, ByRef pos, cap, src(i))
    i = i + 1
  End While
  dst(pos) = 0
End Sub
Public Sub CliPrintFile(path As Pointer)
  Dim fp As Pointer = Fopen(path, "rb")
  If IsNull(fp) Then
    Return
  End If
  Dim ch As Integer = Getc(fp)
  While ch >= 0 Do
    Printf("%c", ch)
    ch = Getc(fp)
  End While
  fclose(fp)
End Sub
' --incremental (v0.21.0): CLI cache. Hash = FNV-1a over the whole
' loaded source pool (entry + every Include/Import, in load order) mixed
' with target/flags/output/extra inputs. Stored as decimal in
' "<llPath>.inc". On hit, parse/TA/codegen/clang are skipped and the
' existing binary is run (or .ll/object returned). Any source, flag,
' target, or extra-input change invalidates the cache. testMode and
' diagnostic modes (--ast/--ir/--ta) never use the cache.
Public Function CliPathExists(path As Pointer) As Boolean
  Dim fp As Pointer = Fopen(path, "rb")
  If IsNull(fp) Then
    Return False
  End If
  fclose(fp)
  Return True
End Function
Public Function CliIncMixInt(ByRef h As Integer, v As Integer) As Integer
  h = (h Xor v) * 16777619
  h = (h Xor (v Shr 16)) * 16777619
  Return h
End Function
Public Function CliIncMixStr(ByRef h As Integer, s As Pointer) As Integer
  If Not IsNull(s) Then
    Dim i As Integer = 0
    While s(i) <> 0 Do
      h = (h Xor (Integer(s(i)) And 255)) * 16777619
      i = i + 1
    End While
  End If
  h = (h Xor 10) * 16777619
  Return h
End Function
Public Function CliIncComputeHash(inPath As Pointer, testMode, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId As Integer, outPath As Pointer, extraInputs() As Pointer, extraInputCount As Integer, clangFlags() As Pointer, clangFlagCount As Integer) As Integer
  ' FNV-1a 32-bit offset basis 0x811C9DC5 = 2166136261 — explicit Integer
  ' cast: the basis exceeds Integer.MaxValue and wraps by design (i32 hash).
  Dim h As Integer = Integer(2166136261)
  Dim i As Integer = 0
  While i < g_srcPoolLen Do
    h = (h Xor (Integer(g_srcPool(i)) And 255)) * 16777619
    i = i + 1
  End While
  CliIncMixInt(ByRef h, targetId)
  CliIncMixInt(ByRef h, emitOnly)
  CliIncMixInt(ByRef h, emitObj)
  CliIncMixInt(ByRef h, noRun)
  CliIncMixInt(ByRef h, testMode)
  CliIncMixInt(ByRef h, skipTa)
  CliIncMixInt(ByRef h, cli_boundsCheck)
  CliIncMixInt(ByRef h, cli_debugInfo)
  CliIncMixInt(ByRef h, cli_arenaStrict)
  CliIncMixInt(ByRef h, cli_arenaReport)
  CliIncMixInt(ByRef h, Integer(cli_maxStackOverride))
  CliIncMixStr(ByRef h, inPath)
  CliIncMixStr(ByRef h, outPath)
  For i = 0 To extraInputCount - 1 Do
    CliIncMixStr(ByRef h, extraInputs(i))
  End For
  For i = 0 To clangFlagCount - 1 Do
    CliIncMixStr(ByRef h, clangFlags(i))
  End For
  ' Mask to positive so decimal write/read round-trips (CliIncReadHash
  ' parses digits only).
  Return h And 2147483647
End Function
Public Function CliIncReadHash(cachePath As Pointer) As Integer
  Dim fp As Pointer = Fopen(cachePath, "rb")
  If IsNull(fp) Then
    Return -1
  End If
  Dim val As Integer = 0
  Dim ch As Integer = Getc(fp)
  While (ch >= 48) And (ch <= 57) Do
    val = val * 10 + (ch - 48)
    ch = Getc(fp)
  End While
  fclose(fp)
  Return val
End Function
Public Sub CliIncWriteHash(cachePath As Pointer, h As Integer)
  Dim buf(32) As Byte
  snprintf(buf, 32, "%d", h)
  Dim fp As Pointer = Fopen(cachePath, "w")
  If Not IsNull(fp) Then
    fwrite(buf, 1, Long(strlen(buf)), fp)
    fclose(fp)
  End If
End Sub
Public Function CliIsDir(path As Pointer) As Boolean
  Dim cmd(1024) As Byte
  Dim pos As Integer = 0
  If CliDetectHostTarget() = TgtWindowsX64 Then
    snprintf(cmd, 1024, "if exist \"%s\\*\" (exit /b 0) else (exit /b 1)", path)
    Return system(cmd) = 0
  End If
  CliAppendStr(cmd, ByRef pos, 1024, "test -d ")
  CliAppendQuoted(cmd, ByRef pos, 1024, path)
  Return system(cmd) = 0
End Function
Public Function CliCountTests(progRoot As Integer) As Integer
  Dim defStart As Integer = g_nodes(progRoot).firstChild
  Dim defCount As Integer = g_nodes(progRoot).childCount
  Dim cnt As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).kind = NdTestDef Then
      cnt = cnt + 1
    End If
  End For
  Return cnt
End Function
Public Function RunSingleTarget(inPath As Pointer, testMode, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId As Integer, outPath As Pointer, extraInputs() As Pointer, extraInputCount As Integer, clangFlags() As Pointer, clangFlagCount As Integer) As Integer
  ' 64 MiB deterministic Arena for all source pools, tokens, AST nodes, and symbol tables
  Dim arena As Arena = ArenaCreate(67108864)
  Dim tokCount As Integer = LexerLoadEntry(ByRef arena, inPath)
  If tokCount < 0 Then
    ArenaDestroy(ByRef arena)
    Return 1
  End If

  ' --incremental cache check (lexing only; skips parse/TA/codegen/clang)
  Dim hostTgt As Integer = CliDetectHostTarget()
  Dim effEmitObj As Integer = emitObj
  Dim effNoRun As Integer = noRun
  If targetId = TgtArmM Then
    If emitOnly = 0 Then
      effEmitObj = 1
    End If
    effNoRun = 1
  Else
    If targetId <> hostTgt Then
      effNoRun = 1
    End If
  End If
  Dim baseBuf(512), llPathBuf(512), binPathBuf(512), cacheBuf(512) As Byte
  CliStripVbExt(inPath, baseBuf, 512)
  Dim llPos = 0, cleanupLl = 0, cleanupBin = 0, pid = getpid() As Integer
  If (emitOnly = 1) And (Not IsNull(outPath)) Then
    CliAppendStr(llPathBuf, ByRef llPos, 512, outPath)
  Else
    If (testMode = 1) And (emitOnly = 0) Then
      snprintf(llPathBuf, 512, "%s/vb_test_%d.ll", CliTempDir(), pid)
      cleanupLl = 1
    Else
      CliAppendStr(llPathBuf, ByRef llPos, 512, baseBuf)
      CliAppendStr(llPathBuf, ByRef llPos, 512, ".ll")
    End If
  End If
  Dim binPos As Integer = 0
  If Not IsNull(outPath) Then
    CliAppendStr(binPathBuf, ByRef binPos, 512, outPath)
  Else
    If effEmitObj = 1 Then
      CliAppendStr(binPathBuf, ByRef binPos, 512, baseBuf)
      CliAppendStr(binPathBuf, ByRef binPos, 512, ".o")
    Else
      If testMode = 1 Then
        If targetId = TgtWindowsX64 Then
          snprintf(binPathBuf, 512, "%s/vb_test_%d.exe", CliTempDir(), pid)
        Else
          snprintf(binPathBuf, 512, "%s/vb_test_%d", CliTempDir(), pid)
        End If
        If effNoRun = 0 Then
          cleanupBin = 1
        End If
      Else
        CliAppendStr(binPathBuf, ByRef binPos, 512, baseBuf)
        If (targetId = TgtWindowsX64) And (Not CliHasSuffix(binPathBuf, ".exe")) Then
          CliAppendStr(binPathBuf, ByRef binPos, 512, ".exe")
        End If
      End If
    End If
  End If
  Dim incHash As Integer = 0
  Dim incHit As Integer = 0
  If (cli_incremental = 1) And (testMode = 0) And (showAst = 0) And (showIr = 0) And (showTa = 0) Then
    incHash = CliIncComputeHash(inPath, testMode, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, outPath, extraInputs, extraInputCount, clangFlags, clangFlagCount)
    Dim cPos As Integer = 0
    CliAppendStr(cacheBuf, ByRef cPos, 512, llPathBuf)
    CliAppendStr(cacheBuf, ByRef cPos, 512, ".inc")
    If (CliIncReadHash(cacheBuf) = incHash) And CliPathExists(llPathBuf) Then
      If (emitOnly = 1) Or (effEmitObj = 1) Or (effNoRun = 1) Or CliPathExists(binPathBuf) Then
        incHit = 1
      End If
    End If
    If incHit = 1 Then
      Printf("[incremental] cache hit: %s\n", llPathBuf)
      ArenaDestroy(ByRef arena)
      If (emitOnly = 1) Or (effEmitObj = 1) Or (effNoRun = 1) Then
        Return 0
      End If
      Dim runBuf(1024) As Byte
      Dim runPos As Integer = 0
      If Not CliHasSlash(binPathBuf) Then
        Dim relBuf(520) As Byte
        Dim relPos As Integer = 0
        If hostTgt = TgtWindowsX64 Then
          CliAppendStr(relBuf, ByRef relPos, 520, ".\\")
        Else
          CliAppendStr(relBuf, ByRef relPos, 520, "./")
        End If
        CliAppendStr(relBuf, ByRef relPos, 520, binPathBuf)
        CliAppendQuoted(runBuf, ByRef runPos, 1024, relBuf)
      Else
        CliAppendQuoted(runBuf, ByRef runPos, 1024, binPathBuf)
      End If
      Dim execRc As Integer = system(runBuf)
      If execRc <> 0 Then
        If hostTgt = TgtWindowsX64 Then
          Return execRc
        End If
        Dim exitCode As Integer = (execRc Shr 8) And 255
        If exitCode = 0 Then
          Return 1
        End If
        Return exitCode
      End If
      Return 0
    End If
  End If

  AstInit(ByRef arena)
  PSetTarget(targetId)
  Dim progRoot As Integer = ParseProgram()
  If g_nodes(progRoot).op > 0 Then
    Printf(MSG_CLI_PARSE_ABORT, g_nodes(progRoot).op)
    ArenaDestroy(ByRef arena)
    Return 1
  End If

  If showAst = 1 Then
    Printf(MSG_CLI_AST_HEADER)
    PrintProgramAst(progRoot)
  End If

  Dim gmErrs As Integer = MonomorphizeProgram(ByRef arena, progRoot)
  If gmErrs > 0 Then
    ArenaDestroy(ByRef arena)
    Return 1
  End If

  If skipTa = 0 Then
    TaSetTarget(targetId)
    If cli_maxStackOverride >= 0 Then
      TaSetMaxStack(cli_maxStackOverride)
    End If
    Dim taErrs As Integer = AnalyzeProgram(ByRef arena, progRoot)
    If taErrs > 0 Then
      ArenaDestroy(ByRef arena)
      Return 1
    End If
    If showTa = 1 Then
      Printf(MSG_CLI_TA_OK)
    End If
  End If

  If testMode = 1 Then
    Dim nTests As Integer = CliCountTests(progRoot)
    If nTests = 0 Then
      Printf(MSG_CLI_TEST_NO_BLOCKS, inPath)
      ArenaDestroy(ByRef arena)
      Return 1
    End If
  End If

  CgSetTestMode(testMode)
  CgSetBoundsCheck(cli_boundsCheck)
  CgSetDebugInfo(cli_debugInfo)
  CgSetTarget(targetId)

  ' Cross-target execution/linking rules and output paths were computed
  ' in the --incremental cache check above (hostTgt/effEmitObj/effNoRun,
  ' baseBuf/llPathBuf/binPathBuf, llPos/cleanupLl/cleanupBin/pid).

  Dim rc As Integer = EmitProgramToFile(ByRef arena, progRoot, llPathBuf)
  ' --arena-strict: treat unpaired ArenaCreate sites (created arena never
  ' destroyed or transferred) as a hard compile error. Only meaningful once
  ' codegen succeeded; the report is printed first so the leaking sites are
  ' visible in the failure output.
  If cli_arenaStrict = 1 And rc = 0 Then
    Dim nLeaks As Integer = CgArenaCountLeaks()
    If nLeaks > 0 Then
      CgArenaPrintReport()
      Printf(MSG_CLI_ARENA_STRICT_FAIL, nLeaks)
      ArenaDestroy(ByRef arena)
      Return 1
    End If
  End If
  ' the arena report: explicit --arena-report flag only (v0.16.3 removed the
  ' automatic on-terminal print — it was noise for ordinary compiles)
  If cli_arenaReport = 1 Then
    CgArenaPrintReport()
  End If
  ArenaDestroy(ByRef arena)
  If rc <> 0 Then
    If cleanupLl = 1 Then
      unlink(llPathBuf)
    End If
    Return 1
  End If

  If showIr = 1 Then
    Printf(MSG_CLI_IR_HEADER)
    CliPrintFile(llPathBuf)
  End If

  If emitOnly = 1 Then
    ' Arena already destroyed above: reuse incHash captured at cache check.
    If (cli_incremental = 1) And (incHash <> 0) Then
      Dim cPos2 As Integer = 0
      CliAppendStr(cacheBuf, ByRef cPos2, 512, llPathBuf)
      CliAppendStr(cacheBuf, ByRef cPos2, 512, ".inc")
      CliIncWriteHash(cacheBuf, incHash)
    End If
    Return 0
  End If

  ' Build clang command (-O0 -g when debug info enabled, else -O2)
  Dim cmdBuf(4096) As Byte
  Dim cmdPos As Integer = 0
  If cli_debugInfo = 1 Then
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, "clang -O0 -g ")
  Else
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, "clang -O2 ")
  End If
  If targetId <> hostTgt Then
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, "-target ")
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, CliTargetTriple(targetId))
    CliAppendChar(cmdBuf, ByRef cmdPos, 4096, 32)
  Else
    If targetId = TgtMacosArm64 Then
      CliAppendStr(cmdBuf, ByRef cmdPos, 4096, "-Wno-override-module ")
    End If
  End If
  If effEmitObj = 1 Then
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, "-c ")
  End If
  CliAppendQuoted(cmdBuf, ByRef cmdPos, 4096, llPathBuf)
  If effEmitObj = 0 Then
    For ei = 0 To extraInputCount - 1 Do
      CliAppendChar(cmdBuf, ByRef cmdPos, 4096, 32)
      CliAppendQuoted(cmdBuf, ByRef cmdPos, 4096, extraInputs(ei))
    End For
  End If
  CliAppendStr(cmdBuf, ByRef cmdPos, 4096, " -o ")
  CliAppendQuoted(cmdBuf, ByRef cmdPos, 4096, binPathBuf)
  For fi = 0 To clangFlagCount - 1 Do
    CliAppendChar(cmdBuf, ByRef cmdPos, 4096, 32)
    CliAppendQuoted(cmdBuf, ByRef cmdPos, 4096, clangFlags(fi))
  End For
  If (effEmitObj = 0) And ((targetId = TgtLinuxX64) Or (targetId = TgtLinuxArm64) Or (targetId = TgtWindowsX64)) And (CgUsesAsync() = 1) Then
    CliAppendStr(cmdBuf, ByRef cmdPos, 4096, " -lpthread")
  End If

  Dim clangRc As Integer = system(cmdBuf)
  If cleanupLl = 1 Then
    unlink(llPathBuf)
  End If
  If clangRc <> 0 Then
    If cleanupBin = 1 Then
      unlink(binPathBuf)
    End If
    Printf(MSG_CLI_CLANG_STATUS, clangRc)
    Return 1
  End If

  If (cli_incremental = 1) And (incHash <> 0) Then
    Dim cPos3 As Integer = 0
    CliAppendStr(cacheBuf, ByRef cPos3, 512, llPathBuf)
    CliAppendStr(cacheBuf, ByRef cPos3, 512, ".inc")
    CliIncWriteHash(cacheBuf, incHash)
  End If

  If (effEmitObj = 1) Or (effNoRun = 1) Then
    Return 0
  End If

  ' Execute compiled binary directly
  Dim runBuf(1024) As Byte
  Dim runPos As Integer = 0
  If Not CliHasSlash(binPathBuf) Then
    Dim relBuf(520) As Byte
    Dim relPos As Integer = 0
    If hostTgt = TgtWindowsX64 Then
      CliAppendStr(relBuf, ByRef relPos, 520, ".\\")
    Else
      CliAppendStr(relBuf, ByRef relPos, 520, "./")
    End If
    CliAppendStr(relBuf, ByRef relPos, 520, binPathBuf)
    CliAppendQuoted(runBuf, ByRef runPos, 1024, relBuf)
  Else
    CliAppendQuoted(runBuf, ByRef runPos, 1024, binPathBuf)
  End If

  Dim execRc As Integer = system(runBuf)
  If cleanupBin = 1 Then
    unlink(binPathBuf)
  End If
  If execRc <> 0 Then
    If hostTgt = TgtWindowsX64 Then
      Return execRc
    End If
    Dim exitCode As Integer = (execRc Shr 8) And 255
    If exitCode = 0 Then
      Return 1
    End If
    Return exitCode
  End If
  Return 0
End Function
Public Function RunTestDirectory(dirPath As Pointer, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId As Integer, extraInputs() As Pointer, extraInputCount As Integer, clangFlags() As Pointer, clangFlagCount As Integer) As Integer
  ' Trim trailing slashes unless path is "/"
  Dim cleanDir(512) As Byte
  Dim dlen As Integer = strlen(dirPath)
  While (dlen > 1) And ((dirPath(dlen - 1) = 47) Or (dirPath(dlen - 1) = 92)) Do
    dlen = dlen - 1
  End While
  Dim di As Integer = 0
  While (di < dlen) And (di < 511) Do
    cleanDir(di) = dirPath(di)
    di = di + 1
  End While
  cleanDir(di) = 0

  Dim isWin As Boolean = (CliDetectHostTarget() = TgtWindowsX64)
  Dim findCmd(1024) As Byte
  Dim fPos As Integer = 0
  If isWin Then
    snprintf(findCmd, 1024, "dir /b /o:n \"%s\\test_*.vb\" \"%s\\*_test.vb\" 2>nul", cleanDir, cleanDir)
  Else
    CliAppendStr(findCmd, ByRef fPos, 1024, "find ")
    CliAppendQuoted(findCmd, ByRef fPos, 1024, cleanDir)
    CliAppendStr(findCmd, ByRef fPos, 1024, " -maxdepth 1 -type f \\( -name 'test_*.vb' -o -name '*_test.vb' \\) | sort")
  End If

  Dim fp As Pointer = popen(findCmd, "r")
  If IsNull(fp) Then
    Printf(MSG_CLI_TEST_SCAN_FAIL, cleanDir)
    Return 1
  End If

  Dim listBuf(32768) As Byte
  Dim listLen As Integer = 0
  Dim ch As Integer = Getc(fp)
  While (ch >= 0) And (listLen < 32766) Do
    listBuf(listLen) = ch
    listLen = listLen + 1
    ch = Getc(fp)
  End While
  listBuf(listLen) = 0
  pclose(fp)

  Dim suitesPassed As Integer = 0
  Dim suitesFailed As Integer = 0
  Dim nullOut As Pointer = 0
  Dim pos As Integer = 0

  While pos < listLen Do
    Dim rawFile(512), curFile(512) As Byte
    Dim cLen As Integer = 0
    While (pos < listLen) And (listBuf(pos) <> 10) Do
      If (listBuf(pos) <> 13) And (cLen < 511) Then
        rawFile(cLen) = listBuf(pos)
        cLen = cLen + 1
      End If
      pos = pos + 1
    End While
    If (pos < listLen) And (listBuf(pos) = 10) Then
      pos = pos + 1
    End If
    rawFile(cLen) = 0
    If cLen > 0 Then
      If isWin And (Not CliHasSlash(rawFile)) Then
        snprintf(curFile, 512, "%s/%s", cleanDir, rawFile)
      Else
        snprintf(curFile, 512, "%s", rawFile)
      End If
      Printf(MSG_CLI_TEST_RUNNING, curFile)
      fflush(0)
      Dim rc As Integer = RunSingleTarget(curFile, 1, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, nullOut, extraInputs, extraInputCount, clangFlags, clangFlagCount)
      If rc = 0 Then
        suitesPassed = suitesPassed + 1
      Else
        suitesFailed = suitesFailed + 1
      End If
    End If
  End While

  Dim totalSuites As Integer = suitesPassed + suitesFailed
  If totalSuites = 0 Then
    Printf(MSG_CLI_TEST_NO_FILES, cleanDir)
    Return 1
  End If

  Printf(MSG_CLI_TEST_SEP)
  Printf(MSG_CLI_TEST_SUMMARY, suitesPassed, totalSuites, suitesFailed)
  fflush(0)
  If suitesFailed > 0 Then
    Return 1
  End If
  Return 0
End Function
