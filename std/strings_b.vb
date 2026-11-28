Public Function StrConcat3(ByRef a As Arena, s1, s2, s3 As Pointer) As Pointer
  Dim total As Integer = StrLen(s1) + StrLen(s2) + StrLen(s3)
  Dim sb As StrBuilder = SbNew(ByRef a, total + 1)
  SbAppend(ByRef sb, s1)
  SbAppend(ByRef sb, s2)
  SbAppend(ByRef sb, s3)
  Return SbFinish(ByRef sb)
End Function
Public Function StrConcat4(ByRef a As Arena, s1, s2, s3, s4 As Pointer) As Pointer
  Dim total As Integer = StrLen(s1) + StrLen(s2) + StrLen(s3) + StrLen(s4)
  Dim sb As StrBuilder = SbNew(ByRef a, total + 1)
  SbAppend(ByRef sb, s1)
  SbAppend(ByRef sb, s2)
  SbAppend(ByRef sb, s3)
  SbAppend(ByRef sb, s4)
  Return SbFinish(ByRef sb)
End Function
Public Function StrJoin(ByRef a As Arena, parts() As Pointer, count As Integer, sep As Pointer) As Pointer
  If count <= 0 Then
    Return StrCopy(ByRef a, "")
  End If
  Dim sepLen As Integer = StrLen(sep)
  Dim total As Integer = 0
  For i = 0 To count - 1 Do
    If i > 0 Then
      total = total + sepLen
    End If
    total = total + StrLen(parts(i))
  End For
  Dim sb As StrBuilder = SbNew(ByRef a, total + 1)
  For i = 0 To count - 1 Do
    If i > 0 Then
      SbAppend(ByRef sb, sep)
    End If
    SbAppend(ByRef sb, parts(i))
  End For
  Return SbFinish(ByRef sb)
End Function
Public Function StrRepeat(ByRef a As Arena, s As Pointer, times As Integer) As Pointer
  If (times <= 0) Or IsNull(s) Then
    Return StrCopy(ByRef a, "")
  End If
  Dim sLen As Integer = StrLen(s)
  Dim sb As StrBuilder = SbNew(ByRef a, sLen * times + 1)
  For i = 0 To times - 1 Do
    SbAppend(ByRef sb, s)
  End For
  Return SbFinish(ByRef sb)
End Function
Public Function StrFmtArgs(ByRef a As Arena, fmt As Pointer, args() As Pointer, argCount As Integer) As Pointer
  If IsNull(fmt) Then
    Return StrCopy(ByRef a, "")
  End If
  Dim fLen As Integer = StrLen(fmt)
  Dim cap As Integer = fLen + 1
  For i = 0 To argCount - 1 Do
    cap = cap + StrLen(args(i))
  End For
  Dim sb As StrBuilder = SbNew(ByRef a, cap)
  Dim i As Integer = 0
  Dim ai As Integer = 0
  While i < fLen Do
    Dim c As Integer = ByteAt(fmt, i)
    If (c = 123) And ((i + 1) < fLen) And (ByteAt(fmt, i + 1) = 123) Then
      SbAppendChar(ByRef sb, 123)
      i = i + 2
    Else
      If (c = 125) And ((i + 1) < fLen) And (ByteAt(fmt, i + 1) = 125) Then
        SbAppendChar(ByRef sb, 125)
        i = i + 2
      Else
        If (c = 123) And ((i + 1) < fLen) And (ByteAt(fmt, i + 1) = 125) Then
          If ai < argCount Then
            SbAppend(ByRef sb, args(ai))
            ai = ai + 1
          End If
          i = i + 2
        Else
          SbAppendChar(ByRef sb, c)
          i = i + 1
        End If
      End If
    End If
  End While
  Return SbFinish(ByRef sb)
End Function
Public Function StrFmt1(ByRef a As Arena, fmt, a1 As Pointer) As Pointer
  Dim args(1) As Pointer = (a1)
  Return StrFmtArgs(ByRef a, fmt, args, 1)
End Function
Public Function StrFmt2(ByRef a As Arena, fmt, a1, a2 As Pointer) As Pointer
  Dim args(2) As Pointer = (a1, a2)
  Return StrFmtArgs(ByRef a, fmt, args, 2)
End Function
Public Function StrFmt3(ByRef a As Arena, fmt, a1, a2, a3 As Pointer) As Pointer
  Dim args(3) As Pointer = (a1, a2, a3)
  Return StrFmtArgs(ByRef a, fmt, args, 3)
End Function
