' std/gpu.vb test suite.
'
' GPU getters are exercised for their CONTRACT (a plausible value or -1,
' never a crash), not for a specific device — the suite must pass on a
' machine with no NVIDIA GPU. /proc/meminfo checks run only where the file
' exists (Linux).

Include "harness.vb"
Include "../std/gpu.vb"

Test "GPU getters honour the -1 contract without crashing"
  Dim a As Arena = ArenaCreate(65536)
  Dim t As Long = GpuVramTotalMiB(ByRef a)
  Assert t >= 0 Or t = -1, "vram total is plausible or unknown"
  Dim f As Long = GpuVramFreeMiB(ByRef a)
  Assert f >= 0 Or f = -1, "vram free is plausible or unknown"
  Dim u As Long = GpuUtilPct(ByRef a)
  Assert u >= 0 Or u = -1, "util is plausible or unknown"
  Dim temp As Long = GpuTempC(ByRef a)
  Assert temp >= 0 Or temp = -1, "temp is plausible or unknown"
  Dim name As Pointer = GpuName(ByRef a)
  Assert Not IsNull(name), "name is never null (empty when absent)"
End Test

Test "Host memory probes read /proc/meminfo where it exists"
  Dim a As Arena = ArenaCreate(65536)
  If IoFileExists("/proc/meminfo") Then
    Dim total As Long = HostMemTotalMiB(ByRef a)
    Assert total > 0, "MemTotal parsed"
    Dim avail As Long = HostMemAvailableMiB(ByRef a)
    Assert avail > 0, "MemAvailable parsed"
    Assert avail <= total, "available never exceeds total"
  End If
End Test