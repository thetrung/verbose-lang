' std/process.vb — POSIX process spawning & control (hosted targets).
'
' Thin, safe layer over the real libc process primitives (1:1 Declare names,
' no invented wrappers): fork, execvp, waitpid, kill, pipe, dup2, access,
' _exit, chdir, getpid, getcwd. On top: exit-status decoding (the POSIX W*
' macros), a convenience synchronous runner (ProcRun), and a spawn helper (ProcSpawn).
'
' Hosted ONLY: not bare-metal arm-m safe (no OS to fork), and Windows is a
' later task (CreateProcess/Spawn behind this same API). Consumers that must
' stay arm-m-clean simply do not Include this module.
'
' Size tier: pids and signals are Integer (index tier; pid_t is i32 on every
' hosted target). Status decodes follow the POSIX wait() macros exactly.
'
' argv pattern (NULL-terminated char* array):
'   Dim argv(3) As Pointer
'   argv(0) = "/bin/echo"
'   argv(1) = "hello"
'   argv(2) = 0
'   ProcRun("/bin/echo", AddressOf(argv(0)))

' --- libc FFI (real POSIX symbols) ---
Declare Function fork() As Integer
Declare Function execvp(file As Pointer, argv As Pointer) As Integer
Declare Function waitpid(pid As Integer, status As Pointer, options As Integer) As Integer
Declare Function kill(pid As Integer, sig As Integer) As Integer
' signal(2) with a Pointer handler slot: the C ABI passes a handler pointer,
' and a real handler (AddressOf(fn)) flows through it. SIG_IGN=1 / SIG_DFL=0
' pass through as inttoptr'd constants — verified at runtime (SIGINT probe:
' default action dies, SIG_IGN survives). One prototype per C symbol, so this
' is the only signal() declaration in the tree (subliminal procguard uses it).
Declare Function signal(sig As Integer, handler As Pointer) As Pointer
Declare Function pipe(fds As Pointer) As Integer
Declare Function dup2(oldfd As Integer, newfd As Integer) As Integer
Declare Function access(path As Pointer, mode As Integer) As Integer
Declare Function _exit(code As Integer) As Integer
Declare Function chdir(path As Pointer) As Integer
Declare Function getpid() As Integer
Declare Function getcwd(buf As Pointer, cap As Long) As Pointer

' --- constants (POSIX values; identical on Linux/macOS) ---
Public Static PROC_SIGINT As Integer = 2
Public Static PROC_SIGKILL As Integer = 9
Public Static PROC_SIGPIPE As Integer = 13
Public Static PROC_SIGTERM As Integer = 15
Public Static PROC_SIGUSR1 As Integer = 10
Public Static PROC_SIGUSR2 As Integer = 12
Public Static PROC_WNOHANG As Integer = 1
Public Static PROC_F_OK As Integer = 0
Public Static PROC_X_OK As Integer = 1
' Exit code ProcSpawn/ProcRun children use when execvp fails: a child that
' cannot exec reports 127 (shell convention). Pre-check binaries with
' ProcAccess(path, PROC_X_OK) when the distinction matters.
Public Static PROC_EXEC_FAIL_CODE As Integer = 127

' =============================================================================
' Wait-status decoding (POSIX W* macros over the raw waitpid status int)
' =============================================================================

' True when the child terminated normally via exit()/_exit().
Public Function ProcExited(status As Integer) As Boolean
  Return (status And 127) = 0
End Function

' Exit code of a normally-terminated child (valid only when ProcExited).
Public Function ProcExitCode(status As Integer) As Integer
  Return (status Shr 8) And 255
End Function

' True when the child was terminated by a signal (WIFSIGNALED): not a normal
' exit (low 7 bits != 0) and not stopped (low byte != 0x7F, the WIFSTOPPED
' encoding — a stopped child is neither exited nor signaled).
Public Function ProcSignaled(status As Integer) As Boolean
  Dim lo As Integer = status And 127
  Return (lo <> 0) And ((status And 255) <> 127)
End Function

' Terminating signal number (valid only when ProcSignaled).
Public Function ProcTermSig(status As Integer) As Integer
  Return status And 127
End Function

' =============================================================================
' Safe wrappers
' =============================================================================

' access(path, F_OK/X_OK): True when the file exists (F_OK) / is executable
' (X_OK). Wraps the raw 0-on-success / -1-on-failure convention.
Public Function ProcAccess(path As Pointer, mode As Integer) As Boolean
  Return access(path, mode) = 0
End Function

' fork() + execvp(). The child execs immediately; when execvp fails the
' child reports PROC_EXEC_FAIL_CODE (127) via _exit (reaping it with waitpid
' shows that code — pre-check with ProcAccess when it matters).
' Returns the child pid (> 0) or -1 when fork itself failed.
Public Function ProcSpawn(path As Pointer, argv As Pointer) As Integer
  Dim pid As Integer = fork()
  If pid < 0 Then
    Return -1
  End If
  If pid = 0 Then
    execvp(path, argv)
    _exit(PROC_EXEC_FAIL_CODE)
  End If
  Return pid
End Function

' Synchronous spawn: ProcSpawn + blocking waitpid. Returns the child's exit
' code, or 128 + signal number when a signal killed it (shell convention),
' or -1 when fork failed / waitpid errored beyond retry. waitpid retries on
' interruption (EINTR), the standard simple pattern.
Public Function ProcRun(path As Pointer, argv As Pointer) As Integer
  Dim pid As Integer = ProcSpawn(path, argv)
  If pid < 0 Then
    Return -1
  End If
  Dim status As Integer = 0
  Dim wr As Integer = waitpid(pid, AddressOf(status), 0)
  Dim tries As Integer = 0
  While wr < 0 Do
    wr = waitpid(pid, AddressOf(status), 0)
    tries = tries + 1
    If tries >= 1000000 Then
      Return -1  ' a non-EINTR error (e.g. ECHILD): stop spinning
    End If
  End While
  If ProcExited(status) Then
    Return ProcExitCode(status)
  End If
  If ProcSignaled(status) Then
    Return 128 + ProcTermSig(status)
  End If
  Return -1
End Function
' =============================================================================
' Working directory + process identity (the engine-supervisor seam: a
' spawn chdirs before exec; test packs key temp paths off the pid).
' =============================================================================

' Changes the process working directory: True on success (0 rc).
'
' Quirks: the cwd is PROCESS-WIDE — every thread sees the change, and a
' failed chdir (missing dir, no permission) leaves the previous cwd in
' place, so a False here needs no rollback. Save the cwd with ProcGetCwd
' and restore it around temporary switches.
Public Function ProcChdir(path As Pointer) As Boolean
  Return chdir(path) = 0
End Function

' The process id (pid_t is i32 on every hosted target — index tier).
'
' Quirk: pids are recycled by the kernel — a pid is never a permanent
' identity; compare it only against the value just read, never across
' time windows where the process could have exited and been reused.
Public Function ProcGetPid() As Integer
  Return getpid()
End Function

' The current working directory into buf (cap bytes; PATH_MAX 4096 is the
' portable bound): True on success (getcwd answers the buffer, or NULL).
'
' Quirk: a cap below the real path length answers NULL (ERANGE) -> False;
' size the buffer >= 4096 unless the bound is provably smaller.
Public Function ProcGetCwd(buf As Pointer, cap As Long) As Boolean
  Return Not IsNull(getcwd(buf, cap))
End Function

' Ignore SIGPIPE process-wide (idempotent; call once at startup).
'
' A write() to a pipe whose reader is gone (a dead engine, a closed socket
' peer) raises SIGPIPE, whose DEFAULT ACTION TERMINATES THE PROCESS — a
' supervisor that checks write return codes never gets the chance: the
' signal lands first. With SIG_IGN the write simply answers EPIPE (short
' write / false) and the caller detects the dead peer normally.
'
' Found lifting the engine supervisor (verbose-engine): EngSendCtrl/EngRunEx
' write QUIT/STOP/request bytes to the engine stdin; after a crash those
' writes hit a closed pipe and would kill the whole server.
Public Sub ProcIgnoreSigpipe()
  ' SIG_IGN = 1; see the signal() Declare note above for the Integer slot.
  signal(PROC_SIGPIPE, 1)
End Sub
