' Optional loop-header Do suite (polish point 2): While/For parse with and
' without trailing Do, mixed nesting, empty bodies, old form still legal.

Include "harness.vb"

Test "01_while_no_do.vb — While header without Do"
  Assert RunVb("tests/loopdo/01_while_no_do.vb", "") = 0
  Assert OutHas("s=10 i=5")
End Test

Test "02_for_no_do.vb — For header without Do"
  Assert RunVb("tests/loopdo/02_for_no_do.vb", "") = 0
  Assert OutHas("s=10")
End Test

Test "03_mixed_nested.vb — Do-less While nested with Do-less For, Continue inside"
  Assert RunVb("tests/loopdo/03_mixed_nested.vb", "") = 0
  Assert OutHas("n=6")
End Test

Test "04_old_form_ok.vb — classic Do form still parses and runs"
  Assert RunVb("tests/loopdo/04_old_form_ok.vb", "") = 0
  Assert OutHas("s=6 c=2")
End Test

Test "05_empty_bodies.vb — Do-less loops with minimal bodies"
  Assert RunVb("tests/loopdo/05_empty_bodies.vb", "") = 0
  Assert OutHas("i=1")
End Test