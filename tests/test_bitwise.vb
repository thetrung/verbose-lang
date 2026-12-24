' v0.19.0 Bitwise operator tests.
' Symbol spellings << >> | ^ ~ desugar in the lexer onto the existing
' Shl/Shr/Or/Xor/Not semantics (zero codegen change). '&' stays string
' concatenation; bitwise AND remains the 'And' keyword.

Test "Shift operators << and >>"
  Assert (1 << 4) = 16
  Assert (256 >> 4) = 16
  Assert (1 << 7) = 128
  Assert (1024 >> 3) = 128
  Assert (1 << 0) = 1
  Assert ((1 Shl 4)) = 16
  Assert ((256 Shr 4)) = 16
End Test

Test "Bitwise OR symbol | matches the Or keyword"
  Assert (12 | 3) = 15
  Assert (12 | 0) = 12
  Assert (0 | 0) = 0
  Assert ((12 Or 3)) = 15
End Test

Test "Bitwise XOR symbol ^ matches the Xor keyword"
  Assert (12 ^ 3) = 15
  Assert (5 ^ 5) = 0
  Assert (0 ^ 7) = 7
  Assert ((12 Xor 3)) = 15
End Test

Test "Bitwise NOT symbol ~ matches the Not keyword"
  Assert (~0) = -1
  Assert (~5) = -6
  Assert (~(-1)) = 0
  Assert (~8) = -9
End Test

Test "Bitwise AND stays the And keyword (& is string concat)"
  Assert (12 And 15) = 12
  Assert (12 And 3) = 0
  Dim s As Pointer = "foo" & "bar"
  Assert StrLen(s) = 6
End Test

Test "Precedence: shifts bind tighter than | and ^"
  Dim v1 As Integer = 3 | 1 << 2
  Assert v1 = 7
  Dim v2 As Integer = 15 ^ 3 | 0
  Assert v2 = 12
  Dim v3 As Integer = (1 << 4) + 1
  Assert v3 = 17
End Test

Test "Bitwise ops inside expressions and loops"
  Dim mask As Integer = 0
  For i = 0 To 3
    mask = mask | (1 << i)
  End For
  Assert mask = 15
  Assert (mask And 0) = 0
  Assert (mask And 3) = 3
End Test