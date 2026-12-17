' CLI flag checks & compile/run smoke tests.

Include "harness.vb"

Test "cli: verbose hello.vb (compile + direct execute)"
  Dim comp(768), tmpDir(256), samplePath(300), binPath(300), llPath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_%d", pid)
  snprintf(samplePath, 300, "%s/hello.vb", tmpDir)
  snprintf(binPath, 300, "%s/hello", tmpDir)
  snprintf(llPath, 300, "%s/hello.ll", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Structure Box\n  Dim v As Integer\nEnd Structure\nPublic Function main() As Integer\n  Dim b As Box With ( v = 42 )\n  Printf(\"hello=%d\\n\", b.v)\n  Return 0\nEnd Function\n")

  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' hello.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("hello=42")
  Assert FileExists(binPath)
  Assert FileExists(llPath)

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: --ast, --ir, --no-run, --emit-only, --ta, bad-code rejection, --help, --version"
  Dim comp(768), tmpDir(256), samplePath(300), badPath(300), customBin(300), customLl(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli2_%d", pid)
  snprintf(samplePath, 300, "%s/hello.vb", tmpDir)
  snprintf(badPath, 300, "%s/bad.vb", tmpDir)
  snprintf(customBin, 300, "%s/custom_bin", tmpDir)
  snprintf(customLl, 300, "%s/custom.ll", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Structure Box\n  Dim v As Integer\nEnd Structure\nPublic Function main() As Integer\n  Dim b As Box With ( v = 42 )\n  Printf(\"hello=%d\\n\", b.v)\n  Return 0\nEnd Function\n")
  WriteTextFile(badPath, "Public Function main() As Integer\n  Return \"oops\"\nEnd Function\n")

  Dim cmd(1536) As Byte

  ' --ast --emit-only
  snprintf(cmd, 1536, "cd '%s' && '%s' hello.vb --ast --emit-only", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("Structure Box")
  Assert Not OutHas("hello=42")

  ' --ir --no-run -o custom_bin
  snprintf(cmd, 1536, "cd '%s' && '%s' hello.vb --ir --no-run -o custom_bin", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("define i32 @main()")
  Assert FileExists(customBin)
  Assert Not OutHas("hello=42")

  ' --emit-only -o custom.ll
  snprintf(cmd, 1536, "cd '%s' && '%s' hello.vb --emit-only -o custom.ll", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert FileExists(customLl)
  Assert FileHas(customLl, "define i32 @main()")

  ' --ta verbose pass
  snprintf(cmd, 1536, "cd '%s' && '%s' hello.vb --ta --emit-only", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("[OK] Type Analyzer")

  ' default semantic type check rejects bad code
  snprintf(cmd, 1536, "cd '%s' && '%s' bad.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("Semantic Type Error")

  ' --help and --version
  snprintf(cmd, 1536, "'%s' --help", comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("--emit-only")
  Assert OutHas("verbose test")

  snprintf(cmd, 1536, "'%s' --version", comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("verbose")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: --arena-report prints the accounting; plain compiles stay quiet"
  Dim comp(768), tmpDir(256), samplePath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_arena_%d", pid)
  snprintf(samplePath, 300, "%s/arena_sample.vb", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Public Function main() As Integer\n" &
    "  Dim a As Arena = ArenaCreate(65536)\n" &
    "  Dim n As Integer = 7\n" &
    "  Dim b As Arena = ArenaCreate(Long(n) * 4096)\n" &
    "  Dim p As Pointer = ArenaAllocBytes(ByRef a, 16)\n" &
    "  If IsNull(p) Then\n" &
    "    Return 1\n" &
    "  End If\n" &
    "  p(0) = 0\n" &
    "  ArenaDestroy(ByRef a)\n" &
    "  ArenaDestroy(ByRef b)\n" &
    "  Return 0\n" &
    "End Function\n")

  ' the flag: every site, per-owner min/max, the constant total, and DYN
  ' for the computed cap
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' arena_sample.vb --arena-report --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("arena report: 2 ArenaCreate site(s)")
  Assert OutHas("main")
  Assert OutHas("65536")
  Assert OutHas("DYN")
  Assert OutHas("constant sites: 1, max-cap sum: 65536 bytes")
  Assert OutHas("dynamic sites: 1")
  Assert OutHas("sites=2 min=65536 max=65536 dyn=1")

  ' no flag: the report never rides along, terminal or piped (v0.16.3 made
  ' this unconditional — the old auto-on-TTY print was removed)
  snprintf(cmd, 1536, "cd '%s' && '%s' arena_sample.vb --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("arena report")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: --arena-report leak check flags unpaired ArenaCreate, spares transferred"
  Dim comp(768), tmpDir(256), samplePath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_leak_%d", pid)
  snprintf(samplePath, 300, "%s/leak_sample.vb", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)

  ' leaked: created but never destroyed -> [LEAK]; paired: destroyed -> clean
  WriteTextFile(samplePath, "Public Function main() As Integer\n" &
    "  Dim leaked As Arena = ArenaCreate(4096)\n" &
    "  Dim paired As Arena = ArenaCreate(4096)\n" &
    "  ArenaDestroy(ByRef paired)\n" &
    "  Return 0\n" &
    "End Function\n")

  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' leak_sample.vb --arena-report --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("[LEAK]")
  Assert OutHas("leak check")
  Assert OutHas("1 unpaired ArenaCreate site(s)")

  ' transferred: arena created then returned (ownership moved out) -> not a leak
  WriteTextFile(samplePath, "Public Function makeArena() As Arena\n" &
    "  Dim ar As Arena = ArenaCreate(4096)\n" &
    "  Return ar\n" &
    "End Function\n" &
    "Public Function main() As Integer\n" &
    "  Dim a As Arena = makeArena()\n" &
    "  ArenaDestroy(ByRef a)\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' leak_sample.vb --arena-report --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("0 unpaired ArenaCreate site(s)")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: --arena-strict fails the build on unpaired ArenaCreate, quiet when clean"
  Dim comp(768), tmpDir(256), samplePath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_strict_%d", pid)
  snprintf(samplePath, 300, "%s/strict_sample.vb", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)

  ' leaked: created but never destroyed
  WriteTextFile(samplePath, "Public Function main() As Integer\n" &
    "  Dim leaked As Arena = ArenaCreate(4096)\n" &
    "  Return 0\n" &
    "End Function\n")

  Dim cmd(1536) As Byte

  ' with --arena-strict: non-zero exit, the report is printed, and the error
  ' names the unpaired sites
  snprintf(cmd, 1536, "cd '%s' && '%s' strict_sample.vb --arena-strict --no-run", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("arena report")
  Assert OutHas("unpaired ArenaCreate site(s)")
  Assert OutHas("--arena-strict")

  ' the same leaky file without the flag compiles fine (the check is opt-in)
  snprintf(cmd, 1536, "cd '%s' && '%s' strict_sample.vb --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("arena report")

  ' clean: every created arena destroyed -> strict passes quietly (no report)
  WriteTextFile(samplePath, "Public Function main() As Integer\n" &
    "  Dim a As Arena = ArenaCreate(4096)\n" &
    "  Dim b As Arena = ArenaCreate(4096)\n" &
    "  ArenaDestroy(ByRef a)\n" &
    "  ArenaDestroy(ByRef b)\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' strict_sample.vb --arena-strict --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("arena report")

  ' transferred: arena created then returned (ownership moved out) -> not a leak
  WriteTextFile(samplePath, "Public Function makeArena() As Arena\n" &
    "  Dim ar As Arena = ArenaCreate(4096)\n" &
    "  Return ar\n" &
    "End Function\n" &
    "Public Function main() As Integer\n" &
    "  Dim a As Arena = makeArena()\n" &
    "  ArenaDestroy(ByRef a)\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' strict_sample.vb --arena-strict --no-run", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("arena report")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: @not-tail-call tag emits a volatile call barrier"
  Dim comp(768), tmpDir(256), srcPath(300), llPath(300), src2(300), ll2(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_ntc_%d", pid)
  snprintf(srcPath, 300, "%s/ntc.vb", tmpDir)
  snprintf(llPath, 300, "%s/ntc.ll", tmpDir)
  snprintf(src2, 300, "%s/ntc2.vb", tmpDir)
  snprintf(ll2, 300, "%s/ntc2.ll", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(srcPath, "Declare @not-tail-call Function MyLen Alias \"strlen\"(s As Pointer) As Long\n" &
    "Declare Function MyPuts Alias \"puts\"(s As Pointer) As Integer\n" &
    "Public Function tailLen(p As Pointer) As Long\n" &
    "  Return MyLen(p)\n" &
    "End Function\n" &
    "Public Function main() As Integer\n" &
    "  Dim n As Long = tailLen(\"/dev/null\")\n" &
    "  If n < 0 Then\n" &
    "    Return 1\n" &
    "  End If\n" &
    "  Dim r As Integer = MyPuts(\"ok\")\n" &
    "  If r < 0 Then\n" &
    "    Return 1\n" &
    "  End If\n" &
    "  Return 0\n" &
    "End Function\n")
  WriteTextFile(src2, "Declare Function MyLen Alias \"strlen\"(s As Pointer) As Long\n" &
    "Declare Function MyPuts Alias \"puts\"(s As Pointer) As Integer\n" &
    "Public Function tailLen(p As Pointer) As Long\n" &
    "  Return MyLen(p)\n" &
    "End Function\n" &
    "Public Function main() As Integer\n" &
    "  Dim n As Long = tailLen(\"/dev/null\")\n" &
    "  If n < 0 Then\n" &
    "    Return 1\n" &
    "  End If\n" &
    "  Dim r As Integer = MyPuts(\"ok\")\n" &
    "  If r < 0 Then\n" &
    "    Return 1\n" &
    "  End If\n" &
    "  Return 0\n" &
    "End Function\n")

  Dim cmd(1536) As Byte
  ' tagged: the tail-position call carries the volatile barrier, runs clean
  snprintf(cmd, 1536, "cd '%s' && '%s' ntc.vb --emit-only -o ntc.ll", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert FileExists(llPath)
  Assert FileHas(llPath, "call i64 @strlen")
  Assert FileHas(llPath, "store volatile i64")
  Assert FileHas(llPath, "load volatile i64")
  snprintf(cmd, 1536, "cd '%s' && '%s' ntc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0

  ' untagged control: same shape, no barrier anywhere
  snprintf(cmd, 1536, "cd '%s' && '%s' ntc2.vb --emit-only -o ntc2.ll", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert FileHas(ll2, "call i64 @strlen")
  Assert Not FileHas(ll2, "store volatile")
  Assert Not FileHas(ll2, "load volatile")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: conflicting duplicate Declare prototypes are rejected; identical ones are kept"
  Dim comp(768), tmpDir(256), srcPath(300), src2(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_cli_dupe_%d", pid)
  snprintf(srcPath, 300, "%s/dupe.vb", tmpDir)
  snprintf(src2, 300, "%s/dupe2.vb", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  Dim cmd(1536) As Byte

  ' same C symbol via Alias, different return types -> hard error
  WriteTextFile(srcPath, "Declare Function getA Alias \"strlen\"(s As Pointer) As Long\n" &
    "Declare Function getB Alias \"strlen\"(s As Pointer) As Integer\n" &
    "Public Function main() As Integer\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' dupe.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("conflicting Declare prototypes")

  ' same name, parameter count mismatch -> hard error
  WriteTextFile(src2, "Declare Function open(path As Pointer, flags As Integer) As Integer\n" &
    "Declare Function open(path As Pointer, flags As Integer, mode As Integer) As Integer\n" &
    "Public Function main() As Integer\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' dupe2.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("conflicting Declare prototypes")

  ' identical duplicates stay legal: modules may restate the same prototype
  WriteTextFile(src2, "Declare Function open(path As Pointer, flags As Integer, ...) As Integer\n" &
    "Declare Function open(path As Pointer, flags As Integer, ...) As Integer\n" &
    "Public Function main() As Integer\n" &
    "  Return 0\n" &
    "End Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' dupe2.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) = 0

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test
