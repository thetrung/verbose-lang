Public Function EmitProgramToFile(ByRef arena As Arena, progRoot As Integer, outPath As Pointer) As Integer
  cg_enums = ArenaAlloc(ByRef arena, CgEnumInfo, 128)
  cg_enumMems = ArenaAlloc(ByRef arena, CgEnumMem, 1024)
  cg_structs = ArenaAlloc(ByRef arena, CgStructInfo, 512)
  cg_fields = ArenaAlloc(ByRef arena, CgFieldInfo, 4096)
  cg_unions = ArenaAlloc(ByRef arena, CgUnionInfo, 512)
  cg_unionVars = ArenaAlloc(ByRef arena, CgUnionVar, 4096)
  cg_globals = ArenaAlloc(ByRef arena, CgGlobalInfo, 1024)
  cg_funcs = ArenaAlloc(ByRef arena, CgFuncInfo, 2048)
  cg_ops = ArenaAlloc(ByRef arena, CgOpInfo, 512)
  cg_params = ArenaAlloc(ByRef arena, CgParamInfo, 8192)
  cg_fpSigs = ArenaAlloc(ByRef arena, CgFpSig, 1024)
  cg_fpParams = ArenaAlloc(ByRef arena, CgParamInfo, 4096)
  cg_locals = ArenaAlloc(ByRef arena, CgLocalSym, 512)
  cg_savedLocals = ArenaAlloc(ByRef arena, CgLocalSym, 1024)
  cg_strs = ArenaAlloc(ByRef arena, CgStrConst, 4096)
  cg_staticLocals = ArenaAlloc(ByRef arena, CgStaticLocal, 512)
  cg_dbgSubs = ArenaAlloc(ByRef arena, CgDbgSub, 1024)
  cg_dbgLocs = ArenaAlloc(ByRef arena, CgDbgLoc, 16384)
  cg_arenaSites = ArenaAlloc(ByRef arena, CgArenaSite, 4096)
  cg_arenaDestroySites = ArenaAlloc(ByRef arena, CgArenaSite, 4096)
  cg_arenaTransferred = ArenaAlloc(ByRef arena, Integer, 4096)
  cg_arenaEdges = ArenaAlloc(ByRef arena, CgArenaEdge, 2048)
  cg_arenaXferRecs = ArenaAlloc(ByRef arena, CgArenaSite, 4096)
  cg_arenaVisited = ArenaAlloc(ByRef arena, Integer, 4096)
  Dim avi As Integer = 0
  While avi < 4096 Do
    cg_arenaVisited(avi) = 0
    avi = avi + 1
  End While

  cg_dbgSubCount = 0
  cg_dbgLocCount = 0
  cg_curDbgSub = -1
  cg_curDbgFnLoc = -1
  cg_arenaSiteCount = 0
  cg_arenaDestroyCount = 0
  cg_arenaEdgeCount = 0
  cg_arenaXferCount = 0
  cg_curArenaVarPos = 0
  cg_curArenaVarLen = 0
  cg_curFuncIdx = -1
  cg_curFuncTag = 0
  cg_curFuncAux = -1
  Dim dbgFileCnt As Integer = LexerFileCount()
  If dbgFileCnt < 1 Then
    dbgFileCnt = 1
  End If
  cg_dbgEmptyTupleId = dbgFileCnt + 1
  cg_dbgSubTypeId = dbgFileCnt + 2
  cg_dbgNextId = dbgFileCnt + 3

  CgResetEmitCounters()

  Dim defStart As Integer = g_nodes(progRoot).firstChild
  Dim defCount As Integer = g_nodes(progRoot).childCount

  ' Pass 1a: Register all Enums & Struct headers
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    If dk = NdEnumDef Then
      Dim ms As Integer = cg_enumMemCount
      Dim mc As Integer = g_nodes(d).childCount
      Dim j As Integer = 0
      While j < mc Do
        Dim m As Integer = g_kids(g_nodes(d).firstChild + j)
        cg_enumMems(cg_enumMemCount) = CgEnumMem With (
          namePos = g_nodes(m).intVal,
          nameLen = g_nodes(m).lenVal,
          value = g_nodes(m).op
        )
        cg_enumMemCount = cg_enumMemCount + 1
        j = j + 1
      End While
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      cg_enums(cg_enumCount) = CgEnumInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        memStart = ms,
        memCount = mc,
        isPrivate = isPriv,
        modId = g_nodes(d).modId
      )
      cg_enumCount = cg_enumCount + 1
    End If
    If dk = NdStructDef Then
      cg_structs(cg_structCount) = CgStructInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        fieldStart = 0,
        fieldCount = 0
      )
      cg_structCount = cg_structCount + 1
    End If
    If dk = NdUnionDef Then
      Dim isPriv As Integer = 0
      If g_nodes(d).op = 2 Then
        isPriv = 1
      End If
      cg_unions(cg_unionCount) = CgUnionInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        varStart = 0,
        varCount = 0,
        isPrivate = isPriv,
        modId = g_nodes(d).modId
      )
      cg_unionCount = cg_unionCount + 1
    End If
  End For

  ' Pass 1b: Resolve Struct fields and Union variant fields (now that all enums, structs & unions are registered)
  Dim si As Integer = 0
  Dim ui As Integer = 0
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).kind = NdStructDef Then
      cg_curModId = g_nodes(d).modId
      Dim fs As Integer = cg_fieldCount
      Dim fc As Integer = g_nodes(d).childCount
      Dim j As Integer = 0
      While j < fc Do
        Dim f As Integer = g_kids(g_nodes(d).firstChild + j)
        cg_fields(cg_fieldCount) = CgFieldInfo With (
          namePos = g_nodes(f).intVal,
          nameLen = g_nodes(f).lenVal,
          ty = CgResolveTypeEx(g_nodes(f).tyKind, g_nodes(f).tyInnerKind, g_nodes(f).tyArrLen, g_nodes(f).tyNamePos, g_nodes(f).tyNameLen)
        )
        cg_fieldCount = cg_fieldCount + 1
        j = j + 1
      End While
      cg_structs(si).fieldStart = fs
      cg_structs(si).fieldCount = fc
      si = si + 1
    End If
    If g_nodes(d).kind = NdUnionDef Then
      cg_curModId = g_nodes(d).modId
      Dim vs As Integer = cg_unionVarCount
      Dim vc As Integer = g_nodes(d).childCount
      For vi = 0 To vc - 1 Do
        Dim vn As Integer = g_kids(g_nodes(d).firstChild + vi)
        Dim fs As Integer = cg_fieldCount
        Dim fc As Integer = g_nodes(vn).childCount
        For fi2 = 0 To fc - 1 Do
          Dim f As Integer = g_kids(g_nodes(vn).firstChild + fi2)
          cg_fields(cg_fieldCount) = CgFieldInfo With (
            namePos = g_nodes(f).intVal,
            nameLen = g_nodes(f).lenVal,
            ty = CgResolveTypeEx(g_nodes(f).tyKind, g_nodes(f).tyInnerKind, g_nodes(f).tyArrLen, g_nodes(f).tyNamePos, g_nodes(f).tyNameLen)
          )
          cg_fieldCount = cg_fieldCount + 1
        End For
        cg_unionVars(cg_unionVarCount) = CgUnionVar With (
          namePos = g_nodes(vn).intVal,
          nameLen = g_nodes(vn).lenVal,
          fieldStart = fs,
          fieldCount = fc
        )
        cg_unionVarCount = cg_unionVarCount + 1
      End For
      cg_unions(ui).varStart = vs
      cg_unions(ui).varCount = vc
      ui = ui + 1
    End If
  End For

  ' Pass 1c: Register Globals, Functions, and ExternDecls
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    Dim dk As Integer = g_nodes(d).kind
    If dk = NdGlobalVar Then
      Dim gvPub As Integer = 0
      Dim gvPriv As Integer = 0
      Dim gvVol As Integer = 0
      Dim gvHasAddr As Integer = 0
      Dim gvAddr As Long = 0
      If g_nodes(d).op = 1 Then
        gvPub = 1
      End If
      If g_nodes(d).op = 2 Then
        gvPriv = 1
      End If
      If g_nodes(d).flags = 1 Then
        gvVol = 1
      End If
      If g_nodes(d).right >= 0 Then
        gvHasAddr = 1
        gvAddr = g_nodes(g_nodes(d).right).longVal
      End If
      cg_globals(cg_globalCount) = CgGlobalInfo With (
        namePos = g_nodes(d).intVal,
        nameLen = g_nodes(d).lenVal,
        isPublic = gvPub,
        isPrivate = gvPriv,
        modId = g_nodes(d).modId,
        isVolatile = gvVol,
        hasFixedAddr = gvHasAddr,
        fixedAddr = gvAddr,
        ty = CgResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, g_nodes(d).tyArrLen, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen),
        initNode = g_nodes(d).left
      )
      cg_globalCount = cg_globalCount + 1
    End If
    If (dk = NdFuncDef) Or (dk = NdExternDecl) Then
      Dim ps As Integer = cg_paramCount
      Dim pc As Integer = g_nodes(d).extraCount
      Dim j As Integer = 0
      While j < pc Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        cg_params(cg_paramCount) = CgParamInfo With (
          isByRef = g_nodes(pn).op,
          namePos = g_nodes(pn).intVal,
          nameLen = g_nodes(pn).lenVal,
          ty = CgResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
        )
        cg_paramCount = cg_paramCount + 1
        j = j + 1
      End While
      Dim isExt = 0, isVar = 0, isPub = 0, isPriv = 0, isAsy = 0, isNTC = 0 As Integer
      If dk = NdExternDecl Then
        isExt = 1
        isVar = g_nodes(d).op
        isPub = 1
        If g_nodes(d).flags = 1 Then
          isNTC = 1
        End If
      Else
        If g_nodes(d).op = 1 Then
          isPub = 1
        End If
        If g_nodes(d).op = 2 Then
          isPriv = 1
        End If
        If g_nodes(d).flags = 1 Then
          isAsy = 1
        End If
      End If
      ' Avoid duplicate extern declarations
      cg_curModId = g_nodes(d).modId
      Dim existing As Integer = CgFindFunc(g_nodes(d).intVal, g_nodes(d).lenVal)
      If (isExt = 0) Or (existing < 0) Then
        Dim bRetTy As TypeInfo = CgResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen)
        Dim cRetTy As TypeInfo = bRetTy
        If isAsy = 1 Then
          cRetTy = TypeInfo With (
            kind = TyTask,
            typeIdx = bRetTy.typeIdx,
            arrLen = 0,
            namePos = bRetTy.namePos,
            nameLen = bRetTy.nameLen,
            innerKind = bRetTy.kind
          )
        End If
        g_nodes(d).third = cg_funcCount
        cg_funcs(cg_funcCount) = CgFuncInfo With (
          namePos = g_nodes(d).intVal,
          nameLen = g_nodes(d).lenVal,
          isExtern = isExt,
          isVariadic = isVar,
          isPublic = isPub,
          isPrivate = isPriv,
          isAsync = isAsy,
          notTailCall = isNTC,
          modId = g_nodes(d).modId,
          retTy = cRetTy,
          bodyRetTy = bRetTy,
          paramStart = ps,
          paramCount = pc,
          aliasPos = g_nodes(d).aliasPos,
          aliasLen = g_nodes(d).aliasLen
        )
        cg_funcCount = cg_funcCount + 1
      End If
    End If
    If dk = NdOpDef Then
      Dim ops As Integer = cg_paramCount
      Dim opc As Integer = g_nodes(d).extraCount
      For j = 0 To opc - 1 Do
        Dim pn As Integer = g_kids(g_nodes(d).extraStart + j)
        cg_params(cg_paramCount) = CgParamInfo With (
          isByRef = g_nodes(pn).op,
          namePos = g_nodes(pn).intVal,
          nameLen = g_nodes(pn).lenVal,
          ty = CgResolveTypeEx(g_nodes(pn).tyKind, g_nodes(pn).tyInnerKind, g_nodes(pn).tyArrLen, g_nodes(pn).tyNamePos, g_nodes(pn).tyNameLen)
        )
        cg_paramCount = cg_paramCount + 1
      End For
      Dim opPub = 0, opPriv = 0 As Integer
      If g_nodes(d).op = 1 Then
        opPub = 1
      End If
      If g_nodes(d).op = 2 Then
        opPriv = 1
      End If
      Dim opRetTy As TypeInfo = CgResolveTypeEx(g_nodes(d).tyKind, g_nodes(d).tyInnerKind, 0, g_nodes(d).tyNamePos, g_nodes(d).tyNameLen)
      g_nodes(d).third = cg_opCount
      cg_ops(cg_opCount) = CgOpInfo With (
        opTok = g_nodes(d).intVal,
        isPublic = opPub,
        isPrivate = opPriv,
        modId = g_nodes(d).modId,
        paramStart = ops,
        paramCount = opc,
        retTy = opRetTy
      )
      cg_opCount = cg_opCount + 1
    End If
  End For

  ' Collect all strings and detect Arena usage
  CgCollectStrings(progRoot)

  cg_out = Fopen(outPath, "w")
  If IsNull(cg_out) Then
    Printf(MSG_CG_OPEN_FAIL)
    Return -1
  End If
  cg_alloca_fp = tmpfile()
  cg_body_fp = tmpfile()
  cg_saved_out = 0

  fputs(IR_MODULE_HEADER, cg_out)
  Match cg_target With
    Case TgtLinuxArm64 Then
      fputs(IR_DL_LINUX_ARM64, cg_out)
      fputs(IR_TRIPLE_LINUX_ARM64, cg_out)
    Case TgtMacosArm64 Then
      fputs(IR_DL_MACOS_ARM64, cg_out)
      fputs(IR_TRIPLE_MACOS_ARM64, cg_out)
    Case TgtWindowsX64 Then
      fputs(IR_DL_WINDOWS_X64, cg_out)
      fputs(IR_TRIPLE_WINDOWS_X64, cg_out)
    Case TgtArmM Then
      fputs(IR_DL_ARM_M, cg_out)
      fputs(IR_TRIPLE_ARM_M, cg_out)
    Case _ Then
      fputs(IR_DL_LINUX_X64, cg_out)
      fputs(IR_TRIPLE_LINUX_X64, cg_out)
  End Match

  If cg_usesArena = 1 Then
    fputs(IR_ARENA_STRUCT_DEF, cg_out)
  End If

  ' Emit struct layouts
  For i = 0 To cg_structCount - 1 Do
    fprintf(cg_out, "%%struct.")
    CgEmitSlice(cg_structs(i).namePos, cg_structs(i).nameLen)
    fprintf(cg_out, " = type { ")
    Dim j As Integer = 0
    While j < cg_structs(i).fieldCount Do
      If j > 0 Then
        fprintf(cg_out, ", ")
      End If
      CgEmitLlvmType(cg_fields(cg_structs(i).fieldStart + j).ty)
      j = j + 1
    End While
    fprintf(cg_out, " }\n")
  End For
  ' Emit tagged union layouts (%union.<Name> = type { i32 [, [N x i{8|16|32|64}]] })
  For i = 0 To cg_unionCount - 1 Do
    Dim maxSz = 0, maxAl = 1 As Integer
    CgComputeUnionLayout(i, ByRef maxSz, ByRef maxAl)
    fprintf(cg_out, "%%union.")
    CgEmitSlice(cg_unions(i).namePos, cg_unions(i).nameLen)
    If maxSz = 0 Then
      fprintf(cg_out, " = type { i32 }\n")
    Else
      If maxAl >= 8 Then
        fprintf(cg_out, " = type { i32, [%d x i64] }\n", (maxSz + 7) / 8)
      Else
        If maxAl >= 4 Then
          fprintf(cg_out, " = type { i32, [%d x i32] }\n", (maxSz + 3) / 4)
        Else
          If maxAl >= 2 Then
            fprintf(cg_out, " = type { i32, [%d x i16] }\n", (maxSz + 1) / 2)
          Else
            fprintf(cg_out, " = type { i32, [%d x i8] }\n", maxSz)
          End If
        End If
      End If
    End If
  End For
  ' Emit Async frame struct layouts
  For i = 0 To cg_funcCount - 1 Do
    If cg_funcs(i).isAsync = 1 Then
      fprintf(cg_out, "%%struct.__vb_async_")
      CgEmitSymName(cg_funcs(i).namePos, cg_funcs(i).nameLen, cg_funcs(i).modId, cg_funcs(i).isPrivate)
      fprintf(cg_out, " = type { i64, ptr")
      If cg_funcs(i).bodyRetTy.kind <> TyNothing Then
        fprintf(cg_out, ", ")
        CgEmitLlvmType(cg_funcs(i).bodyRetTy)
      End If
      For aj = 0 To cg_funcs(i).paramCount - 1 Do
        Dim ap As CgParamInfo = cg_params(cg_funcs(i).paramStart + aj)
        fprintf(cg_out, ", ")
        If (ap.isByRef = 1) Or (ap.ty.arrLen < 0) Then
          fprintf(cg_out, "ptr")
        Else
          CgEmitLlvmType(ap.ty)
        End If
      End For
      fprintf(cg_out, " }\n")
    End If
  End For
  fprintf(cg_out, "\n")

  ' Emit Static globals (skip fixed-address MMIO globals which lower to inttoptr)
  For i = 0 To cg_globalCount - 1 Do
    If cg_globals(i).hasFixedAddr = 0 Then
      fprintf(cg_out, "@")
      CgEmitSymName(cg_globals(i).namePos, cg_globals(i).nameLen, cg_globals(i).modId, cg_globals(i).isPrivate)
      If cg_globals(i).isPublic = 1 Then
        fprintf(cg_out, " = global ")
      Else
        fprintf(cg_out, " = internal global ")
      End If
      CgEmitLlvmType(cg_globals(i).ty)
      fprintf(cg_out, " ")
      CgEmitConstInit(cg_globals(i).ty, cg_globals(i).initNode)
      fprintf(cg_out, ", align %d\n", CgTypeAlign(cg_globals(i).ty))
    End If
  End For
  fprintf(cg_out, "\n")

  ' Emit function-local Static variables
  For i = 0 To cg_staticLocalCount - 1 Do
    fprintf(cg_out, "@__vb_static_%d = internal global ", i)
    CgEmitLlvmType(cg_staticLocals(i).ty)
    fprintf(cg_out, " ")
    CgEmitConstInit(cg_staticLocals(i).ty, cg_staticLocals(i).initNode)
    fprintf(cg_out, ", align 8\n")
  End For
  fprintf(cg_out, "\n")

  ' Emit string literal globals
  CgEmitStringGlobals()
  Dim interpFmtStart As Integer = cg_strCount
  If cg_usesStrInterp = 1 Then
    fputs(IR_INTERP_STR_CONSTS, cg_out)
  End If
  fprintf(cg_out, "\n")

  ' Emit default C runtime declarations (skipping any overridden by Declare, and unused ones in freestanding mode)
  If cg_usesArena = 1 Then
    cg_usesCalloc = 1
    cg_usesFree = 1
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesPrintf = 1)) And (Not CgHasExtern("printf", 6)) Then
    fprintf(cg_out, "declare i32 @printf(ptr, ...)\n")
  End If
  If (cg_usesPrintfFlush = 1) And (cg_isFreestanding = 0) And (Not CgHasExtern("fflush", 6)) Then
    fputs("declare i32 @fflush(ptr)\n", cg_out)
    cg_emittedFflush = 1
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesMalloc = 1)) And (Not CgHasExtern("malloc", 6)) Then
    fprintf(cg_out, "declare ptr @malloc(i32)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesCalloc = 1)) And (Not CgHasExtern("calloc", 6)) Then
    fprintf(cg_out, "declare ptr @calloc(i64, i64)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesRealloc = 1)) And (Not CgHasExtern("realloc", 7)) Then
    fprintf(cg_out, "declare ptr @realloc(ptr, i64)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFree = 1)) And (Not CgHasExtern("free", 4)) Then
    fprintf(cg_out, "declare void @free(ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFopen = 1)) And (Not CgHasExtern("fopen", 5)) Then
    fprintf(cg_out, "declare ptr @fopen(ptr, ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesGetc = 1)) And (Not CgHasExtern("getc", 4)) Then
    fprintf(cg_out, "declare i32 @getc(ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesPutc = 1)) And (Not CgHasExtern("putc", 4)) Then
    fprintf(cg_out, "declare i32 @putc(i32, ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFclose = 1)) And (Not CgHasExtern("fclose", 6)) Then
    fprintf(cg_out, "declare i32 @fclose(ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFseek = 1)) And (Not CgHasExtern("fseek", 5)) Then
    fprintf(cg_out, "declare i32 @fseek(ptr, i64, i32)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFtell = 1)) And (Not CgHasExtern("ftell", 5)) Then
    fprintf(cg_out, "declare i64 @ftell(ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFread = 1)) And (Not CgHasExtern("fread", 5)) Then
    fprintf(cg_out, "declare i64 @fread(ptr, i64, i64, ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesFwrite = 1)) And (Not CgHasExtern("fwrite", 6)) Then
    fprintf(cg_out, "declare i64 @fwrite(ptr, i64, i64, ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesRemove = 1)) And (Not CgHasExtern("remove", 6)) Then
    fprintf(cg_out, "declare i32 @remove(ptr)\n")
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesStrLen = 1)) And (Not CgHasExtern("strlen", 6)) Then
    fprintf(cg_out, "declare i64 @strlen(ptr)\n")
    cg_emittedStrLen = 1
  End If
  If ((cg_isFreestanding = 0) Or (cg_usesGetEnv = 1)) And (Not CgHasExtern("getenv", 6)) Then
    fprintf(cg_out, "declare ptr @getenv(ptr)\n")
  End If

  ' Emit user Declare externs
  For i = 0 To cg_funcCount - 1 Do
    If cg_funcs(i).isExtern = 1 Then
      fprintf(cg_out, "declare ")
      CgEmitExternRetType(cg_funcs(i).retTy)
      fprintf(cg_out, " @")
      If cg_funcs(i).aliasLen > 0 Then
        CgEmitSlice(cg_funcs(i).aliasPos, cg_funcs(i).aliasLen)
      Else
        CgEmitSymName(cg_funcs(i).namePos, cg_funcs(i).nameLen, 0, 0)
      End If
      fprintf(cg_out, "(")
      For j = 0 To cg_funcs(i).paramCount - 1 Do
        If j > 0 Then
          fprintf(cg_out, ", ")
        End If
        CgEmitExternParamType(cg_params(cg_funcs(i).paramStart + j))
      End For
      If cg_funcs(i).isVariadic = 1 Then
        If cg_funcs(i).paramCount > 0 Then
          fprintf(cg_out, ", ...")
        Else
          fprintf(cg_out, "...")
        End If
      End If
      fprintf(cg_out, ")\n")
    End If
  End For

  If (cg_usesAsync = 1) And (cg_isFreestanding = 0) Then
    If Not CgHasExtern("pthread_create", 14) Then
      fprintf(cg_out, "declare i32 @pthread_create(ptr, ptr, ptr, ptr)\n")
    End If
    If Not CgHasExtern("pthread_join", 12) Then
      fprintf(cg_out, "declare i32 @pthread_join(i64, ptr)\n")
    End If
  End If

  If (cg_usesStrInterp = 1) And (Not CgHasExtern("snprintf", 8)) Then
    If cg_ptrSize = 4 Then
      fputs("declare i32 @snprintf(ptr, i32, ptr, ...)\n", cg_out)
    Else
      fputs("declare i32 @snprintf(ptr, i64, ptr, ...)\n", cg_out)
    End If
  End If

  fputs(IR_MEMCPY_DECL, cg_out)
  If cg_usesArena = 1 Then
    CgEmitArenaRuntime()
  End If
  CgEmitAssertRuntime()

  ' Emit all function and operator bodies
  For i = 0 To defCount - 1 Do
    Dim d As Integer = g_kids(defStart + i)
    If g_nodes(d).kind = NdFuncDef Then
      CgEmitFunc(d, g_nodes(d).third)
    End If
    If g_nodes(d).kind = NdOpDef Then
      CgEmitOpDef(d, g_nodes(d).third)
    End If
  End For

  ' Emit VerBose-ABI wrappers for extern C functions with ByVal structs whose AddressOf was taken
  For i = 0 To cg_funcCount - 1 Do
    If cg_funcs(i).needsFpWrap = 1 Then
      CgEmitExternFpWrap(i)
    End If
  End For

  If (cg_testMode = 1) And (cg_testCount > 0) Then
    Dim tIdx As Integer = 0
    For i = 0 To defCount - 1 Do
      Dim d As Integer = g_kids(defStart + i)
      If g_nodes(d).kind = NdTestDef Then
        CgEmitTestFn(d, tIdx)
        tIdx = tIdx + 1
      End If
    End For
    CgEmitTestMain(progRoot)
  End If

  If cg_strCount > interpFmtStart Then
    CgEmitStringGlobalsRange(interpFmtStart, cg_strCount)
    fprintf(cg_out, "\n")
  End If

  If cg_usesStrConcat = 1 Then
    CgEmitStrConcatRuntime()
  End If

  If cg_usesStrEq = 1 Then
    CgEmitStrEqRuntime()
  End If

  If cg_usesBoundsCheck = 1 Then
    CgEmitBoundsRuntime()
  End If

  If cg_debugInfo = 1 Then
    fprintf(cg_out, "\n")
    CgEmitDebugMetadata()
  End If

  If Not IsNull(cg_alloca_fp) Then
    fclose(cg_alloca_fp)
    cg_alloca_fp = 0
  End If
  If Not IsNull(cg_body_fp) Then
    fclose(cg_body_fp)
    cg_body_fp = 0
  End If
  fclose(cg_out)
  Return 0
End Function
