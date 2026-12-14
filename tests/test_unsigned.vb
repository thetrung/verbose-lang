' Unsigned numeric types suite (UByte/UShort/UInt/ULong): declarations, literals, wrap-around, unsigned div/mod/compare, casts, arrays, cross-tier rejection.

Include "harness.vb"

Test "01_unsigned_basic.vb — Declarations, literals, printf for all four unsigned kinds"
  Assert RunVb("tests/unsigned/01_unsigned_basic.vb", "") = 0
  Assert OutHas("a=200 b=60000 c=4000000000 d=10000000000")
End Test

Test "02_unsigned_ops.vb — udiv/urem, wrap-around add, unsigned compare"
  Assert RunVb("tests/unsigned/02_unsigned_ops.vb", "") = 0
  Assert OutHas("q=28 m=4 wrap=0 gt=1 lt=0")
  Assert OutHas("u=10000000000 q2=3333333333")
End Test

Test "03_unsigned_casts.vb — explicit casts: zext widening, uitofp, trunc, fptoui"
  Assert RunVb("tests/unsigned/03_unsigned_casts.vb", "") = 0
  Assert OutHas("i=200 d=200.0 t=44 f=3 ul=200")
End Test

Test "04_unsigned_arrays.vb — UByte array zero-init, loop accumulation, UByte->UShort assign"
  Assert RunVb("tests/unsigned/04_unsigned_arrays.vb", "") = 0
  Assert OutHas("s=60 a0=10 len=3 z=10")
End Test

Test "05_mixed_binop_rejected.vb — mixed signed/unsigned binop fails to compile"
  Assert RunVb("tests/unsigned/05_mixed_binop_rejected.vb", "") <> 0
End Test

Test "06_implicit_cross_assign_rejected.vb — implicit cross-tier assignment fails to compile"
  Assert RunVb("tests/unsigned/06_implicit_cross_assign_rejected.vb", "") <> 0
End Test