' VerBose Test Suite: ctx-carrying callbacks (v0.20.0).
' The pattern is plain FuncPtr with a leading Pointer ctx parameter —
' no new callback type, no breaking change. The callee dereferences ctx
' (e.g. via PtrRead) to reach per-caller state. Also covers Task-returning
' ctx callbacks: an Async Function returns a Task, and a plain wrapper
' Function returning Task(...) can be AddressOf'd into a FuncPtr.

Structure Engine
  Dim base As Integer
End Structure

Structure Slot
  Dim cb As FuncPtr(ctx As Pointer, n As Integer) As Integer
End Structure

Private Function SyncCb(ctx As Pointer, n As Integer) As Integer
  Dim e As Engine = PtrRead(ctx, Engine)
  Return e.base + n
End Function

Private Async Function WorkAsync(ctx As Pointer, n As Integer) As Integer
  Dim e As Engine = PtrRead(ctx, Engine)
  Return e.base + n
End Function

Private Function WorkCb(ctx As Pointer, n As Integer) As Task(Integer)
  Return WorkAsync(ctx, n)
End Function

Test "ctx callback via FuncPtr variable"
  Dim e As Engine With ( base = 100 )
  Dim cb As FuncPtr(ctx As Pointer, n As Integer) As Integer = AddressOf(SyncCb)
  Assert cb(AddressOf(e), 5) = 105
  Assert cb(AddressOf(e), 0) = 100
End Test

Test "ctx callback stored in a struct field"
  Dim e As Engine With ( base = 7 )
  Dim s As Slot With ( cb = AddressOf(SyncCb) )
  Assert s.cb(AddressOf(e), 3) = 10
End Test

Test "Task-returning ctx callback via wrapper"
  Dim e As Engine With ( base = 100 )
  Dim tcb As FuncPtr(ctx As Pointer, n As Integer) As Task(Integer) = AddressOf(WorkCb)
  Dim t As Task(Integer) = tcb(AddressOf(e), 3)
  Assert Await t = 103
End Test

Test "two engines share one callback, state comes from ctx"
  Dim e1 As Engine With ( base = 1 )
  Dim e2 As Engine With ( base = 50 )
  Dim cb As FuncPtr(ctx As Pointer, n As Integer) As Integer = AddressOf(SyncCb)
  Assert cb(AddressOf(e1), 10) = 11
  Assert cb(AddressOf(e2), 10) = 60
End Test
