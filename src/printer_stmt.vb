Public Sub PrStmt(id, depth As Integer)
  Dim k As Integer = g_nodes(id).kind
  PrIndent(depth)
  If (k = NdDim) Or (k = NdStaticDim) Then
    PrDesc(id)
    If g_nodes(id).flags = 1 Then
      Printf("Volatile ")
    End If
    If k = NdStaticDim Then
      Printf("Static ")
    Else
      Printf("Dim ")
    End If
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf(" As ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, g_nodes(id).tyArrLen, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    If g_nodes(id).right >= 0 Then
      Printf(" At ")
      PrExpr(g_nodes(id).right)
    End If
    If g_nodes(id).left >= 0 Then
      Printf(" = ")
      PrExpr(g_nodes(id).left)
    End If
    Printf("\n")
    Return
  End If
  If k = NdAssign Then
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf(" = ")
    PrExpr(g_nodes(id).left)
    Printf("\n")
    Return
  End If
  If k = NdFieldAssign Then
    PrExpr(g_nodes(id).left)
    Printf(".")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf(" = ")
    PrExpr(g_nodes(id).right)
    Printf("\n")
    Return
  End If
  If k = NdIndexAssign Then
    PrExpr(g_nodes(id).left)
    Printf("(")
    PrExpr(g_nodes(id).right)
    Printf(") = ")
    PrExpr(g_nodes(id).third)
    Printf("\n")
    Return
  End If
  If k = NdExprStmt Then
    PrExpr(g_nodes(id).left)
    Printf("\n")
    Return
  End If
  If k = NdReturn Then
    Printf("Return")
    If g_nodes(id).left >= 0 Then
      Printf(" ")
      PrExpr(g_nodes(id).left)
    End If
    Printf("\n")
    Return
  End If
  If k = NdDescription Then
    Printf("Description \"")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\"\n")
    Return
  End If
  If k = NdLabel Then
    Printf("Label ")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\n")
    Return
  End If
  If k = NdGoTo Then
    Printf("GoTo ")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\n")
    Return
  End If
  If k = NdBreak Then
    Printf("Break\n")
    Return
  End If
  If k = NdContinue Then
    Printf("Continue\n")
    Return
  End If
  If k = NdDefer Then
    If (g_nodes(id).op = 1) And (g_nodes(id).childCount = 1) Then
      Printf("Defer ")
      PrStmt(g_kids(g_nodes(id).firstChild), 0)
    Else
      Printf("Defer\n")
      For di = 0 To g_nodes(id).childCount - 1 Do
        PrStmt(g_kids(g_nodes(id).firstChild + di), depth + 1)
      End For
      PrIndent(depth)
      Printf("End Defer\n")
    End If
    Return
  End If
  If k = NdAssert Then
    Printf("Assert ")
    PrExpr(g_nodes(id).left)
    If g_nodes(id).right >= 0 Then
      Printf(", ")
      PrExpr(g_nodes(id).right)
    End If
    Printf("\n")
    Return
  End If
  If k = NdIf Then
    Printf("If ")
    PrExpr(g_nodes(id).left)
    Printf(" Then\n")
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      PrStmt(g_kids(g_nodes(id).firstChild + i), depth + 1)
      i = i + 1
    End While
    If g_nodes(id).extraCount > 0 Then
      PrIndent(depth)
      Printf("Else\n")
      i = 0
      While i < g_nodes(id).extraCount Do
        PrStmt(g_kids(g_nodes(id).extraStart + i), depth + 1)
        i = i + 1
      End While
    End If
    PrIndent(depth)
    Printf("End If\n")
    Return
  End If
  If k = NdWhile Then
    Printf("While ")
    PrExpr(g_nodes(id).left)
    Printf(" Do\n")
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      PrStmt(g_kids(g_nodes(id).firstChild + i), depth + 1)
      i = i + 1
    End While
    PrIndent(depth)
    Printf("End While\n")
    Return
  End If
  If k = NdFor Then
    Printf("For ")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf(" = ")
    PrExpr(g_nodes(id).left)
    Printf(" To ")
    PrExpr(g_nodes(id).right)
    Printf(" Do\n")
    For i = 0 To g_nodes(id).childCount - 1 Do
      PrStmt(g_kids(g_nodes(id).firstChild + i), depth + 1)
    End For
    PrIndent(depth)
    Printf("End For\n")
    Return
  End If
  If k = NdWith Then
    Printf("With ")
    PrExpr(g_nodes(id).left)
    Printf("\n")
    For wi = 0 To g_nodes(id).childCount - 1 Do
      PrStmt(g_kids(g_nodes(id).firstChild + wi), depth + 1)
    End For
    PrIndent(depth)
    Printf("End With\n")
    Return
  End If
  If k = NdMatch Then
    If g_nodes(id).op = 1 Then
      Printf("Match With\n")
    Else
      Printf("Match ")
      PrExpr(g_nodes(id).left)
      Printf(" With\n")
    End If
    For bi = 0 To g_nodes(id).childCount - 1 Do
      Dim arm As Integer = g_kids(g_nodes(id).firstChild + bi)
      PrIndent(depth + 1)
      If g_nodes(arm).op = 1 Then
        Printf("Case _")
      Else
        Printf("Case ")
        For vi = 0 To g_nodes(arm).extraCount - 1 Do
          If vi > 0 Then
            Printf(", ")
          End If
          PrExpr(g_kids(g_nodes(arm).extraStart + vi))
        End For
      End If
      If g_nodes(arm).left >= 0 Then
        Printf(" When ")
        PrExpr(g_nodes(arm).left)
      End If
      Printf(" Then\n")
      For si = 0 To g_nodes(arm).childCount - 1 Do
        PrStmt(g_kids(g_nodes(arm).firstChild + si), depth + 2)
      End For
    End For
    PrIndent(depth)
    Printf("End Match\n")
    Return
  End If
End Sub
