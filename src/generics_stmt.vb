Public Function GmProcessStmt(srcId, doClone As Integer) As Integer
  If srcId < 0 Then
    Return -1
  End If
  Dim id As Integer = srcId
  If doClone = 1 Then
    id = GmCopyNode(srcId)
  End If
  Dim k As Integer = g_nodes(id).kind

  If (k = NdLabel) Or (k = NdGoTo) Or (k = NdBreak) Or (k = NdContinue) Then
    Return id
  End If

  If k = NdDefer Then
    Dim savedLocals As Integer = gm_localCount
    Dim dCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To dCnt - 1 Do
        gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).firstChild + i), 1)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To dCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To dCnt - 1 Do
        g_kids(g_nodes(id).firstChild + i) = GmProcessStmt(g_kids(g_nodes(id).firstChild + i), 0)
      End For
    End If
    gm_localCount = savedLocals
    Return id
  End If

  If (k = NdDim) Or (k = NdStaticDim) Then
    Dim declTy As GmType = GmApplyResolvedType(id)
    If g_nodes(id).left >= 0 Then
      Dim initTy As GmType
      g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef initTy)
    End If
    If g_nodes(id).right >= 0 Then
      Dim atTy As GmType
      g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef atTy)
    End If
    gm_locals(gm_localCount) = GmLocalSym With ( namePos = g_nodes(id).intVal, nameLen = g_nodes(id).lenVal, ty = declTy )
    gm_localCount = gm_localCount + 1
    Return id
  End If

  If (k = NdAssign) Or (k = NdExprStmt) Or (k = NdReturn) Then
    If g_nodes(id).left >= 0 Then
      Dim eTy As GmType
      g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef eTy)
    End If
    Return id
  End If

  If (k = NdFieldAssign) Or (k = NdAssert) Then
    Dim t1 = GmMakePrim(TyInt), t2 = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef t1)
    If g_nodes(id).right >= 0 Then
      g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef t2)
    End If
    Return id
  End If

  If k = NdIndexAssign Then
    Dim t1 = GmMakePrim(TyInt), t2 = GmMakePrim(TyInt), t3 = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef t1)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef t2)
    g_nodes(id).third = GmProcessExpr(g_nodes(id).third, doClone, ByRef t3)
    Return id
  End If

  If k = NdIf Then
    Dim cTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef cTy)
    Dim savedLocals As Integer = gm_localCount
    Dim tCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To tCnt - 1 Do
        gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).firstChild + i), 1)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To tCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To tCnt - 1 Do
        g_kids(g_nodes(id).firstChild + i) = GmProcessStmt(g_kids(g_nodes(id).firstChild + i), 0)
      End For
    End If
    gm_localCount = savedLocals

    Dim eCnt As Integer = g_nodes(id).extraCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To eCnt - 1 Do
        gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).extraStart + i), 1)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).extraStart = g_kidCount
      For i = 0 To eCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To eCnt - 1 Do
        g_kids(g_nodes(id).extraStart + i) = GmProcessStmt(g_kids(g_nodes(id).extraStart + i), 0)
      End For
    End If
    gm_localCount = savedLocals
    Return id
  End If

  If k = NdWhile Then
    Dim cTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef cTy)
    Dim savedLocals As Integer = gm_localCount
    Dim bCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To bCnt - 1 Do
        gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).firstChild + i), 1)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To bCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To bCnt - 1 Do
        g_kids(g_nodes(id).firstChild + i) = GmProcessStmt(g_kids(g_nodes(id).firstChild + i), 0)
      End For
    End If
    gm_localCount = savedLocals
    Return id
  End If

  If k = NdFor Then
    Dim sTy = GmMakePrim(TyInt), eTy = GmMakePrim(TyInt) As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef sTy)
    g_nodes(id).right = GmProcessExpr(g_nodes(id).right, doClone, ByRef eTy)
    Dim savedLocals As Integer = gm_localCount
    gm_locals(gm_localCount) = GmLocalSym With ( namePos = g_nodes(id).intVal, nameLen = g_nodes(id).lenVal, ty = GmMakePrim(TyInt) )
    gm_localCount = gm_localCount + 1
    Dim bCnt As Integer = g_nodes(id).childCount
    If doClone = 1 Then
      Dim sp As Integer = gm_kidSp
      For i = 0 To bCnt - 1 Do
        gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).firstChild + i), 1)
        gm_kidSp = gm_kidSp + 1
      End For
      g_nodes(id).firstChild = g_kidCount
      For i = 0 To bCnt - 1 Do
        PushKid(gm_kidStack(sp + i))
      End For
      gm_kidSp = sp
    Else
      For i = 0 To bCnt - 1 Do
        g_kids(g_nodes(id).firstChild + i) = GmProcessStmt(g_kids(g_nodes(id).firstChild + i), 0)
      End For
    End If
    gm_localCount = savedLocals
    Return id
  End If

  If k = NdWith Then
    Dim tgtTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef tgtTy)
    If gm_withDepth < 64 Then
      gm_withTys(gm_withDepth) = tgtTy
      gm_withDepth = gm_withDepth + 1
      Dim savedLocals As Integer = gm_localCount
      Dim bCnt As Integer = g_nodes(id).childCount
      If doClone = 1 Then
        Dim sp As Integer = gm_kidSp
        For i = 0 To bCnt - 1 Do
          gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcId).firstChild + i), 1)
          gm_kidSp = gm_kidSp + 1
        End For
        g_nodes(id).firstChild = g_kidCount
        For i = 0 To bCnt - 1 Do
          PushKid(gm_kidStack(sp + i))
        End For
        gm_kidSp = sp
      Else
        For i = 0 To bCnt - 1 Do
          g_kids(g_nodes(id).firstChild + i) = GmProcessStmt(g_kids(g_nodes(id).firstChild + i), 0)
        End For
      End If
      gm_localCount = savedLocals
      gm_withDepth = gm_withDepth - 1
    End If
    Return id
  End If

  If k = NdMatch Then
    Dim sTy As GmType
    g_nodes(id).left = GmProcessExpr(g_nodes(id).left, doClone, ByRef sTy)
    Dim uIdx As Integer = -1
    If (sTy.arrLen = 0) And (sTy.kind = TyUnion) Then
      uIdx = GmFindConcreteUnion(sTy.namePos, sTy.nameLen)
    End If
    Dim armCnt As Integer = g_nodes(id).childCount
    Dim spArms As Integer = gm_kidSp
    For ai = 0 To armCnt - 1 Do
      Dim srcArm As Integer = g_kids(g_nodes(srcId).firstChild + ai)
      Dim armId As Integer = srcArm
      If doClone = 1 Then
        armId = GmCopyNode(srcArm)
      End If
      Dim savedLocals As Integer = gm_localCount
      ' Pattern values
      Dim vCnt As Integer = g_nodes(armId).extraCount
      If doClone = 1 Then
        Dim spV As Integer = gm_kidSp
        For vi = 0 To vCnt - 1 Do
          Dim srcPe As Integer = g_kids(g_nodes(srcArm).extraStart + vi)
          If uIdx >= 0 Then
            Dim doBind As Integer = 0
            If vCnt = 1 Then
              doBind = 1
            End If
            gm_kidStack(gm_kidSp) = GmProcessUnionPattern(srcPe, 1, uIdx, doBind)
          Else
            Dim pTy As GmType
            gm_kidStack(gm_kidSp) = GmProcessExpr(srcPe, 1, ByRef pTy)
          End If
          gm_kidSp = gm_kidSp + 1
        End For
        g_nodes(armId).extraStart = g_kidCount
        For vi = 0 To vCnt - 1 Do
          PushKid(gm_kidStack(spV + vi))
        End For
        gm_kidSp = spV
      Else
        For vi = 0 To vCnt - 1 Do
          Dim srcPe As Integer = g_kids(g_nodes(armId).extraStart + vi)
          If uIdx >= 0 Then
            Dim doBind As Integer = 0
            If vCnt = 1 Then
              doBind = 1
            End If
            g_kids(g_nodes(armId).extraStart + vi) = GmProcessUnionPattern(srcPe, 0, uIdx, doBind)
          Else
            Dim pTy As GmType
            g_kids(g_nodes(armId).extraStart + vi) = GmProcessExpr(srcPe, 0, ByRef pTy)
          End If
        End For
      End If
      ' Guard
      If g_nodes(armId).left >= 0 Then
        Dim gTy As GmType
        g_nodes(armId).left = GmProcessExpr(g_nodes(armId).left, doClone, ByRef gTy)
      End If
      ' Body
      Dim bCnt As Integer = g_nodes(armId).childCount
      If doClone = 1 Then
        Dim spB As Integer = gm_kidSp
        For bi = 0 To bCnt - 1 Do
          gm_kidStack(gm_kidSp) = GmProcessStmt(g_kids(g_nodes(srcArm).firstChild + bi), 1)
          gm_kidSp = gm_kidSp + 1
        End For
        g_nodes(armId).firstChild = g_kidCount
        For bi = 0 To bCnt - 1 Do
          PushKid(gm_kidStack(spB + bi))
        End For
        gm_kidSp = spB
        gm_kidStack(gm_kidSp) = armId
        gm_kidSp = gm_kidSp + 1
      Else
        For bi = 0 To bCnt - 1 Do
          g_kids(g_nodes(armId).firstChild + bi) = GmProcessStmt(g_kids(g_nodes(armId).firstChild + bi), 0)
        End For
      End If
      gm_localCount = savedLocals
    End For
    If doClone = 1 Then
      g_nodes(id).firstChild = g_kidCount
      For ai = 0 To armCnt - 1 Do
        PushKid(gm_kidStack(spArms + ai))
      End For
      gm_kidSp = spArms
    End If
    Return id
  End If

  Return id
End Function
Public Sub GmValidateGenParams(gStart, gCount, ownerPos, ownerLen As Integer)
  For i = 0 To gCount - 1 Do
    Dim tp1 As Integer = g_kids(gStart + i)
    For j = 0 To i - 1 Do
      Dim tp2 As Integer = g_kids(gStart + j)
      If SlicesEqual(g_nodes(tp1).tyNamePos, g_nodes(tp1).tyNameLen, g_nodes(tp2).tyNamePos, g_nodes(tp2).tyNameLen) Then
        Printf("Generic Error: Duplicate type parameter '")
        GmPrintSlice(g_nodes(tp1).tyNamePos, g_nodes(tp1).tyNameLen)
        If ownerLen > 0 Then
          Printf("' in '")
          GmPrintSlice(ownerPos, ownerLen)
          Printf("'\n")
        Else
          Printf("'\n")
        End If
        gm_errCount = gm_errCount + 1
      End If
    End For
  End For
End Sub
