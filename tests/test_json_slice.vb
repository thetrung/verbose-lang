' VerBose Test Suite: JsonParseSlice (std/json_parser.vb, v0.20.0).
' Bracket-match one JSON value inside a larger document and parse only that
' slice, with a node cap proportional to the slice.

Include "../std/json.vb"
Include "harness.vb"

Test "JsonFindValueEnd locates a top-level object inside a document"
  Dim src As Pointer = "{\"a\":1,\"b\":[10,20],\"c\":2} trailing"
  Dim endPos As Integer = JsonFindValueEnd(src, 0)
  Assert endPos = 25, "end is just past the closing brace"
  Dim a As Arena = ArenaCreate(4096)
  Dim doc As JsonDoc = JsonParseSlice(ByRef a, src, 0, endPos)
  Assert doc.ok
  Assert JsonGetInt(ByRef doc, doc.root, "a", -1) = 1
  Assert JsonGetInt(ByRef doc, doc.root, "c", -1) = 2
End Test

Test "JsonFindValueEnd handles nested brackets and strings with escapes"
  Dim src As Pointer = "{\"k\":\"a\\\"}b\",\"arr\":[[1,2],{\"x\":3}]} rest"
  Dim endPos As Integer = JsonFindValueEnd(src, 0)
  Assert endPos = StrLen("{\"k\":\"a\\\"}b\",\"arr\":[[1,2],{\"x\":3}]}")
  Dim a As Arena = ArenaCreate(4096)
  Dim doc As JsonDoc = JsonParseSlice(ByRef a, src, 0, endPos)
  Assert doc.ok
  Assert StrEq(JsonGetString(ByRef doc, doc.root, "k", ""), "a\"}b")
  Assert JsonGetInt(ByRef doc, doc.root, "arr", -1) = -1, "arr is an array, not an int"
End Test

Test "JsonParseSlice parses a mid-document slice starting at an offset"
  Dim src As Pointer = "prefix 42, [1, 2], \"hello\" end"
  Dim start As Integer = 7
  Dim endPos As Integer = JsonFindValueEnd(src, start)
  Assert endPos = 9, "scalar 42 ends at the comma"
  Dim a As Arena = ArenaCreate(1024)
  Dim doc As JsonDoc = JsonParseSlice(ByRef a, src, start, endPos)
  Assert doc.ok
  Assert JsonKindOf(ByRef doc, doc.root) = JsonInt
  Assert JsonAsInt(ByRef doc, doc.root, -1) = 42
End Test

Test "JsonFindValueEnd returns -1 for unterminated values"
  Assert JsonFindValueEnd("{\"a\":1", 0) = -1, "unterminated object"
  Assert JsonFindValueEnd("\"abc", 0) = -1, "unterminated string"
  Assert JsonFindValueEnd("", 0) = -1, "empty input"
  Assert JsonFindValueEnd("[1,2", 0) = -1, "unterminated array"
End Test

Test "JsonParseSlice rejects a slice that does not end at a value boundary"
  Dim src As Pointer = "{\"a\":1}"
  Dim a As Arena = ArenaCreate(1024)
  Dim doc As JsonDoc = JsonParseSlice(ByRef a, src, 0, 5)
  Assert Not doc.ok, "truncated slice must fail"
End Test

Test "JsonParseFlatMap parses a flat object with mixed value kinds"
  Dim src As Pointer = "{ \"a\": 1, \"b\": \"hi\", \"c\": [1, 2], \"d\": {\"x\": true}, \"e\": null, \"f\": -42 }"
  Dim a As Arena = ArenaCreate(4096)
  Dim doc As JsonDoc = JsonParseFlatMap(ByRef a, src, 6)
  Assert doc.ok
  Assert JsonIsObject(ByRef doc, doc.root)
  Assert JsonLen(ByRef doc, doc.root) = 6
  Assert JsonGetInt(ByRef doc, doc.root, "a", -1) = 1
  Assert StrEq(JsonGetString(ByRef doc, doc.root, "b", ""), "hi")
  Assert JsonKindOf(ByRef doc, JsonGet(ByRef doc, doc.root, "c")) = JsonArray
  Assert JsonLen(ByRef doc, JsonGet(ByRef doc, doc.root, "c")) = 2
  Dim did As Integer = JsonGet(ByRef doc, doc.root, "d")
  Assert JsonKindOf(ByRef doc, did) = JsonObject
  Assert JsonGetBool(ByRef doc, did, "x", False) = True
  Assert JsonIsNull(ByRef doc, JsonGet(ByRef doc, doc.root, "e"))
  Assert JsonAsLong(ByRef doc, JsonGet(ByRef doc, doc.root, "f"), 0) = -42
End Test

Test "JsonParseFlatMap iterates keys in document order"
  Dim src As Pointer = "{\"z\":1,\"m\":2,\"a\":3}"
  Dim a As Arena = ArenaCreate(1024)
  Dim doc As JsonDoc = JsonParseFlatMap(ByRef a, src, 3)
  Assert doc.ok
  Dim i1 As Integer = JsonFirst(ByRef doc, doc.root)
  Assert StrEq(JsonKey(ByRef doc, i1), "z")
  Dim i2 As Integer = JsonNext(ByRef doc, i1)
  Assert StrEq(JsonKey(ByRef doc, i2), "m")
  Dim i3 As Integer = JsonNext(ByRef doc, i2)
  Assert StrEq(JsonKey(ByRef doc, i3), "a")
  Assert JsonNext(ByRef doc, i3) = -1
End Test

Test "JsonParseFlatMap accepts an empty object"
  Dim src As Pointer = "{}"
  Dim a As Arena = ArenaCreate(1024)
  Dim doc As JsonDoc = JsonParseFlatMap(ByRef a, src, 4)
  Assert doc.ok
  Assert JsonIsObject(ByRef doc, doc.root)
  Assert JsonLen(ByRef doc, doc.root) = 0
End Test

Test "JsonParseFlatMap fails loudly on malformed input and cap overflow"
  Dim a As Arena = ArenaCreate(4096)
  Dim d1 As JsonDoc = JsonParseFlatMap(ByRef a, "{\"a\":1} trailing", 4)
  Assert Not d1.ok, "trailing data must fail"
  Dim d2 As JsonDoc = JsonParseFlatMap(ByRef a, "[1,2]", 4)
  Assert Not d2.ok, "non-object root must fail"
  Dim d3 As JsonDoc = JsonParseFlatMap(ByRef a, "{\"a\":1,\"b\":2}", 1)
  Assert Not d3.ok, "more entries than maxEntries must fail"
  Dim d4 As JsonDoc = JsonParseFlatMap(ByRef a, "{\"a\" 1}", 4)
  Assert Not d4.ok, "missing colon must fail"
  Dim d5 As JsonDoc = JsonParseFlatMap(ByRef a, "{\"a\":1,\"b\":2", 4)
  Assert Not d5.ok, "unterminated object must fail"
End Test
