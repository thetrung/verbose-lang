' Include module system & Private encapsulation regression suite.

Include "harness.vb"

Test "01_include_basic.vb — Basic relative Include of struct + struct-returning function"
  Assert RunVb("tests/modules/01_include_basic.vb", "") = 0
  Assert OutHas("sum=42 pt=13,24")
End Test

Test "02_diamond_and_nested.vb — Transitive nested & diamond Include deduplication"
  Assert RunVb("tests/modules/02_diamond_and_nested.vb", "") = 0
  Assert OutHas("a=1 b=3 shared=22")
End Test

Test "03_private_isolation.vb — Module Private encapsulation across 3 files"
  Assert RunVb("tests/modules/03_private_isolation.vb", "") = 0
  Assert OutHas("alpha=13 beta=42 local=104")
End Test

Test "04_include_search_dir.vb — Include resolution via -I search directory"
  Assert RunVb("tests/modules/04_include_search_dir.vb", "-I tests/modules/common") = 0
  Assert OutHas("incdir=25")
End Test

Test "05_private_func_denied_err.vb — Reject cross-module call to Private function"
  Assert RunVb("tests/modules/05_private_func_denied_err.vb", "") <> 0
  Assert OutHas("Cannot access Private function 'helper'")
End Test

Test "06_private_global_denied_err.vb — Reject cross-module read of Private Static global"
  Assert RunVb("tests/modules/06_private_global_denied_err.vb", "") <> 0
  Assert OutHas("Cannot access Private symbol 'secret_factor'")
End Test

Test "07_missing_include_err.vb — Reject missing Included file"
  Assert RunVb("tests/modules/07_missing_include_err.vb", "") <> 0
  Assert OutHas("Included file not found")
End Test

Test "08_circular_include_err.vb — Detect and reject circular Include cycle"
  Assert RunVb("tests/modules/08_circular_include_err.vb", "") <> 0
  Assert OutHas("Circular Include detected")
End Test

Test "09_internal_shared.vb — Internal members are visible across included files"
  Assert RunVb("tests/modules/09_internal_shared.vb", "") = 0
  Assert OutHas("internal=10 seed=21 via=2")
End Test

Test "10_import_bare.vb — Import ModuleA resolves ModuleA.vb in current dir"
  Assert RunVb("tests/modules/10_import_bare.vb", "") = 0
  Assert OutHas("importbare=42 pt=13,24")
End Test

Test "11_import_search_dir.vb — Import ModuleA resolves via -I search directory"
  Assert RunVb("tests/modules/11_import_search_dir.vb", "-I tests/modules/common") = 0
  Assert OutHas("importdir=25")
End Test

Test "12_import_missing_err.vb — Reject Import of a missing module"
  Assert RunVb("tests/modules/12_import_missing_err.vb", "") <> 0
  Assert OutHas("Included file not found")
End Test
