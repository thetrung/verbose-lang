' std/journal.vb — timestamped append-only journal lines (hosted).
'
' One line per call: "[YYYY-MM-DD HH:MM:SS] text\n", UTC stamp from
' time.vb (TimeStampNow), appended through io.vb (IoAppendText — the file
' is created on first write). No buffering, no rotation, no levels: callers
' that want levels prefix the text themselves. Deliberately tiny — the
' serve layers (verbose-basalt, verbose-qwen4) log session events through
' it so every service appends in the same shape.
'
' Hosted ONLY (needs a filesystem); not bare-metal arm-m safe.

Include "strings.vb"
Include "io.vb"
Include "time.vb"

' Append "[ts] text\n" (UTC stamp) to path; creates the file when absent.
' True on success. text is written verbatim — a caller that passes embedded
' newlines gets a multi-line entry (the stamp still marks the first line).
Public Function JournalLine(ByRef a As Arena, path As Pointer, text As Pointer) As Boolean
  Dim stamp(32) As Byte
  If TimeStampNow(AddressOf(stamp(0)), 32, False) <= 0 Then
    Return False
  End If
  Dim ts As Pointer = AddressOf(stamp(0))
  Dim nl(2) As Byte
  nl(0) = Byte(10)
  nl(1) = Byte(0)
  Dim line As Pointer = StrConcat3(ByRef a, "[", ts, "] ")
  If IsNull(line) Then
    Return False
  End If
  line = StrConcat(ByRef a, line, text)
  If IsNull(line) Then
    Return False
  End If
  line = StrConcat(ByRef a, line, AddressOf(nl(0)))
  If IsNull(line) Then
    Return False
  End If
  Return IoAppendText(path, line)
End Function