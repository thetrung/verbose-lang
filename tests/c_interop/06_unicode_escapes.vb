' v0.18.0 point 7/7: \uXXXX escapes decode to UTF-8 at string materialization.
' Covers 1-byte ASCII code points, 2-byte Latin supplement, 3-byte CJK,
' adjacency (no separators), mixing with plain text, and string interpolation.
Public Function main() As Integer
  Printf("%s\n", "A\u00e9B")
  Printf("%s\n", "\u4e16\u754c\u4e16")
  Printf("%s%s\n", "\u0041\u0042\u0043", "-ok")
  Printf("%s\n", "mix\u00e9dle\u4e16tail")
  Printf("%s\n", $"interp=\u00e9\u4e16 end")
  Return 0
End Function