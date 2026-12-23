' std/gpu.vb — GPU + host-memory telemetry probe (hosted, NVIDIA-first).
'
' No NVML, no driver API: each probe spawns nvidia-smi with a fixed
' --query-gpu=<field> --format=csv,noheader,nounits command through popen
' and parses the single CSV value (first line = GPU 0; multi-GPU boxes get
' GPU 0 only — extend with a line index if that ever matters). Host memory
' reads /proc/meminfo. Telemetry samples at ~1 Hz, so one short process per
' field group is fine; cache the results, never probe per request.
'
' Failure contract: every numeric getter returns -1 when the probe fails
' or the field reads N/A, so callers never confuse "unknown" with a real 0.
' GpuName returns "" (empty string) when no NVIDIA device answers.
'
' Hosted ONLY (needs fork/exec + /proc); not bare-metal arm-m safe.

Include "strings.vb"
Include "io.vb"

Declare Function popen(cmd As Pointer, mode As Pointer) As Pointer
Declare Function pclose(fp As Pointer) As Integer

' --- internals -------------------------------------------------------------

' Run a fixed nvidia-smi query; return the first stdout line (arena, NUL-
' terminated) or NULL when the command fails / prints nothing. stderr is
' silenced so a missing nvidia-smi stays quiet.
Private Function GpuQueryLine(ByRef a As Arena, query As Pointer) As Pointer
  Dim prefix As Pointer = StrConcat(ByRef a, "nvidia-smi --query-gpu=", query)
  If IsNull(prefix) Then
    Return 0
  End If
  Dim cmd As Pointer = StrConcat(ByRef a, prefix, " --format=csv,noheader,nounits 2>/dev/null")
  If IsNull(cmd) Then
    Return 0
  End If
  Dim fp As Pointer = popen(cmd, "r")
  If IsNull(fp) Then
    Return 0
  End If
  Dim line As IoBuf = IoReadLine(ByRef a, fp)
  pclose(fp)
  If Not line.ok Then
    Return 0
  End If
  Return line.data
End Function

' Parse a nounits CSV value: integer, or -1 for empty/N/A/garbage.
' Leading spaces are skipped; a leading '[' is the "[N/A]" marker.
Private Function GpuParseValue(s As Pointer) As Long
  If IsNull(s) Then
    Return -1
  End If
  Dim n As Integer = StrLen(s)
  Dim i As Integer = 0
  While i < n Do
    Dim b As Integer = ByteAt(s, i)
    If b = 32 Then
      i = i + 1
    Else
      Break
    End If
  End While
  If i >= n Then
    Return -1
  End If
  If ByteAt(s, i) = 91 Then   ' '[' -> "[N/A]"
    Return -1
  End If
  Dim neg As Boolean = False
  If ByteAt(s, i) = 45 Then   ' '-'
    neg = True
    i = i + 1
  End If
  Dim v As Long = 0
  Dim any As Boolean = False
  While i < n Do
    Dim c As Integer = ByteAt(s, i)
    If c < 48 Or c > 57 Then
      Break
    End If
    v = v * 10 + Long(c - 48)
    any = True
    i = i + 1
  End While
  If Not any Then
    Return -1
  End If
  If neg Then
    Return -v
  End If
  Return v
End Function

' Read /proc/meminfo and pull one "Key:" value in KiB, returned as MiB.
' -1 when the file or key is missing. Line-by-line via Fopen/IoReadLine —
' IoReadFile cannot size a /proc file (st_size = 0), so it would read empty.
Private Function GpuMeminfoMiB(ByRef a As Arena, key As Pointer) As Long
  Dim fp As Pointer = Fopen("/proc/meminfo", "r")
  If IsNull(fp) Then
    Return -1
  End If
  Dim result As Long = -1
  Dim done As Boolean = False
  While Not done Do
    Dim line As IoBuf = IoReadLine(ByRef a, fp)
    If Not line.ok Then
      Break
    End If
    If StrStartsWith(line.data, key) Then
      Dim n As Integer = StrLen(line.data)
      Dim i As Integer = StrLen(key)
      Dim v As Long = 0
      Dim any As Boolean = False
      While i < n Do
        Dim c As Integer = ByteAt(line.data, i)
        If (c >= 48) And (c <= 57) Then
          v = v * 10 + Long(c - 48)
          any = True
        Else
          If any Then
            Break
          End If
        End If
        i = i + 1
      End While
      If any Then
        result = v / Long(1024)
      End If
      done = True
    End If
  End While
  Fclose(fp)
  Return result
End Function

' --- public API ------------------------------------------------------------

' NVIDIA device name (GPU 0), "" when no NVIDIA device answers.
Public Function GpuName(ByRef a As Arena) As Pointer
  Dim line As Pointer = GpuQueryLine(ByRef a, "name")
  If IsNull(line) Then
    Return ""
  End If
  Dim t As Pointer = StrTrim(ByRef a, line)
  If IsNull(t) Then
    Return ""
  End If
  Return t
End Function

Public Function GpuHasNvidia(ByRef a As Arena) As Boolean
  Dim line As Pointer = GpuQueryLine(ByRef a, "name")
  Return Not IsNull(line)
End Function

' VRAM total in MiB (memory.total).
Public Function GpuVramTotalMiB(ByRef a As Arena) As Long
  Return GpuParseValue(GpuQueryLine(ByRef a, "memory.total"))
End Function

' VRAM free in MiB (memory.free).
Public Function GpuVramFreeMiB(ByRef a As Arena) As Long
  Return GpuParseValue(GpuQueryLine(ByRef a, "memory.free"))
End Function

' VRAM used in MiB (memory.used).
Public Function GpuVramUsedMiB(ByRef a As Arena) As Long
  Return GpuParseValue(GpuQueryLine(ByRef a, "memory.used"))
End Function

' GPU utilisation percent (utilization.gpu).
Public Function GpuUtilPct(ByRef a As Arena) As Long
  Return GpuParseValue(GpuQueryLine(ByRef a, "utilization.gpu"))
End Function

' GPU temperature in degrees C (temperature.gpu).
Public Function GpuTempC(ByRef a As Arena) As Long
  Return GpuParseValue(GpuQueryLine(ByRef a, "temperature.gpu"))
End Function

' Host RAM total in MiB (/proc/meminfo MemTotal).
Public Function HostMemTotalMiB(ByRef a As Arena) As Long
  Return GpuMeminfoMiB(ByRef a, "MemTotal:")
End Function

' Host RAM available in MiB (/proc/meminfo MemAvailable; -1 elsewhere).
Public Function HostMemAvailableMiB(ByRef a As Arena) As Long
  Return GpuMeminfoMiB(ByRef a, "MemAvailable:")
End Function