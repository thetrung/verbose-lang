' VerBose Test Suite: Printf newline flush (v0.20.0).
' Printf with a newline-terminated literal format emits fflush(stdout)
' after the printf call, so live logs appear immediately instead of
' sitting in the fully-buffered pipe buffer. Non-newline formats do not
' flush. Verified at IR level via --emit-only.

Include "harness.vb"

Test "newline-terminated Printf flushes, non-newline Printf does not"
  Dim comp(768), tmpDir(256), srcPath(300), llPath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_flush_%d", pid)
  snprintf(srcPath, 300, "%s/case.vb", tmpDir)
  snprintf(llPath, 300, "%s/case.ll", tmpDir)
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "mkdir -p '%s'", tmpDir)
  system(cmd)

  WriteTextFile(srcPath, "Public Function main() As Integer\n  Printf(\"hello %d\\n\", 42)\n  Printf(\"no newline %d\", 7)\n  Printf(\"tail\\n\")\n  Return 0\nEnd Function\n")
  snprintf(cmd, 1536, "'%s' '%s' --emit-only -o '%s'", comp, srcPath, llPath)
  Assert RunShell(cmd) = 0, "probe compiles"
  snprintf(cmd, 1536, "grep -c 'call i32 @fflush' '%s'", llPath)
  Assert RunShell(cmd) = 0, "fflush calls present in IR"
  Assert OutHas("2"), "exactly 2 fflush calls (both newline Printfs, not the bare one)"

  WriteTextFile(srcPath, "Public Function main() As Integer\n  Printf(\"no newline %d\", 7)\n  Return 0\nEnd Function\n")
  snprintf(cmd, 1536, "'%s' '%s' --emit-only -o '%s'", comp, srcPath, llPath)
  Assert RunShell(cmd) = 0, "non-newline probe compiles"
  snprintf(cmd, 1536, "grep -c 'call i32 @fflush' '%s'", llPath)
  Assert RunShell(cmd) <> 0, "no fflush for a non-newline Printf"
End Test
