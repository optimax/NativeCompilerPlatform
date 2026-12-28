// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/atan2/atan2.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded atan2 function for two binary64 values.
//
// Copyright (c) 2024-2025 Paul Zimmermann and Alexei Sibidanov
//
// This file is part of the CORE-MATH project
// (https://core-math.gitlabpages.inria.fr/).
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
#nullable enable

namespace CoreMath
{
    using System;
    using static CoreMathBuiltins;

    public static unsafe class CoreMathAtan2
    {
        /* This implementation was possible with the help of Silviu-Ioan Filip,
           who designed the code to generate a rational approximation of atan(z)
           over (0,1). See comments before P[] and Q[] below. */

        /* ==== tint.h ==== */

        // the following represent (-1)^sgn*(h/2^64+m/2^128+l/2^192)*2^ex
        // we have either h=m=l=0 to represent +0 or -0
        // or the most significant bit of h is 1
        // the C's union tint_t: m, h, l, ex and sgn, and _h the u128 of m and h, _l, _ex and _sgn l, ex and sgn
        struct tint_t
        {
            public ulong m;
            public ulong h;
            public ulong l;
            public long ex;
            public ulong sgn;
            public UInt128 _h { get => U128(m, h); set { m = (ulong)value; h = (ulong)(value >> 64); } }
            public ulong _l { get => l; set => l = value; }
            public long _ex { get => ex; set => ex = value; }
            public ulong _sgn { get => sgn; set => sgn = value; }
        }

        // a C table of tint_t: 5 words of the string an entry
        unsafe readonly struct tint_t_table
        {
            readonly byte* _bits;

            public tint_t_table(byte* bits) { _bits = bits; }

            public tint_t this[int i] => new tint_t { m = CoreMathTables.Bits64(_bits, 5 * i + 0), h = CoreMathTables.Bits64(_bits, 5 * i + 1), l = CoreMathTables.Bits64(_bits, 5 * i + 2), ex = (long)CoreMathTables.Bits64(_bits, 5 * i + 3), sgn = CoreMathTables.Bits64(_bits, 5 * i + 4) };

            public tint_t this[uint i] => this[(int)i];

            public tint_t this[long i] => this[(int)i];

            public tint_t this[ulong i] => this[(int)i];
        }

        // ZERO is a tint_t representation of 0
        static tint_t ZERO => new tint_t {h = 0, m = 0, l = 0, ex = -1076, sgn = 0};

        // ONE is a tint_t representation of 1
        static tint_t ONE => new tint_t {
          h = 0x8000000000000000, m = 0, l = 0, ex = 1, sgn = 0};

        // PI is a tint_t representation of pi, with error < 2^-196.96
        static tint_t PI => new tint_t {
          h = 0xc90fdaa22168c234, m = 0xc4c6628b80dc1cd1, l = 0x29024e088a67cc74,
          ex = 2, sgn = 0};

        // PI2 is a tint_t representation of pi/2, with error < 2^-197.96
        static tint_t PI2 => new tint_t {
          h = 0xc90fdaa22168c234, m = 0xc4c6628b80dc1cd1, l = 0x29024e088a67cc74,
          ex = 1, sgn = 0};

        // Print a tint_t value for debugging purposes
        // (the C's print_tint, a debugging printer, is not here)
        // Copy a tint_t value
        static void cp_tint(ref tint_t r, in tint_t a) {
          r._h = a._h;
          r._l = a._l;
          r._ex = a._ex;
          r._sgn = a._sgn;
        }

        static int
        is_normalized (in tint_t a)
        {
          if (a.h == 0 && a.m == 0 && a.l == 0)
            return 1;
          return (int)(a.h >> 63);
        }

        // Multiply two tint_t numbers, with error < 10 ulps or 2^-187.67 * |r|
        // Overlap between r and a or b is allowed
        static void
        mul_tint (ref tint_t r, in tint_t a, in tint_t b)
        {
          r.ex = a.ex + b.ex;
          r.sgn = a.sgn ^ b.sgn;

          UInt128 ah = a.h, am = a.m, al = a.l;
          UInt128 bh = b.h, bm = b.m, bl = b.l;
          UInt128 rh = ah * bh, rm1 = ah * bm, rm2 = am * bh;
          UInt128 rl1 = ah * bl, rl2 = am * bm, rl3 = al * bh;
          ulong h, l, cm;
          r.h = (ulong)(rh >> 64);
          r.m = (ulong)rh; // cast to low 64 bits
          // accumulate rm1
          r.l = (ulong)rm1; // cast to low 64 bits
          h = (ulong)(rm1 >> 64);
          r.m += h;
          r.h += r.m < h ? 1UL : 0UL; // no overflow possible
          // accumulate rm2
          l = (ulong)rm2; // cast to low 64 bits
          h = (ulong)(rm2 >> 64);
          r.l += l;
          cm = r.l < l ? 1UL : 0UL; // carry at r.m
          r.m += h;
          r.h += r.m < h ? 1UL : 0UL; // no overflow possible
          // accumulate rl1+rl2+rl3
          rl1 = (rl1 >> 64) + (rl2 >> 64) + (rl3 >> 64);
          l = (ulong)rl1; // cast to low 64 bits
          cm += (ulong)(rl1 >> 64);
          r.l += l;
          cm += r.l < l ? 1UL : 0UL; // carry at r.m
          // accumulate cm
          r.m += cm;
          r.h += r.m < cm ? 1UL : 0UL;

          /* Note: if one of the operands was zero, then r.h = r.m = r.l = 0,
             and the normalization keeps r=0.0 */
          if ((r.h >> 63) == 0) // normalize
          {
            r.h = (r.h << 1) | (r.m >> 63);
            r.m = (r.m << 1) | (r.l >> 63);
            r.l = r.l << 1;
            r.ex --;
          }

          /* We ignored the following terms, denoting B=2^64, related to r.l:
             am*bl + al*bm <= 2*(B-1)^2/B^2 = 2 - 4/B + 2/B^2
             al*bl <= (B-1)^2/B^3 = 1/B - 2/B^2 + 1/B^3
             And we truncated rl1+rl2+rl3:
             low(rl1) + low(rl2) + low(rl3) <= 3*(B-1)/B = 3-3/B
             This sums up to: 5 - 6/B + 1/B^3 < 5
             thus the rounding error is bounded by 5 ulps,
             and after normalization by 10 ulps. */
        }

        // Return non-zero if a = 0
        static int
        tint_zero_p (in tint_t a)
        {
          return a.h == 0 ? 1 : 0;
        }

        static int cmp(long a, long b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }
        static int cmpu64(ulong a, ulong b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }
        static int cmpu128(UInt128 a, UInt128 b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        // Compare the absolute values of a and b
        // Return -1 if |a| < |b|
        // Return  0 if |a| = |b|
        // Return +1 if |a| > |b|
        static int
        cmp_tint_abs (in tint_t a, in tint_t b) {
          if (tint_zero_p (a) != 0)
            return tint_zero_p (b) != 0 ? 0 : -1;
          if (tint_zero_p (b) != 0)
            return +1;
          int c = cmp (a.ex, b.ex);
          if (c != 0)
            return c;
          // now a.ex = b.ex
          c = cmpu128 (a._h, b._h);
          if (c != 0)
            return c;
          return cmpu64 (a._l, b._l);
        }

        // shift right by k bits (only deal with the significand)
        static void
        rshift (ref tint_t a, in tint_t b, int k)
        {
          if (k == 0)
          {
            a._h = b._h;
            a._l = b._l;
          }
          else if (k < 64)
          {
            a._h = b._h >> k;
            a._l = (ulong)((b._h << (64 - k)) | (b._l >> k));
          }
          else if (k == 64)
          {
            a._h = b._h >> k;
            a._l = (ulong)b._h;
          }
          else if (k < 128)
          {
            a._h = b._h >> k;
            a._l = (ulong)(b._h >> (k - 64));
          }
          else if (k < 192)
          {
            a._h = 0;
            a._l = (ulong)(b._h >> (k - 64));
          }
          else
            a._h = a._l = 0;
          // printf ("exit rshift a="); print_tint (a);
        }

        // shift left by k bits (only deal with the significand)
        static void
        lshift (ref tint_t a, in tint_t b, int k)
        {
          if (k == 0)
          {
            a._h = b._h;
            a._l = b._l;
          }
          else if (k < 64)
          {
            a._h = (b._h << k) | (b._l >> (64 - k));
            a._l = b._l << k;
          }
          else if (k == 64)
          {
            a._h = (b._h << k) | (UInt128) b._l;
            a._l = 0;
          }
          else if (k < 128)
          {
            a._h = b._h << k | ((UInt128) b._l << (k - 64));
            a._l = 0;
          }
          else if (k < 192)
          {
            a._h = (UInt128) b._l << (k - 64);
            a._l = 0;
          }
          else
            a._h = a._l = 0;
        }

        // Add two tint_t values, with error bounded by 2 ulps
        static void
        add_tint (ref tint_t r, tint_t a, tint_t b)
        {
          switch (cmp_tint_abs (a, b))
          {
          case 0: // |a| = |b|, return 0 or 2*a (exact)
            if ((a.sgn ^ b.sgn) != 0) {
              cp_tint (ref r, ZERO);
              return;
            }
            cp_tint (ref r, a);
            r.ex++;
            return;

          case -1: // |a| < |b|
            {
              // swap operands
              tint_t tmp = a; a = b; b = tmp;
              break; // fall through the case |a| > |b|
            }
          }

          // From now on, |a| > |b| thus a.ex >= b.ex
          tint_t t = default; // the C's tint_t t[1];
          ulong sh = (ulong)(a.ex - b.ex);
          rshift (ref t, b, (int)sh);

          if ((a.sgn ^ b.sgn) != 0) { // opposite signs, it's a subtraction
            t._l = a._l - t._l;
            t._h = a._h - t._h - (t._l > a._l ? 1UL : 0UL);
            ulong th = (ulong)(t._h >> 64);
            ulong ex =
              (ulong)(th != 0 ? __builtin_clzll (th)
              : (t._h != 0 ? 64 + __builtin_clzll ((ulong)t._h) : 128 + __builtin_clzll (t._l)));
            if (ex <= 1 || sh == 0) {
              /* The maximal error of 1 ulp for the neglected low part of b is shifted
                 by ex bits, thus contributes to < 2 ulps. And for sh=0, there is no
                 neglected low part of b, thus the subtraction is exact. */
              lshift (ref r, t, (int)ex);
              r.ex = a.ex - (long)ex;
            }
            else { // ex >= 2 and sh >= 1
              /* Since we had a cancellation of ex bits with the neglected low part
                 of b, we'll have a cancellation of at least ex bits if we don't
                 neglect the low part of b, thus we can shift left a and b/2^sh by
                 ex bits, and subtract. This case (ex >= 2) can only occur when sh=1,
                 since for sh>=2 we have (up to the exponent) a >= 1 and b < 0.5,
                 thus a-b >= 0.5, and the exponent decrease ex is at most 1.0 */
              lshift (ref t, b, (int)(ex - sh));
              lshift (ref r, a, (int)ex);
              t._l = r._l - t._l;
              t._h = r._h - t._h - (t._l > r._l ? 1UL : 0UL);
              th = (ulong)(t._h >> 64);
              ulong ex1 =
                (ulong)(th != 0 ? __builtin_clzll (th)
                : (t._h != 0 ? 64 + __builtin_clzll ((ulong)t._h) : 128 + __builtin_clzll (t._l)));
              lshift (ref r, t, (int)ex1);
              r.ex = a.ex - (long)(ex + ex1);
              /* Since we shifted b left in this case, there is no neglected bit of b,
                 and the subtraction is exact. */
            }      
          }
          else { // same signs, it's an addition
            // save values of ah, al in case r=a
            UInt128 ah = a._h;
            ulong al = a._l;
            r._l = al + t._l;
            ulong cl = r._l < al ? 1UL : 0UL;
            r._h = ah + t._h;
            ulong ch = r._h < ah ? 1UL : 0UL;
            r._h += cl;
            ch += r._h < cl ? 1UL : 0UL;
            // up to here, the maximal error is < ulp(r) [shifted part of b]
            if (ch != 0) { // can be at most 1
              r.ex = a.ex + 1;
              r._l = (ulong)((r._h << 63) | (r._l >> 1));
              r._h = ((UInt128) ch << 127) | (r._h >> 1);
              /* the maximal error from the shifted part of b is now < 1/2 ulp(r),
                 and in addition the low bit of r._l that disappeared might give
                 1/2 ulp(r), thus the total error is still < ulp(r) */
            }
            else
              r.ex = a.ex;
            // in the addition case, the error is bounded by ulp(r)
          }
          r.sgn = a.sgn;
        }

        // a <- x, assuming x is not NaN, Inf or 0
        // This operation is exact
        static void tint_fromd (ref tint_t a, double x)
        {
          b64u64_u u = new() { f = x};
          a.sgn = u.u >> 63;
          ulong ax = u.u & 0x7fffffffffffffffUL;
          long e = (long)(ax >> 52);
          if ((e) != 0) { // normal
            // 1 has e=0x3ff
            a.ex = e - 0x3fe;
            a.h = (1UL << 63) | (ax << 11);
          }
          else { // subnormal
            // 2^-1074 has ax=1
            e = __builtin_clzll (ax);
            a.ex = -0x3f2 - e;
            a.h = ax << (int)e;
          }
          a.m = a.l = 0;
        }

        // copied from ../exp/exp.c
        static double as_ldexp(double x, long i){
        // PP? #if defined(__clang__)
        // PP? #else (the #if above was taken)
            b64u64_u ix = new() { f = x};
            ix.u += (ulong)i<<52;
            return ix.f;
        }

        // convert a to a double with correct rouding
        // If err=0, we are converting a double value.
        // Otherwise, err is a bound in ulps on the maximal error on a.l
        // y,x are the inputs of atan2 (in case we can't round correctly)
        static double
        tint_tod (in tint_t a, ulong err, double y, double x)
        {
          if (a.ex >= 1025) // overflow: |a| >= 2^1024
            return a.sgn != 0 ? -8.98846567431158e+307 - 8.98846567431158e+307 : 8.98846567431158e+307 + 8.98846567431158e+307;
          if (a.ex <= -1074) // underflow: |a| < 2^-1074
          {
            if (a.ex < -1074) // |a| < 2^-1075
              return (a.sgn != 0 ? -5e-324 : 5e-324) * 0.5;
            // 2^-1075 <= |a| < 2^-1074
            int mid = a.h == (1UL << 63) && a.m == 0 && a.l == 0 ? 1 : 0;
            // if mid, |a| = 2^-1075
            return (a.sgn != 0 ? -5e-324 : 5e-324) * (mid != 0 ? 0.5 : 0.75);
          }

          ulong hh = a.h, mm = a.m, ll = a.l;
          int ex = (int)a.ex;
          ulong low = hh & 0x7ff; // low 11 bits from a.h
          /* We can't determine the correct rounding when:
             (a) a.m = 0 and the low 10 bits of a.h are zero and a.l < err
             (b) a.m = 111.0..111 and the low 10 bits of a.h are 1 and
                 a.l > 2^64 - err */
          if ((mm == 0 || ~mm == 0))
            if ((mm == 0 && (low == 0 || low == 0x400) && ll < err) ||
                (~mm == 0 && (low == 0x3ff || low == 0x7ff) && ~ll < err))
            {
              // (the C prints y and x and exits here, on an input its error analysis says does not exist; the port rounds on)
            }
          if (ex <= -1022) // subnormal case
          {
            int sh = -1021 - ex; // 1 <= sh <= 52
            ll = (mm << (64 - sh)) | (ll >> sh) | (ll > 0 ? 1UL : 0UL);
            mm = (hh << (64 - sh)) | (mm >> sh);
            hh = hh >> sh;
            low = hh & 0x7ff;
            ex += sh;
          }
          double h = hh >> 11, l; // significant bits from a.h
          /* If err=0, we are converting a double value, thus low=0, and the
             conversion is exact. */
          if (err == 0)
            l = 0;
          else if (low < 0x400)
            l = 0.25; // round to zero
          else if (low > 0x400)
            l = 0.75; // round away
          else // low = 0x400
          {
            if (mm == 0 && ll == 0)
              l = 0.5; // middle case
            else
              l = 0.75; // round away
          }
          DoubleTable S = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double S[2]: 2 values */
          double s = S[a.sgn];
          h = __builtin_fma (l, s, s * h);
          h *= 2.220446049250313e-16;
          // now -1021 <= ex <= 1024, thus 2^(ex-1) does not underflow/overflow
          return h * as_ldexp (1.0, ex - 1);
        }

        /* Put in r an approximation of 1/A, assuming A is not zero.
           Assuming 1 <= r <= 2, the absolute error is bounded by 2^-103.9.0
           In terms of ulp, it is bounded by 2^87.1 * ulp(r). */
        static void inv_tint (ref tint_t r, in tint_t A)
        {
          tint_t q = default; // the C's tint_t q[1];
          double a = tint_tod (A, 0, 0, 0); // exact
          // To simplify the error analysis, we assume 0.5 <= a < 1
          int subnormal = __builtin_fabs (a) < 2.2250738585072014e-308 ? 1 : 0;
          if (subnormal != 0)
            a *= 9007199254740992.0;
          tint_fromd (ref r, 1.0 / a); // accurate to about 53 bits
          if (subnormal != 0)
            r.ex += 53;
          /* We have 1 <= r <= 2, with |r - 1/a| < ulp(r) = 2^-52.0 */
          /* We use Newton's iteration: r1 = r0 + r0*(1-a*r0).
             Let e0 = 1-a*r0 and e1 = 1-a*r1 then we have e1 = e0^2.0
             Since a < 1 and |r - 1/a| < 2^-52 we have e0 < 2^-52 thus e1 < 2^-104.0
          */
          mul_tint (ref q, A, r);      // approximates a*r
          /* The rounding error in mul_tint is bounded by 10 ulps (on 192 bits),
             and a*r < 2, thus we have |q - ar| < 10*2^-191 < 2^-187.0
             This error is multiplied by r below, thus contributes to < 2^-186.0 */
          q.sgn = 1 - q.sgn;     // -a*r
          add_tint (ref q, ONE, q);   // approximates 1-a*r
          /* The rounding error in add_tint is bounded by 2 ulps (on 192 bits),
             and we have |round(1-a*r)| < 2^-51 thus this is bounded by 2*2^-243
             = 2^-242.0 This error is multiplied by r below, thus contributes to
             < 2^-241.0 */
          mul_tint (ref q, r, q);      // approximates r*(1-a*r)
          /* Since |q_in| < 2^-51 and r <= 2, we have |q| < 2^-50, and the rounding
             error on mul_tint is bounded by 10 ulps (on 192 bits), it is bounded
             by 10*2^-242 < 2^-238.0 */
          add_tint (ref r, r, q);
          /* The rounding error in add_tint is bounded by 2 ulps (on 192 bits),
             and we have |r| <= 2, thus it is bounded by 2*2^-191 = 2^-190.0 */

          /* The total error on r is bounded by:
           * 2^-104 for the mathematical error
           * 2^-186 + 2^-241 + 2^-238 + 2^-190 < 2^-185 for the rounding errors,
           thus by 2^-103.9.0
           Since 1 <= r <= 2, this is bounded by 2^87.1 * ulp(r). */
        }

        /* Put in r an approximation of b/a, assuming a is not zero,
           with relative error bounded by 2^-185.53.0 */
        static void div_tint (ref tint_t r, ref tint_t b, ref tint_t a)
        {
          tint_t Y = default, Z = default; // the C's tint_t Y[1], Z[1];
          // to simplify the error analysis, we assume 0.5 <= a, b < 1
          inv_tint (ref Y, a); // |Y - 1/a| < 2^-103.9, with Y <= 2
          mul_tint (ref r, Y, b); // r approximates b/a
          /* The rounding error of mul_tint is at most 10 ulps, thus since r <= 2
             this corresponds to < 2^187: |r - Y*b| < 2^187.0 Now |Y - 1/a|,
             thus |r - b/a| <= |r - Y*b| + b*|Y-1/a| < 2^187 + 2^-103.9 < 2^-103.89.0 */
          /* We use Karp-Markstein's trick: r1 = r0 + y*(b-a*r0).
             Let e0 = b-a*r0 and e1 = b-a*r1, we have e1 = e0*(1-a*y).
             Since |Y - 1/a| < 2^-103.9 and a < 1 we have |1-a*y| < 2^-103.9.0
             Since |r - b/a| < 2^-103.89 and a < 1 we have |e0| < 2^-103.89.0
             This gives |e1| < 2^-103.89 * 2^-103.9 < 2^-207.0 */
          mul_tint (ref Z, a, r);  // approximates a*r
          /* We have |z| <= 2 and the rounding error is bounded by 10 ulps,
             thus < 2^-187.67.0 This error is multiplied by Y <= 2 below,
             thus contributes to < 2^-186.67.0 */
          Z.sgn = 1 - Z.sgn; // -a*r
          add_tint (ref Z, b, Z);  // approximates b-a*r
          /* Since |b-a*r| < 2^-103.89, and |Zin-ar| < 2^-186.67, we have
             |b-Zin| < 2^-103.89 + 2^-186.67 < 2^-103.88, thus since the
             rounding error is at most 2 ulps, it is < 2*2^-295 = 2^-294.0
             This error is multiplied by Y <= 2 below, thus contributes to < 2^-293.0 */
          mul_tint (ref Z, Y, Z);  // approximates y*(b-a*r)
          /* Since Y <= 2 and |Zin| < 2^-103.88, we have |Z| < 2^-102.88.0
             The rounding error of mul_tint is thus bounded by 10*ulp(2^-102.88)
             = 10 * 2^-294 < 2^-290.67.0 */
          add_tint (ref r, r, Z);
          /* Since r <= 2, and the rounding error is bounded by 2 ulps,
             it is bounded by 2 * ulp(1.5) = 2 * 2^-191 = 2^-190.0 */

          /* The total error is bounded by:
           * 2^-207 for the mathematical error e1
           * 2^-186.67 + 2^-293 + 2^-290.67 + 2^-190
           This gives a bound of 2^-186.53 for 1/2 <= r <= 2,
           thus a relative error < 2^185.53.0 */
        }

        // same as div_tint, taking doubles, same relative error bound of 2^185.53
        static void div_tint_d (ref tint_t r, double b, double a)
        {
          tint_t A = default, B = default; // the C's tint_t A[1], B[1];

          tint_fromd (ref A, a);
          tint_fromd (ref B, b);
          div_tint (ref r, ref B, ref A);
        }

        // PP? #define MASK 0x7fffffffffffffffUL // 2^63-1 (mask the sign bit)

        // 3.141592653589793+1.2246467991473532e-16 approximates pi with error bounded by 2^-108.041

        // 1.5707963267948966+6.123233995736766e-17 approximates pi/2 with error bounded by 2^-109.041

        // 0.7853981633974483+3.061616997868383e-17 approximates pi/4 with error bounded by 2^-110.041

        /* The following polynomials z*P(z) and Q(z) are a rational approximation
           of atan(z) on [0,1] generated by the test_atan program from
           rminimax (revision 94902ef):
           The relative approximation error output by rminimax is:
           fpminimax error = 3.99613e-59 (this is the relative error for P(x)/Q(x)
           with respect to atan(x)/x, which equals the relative error for x*P(x)/Q(x)
           with respect to atan(x)).
           The content of the output file atan_fpminimax.sollya is the following
           (Numerator is P(x), and Denominator is Q(x)):
        Numerator = [|
        0.0004975832733463178,
        0.0027436885758612313,
        0.010773800959150523,
        0.0309198693991325,
        0.07340259316610784,
        0.14713534460929603,
        0.25742535921495985,
        0.3979222572058858,
        0.5506739480237799,
        0.6869539522334706,
        0.7772366452004539,
        0.8004092613621938,
        0.7522006215853845,
        0.6458537948621125,
        0.5067924540180568,
        0.36313683057844576,
        0.23718043652245627,
        0.140797448627283,
        0.07565239145717498,
        0.036586379512635964,
        0.015806538694148095,
        0.006040426033992272,
        0.0020148886369380763,
        0.0005761279589245004,
        0.0001376420421023885,
        2.6447367749446397e-05,
        3.84259060702795e-06,
        3.7642068060356435e-07,
        1.871103755583658e-08,
        -1.0572096702423467e-18|];
        Denominator = [|
        0.0004975832733463178,
        0.0027436885758612313,
        0.010939662050265963,
        0.03183443225775291,
        0.0769496305281939,
        0.15719808431337476,
        0.2809583869724017,
        0.44434668770296415,
        0.6304443394095602,
        0.8078728196890654,
        0.9410156021411105,
        1.0,
        0.9723268136563255,
        0.8663071950171015,
        0.7077312306912226,
        0.5299692892355896,
        0.3633294236756245,
        0.22754983072803917,
        0.12977608718710296,
        0.06710365730378105,
        0.031274840614855526,
        0.01303792794784714,
        0.004812886199067041,
        0.0015522335715270979,
        0.0004294687787671029,
        9.934550918622807e-05,
        1.849192746439064e-05,
        2.603654379225541e-06,
        2.4722014662793174e-07,
        1.1911816437408507e-08|];
        */
        static tint_t_table P => new tint_t_table(Intrinsics.ConstantData("\uAA45\uD467\u6279\u71CE\u2ECA\u5311\u3F8B\u8270\u6FC0\u466B\u9B28\u019C\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1890\u9E75\u0B83\uEE59\u3E03\u27D5\u74B4\uB3CF\u381A\uBCB2\u0B12\uF257\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD8FA\uD784\u7821\u11E3\uC39A\u7B88\u98B1\uB084\uD78C\u84B9\uB14B\u2795\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4DC3\uB0A0\u25BE\uB254\u0D83\uB52B\uAA7B\uFD4B\u68FF\uB34B\u8D9F\u9200\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA859\uE425\u15AC\uE0B8\uB386\uB85F\u1948\u9654\uF7A0\u9BB4\u17C6\uBECA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCE55\uB6E4\uB783\uF23D\uC590\uBAFF\uA5D4\u96AA\u9F7E\uD3B6\uE054\u2C54\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD833\u3EB9\u9D6E\uAD8F\u2B11\uFA86\u41B5\u83CD\u03CA\u01FA\u70D8\u4EF4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA6E3\uEDEF\uCFB3\uBC66\uC106\u197C\u7752\uCBBC\u8910\u4FEB\u2F9E\u568B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD8C8\uAC13\uA5B9\uCD92\u7042\u8576\uF7C5\u8CF8\uE04D\u23DB\uD4A0\u043B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u59D4\u4E38\u6347\u11DF\u39BF\uB361\u36D6\uAFDC\u2B6C\u089A\u0B2C\u42B3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0377\u55C1\u04CF\u2F9F\u2519\u6382\uFB14\uC6F8\u3606\u6D48\u675C\u1C44\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA4EE\uCBC8\u47ED\u91CE\uE315\uF754\u9F10\uCCE7\u6B42\uAC65\uF721\uB2A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5DE7\u1D59\u4D9A\u1DFB\u132E\uBD77\u384D\uC090\u4F70\u9A39\uCA89\uE506\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD203\u5141\uAFA2\uD84D\uE867\uEE25\uAC9E\uA556\u3EC3\u156B\uC2A5\uF1C7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0939\uDBB6\u3F27\u1DF3\uBC38\uDDFC\u2677\u81BD\u6C29\u286A\u2C73\uCB4C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC227\uEF13\u95DC\uC81D\uE8D9\u9D72\u1216\uB9ED\uC332\u6B93\u9579\u974B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4C65\u9C27\uD3A6\uC29D\u66FA\u75B6\u6DA8\uF2DF\uF0C5\u76C8\u2609\u83B9\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0A9F\uD6AF\uCDDF\u6F3E\u0ED8\uDB91\u34D4\u902D\uE9B2\u70A8\u0D7E\u8E95\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3751\u6675\u3176\uACD0\u1207\u61CE\uA419\u9AEF\u6534\u3FCC\u42A5\u3EAF\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA720\uFAB8\u7A63\u8536\uE263\uC5E6\u9977\u95DB\u98D8\u1159\u63BD\uFC2B\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9D9B\u2890\u815F\u70C7\u5F4D\u236D\uB6D8\u817C\u2158\u55D1\uE971\u0C54\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9B67\u1DEE\u56BE\u789E\u2098\u8C35\uC422\uC5EE\uCCC1\u1292\uBDA8\uBA25\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF312\u5BF7\u4409\uB55A\uDC64\uFCB5\u38CC\u840C\uCD08\u2D4E\uB879\u6668\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0F1D\uF313\uAC21\uC20A\uB19E\uB286\u4AF7\u9707\u528A\uDD48\u9FDB\u369E\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4AF4\u525F\u3C5D\uC68D\uB7A5\u32D4\u011C\u9054\uE188\u15DE\uC986\uEEB3\uFFF4\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAA8D\uF0E9\u61A8\u7537\uBB15\uAAB2\u4A2E\uDDDB\u75BB\uD3E0\u620C\u3F20\uFFF1\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDF49\u651F\uAFE0\u18E6\uABE5\u3E59\u9A1B\u80EF\u2D9D\u6A70\u329E\uD1C0\uFFEF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u027C\u9401\uCA37\uBAD8\u854C\uCD30\uDD49\uCA16\u6F16\u8548\uF479\u1FC7\uFFEB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7F04\u516D\u14A9\uE6DC\uA801\u742B\u01B8\uA0BA\u5D2F\u7890\u03D8\u1F53\uFFE7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0AC3\uA7F1\u470F\u0CF3\u515C\u6CE6\u4089\u9C04\u1A9D\u2C11\u8068\uA9DC\uFFC5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000")); /* tint_t P[30]: 30 entries */

        static tint_t_table Q => new tint_t_table(Intrinsics.ConstantData("\uAA45\uD467\u6279\u71CE\u2ECA\u5311\u3F8B\u8270\u6FC0\u466B\u9B28\u019C\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1890\u9E75\u0B83\uEE59\u3E03\u27D5\u74B4\uB3CF\u38CF\uBCB2\u0B12\uF257\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u01DB\u6147\u6F84\uF442\uC9E8\u0D43\u44AF\uB33C\u8442\u5B85\u49DC\u979E\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9764\uC0F2\u431C\uEE21\u4D61\uF0BF\uD256\u8264\u9952\u93AC\uC1B5\uCE0C\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5229\u9DDE\u87C4\uEF40\uB2EE\u7687\uC494\u9D97\u6DF8\u2BFB\uC6E0\u742B\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDB23\uC413\uF19A\uF623\u949E\u7AAB\u88DC\uA0F8\u0ECD\u64F7\u44A1\u8547\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3DFB\uDAFC\u72FA\u1A9F\u828E\u2AB0\uC717\u8FD9\u7178\uEA29\uA180\uAF96\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u91EB\u5C80\u4781\u604A\uEE15\u8A51\u68B7\uE381\uEB30\u12E8\uA423\u9FAA\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6402\u5E08\u433C\uE623\uE133\uB65E\uCCDB\uA164\u245F\u335A\u8AFD\uCB22\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDA9E\u7C5D\uADFC\uD7C2\uAC2F\uE44F\uC0CB\uCED0\uA5B1\u1CF5\u4A31\uA22B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD943\u58F0\u1A0F\u3DCA\u0371\u38C9\u6604\uF0E6\u488C\u68C4\uB9DE\u8A92\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u967F\uC606\uE4BF\uB257\u9103\uAD84\u68F9\uF8EA\uC4AA\u6928\uA281\u818F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u22E4\u0A2B\u3EA4\u47A3\u6234\uE350\u4EEE\uDDC6\u470A\uACE2\uC129\uA6A2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u064A\u19FA\u1A9B\u2455\uC8E2\u2D37\uDFBA\uB52D\u3850\u54BC\uC68B\u3D78\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5B0B\u3878\u756C\u4E97\u83A1\u26B6\u113D\u87AC\u1BA8\u0693\u0A45\uF75F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1EEB\u238F\u8F9F\uE49D\uF3D5\uB900\u5070\uBA06\uDCD9\u67F1\uD48D\u6805\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB828\u83A5\uFE6C\u945C\u2441\uBFC2\uD2A4\uE902\uCCA0\u7F8C\uBB45\u519E\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDD39\u3C51\uF34C\u0FAA\u769B\u15F7\u05C9\u84E4\u2C93\u9938\uA0AE\uA97F\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBBF5\uDB3D\uC0B6\uE0AF\uEBB3\u7E6C\uA46C\u896D\uFFF4\uE78E\uCFF6\u061C\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8D47\u02E0\uA979\uF8E0\uFC92\u0DFE\u0C1A\u801A\uF0BC\u7D8E\u8E0B\u8189\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFBAF\u1849\u0002\uA8CB\u07DB\u30DF\u0889\uD59D\uDF89\uA0BD\uC91A\uF80C\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0959\uE048\u2074\uCF7C\u7231\u84B7\u6A69\u9DB5\u604E\u6AA4\uECAA\u3316\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD004\u5977\uB426\u9787\u2E68\uD62D\u50D9\uCB74\u41D7\u00A8\u5CEE\uBA61\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u716C\u8CED\u139A\u97C9\uB23E\u2B64\u52E0\uE12A\u16D2\u2B5F\u76AD\u70A1\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9A5E\uEB87\uBB17\u5E04\uD30D\u900E\uB6D0\uD057\uA070\u60BE\u135B\u23ED\uFFF3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3EEE\uA407\u87F0\u19A6\u7AE5\u2FEF\u1CA2\u9B1F\u578B\u8C14\uCCBC\u05A9\uFFF1\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF775\uB116\u5D6F\u30EA\uAC3B\u053A\u710F\uAEBA\uF8F1\u5698\uCFEF\u8A9B\uFFEE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u76B1\u073F\u5006\u13E5\u007D\u76CD\uADA0\u84B9\u8F3E\u6822\u2599\u4CF4\uFFEB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7C1F\u1C12\u1E69\u233C\u937D\u6786\uB904\uCCA4\u459A\uA3DE\uE0B7\uF493\uFFE6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* tint_t Q[30]: 30 entries */

        // use a type [29,29] rational approximation of atan(z) for 0 <= z <= 1
        static double 
        atan2_accurate (double y, double x)
        {
          // (the C holds the floating-point environment here, and keeps the overflow and underflow flags of the inputs, which .NET does not have)
          double res;
          /* First check when t=y/x is small and exact and x > 0, since for
             |t| <= 1.3538603431225864e-08, atan(t) rounds to t (to nearest). */
          double t = y / x;

          /* If t = y/x did underflow for x > 0, then atan(y/x) will underflow
             too, since the Taylor expansion of atan(z) is z - z^3/3 + o(z^3).
             If |t| < 2^-1022 and is exact, then atan(y/x) underflows, and also
             when |t| = 2^-1022, is exact, and rounding is toward zero. */
          // (the C works out here whether to keep the underflow flag)

          /* If t is exact and underflows, then atan(y/x) rounds to t for x > 0,
             to pi for y > 0 and x < 0, and to -pi for x, y < 0.0 */
          if (t == 0) {
            if (x > 0) {
              return t;
            }
            res = (y > 0) ? 3.141592653589793 + 1.2246467991473532e-16 : -3.141592653589793 - 1.2246467991473532e-16;
            goto end;
          }
          double corr = __builtin_fma (t, x, -y);
          if (corr == 0 && x > 0) // t is exact
            if (__builtin_fabs (t) <= 1.3538603431225864e-08)
            {
              // Warning: if y is in the subnormal range, t might differ from y/x
              /* If |y| >= 2^-969, then since t*x has at most 106 significant bits,
                 and t*x ~ y, the lower bit of t*x is >= 2^-1074, thus there is no
                 underflow in t*x-y. */
              if (__builtin_fabs (y) >= 3.610388751729659e-276) {
                return __builtin_fma (t, -5.551115123125783e-17, t);
              }
              /* Now |y| < 2^-969, since x >= 2^-1074, then t <= 2^105, thus we can
                 scale y and t by 2^105, which will ensure t*x-y does not underflow. */
              corr = __builtin_fma (t * 4.056481920730334e+31, x, -y * 4.056481920730334e+31);
              if (corr == 0) {
                res = __builtin_fma (t, -5.551115123125783e-17, t);
                return res;
              }
            }

          int inv = __builtin_fabs (y) > __builtin_fabs (x) ? 1 : 0;
          tint_t z = default, p = default, q = default; // the C's tint_t z[1], p[1], q[1];
          if (inv != 0)
            div_tint_d (ref z, x, y);
          else
            div_tint_d (ref z, y, x);

          /* When |y/x| < 2^-27, x > 0, atan(y/x) rounds to the same value as y/x
             pertubed by a small amount towards zero (here we subtract 2 to z.l).
             But since the Taylor expansion of atan(t) is t - t^3/3 + O(t^5),
             we have a relative error bounded by t^2/2 for t small enough.
             We thus need |y/x| < 2^-96 so that this error is less than 1 ulp. */
          if (inv == 0 && x > 0 && z.ex <= -96)
            {
              z.l -= 2;
              z.m -= (z.l < 2 ? 1UL : 0UL);
              z.h -= (z.m < 1 ? 1UL : 0UL);
              res = tint_tod (z, 1, y, x);
              goto end;
            }

          // below when we write y/x it should be read x/y when |x/y| < 1
          // |z - y/x| < 2^-185.53 * |z| (relative error from div_tint_d)
          // the rational approximation is only for z > 0, it is not antisymmetric
          int sz = (int)z.sgn;
          z.sgn = 0;
          cp_tint (ref p, P[29]);
          cp_tint (ref q, Q[29]);
          for (int i = 28; i >= 0; i--)
          {
            mul_tint (ref p, p, z);
            mul_tint (ref q, q, z);
            add_tint (ref p, p, P[i]);
            add_tint (ref q, q, Q[i]);
          }
          // multiply p by z
          mul_tint (ref p, p, z);
          /* The routine errPsplit(e,13) in atan2.sage gives a relative error bound
             of 2^-184.14 for |p - z*P(z)|, for -11 <= e <= 0, which corresponds
             to 2^-12 <= z <= 1.0 */
          /* The routine errQsplit(e,12) in atan2.sage gives a relative error bound
             of 2^-184.19 for |q - Q(z)|, for -11 <= e <= 0, which corresponds
             to 2^-12 <= z <= 1.0 */
          // divide p by q
          div_tint (ref z, ref p, ref q);
          /* The relative error of div_tint() is <= 2^-185.53, thus we have:
             z*P(z)/Q(z) = atan(z) * (1 + eps0) with |eps0| < 3.99613e-59
             z = y/x * (1 + eps1) with |eps1| < 2^-185.53
             p = z*P(z) * (1 + eps2) with |eps2| < 2^-184.14
             q = Q(z) * (1 + eps3)   with |eps3| < 2^-184.19
             newz = p/q * (1 + eps4) with |eps4| < 2^-185.53
             The equality z = y/x * (1 + eps1) gives
             atan(z) = atan(y/x) + eps1*y/x * 1/(1+theta^2) for theta in (z,y/x).
             Thus |atan(z) - atan(y/x)| <= |eps1*y/x| which yields
             |atan(z) - atan(y/x)|/|atan(y/x)| <= |eps1*y/x|/|atan(y/x)|
             Since t/atan(t) is bounded by 1/atan(1) for 0 <= x <= 1, this yields:
             atan(z) = atan(y/x) * (1 + eps5) with |eps5| <= eps1/atan(1) < 2^-185.18.0
             In summary we have:
             newz = atan(y/x)*(1+eps0)*(1+eps2)*(1+eps4)*(1+eps5)/(1+eps3)
             thus:
             newz = atan(y/x)*(1+eps6) with |eps6| < 2^-182.63.0
             This corresponds to a maximal error of 2^-182.63*2^192 <= 662 ulps.
          */
          ulong err = 662; // error bound in case inv=0 and x > 0
          z.sgn = (ulong)sz; // restore sign
          /* Now z approximates atan(y/x) for inv=0, and atan(x/y) for inv=1,
             with -pi/4 < z < pi/4.0
          */
          if (inv != 0)
          {
            // if x/y > 0 thus atan(x/y) > 0 we apply pi/2 - atan(x/y)
            // if x/y < 0 thus atan(x/y) < 0 we apply -pi/2 - atan(x/y)
            if (z.sgn == 0) { // 0 < atan(x/y) < pi/4
              z.sgn = 1;
              add_tint (ref z, PI2, z);
              /* Now pi/4 < z < pi/2.0 The absolute error on z was bounded by
                 2^-182.63*pi/4, the error on PI2 is bounded by 2^-197.96, and
                 the add_tint() error is bounded by 2 ulp(pi/2) = 2^-190,
                 which yields a total error < 2^-182.63*pi/4 + 2^-197.96 + 2^-190
                 < 2^-182.967.0 Relatively to ulp(pi/4) this is less than 524.0 */
            }
            else // -pi/4 < atan(x/y) < 0
            {
              add_tint (ref z, PI2, z);
              z.sgn = 1;
              /* Now -pi/2 < z < -pi/4.0 The same error analysis as above applies,
                 thus we get the same bound of 524 ulps. */
            }
            err = 524;
          }
          // now -pi/2 < z < pi/2
          // if x is negative we go to the opposite quadrant
          if (x < 0) {
            if (z.sgn == 0) { // 1st quadrant . 3rd quadrant (subtract pi)
              z.sgn = 1;
              add_tint (ref z, PI, z);
              z.sgn = 1;
              /* We had 0 < z < pi/2 thus now -pi < z < -pi/2.0
                 The absolute error on z was bounded by max(2^-182.63*pi/4,2^-182.967)
                 = 2^-182.967, that on PI is bounded by 2^-196.96, and the add_tint()
                 error is bounded by 2 ulp(pi) = 2^-189, which yields a total error
                 < 2^-182.967 + 2^-196.96 + 2^-189 < 2^-182.945.0
                 Relatively to ulp(pi/2) this is less than 266 ulps. */
            }
            else // 4th quadrant . 2nd quadrant (add pi)
            {
              add_tint (ref z, PI, z);
              /* If inv=0 we had -pi/4 < z < 0 thus now 3pi/4 < z < pi.
                 If inv=1 we had -pi/2 < z < -pi/4 thus now pi/2 < z < 3pi/4.0
                 The same analysis as above applies, and we get the same bound
                 of 266 ulps. */
            }
            err = 266;
          }
          res = tint_tod (z, err, y, x);
         end:
          // (the C clears the overflow and underflow flags here that the inputs did not raise, and restores the environment)
          return res;
        }

        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double fastsum(double xh, double xl, double yh, double yl, out double e){
          double sl, sh = fasttwosum(xh, yh, out sl);
          e = (xl + yl) + sl;
          return sh;
        }

        static double  as_atan2_special(double y0, double x0){
          b64u64_u iy = new() { f = y0}, ix = new() { f = x0};
          ulong aiy = iy.u<<1, aix = ix.u<<1;

          if ((aiy >= 0x7ffUL<<53 || aix >= 0x7ffUL<<53)){ // NaN or Inf
            if (aiy > 0x7ffUL<<53 || aix > 0x7ffUL<<53)
              // return y0 + x0; // if y or x is sNaN, returns qNaN and raises invalid
              return y0 + x0;
            // Now neither y nor x is NaN, but at least one is +Inf or -Inf
            if (aiy == 0x7ffUL<<53 && aix == 0x7ffUL<<53){ // both y and x are +/-Inf
              DoubleRows finf = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3C80\u2D18\u5444\u21FB\u3FE9\u0000\u0000\u0000\u3C90\u21D2\u7F33\uD97C\u4002"), 2); /* double finf[][2]: 4 values */
              // atan2 (+/-Inf,-Inf) = +/-3pi/4
              // atan2 (+/-Inf,+Inf) = +/-pi/4
              return __builtin_copysign(finf[ix.u>>63][1], y0) + __builtin_copysign(finf[ix.u>>63][0], y0);
            }
            // now only one of y and x is +/-Inf
            if (aix == 0x7ffUL<<53) {
              if (x0 < 0)
                return __builtin_copysign (3.141592653589793,y0) + __builtin_copysign (1.2246467991473532e-16,y0);
              // atan2(+/-0,x) = +/-0 for x > 0
              // atan2(+/-y,+Inf) = +/-0 for finite y>0
              return __builtin_copysign (0, y0);
            }
            // now y = +/-Inf
            // atan2(+/-Inf,x) = +/-pi/2 for finite x
            return __builtin_copysign (1.5707963267948966,y0) + __builtin_copysign (6.123233995736766e-17, y0);
          }

          if ((aiy == 0 || aix == 0)){
            if (aiy == 0 && aix == 0){
              if (ix.u == 0) // atan2(+/-0, +0) = +/-0
                return y0;
              // atan2(+/-0, +0) = +/-pi
              return (iy.u == 0) ? 3.141592653589793 + 1.2246467991473532e-16 : -3.141592653589793 - 1.2246467991473532e-16;
            }
            // only one of y and x is zero
            if (aiy==0){
              // atan2(+/-0,x) = +/-0 for x>0
              if (x0 > 0) return y0/x0;
              // atan2(+/-0,x) = +/-pi for x<0
              return ((iy.u>>63) == 0) ? 3.141592653589793 + 1.2246467991473532e-16 : -3.141592653589793 - 1.2246467991473532e-16;
            }
            // now only x is zero
            // atan2(y,+/-0) = -pi/2 for y<0
            // atan2(y,+/-0) = +pi/2 for y>0
            return (y0 > 0) ? 1.5707963267948966 + 6.123233995736766e-17 : -1.5707963267948966 - 6.123233995736766e-17;
          }
          return 0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_atan2(double y0, double x0){
          DoubleTable asgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000")); /* double asgn[2]: 2 values */
          DoubleTable T2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3F90\u0000\u0000\u0000\u3FA0\u0000\u0000\u0000\u3FA8\u0000\u0000\u0000\u3FB0\u0000\u0000\u0000\u3FB4\u0000\u0000\u0000\u3FB8\u0000\u0000\u0000\u3FBC\u0000\u0000\u0000\u3FC0\u0000\u0000\u0000\u3FC2\u0000\u0000\u0000\u3FC4\u0000\u0000\u0000\u3FC6\u0000\u0000\u0000\u3FC8\u0000\u0000\u0000\u3FCA\u0000\u0000\u0000\u3FCC\u0000\u0000\u0000\u3FCE\u0000\u0000\u0000\u3FD0\u0000\u0000\u0000\u3FD1\u0000\u0000\u0000\u3FD2\u0000\u0000\u0000\u3FD3\u0000\u0000\u0000\u3FD4\u0000\u0000\u0000\u3FD5\u0000\u0000\u0000\u3FD6\u0000\u0000\u0000\u3FD7\u0000\u0000\u0000\u3FD8\u0000\u0000\u0000\u3FD9\u0000\u0000\u0000\u3FDA\u0000\u0000\u0000\u3FDB\u0000\u0000\u0000\u3FDC\u0000\u0000\u0000\u3FDD\u0000\u0000\u0000\u3FDE\u0000\u0000\u0000\u3FDF\u0000\u0000\u0000\u3FE0\u0000\u0000\u8000\u3FE0\u0000\u0000\u0000\u3FE1\u0000\u0000\u8000\u3FE1\u0000\u0000\u0000\u3FE2\u0000\u0000\u8000\u3FE2\u0000\u0000\u0000\u3FE3\u0000\u0000\u8000\u3FE3\u0000\u0000\u0000\u3FE4\u0000\u0000\u8000\u3FE4\u0000\u0000\u0000\u3FE5\u0000\u0000\u8000\u3FE5\u0000\u0000\u0000\u3FE6\u0000\u0000\u8000\u3FE6\u0000\u0000\u0000\u3FE7\u0000\u0000\u8000\u3FE7\u0000\u0000\u0000\u3FE8\u0000\u0000\u8000\u3FE8\u0000\u0000\u0000\u3FE9\u0000\u0000\u8000\u3FE9\u0000\u0000\u0000\u3FEA\u0000\u0000\u8000\u3FEA\u0000\u0000\u0000\u3FEB\u0000\u0000\u8000\u3FEB\u0000\u0000\u0000\u3FEC\u0000\u0000\u8000\u3FEC\u0000\u0000\u0000\u3FED\u0000\u0000\u8000\u3FED\u0000\u0000\u0000\u3FEE\u0000\u0000\u8000\u3FEE\u0000\u0000\u0000\u3FEF\u0000\u0000\u8000\u3FEF\u0000\u0000\u0000\u3FF0")); /* double T2[]: 65 values */
          DoubleRows f2 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4DFF\uC39D\u5220\uBCA9\u7300\u5BBB\uFF55\u3F8F\u76DE\u79D7\u5427\u3CA2\u7600\uBBA9\uFD55\u3F9F\uE53C\uBE3D\u061B\uBCA6\uDA40\u8430\uFB81\u3FA7\uA47E\u9B0D\u3926\uBCA6\uFE00\uB72C\uF55B\u3FAF\u40F7\u3AF4\uA766\uBC84\u55A0\u0E7C\uF59F\u3FB3\u9E13\uD59F\u1824\u3CAD\uF100\u2602\uEE18\u3FB7\u0B31\uE534\uEF71\u3C8B\u07C0\uBE6F\uE39E\u3FBB\u27D0\u25E6\u8CB2\u3CAB\u2F60\u9AAC\uD5BA\u3FBF\u94C2\u9BAC\u92DE\u3CAB\u3720\uFB04\uE1FA\u3FC1\uDAFD\u9E62\u3CB8\uBC9D\u6270\uE8C6\uD6EE\u3FC3\u087A\u5960\u82A5\uBCA8\uC270\u1E3E\uC981\u3FC5\u881D\u0B4F\u347B\u3C91\u5B00\u4BCE\uB97B\u3FC7\uD0D2\u079E\u73D8\u3CA8\u8620\uE96C\uA6A8\u3FC9\uC1CB\u21A5\u22F6\u3C90\u60A0\u5292\u90D7\u3FCB\u4598\uD153\uC648\u3CA9\u5730\uDF20\u77D5\u3FCD\u0A08\u3861\uEA92\uBC94\u80E0\uF92C\u5B75\u3FCF\u970D\uE721\uC5C8\u3CA2\u6360\u97D8\u9DC5\u3FD0\u1BF9\u748B\u0CA4\u3C63\uF178\uA30B\u8BF5\u3FD1\uBF90\uBA6D\u0EF9\uBCA2\uEF48\u2057\u7837\u3FD2\u98D2\uABB4\u69C5\u3CAE\uEBC8\u3707\u6277\u3FD3\u9311\uF0EA\u8A86\u3C9A\uAF08\u36C2\u4AA4\u3FD4\uF7F0\u6FEE\uB533\u3C9D\uCD48\u9951\u30AD\u3FD5\uB840\u3AA3\u636A\u3C99\uCFE0\u0309\u1484\u3FD6\u8B74\u8C84\uCE2A\u3C81\uDEF0\u41E4\uF619\u3FD6\u6DB3\uD1EA\uB1BB\uBC84\uB3F8\u4B63\uD560\u3FD7\u6E0B\u8B91\u925E\uBCA4\u1B28\u394A\uB24D\u3FD8\u0A77\u88FD\uE6C9\u3C79\u6B18\u454D\u8CD5\u3FD9\u1700\u836A\u49BD\uBCAA\u2400\uC3CC\u64EE\u3FDA\uB5F8\u09C6\uA3CF\uBCAC\u5C70\u1DA6\u3A91\u3FDB\u4C34\u7093\uC1CE\uBC7C\uC9F0\uC94E\u0DB4\u3FDC\u872A\uDDF3\uE982\u3C82\u1350\u432C\uDE53\u3FDC\u4D0F\u6EE8\uEA40\uBC82\uBB50\u0561\uAC67\u3FDD\u1979\u47C8\uE358\uBCAD\u5A38\u7F17\u77EB\u3FDE\u2A23\uDC38\u3992\uBC6A\u1418\u0B54\u40DD\u3FDF\uD593\u49C9\u32C9\uBC8B\uA40C\u73C1\u039C\u3FE0\u49E6\u5F63\u5B49\uBC7D\u30D0\u94DB\u657E\u3FE0\u55FE\u2F62\u3458\uBCAF\u43DC\u5B5B\uC614\u3FE0\uF11D\u11E3\uD425\u3C9E\uD2A8\u9BFB\u255D\u3FE1\u9E7F\u89FF\uCEF1\uBC91\u7C14\u88BE\u835A\u3FE1\u668F\u287A\u28DF\uBC59\uFEB4\uABDE\uE00B\u3FE1\u7DDB\u360C\u3BDE\uBCAE\u9E6C\uE2CC\u3B71\u3FE2\u4FDE\u13CE\uD863\u3C9B\u8E30\u5930\u958E\u3FE2\uCC1D\u5803\uE8A8\uBCA8\uCBCC\u8406\uEE62\u3FE2\u777F\u641C\u7EF7\uBC97\u37BC\u1CCE\u45F0\u3FE3\uD02F\u3389\u73EF\u3CAB\u1718\u1CD4\u9C39\u3FE3\u44F0\u4926\uCF8B\u3C7E\u96F4\uB89E\uF13F\u3FE3\u10C7\uFD38\u1125\u3CAC\u5B54\u5B79\u4506\u3FE4\u548B\u50FE\u4833\u3CA2\u9EE0\uA326\u978F\u3FE4\u796C\uBEB3\uA33D\u3C84\uEC04\u5BB6\uE8DE\u3FE4\u9483\u2AF6\u6EDD\uBCA4\u0620\u7B89\u38F5\u3FE5\uB52A\u3B18\uBCB9\uBCA2\u2FBC\u1F73\u87D8\u3FE5\uE7CA\u4BC5\u028E\u3C60\u9B18\u8716\uD589\u3FE5\u1174\uACAF\uD487\u3CAE\u7B8C\u115D\u220D\u3FE6\u1777\uFD7D\uDD4D\uBCA2\uE088\u3923\u6D66\u3FE6\u9D79\uCF3B\uBFE3\u3C92\u3D98\u920B\uB798\u3FE6\uDEF6\u25AA\uC34D\uBC78\u4634\uC578\u00A7\u3FE7\u3BDB\uCF4D\u426A\uBC9F\u8E10\u8FBA\u4897\u3FE7\uF230\uDD9F\uFE57\uBCAA\u3160\uBD5D\u8F6B\u3FE7\u62AB\uF0E8\u4FBE\uBC95\uA094\u289F\uD528\u3FE7\u11BA\u758B\u0227\u3C99\u8A4C\uB715\u19D0\u3FE8\u8B8C\uE7FC\u6B66\u3CA1\uC2C4\u576C\u5D69\u3FE8\u7A1B\u5E17\u5B9A\uBC85\uF1F8\uFF57\u9FF5\u3FE8\u7A14\uAA9F\u27CF\u3CAC\uC05C\uA99C\uE17A\u3FE8\u5C07\u3314\uA626\u3C81\u2D18\u5444\u21FB\u3FE9"), 2); /* double f2[][2]: 130 values */
          DoubleRows O = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2D18\u5444\u21FB\u3FF9\u5C07\u3314\uA626\u3C91\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2D18\u5444\u21FB\uBFF9\u5C07\u3314\uA626\uBC91\u2D18\u5444\u21FB\u4009\u5C07\u3314\uA626\u3CA1\u2D18\u5444\u21FB\u3FF9\u5C07\u3314\uA626\u3C91\u2D18\u5444\u21FB\uC009\u5C07\u3314\uA626\uBCA1\u2D18\u5444\u21FB\uBFF9\u5C07\u3314\uA626\uBC91"), 2); /* double O[8][2]: 16 values */

          b64u64_u iy = new() { f = y0}, ix = new() { f = x0};
          ulong aiy = iy.u & 0x7fffffffffffffffUL; // MASK
          if((aiy==0 || aiy>=0x7ffUL<<52)) return as_atan2_special(y0,x0);
          ulong aix = ix.u & 0x7fffffffffffffffUL; // MASK
          if((aix==0 || aix>=0x7ffUL<<52)) return as_atan2_special(y0,x0);
          double ax = __builtin_fabs(x0), ay = __builtin_fabs(y0);
          double x = __builtin_fmax(ax, ay), y = __builtin_fmin(ax, ay);
          ulong sy = iy.u>>63, sx = ix.u>>63;
          ulong GT = aix<aiy ? 1UL : 0UL;
          ulong dxy = (aix-aiy)^(0UL-GT);
          if((dxy>=53UL<<52)) return atan2_accurate(y0,x0);
          b64u64_u sgn = new() { f = asgn[GT^sx^sy]};
          ulong kw = sx<<2|sy<<1|GT;
          b64u64_u jj = new() { f = y/x + (2 + 1/128.0)};
          long jt = (long)((jj.u>>(52-7))&127);
          double fh = f2[jt][1]*__builtin_copysign(1,sgn.f);
          double fl = f2[jt][0]*__builtin_copysign(1,sgn.f);
          fh += O[kw][0];
          fl += O[kw][1];
          if((x<1.1282464849155185e-277)){x *= 8.863311460481781e+276; y *= 8.863311460481781e+276;}
          if((x>4.49423283715579e+307)){
            if((jt != 0)){
              x *= 0.5; y *= 0.5;
            }
          }
          double t0 = T2[jt];
          double zn = __builtin_fma(-t0,x,y), zd = __builtin_fma(t0,y,x);
          double z = zn/zd;
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u54D2\u5555\u5555\uBFD5\uE1CA\u9860\u9999\u3FC9\u44A1\u4698\u48AD\uBFC2")); /* double b[]: 3 values */
          double z2 = z*z;
          z *= __builtin_copysign(1,sgn.f);
          double dz = (z*z2)*(b[0] + z2*(b[1] + z2*b[2]));
          // this bound is obtained with 1.1e10 random argument pairs in the roundup mode;
          // the obtained maximal difference is increased by 2.5% for safety
          double eps = __builtin_fabs(z)*4.528712474471952e-16 + 8.077935669463161e-28;
          double rh = fasttwosum(fh, z, out z);
          double rl = (fl + dz) + z;
          double lb = rh + (rl - eps), ub = rh + (rl + eps);
          if(lb!=ub){
            double dh = y*t0, dl = __builtin_fma(y,t0,-dh), e, rdh;
            dh = fasttwosum(x, dh, out e);
            // avoid spurious underflow in 1/dh
            if ((__builtin_fabs (dh) <= 4.49423283715579e+307))
              rdh = 1/dh;
            else {
              rdh = 1/dh; // (the C keeps the underflow flag of 1/dh from changing here)
            }
            dl += e;
            double nh = x*t0, nl = __builtin_fma(x,t0,-nh);
            double dt = y-nh, y1 = dt+nh;
            if( (y1 == y)){
              nh = fasttwosum(dt, -nl, out nl);
            } else {
              nh = fasttwosum(dt, (y - y1) - nl, out nl);
            }
            double zh = nh * rdh;
            z2 = zh*zh;
            double zl = rdh * (__builtin_fma(dh, -zh, nh) + (nl - (nh*rdh)*dl));
            DoubleTable b2 = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFD5\u755E\u9999\u9999\u3FC9\u96F8\u8835\u4924\uBFC2\u1BC2\u7353\u6F7D\u3FBC")); /* double b2[]: 4 values */
            zl += zh*z2*((b2[0] + z2*b2[1]) + (z2*z2)*(b2[2] + z2*b2[3]));
            zh *= __builtin_copysign(1,sgn.f);
            zl *= __builtin_copysign(1,sgn.f);
            eps = 1.1102230246251565e-15*(__builtin_fabs(zh)*z2 + 4.440892098500626e-16);
            fh = fastsum(fh,fl,zh,zl,out fl);
            lb = fh + (fl - eps);
            ub = fh + (fl + eps);
            if(lb!=ub)
              return atan2_accurate(y0,x0);
          }
          return ub;
        }
    }
}
