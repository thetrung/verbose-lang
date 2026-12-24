' --incremental CLI cache regression suite (v0.21.0).

Include "harness.vb"

Test "incremental: first compile writes .ll.inc, second hits, source change misses"
  Dim comp(768), tmpDir(256), samplePath(300), binPath(300), llPath(300), incPath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_inc_%d", pid)
  snprintf(samplePath, 300, "%s/inc.vb", tmpDir)
  snprintf(binPath, 300, "%s/inc", tmpDir)
  snprintf(llPath, 300, "%s/inc.ll", tmpDir)
  snprintf(incPath, 300, "%s/inc.ll.inc", tmpDir)

  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Public Function main() As Integer\n  Printf(\"inc=%d\\n\", 42)\n  Return 0\nEnd Function\n")

  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' --incremental --no-run -o inc inc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert FileExists(binPath)
  Assert FileExists(llPath)
  Assert FileExists(incPath)
  Assert Not OutHas("[incremental] cache hit")

  snprintf(cmd, 1536, "cd '%s' && '%s' --incremental --no-run -o inc inc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("[incremental] cache hit: inc.ll")

  WriteTextFile(samplePath, "Public Function main() As Integer\n  Printf(\"inc=%d\\n\", 43)\n  Return 0\nEnd Function\n")
  snprintf(cmd, 1536, "cd '%s' && '%s' --incremental --no-run -o inc inc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("[incremental] cache hit")

  snprintf(cmd, 1536, "cd '%s' && '%s' --incremental -o inc inc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert Not OutHas("[incremental] cache hit")
  Assert OutHas("inc=43")

  snprintf(cmd, 1536, "cd '%s' && '%s' --incremental -o inc inc.vb", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("[incremental] cache hit")
  Assert OutHas("inc=43")

  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test
