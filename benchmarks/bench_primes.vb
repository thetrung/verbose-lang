' Primes - trial division below 8,000,000 (matches benchLANG "primes" exactly).
' Result must be 539777.

Public Function IsPrime(n As Integer) As Boolean
  If n < 2 Then
    Return False
  End If
  If n < 4 Then
    Return True
  End If
  If n Mod 2 = 0 Or n Mod 3 = 0 Then
    Return False
  End If
  Dim i As Integer = 5
  While i * i <= n Do
    If n Mod i = 0 Or n Mod (i + 2) = 0 Then
      Return False
    End If
    i = i + 6
  End While
  Return True
End Function

Public Function main() As Integer
  Dim limit As Integer = 8000000
  Dim count As Integer = 0
  Dim i As Integer = 2
  While i < limit Do
    If IsPrime(i) Then
      count = count + 1
    End If
    i = i + 1
  End While
  Printf("primes=%d\n", count)
  Return 0
End Function
