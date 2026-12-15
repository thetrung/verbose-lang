' v0.18.0 FFI Declare sugar:
'   1. Alias "c_name" after the name binds the VerBose name to a different C symbol
'   2. Per-target c_* type aliases (c_int, c_uint, c_char, c_long, c_size_t,
'      c_ssize_t, c_void_ptr) — pure parse-time sugar over the native types
'   3. Grouped Declare Extern ... End Declare block (mixed Function/Sub,
'      aliased and plain prototypes)
Declare Extern
  Function vb_ds_add Alias "vb_ds_add_c"(a As c_int, b As c_int) As c_int
  Function vb_ds_len Alias "vb_ds_len_c"(s As c_void_ptr) As c_long
  Function vb_ds_uint Alias "vb_ds_uint_c"() As c_uint
  Function vb_ds_byte Alias "vb_ds_byte_c"(b As c_char) As c_char
  Function vb_ds_size Alias "vb_ds_size_c"() As c_size_t
  Function vb_ds_ssize Alias "vb_ds_ssize_c"() As c_ssize_t
  Sub vb_ds_touch Alias "vb_ds_touch_c"()
End Declare

' Single-prototype form still works with Alias + c_* sugar
Declare Function vb_ds_plain Alias "vb_ds_plain_c"(n As c_int) As c_int

Public Function main() As Integer
  vb_ds_touch()
  Dim s As Pointer = "hello"
  Printf("add=%d len=%ld\n", vb_ds_add(40, 2), vb_ds_len(s))
  Printf("uint=%u size=%lu ssize=%ld\n", vb_ds_uint(), vb_ds_size(), vb_ds_ssize())
  Printf("byte=%d plain=%d touch=1\n", vb_ds_byte(65), vb_ds_plain(7))
  Return 0
End Function
