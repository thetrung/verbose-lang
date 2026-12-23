' std/journal.vb test suite.

Include "harness.vb"
Include "../std/journal.vb"

Test "JournalLine appends UTC-stamped lines, creating the file"
  Dim a As Arena = ArenaCreate(65536)
  Dim path As Pointer = "/tmp/vb_journal_test.log"
  unlink(path)
  Assert JournalLine(ByRef a, path, "hello"), "first append"
  Assert JournalLine(ByRef a, path, "world"), "second append"
  Dim b As IoBuf = IoReadFile(ByRef a, path)
  Assert b.ok, "journal file readable"
  Assert ByteAt(b.data, 0) = 91, "line starts with '['"
  Assert (ByteAt(b.data, 1) = 50) And (ByteAt(b.data, 2) = 48) And (ByteAt(b.data, 3) = 50), "UTC 20xx stamp"
  Assert StrFind(b.data, "hello") > 0, "first body present"
  Assert StrFind(b.data, "world") > 0, "second body present"
  ' exactly two newline-terminated lines
  Dim nl As Integer = 0
  Dim i As Long = 0
  While i < b.length Do
    If ByteAt(b.data, i) = 10 Then
      nl = nl + 1
    End If
    i = i + 1
  End While
  Assert nl = 2, "one newline per JournalLine"
  unlink(path)
End Test

Test "JournalLine on a fresh path creates it"
  Dim a As Arena = ArenaCreate(65536)
  Dim path As Pointer = "/tmp/vb_journal_test2.log"
  unlink(path)
  Assert Not IoFileExists(path)
  Assert JournalLine(ByRef a, path, "first word"), "append creates file"
  Assert IoFileExists(path)
  unlink(path)
End Test