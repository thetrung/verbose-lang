' std/env.vb — the process environment for hosted targets.
'
' Thin, safe layer over the real libc symbols (1:1 Declare names):
' getenv, setenv, unsetenv. GetEnv returns Null when the name is absent
' (C's contract); the Boolean tier carries the rc so a caller never has
' to guess what setenv/unsetenv answered.
'
' Hosted ONLY: not bare-metal arm-m safe (no environment there). Consumers
' that must stay arm-m-clean simply do not Include this module.

' --- libc FFI (real POSIX symbols) ---
Declare Function getenv(name As Pointer) As Pointer
Declare Function setenv(name As Pointer, value As Pointer, overwrite As Integer) As Integer
Declare Function unsetenv(name As Pointer) As Integer

' The value of name, or Null when it is not set. The pointer stays valid
' for the process's lifetime (libc owns it).
Public Function GetEnv(name As Pointer) As Pointer
  Return getenv(name)
End Function

' True when name is set (even to the empty string).
Public Function HasEnv(name As Pointer) As Boolean
  Return Not IsNull(getenv(name))
End Function

' Sets name to value: 0 on success, -1 on failure (or when the name is
' malformed). overwrite False leaves an existing name untouched (and
' still answers 0 — C's contract).
Public Function SetEnv(name As Pointer, value As Pointer, overwrite As Boolean) As Boolean
  Dim ov As Integer = 0
  If overwrite Then
    ov = 1
  End If
  Return setenv(name, value, ov) = 0
End Function

' Removes name: 0 on success, -1 when it was not set (or malformed).
Public Function UnsetEnv(name As Pointer) As Boolean
  Return unsetenv(name) = 0
End Function
