// Naive 1:1 port of the benchLANG primes/fib/mandelbrot workloads.
package main

import "core:fmt"
import "core:os"

is_prime :: proc(n: int) -> bool {
	if n < 2 { return false }
	if n < 4 { return true }
	if n % 2 == 0 || n % 3 == 0 { return false }
	for i := 5; i*i <= n; i += 6 {
		if n % i == 0 || n % (i + 2) == 0 { return false }
	}
	return true
}

fib :: proc(n: int) -> int {
	if n < 2 { return n }
	return fib(n - 1) + fib(n - 2)
}

bench_primes :: proc(limit: int) -> int {
	count := 0
	for i := 2; i < limit; i += 1 {
		if is_prime(i) { count += 1 }
	}
	return count
}

bench_mandelbrot :: proc(size: int) -> int {
	checksum := 0
	fsize := f64(size)
	for py := 0; py < size; py += 1 {
		cy := f64(py) / fsize * 3.0 - 1.5
		for px := 0; px < size; px += 1 {
			cx := f64(px) / fsize * 3.0 - 2.0
			zx, zy := 0.0, 0.0
			iter := 0
			for iter < 256 && zx*zx + zy*zy <= 4.0 {
				nx := zx*zx - zy*zy + cx
				zy = 2.0*zx*zy + cy
				zx = nx
				iter += 1
			}
			checksum += iter
		}
	}
	return checksum
}

main :: proc() {
	args := os.args
	if len(args) < 2 { os.exit(1) }
	switch args[1] {
	case "primes":
		fmt.println(bench_primes(8000000))
	case "fib":
		fmt.println(fib(43))
	case "mandelbrot":
		fmt.println(bench_mandelbrot(2048))
	case:
		os.exit(1)
	}
}