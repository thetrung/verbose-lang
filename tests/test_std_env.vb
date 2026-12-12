' Pure-VerBose test suite for std/env.vb

Include "../std/env.vb"
Include "harness.vb"

Declare Function strcmp(a, b As Pointer) As Integer

Test "env: set/get/unset round-trip"
  UnsetEnv("VB_STD_ENV_TEST")
  Assert Not HasEnv("VB_STD_ENV_TEST"), "the clean slate is absent"
  Assert IsNull(GetEnv("VB_STD_ENV_TEST"))
  Assert SetEnv("VB_STD_ENV_TEST", "hello", True)
  Assert HasEnv("VB_STD_ENV_TEST")
  Assert strcmp(GetEnv("VB_STD_ENV_TEST"), "hello") = 0
  Assert SetEnv("VB_STD_ENV_TEST", "other", False), "overwrite=0 still answers success"
  Assert strcmp(GetEnv("VB_STD_ENV_TEST"), "hello") = 0, "overwrite=0 leaves the value"
  Assert SetEnv("VB_STD_ENV_TEST", "again", True)
  Assert strcmp(GetEnv("VB_STD_ENV_TEST"), "again") = 0
  Assert UnsetEnv("VB_STD_ENV_TEST")
  Assert Not HasEnv("VB_STD_ENV_TEST")
  ' glibc answers 0 for an absent name (POSIX leaves ENOENT to the
  ' implementation) — the wrapper just carries the rc, so no assertion here
End Test
