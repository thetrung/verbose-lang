' Semantic Type Analyzer (--ta) regression suite.

Include "harness.vb"

Test "01_ta_valid_features.vb — Valid features with --ta"
  Assert RunVb("tests/type_analyzer/01_ta_valid_features.vb", "--ta") = 0
  Assert OutHas("[OK] Type Analyzer")
  Assert OutHas("ui=0 up=0.000000 p=1.500000,2.500000,9999 gv=7 ok=1 fl=0 b=65")
End Test

Test "02_ta_return_mismatch_err.vb — Reject return type mismatch"
  Assert RunVb("tests/type_analyzer/02_ta_return_mismatch_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Return type mismatch")
End Test

Test "03_ta_sub_returns_val_err.vb — Reject Sub returning a value"
  Assert RunVb("tests/type_analyzer/03_ta_sub_returns_val_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Sub cannot return a value")
End Test

Test "04_ta_func_bare_return_err.vb — Reject bare Return in non-void Function"
  Assert RunVb("tests/type_analyzer/04_ta_func_bare_return_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Function must return a value")
End Test

Test "05_ta_binop_mismatch_err.vb — Reject binary op type mismatch"
  Assert RunVb("tests/type_analyzer/05_ta_binop_mismatch_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Type mismatch in binary operation")
End Test

Test "06_ta_float_bitwise_err.vb — Reject bitwise op on floating point"
  Assert RunVb("tests/type_analyzer/06_ta_float_bitwise_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Unsupported bitwise operation on floating point")
End Test

Test "07_ta_arity_mismatch_err.vb — Reject wrong argument count"
  Assert RunVb("tests/type_analyzer/07_ta_arity_mismatch_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("expects 2 argument(s), got 1")
End Test

Test "08_ta_arg_type_mismatch_err.vb — Reject wrong argument type"
  Assert RunVb("tests/type_analyzer/08_ta_arg_type_mismatch_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("type mismatch: expected Vec, got Boolean")
End Test

Test "09_ta_undef_func_err.vb — Reject undefined function call"
  Assert RunVb("tests/type_analyzer/09_ta_undef_func_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Undefined function or constructor: NoSuchFunc")
End Test

Test "10_ta_duplicate_dim_err.vb — Reject duplicate local Dim in same scope"
  Assert RunVb("tests/type_analyzer/10_ta_duplicate_dim_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("is already declared")
End Test

Test "11_ta_nonbool_if_cond_err.vb — Reject struct value as If condition"
  Assert RunVb("tests/type_analyzer/11_ta_nonbool_if_cond_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("If condition must be Boolean")
End Test

Test "12_ta_with_field_type_err.vb — Reject mismatched field type in With initializer"
  Assert RunVb("tests/type_analyzer/12_ta_with_field_type_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("Type mismatch for field 'a'")
End Test

Test "13_ta_lit_ubyte_overflow_err.vb — Reject out-of-range UByte literal (no silent truncation)"
  Assert RunVb("tests/type_analyzer/13_ta_lit_ubyte_overflow_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("integer literal 300 does not fit in UByte")
  Assert OutHas("valid range 0..255")
End Test

Test "14_ta_lit_int_overflow_err.vb — Reject out-of-range Integer literal (signed wrap)"
  Assert RunVb("tests/type_analyzer/14_ta_lit_int_overflow_err.vb", "--ta") <> 0
  Assert OutHas("Semantic Type Error")
  Assert OutHas("integer literal 3000000000 does not fit in Integer")
  Assert OutHas("valid range -2147483648..2147483647")
End Test

Test "15_ta_lit_call_arg_err.vb — Reject out-of-range literal in call argument"
  Assert RunVb("tests/type_analyzer/15_ta_lit_call_arg_err.vb", "--ta") <> 0
  Assert OutHas("integer literal 300 does not fit in UByte")
End Test

Test "16_ta_lit_return_err.vb — Reject out-of-range literal in Return"
  Assert RunVb("tests/type_analyzer/16_ta_lit_return_err.vb", "--ta") <> 0
  Assert OutHas("integer literal 300 does not fit in UByte")
End Test

Test "17_ta_lit_bounds_ok.vb — All integer widths accept their boundary literals"
  Assert RunVb("tests/type_analyzer/17_ta_lit_bounds_ok.vb", "--ta") = 0
  Assert OutHas("LITOK 255 65535 4294967295 9223372036854775807 2147483647 9223372036854775807 127 32767 0")
End Test

Test "18_ta_ptr_store_overflow_err.vb — Reject literal outside byte range in pointer store"
  Assert RunVb("tests/type_analyzer/18_ta_ptr_store_overflow_err.vb", "--ta") <> 0
  Assert OutHas("integer literal 300 does not fit in a byte store")
  Assert OutHas("valid range -128..255")
End Test

Test "19_ta_ptr_store_bytes_ok.vb — Pointer stores accept the full byte range"
  Assert RunVb("tests/type_analyzer/19_ta_ptr_store_bytes_ok.vb", "") = 0
  Assert OutHas("PTROK 243 255 255")
End Test
