// Naive 1:1 port of the benchLANG primes/fib/mandelbrot workloads.
fn is_prime(n: i32) -> bool {
    if n < 2 { return false; }
    if n < 4 { return true; }
    if n % 2 == 0 || n % 3 == 0 { return false; }
    let mut i = 5;
    while i * i <= n {
        if n % i == 0 || n % (i + 2) == 0 { return false; }
        i += 6;
    }
    true
}

fn fib(n: i32) -> i64 {
    if n < 2 { return n as i64; }
    fib(n - 1) + fib(n - 2)
}

fn bench_primes(limit: i32) -> i64 {
    let mut count: i64 = 0;
    for i in 2..limit {
        if is_prime(i) { count += 1; }
    }
    count
}

fn bench_mandelbrot(size: i32) -> i64 {
    let mut checksum: i64 = 0;
    let fsize = size as f64;
    for py in 0..size {
        let cy = py as f64 / fsize * 3.0 - 1.5;
        for px in 0..size {
            let cx = px as f64 / fsize * 3.0 - 2.0;
            let mut zx = 0.0f64;
            let mut zy = 0.0f64;
            let mut iter = 0;
            while iter < 256 && zx * zx + zy * zy <= 4.0 {
                let nx = zx * zx - zy * zy + cx;
                zy = 2.0 * zx * zy + cy;
                zx = nx;
                iter += 1;
            }
            checksum += iter;
        }
    }
    checksum
}

fn main() {
    let arg = std::env::args().nth(1);
    match arg.as_deref() {
        Some("primes") => println!("{}", bench_primes(8_000_000)),
        Some("fib") => println!("{}", fib(43)),
        Some("mandelbrot") => println!("{}", bench_mandelbrot(2048)),
        _ => std::process::exit(1),
    }
}