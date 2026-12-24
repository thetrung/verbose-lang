Public Function main(argc As Integer, argv() As Pointer) As Integer
  If argc < 2 Then
    PrintUsage()
    Return 0
  End If

  Dim testMode, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun As Integer = 0
  Dim targetId As Integer = CliDetectHostTarget()
  Dim targets(64), extraInputs(32), clangFlags(32) As Pointer
  Dim targetCount, extraInputCount, clangFlagCount As Integer = 0
  Dim outPath As Pointer = 0

  LexerClearIncludeDirs()

  Dim i As Integer = 1
  If strcmp(argv(1), "test") = 0 Then
    testMode = 1
    i = 2
  End If

  While i < argc Do
    Dim arg As Pointer = argv(i)
    Match arg With
      Case "-h", "--help" Then
        PrintUsage()
        Return 0
      Case "--version" Then
        Printf(MSG_CLI_VERSION)
        Return 0
      Case "--test" Then testMode = 1
      Case "--ast" Then showAst = 1
      Case "--ir" Then showIr = 1
      Case "--ta" Then showTa = 1
      Case "--no-ta" Then skipTa = 1
      Case "--arena-report" Then cli_arenaReport = 1
      Case "--arena-strict" Then cli_arenaStrict = 1
      Case "--bounds-check" Then cli_boundsCheck = 1
      Case "-g", "--debug" Then cli_debugInfo = 1
      Case "--max-stack" Then
        If (i + 1) >= argc Then
          Printf(MSG_CLI_ERR_STACK_ARG)
          PrintUsage()
          Return 1
        End If
        i = i + 1
        Dim parsedStack As Long = CliParseNonNegLong(argv(i))
        If parsedStack < 0 Then
          Printf(MSG_CLI_ERR_STACK_ARG)
          Return 1
        End If
        cli_maxStackOverride = parsedStack
      Case _ When strncmp(arg, "--max-stack=", 12) = 0 Then
        Dim parsedStack As Long = CliParseNonNegLong(PtrAdd(arg, 12))
        If parsedStack < 0 Then
          Printf(MSG_CLI_ERR_STACK_ARG)
          Return 1
        End If
        cli_maxStackOverride = parsedStack
      Case "--emit-only" Then emitOnly = 1
      Case "-c", "--emit-obj" Then emitObj = 1
      Case "--no-run" Then noRun = 1
      Case "--incremental" Then cli_incremental = 1
      Case "--target" Then
        If (i + 1) >= argc Then
          Printf(MSG_CLI_ERR_TARGET_ARG)
          PrintUsage()
          Return 1
        End If
        i = i + 1
        Dim resolvedTgt As Integer = CliResolveTarget(argv(i))
        If resolvedTgt < 0 Then
          Printf(MSG_CLI_ERR_UNKNOWN_TARGET, argv(i))
          Return 1
        End If
        targetId = resolvedTgt
      Case _ When strncmp(arg, "--target=", 9) = 0 Then
        Dim tNameBuf(128) As Byte
        Dim alen As Integer = strlen(arg)
        Dim tk = 9, tp = 0 As Integer
        While (tk < alen) And (tp < 127) Do
          tNameBuf(tp) = arg(tk)
          tp = tp + 1
          tk = tk + 1
        End While
        tNameBuf(tp) = 0
        Dim resolvedTgt As Integer = CliResolveTarget(tNameBuf)
        If resolvedTgt < 0 Then
          Printf(MSG_CLI_ERR_UNKNOWN_TARGET, tNameBuf)
          Return 1
        End If
        targetId = resolvedTgt
      Case "-o" Then
        If (i + 1) >= argc Then
          Printf(MSG_CLI_ERR_O_ARG)
          PrintUsage()
          Return 1
        End If
        i = i + 1
        outPath = argv(i)
      Case "-I" Then
        If (i + 1) >= argc Then
          Printf(MSG_CLI_ERR_I_ARG)
          PrintUsage()
          Return 1
        End If
        i = i + 1
        LexerAddIncludeDir(argv(i))
      Case _ When (strncmp(arg, "-I", 2) = 0) And (strlen(arg) > 2) Then
        Static incInlineBuf(4096) As Byte
        Static incInlineOff As Integer = 0
        Dim startOff As Integer = incInlineOff
        Dim alen As Integer = strlen(arg)
        Dim k As Integer = 2
        While (k < alen) And (incInlineOff < 4094) Do
          incInlineBuf(incInlineOff) = arg(k)
          incInlineOff = incInlineOff + 1
          k = k + 1
        End While
        incInlineBuf(incInlineOff) = 0
        incInlineOff = incInlineOff + 1
        Dim dirPtr As Pointer = Malloc(alen)
        Dim m As Integer = 0
        While (startOff + m) < incInlineOff Do
          dirPtr(m) = incInlineBuf(startOff + m)
          m = m + 1
        End While
        LexerAddIncludeDir(dirPtr)
      Case _ When (strncmp(arg, "-l", 2) = 0) Or (strncmp(arg, "-L", 2) = 0) Or (strncmp(arg, "-W", 2) = 0) Then
        If clangFlagCount < 32 Then
          clangFlags(clangFlagCount) = arg
          clangFlagCount = clangFlagCount + 1
        End If
      Case _ When arg(0) = 45 Then
        Printf(MSG_CLI_ERR_UNKNOWN_OPT, arg)
        PrintUsage()
        Return 1
      Case _ When CliHasSuffix(arg, ".c") Or CliHasSuffix(arg, ".o") Or CliHasSuffix(arg, ".a") Then
        If extraInputCount < 32 Then
          extraInputs(extraInputCount) = arg
          extraInputCount = extraInputCount + 1
        End If
      Case _ When (targetCount > 0) And (testMode = 0) And CliHasSuffix(arg, ".ll") And IsNull(outPath) Then
        emitOnly = 1
        outPath = arg
      Case _ When (targetCount = 0) Or (testMode = 1) Then
        If targetCount < 64 Then
          targets(targetCount) = arg
          targetCount = targetCount + 1
        End If
      Case _ Then
        Printf(MSG_CLI_ERR_UNEXPECTED_ARG, arg)
        PrintUsage()
        Return 1
    End Match
    i = i + 1
  End While

  If testMode = 1 Then
    If targetCount = 0 Then
      Return RunTestDirectory("tests", showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, extraInputs, extraInputCount, clangFlags, clangFlagCount)
    End If
    If targetCount = 1 Then
      If CliIsDir(targets(0)) Then
        Return RunTestDirectory(targets(0), showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, extraInputs, extraInputCount, clangFlags, clangFlagCount)
      End If
      Return RunSingleTarget(targets(0), 1, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, outPath, extraInputs, extraInputCount, clangFlags, clangFlagCount)
    End If
    Dim suitesPassed As Integer = 0
    Dim suitesFailed As Integer = 0
    For ti = 0 To targetCount - 1 Do
      Printf(MSG_CLI_TEST_RUNNING, targets(ti))
      fflush(0)
      Dim trc As Integer = 0
      If CliIsDir(targets(ti)) Then
        trc = RunTestDirectory(targets(ti), showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, extraInputs, extraInputCount, clangFlags, clangFlagCount)
      Else
        trc = RunSingleTarget(targets(ti), 1, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, outPath, extraInputs, extraInputCount, clangFlags, clangFlagCount)
      End If
      If trc = 0 Then
        suitesPassed = suitesPassed + 1
      Else
        suitesFailed = suitesFailed + 1
      End If
    End For
    Printf(MSG_CLI_TEST_SEP)
    Printf(MSG_CLI_TEST_SUMMARY, suitesPassed, targetCount, suitesFailed)
    If suitesFailed > 0 Then
      Return 1
    End If
    Return 0
  End If

  If targetCount = 0 Then
    PrintUsage()
    Return 1
  End If

  Return RunSingleTarget(targets(0), 0, showAst, showIr, showTa, skipTa, emitOnly, emitObj, noRun, targetId, outPath, extraInputs, extraInputCount, clangFlags, clangFlagCount)
End Function
