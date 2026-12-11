' Pure-VerBose test suite for std/threads.vb
'
' Real threads: spawn/join/detach/self against the pthread runtime.
' Counters use std/sync AtomicInt so parallel increments are race-free.
' Thread arguments travel through static slots (Pointer-tier values),
' never through raw Integer-as-Pointer casts.

Include "../std/threads.vb"
Include "../std/sync.vb"
Include "harness.vb"

Declare Function usleep(usec As Long) As Integer

Private Static g_counter As AtomicInt
Private Static g_magic As Byte = 7
Private Static g_bumpN As Integer = 0    ' how many times BumpThread counts
Private Static g_mainTid As Long = 0     ' main thread's tid (SelfThread compares)

' Bumps the shared counter g_bumpN times; returns 0.
Private Function BumpThread(arg As Pointer) As Pointer
  Dim i As Integer = 0
  While i < g_bumpN Do
    AtomicIntAdd(ByRef g_counter, 1)
    i = i + 1
  End While
  Return 0
End Function

' Returns a pointer to the magic byte (exit-value capture).
Private Function RetThread(arg As Pointer) As Pointer
  Return AddressOf(g_magic)
End Function

' Records the thread's own tid + whether it equals the main tid.
Private Static g_selfTid As Long = 0
Private Static g_isMainSelf As Integer = -1
Private Function SelfThread(arg As Pointer) As Pointer
  g_selfTid = ThreadSelf()
  If ThreadIsSelf(g_mainTid) Then
    g_isMainSelf = 1
  Else
    g_isMainSelf = 0
  End If
  Return 0
End Function

Test "ThreadSpawn + ThreadJoin: 4 threads x 1000 atomic increments"
  AtomicIntStore(ByRef g_counter, 0)
  g_bumpN = 1000
  Dim t0 As Long = 0
  Dim t1 As Long = 0
  Dim t2 As Long = 0
  Dim t3 As Long = 0
  Assert ThreadSpawn(AddressOf(BumpThread), 0, ByRef t0)
  Assert ThreadSpawn(AddressOf(BumpThread), 0, ByRef t1)
  Assert ThreadSpawn(AddressOf(BumpThread), 0, ByRef t2)
  Assert ThreadSpawn(AddressOf(BumpThread), 0, ByRef t3)
  Assert t0 <> 0
  Assert t1 <> 0
  Assert t2 <> 0
  Assert t3 <> 0
  Assert ThreadJoin(t0, 0) = 0
  Assert ThreadJoin(t1, 0) = 0
  Assert ThreadJoin(t2, 0) = 0
  Assert ThreadJoin(t3, 0) = 0
  Assert AtomicIntLoad(ByRef g_counter) = 4000
End Test

Test "ThreadJoin captures the thread's exit value"
  Dim tid As Long = 0
  Dim slot As Pointer = 0
  Assert ThreadSpawn(AddressOf(RetThread), 0, ByRef tid)
  Assert ThreadJoin(tid, AddressOf(slot)) = 0
  Assert Not IsNull(slot)
  Assert slot(0) = 7
End Test

Test "ThreadSelf: stable in main, distinct inside a thread"
  Dim m1 As Long = ThreadSelf()
  Dim m2 As Long = ThreadSelf()
  Assert m1 = m2
  Assert ThreadIsSelf(m1)
  g_mainTid = m1
  g_selfTid = 0
  g_isMainSelf = -1
  Dim tid As Long = 0
  Assert ThreadSpawn(AddressOf(SelfThread), 0, ByRef tid)
  Assert ThreadJoin(tid, 0) = 0
  Assert g_selfTid <> 0
  Assert g_selfTid <> m1  ' the worker's tid differs from main's
  Assert g_isMainSelf = 0 ' ThreadIsSelf(main tid) is false inside the worker
End Test

Test "ThreadDetach: a detached thread still runs to completion"
  AtomicIntStore(ByRef g_counter, 0)
  g_bumpN = 500
  Dim tid As Long = 0
  Assert ThreadSpawn(AddressOf(BumpThread), 0, ByRef tid)
  Assert ThreadDetach(tid) = 0
  ' Give it time; the counter must reach 500 without any join.
  Dim guard As Integer = 0
  While (AtomicIntLoad(ByRef g_counter) < 500) And (guard < 2000) Do
    usleep(1000)
    guard = guard + 1
  End While
  Assert AtomicIntLoad(ByRef g_counter) = 500
End Test

' Joining a garbage/foreign tid is undefined on this glibc (it segfaults —
' a plain C reference program crashes the same way), so the defined
' self-join case is what gets tested: EDEADLK, never a crash.
Private Static g_selfJoinRc As Integer = 0
Private Function SelfJoinThread(arg As Pointer) As Pointer
  g_selfJoinRc = ThreadJoin(ThreadSelf(), 0)
  Return 0
End Function

Test "ThreadJoin on the current thread fails with EDEADLK (no crash)"
  g_selfJoinRc = 0
  Dim tid As Long = 0
  Assert ThreadSpawn(AddressOf(SelfJoinThread), 0, ByRef tid)
  Assert ThreadJoin(tid, 0) = 0
  Assert g_selfJoinRc <> 0
End Test
