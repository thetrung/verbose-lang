' std/time.vb — wall-clock time for hosted targets.
'
' A thin, safe layer over the real libc time symbols (1:1 Declare names):
' time, localtime_r, gmtime_r, strftime. Nothing here reads struct tm's
' internals: a caller gets a zeroed tm buffer (TimeBreakdown) and formats
' it with strftime (StrfTime / TimeStamp), so the layout of the nine ints,
' the gmtoff offset and the zone pointer never matters to this module.
' The one assumption: time_t is pointer-wide on every hosted target we
' support (Linux/macOS x86_64/aarch64: 8 bytes, i64), carried in Long —
' the io.vb/process.vb size-tier precedent.
'
' Hosted ONLY: not bare-metal arm-m safe (no OS clock there). Consumers
' that must stay arm-m-clean simply do not Include this module.

' --- libc FFI (real POSIX symbols) ---
Declare Function time(t As Pointer) As Long
Declare Function localtime_r(t As Pointer, tmOut As Pointer) As Pointer
Declare Function gmtime_r(t As Pointer, tmOut As Pointer) As Pointer
Declare Function strftime(buf As Pointer, max As Long, fmt As Pointer, tm As Pointer) As Long

' The current epoch second.
Public Function TimeNow() As Long
  Dim t As Long = 0
  time(AddressOf(t))
  Return t
End Function

' Break an epoch second into the caller's 64-byte tm buffer (zeroed
' first): localZone True for the machine's zone (localtime_r), False for
' UTC (gmtime_r). True on success; the buffer is then ready for StrfTime.
Public Function TimeBreakdown(t As Long, tmOut As Pointer, localZone As Boolean) As Boolean
  Dim i As Integer = 0
  While i < 64 Do
    tmOut(i) = 0
    i = i + 1
  End While
  If localZone Then
    Return Not IsNull(localtime_r(AddressOf(t), tmOut))
  End If
  Return Not IsNull(gmtime_r(AddressOf(t), tmOut))
End Function

' Format a tm buffer with strftime: at most cap - 1 chars + the NUL.
' The chars written, or 0 when the buffer was too small (C's contract);
' cap <= 0 writes nothing and returns 0.
Public Function StrfTime(buf As Pointer, cap As Long, fmt As Pointer, tm As Pointer) As Long
  If cap <= 0 Then
    Return 0
  End If
  Return strftime(buf, cap - 1, fmt, tm)
End Function

' The stamp shape every log line wants — "%Y-%m-%d %H:%M:%S" (19 chars +
' the NUL, so cap >= 20) — into buf. localZone True: the machine's zone.
' The chars written (19), or -1 on a too-small cap / a clock failure.
Public Function TimeStamp(t As Long, buf As Pointer, cap As Long, localZone As Boolean) As Long
  If cap < 20 Then
    Return -1
  End If
  Dim tmBuf(64) As Byte
  If Not TimeBreakdown(t, AddressOf(tmBuf(0)), localZone) Then
    Return -1
  End If
  Dim fmt As Pointer = "%Y-%m-%d %H:%M:%S"
  Dim n As Long = strftime(AddressOf(buf(0)), cap - 1, fmt, AddressOf(tmBuf(0)))
  If (n <= 0) Or (n > cap - 1) Then
    Return -1
  End If
  Return n
End Function

' TimeStamp for the current second.
Public Function TimeStampNow(buf As Pointer, cap As Long, localZone As Boolean) As Long
  Return TimeStamp(TimeNow(), buf, cap, localZone)
End Function
