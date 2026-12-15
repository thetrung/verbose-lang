' C Interop, SysV ABI structs, Raylib demo, escapes & unary minus regression suite.

Include "harness.vb"

Test "01_libm_and_unary_neg.vb — libm FFI (-lm), Single/Double coercion, unary negation"
  Assert RunVb("tests/c_interop/01_libm_and_unary_neg.vb", "-lm") = 0
  Assert OutHas("sqrt=4.0 pow=1024.0 sinf=0.0 cos=1.0 neg=-4.0,-42")
End Test

Test "02_large_c_struct_abi.vb — Large >16B C struct byval(%struct) & ByRef mutation"
  Assert RunVb("tests/c_interop/02_large_c_struct_abi.vb", "tests/c_interop/big_struct_helper.c") = 0
  Assert OutHas("s1=60 s2=180 fields=30,60,90")
End Test

Test "03_escapes_and_select_return.vb — String escapes & early Return inside Select Case"
  Assert RunVb("tests/c_interop/03_escapes_and_select_return.vb", "") = 0
  Assert OutHas("esc=\"hello\"\\t\tpath=C:\\vb")
  Assert OutHas("cls=100,200,-1")
End Test

Test "tests/raylib/bouncing_ball.vb — Raylib C ABI + Arena + Include headless demo"
  Assert RunVb("tests/raylib/bouncing_ball.vb", "tests/raylib/raylib_headless_shim.c -lm") = 0
  Assert OutHas("InitWindow(800,450,VerBose + Raylib Demo)")
  Assert OutHas("SetTargetFPS(60)")
  Assert OutHas("Frame 1 ClearBackground(24,24,36,255)")
  Assert OutHas("Frame 1 DrawRectangleRec(150.0,410.0,100.0,16.0 rgba=80,200,120,255)")
  Assert OutHas("Frame 1 DrawCircleV(780.0,230.0 r=20.0 rgba=230,41,55,255)")
  Assert OutHas("Frame 2 DrawCircleV(720.0,260.0 r=20.0 rgba=230,41,55,255)")
  Assert OutHas("Frame 3 DrawCircleV(660.0,290.0 r=20.0 rgba=230,41,55,255)")
  Assert OutHas("CloseWindow(frames=3)")
End Test

Test "04_zero_arg_extern_first.vb — zero-arg Declare as first definition (segfault regression)"
  Assert RunVb("tests/c_interop/04_zero_arg_extern_first.vb", "") = 0
  Assert OutHas("ZEROARG_EXTERN_FIRST_OK")
End Test

Test "05_declare_sugar.vb — Declare Extern block, Alias binding & c_* type aliases"
  Assert RunVb("tests/c_interop/05_declare_sugar.vb", "tests/c_interop/declare_sugar_helper.c") = 0
  Assert OutHas("add=42 len=5")
  Assert OutHas("uint=4000000000 size=8 ssize=-1")
  Assert OutHas("byte=65 plain=21 touch=1")
End Test

Test "05b declare-sugar negatives — unclosed block & non-string alias rejected"
  Dim comp(768), f1(256), f2(256) As Byte
  GetCompilerAbs(comp, 768)
  Dim pid As Integer = getpid()
  ' GetTempDir + backslash on Windows (TEMP is a Windows path cmd.exe can
  ' resolve); /tmp on POSIX — same pattern bootstrap_suite & RunVb use.
  If IsWindowsHost() Then
    snprintf(f1, 256, "%s\\vb_ds_neg1_%d.vb", GetTempDir(), pid)
    snprintf(f2, 256, "%s\\vb_ds_neg2_%d.vb", GetTempDir(), pid)
  Else
    snprintf(f1, 256, "%s/vb_ds_neg1_%d.vb", GetTempDir(), pid)
    snprintf(f2, 256, "%s/vb_ds_neg2_%d.vb", GetTempDir(), pid)
  End If

  WriteTextFile(f1, "Declare Extern\n  Function vb_ds_neg_fn() As Integer\n")
  WriteTextFile(f2, "Declare Function vb_ds_neg_fn Alias 42() As Integer\nPublic Function main() As Integer\n  Return 0\nEnd Function\n")

  Dim cmd(1024) As Byte
  ' Double quotes (not single) so the command works under both POSIX sh
  ' (Linux/macOS) and the MSYS2 popen/cmd.exe wrapper on Windows.
  snprintf(cmd, 1024, "\"%s\" \"%s\" --emit-only", comp, f1)
  Assert RunShell(cmd) <> 0
  Assert OutHas("missing 'End Declare'")

  snprintf(cmd, 1024, "\"%s\" \"%s\" --emit-only", comp, f2)
  Assert RunShell(cmd) <> 0
  Assert OutHas("expected token StrLit")

  unlink(f1)
  unlink(f2)
End Test

Test "06_unicode_escapes.vb — \\uXXXX decodes to UTF-8 (1/2/3-byte, adjacent, interp)"
  Assert RunVb("tests/c_interop/06_unicode_escapes.vb", "") = 0
  Assert OutHas("AéB")
  Assert OutHas("世界世")
  Assert OutHas("ABC-ok")
  Assert OutHas("mixédle世tail")
  Assert OutHas("interp=é世 end")
End Test
