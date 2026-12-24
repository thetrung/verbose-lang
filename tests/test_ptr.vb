' VerBose Test Suite: Ptr(Of T) typed raw pointers (std/span.vb, v0.20.0).
' A pointer carrying its pointee type: element-indexed load/store with no
' explicit type argument and no manual SizeOf/offset arithmetic.

Include "../std/span.vb"
Include "harness.vb"

Structure Holder
  Dim cell As Ptr(Of Integer)
End Structure

Test "Ptr(Of Integer) load/store on a Dim array"
  Dim a(5) As Integer = (10, 20, 30, 40, 50)
  Dim p As Ptr(Of Integer) = PtrFrom(Of Integer)(AddressOf(a(0)))
  Assert PtrLoad(p, 0) = 10
  Assert PtrLoad(p, 4) = 50
  Assert PtrLoad(p, 2) = 30, "type inferred from receiver"
  Dim i As Integer = 3
  Assert PtrLoad(p, i) = 40, "Integer index widens to Long"
  PtrStore(p, 1, 99)
  Assert a(1) = 99, "store writes through"
  Assert PtrLoad(p, 1) = 99
End Test

Test "Ptr(Of Long) mirrors the qwen4 stream.vb pattern"
  Dim buf(4) As Long = (1000, 2000, 3000, 4000)
  Dim p As Ptr(Of Long) = PtrFrom(Of Long)(AddressOf(buf(0)))
  For i = 0 To 3 Do
    Assert PtrLoad(p, i) = Long(1000 * (i + 1))
  End For
  PtrStore(p, 2, 42)
  Assert buf(2) = 42
  Assert PtrLoad(p, 2) = 42
End Test

Test "Ptr(Of Byte) on a HeapAllocBytes buffer"
  Dim raw As Pointer = HeapAllocBytes(8)
  Dim p As Ptr(Of Byte) = PtrFrom(Of Byte)(raw)
  PtrStore(p, 0, 65)
  PtrStore(p, 7, 90)
  Assert PtrLoad(p, 0) = 65
  Assert PtrLoad(p, 7) = 90
  HeapFree(raw)
End Test

Test "Ptr(Of Double) and Ptr(Of Pointer)"
  Dim d(3) As Double = (1.5, 2.5, 3.5)
  Dim dp As Ptr(Of Double) = PtrFrom(Of Double)(AddressOf(d(0)))
  Assert PtrLoad(dp, 1) = 2.5
  PtrStore(dp, 1, 9.25)
  Assert d(1) = 9.25
  Dim pp As Ptr(Of Pointer) = PtrFrom(Of Pointer)(AddressOf(d(0)))
  Dim saved As Pointer = PtrLoad(pp, 0)
  Assert Not IsNull(saved), "pointer element is the slot address"
End Test

Test "PtrAt shifts the base pointer by elements"
  Dim a(5) As Integer = (10, 20, 30, 40, 50)
  Dim p As Ptr(Of Integer) = PtrFrom(Of Integer)(AddressOf(a(0)))
  Dim q As Ptr(Of Integer) = PtrAt(p, 2)
  Assert PtrLoad(q, 0) = 30, "shifted base reads a(2)"
  Assert PtrLoad(q, 2) = 50, "shifted base reads a(4)"
  PtrStore(q, 1, 77)
  Assert a(3) = 77, "store through shifted base"
End Test

Test "Ptr(Of Integer) in a struct field"
  Dim a(3) As Integer = (1, 2, 3)
  Dim h As Holder With ( cell = PtrFrom(Of Integer)(AddressOf(a(0))) )
  Assert PtrLoad(Of Integer)(h.cell, 2) = 3, "struct field Ptr load (explicit (Of ...))"
  PtrStore(Of Integer)(h.cell, 0, 9)
  Assert a(0) = 9
End Test

Test "PtrFrom wraps null and non-null pointers verbatim"
  Dim a(2) As Integer = (1, 2)
  Dim p As Ptr(Of Pointer) = PtrFrom(Of Pointer)(AddressOf(a(0)))
  Assert Not IsNull(p.data), "non-null pointer wraps verbatim"
  Dim zero As Ptr(Of Integer) = PtrFrom(Of Integer)(0)
  Assert IsNull(zero.data), "null pointer wraps as data = 0"
End Test