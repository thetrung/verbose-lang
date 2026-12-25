const std = @import("std");

fn isPrime(n: u32) bool {
    if (n < 2) return false;
    if (n < 4) return true;
    if (n % 2 == 0 or n % 3 == 0) return false;
    var i: u32 = 5;
    while (i * i <= n) : (i += 6) {
        if (n % i == 0 or n % (i + 2) == 0) return false;
    }
    return true;
}

pub fn main() void {
    const limit: u32 = 8000000;
    var count: i64 = 0;
    var i: u32 = 2;
    while (i < limit) : (i += 1) {
        if (isPrime(i)) count += 1;
    }
    std.debug.print("primes={d}\n", .{count});
}
