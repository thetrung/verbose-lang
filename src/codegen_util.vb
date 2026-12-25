Public Function CgHasExtern(name As Pointer, nLen As Integer) As Boolean
  For i = 0 To cg_funcCount - 1 Do
    If cg_funcs(i).isExtern = 1 Then
      If SliceEqualsStr(cg_funcs(i).namePos, cg_funcs(i).nameLen, name, nLen) Then
        Return True
      End If
      If (cg_funcs(i).aliasLen > 0) And SliceEqualsStr(cg_funcs(i).aliasPos, cg_funcs(i).aliasLen, name, nLen) Then
        Return True
      End If
    End If
  End For
  Return False
End Function
Public Sub CgResetEmitCounters()
  cg_enumCount = 0
  cg_enumMemCount = 0
  cg_structCount = 0
  cg_fieldCount = 0
  cg_unionCount = 0
  cg_unionVarCount = 0
  cg_globalCount = 0
  cg_funcCount = 0
  cg_opCount = 0
  cg_paramCount = 0
  cg_fpSigCount = 0
  cg_fpParamCount = 0
  cg_localCount = 0
  cg_savedLocalSp = 0
  cg_strCount = 0
  cg_staticLocalCount = 0
  cg_withDepth = 0
  cg_loopDepth = 0
  cg_deferCount = 0
  cg_lblScopeCount = 0
  cg_scopeDepth = 0
  cg_nextScopeId = 1
  cg_inDeferEmit = 0
  cg_lbl = 1
  cg_usesArena = 0
  cg_usesAssert = 0
  cg_usesBoundsCheck = 0
  cg_emittedExit = 0
  cg_emittedFflush = 0
  cg_emittedStrLen = 0
  cg_trapDeclEmitted = 0
  cg_usesStrConcat = 0
  cg_usesStrInterp = 0
  cg_usesStrEq = 0
  cg_usesAsync = 0
  cg_blockEnded = 0
  cg_usesPrintf = 0
  cg_usesPrintfFlush = 0
  cg_usesMalloc = 0
  cg_usesCalloc = 0
  cg_usesRealloc = 0
  cg_usesFree = 0
  cg_usesFopen = 0
  cg_usesGetc = 0
  cg_usesPutc = 0
  cg_usesFclose = 0
  cg_usesFseek = 0
  cg_usesFtell = 0
  cg_usesFread = 0
  cg_usesFwrite = 0
  cg_usesRemove = 0
  cg_usesStrLen = 0
  cg_usesGetEnv = 0
  cg_inTestFn = 0
  cg_testCount = 0
  cg_arenaSiteCount = 0
  cg_arenaDestroyCount = 0
  cg_arenaEdgeCount = 0
  cg_arenaXferCount = 0
  cg_curArenaVarPos = 0
  cg_curArenaVarLen = 0
  cg_curFuncIdx = -1
  cg_curFuncTag = 0
  cg_curFuncAux = -1
End Sub
