' VerBose-Lang Test Suite: Single-line If statement (If cond Then stmt [Else stmt])
Include "harness.vb"

Test "Single-line If without Else (true)"
  Dim x As Integer = 5
  Dim flag As Integer = 0
  If x > 3 Then flag = 1
  Assert flag = 1, "flag should be set when condition true"
End Test

Test "Single-line If without Else (false)"
  Dim x As Integer = 5
  Dim flag As Integer = 0
  If x > 10 Then flag = 1
  Assert flag = 0, "flag should stay 0 when condition false"
End Test

Test "Single-line If with Else (true condition)"
  Dim x As Integer = 15
  Dim flag As Integer = 0
  If x > 10 Then flag = 1 Else flag = 2
  Assert flag = 1, "then branch should run when condition true"
End Test

Test "Single-line If with Else (false condition)"
  Dim x As Integer = 5
  Dim flag As Integer = 0
  If x > 10 Then flag = 1 Else flag = 2
  Assert flag = 2, "else branch should run when condition false"
End Test

Test "Single-line If with assignment in both branches"
  Dim v As Integer = 0
  Dim c As Integer = 3
  If c > 2 Then v = 100 Else v = -1
  Assert v = 100, "v should be 100"
End Test

Test "Nested single-line If"
  Dim x As Integer = 8
  Dim v As Integer = 0
  If x > 0 Then If x > 4 Then v = 10 Else v = 20
  Assert v = 10, "nested single-line If should resolve to inner then"
End Test

Test "Single-line If inside While loop"
  Dim i As Integer = 0
  Dim count As Integer = 0
  While i < 5 Do
    If i = 2 Then count = count + 1
    i = i + 1
  End While
  Assert count = 1, "count should be 1 (only i=2 matches)"
End Test

Test "Single-line If inside For loop"
  Dim sum As Integer = 0
  For i = 1 To 10 Do
    If (i Mod 2) = 0 Then sum = sum + i
  End For
  Assert sum = 30, "sum of even numbers 2..10 should be 30"
End Test

Test "Single-line If with compound condition"
  Dim a As Integer = 5
  Dim b As Integer = 3
  Dim v As Integer = 0
  If (a > 1) And (b > 1) Then v = 1
  Assert v = 1, "compound condition should be true"
End Test

Test "Sequential single-line Ifs"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then v = 10 Else v = 20
  If x < 10 Then v = v + 1
  Assert v = 11, "second single-line If should increment v"
End Test

Test "Block-form If still works (regression)"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then
    v = 1
  Else
    v = 2
  End If
  Assert v = 1, "block-form If should still work"
End Test

Test "Legacy one-line If with End If on the same line"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then v = 1 End If
  Assert v = 1, "one-line If with same-line End If should run the then body"
End Test

Test "Legacy one-line If with Else and End If on the same line"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 10 Then v = 1 Else v = 2 End If
  Assert v = 2, "one-line If with same-line Else and End If should run the else body"
End Test

Test "One-line If with End If on the next line"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then v = 1
  End If
  Assert v = 1, "one-line If with next-line End If should run the then body"
End Test

Test "One-line If with Else and End If on the next line"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 10 Then v = 1 Else v = 2
  End If
  Assert v = 2, "one-line If with same-line Else and next-line End If should run the else body"
End Test

Test "One-line Then body with next-line Else block"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then v = 1
  Else
    v = 2
  End If
  Assert v = 1, "one-line Then body with next-line Else block should run the then body"
End Test

Test "Nested one-line If with End If (Else binds to innermost)"
  Dim x As Integer = 8
  Dim v As Integer = 0
  If x > 0 Then If x > 4 Then v = 10 Else v = 20 End If
  Assert v = 10, "nested one-line If with End If: inner Else binds to innermost If"
End Test

Test "Single-line If followed by another statement on the next line"
  Dim x As Integer = 5
  Dim v As Integer = 0
  If x > 3 Then v = 10
  v = v + 1
  Assert v = 11, "single-line If should not swallow the following statement"
End Test

Test "Single-line If inside block If: next-line End If belongs to the block If"
  Dim a As Integer = 5
  Dim v As Integer = 0
  If a > 0 Then
    If a > 100 Then v = 99
  End If
  Assert v = 0, "block If closes with its End If; the single-line If stays open"
End Test

Test "Single-line If as last stmt before block If End If (parser bug fix)"
  Dim a As Integer = 5
  Dim v As Integer = 0
  If a > 0 Then
    For i = 1 To 3
      v = v + 1
    End For
    If a > 100 Then v = 99
  End If
  Assert v = 3, "v should be 3; End If closes the block If, not the single-line If"
End Test

Test "Single-line If in block If in For (exact cascade shape)"
  Dim v As Integer = 0
  For i = 1 To 3
    If i > 0 Then
      If i = 2 Then v = v + 10
    End If
    v = v + 1
  End For
  Assert v = 13, "v should be 13; no End If/End For desync"
End Test

Test "Same-line legacy End If still binds to single-line If inside block If"
  Dim a As Integer = 5
  Dim v As Integer = 0
  If a > 0 Then
    If a > 1 Then v = 1 End If
  End If
  Assert v = 1, "same-line End If binds to the single-line If; block If closes after"
End Test

Test "Single-line If with same-line Else inside block If"
  Dim a As Integer = 5
  Dim v As Integer = 0
  If a > 0 Then
    If a > 100 Then v = 1 Else v = 2
  End If
  Assert v = 2, "else branch ran inside the block If"
End Test
