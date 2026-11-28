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
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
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
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf(" = ")
    PrExpr(g_nodes(id).left)
    Printf("\n")
    Return
  End If
  If k = NdFieldAssign Then
    PrExpr(g_nodes(id).left)
    Printf(".")
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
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
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\"\n")
    Return
  End If
  If k = NdLabel Then
    Printf("Label ")
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\n")
    Return
  End If
  If k = NdGoTo Then
    Printf("GoTo ")
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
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
    PrSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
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
Public Sub PrintProgramAst(progRoot As Integer)
  Dim defStart = g_nodes(progRoot).firstChild, defCount = g_nodes(progRoot).childCount, i = 0 As Integer
  While i < defCount Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    PrDesc(d)
    If dk = NdEnumDef Then
      Printf("Enum ")
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf("\n")
      Dim j As Integer = 0
      While j < g_nodes(d).childCount Do
        Dim m As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  ")
        PrSlice(g_nodes(m).intVal, g_nodes(m).lenVal)
        Printf(" = %d\n", g_nodes(m).op)
        j = j + 1
      End While
      Printf("End Enum\n\n")
    End If
    If dk = NdUnionDef Then
      Printf("Union ")
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("\n")
      For j = 0 To g_nodes(d).childCount - 1 Do
        Dim v As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  Case ")
        PrSlice(g_nodes(v).intVal, g_nodes(v).lenVal)
        If g_nodes(v).childCount > 0 Then
          Printf("(")
          For pi = 0 To g_nodes(v).childCount - 1 Do
            If pi > 0 Then
              Printf(", ")
            End If
            Dim fp As Integer = g_kids(g_nodes(v).firstChild + pi)
            PrSlice(g_nodes(fp).intVal, g_nodes(fp).lenVal)
            Printf(" As ")
            PrTypeGen(g_nodes(fp).tyKind, g_nodes(fp).tyInnerKind, g_nodes(fp).tyArrLen, g_nodes(fp).tyNamePos, g_nodes(fp).tyNameLen, g_nodes(fp).tyArgStart, g_nodes(fp).tyArgCount)
          End For
          Printf(")")
        End If
        Printf("\n")
      End For
      Printf("End Union\n\n")
    End If
    If dk = NdStructDef Then
      Printf("Structure ")
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("\n")
      Dim j As Integer = 0
      While j < g_nodes(d).childCount Do
        Dim f As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  Dim ")
        PrSlice(g_nodes(f).intVal, g_nodes(f).lenVal)
        Printf(" As ")
        PrTypeGen(g_nodes(f).tyKind, g_nodes(f).tyInnerKind, g_nodes(f).tyArrLen, g_nodes(f).tyNamePos, g_nodes(f).tyNameLen, g_nodes(f).tyArgStart, g_nodes(f).tyArgCount)
        Printf("\n")
        j = j + 1
      End While
      Printf("End Structure\n\n")
    End If
    If dk = NdGlobalVar Then
      If g_nodes(d).op = 1 Then
        Printf("Public ")
      Else
        If g_nodes(d).op = 2 Then
          Printf("Private ")
        End If
      End If
      If g_nodes(d).flags = 1 Then
        Printf("Volatile ")
      End If
      Printf("Static ")
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf(" As ")
      PrTypeGen(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, g_nodes(d).tyArrLen, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen, g_nodes(d).tyArgStart, g_nodes(d).tyArgCount)
      If g_nodes(d).right >= 0 Then
        Printf(" At ")
        PrExpr(g_nodes(d).right)
      End If
      If g_nodes(d).left >= 0 Then
        Printf(" = ")
        PrExpr(g_nodes(d).left)
      End If
      Printf("\n\n")
    End If
    If dk = NdExternDecl Then
      Printf("Declare ")
      If g_nodes(d).tyKind = TyNothing Then
        Printf("Sub ")
      Else
        Printf("Function ")
      End If
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf("(")
      Dim j As Integer = 0
      While j < g_nodes(d).extraCount Do
        If j > 0 Then
          Printf(", ")
        End If
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        If g_nodes(pn).op = 1 Then
          Printf("ByRef ")
        End If
        PrSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
        Printf(" As ")
        PrTypeGen(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen, g_nodes(pn).tyArgStart, g_nodes(pn).tyArgCount)
        j = j + 1
      End While
      If g_nodes(d).op = 1 Then
        If g_nodes(d).extraCount > 0 Then
          Printf(", ...")
        Else
          Printf("...")
        End If
      End If
      Printf(")")
      If g_nodes(d).tyKind <> TyNothing Then
        Printf(" As ")
        PrTypeGen(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen, g_nodes(d).tyArgStart, g_nodes(d).tyArgCount)
      End If
      Printf("\n\n")
    End If
    If dk = NdFuncDef Then
      If g_nodes(d).op = 1 Then
        Printf("Public ")
      Else
        If g_nodes(d).op = 2 Then
          Printf("Private ")
        End If
      End If
      If g_nodes(d).flags = 1 Then
        Printf("Async ")
      End If
      If g_nodes(d).tyKind = TyNothing Then
        Printf("Sub ")
      Else
        Printf("Function ")
      End If
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("(")
      Dim j As Integer = 0
      While j < g_nodes(d).extraCount Do
        If j > 0 Then
          Printf(", ")
        End If
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        If g_nodes(pn).op = 1 Then
          Printf("ByRef ")
        End If
        PrSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
        Printf(" As ")
        PrTypeGen(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen, g_nodes(pn).tyArgStart, g_nodes(pn).tyArgCount)
        j = j + 1
      End While
      Printf(")")
      If g_nodes(d).tyKind <> TyNothing Then
        Printf(" As ")
        PrTypeGen(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen, g_nodes(d).tyArgStart, g_nodes(d).tyArgCount)
      End If
      Printf("\n")
      j = 0
      While j < g_nodes(d).childCount Do
        PrStmt(g_kids(g_nodes(d).firstChild + j), 1)
        j = j + 1
      End While
      If g_nodes(d).tyKind = TyNothing Then
        Printf("End Sub\n\n")
      Else
        Printf("End Function\n\n")
      End If
    End If
    If dk = NdOpDef Then
      If g_nodes(d).op = 1 Then
        Printf("Public ")
      Else
        If g_nodes(d).op = 2 Then
          Printf("Private ")
        End If
      End If
      Printf("Operator ")
      PrOp(g_nodes(d).intVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("(")
      For j = 0 To g_nodes(d).extraCount - 1 Do
        If j > 0 Then
          Printf(", ")
        End If
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        PrSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
        Printf(" As ")
        PrTypeGen(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen, g_nodes(pn).tyArgStart, g_nodes(pn).tyArgCount)
      End For
      Printf(") As ")
      PrTypeGen(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen, g_nodes(d).tyArgStart, g_nodes(d).tyArgCount)
      Printf("\n")
      For j = 0 To g_nodes(d).childCount - 1 Do
        PrStmt(g_kids(g_nodes(d).firstChild + j), 1)
      End For
      Printf("End Operator\n\n")
    End If
    If dk = NdTestDef Then
      Printf("Test \"")
      PrSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf("\"\n")
      For j = 0 To g_nodes(d).childCount - 1 Do
        PrStmt(g_kids(g_nodes(d).firstChild + j), 1)
      End For
      Printf("End Test\n\n")
    End If
    i = i + 1
  End While
End Sub
