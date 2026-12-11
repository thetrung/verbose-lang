' std/threads.vb — thread spawn/join primitives for hosted targets.
'
' Thin, safe layer over the real POSIX pthreads symbols (1:1 Declare names,
' no invented wrappers): pthread_create, pthread_join, pthread_detach,
' pthread_self. The Thread* helpers are the seam for a later cross-platform
' port (Windows winpthread/_beginthreadex will hide behind this same API —
' the std/process.vb pattern).
'
' Hosted ONLY: not bare-metal arm-m safe (no OS to spawn threads on).
' Consumers that must stay arm-m-clean simply do not Include this module.
'
' Size tier: pthread_t is pointer-wide (8 bytes on every hosted target we
' support: Linux x86_64/aarch64, macOS x86_64/arm64), carried in Long.
' pthread_create writes the tid through a Pointer, so the slot is a Long
' (8 bytes) on all of those targets.

' --- libc FFI (real POSIX symbols) ---
Declare Function pthread_create(tid As Pointer, attr As Pointer, start As FuncPtr(arg As Pointer) As Pointer, arg As Pointer) As Integer
Declare Function pthread_join(tid As Long, retval As Pointer) As Integer
Declare Function pthread_detach(tid As Long) As Integer
Declare Function pthread_self() As Long

' Spawn a thread running start(arg) with the given argument (attr = 0,
' default stack/attributes). tidOut receives the thread id. True on
' success; False on failure (resource exhaustion, etc.).
Public Function ThreadSpawn(start As FuncPtr(arg As Pointer) As Pointer, arg As Pointer, ByRef tidOut As Long) As Boolean
  Dim tid As Long = 0
  Dim rc As Integer = pthread_create(AddressOf(tid), 0, start, arg)
  If rc = 0 Then
    tidOut = tid
    Return True
  End If
  tidOut = 0
  Return False
End Function

' Join a thread: block until it terminates. 0 = ok, errno otherwise
' (EDEADLK when joining the current thread). retval may be 0 (NULL) when
' the thread's exit value is not needed; otherwise it must be the address
' of a Pointer-sized slot.
' WARNING: only join tids obtained from ThreadSpawn — passing a garbage
' tid is undefined and crashes at least some glibc versions (verified:
' a plain C pthread_join(12345) segfaults on the reference platform).
Public Function ThreadJoin(tid As Long, retval As Pointer) As Integer
  Return pthread_join(tid, retval)
End Function

' Detach a thread: its resources are reclaimed when it terminates and it
' can never be joined afterwards. 0 = ok, errno otherwise.
Public Function ThreadDetach(tid As Long) As Integer
  Return pthread_detach(tid)
End Function

' The calling thread's own id.
Public Function ThreadSelf() As Long
  Return pthread_self()
End Function

' True when tid is the calling thread's id — the guard against joining
' or detaching oneself (EDEADLK).
Public Function ThreadIsSelf(tid As Long) As Boolean
  Return tid = ThreadSelf()
End Function
