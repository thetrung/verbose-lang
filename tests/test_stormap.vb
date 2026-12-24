' VerBose Test Suite: StrMap(Of T) string-key hash map (std/stormap.vb, v0.20.0).
' Open-addressing with tombstones, FNV-1a hash, StrEq comparison, auto-growth.

Include "../std/stormap.vb"
Include "harness.vb"

Test "StrMap(Of Integer) put, get, update, has, remove"
  Dim a As Arena = ArenaCreate(4096)
  Dim m As StrMap(Of Integer) = StrMapNew(Of Integer)(ByRef a, 8)
  Assert StrMapPut(ByRef m, ByRef a, "alpha", 1)
  Assert StrMapPut(ByRef m, ByRef a, "beta", 2)
  Assert StrMapPut(ByRef m, ByRef a, "gamma", 3)
  Assert StrMapLen(ByRef m) = 3
  Dim out As Integer = 0
  Assert StrMapGet(ByRef m, "beta", ByRef out) And (out = 2)
  Assert Not StrMapGet(ByRef m, "missing", ByRef out), "missing key must miss"
  Assert StrMapHas(ByRef m, "alpha")
  Assert Not StrMapHas(ByRef m, "delta")
  Assert StrMapPut(ByRef m, ByRef a, "alpha", 99), "update existing key"
  Assert StrMapLen(ByRef m) = 3, "update does not grow count"
  Assert StrMapGet(ByRef m, "alpha", ByRef out) And (out = 99)
  Assert StrMapRemove(ByRef m, "beta")
  Assert Not StrMapHas(ByRef m, "beta"), "removed key misses"
  Assert Not StrMapRemove(ByRef m, "beta"), "double remove fails"
  Assert StrMapLen(ByRef m) = 2
  Assert StrMapPut(ByRef m, ByRef a, "beta", 22), "reinsert after tombstone"
  Assert StrMapGet(ByRef m, "beta", ByRef out) And (out = 22)
End Test

Test "StrMap auto-grows past the initial capacity"
  Dim a As Arena = ArenaCreate(65536)
  Dim m As StrMap(Of Integer) = StrMapNew(Of Integer)(ByRef a, 4)
  Dim keys(20) As Pointer
  Dim i As Integer = 0
  While i < 20 Do
    keys(i) = IntToStr(ByRef a, i)
    Assert StrMapPut(ByRef m, ByRef a, keys(i), i * 10)
    i = i + 1
  End While
  Assert StrMapLen(ByRef m) = 20, "all 20 keys present after growth"
  Dim out As Integer = 0
  i = 0
  While i < 20 Do
    Assert StrMapGet(ByRef m, keys(i), ByRef out) And (out = i * 10), "key survives growth"
    i = i + 1
  End While
End Test

Test "StrMap(Of Pointer) stores string values"
  Dim a As Arena = ArenaCreate(4096)
  Dim m As StrMap(Of Pointer) = StrMapNew(Of Pointer)(ByRef a, 4)
  Assert StrMapPut(ByRef m, ByRef a, "name", "verbose")
  Assert StrMapPut(ByRef m, ByRef a, "lang", "vb")
  Dim out As Pointer = 0
  Assert StrMapGet(ByRef m, "name", ByRef out) And StrEq(out, "verbose")
  Assert StrMapGet(ByRef m, "lang", ByRef out) And StrEq(out, "vb")
End Test

Test "StrMap(Of Long) and null-key rejection"
  Dim a As Arena = ArenaCreate(4096)
  Dim m As StrMap(Of Long) = StrMapNew(Of Long)(ByRef a, 4)
  Assert StrMapPut(ByRef m, ByRef a, "big", 5000000000)
  Dim out As Long = 0
  Assert StrMapGet(ByRef m, "big", ByRef out) And (out = 5000000000)
  Assert Not StrMapPut(ByRef m, ByRef a, 0, 1), "null key rejected"
  Assert Not StrMapGet(ByRef m, 0, ByRef out), "null key lookup fails"
End Test

Test "StrMapNew with non-positive capacity returns an empty map"
  Dim a As Arena = ArenaCreate(1024)
  Dim m As StrMap(Of Integer) = StrMapNew(Of Integer)(ByRef a, 0)
  Assert m.cap = 0
  Assert m.count = 0
  Assert Not StrMapPut(ByRef m, ByRef a, "x", 1), "put on empty map fails"
  Dim out As Integer = 0
  Assert Not StrMapGet(ByRef m, "x", ByRef out), "get on empty map fails"
End Test

Test "StrMap(Of Double) and empty-string key"
  Dim a As Arena = ArenaCreate(4096)
  Dim m As StrMap(Of Double) = StrMapNew(Of Double)(ByRef a, 4)
  Assert StrMapPut(ByRef m, ByRef a, "", 1.5), "empty string is a valid key"
  Dim out As Double = 0.0
  Assert StrMapGet(ByRef m, "", ByRef out) And (out = 1.5)
  Assert StrMapPut(ByRef m, ByRef a, "pi", 3.14159)
  Assert StrMapGet(ByRef m, "pi", ByRef out) And (out = 3.14159)
End Test