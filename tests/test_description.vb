' Description feature tests: doc comments attached to functions, variables,
' structures, enums, and extern declarations; standalone descriptions are
' no-op statements. Verifies --ast output includes Description lines.

Include "harness.vb"

Description "Adds two integers together"
Public Function AddTwo(a As Integer, b As Integer) As Integer
  Return a + b
End Function

Description "The global counter of increments"
Public Static g_incCount = 0 As Integer

Description "A plain structure for 2D points"
Public Structure Point
  Dim x As Integer
  Dim y As Integer
End Structure

Description "An enum of colors"
Public Enum Color
  Red = 1
  Green = 2
End Enum

Description "An extern declaration with a description"
Declare Function ExternAdd(a As Integer, b As Integer) As Integer

Public Sub Increment()
  Description "Local loop variable"
  Dim i As Integer = 0
  While i < 5 Do
    i = i + 1
  End While
  g_incCount = g_incCount + 1
End Sub

' A dangling description is a valid no-op statement
Description "This one attaches to nothing"

Public Sub DanglingInBody()
  Description "Also attaches to nothing here"
  Dim x As Integer = 1
  x = x + 1
End Sub

Test "Function with description compiles and works"
  Assert AddTwo(3, 4) = 7
  Assert AddTwo(-1, 1) = 0
End Test

Test "Global variable with description works"
  Increment()
  Assert g_incCount = 1
  Increment()
  Assert g_incCount = 2
End Test

Test "Structure with description works"
  Dim p As Point = Point With ( x = 10, y = 20 )
  Assert p.x = 10
  Assert p.y = 20
  p.x = 11
  Assert p.x = 11
End Test

Test "Enum with description works"
  Assert Color.Red = 1
  Assert Color.Green = 2
End Test

Test "Dangling descriptions are no-ops"
  DanglingInBody()
  Assert True
End Test

Test "cli: --ast output includes Description lines"
  Dim comp(768), tmpDir(256), samplePath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_desc_%d", pid)
  snprintf(samplePath, 300, "%s/desc_sample.vb", tmpDir)
  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Description \"My helper function\"\nPublic Function HelpMe() As Integer\n  Return 42\nEnd Function\n")
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' desc_sample.vb --ast --emit-only", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("Description ")
  Assert OutHas("My helper function")
  Assert OutHas("Function HelpMe")
  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: description on global/struct in --ast output"
  Dim comp(768), tmpDir(256), samplePath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_desc2_%d", pid)
  snprintf(samplePath, 300, "%s/desc_sample2.vb", tmpDir)
  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(samplePath, "Description \"A point struct\"\nStructure P\n  Dim x As Integer\nEnd Structure\nDescription \"The counter\"\nStatic g = 0 As Integer\n")
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' desc_sample2.vb --ast --emit-only", tmpDir, comp)
  Assert RunShell(cmd) = 0
  Assert OutHas("A point struct")
  Assert OutHas("Structure P")
  Assert OutHas("The counter")
  Assert OutHas("Static g")
  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test

Test "cli: description without string literal is a parse error"
  Dim comp(768), tmpDir(256), badPath(300) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  snprintf(tmpDir, 256, "/tmp/vb_desc3_%d", pid)
  snprintf(badPath, 300, "%s/bad_desc.vb", tmpDir)
  Dim mkCmd(512) As Byte
  snprintf(mkCmd, 512, "mkdir -p '%s'", tmpDir)
  system(mkCmd)
  WriteTextFile(badPath, "Description\nPublic Function main() As Integer\n  Return 0\nEnd Function\n")
  Dim cmd(1536) As Byte
  snprintf(cmd, 1536, "cd '%s' && '%s' bad_desc.vb --emit-only", tmpDir, comp)
  Assert RunShell(cmd) <> 0
  Assert OutHas("verbose parse error")
  snprintf(mkCmd, 512, "rm -rf '%s'", tmpDir)
  system(mkCmd)
End Test
