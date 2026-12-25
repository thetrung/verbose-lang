const std = @import("std");

fn fib(n: u32) i64 {
    return if (n < 2) @as(i64, n) else fib(n - 1) + fib(n - 2);
}

pub fn main() void {
    std.debug.print("fib43={d}\n", .{fib(43)});
}
