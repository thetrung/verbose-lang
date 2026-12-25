' Pure-VerBose test suite for std/io.vb

Include "../std/io.vb"
Include "../std/process.vb"
Include "harness.vb"

Declare Function getpid() As Integer
Declare Function snprintf(buf As Pointer, sz As Long, fmt As Pointer, ...) As Integer
Declare Function strcmp(a, b As Pointer) As Integer
Declare Sub perror(msg As Pointer)

Private Sub MakeTmpPath(dst As Pointer, cap As Integer, tag As Pointer)
  Dim pid As Integer = getpid()
  snprintf(dst, cap, "/tmp/vb_std_io_%d_%s", pid, tag)
End Sub

Test "IoWriteText, IoFileExists, IoFileSize, IoReadFile, IoRemoveFile"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "basic.txt")
  IoRemoveFile(path)

  Assert Not IoFileExists(path), "file should not exist before write"
  Assert IoFileSize(path) = -1, "missing file size should be -1"

  Assert IoWriteText(path, "hello verbose"), "IoWriteText should succeed"
  Assert IoFileExists(path), "file should exist after write"
  Assert IoFileSize(path) = 13, "file size should be 13 bytes"

  Dim a As Arena = ArenaCreate(1024)
  Dim buf As IoBuf = IoReadFile(ByRef a, path)
  Assert buf.ok, "IoReadFile should succeed"
  Assert buf.length = 13, "IoReadFile length should be 13"
  Assert strcmp(buf.data, "hello verbose") = 0, "IoReadFile content mismatch"

  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path), "IoRemoveFile should succeed"
  Assert Not IoFileExists(path), "file should not exist after remove"
  Assert Not IoRemoveFile(path), "removing missing file should return False"
End Test

Test "IoAppendText and empty file handling"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "append.txt")
  IoRemoveFile(path)

  Assert IoWriteText(path, ""), "writing empty text should succeed"
  Assert IoFileExists(path), "empty file should exist"
  Assert IoFileSize(path) = 0, "empty file size should be 0"

  Dim a As Arena = ArenaCreate(1024)
  Dim emptyBuf As IoBuf = IoReadFile(ByRef a, path)
  Assert emptyBuf.ok, "reading empty file should succeed"
  Assert emptyBuf.length = 0, "empty file length should be 0"
  Assert (emptyBuf.data(0) And 255) = 0, "empty file buffer must be null-terminated"

  Assert IoAppendText(path, "first"), "first append should succeed"
  Assert IoAppendText(path, "-second"), "second append should succeed"
  Assert IoFileSize(path) = 12, "appended file size should be 12"

  Dim fullBuf As IoBuf = IoReadFile(ByRef a, path)
  Assert fullBuf.ok, "reading appended file should succeed"
  Assert fullBuf.length = 12, "appended file length should be 12"
  Assert strcmp(fullBuf.data, "first-second") = 0, "appended content mismatch"

  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "IoWriteFile binary data with embedded zero byte"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "bin.dat")
  IoRemoveFile(path)

  Dim raw(5) As UByte
  raw(0) = 65
  raw(1) = 0
  raw(2) = 255
  raw(3) = 66
  raw(4) = 10

  Assert IoWriteFile(path, raw, 5), "IoWriteFile binary should succeed"
  Assert IoFileSize(path) = 5, "binary file size should be 5"

  Dim a As Arena = ArenaCreate(1024)
  Dim buf As IoBuf = IoReadFile(ByRef a, path)
  Assert buf.ok, "IoReadFile binary should succeed"
  Assert buf.length = 5, "binary read length should be 5"
  Assert (buf.data(0) And 255) = 65
  Assert (buf.data(1) And 255) = 0
  Assert (buf.data(2) And 255) = 255
  Assert (buf.data(3) And 255) = 66
  Assert (buf.data(4) And 255) = 10
  Assert (buf.data(5) And 255) = 0, "trailing null terminator required"

  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "IoReadLine with LF, CRLF, empty line, and no-newline EOF"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "lines.txt")
  IoRemoveFile(path)

  Assert IoWriteText(path, "alpha\nbeta\r\n\ngamma")

  Dim fp As Pointer = Fopen(path, "rb")
  Assert Not IsNull(fp), "Fopen should succeed"

  Dim a As Arena = ArenaCreate(2048)

  Dim l1 As IoBuf = IoReadLine(ByRef a, fp)
  Assert l1.ok
  Assert l1.length = 5
  Assert strcmp(l1.data, "alpha") = 0

  Dim l2 As IoBuf = IoReadLine(ByRef a, fp)
  Assert l2.ok
  Assert l2.length = 4
  Assert strcmp(l2.data, "beta") = 0

  Dim l3 As IoBuf = IoReadLine(ByRef a, fp)
  Assert l3.ok
  Assert l3.length = 0
  Assert strcmp(l3.data, "") = 0

  Dim l4 As IoBuf = IoReadLine(ByRef a, fp)
  Assert l4.ok
  Assert l4.length = 5
  Assert strcmp(l4.data, "gamma") = 0

  Dim l5 As IoBuf = IoReadLine(ByRef a, fp)
  Assert Not l5.ok, "immediate EOF must return ok = False"
  Assert l5.length = 0

  Fclose(fp)
  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "IoReadLine long line exceeding 4096-byte stack buffer"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "longline.txt")
  IoRemoveFile(path)

  Dim big(5001) As Byte
  Dim i As Integer = 0
  While i < 5000 Do
    Dim ch As Integer = 65 + (i Mod 26)
    big(i) = ch
    i = i + 1
  End While
  big(5000) = 10
  Assert IoWriteFile(path, big, 5001)

  Dim fp As Pointer = Fopen(path, "rb")
  Assert Not IsNull(fp)
  Dim a As Arena = ArenaCreate(32768)
  Dim line As IoBuf = IoReadLine(ByRef a, fp)
  Assert line.ok, "long IoReadLine should succeed"
  Assert line.length = 5000, "long IoReadLine length should be 5000"
  Dim b0 As Integer = line.data(0)
  Dim bLast As Integer = line.data(4999)
  Dim bEnd As Integer = line.data(5000)
  Assert (b0 And 255) = 65
  Assert (bLast And 255) = (65 + (4999 Mod 26))
  Assert (bEnd And 255) = 0

  Dim eofLine As IoBuf = IoReadLine(ByRef a, fp)
  Assert Not eofLine.ok

  Fclose(fp)
  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "IoReadFile missing file and OOM errors"
  Dim missing(256) As Byte
  MakeTmpPath(missing, 256, "does_not_exist.txt")
  IoRemoveFile(missing)

  Dim a As Arena = ArenaCreate(64)
  Dim bMiss As IoBuf = IoReadFile(ByRef a, missing)
  Assert Not bMiss.ok, "missing file must return ok = False"
  Assert IsNull(bMiss.data), "missing file data must be null"
  Assert bMiss.length = 0

  Dim nullPath As Pointer = 0
  Assert Not IoFileExists(nullPath)
  Assert IoFileSize(nullPath) = -1
  Assert Not IoRemoveFile(nullPath)
  Assert Not IoWriteText(nullPath, "x")
  Assert Not IoAppendText(nullPath, "x")
  Assert Not IoWriteFile(nullPath, "x", 1)

  ' OOM arena must fail loudly (no silent ok=False return)
  Dim p(256) As Byte
  snprintf(p, 256, "%s/vb_io_oom_%d.vb", GetTempDir(), getpid())
  Dim srcOom As String = "Include \"std/io.vb\"\n" &
    "Public Function main() As Integer\n" &
    "  IoWriteText(\"/tmp/vb_io_oom_test.txt\", \"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789\")\n" &
    "  Dim tiny As Arena = ArenaCreate(16)\n" &
    "  Dim b As IoBuf = IoReadFile(ByRef tiny, \"/tmp/vb_io_oom_test.txt\")\n" &
    "  Return 0\n" &
    "End Function\n"
  Assert WriteTextFile(p, srcOom)
  Dim rcOom As Integer = RunVb(p, "")
  Assert rcOom <> 0, "IoReadFile on exhausted arena must abort"
  Assert OutHas("verbose error: arena OOM"), "OOM must print a clear error"
  unlink(p)
  Assert IoRemoveFile("/tmp/vb_io_oom_test.txt")

  ArenaDestroy(ByRef a)
End Test

Test "IoPrint and IoPrintLn smoke"
  IoPrint("io_print_")
  IoPrintLn("ok")
  IoPrintLn(0)
  Assert True
End Test

Test "64-bit size tier: Long lengths round-trip (IoBuf.length, IoWriteFile, IoReadFile)"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "sizes64.dat")
  IoRemoveFile(path)

  ' Negative Long length must be refused, not wrapped.
  Assert Not IoWriteFile(path, "x", Long(-1)), "negative Long length must fail"
  Assert Not IoFileExists(path), "refused write must not create the file"

  ' A 100,000-byte buffer (past the 64 KB stack budget class, arena-backed)
  ' written and read back through explicit Long lengths.
  Dim a As Arena = ArenaCreate(262144)
  Dim big As Pointer = ArenaAllocBytes(ByRef a, 100000)
  Dim i As Integer = 0
  While i < 100000 Do
    big(i) = i And 255
    i = i + 1
  End While
  Dim want As Long = 100000
  Assert IoWriteFile(path, big, want), "IoWriteFile with a Long length should succeed"
  Assert IoFileSize(path) = 100000, "file size should be 100000"

  Dim buf As IoBuf = IoReadFile(ByRef a, path)
  Assert buf.ok, "IoReadFile should succeed"
  Dim got As Long = buf.length
  Assert got = Long(100000), "IoBuf.length must carry the full Long length"
  Assert buf.length = 100000, "IoBuf.length compares against literals too"
  Dim lastRaw As Integer = buf.data(99999)
  Dim last As Integer = lastRaw And 255
  Dim expectLast As Integer = 99999 And 255
  Assert last = expectLast, "last byte must survive"
  Dim endRaw As Integer = buf.data(100000)
  Dim endB As Integer = endRaw And 255
  Assert endB = 0, "buffer stays null-terminated"

  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "IoWriteAt offset writes (the pack-fixture shape)"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "writeat.bin")
  IoRemoveFile(path)

  Dim aa(4) As Byte
  aa(0) = 65
  aa(1) = 65
  aa(2) = 65
  aa(3) = 65
  Assert IoWriteAt(path, 0, aa, 4), "the first write creates the file"

  Dim bb(4) As Byte
  bb(0) = 66
  bb(1) = 66
  bb(2) = 66
  bb(3) = 66
  Assert IoWriteAt(path, 8, bb, 4), "the offset write extends the file"
  Assert IoWriteAt(path, 2, bb, 2), "the in-place overwrite"
  Assert IoFileSize(path) = 12, "the sparse gap extends to 12"

  Dim a As Arena = ArenaCreate(64)
  Dim buf As IoBuf = IoReadFile(ByRef a, path)
  Assert buf.ok
  Assert buf.length = 12
  Assert (buf.data(0) And 255) = 65
  Assert (buf.data(2) And 255) = 66
  Assert (buf.data(4) And 255) = 0, "the seek's gap reads back zero"
  Assert (buf.data(8) And 255) = 66
  ArenaDestroy(ByRef a)
  Assert IoRemoveFile(path)
End Test

Test "fd-level I/O: open, write-all, seek, read, close"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "fdio.bin")
  IoRemoveFile(path)

  Dim fd As Integer = IoFdOpen(path, IoO_WRONLY Or IoO_CREAT Or IoO_TRUNC, 420)
  Assert fd >= 0
  Assert IoFdWriteAll(fd, "0123456789", 10)
  Assert IoFdSeek(fd, 0, 0) = 0
  Assert IoFdClose(fd) = 0

  fd = IoFdOpen(path, IoO_RDWR, 420)
  If fd < 0 Then
    ' errno of the failed reopen FIRST — perror is POSIX-portable (glibc,
    ' Darwin, ucrt) and reads errno before anything else clobbers it
    ' (roFd/IoFileExists/IoFileSize would).
    perror("[fdio-diag] reopen-O_RDWR errno:")
    Dim roFd As Integer = IoFdOpen(path, IoO_RDONLY, 420)
    If roFd < 0 Then
      perror("[fdio-diag] reopen-O_RDONLY errno:")
    End If
    ' access() is a separate syscall that needs no fd: it says whether the
    ' path resolves at all, independently of the Fopen-based checks.
    Printf("[fdio-diag] reopen fd=%d exists=%d size=%ld roFd=%d access=%d\n", fd, IoFileExists(path), IoFileSize(path), roFd, ProcAccess(path, 0))
    If roFd >= 0 Then
      IoFdClose(roFd)
    End If
    Printf("[fdio-diag] path=%s\n", path)
    ' Discriminator A: open a brand-new file right here. If it succeeds, fd
    ' allocation works and the failure is specific to `path` (ENOENT/EACCES),
    ' not EMFILE/ENFILE.
    ' Discriminator B: create-then-reopen THAT fresh file. If the fresh file
    ' also fails to reopen, the create->write->close->reopen pattern itself
    ' is what breaks on this host, not the history of `path`.
    Dim probePath(256) As Byte
    MakeTmpPath(probePath, 256, "fdio_probe.bin")
    IoRemoveFile(probePath)
    Dim probeFd As Integer = IoFdOpen(probePath, IoO_WRONLY Or IoO_CREAT Or IoO_TRUNC, 420)
    Printf("[fdio-diag] probe-new-file fd=%d\n", probeFd)
    If probeFd >= 0 Then
      IoFdClose(probeFd)
      Dim probeFd2 As Integer = IoFdOpen(probePath, IoO_RDWR, 420)
      Printf("[fdio-diag] probe-reopen fd=%d\n", probeFd2)
      If probeFd2 >= 0 Then
        IoFdClose(probeFd2)
      End If
      IoRemoveFile(probePath)
    End If
  End If
  Assert fd >= 0
  Dim rb(16) As Byte
  Assert IoFdRead(fd, rb, 4) = 4
  Assert (rb(0) And 255) = 48, "the first four"
  Assert IoFdSeek(fd, 6, 0) = 6
  Assert IoFdRead(fd, rb, 4) = 4
  Assert (rb(0) And 255) = 54, "the seeked six"
  Assert IoFdClose(fd) = 0
  Assert IoRemoveFile(path)
End Test

Test "IoPoll: layout, a ready fd, a timeout and an error"
  ' IoPollSet writes fd i32 LE + events i16 LE, revents zeroed
  Dim pf(8) As Byte
  IoPollSet(AddressOf(pf(0)), 0, 300, IoPollIn Or IoPollErr)
  Assert (Long(pf(0)) And 255) = 44, "300 = 0x12C: low byte"
  Assert (Long(pf(1)) And 255) = 1, "second byte"
  Assert (Long(pf(4)) And 255) = 9, "IoPollIn | IoPollErr"
  Assert (Long(pf(6)) And 255) = 0, "revents start zeroed"

  ' a regular file is always readable: ready at once
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "poll.txt")
  IoRemoveFile(path)
  Dim fd As Integer = IoFdOpen(path, IoO_RDWR Or IoO_CREAT, 420)
  Assert fd >= 0
  IoPollSet(AddressOf(pf(0)), 0, fd, IoPollIn)
  Assert IoPollWait(AddressOf(pf(0)), 1, 10) = 1, "a regular file is ready"
  Assert (IoPollEvents(AddressOf(pf(0)), 0) And IoPollIn) > 0
  Assert IoFdClose(fd) = 0

  ' an idle pipe read end times out (0 ready), does not block
  Dim pfd(2) As Integer
  Assert pipe(AddressOf(pfd(0))) = 0
  IoPollSet(AddressOf(pf(0)), 0, pfd(0), IoPollIn)
  Assert IoPollWait(AddressOf(pf(0)), 1, 10) = 0, "the idle pipe times out"
  IoFdClose(pfd(0))
  IoFdClose(pfd(1))

  ' Quirk (verified against C ground truth, Linux 7.3.6): poll NEVER
  ' reports a bad fd as an error (-1/EBADF). A negative fd is silently
  ' skipped — not ready, revents untouched, the call just times out; a
  ' non-negative fd that cannot be opened comes back "ready" with
  ' POLLNVAL set. Trust IoPollEvents per entry, not the count alone.
  IoPollSet(AddressOf(pf(0)), 0, -1, IoPollIn)
  Assert IoPollWait(AddressOf(pf(0)), 1, 10) = 0, "a negative fd is skipped, not an error"
  Assert (Long(IoPollEvents(AddressOf(pf(0)), 0)) And 255) = 0, "revents stay untouched"
  IoPollSet(AddressOf(pf(0)), 0, 99999, IoPollIn)
  Assert IoPollWait(AddressOf(pf(0)), 1, 10) = 1, "an unopenable fd counts as ready"
  Assert (IoPollEvents(AddressOf(pf(0)), 0) And IoPollNval) = IoPollNval, "POLLNVAL flags it"
  Assert IoRemoveFile(path)
End Test

Test "builtin IO tier: Fwrite/Fread/Ftell/Fseek/Fclose/Remove round-trip"
  Dim path(256) As Byte
  MakeTmpPath(path, 256, "builtin_io.txt")
  Remove(path)

  Dim fp As Pointer = Fopen(path, "wb")
  Assert Not IsNull(fp), "Fopen wb should succeed"
  Dim w As Long = Fwrite("hello builtin", 1, 14, fp)
  Assert w = 14, "Fwrite should report 14 items written"
  Assert Fclose(fp) = 0, "Fclose should succeed"

  fp = Fopen(path, "rb")
  Assert Not IsNull(fp), "Fopen rb should succeed"
  Assert Ftell(fp) = 0, "Ftell at start should be 0"
  Dim buf(32) As Byte
  Dim r As Long = Fread(buf, 1, 5, fp)
  Assert r = 5, "Fread should read 5 bytes"
  Assert strcmp(buf, "hello") = 0, "Fread content mismatch"
  Assert Fseek(fp, 0, 0) = 0, "Fseek SEEK_SET to start should succeed"
  Assert Ftell(fp) = 0, "Ftell after seek-to-start should be 0"
  Assert Fseek(fp, -4, 2) = 0, "Fseek SEEK_END -4 should succeed"
  Assert Ftell(fp) = 10, "Ftell from end -4 of a 14-byte file should be 10"
  Assert Fclose(fp) = 0, "Fclose should succeed"

  Assert Remove(path) = 0, "Remove should succeed"
  Assert Not IoFileExists(path), "file should be gone after Remove"
End Test

Test "builtin StrLen and GetEnv"
  Assert StrLen("hello") = 5, "StrLen should count 5 bytes"
  Assert StrLen("") = 0, "StrLen of an empty string should be 0"
  Dim p As Pointer = GetEnv("PATH")
  Assert Not IsNull(p), "GetEnv PATH should be set on hosted targets"
End Test
