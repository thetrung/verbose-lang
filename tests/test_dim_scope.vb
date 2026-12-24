' v0.19.0 function-level Dim scoping suite.
' Dim/Static declared inside a block survive the block (function-level,
' VB.NET semantics); inner blocks may shadow; loop variables and Match
' payload bindings stay block-local. Compile-failure cases live in
' tests/dim_scope/ (subprocess).

Include "harness.vb"

Public Function DimSurvivesIf() As Integer
  Dim total As Integer = 0
  If True Then
    Dim inner As Integer = 5
    total = total + inner
  End If
  ' inner is still in scope here (function-level Dim)
  total = total + inner
  Return total
End Function

Public Function DimSurvivesWhile() As Integer
  Dim n As Integer = 0
  While n < 3
    Dim seen As Integer = n
    n = n + 1
  End While
  ' seen survived the loop and holds the last assigned value
  Return seen
End Function

Public Function DimShadowing() As Integer
  Dim x As Integer = 1
  If True Then
    Dim x As Integer = 2
    Dim y As Integer = x + 10
    Assert y = 12
  End If
  ' the inner Dim x survived and shadows the outer one for the rest of the function
  Assert x = 2
  Return x * 100
End Function

Public Function LoopDimReZeroedEachIteration() As Integer
  Dim total As Integer = 0
  For i = 0 To 2
    Dim acc As Integer
    acc = acc + i
    total = total + acc
  End For
  ' acc re-zeros each iteration: 0 + 1 + 2 = 3
  Return total
End Function

Public Function NestedBlockDimSurvives() As Integer
  Dim total As Integer = 0
  Dim i As Integer = 0
  While i < 2
    If i >= 0 Then
      Dim nested As Integer = i * 10
      total = total + nested
    End If
    ' nested survived the If (function-level Dim)
    total = total + nested
    i = i + 1
  End While
  ' i=0: nested=0 (total 0+0), i=1: nested=10 (total 10+10) -> 20
  Return total
End Function

Test "01_dim_scope_subprocess.vb — same-scope redeclaration is still an error"
  Assert RunVb("tests/dim_scope/01_redeclare_same_scope.vb", "") <> 0
  Assert OutHas("is already declared")
End Test

Test "02_dim_scope_subprocess.vb — Dim over a parameter name is still an error"
  Assert RunVb("tests/dim_scope/02_dim_over_param.vb", "") <> 0
  Assert OutHas("is already declared")
End Test

Test "03_dim_scope_subprocess.vb — Dim over a For loop variable is still an error"
  Assert RunVb("tests/dim_scope/03_dim_over_loopvar.vb", "") <> 0
  Assert OutHas("is already declared")
End Test

Test "function-level Dim survives its block"
  Assert DimSurvivesIf() = 10
  Assert DimSurvivesWhile() = 2
End Test

Test "inner block shadows outer Dim (later declaration wins)"
  Assert DimShadowing() = 200
End Test

Test "loop-local uninitialized Dim re-zeros each iteration"
  Assert LoopDimReZeroedEachIteration() = 3
End Test

Test "Dim in a nested block survives to function level"
  Assert NestedBlockDimSurvives() = 20
End Test