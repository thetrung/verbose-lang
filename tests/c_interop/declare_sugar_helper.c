/* C side of tests/c_interop/05_declare_sugar.vb — every symbol carries the
   _c suffix so the VerBose Alias binding is observable at link time. */
#include <stddef.h>

int vb_ds_add_c(int a, int b) { return a + b; }

long vb_ds_len_c(const char *s) {
  long n = 0;
  if (!s) return 0;
  while (s[n]) n++;
  return n;
}

unsigned int vb_ds_uint_c(void) { return 4000000000u; }

signed char vb_ds_byte_c(signed char b) { return b; }

unsigned long vb_ds_size_c(void) { return sizeof(void *); }

long vb_ds_ssize_c(void) { return -1; }

void vb_ds_touch_c(void) { }

int vb_ds_plain_c(int n) { return n * 3; }
