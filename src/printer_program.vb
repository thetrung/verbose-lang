Public Sub PrintProgramAst(progRoot As Integer)
  Dim defStart = g_nodes(progRoot).firstChild, defCount = g_nodes(progRoot).childCount, i = 0 As Integer
  While i < defCount Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    PrDesc(d)
    If dk = NdEnumDef Then
      Printf("Enum ")
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf("\n")
      Dim j As Integer = 0
      While j < g_nodes(d).childCount Do
        Dim m As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  ")
        PrintSlice(g_nodes(m).intVal, g_nodes(m).lenVal)
        Printf(" = %d\n", g_nodes(m).op)
        j = j + 1
      End While
      Printf("End Enum\n\n")
    End If
    If dk = NdUnionDef Then
      Printf("Union ")
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("\n")
      For j = 0 To g_nodes(d).childCount - 1 Do
        Dim v As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  Case ")
        PrintSlice(g_nodes(v).intVal, g_nodes(v).lenVal)
        If g_nodes(v).childCount > 0 Then
          Printf("(")
          For pi = 0 To g_nodes(v).childCount - 1 Do
            If pi > 0 Then
              Printf(", ")
            End If
            Dim fp As Integer = g_kids(g_nodes(v).firstChild + pi)
            PrintSlice(g_nodes(fp).intVal, g_nodes(fp).lenVal)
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
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      PrGenParams(g_nodes(d).genStart, g_nodes(d).genCount)
      Printf("\n")
      Dim j As Integer = 0
      While j < g_nodes(d).childCount Do
        Dim f As Integer = g_kids(g_nodes(d).firstChild + j)
        Printf("  Dim ")
        PrintSlice(g_nodes(f).intVal, g_nodes(f).lenVal)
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
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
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
      If g_nodes(d).flags = 1 Then
        Printf("@not-tail-call ")
      End If
      If g_nodes(d).tyKind = TyNothing Then
        Printf("Sub ")
      Else
        Printf("Function ")
      End If
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      If g_nodes(d).aliasLen > 0 Then
        Printf(" Alias \"")
        PrintSlice(g_nodes(d).aliasPos, g_nodes(d).aliasLen)
        Printf("\"")
      End If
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
        PrintSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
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
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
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
        PrintSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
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
        PrintSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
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
      PrintSlice(g_nodes(d).intVal, g_nodes(d).lenVal)
      Printf("\"\n")
      For j = 0 To g_nodes(d).childCount - 1 Do
        PrStmt(g_kids(g_nodes(d).firstChild + j), 1)
      End For
      Printf("End Test\n\n")
    End If
    i = i + 1
  End While
End Sub
