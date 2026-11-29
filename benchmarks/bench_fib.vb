' Fibonacci - naive recursive (function-call benchmark).
' Matches the canonical cross-language workload (benchLANG "Fibonacci"): fib(43).
' Pure recursion, no allocation. Result must be 433494437.

Public Function fib(n As Integer) As Integer
  If n < 2 Then
    Return n
  End If
  Return fib(n - 1) + fib(n - 2)
End Function

Public Function main() As Integer
  Dim result As Integer = fib(43)
  Printf("fib43=%d\n", result)
  Return 0
End Function
