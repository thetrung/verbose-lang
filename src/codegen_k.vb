Public Sub CgEmitStmt2(id As Integer)
  Dim k As Integer = g_nodes(id).kind
  If k = NdMatch Then
    Dim isCondMatch As Boolean = (g_nodes(id).op = 1)
    Dim tTy As TypeInfo
    Dim tReg As Integer = 0
    If Not isCondMatch Then
      tReg = CgEmitExpr(g_nodes(id).left, ByRef tTy)
    End If

    ' Tagged Union Match lowering (tag check + payload destructuring bindings + optional When guard)
    If (Not isCondMatch) And (tTy.arrLen = 0) And (tTy.kind = TyUnion) And (tTy.typeIdx >= 0) Then
      Dim uIdx As Integer = tTy.typeIdx
      Dim tagPtr As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", tagPtr)
      CgEmitLlvmType(tTy)
      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 0\n", tReg)
      Dim tagReg As Integer = CgNextReg()
      fprintf(cg_out, "  %%r%d = load i32, ptr %%r%d, align 4\n", tagReg, tagPtr)

      Dim lExit As Integer = CgNextLbl()
      Dim anyFalls As Boolean = False
      Dim hasUncondWild As Boolean = False
      Dim brStart As Integer = g_nodes(id).firstChild
      Dim brCount As Integer = g_nodes(id).childCount
      Dim bi As Integer = 0
      While (bi < brCount) And (Not hasUncondWild) Do
        Dim arm As Integer = g_kids(brStart + bi)
        Dim isWild As Boolean = (g_nodes(arm).op = 1)
        Dim guardNode As Integer = g_nodes(arm).left
        Dim lBody As Integer = CgNextLbl()
        Dim lNext As Integer = CgNextLbl()
        Dim savedB As Integer = cg_localCount

        If isWild And (guardNode < 0) Then
          hasUncondWild = True
          fprintf(cg_out, "  br label %%L%d\n", lBody)
        Else
          If isWild Then
            Dim gTy As TypeInfo
            Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
            Dim gBit As Integer = gReg
            If gTy.kind <> TyBoolean Then
              gBit = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
              CgEmitLlvmType(gTy)
              fprintf(cg_out, " %%r%d, 0\n", gReg)
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
          Else
            Dim vStart As Integer = g_nodes(arm).extraStart
            Dim vCount As Integer = g_nodes(arm).extraCount
            Dim singleVIdx As Integer = -1
            Dim bindNodes(32) As Integer
            Dim bindCnt As Integer = 0
            Dim lMatch As Integer = lBody
            Dim hasBindOrGuard As Boolean = (guardNode >= 0)

            ' Pre-inspect single-pattern arm to see if bindings exist
            If vCount = 1 Then
              Dim pe0 As Integer = g_kids(vStart)
              Dim pk0 As Integer = g_nodes(pe0).kind
              Dim vp0 = 0, vl0 = 0 As Integer
              If pk0 = NdVar Then
                vp0 = g_nodes(pe0).intVal
                vl0 = g_nodes(pe0).lenVal
              Else
                If pk0 = NdCall Then
                  vp0 = g_nodes(pe0).intVal
                  vl0 = g_nodes(pe0).lenVal
                  For ai = 0 To g_nodes(pe0).childCount - 1 Do
                    If bindCnt < 32 Then
                      bindNodes(bindCnt) = g_nodes(g_kids(g_nodes(pe0).firstChild + ai)).left
                      bindCnt = bindCnt + 1
                    End If
                  End For
                Else
                  If pk0 = NdFieldAccess Then
                    vp0 = g_nodes(pe0).intVal
                    vl0 = g_nodes(pe0).lenVal
                  Else
                    If pk0 = NdIndexAccess Then
                      Dim fa0 As Integer = g_nodes(pe0).left
                      vp0 = g_nodes(fa0).intVal
                      vl0 = g_nodes(fa0).lenVal
                      bindNodes(0) = g_nodes(pe0).right
                      bindCnt = 1
                    Else
                      If pk0 = NdUnionInit Then
                        vp0 = g_nodes(pe0).intVal
                        vl0 = g_nodes(pe0).lenVal
                        For ai = 0 To g_nodes(pe0).childCount - 1 Do
                          If bindCnt < 32 Then
                            bindNodes(bindCnt) = g_kids(g_nodes(pe0).firstChild + ai)
                            bindCnt = bindCnt + 1
                          End If
                        End For
                      End If
                    End If
                  End If
                End If
              End If
              singleVIdx = CgFindUnionVariant(uIdx, vp0, vl0)
              If bindCnt > 0 Then
                hasBindOrGuard = True
              End If
            End If

            If hasBindOrGuard Then
              lMatch = CgNextLbl()
            End If

            For vi = 0 To vCount - 1 Do
              Dim lTryNext As Integer = lNext
              If (vi + 1) < vCount Then
                lTryNext = CgNextLbl()
              End If
              Dim pe As Integer = g_kids(vStart + vi)
              Dim pk As Integer = g_nodes(pe).kind
              Dim vp = 0, vl = 0 As Integer
              If (pk = NdVar) Or (pk = NdCall) Or (pk = NdFieldAccess) Or (pk = NdUnionInit) Then
                vp = g_nodes(pe).intVal
                vl = g_nodes(pe).lenVal
              Else
                If pk = NdIndexAccess Then
                  Dim faNode As Integer = g_nodes(pe).left
                  vp = g_nodes(faNode).intVal
                  vl = g_nodes(faNode).lenVal
                End If
              End If
              Dim matchVIdx As Integer = CgFindUnionVariant(uIdx, vp, vl)
              Dim eqR As Integer = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp eq i32 %%r%d, %d\n", eqR, tagReg, matchVIdx)
              fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", eqR, lMatch, lTryNext)
              If (vi + 1) < vCount Then
                fprintf(cg_out, "L%d:\n", lTryNext)
              End If
            End For

            If hasBindOrGuard Then
              fprintf(cg_out, "L%d:\n", lMatch)
              If (singleVIdx >= 0) And (bindCnt > 0) Then
                Dim vInfo As CgUnionVar = cg_unionVars(cg_unions(uIdx).varStart + singleVIdx)
                Dim payPtr As Integer = CgNextReg()
                fprintf(cg_out, "  %%r%d = getelementptr inbounds ", payPtr)
                CgEmitLlvmType(tTy)
                fprintf(cg_out, ", ptr %%r%d, i32 0, i32 1\n", tReg)
                Dim lim As Integer = bindCnt
                If vInfo.fieldCount < lim Then
                  lim = vInfo.fieldCount
                End If
                For pbi = 0 To lim - 1 Do
                  Dim bn As Integer = bindNodes(pbi)
                  If (bn >= 0) And (g_nodes(bn).kind = NdVar) Then
                    Dim bp = g_nodes(bn).intVal, bl = g_nodes(bn).lenVal As Integer
                    If Not ((bl = 1) And (g_srcPool(bp) = 95)) Then
                      Dim fTy As TypeInfo = cg_fields(vInfo.fieldStart + pbi).ty
                      Dim fAl As Integer = CgTypeAlign(fTy)
                      Dim fPtr As Integer = CgNextReg()
                      fprintf(cg_out, "  %%r%d = getelementptr inbounds ", fPtr)
                      CgEmitUnionPayloadLlvmType(uIdx, singleVIdx)
                      fprintf(cg_out, ", ptr %%r%d, i32 0, i32 %d\n", payPtr, pbi)
                      Dim slot As Integer = CgNextReg()
                      CgEmitHoistedAlloca(slot, fTy, fAl)
                      If CgIsAggregate(fTy) Then
                        Dim fSz As Integer = CgTypeSize(fTy)
                        fprintf(cg_out, "  call void @llvm.memcpy.p0.p0.i64(ptr align %d %%r%d, ptr align %d %%r%d, i64 %d, i1 false)\n", fAl, slot, fAl, fPtr, fSz)
                      Else
                        Dim fVal As Integer = CgNextReg()
                        fprintf(cg_out, "  %%r%d = load ", fVal)
                        CgEmitLlvmType(fTy)
                        fprintf(cg_out, ", ptr %%r%d, align %d\n", fPtr, fAl)
                        fprintf(cg_out, "  store ")
                        CgEmitLlvmType(fTy)
                        fprintf(cg_out, " %%r%d, ptr %%r%d, align %d\n", fVal, slot, fAl)
                      End If
                      cg_locals(cg_localCount) = CgLocalSym With (
                        namePos = bp,
                        nameLen = bl,
                        slotReg = slot,
                        isIndirect = 0,
                        staticPlusOne = 0,
                        isVolatile = 0,
                        ty = fTy
                      )
                      cg_localCount = cg_localCount + 1
                    End If
                  End If
                End For
              End If
              If guardNode >= 0 Then
                Dim gTy As TypeInfo
                Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
                Dim gBit As Integer = gReg
                If gTy.kind <> TyBoolean Then
                  gBit = CgNextReg()
                  fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
                  CgEmitLlvmType(gTy)
                  fprintf(cg_out, " %%r%d, 0\n", gReg)
                End If
                fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
              Else
                fprintf(cg_out, "  br label %%L%d\n", lBody)
              End If
            End If
          End If
        End If

        fprintf(cg_out, "L%d:\n", lBody)
        cg_blockEnded = 0
        Dim savedD As Integer = cg_deferCount
        CgPushScope()
        For si = 0 To g_nodes(arm).childCount - 1 Do
          CgEmitStmt(g_kids(g_nodes(arm).firstChild + si))
        End For
        If cg_blockEnded = 0 Then
          CgEmitDefersDownTo(savedD)
          anyFalls = True
          fprintf(cg_out, "  br label %%L%d\n", lExit)
        End If
        CgPopScope()
        cg_deferCount = savedD
        cg_localCount = savedB
        If Not hasUncondWild Then
          fprintf(cg_out, "L%d:\n", lNext)
          cg_blockEnded = 0
        End If
        bi = bi + 1
      End While

      If Not hasUncondWild Then
        anyFalls = True
        fprintf(cg_out, "  br label %%L%d\n", lExit)
      End If
      If anyFalls Then
        fprintf(cg_out, "L%d:\n", lExit)
        cg_blockEnded = 0
      Else
        cg_blockEnded = 1
      End If
      Return
    End If

    Dim tIsStr As Boolean = (Not isCondMatch) And (((tTy.arrLen = 0) And (tTy.kind = TyPointer)) Or ((tTy.arrLen <> 0) And (tTy.kind = TyByte)))
    Dim lExit As Integer = CgNextLbl()
    Dim anyFalls As Boolean = False
    Dim hasUncondWild As Boolean = False

    Dim brStart As Integer = g_nodes(id).firstChild
    Dim brCount As Integer = g_nodes(id).childCount
    Dim bi As Integer = 0
    While (bi < brCount) And (Not hasUncondWild) Do
      Dim arm As Integer = g_kids(brStart + bi)
      Dim isWild As Boolean = (g_nodes(arm).op = 1)
      Dim guardNode As Integer = g_nodes(arm).left
      Dim lBody As Integer = CgNextLbl()
      Dim lNext As Integer = CgNextLbl()

      If isWild And (guardNode < 0) Then
        hasUncondWild = True
        fprintf(cg_out, "  br label %%L%d\n", lBody)
      Else
        If isWild Then
          Dim gTy As TypeInfo
          Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
          Dim gBit As Integer = gReg
          If gTy.kind <> TyBoolean Then
            gBit = CgNextReg()
            fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
            CgEmitLlvmType(gTy)
            fprintf(cg_out, " %%r%d, 0\n", gReg)
          End If
          fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
        Else
          Dim lGuard As Integer = lBody
          If guardNode >= 0 Then
            lGuard = CgNextLbl()
          End If
          Dim vStart As Integer = g_nodes(arm).extraStart
          Dim vCount As Integer = g_nodes(arm).extraCount
          For vi = 0 To vCount - 1 Do
            Dim lTryNext As Integer = lNext
            If (vi + 1) < vCount Then
              lTryNext = CgNextLbl()
            End If
            Dim pe As Integer = g_kids(vStart + vi)
            Dim cTy As TypeInfo
            Dim cReg As Integer = CgEmitExpr(pe, ByRef cTy)
            Dim eqR As Integer = 0
            If isCondMatch Then
              eqR = cReg
              If cTy.kind <> TyBoolean Then
                eqR = CgNextReg()
                fprintf(cg_out, "  %%r%d = icmp ne ", eqR)
                CgEmitLlvmType(cTy)
                fprintf(cg_out, " %%r%d, 0\n", cReg)
              End If
            Else
              If tIsStr Then
                If (g_nodes(pe).kind = NdIntLit) And (g_nodes(pe).longVal = 0) Then
                  eqR = CgNextReg()
                  fprintf(cg_out, "  %%r%d = icmp eq ptr %%r%d, null\n", eqR, tReg)
                Else
                  cg_usesStrEq = 1
                  eqR = CgNextReg()
                  fprintf(cg_out, "  %%r%d = call i1 @__vb_str_eq(ptr %%r%d, ptr %%r%d)\n", eqR, tReg, cReg)
                End If
              Else
                Dim coerced As Integer = CgCoerceScalar(cReg, cTy, tTy)
                eqR = CgNextReg()
                If CgIsFloat(tTy.kind) Then
                  fprintf(cg_out, "  %%r%d = fcmp oeq ", eqR)
                Else
                  fprintf(cg_out, "  %%r%d = icmp eq ", eqR)
                End If
                CgEmitLlvmType(tTy)
                fprintf(cg_out, " %%r%d, %%r%d\n", tReg, coerced)
              End If
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", eqR, lGuard, lTryNext)
            If (vi + 1) < vCount Then
              fprintf(cg_out, "L%d:\n", lTryNext)
            End If
          End For
          If guardNode >= 0 Then
            fprintf(cg_out, "L%d:\n", lGuard)
            Dim gTy As TypeInfo
            Dim gReg As Integer = CgEmitExpr(guardNode, ByRef gTy)
            Dim gBit As Integer = gReg
            If gTy.kind <> TyBoolean Then
              gBit = CgNextReg()
              fprintf(cg_out, "  %%r%d = icmp ne ", gBit)
              CgEmitLlvmType(gTy)
              fprintf(cg_out, " %%r%d, 0\n", gReg)
            End If
            fprintf(cg_out, "  br i1 %%r%d, label %%L%d, label %%L%d\n", gBit, lBody, lNext)
          End If
        End If
      End If

      fprintf(cg_out, "L%d:\n", lBody)
      cg_blockEnded = 0
      Dim savedB As Integer = cg_localCount
      Dim savedD As Integer = cg_deferCount
      CgPushScope()
      For si = 0 To g_nodes(arm).childCount - 1 Do
        CgEmitStmt(g_kids(g_nodes(arm).firstChild + si))
      End For
      If cg_blockEnded = 0 Then
        CgEmitDefersDownTo(savedD)
        anyFalls = True
        fprintf(cg_out, "  br label %%L%d\n", lExit)
      End If
      CgPopScope()
      cg_deferCount = savedD
      cg_localCount = savedB
      If Not hasUncondWild Then
        fprintf(cg_out, "L%d:\n", lNext)
        cg_blockEnded = 0
      End If
      bi = bi + 1
    End While

    If Not hasUncondWild Then
      anyFalls = True
      fprintf(cg_out, "  br label %%L%d\n", lExit)
    End If
    If anyFalls Then
      fprintf(cg_out, "L%d:\n", lExit)
      cg_blockEnded = 0
    Else
      cg_blockEnded = 1
    End If
    Return
  End If
End Sub
