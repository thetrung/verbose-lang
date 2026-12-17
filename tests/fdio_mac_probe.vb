' fdio_mac_probe.vb — standalone macOS fdio repro for the test_std_io
' reopen failure. NOT a suite file (name avoids tests/test_* globbing).
' Run: ./verbose tests/fdio_mac_probe.vb
' Uses raw Darwin O_* bits (O_WRONLY=1, O_CREAT=512, O_TRUNC=1024) so the
' result does not depend on io.vb's IoIsDarwin translation; uname is probed
' separately to verify the Darwin detection.

Declare Function open(path As Pointer, flags As Integer, mode As Integer) As Integer
Declare Function close(fd As Integer) As Integer
Declare Function write(fd As Integer, buf As Pointer, count As Long) As Long
Declare Function lseek(fd As Integer, offset As Long, whence As Integer) As Long
Declare Function unlink(path As Pointer) As Integer
Declare Function access(path As Pointer, mode As Integer) As Integer
Declare Function uname(buf As Pointer) As Integer

Public Function main() As Integer
  Dim ub(2048) As Byte
  Dim urc As Integer = uname(AddressOf(ub(0)))
  Printf("uname rc=%d sysname=%c%c%c%c\n", urc, ub(0), ub(1), ub(2), ub(3))

  Dim p As String = "/tmp/vb_fdio_probe.bin"
  unlink(p)

  Dim fd1 As Integer = open(p, 1 Or 512 Or 1024, 420)
  Printf("open1(O_WRONLY|O_CREAT|O_TRUNC) fd=%d\n", fd1)
  If fd1 < 0 Then
    Return 1
  End If

  Dim w As Long = write(fd1, "0123456789", Long(10))
  Printf("write=%ld\n", w)
  Dim s As Long = lseek(fd1, Long(0), 0)
  Printf("lseek=%ld\n", s)
  Dim c As Integer = close(fd1)
  Printf("close=%d\n", c)

  Dim ex As Integer = access(p, 0)
  Printf("access(F_OK) after close=%d (0=exists, -1=gone)\n", ex)

  Dim fd2 As Integer = open(p, 2, 420)
  Printf("reopen(O_RDWR) fd=%d\n", fd2)
  Dim fd3 As Integer = open(p, 0, 420)
  Printf("reopen(O_RDONLY) fd=%d\n", fd3)
  If fd2 >= 0 Then
    close(fd2)
  End If
  If fd3 >= 0 Then
    close(fd3)
  End If

  unlink(p)
  Return 0
End Function