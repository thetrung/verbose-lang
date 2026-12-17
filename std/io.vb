' VerBose Standard Library: Arena-backed File & Console I/O (std/io.vb)
'
' Size tier: every length/offset that describes a FILE is Long (i64 on every
' target, arm-m included — same lowering span.vb and the arena runtime use),
' so files past 2 GiB round-trip intact. Index/count tier (string bytes, line
' buffers, element counts) stays Integer: 32-bit is the right width there and
' keeps arm-m code compact. Do not silently narrow a Long size back to
' Integer; cast explicitly when a 2 GiB cap is genuinely intended.

' FILE* tier: Fopen/Fclose/Fseek/Ftell/Fread/Fwrite/Remove are compiler
' built-ins (v0.18.3) and need no Declare. strlen stays a Declare because
' std/strings_core.vb shadows the built-in StrLen with an Integer tier, and
' fflush has no built-in twin.
Declare Function strlen(s As Pointer) As Long
Declare Function fflush(fp As Pointer) As Integer

Public Structure IoBuf
  Dim data As Pointer
  Dim length As Long
  Dim ok As Boolean
End Structure

Private Function IoFailBuf() As IoBuf
  Dim b As IoBuf With ( data = 0, length = 0, ok = False )
  Return b
End Function

Public Function IoReadFile(ByRef a As Arena, path As Pointer) As IoBuf
  If IsNull(path) Then
    Return IoFailBuf()
  End If

  Dim fp As Pointer = Fopen(path, "rb")
  If IsNull(fp) Then
    Return IoFailBuf()
  End If

  If Fseek(fp, 0, 2) <> 0 Then
    Fclose(fp)
    Return IoFailBuf()
  End If

  Dim fsizeLong As Long = Ftell(fp)
  If fsizeLong < 0 Then
    Fclose(fp)
    Return IoFailBuf()
  End If

  If Fseek(fp, 0, 0) <> 0 Then
    Fclose(fp)
    Return IoFailBuf()
  End If

  Dim fsize As Long = fsizeLong
  Dim buf As Pointer = ArenaAllocBytes(ByRef a, fsize + 1)
  If IsNull(buf) Then
    Fclose(fp)
    Return IoFailBuf()
  End If

  If fsize > 0 Then
    Dim nread As Long = Fread(buf, 1, fsizeLong, fp)
    If nread < 0 Then
      Fclose(fp)
      Return IoFailBuf()
    End If
    If nread < fsizeLong Then
      fsize = nread
    End If
  End If

  buf(fsize) = 0
  Fclose(fp)

  Dim res As IoBuf With ( data = buf, length = fsize, ok = True )
  Return res
End Function

Public Function IoWriteFile(path, data As Pointer, length As Long) As Boolean
  If IsNull(path) Then
    Return False
  End If
  If length < 0 Then
    Return False
  End If
  If length > 0 Then
    If IsNull(data) Then
      Return False
    End If
  End If

  Dim fp As Pointer = Fopen(path, "wb")
  If IsNull(fp) Then
    Return False
  End If

  Dim ok As Boolean = True
  If length > 0 Then
    Dim want As Long = length
    Dim written As Long = Fwrite(data, 1, want, fp)
    If written <> want Then
      ok = False
    End If
  End If

  If Fclose(fp) <> 0 Then
    ok = False
  End If
  Return ok
End Function

Private Function IoWriteMode(path, text, mode As Pointer) As Boolean
  If IsNull(path) Then
    Return False
  End If
  If IsNull(text) Then
    Return False
  End If

  Dim fp As Pointer = Fopen(path, mode)
  If IsNull(fp) Then
    Return False
  End If

  Dim slen As Long = strlen(text)
  Dim ok As Boolean = True
  If slen > 0 Then
    Dim written As Long = Fwrite(text, 1, slen, fp)
    If written <> slen Then
      ok = False
    End If
  End If

  If Fclose(fp) <> 0 Then
    ok = False
  End If
  Return ok
End Function

Public Function IoWriteText(path, text As Pointer) As Boolean
  Return IoWriteMode(path, text, "wb")
End Function

Public Function IoAppendText(path, text As Pointer) As Boolean
  Return IoWriteMode(path, text, "ab")
End Function

Public Function IoFileExists(path As Pointer) As Boolean
  If IsNull(path) Then
    Return False
  End If
  Dim fp As Pointer = Fopen(path, "rb")
  If IsNull(fp) Then
    Return False
  End If
  Fclose(fp)
  Return True
End Function

Public Function IoFileSize(path As Pointer) As Long
  If IsNull(path) Then
    Return -1
  End If
  Dim fp As Pointer = Fopen(path, "rb")
  If IsNull(fp) Then
    Return -1
  End If
  If Fseek(fp, 0, 2) <> 0 Then
    Fclose(fp)
    Return -1
  End If
  Dim sz As Long = Ftell(fp)
  Fclose(fp)
  Return sz
End Function

Public Function IoRemoveFile(path As Pointer) As Boolean
  If IsNull(path) Then
    Return False
  End If
  Return Remove(path) = 0
End Function

Public Sub IoPrint(s As Pointer)
  If IsNull(s) Then
    Return
  End If
  Printf("%s", s)
  fflush(0)
End Sub

Public Sub IoPrintLn(s As Pointer)
  If Not IsNull(s) Then
    Printf("%s\n", s)
  Else
    Printf("\n")
  End If
  fflush(0)
End Sub

Public Function IoReadLine(ByRef a As Arena, fp As Pointer) As IoBuf
  If IsNull(fp) Then
    Return IoFailBuf()
  End If

  Dim c As Integer = Getc(fp)
  If c < 0 Then
    Return IoFailBuf()
  End If

  Dim stackBuf(4096) As Byte
  Dim curBuf As Pointer = stackBuf
  Dim curCap As Integer = 4096
  Dim length As Integer = 0
  Dim inArena As Boolean = False

  Dim reading As Boolean = True
  While reading Do
    If c < 0 Then
      reading = False
    Else
      If c = 10 Then
        reading = False
      Else
        If (length + 1) >= curCap Then
          Dim newCap As Integer = curCap * 2
          Dim nextBuf As Pointer = ArenaAllocBytes(ByRef a, newCap)
          If IsNull(nextBuf) Then
            Return IoFailBuf()
          End If
          Dim i As Integer = 0
          While i < length Do
            nextBuf(i) = curBuf(i)
            i = i + 1
          End While
          curBuf = nextBuf
          curCap = newCap
          inArena = True
        End If
        curBuf(length) = c
        length = length + 1
        c = Getc(fp)
      End If
    End If
  End While

  If length > 0 Then
    Dim last As Integer = curBuf(length - 1) And 255
    If last = 13 Then
      length = length - 1
    End If
  End If

  If Not inArena Then
    Dim outBuf As Pointer = ArenaAllocBytes(ByRef a, length + 1)
    If IsNull(outBuf) Then
      Return IoFailBuf()
    End If
    Dim j As Integer = 0
    While j < length Do
      outBuf(j) = curBuf(j)
      j = j + 1
    End While
    curBuf = outBuf
  End If

  curBuf(length) = 0
  Dim res As IoBuf With ( data = curBuf, length = length, ok = True )
  Return res
End Function

' =============================================================================
' Offset writes and fd-level I/O (the engine-supervisor and log seams).
'
' The path-level API above covers whole-file work; two shapes kept landing
' as raw libc declarations at every consumer (verbose-basalt's engine
' protocol loops, its serve journal, the test pack builders): writing at an
' offset, and reading/writing a raw fd with the partial-transfer loops a
' pipe demands. They live here now, so no consumer declares libc itself.
'
' The O_* constants carry the LINUX bit values (x86_64/aarch64 agree).
' macOS/Darwin numbers them differently (O_CREAT 512, O_TRUNC 1024,
' O_APPEND 8, O_EXCL 2048); IoFdOpen translates the logical IoO_* bits to
' the native ones on Darwin, so callers pass the IoO_* names unchanged on
' every hosted target. The accmode bits (0/1/2) are identical everywhere.
' =============================================================================

' open() is VARIADIC in C (int open(const char*, int, ...)): the mode
' argument is only read with O_CREAT, via va_arg. Calling it through a
' non-variadic prototype loses the mode on arm64 Darwin — verified on a
' real M4: mode 420 came out as a 0600 file, mode 511 as 001 with open()
' returning -1, and the fdio suite died there (the created file came out
' mode 000, so every reopen hit EACCES — "exists=0" was a Fopen failure,
' not a missing file). The variadic prototype (`...`) is the fix; it also
' reproduces at -O0, so it is a call-shape issue, not optimization.
' The @not-tail-call tag stays as hardening (volatile barrier keeps the
' call out of tail position). uname stays untagged: it is only ever used
' in condition position, never tail position.
Declare @not-tail-call Function open(path As Pointer, flags As Integer, ...) As Integer
Declare @not-tail-call Function close(fd As Integer) As Integer
Declare @not-tail-call Function read(fd As Integer, buf As Pointer, count As Long) As Long
Declare @not-tail-call Function write(fd As Integer, buf As Pointer, count As Long) As Long
Declare @not-tail-call Function lseek(fd As Integer, offset As Long, whence As Integer) As Long
Declare Function uname(buf As Pointer) As Integer

Public Static IoO_RDONLY As Integer = 0
Public Static IoO_WRONLY As Integer = 1
Public Static IoO_RDWR As Integer = 2
Public Static IoO_CREAT As Integer = 64
Public Static IoO_EXCL As Integer = 128
Public Static IoO_TRUNC As Integer = 512
Public Static IoO_APPEND As Integer = 1024

' Writes length bytes at offset in path (the file must exist for "r+b";
' a missing file is created with "w+b" and zero-extended by the seek).
' True on success.
Public Function IoWriteAt(path As Pointer, offset As Long, data As Pointer, length As Long) As Boolean
  If IsNull(path) Then
    Return False
  End If
  If offset < 0 Then
    Return False
  End If
  If (length < 0) Or ((length > 0) And IsNull(data)) Then
    Return False
  End If
  Dim fp As Pointer = Fopen(path, "r+b")
  If IsNull(fp) Then
    fp = Fopen(path, "w+b")
    If IsNull(fp) Then
      Return False
    End If
  End If
  If Fseek(fp, offset, 0) <> 0 Then
    Fclose(fp)
    Return False
  End If
  Dim ok As Boolean = True
  If length > 0 Then
    Dim w As Long = Fwrite(data, 1, length, fp)
    If w <> length Then
      ok = False
    End If
  End If
  Fclose(fp)
  Return ok
End Function

' True on macOS/Darwin: uname's sysname (offset 0 of the struct on both
' Linux and macOS) reads "Darwin" there and "Linux" here. Resolved once per
' process and cached in a Static.
Public Function IoIsDarwin() As Boolean
  Static cached As Integer = -1
  If cached >= 0 Then
    Return cached = 1
  End If
  cached = 0
  ' uname fills the whole utsname struct (390 bytes on Linux, 1280 on
  ' macOS) — the buffer must be big enough for the full write, not just
  ' the four sysname bytes we read.
  Dim nb(2048) As Byte
  If uname(AddressOf(nb(0))) = 0 Then
    If (nb(0) = 68) And (nb(1) = 97) And (nb(2) = 114) And (nb(3) = 119) Then
      cached = 1
    End If
  End If
  Return cached = 1
End Function

' Opens path with the O_* flags (mode for O_CREAT). The fd, or -1.
'
' The IoO_* constants carry the LINUX bits; on Darwin the flags are
' translated to the native ones (O_CREAT 512, O_EXCL 2048, O_TRUNC 1024,
' O_APPEND 8 — accmode 0/1/2 is identical everywhere), so callers pass the
' IoO_* names unchanged on every hosted target.
Public Function IoFdOpen(path As Pointer, flags As Integer, mode As Integer) As Integer
  Dim result As Integer
  If IoIsDarwin() Then
    Dim native As Integer = flags And 3
    If (flags And IoO_CREAT) <> 0 Then
      native = native Or 512
    End If
    If (flags And IoO_EXCL) <> 0 Then
      native = native Or 2048
    End If
    If (flags And IoO_TRUNC) <> 0 Then
      native = native Or 1024
    End If
    If (flags And IoO_APPEND) <> 0 Then
      native = native Or 8
    End If
    result = open(path, native, mode)
  Else
    result = open(path, flags, mode)
  End If
  ' The open() prototype carries @not-tail-call: codegen emits a volatile
  ' store/load barrier around every open() call, so clang -O2 cannot tail-call
  ' into it (the arm64 Darwin tail call to variadic open() misbehaves at -O2).
  Return result
End Function

' Closes fd: 0 on success, -1 on failure.
Public Function IoFdClose(fd As Integer) As Integer
  Return close(fd)
End Function

' Moves the fd's offset (whence: 0 set, 1 cur, 2 end). The new offset, or
' -1 on failure.
Public Function IoFdSeek(fd As Integer, offset As Long, whence As Integer) As Long
  Return lseek(fd, offset, whence)
End Function

' One read from fd: the bytes read, 0 at EOF, -1 on error. Pipe readers
' loop on this (the engine supervisor's line reader is the shape).
Public Function IoFdRead(fd As Integer, buf As Pointer, count As Long) As Long
  Return read(fd, buf, count)
End Function

' Writes every byte (the partial-write loop a pipe demands): True when all
' length bytes went out, False on any error.
Public Function IoFdWriteAll(fd As Integer, data As Pointer, length As Long) As Boolean
  Dim off As Long = 0
  While off < length Do
    Dim w As Long = write(fd, PtrAdd(data, off), length - off)
    If w <= 0 Then
      Return False
    End If
    off = off + w
  End While
  Return True
End Function

' =============================================================================
' I/O multiplexing (poll) — the fd-wait seam for engine supervisors and
' request loops: wait for readiness with a timeout instead of blocking a
' pipe read forever. The pollfd layout {int fd; short events; short
' revents} is 8 bytes on every hosted target; the POLL* values are
' POSIX-uniform (unlike the O_* set above — no macOS note needed here).
' =============================================================================

Declare @not-tail-call Function poll(fds As Pointer, nfds As Integer, timeoutMs As Integer) As Integer

Public Static IoPollIn As Integer = 1      ' POLLIN
Public Static IoPollOut As Integer = 4     ' POLLOUT
Public Static IoPollErr As Integer = 8     ' POLLERR
Public Static IoPollHup As Integer = 16    ' POLLHUP
Public Static IoPollNval As Integer = 32   ' POLLNVAL

' Writes one pollfd entry at buf[idx*8]: fd (i32 LE) at +0, events (i16
' LE) at +4, revents zeroed at +6.
Public Sub IoPollSet(buf As Pointer, idx As Integer, fd As Integer, events As Integer)
  Dim b As Integer = idx * 8
  buf(b) = Byte(fd And 255)
  buf(b + 1) = Byte((fd Shr 8) And 255)
  buf(b + 2) = Byte((fd Shr 16) And 255)
  buf(b + 3) = Byte((fd Shr 24) And 255)
  buf(b + 4) = Byte(events And 255)
  buf(b + 5) = Byte((events Shr 8) And 255)
  buf(b + 6) = 0
  buf(b + 7) = 0
End Sub

' The revents field poll filled in for entry idx (what actually happened).
Public Function IoPollEvents(buf As Pointer, idx As Integer) As Integer
  Dim b As Integer = idx * 8 + 6
  Return (Long(buf(b)) And 255) Or ((Long(buf(b + 1)) And 255) Shl 8)
End Function

' Waits up to timeoutMs for any of the nfds entries in buf to become ready:
' the number of ready fds, 0 on timeout, -1 on error (C's contract).
'
' Quirk (verified against C ground truth, Linux): an invalid fd is NEVER an
' error (-1/EBADF). A negative fd is silently skipped — neither ready nor
' POLLNVAL, so the call just times out; a non-negative fd that cannot be
' opened comes back ready with POLLNVAL (IoPollNval) set in its revents.
' Read IoPollEvents per entry; never trust the ready count alone.
Public Function IoPollWait(buf As Pointer, nfds As Integer, timeoutMs As Integer) As Integer
  Return poll(buf, nfds, timeoutMs)
End Function
