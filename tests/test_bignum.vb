' VerBose-Lang Test Suite: BigNum (512-bit fixed-capacity signed integers)

Include "harness.vb"
Include "../std/bignum.vb"

Test "Construction: zero, BnFromLong/ULong edges, Long.MinValue"
  Dim z As BigNum
  Assert BnCmp(z, BnZero()) = 0
  Assert BnFromLong(0).n = 0
  Assert Not BnFromLong(0).neg
  Assert BnFromLong(1).limbs(0) = UInt(1)
  Assert BnFromLong(255).limbs(0) = UInt(255)
  Assert BnFromLong(65536).limbs(0) = UInt(65536)
  Assert BnFromLong(65536).n = 1
  Assert BnFromLong(-65536).limbs(0) = UInt(65536)
  Assert BnFromLong(-65536).neg
  Assert BnFromULong(4294967296).limbs(1) = UInt(1)
  Assert BnFromLong(9223372036854775807).n = 2
  ' ULLONG_MAX cannot be written as a literal (the lexer wraps above
  ' Long.MaxValue); ULong(-1) is the identical bit pattern.
  Assert BnFromULong(ULong(-1)).n = 2
  ' Long.MinValue via u64 negate: 2^63 -> limb1 = 2^31, limb0 = 0
  Dim mn As BigNum = BnFromLong(-9223372036854775807 - 1)
  Assert mn.neg
  Assert mn.limbs(0) = UInt(0)
  Assert mn.limbs(1) = UInt(2147483648)


End Test
Test "Add: same sign, carry chains, mixed signs"
  Assert BnCmp(BnAdd(BnFromLong(2), BnFromLong(3)), BnFromLong(5)) = 0
  Assert BnCmp(BnAdd(BnZero(), BnZero()), BnZero()) = 0
  Assert BnCmp(BnAdd(BnFromLong(5), BnZero()), BnFromLong(5)) = 0
  ' 32-bit limb carry chain: (2^32 - 1) + 1 = 2^32
  Dim m1 As BigNum = BnFromString("4294967295")
  Dim one As BigNum = BnFromLong(1)
  Dim m2 As BigNum = BnAdd(m1, one)
  Assert m2.limbs(0) = UInt(0)
  Assert m2.limbs(1) = UInt(1)
  Assert m2.n = 2
  ' multi-limb carry: (2^64 - 1) + 1 = 2^64
  Dim big As BigNum = BnFromString("18446744073709551615")
  Dim b2 As BigNum = BnAdd(big, one)
  Assert b2.limbs(0) = UInt(0)
  Assert b2.limbs(1) = UInt(0)
  Assert b2.limbs(2) = UInt(1)
  ' mixed signs and neg + neg
  Assert BnCmp(BnAdd(BnFromLong(-5), BnFromLong(3)), BnFromLong(-2)) = 0
  Assert BnCmp(BnAdd(BnFromLong(5), BnFromLong(-8)), BnFromLong(-3)) = 0
  Assert BnCmp(BnAdd(BnFromLong(-5), BnFromLong(5)), BnZero()) = 0
  Assert BnCmp(BnAdd(BnFromLong(-5), BnFromLong(-7)), BnFromLong(-12)) = 0


End Test
Test "Sub: mixed signs, borrow chains"
  Assert BnCmp(BnSub(BnFromLong(5), BnFromLong(8)), BnFromLong(-3)) = 0
  Assert BnCmp(BnSub(BnFromLong(-5), BnFromLong(3)), BnFromLong(-8)) = 0
  Assert BnCmp(BnSub(BnZero(), BnFromLong(5)), BnFromLong(-5)) = 0
  Assert BnCmp(BnSub(BnFromLong(5), BnZero()), BnFromLong(5)) = 0
  ' 2^64 - 1 - 1 = 2^64 - 2
  Dim big As BigNum = BnFromString("18446744073709551615")
  Dim r As BigNum = BnSub(big, BnFromLong(1))
  Assert r.limbs(0) = UInt(4294967294)
  Assert r.limbs(1) = UInt(4294967295)
  ' identity: (x - y) + y = x on a big pair
  Dim x As BigNum = BnFromString("100000000000000000000000000000000000000000000")
  Dim y As BigNum = BnFromString("1234567890123456789012345678901")
  Assert BnCmp(BnAdd(BnSub(x, y), y), x) = 0


End Test
Test "Mul: cross-limb products, carry propagation, signs, zero"
  Dim s65 As BigNum = BnFromLong(65535)
  Dim sq As BigNum = BnMul(s65, s65)   ' 4294836225 < 2^32: single limb
  Assert sq.limbs(0) = UInt(4294836225)
  Assert sq.n = 1
  ' (2^32 - 1)^2 = 2^64 - 2^33 + 1 -> limb0 = 1, limb1 = 2^32 - 2
  Dim m1 As BigNum = BnFromString("4294967295")
  Dim m2 As BigNum = BnMul(m1, m1)
  Assert m2.limbs(0) = UInt(1)
  Assert m2.limbs(1) = UInt(4294967294)
  Assert m2.n = 2
  ' 2^32 * 2^32 = 2^64 -> limb 2
  Dim p32 As BigNum = BnFromString("4294967296")
  Dim p64 As BigNum = BnMul(p32, p32)
  Assert p64.limbs(0) = UInt(0)
  Assert p64.limbs(1) = UInt(0)
  Assert p64.limbs(2) = UInt(1)
  ' 2^100 * 2^100 = 2^200 -> limb 6 bit 8, n = 7
  Dim b100 As BigNum = BnFromString("1267650600228229401496703205376")
  Dim b200 As BigNum = BnMul(b100, b100)
  Assert b200.limbs(0) = UInt(0)
  Assert b200.limbs(5) = UInt(0)
  Assert b200.limbs(6) = UInt(256)
  Assert b200.n = 7
  ' sign rules and zero
  Assert BnCmp(BnMul(BnFromLong(-6), BnFromLong(7)), BnFromLong(-42)) = 0
  Assert BnCmp(BnMul(BnFromLong(-6), BnFromLong(-7)), BnFromLong(42)) = 0
  Assert BnCmp(BnMul(BnZero(), BnFromLong(123)), BnZero()) = 0
  Assert BnCmp(BnMul(BnFromLong(123), BnZero()), BnZero()) = 0


End Test
Test "Div/Mod: truncation toward zero, remainder sign, identities"
  Assert BnCmp(BnDiv(BnFromLong(7), BnFromLong(2)), BnFromLong(3)) = 0
  Assert BnCmp(BnMod(BnFromLong(7), BnFromLong(2)), BnFromLong(1)) = 0
  Assert BnCmp(BnDiv(BnFromLong(-7), BnFromLong(2)), BnFromLong(-3)) = 0
  Assert BnCmp(BnMod(BnFromLong(-7), BnFromLong(2)), BnFromLong(-1)) = 0
  Assert BnCmp(BnDiv(BnFromLong(7), BnFromLong(-2)), BnFromLong(-3)) = 0
  Assert BnCmp(BnMod(BnFromLong(7), BnFromLong(-2)), BnFromLong(1)) = 0
  Assert BnCmp(BnDiv(BnFromLong(-7), BnFromLong(-2)), BnFromLong(3)) = 0
  Assert BnCmp(BnMod(BnFromLong(-7), BnFromLong(-2)), BnFromLong(-1)) = 0
  Assert BnCmp(BnDiv(BnFromLong(100), BnFromLong(10)), BnFromLong(10)) = 0
  Assert BnCmp(BnMod(BnFromLong(100), BnFromLong(10)), BnZero()) = 0
  ' a < b: quotient 0, remainder a
  Assert BnCmp(BnDiv(BnFromLong(3), BnFromLong(7)), BnZero()) = 0
  Assert BnCmp(BnMod(BnFromLong(3), BnFromLong(7)), BnFromLong(3)) = 0
  ' zero divisor returns 0 (documented)
  Assert BnCmp(BnDiv(BnFromLong(5), BnZero()), BnZero()) = 0
  Assert BnCmp(BnMod(BnFromLong(5), BnZero()), BnZero()) = 0
  ' big exact division: 2^200 / 2^100 = 2^100, remainder 0
  Dim b100 As BigNum = BnFromString("1267650600228229401496703205376")
  Dim b200 As BigNum = BnMul(b100, b100)
  Assert BnCmp(BnDiv(b200, b100), b100) = 0
  Assert BnCmp(BnMod(b200, b100), BnZero()) = 0
  ' div-mod identity on a big non-exact pair, positive and negative dividend
  Dim x As BigNum = BnFromString("100000000000000000000000000000000000000000000")
  Dim y As BigNum = BnFromString("1234567890123456789012345678901")
  Dim q As BigNum = BnDiv(x, y)
  Dim rr As BigNum = BnMod(x, y)
  Assert BnCmp(BnAdd(BnMul(q, y), rr), x) = 0
  Dim negx As BigNum = BnSub(BnZero(), x)
  Assert BnCmp(BnDiv(negx, y), BnSub(BnZero(), q)) = 0
  Assert BnCmp(BnMod(negx, y), BnSub(BnZero(), rr)) = 0


End Test
Test "Cmp ordering and comparison operators"
  Assert BnCmp(BnFromLong(-5), BnFromLong(-2)) < 0
  Assert BnCmp(BnFromLong(-2), BnZero()) < 0
  Assert BnCmp(BnZero(), BnFromLong(2)) < 0
  Assert BnCmp(BnFromLong(2), BnFromLong(5)) < 0
  Assert BnCmp(BnFromLong(5), BnFromLong(5)) = 0
  Assert BnCmp(BnFromString("1267650600228229401496703205376"), BnFromString("1267650600228229401496703205377")) < 0
  Dim a As BigNum = BnFromLong(-5)
  Dim b As BigNum = BnFromLong(5)
  Assert a < b
  Assert b > a
  Assert a <= a
  Assert b >= b
  Assert a = a
  Assert a <> b
  Assert Not (a = b)


End Test
Test "Operator overloads: + - unary- * / Mod"
  Dim x As BigNum = BnFromLong(100)
  Dim y As BigNum = BnFromLong(7)
  Assert (x + y) = BnFromLong(107)
  Assert (x - y) = BnFromLong(93)
  Assert (x * y) = BnFromLong(700)
  Assert (x / y) = BnFromLong(14)
  Assert (x Mod y) = BnFromLong(2)
  Assert (-x) = BnFromLong(-100)
  Assert (-BnFromLong(0)) = BnZero()
  Assert ((x + y) - y) = x


End Test
Test "FromString: sign, digits, junk, null, 155-digit max"
  Assert BnCmp(BnFromString("0"), BnZero()) = 0
  Assert BnCmp(BnFromString("-42"), BnFromLong(-42)) = 0
  Assert BnCmp(BnFromString("+7"), BnFromLong(7)) = 0
  Assert BnCmp(BnFromString("abc"), BnZero()) = 0
  Assert BnCmp(BnFromString(""), BnZero()) = 0
  Assert BnCmp(BnFromString("123abc456"), BnFromLong(123)) = 0
  Assert BnCmp(BnFromString("4294967296"), BnFromULong(4294967296)) = 0
  Dim np As Pointer = 0
  Assert BnCmp(BnFromString(np), BnZero()) = 0
  ' 2^512 - 1: all 16 limbs full
  Dim mx As BigNum = BnFromString("13407807929942597099574024998205846127479365820592393377723561443721764030073546976801874298166903427690031858186486050853753882811946569946433649006084095")
  Assert mx.n = 16
  Assert mx.limbs(0) = UInt(4294967295)
  Assert mx.limbs(15) = UInt(4294967295)


End Test
Test "ToString: zero, negatives, 155-digit max, buffer contract, round-trip"
  Dim buf(160) As Byte
  Assert BnToString(BnZero(), buf, 160) = 1
  Assert Integer(buf(0)) = 48
  Assert Integer(buf(1)) = 0
  Assert BnToString(BnFromLong(-42), buf, 160) = 3
  Assert Integer(buf(0)) = 45
  Assert Integer(buf(1)) = 52
  Assert Integer(buf(2)) = 50
  Assert Integer(buf(3)) = 0
  ' buffer too small -> -1, nothing written
  Assert BnToString(BnFromLong(7), buf, 1) = -1
  Assert BnToString(BnFromLong(-42), buf, 3) = -1
  ' 2^512 - 1 is exactly 155 digits
  Dim mx As BigNum = BnFromString("13407807929942597099574024998205846127479365820592393377723561443721764030073546976801874298166903427690031858186486050853753882811946569946433649006084095")
  Assert BnToString(mx, buf, 160) = 155
  Assert Integer(buf(0)) = 49
  Assert Integer(buf(154)) = 53
  Assert Integer(buf(155)) = 0
  ' round-trip through the NUL-terminated buffer
  Assert BnCmp(BnFromString(buf), mx) = 0


End Test
Test "512-bit wrap (documented behavior)"
  Dim mx As BigNum = BnFromString("13407807929942597099574024998205846127479365820592393377723561443721764030073546976801874298166903427690031858186486050853753882811946569946433649006084095")
  ' 2^512 - 1 + 1 wraps to 0
  Assert BnCmp(BnAdd(mx, BnFromLong(1)), BnZero()) = 0
  ' 2 * (2^512 - 1) = 2^513 - 2 wraps to 2^512 - 2
  Dim w As BigNum = BnMul(mx, BnFromLong(2))
  Assert w.n = 16
  Assert w.limbs(0) = UInt(4294967294)
  Assert w.limbs(1) = UInt(4294967295)
  Assert w.limbs(15) = UInt(4294967295)


End Test
Test "fib past Long's reach: fib(92) matches Long, fib(100)/fib(200) verified"
  ' fib(92) = 7540113804746346429 still fits in Long (fib(93) does not)
  Dim la As Long = 1, lb As Long = 1
  For i = 0 To 89
    Dim t As Long = la + lb
    la = lb
    lb = t
  End For
  Assert lb = 7540113804746346429
  ' BigNum fib(92) must agree with the Long result
  Dim h0 As BigNum = BnZero(), h1 As BigNum = BnFromLong(1)
  For i = 0 To 90
    Dim t2 As BigNum = h0 + h1
    h0 = h1
    h1 = t2
  End For
  Assert BnCmp(h1, BnFromLong(lb)) = 0
  ' fib(100) = 354224848179261915075
  Dim g0 As BigNum = BnZero(), g1 As BigNum = BnFromLong(1)
  For i = 0 To 98
    Dim t3 As BigNum = g0 + g1
    g0 = g1
    g1 = t3
  End For
  Assert BnCmp(g1, BnFromString("354224848179261915075")) = 0
  ' fib(200) = 280571172992510140037611932413038677189525 (41 digits, 137 bits)
  Dim f0 As BigNum = BnZero(), f1 As BigNum = BnFromLong(1)
  For i = 0 To 198
    Dim t4 As BigNum = f0 + f1
    f0 = f1
    f1 = t4
  End For
  Assert BnCmp(f1, BnFromString("280571172992510140037611932413038677189525")) = 0
  Dim buf(64) As Byte
  Assert BnToString(f1, buf, 64) = 42

End Test
