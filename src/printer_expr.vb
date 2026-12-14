Public Sub PrIndent(depth As Integer)
  For i = 0 To depth - 1 Do
    Printf("  ")
  End For
End Sub
Public Sub PrDesc(node As Integer)
  If g_nodes(node).descLen > 0 Then
    Printf("Description \"")
    PrintSlice(g_nodes(node).descPos, g_nodes(node).descLen)
    Printf("\"\n")
  End If
End Sub
Public Sub PrGenParams(gStart, gCount As Integer)
  If gCount <= 0 Then
    Return
  End If
  Printf("(Of ")
  For i = 0 To gCount - 1 Do
    If i > 0 Then
      Printf(", ")
    End If
    Dim tp As Integer = g_kids(gStart + i)
    PrintSlice(g_nodes(tp).tyNamePos, g_nodes(tp).tyNameLen)
  End For
  Printf(")")
End Sub
Public Sub PrGenArgs(taStart, taCount As Integer)
  If taCount <= 0 Then
    Return
  End If
  Printf("(Of ")
  For i = 0 To taCount - 1 Do
    If i > 0 Then
      Printf(", ")
    End If
    Dim tr As Integer = g_kids(taStart + i)
    PrTypeGen(g_nodes(tr).tyKind, g_nodes(tr).tyInnerKind, 0, g_nodes(tr).tyNamePos, g_nodes(tr).tyNameLen, g_nodes(tr).tyArgStart, g_nodes(tr).tyArgCount)
  End For
  Printf(")")
End Sub
Public Sub PrTypeGen(tk, innerKind, arrLen, nPos, nLen, taStart, taCount As Integer)
  Match tk With
    Case TyNothing Then Printf("Nothing")
    Case TyInt Then Printf("Integer")
    Case TyByte Then Printf("Byte")
    Case TyShort Then Printf("Short")
    Case TyLong Then Printf("Long")
    Case TyUByte Then Printf("UByte")
    Case TyUShort Then Printf("UShort")
    Case TyUInt Then Printf("UInt")
    Case TyULong Then Printf("ULong")
    Case TySingle Then Printf("Single")
    Case TyDouble Then Printf("Double")
    Case TyBoolean Then Printf("Boolean")
    Case TyPointer Then Printf("Pointer")
    Case TyArena Then Printf("Arena")
    Case TyTask Then
      If innerKind = TyNothing Then
        Printf("Task")
      Else
        Printf("Task(")
        PrTypeGen(innerKind, TyNothing, 0, nPos, nLen, taStart, taCount)
        Printf(")")
      End If
    Case TyStruct, TyEnum, TyUnion Then
      PrintSlice(nPos, nLen)
      PrGenArgs(taStart, taCount)
    Case TyFuncPtr Then
      If (nPos >= 0) And (g_nodes(nPos).kind = NdFuncPtrType) Then
        Dim isSub As Integer = g_nodes(nPos).op
        If isSub = 1 Then
          Printf("SubPtr(")
        Else
          Printf("FuncPtr(")
        End If
        For fi = 0 To g_nodes(nPos).childCount - 1 Do
          If fi > 0 Then
            Printf(", ")
          End If
          Dim pn As Integer = g_kids(g_nodes(nPos).firstChild + fi)
          If g_nodes(pn).op = 1 Then
            Printf("ByRef ")
          End If
          If g_nodes(pn).lenVal > 0 Then
            PrintSlice(g_nodes(pn).intVal, g_nodes(pn).lenVal)
            Printf(" As ")
          End If
          PrTypeGen(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen, g_nodes(pn).tyArgStart, g_nodes(pn).tyArgCount)
        End For
        Printf(")")
        If (isSub = 0) And (g_nodes(nPos).left >= 0) Then
          Dim rn As Integer = g_nodes(nPos).left
          Printf(" As ")
          PrTypeGen(g_nodes(rn).tyKind, g_nodes(rn).tyInnerKind, 0, g_nodes(rn).tyNamePos, g_nodes(rn).tyNameLen, g_nodes(rn).tyArgStart, g_nodes(rn).tyArgCount)
        End If
      Else
        Printf("FuncPtr")
      End If
    Case _ Then Printf("Unknown")
  End Match
  Match With
    Case arrLen > 0 Then Printf("(%d)", arrLen)
    Case arrLen = -1 Then Printf("()")
  End Match
End Sub
Public Sub PrTypeEx(tk, innerKind, arrLen, nPos, nLen As Integer)
  PrTypeGen(tk, innerKind, arrLen, nPos, nLen, 0, 0)
End Sub
Public Sub PrType(tk, arrLen, nPos, nLen As Integer)
  PrTypeEx(tk, TyNothing, arrLen, nPos, nLen)
End Sub
Public Sub PrOp(op As Integer)
  Match op With
    Case TkPlus Then Printf("+")
    Case TkMinus Then Printf("-")
    Case TkStar Then Printf("*")
    Case TkSlash Then Printf("/")
    Case TkAmp Then Printf("&")
    Case TkMod Then Printf("Mod")
    Case TkAnd Then Printf("And")
    Case TkOr Then Printf("Or")
    Case TkXor Then Printf("Xor")
    Case TkShl Then Printf("Shl")
    Case TkShr Then Printf("Shr")
    Case TkEq Then Printf("=")
    Case TkNeq Then Printf("<>")
    Case TkLt Then Printf("<")
    Case TkGt Then Printf(">")
    Case TkLe Then Printf("<=")
    Case TkGe Then Printf(">=")
    Case TkNot Then Printf("Not")
    Case _ Then Printf("op(%d)", op)
  End Match
End Sub
Public Sub PrExpr(id As Integer)
  If id < 0 Then
    Return
  End If
  Dim k As Integer = g_nodes(id).kind
  If k = NdIntLit Then
    Printf("%lld", g_nodes(id).longVal)
    Return
  End If
  If k = NdFloatLit Then
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Return
  End If
  If k = NdBoolLit Then
    If g_nodes(id).op <> 0 Then
      Printf("True")
    Else
      Printf("False")
    End If
    Return
  End If
  If k = NdStrLit Then
    Printf("\"")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("\"")
    Return
  End If
  If k = NdStrInterp Then
    Printf("$\"")
    For ii = 0 To g_nodes(id).childCount - 1 Do
      Dim ch As Integer = g_kids(g_nodes(id).firstChild + ii)
      If g_nodes(ch).kind = NdStrLit Then
        PrintSlice(g_nodes(ch).intVal, g_nodes(ch).lenVal)
      Else
        Printf("{")
        PrExpr(ch)
        Printf("}")
      End If
    End For
    Printf("\"")
    Return
  End If
  If k = NdVar Then
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    PrGenArgs(g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Return
  End If
  If k = NdWithTarget Then
    Return
  End If
  If k = NdNeg Then
    Printf("(-")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdNot Then
    Printf("(Not ")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdBinOp Then
    Printf("(")
    PrExpr(g_nodes(id).left)
    Printf(" ")
    PrOp(g_nodes(id).op)
    Printf(" ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdFieldAccess Then
    PrExpr(g_nodes(id).left)
    Printf(".")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Return
  End If
  If k = NdIndexAccess Then
    PrExpr(g_nodes(id).left)
    Printf("(")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdSizeOf Then
    Printf("SizeOf(")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(")")
    Return
  End If
  If k = NdHeapAlloc Then
    Printf("HeapAlloc(")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(", ")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdHeapRealloc Then
    Printf("HeapRealloc(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(", ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdVolatileLoad Then
    Printf("VolatileLoad(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(")")
    Return
  End If
  If k = NdVolatileStore Then
    Printf("VolatileStore(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(", ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdAddressOf Then
    Printf("AddressOf(")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdPtrRead Then
    Printf("PtrRead(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(")")
    Return
  End If
  If k = NdPtrWrite Then
    Printf("PtrWrite(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(", ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdPtrAdd Then
    Printf("PtrAdd(")
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdAtomic Then
    Dim aop As Integer = g_nodes(id).op
    Match aop With
      Case 0 Then Printf("AtomicLoad(")
      Case 1 Then Printf("AtomicStore(")
      Case 2 Then Printf("AtomicAdd(")
      Case 3 Then Printf("AtomicSub(")
      Case 4 Then Printf("AtomicExchange(")
      Case 5 Then Printf("AtomicCas(")
      Case 6 Then
        Printf("AtomicFence()")
        Return
    End Match
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    If g_nodes(id).right >= 0 Then
      Printf(", ")
      PrExpr(g_nodes(id).right)
    End If
    If g_nodes(id).third >= 0 Then
      Printf(", ")
      PrExpr(g_nodes(id).third)
    End If
    Printf(")")
    Return
  End If
  If k = NdCast Then
    PrType(g_nodes(id).tyKind, 0, 0, 0)
    Printf("(")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdAwait Then
    Printf("(Await ")
    PrExpr(g_nodes(id).left)
    Printf(")")
    Return
  End If
  If k = NdArenaAlloc Then
    Printf("ArenaAlloc(")
    If g_nodes(id).op = 1 Then
      Printf("ByRef ")
    End If
    PrExpr(g_nodes(id).left)
    Printf(", ")
    PrTypeGen(g_nodes(id).tyKind, g_nodes(id).tyInnerKind, 0, g_nodes(id).tyNamePos, g_nodes(id).tyNameLen, g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(", ")
    PrExpr(g_nodes(id).right)
    Printf(")")
    Return
  End If
  If k = NdStructInit Then
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    PrGenArgs(g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf(" With ( ")
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      If i > 0 Then
        Printf(", ")
      End If
      Dim fi As Integer = g_kids(g_nodes(id).firstChild + i)
      PrintSlice(g_nodes(fi).intVal, g_nodes(fi).lenVal)
      Printf(" = ")
      PrExpr(g_nodes(fi).left)
      i = i + 1
    End While
    Printf(" )")
    Return
  End If
  If k = NdArrayLit Then
    Printf("(")
    Dim i As Integer = 0
    While i < g_nodes(id).childCount Do
      If i > 0 Then
        Printf(", ")
      End If
      PrExpr(g_kids(g_nodes(id).firstChild + i))
      i = i + 1
    End While
    Printf(")")
    Return
  End If
  If k = NdUnionInit Then
    PrExpr(g_nodes(id).left)
    Printf(".")
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    Printf("(")
    For i = 0 To g_nodes(id).childCount - 1 Do
      If i > 0 Then
        Printf(", ")
      End If
      PrExpr(g_kids(g_nodes(id).firstChild + i))
    End For
    Printf(")")
    Return
  End If
  If k = NdIndirectCall Then
    PrExpr(g_nodes(id).left)
    Printf("(")
    For i = 0 To g_nodes(id).childCount - 1 Do
      If i > 0 Then
        Printf(", ")
      End If
      Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
      If g_nodes(aNode).op = 1 Then
        Printf("ByRef ")
      End If
      PrExpr(g_nodes(aNode).left)
    End For
    Printf(")")
    Return
  End If
  If k = NdCall Then
    PrintSlice(g_nodes(id).intVal, g_nodes(id).lenVal)
    PrGenArgs(g_nodes(id).tyArgStart, g_nodes(id).tyArgCount)
    Printf("(")
    For i = 0 To g_nodes(id).childCount - 1 Do
      If i > 0 Then
        Printf(", ")
      End If
      Dim aNode As Integer = g_kids(g_nodes(id).firstChild + i)
      If g_nodes(aNode).op = 1 Then
        Printf("ByRef ")
      End If
      PrExpr(g_nodes(aNode).left)
    End For
    Printf(")")
    Return
  End If
End Sub
