// Naive 1:1 port of the benchLANG primes/fib/mandelbrot workloads.
package main

import (
	"fmt"
	"os"
)

func isPrime(n int) bool {
	if n < 2 { return false }
	if n < 4 { return true }
	if n%2 == 0 || n%3 == 0 { return false }
	for i := 5; i*i <= n; i += 6 {
		if n%i == 0 || n%(i+2) == 0 { return false }
	}
	return true
}

func fib(n int) int64 {
	if n < 2 { return int64(n) }
	return fib(n-1) + fib(n-2)
}

func benchPrimes(limit int) int64 {
	count := int64(0)
	for i := 2; i < limit; i++ {
		if isPrime(i) { count++ }
	}
	return count
}

func benchMandelbrot(size int) int64 {
	checksum := int64(0)
	fsize := float64(size)
	for py := 0; py < size; py++ {
		cy := float64(py)/fsize*3.0 - 1.5
		for px := 0; px < size; px++ {
			cx := float64(px)/fsize*3.0 - 2.0
			zx, zy := 0.0, 0.0
			iter := 0
			for iter < 256 && zx*zx+zy*zy <= 4.0 {
				nx := zx*zx - zy*zy + cx
				zy = 2.0*zx*zy + cy
				zx = nx
				iter++
			}
			checksum += int64(iter)
		}
	}
	return checksum
}

func main() {
	if len(os.Args) < 2 { os.Exit(1) }
	switch os.Args[1] {
	case "primes":
		fmt.Println(benchPrimes(8000000))
	case "fib":
		fmt.Println(fib(43))
	case "mandelbrot":
		fmt.Println(benchMandelbrot(2048))
	default:
		os.Exit(1)
	}
}