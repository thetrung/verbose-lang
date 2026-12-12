' Pure-VerBose test suite for std/time.vb
'
' The UTC stamps are exact (three known epochs, one a leap day); the local
' stamp is checked for shape only — the machine's zone decides its value.

Include "../std/time.vb"
Include "harness.vb"

Declare Function strcmp(a, b As Pointer) As Integer

Test "TimeNow is sane"
  Assert TimeNow() > 1700000000, "the epoch should be past 2023"
End Test

Test "TimeStamp UTC is exact"
  Dim buf(32) As Byte
  Assert TimeStamp(0, AddressOf(buf(0)), 32, False) = 19
  Assert strcmp(AddressOf(buf(0)), "1970-01-01 00:00:00") = 0
  Assert TimeStamp(951782400, AddressOf(buf(0)), 32, False) = 19
  Assert strcmp(AddressOf(buf(0)), "2000-02-29 00:00:00") = 0, "the leap day"
  Assert TimeStamp(1797086668, AddressOf(buf(0)), 32, False) = 19
  Assert strcmp(AddressOf(buf(0)), "2026-12-12 14:44:28") = 0
End Test

Test "TimeStamp cap and clock contracts"
  Dim buf(8) As Byte
  Assert TimeStamp(0, AddressOf(buf(0)), 8, False) = -1, "a cap below the stamp is -1"
  Dim tmBuf(64) As Byte
  Assert TimeBreakdown(0, AddressOf(tmBuf(0)), False), "gmtime_r fills the buffer"
  Assert StrfTime(AddressOf(buf(0)), 4, "%Y-%m-%d %H:%M:%S", AddressOf(tmBuf(0))) = 0, "strftime: too small writes nothing"
End Test

Test "local stamp shape (zone-independent)"
  Dim buf(32) As Byte
  Assert TimeStampNow(AddressOf(buf(0)), 32, True) = 19
  Assert (Long(buf(4)) And 255) = 45, "dash after the year"
  Assert (Long(buf(7)) And 255) = 45, "dash after the month"
  Assert (Long(buf(10)) And 255) = 32, "space before the hour"
  Assert (Long(buf(13)) And 255) = 58, "colon"
  Assert (Long(buf(16)) And 255) = 58, "colon"
  Dim i As Integer = 0
  While i < 19 Do
    Dim c As Integer = Long(buf(i)) And 255
    If (i = 4) Or (i = 7) Then
      Assert c = 45
    Else
      If i = 10 Then
        Assert c = 32
      Else
        If (i = 13) Or (i = 16) Then
          Assert c = 58
        Else
          Assert (c >= 48) And (c <= 57), "a digit where a digit belongs"
        End If
      End If
    End If
    i = i + 1
  End While
End Test

Test "TimeMonoMs advances and never goes backward"
  Dim a As Long = TimeMonoMs()
  Assert a > 0, "the monotonic clock is past boot"
  Dim b As Long = TimeMonoMs()
  Assert b >= a, "the monotonic clock never goes backward"
  Assert TimeSleepUs(20000), "the sleep completed (rc 0)"
  Dim c As Long = TimeMonoMs()
  Assert c >= a + 15, "20 ms of sleep advanced the monotonic clock"
  Assert TimeSleepUs(1000), "a 1 ms sleep completes"
End Test
