' Mandelbrot - 2048x2048 pixels, 256 iterations (matches benchLANG "mandelbrot" exactly).
' Result must be 199372603.

Public Function main() As Integer
  Dim size As Integer = 2048
  Dim checksum As Integer = 0
  Dim py As Integer
  Dim px As Integer
  Dim cy As Double
  Dim cx As Double
  Dim zx As Double
  Dim zy As Double
  Dim nx As Double
  Dim iter As Integer
  For py = 0 To size - 1 Do
    cy = (Double(py) / Double(size)) * 3.0 - 1.5
    For px = 0 To size - 1 Do
      cx = (Double(px) / Double(size)) * 3.0 - 2.0
      zx = 0.0
      zy = 0.0
      iter = 0
      While iter < 256 And (zx * zx + zy * zy) <= 4.0 Do
        nx = zx * zx - zy * zy + cx
        zy = 2.0 * zx * zy + cy
        zx = nx
        iter = iter + 1
      End While
      checksum = checksum + iter
    End For
  End For
  Printf("mandelbrot=%d\n", checksum)
  Return 0
End Function
