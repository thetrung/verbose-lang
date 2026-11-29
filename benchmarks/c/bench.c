#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int is_prime(int n) {
    if (n < 2) return 0;
    if (n < 4) return 1;
    if (n % 2 == 0 || n % 3 == 0) return 0;
    for (int i = 5; i * i <= n; i += 6)
        if (n % i == 0 || n % (i + 2) == 0) return 0;
    return 1;
}
static long long bench_primes(int limit) {
    long long count = 0;
    for (int i = 2; i < limit; i++)
        if (is_prime(i)) count++;
    return count;
}
static long long fib(int n) { return n < 2 ? n : fib(n - 1) + fib(n - 2); }
static long long bench_mandelbrot(int size) {
    long long checksum = 0;
    for (int py = 0; py < size; py++) {
        double cy = (double)py / size * 3.0 - 1.5;
        for (int px = 0; px < size; px++) {
            double cx = (double)px / size * 3.0 - 2.0;
            double zx = 0.0, zy = 0.0;
            int iter = 0;
            while (iter < 256 && zx * zx + zy * zy <= 4.0) {
                double nx = zx * zx - zy * zy + cx;
                zy = 2.0 * zx * zy + cy;
                zx = nx;
                iter++;
            }
            checksum += iter;
        }
    }
    return checksum;
}
int main(int argc, char **argv) {
    if (argc < 2) return 1;
    if (strcmp(argv[1], "primes") == 0) { printf("%lld\n", bench_primes(8000000)); return 0; }
    if (strcmp(argv[1], "fib") == 0) { printf("%lld\n", fib(43)); return 0; }
    if (strcmp(argv[1], "mandelbrot") == 0) { printf("%lld\n", bench_mandelbrot(2048)); return 0; }
    return 1;
}
