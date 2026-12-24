' VerBose Self-Hosting Compiler (verbose) - Tokens & Type Tags

Public Enum TokenKind
  TkEof = 0
  TkNewline = 1
  TkIdent = 2
  TkIntLit = 3
  TkStrLit = 4
  TkFloatLit = 5

  ' Keywords
  TkInclude = 10
  TkPublic = 11
  TkPrivate = 12
  TkDeclare = 13
  TkStructure = 14
  TkEnum = 15
  TkStatic = 16
  TkFunction = 17
  TkSub = 18
  TkEnd = 19
  TkDim = 20
  TkAs = 21
  TkByRef = 23
  TkWith = 24
  TkReturn = 25
  TkTest = 26
  TkAssert = 27
  TkVolatile = 28

  ' Types
  TkInteger = 30
  TkByte = 31
  TkShort = 32
  TkLong = 33
  TkBoolean = 34
  TkPointer = 35
  TkArena = 36
  TkNothing = 37
  TkSingle = 38
  TkDouble = 39
  TkString = 48

  ' Literals & Builtin keywords
  TkTrue = 40
  TkFalse = 41
  TkSizeOf = 42
  TkArenaAlloc = 43
  TkHeapAlloc = 44
  TkHeapRealloc = 45
  TkVolatileLoad = 46
  TkVolatileStore = 47

  ' Control flow
  TkIf = 50
  TkThen = 51
  TkElse = 52
  TkWhile = 53
  TkDo = 54
  TkFor = 55
  TkTo = 56
  TkSelect = 57
  TkCase = 58
  TkMatch = 59
  TkWhen = 49

  ' Word operators
  TkAnd = 60
  TkOr = 61
  TkNot = 62
  TkMod = 63
  TkXor = 64
  TkShl = 65
  TkShr = 66

  ' Punctuation & symbols
  TkLParen = 70
  TkRParen = 71
  TkComma = 74
  TkDot = 75
  TkEllipsis = 76
  TkEq = 77
  TkNeq = 78
  TkLt = 79
  TkGt = 80
  TkLe = 81
  TkGe = 82
  TkPlus = 83
  TkMinus = 84
  TkStar = 85
  TkSlash = 86
  TkAmp = 87
  TkInterpStart = 88
  TkInterpExprStart = 89

  ' Language extensions (raw memory, labels/jumps, structured concurrency)
  TkAddressOf = 90
  TkPtrRead = 91
  TkPtrWrite = 92
  TkPtrAdd = 93
  TkLabel = 94
  TkGoTo = 95
  TkAsync = 96
  TkAwait = 97
  TkTask = 98
  TkInterpExprEnd = 100
  TkInterpEnd = 101
  TkBreak = 102
  TkContinue = 103
  TkOperator = 104
  TkOf = 105
  TkUnion = 106
  TkDefer = 107
  TkFuncPtr = 108
  TkSubPtr = 109
  TkAtomicLoad = 110
  TkAtomicStore = 111
  TkAtomicAdd = 112
  TkAtomicSub = 113
  TkAtomicExchange = 114
  TkAtomicCas = 115
  TkAtomicFence = 116

  ' Documentation
  TkDescription = 117

  ' Unsigned numeric type keywords (siblings of Byte/Short/Integer/Long)
  TkUByte = 118
  TkUShort = 119
  TkUInt = 120
  TkULong = 121
  TkAlias = 122
  TkExtern = 123

  ' Codegen tags on Declare prototypes (v0.18.3)
  TkNotTailCall = 124

  ' v0.19.0: Internal visibility keyword (Public/Private/Internal triad)
  TkInternal = 125

  ' v0.21.0: Import ModuleA (bare module name, .vb appended, -I search)
  TkImport = 126
End Enum

Public Structure Token
  Dim kind, pos, len, intVal, line, modId As Integer
  Dim longVal As Long
End Structure

' Returns the human-readable name for a TokenKind, e.g. TkThen -> "Then",
' TkFor -> "For", TkIntLit -> "IntLit". Used by the parse-error diagnostics so
' that the compiler (and a language model reading the output) sees the token
' type name instead of a raw integer id like "Token 51". Unknown kinds fall
' back to "Unknown".
Public Function TokenKindName(kind As Integer) As String
  Match kind With
    Case TkEof Then Return "Eof"
    Case TkNewline Then Return "Newline"
    Case TkIdent Then Return "Ident"
    Case TkIntLit Then Return "IntLit"
    Case TkStrLit Then Return "StrLit"
    Case TkFloatLit Then Return "FloatLit"
    Case TkInclude Then Return "Include"
    Case TkPublic Then Return "Public"
    Case TkPrivate Then Return "Private"
    Case TkInternal Then Return "Internal"
    Case TkImport Then Return "Import"
    Case TkDeclare Then Return "Declare"
    Case TkStructure Then Return "Structure"
    Case TkEnum Then Return "Enum"
    Case TkStatic Then Return "Static"
    Case TkFunction Then Return "Function"
    Case TkSub Then Return "Sub"
    Case TkEnd Then Return "End"
    Case TkDim Then Return "Dim"
    Case TkAs Then Return "As"
    Case TkByRef Then Return "ByRef"
    Case TkWith Then Return "With"
    Case TkReturn Then Return "Return"
    Case TkTest Then Return "Test"
    Case TkAssert Then Return "Assert"
    Case TkVolatile Then Return "Volatile"
    Case TkInteger Then Return "Integer"
    Case TkByte Then Return "Byte"
    Case TkShort Then Return "Short"
    Case TkLong Then Return "Long"
    Case TkBoolean Then Return "Boolean"
    Case TkPointer Then Return "Pointer"
    Case TkArena Then Return "Arena"
    Case TkNothing Then Return "Nothing"
    Case TkSingle Then Return "Single"
    Case TkDouble Then Return "Double"
    Case TkString Then Return "String"
    Case TkTrue Then Return "True"
    Case TkFalse Then Return "False"
    Case TkSizeOf Then Return "SizeOf"
    Case TkArenaAlloc Then Return "ArenaAlloc"
    Case TkHeapAlloc Then Return "HeapAlloc"
    Case TkHeapRealloc Then Return "HeapRealloc"
    Case TkVolatileLoad Then Return "VolatileLoad"
    Case TkVolatileStore Then Return "VolatileStore"
    Case TkIf Then Return "If"
    Case TkThen Then Return "Then"
    Case TkElse Then Return "Else"
    Case TkWhile Then Return "While"
    Case TkDo Then Return "Do"
    Case TkFor Then Return "For"
    Case TkTo Then Return "To"
    Case TkSelect Then Return "Select"
    Case TkCase Then Return "Case"
    Case TkMatch Then Return "Match"
    Case TkWhen Then Return "When"
    Case TkAnd Then Return "And"
    Case TkOr Then Return "Or"
    Case TkNot Then Return "Not"
    Case TkMod Then Return "Mod"
    Case TkXor Then Return "Xor"
    Case TkShl Then Return "Shl"
    Case TkShr Then Return "Shr"
    Case TkLParen Then Return "LParen"
    Case TkRParen Then Return "RParen"
    Case TkComma Then Return "Comma"
    Case TkDot Then Return "Dot"
    Case TkEllipsis Then Return "Ellipsis"
    Case TkEq Then Return "Eq"
    Case TkNeq Then Return "Neq"
    Case TkLt Then Return "Lt"
    Case TkGt Then Return "Gt"
    Case TkLe Then Return "Le"
    Case TkGe Then Return "Ge"
    Case TkPlus Then Return "Plus"
    Case TkMinus Then Return "Minus"
    Case TkStar Then Return "Star"
    Case TkSlash Then Return "Slash"
    Case TkAmp Then Return "Amp"
    Case TkInterpStart Then Return "InterpStart"
    Case TkInterpExprStart Then Return "InterpExprStart"
    Case TkAddressOf Then Return "AddressOf"
    Case TkPtrRead Then Return "PtrRead"
    Case TkPtrWrite Then Return "PtrWrite"
    Case TkPtrAdd Then Return "PtrAdd"
    Case TkLabel Then Return "Label"
    Case TkGoTo Then Return "GoTo"
    Case TkAsync Then Return "Async"
    Case TkAwait Then Return "Await"
    Case TkTask Then Return "Task"
    Case TkInterpExprEnd Then Return "InterpExprEnd"
    Case TkInterpEnd Then Return "InterpEnd"
    Case TkBreak Then Return "Break"
    Case TkContinue Then Return "Continue"
    Case TkOperator Then Return "Operator"
    Case TkOf Then Return "Of"
    Case TkUnion Then Return "Union"
    Case TkDefer Then Return "Defer"
    Case TkFuncPtr Then Return "FuncPtr"
    Case TkSubPtr Then Return "SubPtr"
    Case TkAtomicLoad Then Return "AtomicLoad"
    Case TkAtomicStore Then Return "AtomicStore"
    Case TkAtomicAdd Then Return "AtomicAdd"
    Case TkAtomicSub Then Return "AtomicSub"
    Case TkAtomicExchange Then Return "AtomicExchange"
    Case TkAtomicCas Then Return "AtomicCas"
    Case TkAtomicFence Then Return "AtomicFence"
    Case TkDescription Then Return "Description"
    Case TkUByte Then Return "UByte"
    Case TkUShort Then Return "UShort"
    Case TkUInt Then Return "UInt"
    Case TkULong Then Return "ULong"
    Case TkAlias Then Return "Alias"
    Case TkExtern Then Return "Extern"
    Case TkNotTailCall Then Return "@not-tail-call"
    Case _ Then Return "Unknown"
  End Match
End Function
