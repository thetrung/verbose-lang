' fdio_mac_probe.vb — standalone repro for the test_std_io fdio reopen
' failure (macos-arm64 blocker). NOT a suite file (name avoids tests/test_*
' globbing). OS-aware: raw O_* bits selected from uname (Darwin 512/1024/8/
' 2048 vs Linux 64/512/1024/128), errno printed via portable perror.
' Run: ./verbose tests/fdio_mac_probe.vb
Declare Function open(path As Pointer, flags As Integer, mode As Integer) As Integer
Declare Function close(fd As Integer) As Integer
Declare Function write(fd As Integer, buf As Pointer, count As Long) As Long
Declare Function lseek(fd As Integer, offset As Long, whence As Integer) As Long
Declare Function unlink(path As Pointer) As Integer
Declare Function access(path As Pointer, mode As Integer) As Integer
Declare Function uname(buf As Pointer) As Integer
Declare Sub perror(msg As Pointer)

Public Function main() As Integer
  Dim ub(2048) As Byte
  Dim urc As Integer = uname(AddressOf(ub(0)))
  Printf("uname rc=%d sysname=%c%c%c%c\n", urc, ub(0), ub(1), ub(2), ub(3))
  Dim isDarwin As Boolean = False
  If (ub(0) = 68) And (ub(1) = 97) And (ub(2) = 114) And (ub(3) = 119) Then
    isDarwin = True
  End If
  Dim oCreat As Integer = 64
  Dim oTrunc As Integer = 512
  If isDarwin Then
    oCreat = 512
    oTrunc = 1024
  End If
  Printf("isDarwin=%d oCreat=%d oTrunc=%d\n", Boolean(isDarwin), oCreat, oTrunc)

  Dim p As String = "/tmp/vb_fdio_probe.bin"
  unlink(p)

  Dim fd1 As Integer = open(p, 1 Or oCreat Or oTrunc, 420)
  Printf("open1(W|C|T) fd=%d\n", fd1)
  If fd1 < 0 Then
    perror("open1:")
    Return 1
  End If

  Dim w As Long = write(fd1, "0123456789", Long(10))
  Printf("write=%ld\n", w)
  If w < 0 Then
    perror("write:")
  End If

  Dim s As Long = lseek(fd1, Long(0), 0)
  Printf("lseek=%ld\n", s)
  If s < 0 Then
    perror("lseek:")
  End If

  Dim c As Integer = close(fd1)
  Printf("close=%d\n", c)
  If c < 0 Then
    perror("close:")
  End If

  Dim ex As Integer = access(p, 0)
  Printf("access(F_OK) after close=%d (0=exists, -1=gone)\n", ex)
  If ex < 0 Then
    perror("access:")
  End If

  Dim fd2 As Integer = open(p, 2, 420)
  Printf("reopen(RDWR) fd=%d\n", fd2)
  If fd2 < 0 Then
    perror("reopen-RDWR:")
  End If

  Dim fd3 As Integer = open(p, 0, 420)
  Printf("reopen(RDONLY) fd=%d\n", fd3)
  If fd3 < 0 Then
    perror("reopen-RDONLY:")
  End If

  If fd2 >= 0 Then
    close(fd2)
  End If
  If fd3 >= 0 Then
    close(fd3)
  End If

  unlink(p)
  Return 0
End Function