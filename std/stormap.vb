' VerBose Standard Library: StrMap(Of T) — string-key hash map.
' Arena-backed open-addressing with linear probing and tombstones
' (states: 0 = empty, 1 = occupied, 2 = tombstone). FNV-1a hash over the
' key bytes; keys compared with StrEq (null-safe). Auto-grows (doubles)
' when the load factor reaches 0.75, so a map can be filled incrementally
' without a pre-sized capacity. Null keys are rejected. Keys are stored
' as pointers (the caller owns the string lifetimes). Values are generic
' (monomorphized per T).

Include "strings_core.vb"

Public Structure StrMap(Of T)
  Dim keys As Pointer
  Dim vals As Pointer
  Dim states As Pointer
  Dim count, cap As Integer
End Structure

Private Function StrMapHash(key As Pointer, cap As Integer) As Integer
  ' FNV-1a 32-bit offset basis 0x811C9DC5 = 2166136261 — explicit Integer
  ' cast: the basis exceeds Integer.MaxValue and wraps by design (i32 hash).
  Dim h As Integer = Integer(2166136261)
  Dim i As Integer = 0
  Dim done As Boolean = False
  While Not done Do
    Dim b As Integer = ByteAt(key, i)
    If b = 0 Then
      done = True
    Else
      h = (h Xor b) * 16777619
      i = i + 1
    End If
  End While
  h = h And 2147483647
  Return h Mod cap
End Function

Private Function StrMapValid(Of T)(ByRef m As StrMap(Of T)) As Boolean
  If m.cap <= 0 Then
    Return False
  End If
  If IsNull(m.keys) Then
    Return False
  End If
  If IsNull(m.vals) Then
    Return False
  End If
  If IsNull(m.states) Then
    Return False
  End If
  Return True
End Function

' Insert (or update) one entry into a valid map without a growth check.
Private Function StrMapInsertRaw(Of T)(ByRef m As StrMap(Of T), key As Pointer, val As T) As Boolean
  Dim keysArr() As Pointer = m.keys
  Dim valsArr() As T = m.vals
  Dim statesArr() As Byte = m.states
  Dim startIdx As Integer = StrMapHash(key, m.cap)
  Dim firstTomb As Integer = -1
  Dim step As Integer = 0
  While step < m.cap Do
    Dim idx As Integer = (startIdx + step) Mod m.cap
    Dim st As Integer = statesArr(idx) And 255
    If st = 1 Then
      If StrEq(keysArr(idx), key) Then
        valsArr(idx) = val
        Return True
      End If
    Else
      If st = 0 Then
        Dim target As Integer = idx
        If firstTomb >= 0 Then
          target = firstTomb
        End If
        keysArr(target) = key
        valsArr(target) = val
        statesArr(target) = 1
        m.count = m.count + 1
        Return True
      Else
        If firstTomb < 0 Then
          firstTomb = idx
        End If
      End If
    End If
    step = step + 1
  End While
  If firstTomb >= 0 Then
    keysArr(firstTomb) = key
    valsArr(firstTomb) = val
    statesArr(firstTomb) = 1
    m.count = m.count + 1
    Return True
  End If
  Return False
End Function

Private Function StrMapGrow(Of T)(ByRef m As StrMap(Of T), ByRef a As Arena) As Boolean
  Dim newCap As Integer = m.cap * 2
  If newCap < 8 Then
    newCap = 8
  End If
  Dim oldKeys() As Pointer = m.keys
  Dim oldVals() As T = m.vals
  Dim oldStates() As Byte = m.states
  Dim oldCap As Integer = m.cap
  Dim oldCount As Integer = m.count
  Dim kBuf() As Pointer = ArenaAlloc(ByRef a, Pointer, newCap)
  Dim vBuf() As T = ArenaAlloc(ByRef a, T, newCap)
  Dim sBuf As Pointer = ArenaAllocBytes(ByRef a, newCap)
  If IsNull(kBuf) Or IsNull(vBuf) Or IsNull(sBuf) Then
    Return False
  End If
  m.keys = kBuf
  m.vals = vBuf
  m.states = sBuf
  m.count = 0
  m.cap = newCap
  Dim i As Integer = 0
  While i < oldCap Do
    Dim st As Integer = oldStates(i) And 255
    If st = 1 Then
      If Not StrMapInsertRaw(ByRef m, oldKeys(i), oldVals(i)) Then
        Return False
      End If
    End If
    i = i + 1
  End While
  Return m.count = oldCount
End Function

Public Function StrMapNew(Of T)(ByRef a As Arena, cap As Integer) As StrMap(Of T)
  Dim empty As StrMap(Of T)
  empty.count = 0
  empty.cap = 0
  If cap <= 0 Then
    Return empty
  End If
  Dim kBuf() As Pointer = ArenaAlloc(ByRef a, Pointer, cap)
  Dim vBuf() As T = ArenaAlloc(ByRef a, T, cap)
  Dim sBuf As Pointer = ArenaAllocBytes(ByRef a, cap)
  If IsNull(kBuf) Or IsNull(vBuf) Or IsNull(sBuf) Then
    Return empty
  End If
  Dim m As StrMap(Of T) With ( keys = kBuf, vals = vBuf, states = sBuf, count = 0, cap = cap )
  Return m
End Function

Public Function StrMapPut(Of T)(ByRef m As StrMap(Of T), ByRef a As Arena, key As Pointer, val As T) As Boolean
  If Not StrMapValid(ByRef m) Or IsNull(key) Then
    Return False
  End If
  If m.count * 4 >= m.cap * 3 Then
    If Not StrMapGrow(ByRef m, ByRef a) Then
      Return False
    End If
  End If
  Return StrMapInsertRaw(ByRef m, key, val)
End Function

Public Function StrMapGet(Of T)(ByRef m As StrMap(Of T), key As Pointer, ByRef outVal As T) As Boolean
  If Not StrMapValid(ByRef m) Or IsNull(key) Then
    Return False
  End If
  Dim keysArr() As Pointer = m.keys
  Dim valsArr() As T = m.vals
  Dim statesArr() As Byte = m.states
  Dim startIdx As Integer = StrMapHash(key, m.cap)
  Dim step As Integer = 0
  While step < m.cap Do
    Dim idx As Integer = (startIdx + step) Mod m.cap
    Dim st As Integer = statesArr(idx) And 255
    If st = 0 Then
      Return False
    End If
    If st = 1 Then
      If StrEq(keysArr(idx), key) Then
        outVal = valsArr(idx)
        Return True
      End If
    End If
    step = step + 1
  End While
  Return False
End Function

Public Function StrMapHas(Of T)(ByRef m As StrMap(Of T), key As Pointer) As Boolean
  Dim dummy As T
  Return StrMapGet(ByRef m, key, ByRef dummy)
End Function

Public Function StrMapRemove(Of T)(ByRef m As StrMap(Of T), key As Pointer) As Boolean
  If Not StrMapValid(ByRef m) Or IsNull(key) Then
    Return False
  End If
  Dim keysArr() As Pointer = m.keys
  Dim statesArr() As Byte = m.states
  Dim startIdx As Integer = StrMapHash(key, m.cap)
  Dim step As Integer = 0
  While step < m.cap Do
    Dim idx As Integer = (startIdx + step) Mod m.cap
    Dim st As Integer = statesArr(idx) And 255
    If st = 0 Then
      Return False
    End If
    If st = 1 Then
      If StrEq(keysArr(idx), key) Then
        statesArr(idx) = 2
        m.count = m.count - 1
        Return True
      End If
    End If
    step = step + 1
  End While
  Return False
End Function

Public Function StrMapLen(Of T)(ByRef m As StrMap(Of T)) As Integer
  Return m.count
End Function