const std = @import("std");

pub fn main() void {
    const size: usize = 2048;
    var checksum: i64 = 0;
    const fsize: f64 = @floatFromInt(size);
    var py: usize = 0;
    while (py < size) : (py += 1) {
        const cy = @as(f64, @floatFromInt(py)) / fsize * 3.0 - 1.5;
        var px: usize = 0;
        while (px < size) : (px += 1) {
            const cx = @as(f64, @floatFromInt(px)) / fsize * 3.0 - 2.0;
            var zx: f64 = 0.0;
            var zy: f64 = 0.0;
            var iter: i32 = 0;
            while (iter < 256 and zx * zx + zy * zy <= 4.0) : (iter += 1) {
                const nx = zx * zx - zy * zy + cx;
                zy = 2.0 * zx * zy + cy;
                zx = nx;
            }
            checksum += @as(i64, iter);
        }
    }
    std.debug.print("mandelbrot={d}\n", .{checksum});
}
