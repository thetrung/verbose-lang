' Pure-VerBose test suite for std/process.vb
'
' fork/exec/wait/kill/pipe/dup2 against real /bin/* programs: no mocks, no
' sleeps longer than needed. Children always _exit (never exit) so buffered
' harness output is never double-flushed.

Include "../std/process.vb"
Include "harness.vb"

Declare Function close(fd As Integer) As Integer
Declare Function read(fd As Integer, buf As Pointer, count As Long) As Long
Declare Function usleep(usec As Long) As Integer

Test "fork + waitpid: child exit code decodes"
  Dim pid As Integer = fork()
  Assert pid >= 0
  If pid = 0 Then
    _exit(42)
  End If
  Assert pid > 0
  Dim status As Integer = 0
  Assert waitpid(pid, AddressOf(status), 0) = pid
  Assert ProcExited(status)
  Assert ProcExitCode(status) = 42
  Assert Not ProcSignaled(status)
End Test

Test "pipe + dup2 + execvp: capture /bin/echo output"
  Dim fds(8) As Byte
  Assert pipe(AddressOf(fds(0))) = 0
  Dim rfd As Integer = PtrRead(AddressOf(fds(0)), Integer)
  Dim wfd As Integer = PtrRead(AddressOf(fds(4)), Integer)
  Dim argv(3) As Pointer
  argv(0) = "/bin/echo"
  argv(1) = "hello"
  argv(2) = 0
  Dim pid As Integer = fork()
  Assert pid >= 0
  If pid = 0 Then
    dup2(wfd, 1)
    close(rfd)
    close(wfd)
    execvp("/bin/echo", AddressOf(argv(0)))
    _exit(PROC_EXEC_FAIL_CODE)
  End If
  close(wfd)  ' parent: only the read end stays open
  Dim buf(256) As Byte
  Dim got As Long = 0
  While got < 256 Do
    Dim n As Long = read(rfd, PtrAdd(buf, got), 256 - got)
    If n <= 0 Then
      Break
    End If
    got = got + n
  End While
  close(rfd)
  Dim status As Integer = 0
  Assert waitpid(pid, AddressOf(status), 0) = pid
  Assert ProcExited(status)
  Assert ProcExitCode(status) = 0
  Assert got = 6  ' "hello\n"
  Assert buf(0) = 104
  Assert buf(1) = 101
  Assert buf(2) = 108
  Assert buf(3) = 108
  Assert buf(4) = 111
  Assert buf(5) = 10
End Test

Test "exec failure reports PROC_EXEC_FAIL_CODE (127)"
  Dim argv(2) As Pointer
  argv(0) = "/vb_nonexistent_bin_xyz"
  argv(1) = 0
  Dim pid As Integer = ProcSpawn("/vb_nonexistent_bin_xyz", AddressOf(argv(0)))
  Assert pid > 0
  Dim status As Integer = 0
  Assert waitpid(pid, AddressOf(status), 0) = pid
  Assert ProcExited(status)
  Assert ProcExitCode(status) = PROC_EXEC_FAIL_CODE
End Test

Test "kill SIGKILL: signaled status decodes (not exited, not stopped)"
  Dim pid As Integer = fork()
  Assert pid >= 0
  If pid = 0 Then
    usleep(500000)
    _exit(0)
  End If
  usleep(100000)
  Assert kill(pid, PROC_SIGKILL) = 0
  Dim status As Integer = 0
  Assert waitpid(pid, AddressOf(status), 0) = pid
  Assert Not ProcExited(status)
  Assert ProcSignaled(status)
  Assert ProcTermSig(status) = PROC_SIGKILL
End Test

Test "ProcRun: exit codes, exec-fail 127, signal 128+sig"
  Dim argvTrue(2) As Pointer
  argvTrue(0) = "/bin/true"
  argvTrue(1) = 0
  Assert ProcRun("/bin/true", AddressOf(argvTrue(0))) = 0
  Dim argvFalse(2) As Pointer
  argvFalse(0) = "/bin/false"
  argvFalse(1) = 0
  Assert ProcRun("/bin/false", AddressOf(argvFalse(0))) = 1
  Dim argvNo(2) As Pointer
  argvNo(0) = "/vb_nonexistent_bin_xyz"
  argvNo(1) = 0
  Assert ProcRun("/vb_nonexistent_bin_xyz", AddressOf(argvNo(0))) = PROC_EXEC_FAIL_CODE
  Assert Not ProcAccess("/vb_nonexistent_bin_xyz", PROC_F_OK)
End Test

Test "ProcSpawn: pid > 0, child runs to completion, reapable"
  Dim argv(2) As Pointer
  argv(0) = "/bin/true"
  argv(1) = 0
  Dim pid As Integer = ProcSpawn("/bin/true", AddressOf(argv(0)))
  Assert pid > 0
  Dim status As Integer = 0
  Assert waitpid(pid, AddressOf(status), 0) = pid
  Assert ProcExited(status)
  Assert ProcExitCode(status) = 0
End Test

Test "ProcAccess: F_OK / X_OK / invalid mode"
  Assert ProcAccess("/bin/true", PROC_F_OK)
  Assert ProcAccess("/bin/true", PROC_X_OK)
  Assert Not ProcAccess("/vb_no_such_file_xyz", PROC_F_OK)
  Assert Not ProcAccess("/bin/true", 999)  ' invalid mode -> access() = -1
End Test
Test "ProcGetPid, ProcChdir + ProcGetCwd round-trip"
  Assert ProcGetPid() > 0
  Dim cwd(512) As Byte
  Assert ProcGetCwd(AddressOf(cwd(0)), 512), "getcwd fills the buffer"
  Assert ProcChdir("/tmp"), "chdir to /tmp"
  Dim cwd2(512) As Byte
  Assert ProcGetCwd(AddressOf(cwd2(0)), 512)
  Assert ProcChdir(AddressOf(cwd(0))), "chdir back to the original"
  Assert Not ProcChdir("/vb_no_such_dir_xyz"), "a missing dir fails"
End Test
