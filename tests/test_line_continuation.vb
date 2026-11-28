' Line-continuation feature tests: a trailing "_" at the end of a physical line
' joins the next line into a single logical line, allowing long expressions and
' declarations to span multiple lines.

Include "harness.vb"

Public Function Sum3(a As Integer, b As Integer, c As Integer) As Integer
  Return a + b + c
End Function

Public Function MultiLineSum() As Integer
  ' A long expression split across several physical lines via "_" continuation
  Dim total As Integer = (1 + 2 + _
    3 + 4 + _
    5)
  Return total
End Function

Public Function CallArgContinuation() As Integer
  ' Continuation inside a call argument list
  Dim r As Integer = Sum3(1, _
    2, 3)
  Return r
End Function

Public Function InitContinuation() As Integer
  ' Continuation right after the "=" of a Dim initializer
  Dim y As Integer = _
    100
  Return y
End Function

Public Function UnderscoreIdent() As Integer
  ' An identifier containing underscores must NOT be treated as a continuation
  Dim foo_bar As Integer = 5
  Dim x As Integer = 1
  Dim z As Integer = foo_bar + x
  Return z
End Function

Test "multi-line expression continuation"
  Assert MultiLineSum() = 15
End Test

Test "call-argument continuation"
  Assert CallArgContinuation() = 6
End Test

Test "initializer continuation"
  Assert InitContinuation() = 100
End Test

Test "underscore identifiers are not continuations"
  Assert UnderscoreIdent() = 6
End Test

Test "cli: continuation joined with an invalid next line is a parse error"
  Dim comp(768), tmpDir(260), badPath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 260, "/tmp/vb_cont_%d", pid)
  snprintf(badPath, 300, "%s/bad_cont.vb", tmpDir)
  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(badPath, "Public Function main() As Integer\n  Dim x As Integer = 1 + _\nEnd Function\n")
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' bad_cont.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("verbose parse error")
  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test
