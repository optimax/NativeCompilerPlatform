// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/pow/pow.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded power function for two binary64 values.
//
// Copyright (c) 2022-2025 CERN and Inria
// Authors: Tom Hubrecht and Paul Zimmermann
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

    public static unsafe class CoreMathPow
    {
        /* For reference, the files in this directory were copied from the private
           git repository gitlab.inria.fr:zimmerma/core-math-power.git, branch
           two_step, revision f153eb68, before edition in the CORE-MATH git
           repository. */

        /* References:
           [1] Note on FastTwoSum with Directed Rounding, Paul Zimmermann,
               https://hal.inria.fr/hal-03798376/, 2022.0
           [2] An efficient rounding boundary test for pow(x,y) in double precision,
               Christoph Lauter, Vincent Lefèvre,
               https://hal-ens-lyon.archives-ouvertes.fr/ensl-00169409, 2007.0
           [3] Arrondi correct de fonctions mathématiques, Fonctions univariées et
               bivariées, certification et automatisation, Christoph Quirin Lauter,
               PhD thesis, 2008, in french,
               http://www.ens-lyon.fr/LIP/Pub/Rapports/PhD/PhD2008/PhD2008-07.pdf
           [4] An efficient rounding boundary test for pow(x,y) in double precision,
               Christoph Lauter, Vincent Lefèvre, IEEE Transactions on Computers,
               volume 58, number 2, 197-207, 2009.0
           [5] Towards a correctly-rounded and fast power function in binary64
               arithmetic, Tom Hubrecht, Claude-Pierre Jeannerod, Paul Zimmermann,
               ARITH 2023 - 30th IEEE Symposium on Computer Arithmetic, 2023.0
               Detailed version (with full proofs) available at
               https://inria.hal.science/hal-04159652.0
           [6] On Ziv's rounding test, F. De Dinechin, C. Lauter, J.-M. Muller,
               S. Torres, ACM Trans. Math. Soft., volume 39, number 3, 2013.0

           This code corresponds to reference [5].       
        */

        // PP? #define FLAG_T fexcept_t

        /* ==== pow.h ==== */

        // PP? #ifndef CR_POW_H
        // PP? #define CR_POW_H

        /*
          Type definition
        */

        // Extract both the mantissa and exponent of a double
        static void fast_extract (out long e, out ulong m, double x) {
          b64u64_u _x = new() { f = x};

          e = (long)((_x.u >> 52) & 0x7ff);
          m = (_x.u & (~0UL >> 12)) + (e != 0 ? (1UL << 52) : 0);
          e = e - 0x3ff;
        }

        // PP? #define CORE_MATH_POW

        /* ==== dint.h ==== */

        /*
          This file contains type definition and functions to manipulate the dint64_t
          data type used in the second iteration of Ziv's method. It is composed of two
          ulong values for the mantissa and the exponent is represented by a signed
          long value.
        */

        // PP? #ifndef DINT_H
        // PP? #define DINT_H

        /*
          Type and structure definitions
        */

        // PP? #ifndef UINT128_T
        // PP? #define UINT128_T

        // PP? #if __BYTE_ORDER__ == __ORDER_LITTLE_ENDIAN__
        // the C's union uint128_t: the words l and h of the u128 r
        struct uint128_t
        {
            public ulong l;
            public ulong h;
            public UInt128 r { get => U128(l, h); set { l = (ulong)value; h = (ulong)(value >> 64); } }
        }

        // a C table of uint128_t: 2 words of the string an entry
        unsafe readonly struct uint128_t_table
        {
            readonly byte* _bits;

            public uint128_t_table(byte* bits) { _bits = bits; }

            public uint128_t this[int i] => new uint128_t { l = CoreMathTables.Bits64(_bits, 2 * i + 0), h = CoreMathTables.Bits64(_bits, 2 * i + 1) };

            public uint128_t this[uint i] => this[(int)i];

            public uint128_t this[long i] => this[(int)i];

            public uint128_t this[ulong i] => this[(int)i];
        }
        // PP? #else (the #if above was taken)

        // Add two 128-bit integers and return 1 if a carry occurred
        static ulong addu_128 (uint128_t a, uint128_t b, ref uint128_t r) {
          r.r = a.r + b.r;
          // Return the overflow
          return r.r < a.r ? 1UL : 0UL;
        }

        // Subtract two 128 bit integers and return 1 if a borrow occurred
        static int subu_128 (uint128_t a, uint128_t b, ref uint128_t r) {
          r.r = a.r - b.r;
          // Return the borrow
          return r.r > a.r ? 1 : 0;
        }

        static int cmp(long a, long b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        static int cmpu(ulong a, ulong b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        static int cmpu128 (UInt128 a, UInt128 b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        // PP? #if __BYTE_ORDER__ == __ORDER_LITTLE_ENDIAN__
        // the C's union dint64_t: lo, hi, ex and sgn, and r the u128 of lo and hi, _ex and _sgn ex and sgn
        struct dint64_t
        {
            public ulong lo;
            public ulong hi;
            public long ex;
            public ulong sgn;
            public UInt128 r { get => U128(lo, hi); set { lo = (ulong)value; hi = (ulong)(value >> 64); } }
            public long _ex { get => ex; set => ex = value; }
            public ulong _sgn { get => sgn; set => sgn = value; }
        }

        // a C table of dint64_t: 4 words of the string an entry
        unsafe readonly struct dint64_t_table
        {
            readonly byte* _bits;

            public dint64_t_table(byte* bits) { _bits = bits; }

            public dint64_t this[int i] => new dint64_t { lo = CoreMathTables.Bits64(_bits, 4 * i + 0), hi = CoreMathTables.Bits64(_bits, 4 * i + 1), ex = (long)CoreMathTables.Bits64(_bits, 4 * i + 2), sgn = CoreMathTables.Bits64(_bits, 4 * i + 3) };

            public dint64_t this[uint i] => this[(int)i];

            public dint64_t this[long i] => this[(int)i];

            public dint64_t this[ulong i] => this[(int)i];
        }
        // PP? #else (the #if above was taken)

        /*
          Constants
        */

        /* ONE is a dint64_t representation of 1 */
        static dint64_t ONE => new dint64_t {
            hi = 0x8000000000000000, lo = 0x0, ex = 0, sgn = 0x0};

        /* M_ONE is a dint64_t representation of -1 */
        static dint64_t M_ONE => new dint64_t {
            hi = 0x8000000000000000, lo = 0x0, ex = 0, sgn = 0x1};

        /* LOG2 is a dint64_t approximation of log(2) to nearest, with absolute error
           bounded by 2^-129.97 */
        static dint64_t LOG2 => new dint64_t {
            hi = 0xb17217f7d1cf79ab, lo = 0xc9e3b39803f2f6af, ex = -1, sgn = 0x0};

        /* LOG2_INV approximates 2^12/log(2), with absolute error < 2^-52.96 */
        static dint64_t LOG2_INV => new dint64_t {
            hi = 0xb8aa3b295c17f0bc, lo = 0x0, ex = 12, sgn = 0x0};

        /* ZERO is a dint64_t representation of 0, which ensures that
           dint_tod(ZERO) = 0 */
        static dint64_t ZERO => new dint64_t {hi = 0x0, lo = 0x0, ex = -1076, sgn = 0x0};

        /*
          Base functions
        */

        // Copy a dint64_t value
        static void cp_dint(ref dint64_t r, in dint64_t a) {
          r.ex = a.ex;
          r.r = a.r;
          r.sgn = a.sgn;
        }

        // Return non-zero if a = 0
        static int
        dint_zero_p (in dint64_t a)
        {
          return a.hi == 0 ? 1 : 0;
        }

        // Compare the absolute values of a and b
        // Return -1 if |a| < |b|
        // Return  0 if |a| = |b|
        // Return +1 if |a| > |b|
        static sbyte
        cmp_dint_abs (in dint64_t a, in dint64_t b) {
          if (dint_zero_p (a) != 0)
            return (sbyte)(dint_zero_p (b) != 0 ? 0 : -1);
          if (dint_zero_p (b) != 0)
            return +1;
          int c1 = cmp (a.ex, b.ex); // the C's char
          return (sbyte)(c1 != 0 ? c1 : cmpu128 (a.r, b.r));
        }

        static sbyte cmp_dint_11(in dint64_t a, in dint64_t b) {
          int c1 = cmp (a.ex, b.ex); // the C's char
          return (sbyte)(c1 != 0 ? c1 : cmpu (a.hi, b.hi));
        }

        // Prints a dint64_t value for debugging purposes
        // (the C's print_dint, a debugging printer, is not here)

        // Add two dint64_t values, with error bounded by 2 ulps (ulp_128)
        // (more precisely 1 ulp when a and b have same sign, 2 ulps otherwise)
        // Moreover, when Sterbenz theorem applies, i.e., |b| <= |a| <= 2|b|
        // and a,b are of different signs, there is no error, i.e., r = a-b.
        static void
        add_dint (ref dint64_t r, dint64_t a, dint64_t b) {
          if ((a.hi | a.lo) == 0) {
            cp_dint (ref r, b);
            return;
          }

          switch (cmp_dint_abs (a, b)) {
          case 0:
            if ((a.sgn ^ b.sgn) != 0) {
              cp_dint (ref r, ZERO);
              return;
            }

            cp_dint (ref r, a);
            r.ex++;
            return;

          case -1: // |A| < |B|
            {
              // swap operands
              dint64_t tmp = a; a = b; b = tmp;
              break; // fall through the case |A| > |B|
            }
          }

          // From now on, |A| > |B| thus a.ex >= b.ex

          UInt128 A = a.r, B = b.r;
          ulong k = (ulong)(a.ex - b.ex);

          if (k > 0) {
            /* Warning: the right shift x >> k is only defined for 0 <= k < n
               where n is the bit-width of x. See for example
               https://developer.arm.com/documentation/den0024/a/The-A64-instruction-set/Data-processing-instructions/Shift-operations
               where it is said that k is interpreted modulo n. */
            B = (k < 128) ? B >> (int)k : 0;
          }

          UInt128 C;
          byte sgn = (byte)a.sgn;

          r.ex = a.ex; /* tentative exponent for the result */

          if ((a.sgn ^ b.sgn) != 0) {
            /* a and b have different signs C = A + (-B)
               Sterbenz case |a|/2 <= |b| <= |a| can occur only when:
               k =0: then B is not truncated, and C is exact below
               k =1 and ex>0 below: then we ensure C is exact
             */
            C = A - B;
            ulong ch = (ulong)(C >> 64);
            /* We can't have C=0 here since we excluded the case |A| = |B|,
               thus __builtin_clzll(C) is well-defined below. */
            ulong ex = (ulong)(ch != 0 ? __builtin_clzll(ch) : 64 + __builtin_clzll((ulong)C));
            /* The error from the truncated part of B (1 ulp) is multiplied by 2^ex,
               thus by 2 ulps when ex <= 1.0 */
            if (ex > 0)
            {
              if (k == 1) /* Sterbenz case */
                C = (A << (int)ex) - (b.r << (int)(ex - 1));
              else
                C = (A << (int)ex) - (B << (int)ex);
              /* If C0 is the previous value of C, we have:
                 (C0-1)*2^ex < A*2^ex-B*2^ex <= C0*2^ex
                 since some neglected bits from B might appear which contribute
                 a value less than ulp(C0)=1.0
                 As a consequence since 2^(127-ex) <= C0 < 2^(128-ex), because C0 had
                 ex leading zero bits, we have 2^127-2^ex <= A*2^ex-B*2^ex < 2^128.0
                 Thus the value of C, which is truncated to 128 bits, is the right
                 one (as if no truncation); moreover in some rare cases we need to
                 shift by 1 bit to the left. */
              r.ex -= (long)ex;
              ex = (ulong)__builtin_clzll ((ulong)(C >> 64));
              /* Fall through with the code for ex = 0.0 */
            }
            C = C << (int)ex;
            r.ex -= (long)ex;
            /* The neglected part of B is bounded by 2 ulp(C) when ex=0, 1 ulp
               when ex > 0 but ex=0 at the end, and by 2*ulp(C) when ex > 0 and there
               is an extra shift at the end (in that case necessarily ex=1). */
          } else {
            C = A + B;
            if (C < A)
            {
              C = ((UInt128) 1 << 127) | (C >> 1);
              r.ex ++;
            }
          }

          /* In the addition case, we loose the truncated part of B, which
             contributes to at most 1 ulp. If there is an exponent shift, we
             might also loose the least significant bit of C, which counts as
             1/2 ulp, but the truncated part of B is now less than 1/2 ulp too,
             thus in all cases the error is less than 1 ulp(r). */

          r.sgn = sgn;
          r.r = C;
        }

        // same as add_dint, but assumes the lower limbs and a and b are zero
        // error is bounded by 2 ulps (ulp_64)
        static void
        add_dint_11 (ref dint64_t r, dint64_t a, dint64_t b) {
          if (a.hi == 0) {
            cp_dint (ref r, b);
            return;
          }

          if (b.hi == 0) {
            cp_dint (ref r, a);
            return;
          }

          switch (cmp_dint_11 (a, b)) {
          case 0:
            if ((a.sgn ^ b.sgn) != 0) {
              cp_dint (ref r, ZERO);
              return;
            }

            cp_dint (ref r, a);
            r.ex++;
            return;

          case -1: // |A| < |B|
            {
              // swap operands
              dint64_t tmp = a; a = b; b = tmp;
              break; // fall through the case |A| > |B|
            }
          }

          // From now on, |A| > |B| thus a.ex >= b.ex

          ulong A = a.hi, B = b.hi;

          if (a.ex > b.ex) {
            /* Warning: the right shift x >> k is only defined for 0 <= k < n
               where n is the bit-width of x. See for example
               https://developer.arm.com/documentation/den0024/a/The-A64-instruction-set/Data-processing-instructions/Shift-operations
               where it is said that k is interpreted modulo n. */
            ulong k = (ulong)(a.ex - b.ex);
            B = (k < 64) ? B >> (int)k : 0;
          }

          UInt128 C;
          byte sgn = (byte)a.sgn;

          r.ex = a.ex; /* tentative exponent for the result */

          if ((a.sgn ^ b.sgn) != 0) {
            // a and b have different signs C = A + (-B)
            C = A - B;
            /* we can't have C=0 here since we excluded the case |A| = |B|,
               thus __builtin_clzll(C) is well-defined below */
            ulong ex = (ulong)__builtin_clzll ((ulong)C);
            /* The error from the truncated part of B (1 ulp) is multiplied by 2^ex.
               Thus for ex <= 2, we get an error bounded by 4 ulps in the final result.
               For ex >= 3, we pre-shift the operands. */
            if (ex > 0)
            {
              C = (A << (int)ex) - (B << (int)ex);
              /* If C0 is the previous value of C, we have:
                 (C0-1)*2^ex < A*2^ex-B*2^ex <= C0*2^ex
                 since here some neglected bits from B might appear which contribute
                 a value less than ulp(C0)=1.0
                 As a consequence since 2^(63-ex) <= C0 < 2^(64-ex), because C0 had
                 ex leading zero bits, we have 2^63-2^ex <= A*2^ex-B*2^ex < 2^64.0
                 Thus the value of C, which is truncated to 64 bits, is the right
                 one (as if no truncation); moreover in some rare cases we need to
                 shift by 1 bit to the left. */
              r.ex -= (long)ex;
              ex = (ulong)__builtin_clzll ((ulong)C);
              /* Fall through with the code for ex = 0.0 */
            }
            C = C << (int)ex;
            r.ex -= (long)ex;
            /* The neglected part of B is bounded by ulp(C) when ex=0, or when
               ex > 0 but the ex=0 at the end, and by 2*ulp(C) when ex>0 and there
               is an extra shift at the end (in that case necessarily ex=1). */
          } else {
            C = A + B;
            if (C < A)
            {
              C = ((ulong) 1 << 63) | (C >> 1);
              r.ex ++;
            }
          }

          /* In the addition case, we loose the truncated part of B, which
             contributes to at most 1 ulp. If there is an exponent shift, we
             might also loose the least significant bit of C, which counts as
             1/2 ulp, but the truncated part of B is now less than 1/2 ulp too,
             thus in all cases the error is less than 1 ulp(r). */

          r.sgn = sgn;
          r.hi = (ulong)C;
        }

        // Multiply two dint64_t numbers, with error bounded by 6 ulps
        // on the 128-bit floating-point numbers.
        // Overlap between r and a is allowed
        static void
        mul_dint (ref dint64_t r, in dint64_t a, in dint64_t b) {
          UInt128 bh = b.hi, bl = b.lo;

          /* compute the two middle terms */
          UInt128 m1 = (UInt128)(a.hi) * bl;
          UInt128 m2 = (UInt128)(a.lo) * bh;

          /* put the 128-bit product of the high terms in r */
          r.r = (UInt128)(a.hi) * bh;

          /* there can be no overflow in the following addition since r <= (B-1)^2
             with B=2^64, (m1>>64) <= B-1 and (m2>>64) <= B-1, thus the sum is
             bounded by (B-1)^2+2*(B-1) = B^2-1 */
          r.r += (m1 >> 64) + (m2 >> 64);

          // Ensure that r.hi starts with a 1
          ulong ex = r.hi >> 63;
          r.r = r.r << (int)(1 - ex);

          // Exponent and sign
          r.ex = a.ex + b.ex + (long)ex;
          r.sgn = a.sgn ^ b.sgn;

          /* The ignored part can be as large as 3 ulps before the shift (one
             for the low part of a.hi * bl, one for the low part of a.lo * bh,
             and one for the neglected a.lo * bl term). After the shift this can
             be as large as 6 ulps. */
        }

        // Multiply two dint64_t numbers, assuming the low part of b is zero
        // with error bounded by 2 ulps
        static void
        mul_dint_21 (ref dint64_t r, in dint64_t a, in dint64_t b) {
          UInt128 bh = b.hi;
          UInt128 hi = (UInt128) (a.hi) * bh;
          UInt128 lo = (UInt128) (a.lo) * bh;

          /* put the 128-bit product of the high terms in r */
          r.r = hi;

          /* add the middle term */
          r.r += lo >> 64;

          // Ensure that r.hi starts with a 1
          ulong ex = r.hi >> 63;
          r.r = r.r << (int)(1 - ex);

          // Exponent and sign
          r.ex = a.ex + b.ex + (long)ex;
          r.sgn = a.sgn ^ b.sgn;

          /* The ignored part can be as large as 1 ulp before the shift (truncated
             part of lo). After the shift this can be as large as 2 ulps. */
        }

        // Multiply an integer with a dint64_t variable
        static void mul_dint_2(ref dint64_t r, long b, in dint64_t a) {
          uint128_t t = default;

          if (b == 0) {
            cp_dint(ref r, ZERO);
            return;
          }

          ulong c = (ulong)(b < 0 ? -b : b);
          r.sgn = b < 0 ? (a.sgn == 0 ? 1UL : 0UL) : a.sgn;

          t.r = (UInt128)(a.hi) * (UInt128)c;

          int m = t.h != 0 ? __builtin_clzll(t.h) : 64;
          t.r = (t.r << m);

          // Will pose issues if b is too large but for now we assume it never happens
          // TODO: FIXME
          uint128_t l = new() { r = (UInt128)(a.lo) * (UInt128)c};
          l.r = (l.r << (m - 1)) >> 63;

          if (addu_128(l, t, ref t) != 0) {
            t.r += t.r & 0x1;
            t.r = ((UInt128)1 << 127) | (t.r >> 1);
            m--;
          }

          r.hi = t.h;
          r.lo = t.l;
          r.ex = a.ex + 64 - m;
        }

        /* Same as mul_dint_21, but assumes the low part of a and b is zero.
           This operation is exact. */
        static void
        mul_dint_11 (ref dint64_t r, in dint64_t a, in dint64_t b) {
          /* put the 128-bit product of the high terms in r */
          r.r = (UInt128)(a.hi) * (UInt128)(b.hi);

          // Ensure that r.hi starts with a 1
          ulong ex = r.hi >> 63;
          r.r = r.r << (int)(1 - ex);

          // Exponent and sign
          r.ex = a.ex + b.ex + (long)ex;
          r.sgn = a.sgn ^ b.sgn;
        }

        // Multiply an integer with a dint64_t variable, with error < 1 ulp
        // r and b should not overlap
        static void
        mul_dint_int64 (ref dint64_t r, in dint64_t a, long b) {
          if (b == 0) {
            cp_dint (ref r, ZERO);
            return;
          }

          ulong c = (ulong)(b < 0 ? -b : b);
          r.sgn = b < 0 ? (a.sgn == 0 ? 1UL : 0UL) : a.sgn;
          r.ex = a.ex + 64;

          r.r = (UInt128) (a.hi) * (UInt128) c;

          // Warning: if c=1, we might have r.hi=0
          int m = r.hi != 0 ? __builtin_clzll (r.hi) : 64;
          r.r = r.r << m;
          r.ex -= m;

          // Will pose issues if b is too large but for now we assume it never happens
          // TODO: FIXME
          UInt128 l = (UInt128) a.lo * (UInt128) c;
          /* We have to shift l by 64 bits to the right to align with hi*c,
             and by m bits to the left to align with t.r << m. Since hi*c < 2^(128-m)
             and hi >= 2^63, we know that c < 2^(65-m) thus
             l*2^(m-1) < 2^64*2^(65-m)*2^(m-1) = 2^128, and l << (m - 1) will
             not overflow. */
          l = (l << (m - 1)) >> 63;

          r.r += l;
          if (r.r < l) {
            r.r = ((UInt128) 1 << 127) | (r.r >> 1);
            r.ex ++;
          }

          /* The ignored part of a.lo*c is at most 1 ulp(r), even in the overflow
             case "r.r < l", since before the right shift, the error was at most
             1 ulp, thus 1/2 ulp after the shift, and the ignored least significant
             bit of r.r which is discarded counts also as 1/2 ulp. */
        }

        // Convert a non-zero double to the corresponding dint64_t value
        static void dint_fromd (ref dint64_t a, double b) {
          fast_extract (out a.ex, out a.hi, b);

          /* |b| = 2^(ex-52)*hi */

          uint t = (uint)__builtin_clzll (a.hi);

          a.sgn = b < 0.0 ? 1UL : 0UL;
          a.hi = a.hi << (int)t;
          a.ex = a.ex - (t > 11 ? t - 12 : 0);
          /* b = 2^ex*hi/2^63 where 1 <= hi/2^63 < 2 */
          a.lo = 0;
        }

        /* put in r an approximation of 1/a, assuming a is not zero */
        static void inv_dint (ref dint64_t r, double a)
        {
          dint64_t q = default, A = default;
          dint_fromd (ref r, 1.0 / a); /* accurate to about 53 bits */
          /* we use Newton's iteration: r . r + r*(1-a*r) */
          dint_fromd (ref A, -a);
          mul_dint (ref q, A, r);    /* -a*r */
          add_dint (ref q, ONE, q); /* 1-a*r */
          mul_dint (ref q, r, q);    /* r*(1-a*r) */
          add_dint (ref r, r, q);
        }

        /* put in r an approximation of b/a, assuming a is not zero */
        static void div_dint (ref dint64_t r, double b, double a)
        {
          dint64_t B = default;
          inv_dint (ref r, a);
          dint_fromd (ref B, b);
          mul_dint (ref r, r, B);
        }

        /*
          Approximation tables
        */

        /* For 90 <= i <= 181, _INVERSE_2_1[i-90] is an approximation of the inverse
           of x for i/2^7 <= x < (i+1)/2^7, where an entry (hi,lo,ex,sgn) represents
           (-1)^sgn*(hi+lo/2^64)*2^(ex-63)
           (the binary point is after the most significant bit of hi).
           For i=127 and i=128, we force _INVERSE_2_1[i-90]=1.0
           If was generated with output_inverse_2_1(7,9,90,181) from the
           accompanying file dint.sage.
           There is no rounding error here, the only approximation error is in
           _LOG_INV_2_1[]. */
        static dint64_t_table _INVERSE_2_1 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB500\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAF00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAD80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAB80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA800\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA680\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9E80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9D00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9B80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9A00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9880\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9700\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9580\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8C80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8B80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8A80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8900\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8800\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8700\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8580\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8380\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8280\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF900\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF380\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF200\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEC80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE900\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE600\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE480\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE300\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE100\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDF80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDC80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD700\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD400\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD280\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD180\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCD80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCC00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC700\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC600\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC500\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC380\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC280\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC180\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBF00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBD00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBC00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBA80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB680\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB480\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* dint64_t _INVERSE_2_1[]: 92 entries */

        /* For 8128 <= j <= 8256, _INVERSE_2_2[j-8128] is an approximation of the
           inverse of j/2^13, where an entry (hi,lo,ex,sgn) represents
           (-1)^sgn*(hi+lo/2^64)*2^(ex-63)
           (the binary point is after the most significant bit of hi).
           For j=8191 and j=8192, we force _INVERSE_2_2[j-8128]=1.0
           If was generated with output_inverse_2_2(6,14,8128,8256,7,62) from the
           accompanying file dint.sage.
           There is no rounding error here, the only approximation error is in
           _LOG_INV_2_2[]. */
        static dint64_t_table _INVERSE_2_2 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80FC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80EC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80DC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80CC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80BC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80AC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u809C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8098\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8094\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8090\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u808C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8088\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8084\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u807C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8078\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8074\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8070\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u806C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8068\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8064\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8060\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u805C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8058\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8054\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8050\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u804C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8048\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8044\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8040\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u803C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8038\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8034\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8030\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u802C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8028\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8024\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8020\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u801C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8018\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8014\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8010\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u800C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8008\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFF4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFEC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFE4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFDC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFD4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFCC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFC4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFBC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFB4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFAC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFA4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF9C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF94\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF8C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF84\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF7C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF74\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF6C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF64\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF5C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF54\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF4C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF44\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF3C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF34\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF2C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF24\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF1C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF14\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF0C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF04\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEFC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEF4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEEC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEE4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEDC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFED4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFECC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEC4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEBC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEB4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEAC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEA4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE9C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE98\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE90\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE88\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE78\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE70\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE68\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE60\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE58\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE50\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE48\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE40\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE38\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE30\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE28\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE20\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE18\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE10\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE08\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* dint64_t _INVERSE_2_2[]: 129 entries */

        /* For 90 <= i <= 181, _LOG_INV_2_1[i-90] is an approximation of
           -log(_INVERSE_2_1[i-90]), where an entry (hi,lo,ex,sgn) represents
           (-1)^sgn*(hi+lo/2^64)*2^(ex-63)
           (the binary point is after the most significant bit of hi).
           If was generated with output_log_inv_2_1(7,9,90,181) from the
           accompanying file dint.sage.
           The approximation error is bounded by 2^-130 (absolute) and 2^-128 (rel). */
        static dint64_t_table _LOG_INV_2_1 => new dint64_t_table(Intrinsics.ConstantData("\u7391\u0E51\u1530\u7AF9\uA97B\uCE3C\u1795\uB164\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u01F1\uC17A\u506C\uD5B6\u62A4\u2AD3\uB8BA\uABB3\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3D73\uEC32\u4FB7\u64CA\u06DA\uBBC5\uFCAB\uA5F2\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0AC8\u3253\uEFA6\u6093\u1DE8\u353F\u8434\uA021\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u790E\u0865\u9FBA\uA758\uD792\uFEC2\u3315\u9BB9\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD6B2\uA577\u4F5A\u2940\u24ED\uC4E9\u81D5\u95C9\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u7A5D\uEA19\uED3A\u1429\u2D12\u7BCB\u0FDE\u914A\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u047E\u3717\uAB88\uE63E\u701C\u5D30\uE55D\u8B3A\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uCCCF\uD925\uC3CB\uEC81\u5903\uD5BA\u5ABC\u86A3\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6071\u1531\u0090\u6A97\uE634\u6A80\u622D\u8073\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA7D7\u4190\uA1B8\uC6F2\uB290\uE2C9\u6E5E\uF785\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uBA57\uDF83\u3316\u98A3\uEB06\u5F63\uE505\uEE0D\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1257\uFDCD\uF797\u2EC0\u0D61\uD4D1\uBE3C\uE47F\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uEE78\u3409\u833C\u4FFB\u2374\u7DAD\u8CF4\uDADA\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3F20\uCC61\u83D4\uB88D\u18C9\u15AB\uE0FF\uD11D\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC0D1\u1201\uCB53\uC4F5\u0552\u436A\u46F4\uC749\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3240\u3040\u6B50\u1B59\u48DF\u86C8\u4810\uBD5C\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFD54\u74D9\u1E15\uFF1B\u86F6\u956A\u6A13\uB356\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u36DE\u58CD\uB71E\u200E\uBD17\u0DA1\u2F1D\uA937\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2FC4\uFE89\u827E\uC571\u4E54\u6631\u1587\u9EFE\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD432\uB702\u134F\uA31C\u97F4\u23FE\uB8C7\u981E\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF9DE\uD739\u472C\u3023\u0148\u7B3D\u56A9\u8DB9\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2CE1\u498C\uEB86\uC647\u7150\u52CB\uA896\u8338\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u898D\u5997\u8B77\uE64B\u330B\u8B15\u8600\uF851\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB4ED\u0D8B\u7C0B\uB0BF\u18AE\uDE3A\uA47A\uE2F2\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3CD5\uD526\u54E1\u5E91\u1B28\u56AB\u69D2\uD493\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u08AF\uD9ED\u44D7\u2406\u6422\uD896\uB36B\uBED3\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u336A\u92CE\u27BC\uF74E\u1D8E\uBA86\uC549\uB032\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uE8CC\u6C92\u3599\uD4F9\u81DD\u3237\uE5F5\uA176\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u236D\u992F\uB9EE\u12E0\u0743\u1BD7\uB775\u8B29\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u898D\u5997\u8B77\uE64B\u330B\u8B15\u8600\uF851\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u94AC\uB66E\u3ECF\u68A6\uF614\uCB8D\uEB88\uDA16\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3012\u91BB\u963A\u547A\uA463\u4726\uDD7E\uAC52\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u254D\uB7E8\u6453\u5177\uFE16\u1ECB\uCC49\u8D86\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uCFFF\u6F30\uBAC4\uA32D\uBFDE\u7C8C\u013D\uDCFE\uFFFA\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u98D0\u2F21\u7EA6\uA52B\uA779\u352B\u221A\u9E75\uFFFA\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u50A1\u0DF3\u82C2\u2897\uB6E9\u0853\u3AFC\uBEE2\uFFF9\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u007F\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u007F\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u2B3C\u9A00\u37F0\uB161\u5104\u4515\u451C\uC122\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAE5C\uCDB4\uDFF7\u4A18\u04E6\uC066\u492C\uA195\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC35C\u4F31\u2F28\uF9EB\u8C63\uA557\u9760\uE31E\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC645\u4148\u7031\u5BE9\u6756\u02D4\u1F20\u8A4F\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8D4D\u254F\u9D7F\u03B8\u7722\u1E77\uE260\uAB8A\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u57C8\u8AA3\u6F29\u13B2\uDD1B\u9EF3\u3DAB\uCD0C\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6006\u058D\u5FE2\uE09F\u5C36\uED96\u9E6E\uE65B\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6098\u19B9\uDFA8\u1FEC\u3445\uF1D0\uC5AC\u842C\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u671A\u2AB5\u3DF6\uE086\uEC67\uC2A4\uDAE3\u9103\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u96E3\u8DC7\u55B7\u4693\u6A37\uDEFD\uF01E\uA242\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF0CE\uA14F\u8B88\u0E8B\u5BE7\uBC8E\uD26C\uAF4A\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7CCC\u6A14\uFDF7\uF96F\u80DC\u071F\uF17A\uC0CB\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u765F\u5326\uCCC1\u0BE3\u41FB\u692A\u196A\uCE06\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6375\uA60E\u2E35\uA811\uDEFF\u6AD8\u446D\uDB56\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5B60\uD29E\uF76A\uAF7D\u219D\u0C9B\uBC41\uE8BC\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7340\u2C0F\uE87F\u4066\uFE5D\u5088\uCC18\uF639\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6098\u19B9\uDFA8\u1FEC\u3445\uF1D0\uC5AC\u842C\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u089B\u80AD\u3C7A\u5201\u85A5\u593D\u4012\u8B06\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7E7B\u52D6\uDF5C\u8FD3\u0D23\u4E10\u8952\u91EB\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC8C5\u336F\u203F\u8E94\u263B\uD27C\uCA69\u98DC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5182\uF535\u9565\u032B\u5C4F\uC946\u2D2C\u9FDA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD2A9\u4170\uFF87\u0570\u3CDB\uDE0E\uDC4B\uA6E3\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD27C\u71B8\u1FD8\u9AE2\uEA9E\u0C66\uE648\uAB9B\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFA78\u904A\u2E77\u2C3C\uCF8B\u6099\u75F4\uB2BA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2421\u1FE7\uE966\uCBFF\u655B\u7E8A\uC83A\uB9E5\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0904\u0FD3\u1E83\u9A63\u0DDB\u8D1E\u0B2A\uC11E\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2D50\uB329\u2835\u88E7\uCA0A\uE5E6\u6DCF\uC863\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3074\u0FD2\u0E3F\uFBFB\uC3E8\u5D51\uBC6F\uCD43\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u66E7\u406E\uBD2E\u5F53\u1B79\u56CF\u69E4\uD49F\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAC53\uC3B1\uD767\u3B9C\u9068\uC11E\uB985\uDC08\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u30EC\uBE12\u0A74\u3547\uA3E2\uBFCD\u4558\uE101\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE040\u3443\u848E\uC524\uDAC0\u2AF3\uBF93\uE881\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u317B\uCB88\u9F96\u11D4\u01AA\uA44A\uED86\uED89\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA2A9\uF17F\uA8D7\u8DCC\uA459\u2557\u24F8\uF522\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA6FB\u5529\u1289\u3882\u46D8\u6F91\u589A\uFA3A\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD5F4\u3479\u0B5B\uF5BD\u87B9\u3634\u72B1\u80F5\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA1F4\u270F\uA9D2\u62DD\u139B\u6AC3\uC302\u8389\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0F1E\u8F72\uEAE8\u163C\u188B\u0B17\u6B3B\u8621\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u30D7\u7D37\u55EA\u049B\u180F\uB3BC\u3F79\u8A0B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF16A\u2B94\uAA14\u3AD1\uD2F7\uDE17\u69DC\u8CAB\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDBAC\uC9CF\u9343\u586E\uA2A2\u44CF\u0B3C\u8F4F\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE152\u0554\uB3B6\uDF5B\u93C1\uA6DC\u1089\u934B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3313\uEF06\u04F3\u4A50\u9CFA\uE49A\u83E6\u95F7\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7839\u8470\uC347\u2CDE\u1D85\u9AE7\u8F0E\u98A7\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBE25\uD392\uBBE3\uD878\uB766\uF088\u3BB5\u9B5B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u855F\u273A\u5EAE\u5B03\u1DAA\u998C\u93B9\u9E12\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE773\u0B69\u709E\uDB5B\u45A9\u9CFA\u8F02\uA22C\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8C11\u5363\u9733\u9B5E\uF666\uE620\u3F9D\uA4ED\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9A7F\uB75E\uB68D\u699D\u7D4E\uD4C0\uBF5D\uA7B1\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD08A\uDD76\u84A8\u6048\u44AA\uDF0D\u18DB\uAA7A\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2BA2\uFE45\u0260\u9EA1\u070C\uF6FD\u56DD\uAD46\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8D52\u4606\u9FB2\uBB6F\u5F48\u848F\u8457\uB016\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u156B\uFEC8\u16F6\uF4B7\u5513\u6700\uAC6A\uB2EA\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* dint64_t _LOG_INV_2_1[]: 92 entries */

        /* For 8128 <= j <= 8256, _LOG_INV_2_2[j-8128] is an approximation of
           -log(_INVERSE_2_2[j-8128]), where an entry (hi,lo,ex,sgn) represents
           (-1)^sgn*(hi+lo/2^64)*2^(ex-63)
           (the binary point is after the most significant bit of hi).
           If was generated with output_log_inv_2_2(6,14,8128,8256,7,62) from the
           accompanying file dint.sage.
           The approximation error is bounded by 2^-136 (absolute, attained for j=8256)
           and 2^-128 (relative, attained for j=8209). */
        static dint64_t_table _LOG_INV_2_2 => new dint64_t_table(Intrinsics.ConstantData("\u695A\uE141\u1C8E\uBB48\u47E1\u833C\u5358\uFF01\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u796A\uD1D4\uCA3D\u214C\u2A6D\u3257\u33B7\uFB09\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2019\uB17B\u7B38\u0FBC\u9D26\u711D\uF492\uF710\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u84CB\uE88C\u82B9\uB767\u6BE6\u4B1A\u95E8\uF318\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u25B5\u6640\u5881\u2DC8\uCF9A\uCBA9\u17B6\uEF20\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uED03\u78D0\uB4E6\uCE4A\u6874\uFDF9\u79FB\uEB27\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6062\uC4BB\u85F4\uB605\u382B\uED08\uBCB5\uE72E\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0564\uD565\uFFE9\u59BC\u9C2B\uA3A6\uDFE2\uE335\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1E18\uA93B\u021F\u3602\u47CD\u2C76\uE380\uDF3C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u9B3D\u34D0\u0025\u9944\u3E8C\u91EA\uC78C\uDB43\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA277\u2311\u9578\u87AA\uCE3A\uDE46\u8C05\uD74A\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u303D\u13A1\uE103\uB88B\u8930\u1BA1\u30EA\uD351\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDDBA\u433D\uBC31\uAD54\u4083\u53E1\uB637\uCF57\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u25E1\uE3F8\uD813\uE1B7\uFE33\u90BD\u1BEB\uCB5E\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF219\u7370\uC1BE\u14F8\uFF5E\uDBC0\u6204\uC764\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD30C\u139C\uC5A6\uAC27\uAE6A\u3E44\u8881\uC36A\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF594\u4E00\uA074\u2D23\u9D3C\uC174\u8F5E\uBF70\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u4C31\uB964\uE25F\uD235\u7F5C\u6E4D\u769B\uBB76\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0449\uB5DB\uE0BC\u361E\u242B\u4D9D\u3E35\uB77C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u7963\uDA3D\u0815\u1866\u7106\u6802\uE62A\uB381\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u81B5\uBFDF\u57B6\u39C3\u5B77\uC5ED\u6E78\uAF87\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u04F6\u9512\uC62C\u5076\uE35D\u6F9E\uD71E\uAB8C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFA2B\u43F7\u44D6\u1462\u0D15\u6D29\u2019\uA792\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA1BB\u08D9\u0F32\u62BB\uDBA1\uC66E\u4967\uA397\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u580D\u08BD\uE928\u7926\u4AD2\u8324\u5307\u9F9C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC068\uD5FC\uE620\u4819\u496C\uAACE\u3CF6\u9BA1\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u214E\uD427\u4943\uDC49\uB34B\u44C2\u0733\u97A6\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u404C\u161E\u05C4\uDF08\u4B8B\u5828\uB1BB\u93AA\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u4C3C\uA051\u5CAA\u2D61\uB6A8\uEBF6\u3C8C\u8FAF\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uAEDC\uECA0\u0C12\u85C6\u74A0\u06F6\uA7A6\u8BB3\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF8DE\u2524\u7A52\u4C20\uDB1A\uAFC0\uF304\u87B7\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5A4F\uC621\u3E02\u6424\u0F81\uECC0\u1EA6\u83BC\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB48D\u6A5B\uB4DA\u435A\u0250\u885E\u5515\uFF80\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5E24\uB6EA\uFC84\u9E06\uC6CC\u7832\u2D5C\uF788\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uCFB5\uE427\u122E\u91AB\u4F6E\uB4B7\uC61E\uEF8F\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1643\uE321\u2513\u5F83\uEFAE\u4945\u1F58\uE797\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5AA8\uEEB8\u48CF\u5E7B\u5FBE\u40DA\u3905\uDF9E\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uCD08\uEB4C\u9F58\uB36A\uB0C1\uA611\u1321\uD7A5\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uAF35\u43C7\u751E\u3360\u4101\u832A\uADA9\uCFAB\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u93CB\uA911\u78AC\u6FAB\uB01E\uE203\u0898\uC7B2\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uAD8D\uCFFD\u2409\uEB43\uD344\uCC1E\u23EB\uBFB8\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6462\u3A33\u5ACF\u793B\uA959\u4A9D\uFF9E\uB7BD\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6B34\u3F31\u2CD9\uC3EA\u4F27\u6643\u9BAC\uAFC3\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF212\uE9D9\u9A28\uFC67\uF38D\u2773\uF812\uA7C8\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8C61\uD3B5\u215B\uB20F\uCBA6\u9634\u14CB\u9FCE\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD377\uEFE9\uCEDC\uD1AA\u06F0\uBA2C\uF1D4\u97D2\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1E95\u3369\u6FAC\uCBEF\uC375\u9AA0\u8F29\u8FD7\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDA75\u34C8\u7751\uE2F1\u01ED\u3E7B\uECC6\u87DB\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6396\u7635\u2A7C\u3C74\u33C5\u5887\u154D\uFFC0\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFCE2\u7D7F\uC52B\uCA47\u5B9E\uD448\uD18D\uEFC7\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3B88\u3039\uFBD8\u7E4C\u3E80\uFBCE\u0E45\uDFCF\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2748\uF9E7\uAE83\u7370\u05DD\uD9EF\uCB6D\uCFD5\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u9782\uF973\uB624\uE6DB\u29B9\u78C2\u08FD\uBFDC\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u723E\uC9DC\u2FD0\u97FA\u58DD\uE1A0\uC6EC\uAFE1\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u39B3\uAE5D\uCD06\u7199\u6102\u1D23\u0534\u9FE7\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFD40\uC3E1\u1248\u7B6D\u16FF\u3326\uC3CB\u8FEB\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3A39\u649A\u8C92\u2682\u7DE0\u5588\u0554\uFFE0\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1BF0\uF0E0\u59F7\uDA69\uE8AE\u14B4\u8392\uDFE7\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3B06\uA5A0\u05BF\uB475\u2480\uAF0C\u023F\uBFEE\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF537\uC95D\u0B91\uA874\u36B2\u2E4A\u814D\u9FF3\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC2A3\uC659\uC598\u3C56\u8833\u3558\u0155\uFFF0\uFFF4\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFF63\u6465\uBA7E\u379E\uC257\uF5E0\u008F\uBFF7\uFFF4\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u549D\u1EE0\u6E27\uDE02\u8885\u5155\u0055\uFFF8\uFFF3\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u007F\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u007F\u0000\u0000\u0000\u0001\u0000\u0000\u0000\uF454\u85F6\u4850\uDFEB\u0C26\u0144\u8024\uC004\uFFF3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u48B4\uAC84\uE20E\u6BC1\uA37A\u5A37\u4053\uA006\uFFF4\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u28BD\u1BF7\u46CC\uC724\u4EFD\uBD6E\u40E4\uE00C\uFFF4\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEA5C\uA485\u26AA\u569B\uE273\u19A3\u20F3\u900A\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3B9B\u8446\u7682\u5F69\u88EE\uE3E3\u21BB\uB00F\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u043A\u96D8\uD761\u14D9\u7991\uC4F8\u22DC\uD015\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7C40\u49A4\u135F\u661E\u1B6F\uC5E6\u2465\uF01C\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0353\uBC03\uBA0C\u9A31\u871E\u7898\u1333\u8812\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8F7E\u1532\uE9C3\u7AD1\uAD41\u296F\u9478\u9816\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3EDE\uC470\uB66E\uF105\u50EC\uFC3C\u9608\uA81B\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u169A\uD312\uF30C\uD6AE\u2797\uF883\u17ED\uB821\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC24A\uF4D4\uACF8\uE6E2\uE388\u2689\u1A2F\uC827\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5FB5\uF2A6\u3CD9\u28BB\u4C00\u8F57\u9CD4\uD82D\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1C46\uA747\u96F5\u224A\u5564\u3CB3\u9FE6\uE834\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7E80\u56C8\uB637\uD462\u3972\u3927\u236C\uF83C\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u00ED\u8825\u1287\u3FF5\uC7BB\u47FE\u13B7\u8422\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8A6B\u55F7\u679B\u1AB9\u323F\uA6A1\u55FA\u8C26\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0CB4\u6C60\uB7AC\u17E4\uA9CD\u3EE1\uD884\u942A\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u950E\u48E3\u09C8\uFD1A\uCF0D\u1787\u9B58\u9C2F\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u33B4\u9D0A\u2DDD\u318B\u21ED\u37BC\u9E7A\uA434\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD070\uC79F\u1E52\u9DD9\u0DBC\uA708\uE1EE\uAC39\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2EFD\uCE25\u1D99\u72DE\uF55A\u6D55\u65B9\uB43F\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u480D\uEF25\u1D62\uD7BD\u3F58\u92F1\u29DE\uBC45\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB59E\uF1EC\u1124\u7F92\u6227\u2086\u2E62\uC44B\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDF9E\u6D5C\uE1CD\u271E\uF03F\u1F22\u7348\uCC51\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA8CC\u5FAE\uCC8B\uFAD0\uA44E\u9835\uF894\uD457\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD4DF\u9D5C\u0ACB\uE57A\u6D6B\u958E\uBE4B\uDC5E\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF444\uD789\uB5A8\uC81B\u7B41\u215E\uC471\uE465\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u75F5\u4375\uEB40\u9B1B\u4A46\u4638\u0B09\uEC6D\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2D99\u4665\u5090\u7944\uAFEF\u0F0F\u9218\uF474\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2F15\uF53A\u1EBF\u94E5\uE6E7\u8739\u59A1\uFC7C\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEBBE\u5B13\u7F76\u8BBC\uCDA4\uDD36\u30D4\u8242\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u939C\u7390\u05EF\uF613\u7B6B\u5A61\u551A\u8646\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4B7B\u8AFD\u32A7\u3ABC\uD69F\u4159\u99A3\u8A4A\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9436\u8CB2\u6A59\u1759\u8426\u988D\uFE71\u8E4E\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u743C\u9A9D\u0BEE\u1C89\uFA1B\u669A\u8387\u9253\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u145D\uB543\uBD07\uEAAF\u85EC\uB251\u28E6\u9658\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4B17\u12D6\uBC41\u6517\u5280\u82B1\uEE91\u9A5C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD3A5\uD653\uA1DF\uDB94\u6E53\uDEEB\uD489\u9E61\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6080\u7ED3\u01CE\u2ADA\uD1A3\uCE61\uDAD1\uA266\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBB5D\u9EA7\u6C02\uD3B3\u648C\u58A7\u016B\uA66C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3828\u3240\u529F\u094C\u0538\u8580\u4858\uAA71\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA139\u48BB\u6762\uB6B6\u8DFB\u5CE0\uAF9B\uAE76\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u679A\u9C7A\u0C2A\u7BDD\uDB86\uE6EE\u3735\uB27C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA259\uE953\uB274\u23DE\u6935\uB190\u0724\uB47F\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9415\uFA85\uE343\uDAE7\u9FFA\u9755\uBF46\uB884\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7993\u5C71\u9BFF\u1775\uD5EB\u44FD\u97C5\uBC8A\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDACE\uE874\uE4DD\u52E7\uA070\uC35A\u90A2\uC090\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4D11\u277A\u71F8\uA889\uB30C\u1B6E\uA9E1\uC496\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2588\u0DF9\uE85F\u269D\uE587\u566D\uE382\uC89C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u377C\u22C3\u2554\u180D\u3A1A\u7DBD\u3D88\uCCA3\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5C05\u5EE8\u7092\u46DA\uE3A2\u9AF2\uB7F5\uD0A9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB453\uFAF7\u8CEA\u3796\u4BCF\uB7D6\u52CB\uD4B0\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA059\uDD38\uA4CF\u5DFB\u1954\uDE60\u0E0C\uD8B7\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA19B\u75D5\u1ABE\u4AE2\u361B\u18BA\uE9BB\uDCBD\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6FE5\u8A1E\u4FD9\uD3BD\uD576\u713F\uE5D8\uE0C4\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3AD3\uBFB9\u7D5E\u33CF\u7A57\uF27D\u0266\uE4CC\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8087\uA492\uC805\u2743\uFD7F\uA730\u3F68\uE8D3\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u55A5\u7954\uBEB9\u005D\u93BA\u9A49\u9CDF\uECDA\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFD63\u2AE6\u8085\uB6ED\uD412\uD6E7\u1ACD\uF0E2\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u06B3\uACB3\uCFF1\uF237\uBE0B\u685D\uB935\uF4E9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCE4C\u49CE\u6482\u0D81\uBFD9\u5A2E\u7818\uF8F1\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7FE9\u87AC\uD568\u176C\uBC98\uB80F\u5778\uFCF9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7A46\uED00\u417C\u662D\u8946\u46F3\uABAC\u8080\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* dint64_t _LOG_INV_2_2[]: 129 entries */

        /* for 0 <= i < 64, T1_2[i] is a 128-bit nearest approximation of 2^(i/64),
           with error bounded by 2^-128 (both absolutely and relatively).
           Table generated by output_T1_2() from the accompanying dint.sage file. */
        static dint64_t_table T1_2 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDEF5\uBD14\u6527\u7BE5\u0773\uBC03\uD1F3\u8164\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0BFF\u4652\u475B\u3E2A\uA1D7\uAC2B\u8698\u82CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1582\u13FD\u2ECA\u1AF9\u4046\uACDE\u28C3\u843A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC1B2\u2154\u5B8C\uC5C9\u7B14\uCC48\uC367\u85AA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA956\u7B52\u27C5\u3A17\u1010\u9E8D\u6196\u871F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7563\u98C6\uD76C\u5DF8\u8527\u92DA\u0E80\u8898\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C2\u2C36\uA1D9\u080C\uFD9A\u496E\uD575\u8A14\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3C90\u58A5\u6287\uFBE4\uD6E6\uEA8B\uC1E3\u8B95\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAD36\u8E41\uB496\uB4C7\uA9E5\u7E5B\uDF5B\u8D1A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD4C6\u8783\u144C\u2DC0\u53C0\u45CD\u398B\u8EA4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u87E2\u494E\u14A8\u7758\uB1DC\u1466\uDC43\u9031\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC9D8\uAE5A\uD8E0\u0FD6\uC336\uAB11\uD373\u91C3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4EE7\u9D92\u940E\uD339\uE92B\u13E6\u2B2F\u935A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDE54\u2551\uFAD1\u2E8A\u0961\uFEF7\uEFA8\u94F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u22C5\u3A9C\u9B68\u48EA\u5A00\u2018\u2D37\u9694\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF6F6\u2E42\u2318\u46AD\uA96F\u8DB8\uF051\u9837\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFCAF\u34B5\u86CB\uE430\uFA64\u20B7\u4593\u99E0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3F1F\uA3CC\u17A2\uA2A8\u5538\uD54E\u39B9\u9B8D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9B0B\u50E9\u4CF0\uDE49\uB750\u2CFF\uD9A7\u9D3E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFDD1\uEBB9\u1F09\uA091\u11AD\u91A1\u3260\u9EF5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD9A9\uDB0F\uC79E\u192D\u4FC2\uB971\u510F\uA0B0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDEA8\u80CF\u04EF\u9B7A\u6818\u0C49\u4303\uA270\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE1EF\u1781\uB483\u0D1D\u809E\u09E6\u15AE\uA435\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u701B\u1710\u7F62\u1CBD\u38EA\uB151\uD6A9\uA5FE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u72AF\u039F\uB4D5\u9EC5\u3569\uE965\u93B4\uA7CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFA73\u3531\u24EC\u541E\u0EF8\uEA7C\u5AB4\uA9A1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0079\u759E\u23B2\u6580\uD337\uA93E\u39B5\uAB7A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2EC4\uF59A\uA8C8\u4980\u4AC6\u42A1\u3EEA\uAD58\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5033\uCBB3\u101C\uDF26\u4374\u690A\u78AD\uAF3B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5D8E\u6D21\u37E9\u87D0\u258F\uD2AC\uF581\uB123\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u519C\u798A\u14DC\u3ECF\u2489\uA911\uC412\uB311\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBE9F\u754A\u89B3\u597D\u6484\uF9DE\uF333\uB504\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1A5A\uDD54\u5F0D\u0716\u7791\u28D1\u91E3\uB6FD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u65A2\u566B\u9778\u1B87\u9EE9\u62FB\uAF47\uB8FB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u838C\u4593\u19D2\u74D5\u45FB\u133E\u5AB2\uBAFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAF7A\u6D0F\u1FB6\uA881\u36BE\u580C\uA39F\uBD08\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB851\uCBF0\uD0AB\uE815\u1082\u7A73\u99B6\uBF17\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u87B5\uA500\u7D59\u7C45\u9456\u6670\u4CCA\uC12C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3A42\u28B8\u8561\u20EC\u6407\u2497\uCCDA\uC346\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9F37\u64DD\uD0C9\u3E2A\uDADD\u5506\u2A11\uC567\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u277E\u76C0\u2E39\uC13A\uB15C\uABB9\u74C8\uC78D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u697E\u0511\uF92A\u80E1\u27A2\u6E2F\uBD86\uC9B9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF6DD\u45EB\u7C8F\uF490\u7C5C\uF272\u14FE\uCBEC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC6ED\u95F2\u838F\uE235\u80E3\u1F84\u8C15\uCE24\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD502\u59A4\u5C65\uD6D4\u2594\uEF2B\u33DA\uD063\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4028\uC3DE\u8E57\u1224\uE45A\uF12A\u1D91\uD2A8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2C5B\uA626\uDEFF\u5921\uFA1F\uCFED\u5AAB\uD4F3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FDE\u902D\u8BB9\u39A6\u6AF4\uD69D\uFCCA\uD744\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2BAC\uA3E1\u3DEC\uFE87\uD7B5\u78AF\u15C2\uD99D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA64\u9E29\u0D5A\u3D84\u3755\uDAF2\uB797\uDBFB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6859\uE846\uA2D9\uDD07\u9123\u5E0E\uF482\uDE60\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u33CA\u8DD3\u9504\u0658\uE111\u2A94\uDEEC\uE0CC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0EED\u9598\uE907\u09BF\u5A51\uBE8A\u8972\uE33F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB0ED\u4EDB\u8F4A\u1E5E\u48A8\u7C83\u06E7\uE5B9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC7DE\uAC70\u90D0\u7917\uDC68\u3C4B\u6A50\uE839\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u54FB\u706E\u75B3\uD02D\u392E\uDD24\uC6E7\uEAC0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB12\uA64B\u2DB6\u600D\u2B84\uD994\u301E\uED4F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB913\u948D\u1CF6\u4656\uF5CB\uDCDA\uB99B\uEFE4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7A4B\uC8F4\u0A9C\uE898\uB139\u59FF\u773C\uF281\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0FC3\uED98\u0C7A\u7B9D\uCC2C\u2486\u7D15\uF525\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB6EB\uD60F\uD496\uFE90\u3BB8\u0AD1\uDF73\uF7D0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7FCD\u315D\uBB14\u7C25\u033A\u722A\uB2DB\uFA83\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEE03\u31E0\u3A59\u853F\uC174\uF486\u0C0C\uFD3E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* dint64_t T1_2[]: 64 entries */

        /* for 0 <= i < 64, T2_2[i] is a 128-bit nearest approximation of 2^(i/2^12),
           with error bounded by 2^-128 (both absolutely and relatively).
           Table generated by output_T2_2() from the accompanying dint.sage file. */
        static dint64_t_table T2_2 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCB93\uE549\u8B38\u1C71\u3B5D\u7FEE\u8BAF\u8005\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF2F0\uAE18\u54E2\u945E\u8FD0\u8202\u179C\u800B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5A07\u51C1\uD62D\u2B96\u3282\u08E7\uA3C7\u8010\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD008\u4D11\uDFE4\u3690\u7628\u1746\u302F\u8016\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u26F0\uD3E6\u986B\uE23A\uCB08\uAFCA\uBCD4\u801B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEB29\u888A\uADBC\u7BDB\uBEFB\uD51E\u49B7\u8021\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA2B7\u40D3\uBBFB\uB904\uFD69\u89EC\uD6D8\u8026\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB3CE\u6797\uE94A\uFF8C\u4F50\uD0E0\u6436\u802C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u96B6\u901D\uB772\uAD9D\u9B43\uACA3\uF1D2\u8031\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC683\uD7CF\u0BFF\u61CD\uE56A\u1FE1\u7FAC\u8037\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFD4\uB96A\u6F71\u4345\u4F85\u2D46\u0DC3\u803D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC3C6\uFBA9\u841A\u49FC\u18ED\uD77C\u9C17\u8042\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC85E\u6C45\uB54F\u86F7\u9E95\u212E\u2AAA\u8048\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE68\u1EFC\u1F7D\u6C9F\u5B0C\u0D09\uB97A\u804D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1F28\uEF1D\uB1CE\u171E\uE67D\u9DB7\u4887\u8053\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4AA2\u08EE\u89F6\u94D5\uF6B0\uD5E5\uD7D2\u8058\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2144\u472B\u8AB8\u2ED3\u5F0F\uB83F\u675B\u805E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF1A1\u378A\u2DE1\uB165\u10A1\u4770\uF722\u8063\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0CAD\uA039\u9233\uB4AD\u1A12\u8624\u8726\u8069\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1872\u66EB\uC5F9\uE54E\uA7AF\u7707\u1768\u806F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4AAB\uC11F\u4ECF\u4D20\u036B\u1CC7\uA7E8\u8074\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD1E4\u9BE2\uEF4D\u9BF3\u94DC\u7A0E\u38A5\u807A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5D13\u3058\uAB22\u7068\uE142\u918A\uC9A0\u807F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA66B\uC10E\u0A49\uA0CC\u8B83\u65E8\u5AD9\u8085\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2768\u830F\u9BF6\u8409\u5430\uF9D4\uEC4F\u808A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA8AB\uBC65\uB9CB\u3AA8\u1984\u4FFB\u7E04\u8090\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3947\u28BA\u8C09\uF7D8\uD765\u6B09\u0FF6\u8096\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3DB6\uBB70\u4F44\u4A8A\uA76A\u4DAD\uA226\u809B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB774\uDD96\uDC50\u6699\uC0D4\uFA93\u3493\u80A1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA2E0\u4CCF\u72ED\u6E04\u7897\u7469\uC73F\u80A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u51BA\uC72E\uC7E0\uBA2D\u4157\uBDDC\u5A28\u80AC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD20\uB6E6\u5719\u2533\uAB6C\uD999\uED4F\u80B1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6AA4\u1784\uFA74\u534D\u64DF\uCA4F\u80B4\u80B7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6CCC\uD533\uC5C2\uFC41\u3970\u92AB\u1457\u80BD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FDE\uED8F\u28BA\u34DC\u1297\u355B\uA838\u80C2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u48C1\uA035\u575E\uB880\uF77F\uB50C\u3C56\u80C8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8C71\u0442\uF987\u32C1\u0D11\u146F\uD0B3\u80CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5372\u5EB9\u222A\u890E\u95EC\u562F\u654D\u80D3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD59B\u9CA9\u8EFD\u2462\uF26E\u7CFC\uFA25\u80D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7FB1\u5AD5\u310F\u3B13\uA0AF\u8B85\u8F3B\u80DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6564\uEB61\uFEFA\u1A9D\u3C87\u8478\u248F\u80E4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBF98\uD109\u1151\u718D\u7F8C\u6A83\uBA21\u80E9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF04C\u2E25\u09DA\u9967\u4116\u4056\u4FF1\u80EF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6B0B\uACAA\uC640\uE0AD\u763E\u089F\uE5FF\u80F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1283\u6B34\u5EDC\uD4EB\u31E1\uC60E\u7C4A\u80FA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u19E3\u8207\u7223\u8CCD\uA4A0\u7B51\u12D4\u8100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4292\uB9CA\uBD6E\uF24E\u1CE1\u2B19\uA99C\u8105\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6550\u14A6\u03AB\u0CEF\u06D4\uD814\u40A1\u810B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9822\uD151\u4297\u4BF9\uEC6D\u84F1\uD7E5\u8110\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF15E\u966C\u372F\uD0D8\u756D\u3462\u6F67\u8116\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE2EC\u7B7B\u31DB\uB979\u6760\uE915\u0726\u811C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7048\uAB9C\u3B0E\u6ABD\uA59D\uA5BA\u9F24\u8121\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u151A\u6508\u88E9\uDAF8\u3148\u6D02\u3760\u8127\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u122E\u1F46\u4682\uDC80\u2956\u419C\uCFDA\u812C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u027F\uA8D9\uAD73\u6846\uCA8B\u2638\u6892\u8132\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1287\u1413\u724F\uE885\u6F7B\u1D88\u0188\u8138\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF895\u519D\u8490\u8376\u9090\u2A3B\u9ABC\u813D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDE18\u5E25\u22B4\u661B\uC405\u4F02\u342E\u8143\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC6EE\uEF78\u430F\u0F11\uBDEC\u8E8E\uCDDE\u8148\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uADC4\u944E\u5205\u9977\u502C\uEB90\u67CC\u814E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8261\u40D1\u463A\u07DE\u6A87\u68B8\u01F9\u8154\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7960\u48DF\u0B67\u8F4A\u1A94\u08B8\u9C64\u8159\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAB9F\uCFE5\u4468\uE240\u8BC8\uCE40\u370C\u815F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* dint64_t T2_2[]: 64 entries */

        /* The following is a degree-9 polynomial generated by Sollya, with zero
           constant coefficient, which approximates log(1+z) for |z| < 0.0001221,
           see sollya/approximations_r2.sollya.
           The coefficients of largest degree are first.
           The relative error is bounded by 2^-128.316.0
           Table generated by output_P2() in the accompanying dint.sage file.
        */
        static dint64_t_table P_2 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u560E\uA09E\u3954\uE38E\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD767\u9D09\u0039\u8000\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8676\u4924\u2492\u9249\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9FDD\uAAAA\uAAAA\uAAAA\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3B8D\u0EF9\uC5FE\uCCCD\uCCCC\uCCCC\uCCCC\uCCCC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u60D8\u35B9\u6001\u0000\u0000\u0000\u0000\u8000\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u7B5E\uAAA7\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u33CA\uFFFE\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* dint64_t P_2[]: 9 entries */

        /* The following is a degree-7 polynomial generated by Sollya,
           which approximates exp(z) for |z| < 0.00016923,
           see sollya/approximations_r2.sollya.
           The coefficients of largest degree are first.
           The relative error is bounded by 2^-122.415.0
           Table generated by output_Q2() in the accompanying dint.sage file.
        */
        static dint64_t_table Q_2 => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u6862\u9841\u00CD\uD00D\uFFF3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6A54\u3214\u60B9\uB60B\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8897\u8888\u8888\u8888\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAAA3\uAAAA\uAAAA\uAAAA\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u76AE\u1E07\uAA6A\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCD29\u06F3\u000C\u0000\u0000\u0000\u0000\u8000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0088\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFD0\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* dint64_t Q_2[]: 8 entries */

        /* ==== qint.h ==== */

        /*
          This file contains type definition and functions to manipulate the qint64_t
          data type used in the third iteration of Ziv's method. It is composed of four
          ulong values for the mantissa and the exponent is represented by a signed
          long value.
        */

        // PP? #ifndef QINT_H
        // PP? #define QINT_H

        /*
          Type definition
        */

        // PP? #if __BYTE_ORDER__ == __ORDER_LITTLE_ENDIAN__
        // PP? #else (the #if above was taken)

        // Add two 128-bit integers and return 1 if a carry occured
        static int addu128 (UInt128 a, UInt128 b, out UInt128 r) {
          r = a + b;
          // Return the carry
          return r < a ? 1 : 0;
        }

        // Subtract two 128-bit integers and return 1 if a borrow occured
        static int subu128 (UInt128 a, UInt128 b, out UInt128 r) {
          r = a - b;
          // Return the borrow
          return r > a ? 1 : 0;
        }

        // PP? #if __BYTE_ORDER__ == __ORDER_LITTLE_ENDIAN__
        // the C's union qint64_t: ll, lh, hl, hh, ex and sgn, and rl and rh the u128s of ll and lh and of hl and hh
        struct qint64_t
        {
            public ulong ll;
            public ulong lh;
            public ulong hl;
            public ulong hh;
            public long ex;
            public ulong sgn;
            public UInt128 rl { get => U128(ll, lh); set { ll = (ulong)value; lh = (ulong)(value >> 64); } }
            public UInt128 rh { get => U128(hl, hh); set { hl = (ulong)value; hh = (ulong)(value >> 64); } }
            public long _ex { get => ex; set => ex = value; }
            public ulong _sgn { get => sgn; set => sgn = value; }
        }

        // a C table of qint64_t: 6 words of the string an entry
        unsafe readonly struct qint64_t_table
        {
            readonly byte* _bits;

            public qint64_t_table(byte* bits) { _bits = bits; }

            public qint64_t this[int i] => new qint64_t { ll = CoreMathTables.Bits64(_bits, 6 * i + 0), lh = CoreMathTables.Bits64(_bits, 6 * i + 1), hl = CoreMathTables.Bits64(_bits, 6 * i + 2), hh = CoreMathTables.Bits64(_bits, 6 * i + 3), ex = (long)CoreMathTables.Bits64(_bits, 6 * i + 4), sgn = CoreMathTables.Bits64(_bits, 6 * i + 5) };

            public qint64_t this[uint i] => this[(int)i];

            public qint64_t this[long i] => this[(int)i];

            public qint64_t this[ulong i] => this[(int)i];
        }
        // PP? #else (the #if above was taken)

        /*
          Constants
        */

        // this encodes 1 (exact)
        static qint64_t ONE_Q => new qint64_t {hh = 0x8000000000000000,
                                       hl = 0x0,
                                       lh = 0x0,
                                       ll = 0x0,
                                       ex = 0,
                                       sgn = 0x0};

        // this encodes -1 (exact)
        static qint64_t M_ONE_Q => new qint64_t {hh = 0x8000000000000000,
                                         hl = 0x0,
                                         lh = 0x0,
                                         ll = 0x0,
                                         ex = 0,
                                         sgn = 0x1};

        // LOG2_Q approximates log(2), with absolute error < 2^-256.14
        static qint64_t LOG2_Q => new qint64_t {hh = 0xb17217f7d1cf79ab,
                                        hl = 0xc9e3b39803f2f6af,
                                        lh = 0x40f343267298b62d,
                                        ll = 0x8a0d175b8baafa2b,
                                        ex = -1,
                                        sgn = 0x0};

        // LOG2_INV_Q approximates 2^12/log(2), with absolute error < 2^-52.96
        static qint64_t LOG2_INV_Q => new qint64_t {hh = 0xb8aa3b295c17f0bc,
                                            hl = 0x0,
                                            lh = 0x0,
                                            ll = 0x0,
                                            ex = 12,
                                            sgn = 0x0};

        // this encodes 0 (exact)
        static qint64_t ZERO_Q => new qint64_t {
            hh = 0x0, hl = 0x0, lh = 0x0, ll = 0x0, ex = 0, sgn = 0x0};

        /*
          Base functions
        */

        // Copy a qint64_t value
        static void cp_qint (ref qint64_t r, in qint64_t a) {
          r.ex = a.ex;
          r.rh = a.rh;
          r.rl = a.rl;
          r.sgn = a.sgn;
        }

        /* Compare the absolute values of a and b:
           return +1 if |a| > |b|, 0 if |a| = |b|, -1 if |a| < |b| */
        static sbyte cmp_qint(in qint64_t a, in qint64_t b) {
          return (sbyte)(cmp(a.ex, b.ex) != 0 ? cmp(a.ex, b.ex)
            : cmpu128(a.rh, b.rh) != 0 ? cmpu128(a.rh, b.rh)
            : cmpu128(a.rl, b.rl));
        }

        /* same as cmp_qint, but only compare the upper 2 limbs */
        static sbyte cmp_qint_22(in qint64_t a, in qint64_t b) {
          return (sbyte)(cmp(a.ex, b.ex) != 0 ? cmp(a.ex, b.ex)
            : cmpu128(a.rh, b.rh));
        }

        /* Add two qint64_t values, with error bounded by 2 ulps (ulp_256).
           If Sterbenz theorem applies, i.e., a and b are of opposite signs
           with |a|/2 <= |b| <= |a|, then the operation is exact. */
        static void
        add_qint (ref qint64_t r, in qint64_t a, in qint64_t b) {
          if (a.rh == 0 && a.rl == 0) {
            cp_qint (ref r, b); // exact
            return;
          }

            if (b.rh == 0 && b.rl == 0) {
            cp_qint (ref r, a); // exact
            return;
          }

          /* compare the absolute values of a and b */
          switch (cmp_qint (a, b)) {
          case 0: /* |a| = |b| */
            if ((a.sgn ^ b.sgn) != 0) { /* signs differ */
              cp_qint (ref r, ZERO_Q); // exact
              return;
            }

            cp_qint (ref r, a);
            r.ex++; // exact
            return;

          case -1: /* |a| < |b| */
            add_qint (ref r, b, a);
            return;
          }

          // From now on, |A| > |B|

          UInt128 ah = a.rh, al = a.rl, bh = b.rh, bl = b.rl;

          long m_ex = a.ex;
          long k = a.ex - b.ex;

          if (k > 0) {
            if (k >= 128) {
              bl = (k < 256) ? bh >> (int)(k - 128) : 0;
              bh = 0;
            } else { /* 1 <= k <= 127 */
              bl = (bl >> (int)k) | (bh << (int)(128 - k));
              bh = bh >> (int)k;
            }
          }

          /* now we have to add (ah,al) + (bh,bl), with error <= 1 ulp
             corresponding to the ignored part of (bh,bl) */

          byte sgn = (byte)a.sgn;
          ulong ex;
          UInt128 ch, cl;

          r.ex = m_ex;

          if ((a.sgn ^ b.sgn) != 0) { // subtraction case
            /* a and b have different signs: C = A + (-B) */
            ch = ah - bh;

            if (subu128 (al, bl, out cl) != 0)
              ch --;
            /* we cannot have C=0 since |A| > |B| */
            ulong chh = (ulong)(ch >> 64), clh = (ulong)(cl >> 64);
            ex =
              (ulong)(chh != 0 ? __builtin_clzll(chh)
              : 64 + (ch != 0 ? __builtin_clzll((ulong)ch)
                      : 64 + (clh != 0 ? __builtin_clzll(clh)
                              : 64 + __builtin_clzll((ulong)cl))));
            /* ex < 256 since |A| > |B| */

            /* If ex=0 or ex=1, the rounding error is bounded by 2 ulps. */
            if (ex > 0)
              {
                /* shift A by ex bits to the left, and B by ex-k bits to the left */
                if (ex >= 128)
                  {
                    ah = al << (int)(ex - 128);
                    al = 0;
                  }
                else /* 1 <= ex < 128 */
                  {
                    ah = (ah << (int)ex) | (al >> (int)(128 - ex));
                    al = al << (int)ex;
                  }
                int sh = (int)((long)ex - k);
                bh = b.rh;
                bl = b.rl;
                if (sh >= 0) {
                  if (sh >= 128) {
                    bh = bl << (sh - 128);
                    bl = 0;
                  }
                  else if (sh > 0) { /* 1 <= sh < 128 */
                    bh = (bh << sh) | (bl >> (128 - sh));
                    bl = bl << sh;
                  }
                }
                else { /* sh < 0: shift b by -sh bits to the right */
                  int j = -sh;
                  if (j >= 128) {
                    bl = bh >> (j - 128);
                    bh = 0;
                  }
                  else { /* 0 < j < 128 (j cannot be 0 since sh < 0) */
                    bl = (bh << (128 - j)) | (bl >> j);
                    bh = bh >> j;
                  }
                }
                r.ex -= (long)ex;
                ch = ah - bh;

                if (subu128 (al, bl, out cl) != 0)
                  ch --;
                /* we cannot have C=0 since |A| > |B| */
                chh = (ulong)(ch >> 64);
                clh = (ulong)(cl >> 64);
                ex =
                  (ulong)(chh != 0 ? __builtin_clzll(chh)
                  : 64 + (ch != 0 ? __builtin_clzll((ulong)ch)
                          : 64 + (clh != 0 ? __builtin_clzll(clh)
                                  : 64 + __builtin_clzll((ulong)cl))));
              }
            if (ex != 0) {
              ch = (ch << (int)ex) | (cl >> (int)(128 - ex));
              cl = cl << (int)ex;
            }
            r.ex -= (long)ex;
            /* We distinguish three cases according to the first value of ex:
               If ex=0, the error is bounded by 1 ulp (ignored part of B).
               If ex=1, the error is bounded by 2 ulps (ignored part of B
                 multiplied by 2).
               In the case ex>1, the error is bounded by 1 ulp (truncated part of B),
               which might be multiplied by 2 if the final value of ex is 1.0
            */
          } else { // addition case
            int cy = addu128 (ah, bh, out ch); // the C's char

            if (addu128 (al, bl, out cl) != 0)
              cy += ++ch == 0 ? 1 : 0;

            /* 0 <= cy <= 1 */

            if (cy != 0) { // carry in the 256-bit addition
              cl = (ch << 127) | (cl >> 1);
              ch = ((UInt128)1 << 127) | (ch >> 1);
              r.ex ++;
            }
            /* In the addition case, the rounding error is bounded by 1 ulp. */
          }

          r.sgn = sgn;
          r.rh = ch;
          r.rl = cl;
        }

        /* same as add_qint, but only considers the upper 2 limbs of a and b,
           with rounding error < 2 ulps(128) */
        static void
        add_qint_22 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          if (a.rh == 0) {
            cp_qint (ref r, b); // exact
            return;
          }

            if (b.rh == 0) {
            cp_qint (ref r, a); // exact
            return;
          }

          /* compare the absolute values of a and b */
          switch (cmp_qint_22 (a, b)) {
          case 0: /* |a| = |b| */
            if ((a.sgn ^ b.sgn) != 0) { /* signs differ */
              cp_qint (ref r, ZERO_Q); // exact
              return;
            }

            cp_qint (ref r, a);
            r.ex++; // exact
            return;

          case -1: /* |a| < |b| */
            add_qint_22 (ref r, b, a);
            return;
          }

          // From now on, |A| > |B|

          UInt128 ah = a.rh, bh = b.rh;

          long m_ex = a.ex;
          ulong k = (ulong)(a.ex - b.ex);

          if (k > 0)
            bh = (k >= 128) ? 0 : bh >> (int)k;

          /* now we have to add ah + bh, with error <= 1 ulp
             corresponding to the ignored part of bh */

          byte sgn = (byte)a.sgn;
          ulong ex;
          UInt128 ch;

          r.ex = m_ex;

          if ((a.sgn ^ b.sgn) != 0) { // subtraction case
            /* a and b have different signs: C = A + (-B) */
            ch = ah - bh;

            /* we cannot have ch=0 since |A| > |B| */
            ulong chh = (ulong)(ch >> 64);
            ex = (ulong)(chh != 0 ? __builtin_clzll(chh) : 64 + __builtin_clzll((ulong)ch));

            /* ex < 128 since |A| > |B| */

            if (ex > 0)
              {
                /* shift A and B by ex bits to the left */
                ah = ah << (int)ex;
                /* for B, we have to shift by k bits to the right and ex to the left */
                if (ex >= k)
                  bh = b.rh << (int)(ex - k); // since ex < 128, the shift is well defined
                else
                  bh = b.rh >> (int)(k - ex);
                /* since k < 128 (otherwise bh=0 and ch=ah thus ex=0), this shift is
                   also well defined */
                r.ex -= (long)ex;
                ch = ah - bh;

                /* we cannot have C=0 since |A| > |B| */
                chh = (ulong)(ch >> 64);
                ex = (ulong)(chh != 0 ? __builtin_clzll(chh) : 64 + __builtin_clzll((ulong)ch));
                /* rounding error is bounded by 1 ulp(128) */
              }
            ch = ch << (int)ex;
            /* if ex=1, the rounding error is multiplied by 2, thus < 2 ulp(128) */
            r.ex -= (long)ex;
          } else { // addition case
            int cy = addu128 (ah, bh, out ch); // the C's char

            if (cy != 0) { // carry in the 128-bit addition
              ch = ((UInt128) 1 << 127) | (ch >> 1);
              r.ex ++;
            }
            /* In the addition case, the rounding error is bounded by 1 ulp(128) */
          }

          r.sgn = sgn;
          r.rh = ch;
          r.rl = 0;
        }

        // Multiply two dint64_t numbers, with error < 14 ulps
        static void
        mul_qint (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);

          UInt128 r32 = (UInt128)(a.hh) * (UInt128)(b.hl);
          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);

          UInt128 r31 = (UInt128)(a.hh) * (UInt128)(b.lh);
          UInt128 r13 = (UInt128)(a.lh) * (UInt128)(b.hh);
          UInt128 r22 = (UInt128)(a.hl) * (UInt128)(b.hl);

          UInt128 r30 = (UInt128)(a.hh) * (UInt128)(b.ll);
          UInt128 r03 = (UInt128)(a.ll) * (UInt128)(b.hh);
          UInt128 r21 = (UInt128)(a.hl) * (UInt128)(b.lh);
          UInt128 r12 = (UInt128)(a.lh) * (UInt128)(b.hl);

          UInt128 t6, t5, t4, t3;
          UInt128 c5, c4;

          t3 = (r12 >> 64) + (r21 >> 64) + (r03 >> 64) + (r30 >> 64);
          /* no overflow since each term is < 2^64, thus the sum < 2^66 */

          /* t3 is the sum of the terms of "degree" 3 divided by 2^64 */

          c4 = (UInt128)addu128 (r22, t3, out t4);
          c4 += (UInt128)addu128 (r13, t4, out t4);
          c4 += (UInt128)addu128 (r31, t4, out t4);

          /* (c4:1,t4:128) is the sum of the terms of "degree" 3 and 4 */

          c5 = (UInt128)addu128 (r23, t4 >> 64, out t5);
          c5 += (UInt128)addu128 (r32, t5, out t5);

          /* (c5:1,t5:128,low(t4):64) is the sum of the terms of "degree" 3 to 5 */

          t6 = r33 + ((c5 << 64) | (t5 >> 64)) + c4;

          /* (t6:128,low(t5):64,low(t4):64) is the sum of the terms of "degree" 3-6 */

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
             The approximated sum is:
             t6 (128 bits) + low(t5) (64 bits) + low(t4) (64 bits) + low(t3) (64 bits)
             with error bounded by:
             * 3*(B-1)^2/B^2 ulp for the neglected terms of "degree" 2: r20 + r11 + r02
             * 2*(B-1)^2/B^3 ulp for the neglected terms of "degree" 1: r10 + r01
             * 1*(B-1)^2/B^4 ulp for the neglected term of "degree" 0: r00
             * 1 ulp for each of the neglected low parts of r12, r21, r03 and r30
               thus 4 ulps in total
             The sum of the first three terms is less than 3, thus bounded by 3 ulps.
             This yields an error bound of 7 ulps so far.
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          t5 = (t5 << 64) | (t4 & (UInt128) 0xffffffffffffffff);
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
            /* the previous rounding error is multiplied by 2, thus < 14 ulps now */
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
            /* error < 7 ulps */
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the upper 3 limbs from a and b,
           and with error < 6 ulps */
        static void
        mul_qint_33 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);

          UInt128 r32 = (UInt128)(a.hh) * (UInt128)(b.hl);
          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);

          UInt128 r31 = (UInt128)(a.hh) * (UInt128)(b.lh);
          UInt128 r13 = (UInt128)(a.lh) * (UInt128)(b.hh);
          UInt128 r22 = (UInt128)(a.hl) * (UInt128)(b.hl);

          UInt128 r21 = (UInt128)(a.hl) * (UInt128)(b.lh);
          UInt128 r12 = (UInt128)(a.lh) * (UInt128)(b.hl);

          UInt128 t6, t5, t4, t3;
          UInt128 c5, c4;

          t3 = (r12 >> 64) + (r21 >> 64);
          /* no overflow since each term is < 2^64, thus the sum < 2*2^64 */

          /* t3 is the sum of the terms of "degree" 3 divided by 2^64 */

          c4 = (UInt128)addu128 (r22, t3, out t4);
          c4 += (UInt128)addu128 (r13, t4, out t4);
          c4 += (UInt128)addu128 (r31, t4, out t4);

          /* (c4:1,t4:128) is the sum of the terms of "degree" 3 and 4 */

          c5 = (UInt128)addu128 (r23, t4 >> 64, out t5);
          c5 += (UInt128)addu128 (r32, t5, out t5);

          /* (c5:1,t5:128,low(t4):64) is the sum of the terms of "degree" 3 to 5 */

          t6 = r33 + ((c5 << 64) | (t5 >> 64)) + c4;

          /* (t6:128,low(t5):64,low(t4):64) is the sum of the terms of "degree" 3-6 */

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
             The approximated sum is:
             t6 (128 bits) + low(t5) (64 bits) + low(t4) (64 bits) + low(t3) (64 bits)
             with error bounded by:
             * 1 ulp for the neglected term of "degree" 2: r11
             * 1 ulp for each of the neglected low parts of r12, r21
               thus 2 ulps in total
             This yields an error bound of 3 ulps so far.
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          t5 = (t5 << 64) | (t4 & (UInt128) 0xffffffffffffffff);
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
            /* the previous rounding error is multiplied by 2, thus < 6 ulps now */
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
            /* error < 3 ulps */
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the upper limb from b,
           and with error < 2 ulps */
        static void
        mul_qint_41 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);

          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);

          UInt128 r13 = (UInt128)(a.lh) * (UInt128)(b.hh);

          UInt128 r03 = (UInt128)(a.ll) * (UInt128)(b.hh);

          UInt128 t6, t5, t4, t3;
          UInt128 c5, c4;

          t3 = r03 >> 64;

          /* t3 is the term of "degree" 3 divided by 2^64 */

          c4 = (UInt128)addu128 (r13, t3, out t4);

          /* (c4:1,t4:128) is the sum of the terms of "degree" 3 and 4 */

          c5 = (UInt128)addu128 (r23, t4 >> 64, out t5);

          /* (c5:1,t5:128,low(t4):64) is the sum of the terms of "degree" 3 to 5 */

          t6 = r33 + ((c5 << 64) | (t5 >> 64)) + c4;

          /* (t6:128,low(t5):64,low(t4):64) is the sum of the terms of "degree" 3-6 */

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
             The approximated sum is:
             t6 (128 bits) + low(t5) (64 bits) + low(t4) (64 bits) + low(t3) (64 bits)
             with error bounded by 1 ulp for the neglected low part of r03.
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          t5 = (t5 << 64) | (t4 & (UInt128) 0xffffffffffffffff);
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
            /* the previous rounding error is multiplied by 2, thus < 2 ulps now */
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
            /* error < 1 ulp */
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the 3 upper limbs from a,
           and the upper limb from b, with no error (exact product) */
        static void
        mul_qint_31 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);
          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);
          UInt128 r13 = (UInt128)(a.lh) * (UInt128)(b.hh);

          UInt128 t6, t5, t4;
          UInt128 c5;

          t4 = r13;

          /* t4 is the only term of "degree" 4 */

          c5 = (UInt128)addu128 (r23, t4 >> 64, out t5);

          /* (c5:1,t5:128,low(t4):64) is the sum of the terms of "degree" 4 to 5 */

          t6 = r33 + ((c5 << 64) | (t5 >> 64));

          /* (t6:128,low(t5):64,low(t4):64) is the sum of the terms of "degree" 4-6 */

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
             The approximated sum is:
             t6 (128 bits) + low(t5) (64 bits) + low(t4) (64 bits)
             with no error.
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          t5 = (t5 << 64) | (t4 & (UInt128) 0xffffffffffffffff);
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
            /* the previous rounding error is multiplied by 2, thus < 2 ulps now */
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
            /* error < 1 ulp */
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the 2 upper limbs from a and b,
           with no error (exact product) */
        static void
        mul_qint_22 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);

          UInt128 r32 = (UInt128)(a.hh) * (UInt128)(b.hl);
          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);

          UInt128 r22 = (UInt128)(a.hl) * (UInt128)(b.hl);

          UInt128 t6, t5, t4;
          UInt128 c5;

          t4 = r22;

          c5 = (UInt128)addu128 (r23, t4 >> 64, out t5);
          c5 += (UInt128)addu128 (r32, t5, out t5);

          /* (c5:1,t5:128,low(t4):64) is the sum of the terms of "degree" 3 to 5 */

          t6 = r33 + ((c5 << 64) | (t5 >> 64));

          /* (t6:128,low(t5):64,low(t4):64) is the sum of the terms of "degree" 3-6 */

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
             The exact sum is:
             t6 (128 bits) + low(t5) (64 bits) + low(t4) (64 bits)
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          t5 = (t5 << 64) | (t4 & (UInt128) 0xffffffffffffffff);
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the 2 upper limbs from a, and the
           upper limb of b, with no error (exact product) */
        static void
        mul_qint_21 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 r33 = (UInt128)(a.hh) * (UInt128)(b.hh);
          UInt128 r23 = (UInt128)(a.hl) * (UInt128)(b.hh);

          UInt128 t6 = r33 + (r23 >> 64);

          /* No carry can happen since the full product of the significands is
             bounded by 2^512.0
          */

          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          UInt128 t5 = r23 << 64;
          if (ex != 0) { /* ex=1 */
            r.rh = (t6 << 1) | (t5 >> 127);
            r.rl = t5 << 1;
          }
          else { /* ex=0 */
            r.rh = t6;
            r.rl = t5;
          }

          r.ex = a.ex + b.ex + 1 - (long)ex;

          r.sgn = a.sgn ^ b.sgn;
        }

        /* same as mul_qint, but considering only the upper limb from a and b,
           with no error (exact product) */
        static void
        mul_qint_11 (ref qint64_t r, in qint64_t a, in qint64_t b) {
          UInt128 t6 = (UInt128)(a.hh) * (UInt128)(b.hh);
          ulong ex = (t6 >> 127) == 0 ? 1UL : 0UL;

          /* ex can be 0 or 1 */

          r.rh = t6 << (int)ex;
          r.rl = 0;
          r.ex = a.ex + b.ex + 1 - (long)ex;
          r.sgn = a.sgn ^ b.sgn;
        }

        // Multiply an integer with a qint64_t variable, with error < 2 ulps
        static void mul_qint_2 (ref qint64_t r, long b, in qint64_t a) {
          if (b == 0) {
            cp_qint (ref r, ZERO_Q); // exact
            return;
          }

          ulong c = (ulong)(b < 0 ? -b : b);
          if (c == 1) {
            cp_qint (ref r, a); // exact
            r.sgn = (b < 0 ? 1UL : 0UL) ^ a.sgn;

            return;
          }

          r.sgn = (b < 0 ? 1UL : 0UL) ^ a.sgn;
          r.ex = a.ex + 64;

          /* scale c so that 2^63 <= c < 2^64 */
          int k = __builtin_clzll (c);
          c = c << k;
          r.ex -= k;

          UInt128 t3 = (UInt128) a.hh * (UInt128) c;
          UInt128 t2 = (UInt128) a.hl * (UInt128) c;
          UInt128 t1 = (UInt128) a.lh * (UInt128) c;
          UInt128 t0 = (UInt128) a.ll * (UInt128) c;

          UInt128 cy;
          UInt128 t = t0 >> 64;

          /* t:64 is the term of degree 0 (divided by 2^64) */

          cy = (UInt128)addu128 (t, t1, out t1);
          /* (cy:1,t1:128) is the sum of the terms of degree 0 and 1 */

          t = ((UInt128) cy << 64) | (t1 >> 64);
          cy = (UInt128)addu128 (t, t2, out t2);
          /* (cy:1,t2:128,low(t1):64) is the sum of the terms of degree 0 to 2 */

          t3 += (((UInt128) cy << 64) | (t2 >> 64));
          /* (t3,low(t2):64,low(t1):64) is the sum of the terms of degree 0 to 3 */

          uint ex = (uint)__builtin_clzll ((ulong)(t3 >> 64));

          t2 = (t2 << 64) | (t1 & (UInt128) 0xffffffffffffffff);

          /* ex is 0 or 1 because a and c are normalized (2^63 <= a.hh, c < 2^64) */

          /* we only ignore the low part of t0 which contributes less than 1 ulp */

          if (ex != 0)
            {
              r.rh = (t3 << 1) | (t2 >> 127);
              r.rl = t2 << 1;
              /* the error is scaled by 2, thus less than 2 ulps */
              r.ex --;
            }
          else
            {
              r.rh = t3;
              r.rl = t2;
              /* error less than 1 ulp in that case */
            }
        }

        // Prints a qint64_t value for debugging purposes
        // (the C's print_qint, a debugging printer, is not here)
        /*
          Approximation tables
        */

        /* For 90 <= i <= 181, _INVERSE_3_1[i-90] is an approximation of the inverse
           of x for i/2^7 <= x < (i+1)/2^7, where an entry (hh,hl,lh,ll,ex,sgn)
           represents (-1)^sgn*(hh+hl/2^64+lh/2^128+ll/2^192)*2^(ex-63)
           (the binary point is after the most significant bit of hh).
           For i=127 and i=128, we force _INVERSE_3_1[i-90]=1.0
           If was generated with output_inverse_3_1(7,9,90,181) from the
           accompanying file qint.sage.
           There is no rounding error here, the only approximation error is in
           _LOG_INV_3_1[]. */
        static qint64_t_table _INVERSE_3_1 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB500\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAF00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAD80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAB80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA800\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA680\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9E80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9D00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9B80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9A00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9880\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9700\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9580\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9300\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E00\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8C80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8B80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8A80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8900\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8800\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8700\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8580\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8480\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8380\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8280\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8180\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF900\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF380\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF200\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEC80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE900\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE600\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE480\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE300\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE100\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDF80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDC80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD700\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD400\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD280\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD180\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCD80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCC00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCB00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC700\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC600\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC500\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC380\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC280\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC180\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBF00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBD00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBC00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBA80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB980\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB880\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB780\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB680\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB480\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* qint64_t _INVERSE_3_1[]: 92 entries */

        /* For 8128 <= j <= 8256, _INVERSE_3_2[j-8128] is an approximation of the
           inverse of j/2^13, where an entry (hh,hl,lh,ll,ex,sgn) represents
           (-1)^sgn*(hh+hl/2^64+lh/2^128+ll/2^192)*2^(ex-63)
           (the binary point is after the most significant bit of hh).
           For j=8191 and j=8192, we force _INVERSE_3_2[j-8128]=1.0
           If was generated with output_inverse_3_2(6,14,8128,8256,7,62) from the
           accompanying file qint.sage.
           There is no rounding error here, the only approximation error is in
           _LOG_INV_3_2[]. */
        static qint64_t_table _INVERSE_3_2 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80FC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80F0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80EC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80E0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80DC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80D0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80CC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80C0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80BC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80B0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80AC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80A0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u809C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8098\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8094\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8090\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u808C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8088\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8084\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u807C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8078\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8074\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8070\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u806C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8068\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8064\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8060\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u805C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8058\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8054\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8050\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u804C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8048\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8044\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8040\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u803C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8038\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8034\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8030\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u802C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8028\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8024\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8020\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u801C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8018\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8014\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8010\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u800C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8008\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFF4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFEC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFE4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFDC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFD4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFCC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFC4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFBC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFB4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFAC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFFA4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF9C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF94\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF8C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF84\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF7C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF74\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF6C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF64\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF5C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF54\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF4C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF44\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF3C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF34\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF2C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF24\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF1C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF14\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF0C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF04\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEFC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEF4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEEC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEE4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEDC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFED4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFECC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEC4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEBC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEB4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEAC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEA4\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE9C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE98\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE90\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE88\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE80\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE78\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE70\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE68\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE60\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE58\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE50\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE48\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE40\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE38\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE30\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE28\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE20\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE18\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE10\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE08\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE00\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* qint64_t _INVERSE_3_2[]: 129 entries */

        /* For 90 <= i <= 181, _LOG_INV_3_1[i-90] is an approximation of
           -log(_INVERSE_3_1[i-90]), where an entry (hh,hl,lh,ll,ex,sgn) represents
           (-1)^sgn*(hh+hl/2^64+lh/2^128+ll/2^192)*2^(ex-63)
           (the binary point is after the most significant bit of hh).
           If was generated with output_log_inv_3_1(7,9,90,181) from the
           accompanying file qint.sage.
           The approximation error is bounded by 2^-258 (absolute) and 2^-256 (rel). */
        static qint64_t_table _LOG_INV_3_1 => new qint64_t_table(Intrinsics.ConstantData("\u8305\uA256\u679E\u1646\u5A80\uBFA2\uEE92\u362A\u7391\u0E51\u1530\u7AF9\uA97B\uCE3C\u1795\uB164\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uEAC9\uF109\u2D55\u628F\uC050\u7EF7\u6632\u7068\u01F1\uC17A\u506C\uD5B6\u62A4\u2AD3\uB8BA\uABB3\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u47EF\uB6C8\uD0F0\uD6CA\uA7EA\uA5E0\u0CE7\uA68B\u3D72\uEC32\u4FB7\u64CA\u06DA\uBBC5\uFCAB\uA5F2\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC488\u32EA\uD92B\uE440\u41A9\u345B\uB3B2\u304F\u0AC8\u3253\uEFA6\u6093\u1DE8\u353F\u8434\uA021\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3333\u38E3\u2C31\u98D1\uA14E\uFCDF\u5E91\u82B7\u790D\u0865\u9FBA\uA758\uD792\uFEC2\u3315\u9BB9\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uEA9F\uF718\u4AB7\u758E\u1D07\uAE1E\uA3F2\uBA0E\uD6B1\uA577\u4F5A\u2940\u24ED\uC4E9\u81D5\u95C9\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uBF20\uF76C\uA5FF\uC4EC\uCE8F\u0EC5\u6F4F\u355A\u7A5D\uEA19\uED3A\u1429\u2D12\u7BCB\u0FDE\u914A\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1E2F\u2B28\uB873\u8791\uEA69\u7833\u0948\u0CFA\u047E\u3717\uAB88\uE63E\u701C\u5D30\uE55D\u8B3A\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u9FAF\uBBC4\u13D1\u2619\uEA0A\u2C41\u869F\u6A2F\uCCCF\uD925\uC3CB\uEC81\u5903\uD5BA\u5ABC\u86A3\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u17CF\u2DD6\uF08F\uC0BA\u8122\uF7CF\u0D49\u9F1D\u6070\u1531\u0090\u6A97\uE634\u6A80\u622D\u8073\uFFFE\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDA8D\u67D7\u2868\u960D\uE8F2\u91F0\u1A0E\u9426\uA7D6\u4190\uA1B8\uC6F2\uB290\uE2C9\u6E5E\uF785\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u059D\uC07B\u7785\uC8C8\u2F20\uCEA4\u0225\uA28F\uBA56\uDF83\u3316\u98A3\uEB06\u5F63\uE505\uEE0D\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1D1B\u92FF\uCFD5\uC3C4\u06C5\u46B7\uA9D0\u1D97\u1257\uFDCD\uF797\u2EC0\u0D61\uD4D1\uBE3C\uE47F\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uE4FC\u9CC5\uCBDB\uDFDC\uD79F\u6BE7\uDF78\u3713\uEE78\u3409\u833C\u4FFB\u2374\u7DAD\u8CF4\uDADA\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u203F\u0B1E\uAAC7\u67CA\u0E02\u96F3\u6C59\u8DB3\u3F1F\uCC61\u83D4\uB88D\u18C9\u15AB\uE0FF\uD11D\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2AA7\uE795\uFF26\uBF31\u6DDA\u4175\uC629\uE377\uC0D0\u1201\uCB53\uC4F5\u0552\u436A\u46F4\uC749\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u413D\uE5A7\uE81D\u18B2\u5ABB\u0859\uA6C4\uF0A4\u323F\u3040\u6B50\u1B59\u48DF\u86C8\u4810\uBD5C\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3C83\u7802\u0C19\u0B57\uCB21\u3973\uE499\uD790\uFD53\u74D9\u1E15\uFF1B\u86F6\u956A\u6A13\uB356\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u161E\u99BD\uF36A\uC53D\uCC5E\u2AA1\uAA22\u631D\u36DE\u58CD\uB71E\u200E\uBD17\u0DA1\u2F1D\uA937\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5CFD\uD65B\u0974\u7389\uA500\u4717\u87AB\u05FB\u2FC4\uFE89\u827E\uC571\u4E54\u6631\u1587\u9EFE\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uE98D\u8BE2\u3547\uF1D4\u50A6\uD7A9\u7633\uA126\uD431\uB702\u134F\uA31C\u97F4\u23FE\uB8C7\u981E\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8B37\u9627\u8391\u501B\u4A9B\uCBB0\u2654\u3F64\uF9DE\uD739\u472C\u3023\u0148\u7B3D\u56A9\u8DB9\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u580E\uC0A2\u9B3A\u7361\u99FC\u24ED\uAACD\u6FDA\u2CE1\u498C\uEB86\uC647\u7150\u52CB\uA896\u8338\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8496\u6F69\uF0A9\u1851\u5967\u5B52\uD337\u3474\u898D\u5997\u8B77\uE64B\u330B\u8B15\u8600\uF851\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u26AC\uDE33\uFB65\uB1F3\u5608\uBB96\uC6E1\uB357\uB4EC\u0D8B\u7C0B\uB0BF\u18AE\uDE3A\uA47A\uE2F2\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3117\u488D\uFD21\u5588\u80EF\u9CC6\u1176\uFB3F\u3CD4\uD526\u54E1\u5E91\u1B28\u56AB\u69D2\uD493\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA662\u5D0B\u8B66\uAD0C\u3A57\uF016\u31E0\u8BD3\u08AE\uD9ED\u44D7\u2406\u6422\uD896\uB36B\uBED3\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6DEC\uEDDB\uB4CC\uB421\uB247\u8CBF\u441F\u476C\u336A\u92CE\u27BC\uF74E\u1D8E\uBA86\uC549\uB032\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDBB6\u7A65\u037B\uD070\u16C4\uE5EB\u0CD9\uB1ED\uE8CB\u6C92\u3599\uD4F9\u81DD\u3237\uE5F5\uA176\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u7724\u3256\u5C41\uBF36\u5569\u42D3\u2D33\u2148\u236D\u992F\uB9EE\u12E0\u0743\u1BD7\uB775\u8B29\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8496\u6F69\uF0A9\u1851\u5967\u5B52\uD337\u3474\u898D\u5997\u8B77\uE64B\u330B\u8B15\u8600\uF851\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5112\uE448\uBEA9\u7778\uC9E7\uC53D\u340F\uCE26\u94AB\uB66E\u3ECF\u68A6\uF614\uCB8D\uEB88\uDA16\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u9BF3\u4FDD\uC8E2\u9181\uD774\u8704\uC24C\u6146\u3012\u91BB\u963A\u547A\uA463\u4726\uDD7E\uAC52\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u86BC\u03A5\uE69B\u939A\u4228\u400C\u399D\u1FE3\u254D\uB7E8\u6453\u5177\uFE16\u1ECB\uCC49\u8D86\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uE2E1\u45B4\u35AE\u121D\uB98B\u9B9B\u8FA2\uDA99\uCFFE\u6F30\uBAC4\uA32D\uBFDE\u7C8C\u013D\uDCFE\uFFFA\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD5F1\uEA8E\u205A\u67B1\uB772\uCEFF\u89A4\u7971\u98D0\u2F21\u7EA6\uA52B\uA779\u352B\u221A\u9E75\uFFFA\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uBE11\u91A9\uB46B\u907D\u47D1\u3F06\u001D\u4943\u50A1\u0DF3\u82C2\u2897\uB6E9\u0853\u3AFC\uBEE2\uFFF9\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00FF\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00FF\u0000\u0000\u0000\u0001\u0000\u0000\u0000\uA43A\uBCA3\u6C6F\uE2FA\u4D45\u6F49\u25F0\u1144\u2B3C\u9A00\u37F0\uB161\u5104\u4515\u451C\uC122\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDB43\u6C40\u8CC4\u6214\uCEB7\uCA3D\u0E15\u1B12\uAE5C\uCDB4\uDFF7\u4A18\u04E6\uC066\u492C\uA195\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5A02\u7B44\uBE09\u13D3\u067F\u7BC0\u76A4\u7392\uC35C\u4F31\u2F28\uF9EB\u8C63\uA557\u9760\uE31E\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9B70\uDE5B\u6477\u6249\u1E78\uDAFC\u7B23\uD717\uC644\u4148\u7031\u5BE9\u6756\u02D4\u1F20\u8A4F\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB959\u83B2\uCBC3\uBD68\u06BD\uED44\u49AD\u7FEA\u8D4D\u254F\u9D7F\u03B8\u7722\u1E77\uE260\uAB8A\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u52E3\u2635\uDC72\u801D\u9EF6\u96D7\u8EE3\u307B\u57C8\u8AA3\u6F29\u13B2\uDD1B\u9EF3\u3DAB\uCD0C\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0FA9\u8C30\uCA23\uE2FA\u3B41\uC104\u9A65\uB58F\u6005\u058D\u5FE2\uE09F\u5C36\uED96\u9E6E\uE65B\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBC24\u0A67\u5EBB\u2C88\uE5CB\uDD18\uC7F8\uE362\u6097\u19B9\uDFA8\u1FEC\u3445\uF1D0\uC5AC\u842C\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u922A\uA79F\u6E4D\u5577\u21B8\u2DB0\uD4D1\uE0C7\u6719\u2AB5\u3DF6\uE086\uEC67\uC2A4\uDAE3\u9103\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB022\u8695\uD54D\u395F\u56EC\u0319\u75A2\uB3C5\u96E2\u8DC7\u55B7\u4693\u6A37\uDEFD\uF01E\uA242\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD5A1\uFFAF\u7E4A\u47E3\u8AE6\uDEAA\uB7F2\u9AD6\uF0CD\uA14F\u8B88\u0E8B\u5BE7\uBC8E\uD26C\uAF4A\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF991\uACAB\u1709\uF696\u5278\uA4FB\u761C\u3700\u7CCC\u6A14\uFDF7\uF96F\u80DC\u071F\uF17A\uC0CB\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0350\u6E2E\u4EDC\uE3F5\u9BB8\uD6F3\u87C6\u7331\u765F\u5326\uCCC1\u0BE3\u41FB\u692A\u196A\uCE06\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1F18\u1D36\u58C8\uE44B\uE602\uDA9C\u571D\uDD62\u6374\uA60E\u2E35\uA811\uDEFF\u6AD8\u446D\uDB56\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB786\u5752\uA253\u7DE7\u9334\u1338\u9F89\uE6A0\u5B5F\uD29E\uF76A\uAF7D\u219D\u0C9B\uBC41\uE8BC\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uADBC\u98B0\u333A\u5A18\u9924\u8751\uA39B\u8296\u733F\u2C0F\uE87F\u4066\uFE5D\u5088\uCC18\uF639\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBC24\u0A67\u5EBB\u2C88\uE5CB\uDD18\uC7F8\uE362\u6097\u19B9\uDFA8\u1FEC\u3445\uF1D0\uC5AC\u842C\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u09BC\u8FFC\uAB3B\u88CF\uAF2D\u6B02\uA32F\u42AD\u089B\u80AD\u3C7A\u5201\u85A5\u593D\u4012\u8B06\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAE26\u9EEF\u3697\u81F9\u8AF6\uBC9B\uF18E\u2024\u7E7B\u52D6\uDF5C\u8FD3\u0D23\u4E10\u8952\u91EB\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6FF5\u820B\u7BA1\u09ED\u2F10\uE993\uE777\uCFE4\uC8C4\u336F\u203F\u8E94\u263B\uD27C\uCA69\u98DC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFE44\uE7D2\uA518\u56EC\u3DC9\uA72B\u1798\uDC75\u5181\uF535\u9565\u032B\u5C4F\uC946\u2D2C\u9FDA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF5AA\u2627\u6A5A\uBD70\u6156\u3488\u23C8\uC7BE\uD2A8\u4170\uFF87\u0570\u3CDB\uDE0E\uDC4B\uA6E3\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6B76\u56E9\uA79F\uC1C5\uC9BF\u16E5\uF4E5\u7851\uD27C\u71B8\u1FD8\u9AE2\uEA9E\u0C66\uE648\uAB9B\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAD59\uD61B\uF043\u30A5\u89A3\uE7E6\uA400\u077F\uFA78\u904A\u2E77\u2C3C\uCF8B\u6099\u75F4\uB2BA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u91BD\uDB25\uB110\u7775\uC5DC\u31FA\uB173\u2096\u2421\u1FE7\uE966\uCBFF\u655B\u7E8A\uC83A\uB9E5\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBB6B\uD215\u162E\u9EDE\uF63B\uF6B3\uDB68\uD59E\u0903\u0FD3\u1E83\u9A63\u0DDB\u8D1E\u0B2A\uC11E\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5971\uB3C1\u726D\u10B2\u95EE\u0883\uB98B\uD07F\u2D4F\uB329\u2835\u88E7\uCA0A\uE5E6\u6DCF\uC863\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2E72\uCE90\u2827\u938D\u4FAB\uBE36\u6598\u435C\u3074\u0FD2\u0E3F\uFBFB\uC3E8\u5D51\uBC6F\uCD43\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5F0D\uB6B6\uD7BF\u7EC0\uB9EE\u4F45\uAF8F\u7188\u66E7\u406E\uBD2E\u5F53\u1B79\u56CF\u69E4\uD49F\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0ECB\u6911\uA9AE\uDF9D\u996C\uEE15\uD139\u81FD\uAC52\uC3B1\uD767\u3B9C\u9068\uC11E\uB985\uDC08\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBF9A\u7F07\uD112\u7A6D\uCEF6\u13D9\uF733\u7EA4\u30EC\uBE12\u0A74\u3547\uA3E2\uBFCD\u4558\uE101\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9A07\uBC58\u8308\u93F4\uE351\uDE6E\uD8FE\uC22B\uE03F\u3443\u848E\uC524\uDAC0\u2AF3\uBF93\uE881\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC8BE\u611C\u2851\uE634\u78A8\uEAB3\uAC07\uB09C\u317A\uCB88\u9F96\u11D4\u01AA\uA44A\uED86\uED89\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9A6D\u3E0E\u5C61\u18D2\uC62A\uE8C1\u7E7F\u330D\uA2A9\uF17F\uA8D7\u8DCC\uA459\u2557\u24F8\uF522\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5A10\u9258\uE0AE\u6BF1\u615E\uD16D\u820E\u937D\uA6FA\u5529\u1289\u3882\u46D8\u6F91\u589A\uFA3A\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u89B3\u3612\u54A7\u6E9F\u6F67\u63FD\u8B4A\u501B\uD5F4\u3479\u0B5B\uF5BD\u87B9\u3634\u72B1\u80F5\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u01FB\uC54B\u9479\uEE2B\u0731\u9EBB\uC44C\u29AE\uA1F4\u270F\uA9D2\u62DD\u139B\u6AC3\uC302\u8389\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u87CA\u54EE\uAEA4\u815B\uB651\uA490\uFA0C\u9A8F\u0F1D\u8F72\uEAE8\u163C\u188B\u0B17\u6B3B\u8621\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE5C0\uA2DF\u0007\uB7EB\u71B6\uAE98\uD048\u1F95\u30D7\u7D37\u55EA\u049B\u180F\uB3BC\u3F79\u8A0B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u33E0\u69B6\uBE67\u800B\u657C\u0CE7\uE38D\u82D7\uF169\u2B94\uAA14\u3AD1\uD2F7\uDE17\u69DC\u8CAB\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6C0F\uB56A\u3088\uC024\uD584\u6760\u2E68\u1FEE\uDBAC\uC9CF\u9343\u586E\uA2A2\u44CF\u0B3C\u8F4F\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7D96\u8C19\u7F99\uAD04\uBCD5\u5AA1\u86E6\u87A4\uE151\u0554\uB3B6\uDF5B\u93C1\uA6DC\u1089\u934B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u446E\u975A\u36F4\u3B21\u46A5\u9AFF\uF058\uCAC9\u3312\uEF06\u04F3\u4A50\u9CFA\uE49A\u83E6\u95F7\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u138F\u9B86\uC91E\uB0DD\u1C94\uC5EE\uCAB8\u4861\u7839\u8470\uC347\u2CDE\u1D85\u9AE7\u8F0E\u98A7\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDCFE\uED0A\u46BF\uD277\u8F41\u3D0F\u0484\u024F\uBE25\uD392\uBBE3\uD878\uB766\uF088\u3BB5\u9B5B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u83F5\u896B\u477D\u73DB\u261C\uDB06\u82E4\uF581\u855E\u273A\u5EAE\u5B03\u1DAA\u998C\u93B9\u9E12\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8F45\u8397\u7DEC\u930E\u1C36\uB538\u1935\u5E17\uE773\u0B69\u709E\uDB5B\u45A9\u9CFA\u8F02\uA22C\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3649\uC91F\u01C1\uAEF3\uC039\u8DB5\u63D2\uD817\u8C10\u5363\u9733\u9B5E\uF666\uE620\u3F9D\uA4ED\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3FD7\u4605\u1588\u2D4A\u76B5\u50EA\u8521\u8E98\u9A7E\uB75E\uB68D\u699D\u7D4E\uD4C0\uBF5D\uA7B1\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBEC5\u1A83\u7054\u8D4E\uEEB2\u972E\uE044\u6C40\uD08A\uDD76\u84A8\u6048\u44AA\uDF0D\u18DB\uAA7A\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6756\u35A6\u99BF\u30A9\uCB07\uBAC9\uB64A\u59B0\u2BA2\uFE45\u0260\u9EA1\u070C\uF6FD\u56DD\uAD46\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7F8B\uFD9F\uD8DD\uE963\u443D\u12C2\u7A33\u3E56\u8D52\u4606\u9FB2\uBB6F\u5F48\u848F\u8457\uB016\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4FE0\uB2B5\u335B\u1166\uD394\uED61\uB8F4\u2C74\u156B\uFEC8\u16F6\uF4B7\u5513\u6700\uAC6A\uB2EA\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* qint64_t _LOG_INV_3_1[]: 92 entries */

        /* For 8128 <= j <= 8256, _LOG_INV_3_2[j-8128] is an approximation of
           -log(_INVERSE_3_2[j-8128]), where an entry (hh,hl,lh,ll,ex,sgn) represents
           (-1)^sgn*(hh+hl/2^64+lh/2^128+ll/2^192)*2^(ex-63)
           (the binary point is after the most significant bit of hh).
           If was generated with output_log_inv_3_2(6,14,8128,8256,7,62) from the
           accompanying file qint.sage.
           The approximation error is bounded by 2^-263 (absolute) and 2^-256 (rel). */
        static qint64_t_table _LOG_INV_3_2 => new qint64_t_table(Intrinsics.ConstantData("\u61E9\uABC4\uC435\u3813\uD43B\uD039\u1F7C\uED96\u6959\uE141\u1C8E\uBB48\u47E1\u833C\u5358\uFF01\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB379\u9D12\uD61E\uCE33\u0916\u7318\u2759\u0063\u796A\uD1D4\uCA3D\u214C\u2A6D\u3257\u33B7\uFB09\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0881\uE69A\uF1EC\u0EC0\u4D9F\uE74F\u4B80\u53EB\u2019\uB17B\u7B38\u0FBC\u9D26\u711D\uF492\uF710\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB17B\u0550\u7005\u1B29\u7842\u07BC\uE2CB\u3765\u84CB\uE88C\u82B9\uB767\u6BE6\u4B1A\u95E8\uF318\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC806\u64A2\uAA98\uC953\uCC41\u54FD\uEFDD\uCE96\u25B4\u6640\u5881\u2DC8\uCF9A\uCBA9\u17B6\uEF20\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u350C\u778C\uF86E\uA637\uDB96\u8F89\uCDFD\u7C9E\uED03\u78D0\uB4E6\uCE4A\u6874\uFDF9\u79FB\uEB27\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uBAC4\uFDCC\u0A42\u197D\uDC54\u31F4\uC150\u1CAE\u6062\uC4BB\u85F4\uB605\u382B\uED08\uBCB5\uE72E\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDA11\uDEFC\u2DC0\uAC84\u95A8\uFCE2\u42F5\u50C3\u0564\uD565\uFFE9\u59BC\u9C2B\uA3A6\uDFE2\uE335\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0299\u7667\uC790\u4F07\u9CA5\u8FBB\u8F6A\u4F17\u1E18\uA93B\u021F\u3602\u47CD\u2C76\uE380\uDF3C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8D07\uB728\u018B\u7BFB\u85AB\u776E\uC6DE\u2354\u9B3D\u34D0\u0025\u9944\u3E8C\u91EA\uC78C\uDB43\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFE2B\uA3F6\u2CA3\u3351\u4A75\u3380\u4567\u2BA2\uA277\u2311\u9578\u87AA\uCE3A\uDE46\u8C05\uD74A\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u196E\u205D\u1FF3\uE1F1\u0225\uAB3B\u53C5\uC171\u303C\u13A1\uE103\uB88B\u8930\u1BA1\u30EA\uD351\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3385\u79E0\u5AC8\u5007\uC8C3\uB776\u5807\u3D67\uDDBA\u433D\uBC31\uAD54\u4083\u53E1\uB637\uCF57\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6FBE\u9818\u6C23\u55FF\u83F0\u3037\uAF76\uD24F\u25E0\uE3F8\uD813\uE1B7\uFE33\u90BD\u1BEB\uCB5E\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uBDFB\uC1F0\u837C\u237E\uB62C\u9443\uFD23\uB165\uF218\u7370\uC1BE\u14F8\uFF5E\uDBC0\u6204\uC764\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2CD7\u566B\u7A23\uA241\uE05E\uBC97\u4A96\u3E81\uD30C\u139C\uC5A6\uAC27\uAE6A\u3E44\u8881\uC36A\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uC2B6\uD6F6\u1478\u1D70\u5248\u8B2E\uF9C6\u0068\uF594\u4E00\uA074\u2D23\u9D3C\uC174\u8F5E\uBF70\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u25BC\u1D80\u72CC\u605B\u27DE\u468B\u4DD8\u869C\u4C30\uB964\uE25F\uD235\u7F5C\u6E4D\u769B\uBB76\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uAFEB\uEE14\uC487\uD9BE\uB369\uF031\uCAB7\u0567\u0449\uB5DB\uE0BC\u361E\u242B\u4D9D\u3E35\uB77C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB10E\uB4E5\u93F3\u8FBB\u0DE1\u1D9F\u21E3\uD146\u7962\uDA3D\u0815\u1866\u7106\u6802\uE62A\uB381\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1E6E\u6A50\u7280\u7308\u40D0\u0CEA\u1DF1\uF259\u81B4\uBFDF\u57B6\u39C3\u5B77\uC5ED\u6E78\uAF87\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u75AB\uC2A6\u7DCB\uAE0D\uDAA4\u8186\uF99C\uB058\u04F5\u9512\uC62C\u5076\uE35D\u6F9E\uD71E\uAB8C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u1D7B\u0F35\uCE48\uE67B\uDB31\u3D40\uE0B9\u90FE\uFA2A\u43F7\u44D6\u1462\u0D15\u6D29\u2019\uA792\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uE113\uAC85\uEF1D\u9338\uB463\u3DFD\uAAB4\uCDD5\uA1BA\u08D9\u0F32\u62BB\uDBA1\uC66E\u4967\uA397\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u422C\uBFDB\uC79A\u2272\u0C72\uDF18\u4314\u9A87\u580C\u08BD\uE928\u7926\u4AD2\u8324\u5307\u9F9C\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uCA4C\uFFA6\u6E39\u308F\u37D4\u7606\uB677\u9066\uC067\uD5FC\uE620\u4819\u496C\uAACE\u3CF6\u9BA1\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0E44\u9A1A\u4187\u185C\uD04B\u339E\u0610\u423F\u214E\uD427\u4943\uDC49\uB34B\u44C2\u0733\u97A6\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD551\uEB48\u3F31\u831C\uC262\u839C\uA7C6\uB467\u404B\u161E\u05C4\uDF08\u4B8B\u5828\uB1BB\u93AA\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA76C\u19CB\u342F\uAAB9\uF129\uD270\uC68C\uF729\u4C3B\uA051\u5CAA\u2D61\uB6A8\uEBF6\u3C8C\u8FAF\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u202F\uB6E7\u7781\u1DCA\uE0E8\u1D39\u0E5C\uA3FB\uAEDB\uECA0\u0C12\u85C6\u74A0\u06F6\uA7A6\u8BB3\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD277\u5392\uBBCA\uA5D1\u78A6\uC7F3\u277A\u3D54\uF8DE\u2524\u7A52\u4C20\uDB1A\uAFC0\uF304\u87B7\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2489\u5FD0\u6B6A\u1964\uE35C\u5546\u3356\uB38C\u5A4E\uC621\u3E02\u6424\u0F81\uECC0\u1EA6\u83BC\uFFF8\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u227F\u1A33\u335A\uBA6E\u2491\u7258\uDD6D\uCD29\uB48C\u6A5B\uB4DA\u435A\u0250\u885E\u5515\uFF80\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8032\u75BA\u3D1E\u96DC\uE328\uB452\u01DA\u6998\u5E24\uB6EA\uFC84\u9E06\uC6CC\u7832\u2D5C\uF788\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0366\u0A5D\u7627\u95FA\uF678\uCD48\uE24C\u8862\uCFB4\uE427\u122E\u91AB\u4F6E\uB4B7\uC61E\uEF8F\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8C60\uDC65\uB102\u00BB\u76E0\uE4DD\u98DD\uA659\u1642\uE321\u2513\u5F83\uEFAE\u4945\u1F58\uE797\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u6008\uFDD7\uB0C4\u55BF\uF3D2\uB74D\uA74C\uBCAC\u5AA7\uEEB8\u48CF\u5E7B\u5FBE\u40DA\u3905\uDF9E\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD971\u3FB5\uCA28\uC9FD\uCF54\u2B32\uA2E8\u8770\uCD07\uEB4C\u9F58\uB36A\uB0C1\uA611\u1321\uD7A5\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uDCE7\u7782\u4844\uC602\u2AB8\u17EC\uDB52\u5D10\uAF35\u43C7\u751E\u3360\u4101\u832A\uADA9\uCFAB\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uFD7B\u8D1A\u9F97\uCDD7\u9DE6\u155A\u97BA\u5E4D\u93CB\uA911\u78AC\u6FAB\uB01E\uE203\u0898\uC7B2\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u209E\uBE59\u3615\u72B5\uCED6\u3B32\uC201\u568D\uAD8D\uCFFD\u2409\uEB43\uD344\uCC1E\u23EB\uBFB8\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u93A8\u6449\u414E\uB54D\u13A2\uA1C1\uDDAD\u9CFF\u6461\u3A33\u5ACF\u793B\uA959\u4A9D\uFF9E\uB7BD\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uB857\u94E7\u80F6\u85A4\uEF95\u0318\uABCF\uBFCA\u6B33\u3F31\u2CD9\uC3EA\u4F27\u6643\u9BAC\uAFC3\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5821\uB725\uDAE5\u61CB\uC0AF\u71AE\u85D9\u4877\uF212\uE9D9\u9A28\uFC67\uF38D\u2773\uF812\uA7C8\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u33E8\uF87B\uFCF4\u574D\uEEB0\uF272\u6EED\uD8BA\u8C60\uD3B5\u215B\uB20F\uCBA6\u9634\u14CB\u9FCE\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3714\u241C\u35C4\uD35C\u5967\uCDBC\u7FE4\uB21C\uD376\uEFE9\uCEDC\uD1AA\u06F0\uBA2C\uF1D4\u97D2\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2F4B\u0FFC\uF400\uEF6E\u3E70\u6A1E\uAB84\u466F\u1E95\u3369\u6FAC\uCBEF\uC375\u9AA0\u8F29\u8FD7\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u45AA\u3796\u7593\u48BE\uC6CF\u5EE9\u0971\u134F\uDA75\u34C8\u7751\uE2F1\u01ED\u3E7B\uECC6\u87DB\uFFF7\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD0CE\u59CD\u9825\u66AD\u3D8E\u3402\u45D1\uB1D8\u6395\u7635\u2A7C\u3C74\u33C5\u5887\u154D\uFFC0\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF135\u8EA7\u8E10\u8EDD\uFE30\uE3D8\uEA71\u13C8\uFCE2\u7D7F\uC52B\uCA47\u5B9E\uD448\uD18D\uEFC7\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uEBF8\u5069\uCCCF\uCEEC\u42D8\u5056\u4A61\u8330\u3B87\u3039\uFBD8\u7E4C\u3E80\uFBCE\u0E45\uDFCF\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u18FD\u41FA\u5EFC\u5AEA\u0D28\u6E0C\u4A01\u140F\u2748\uF9E7\uAE83\u7370\u05DD\uD9EF\uCB6D\uCFD5\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uA600\u7CD6\u0DE7\uE134\u98F8\u581C\u5B81\uBBD8\u9781\uF973\uB624\uE6DB\u29B9\u78C2\u08FD\uBFDC\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF0B9\uC846\u5597\u306C\u36E0\u1E46\u85EF\u9989\u723D\uC9DC\u2FD0\u97FA\u58DD\uE1A0\uC6EC\uAFE1\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u8CED\u7F24\u40C2\u14C9\u0FF9\u1A11\uA60B\u067D\u39B3\uAE5D\uCD06\u7199\u6102\u1D23\u0534\u9FE7\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u08B2\uD245\u9E20\uE144\u3C9C\u1314\uB8A3\uD8CE\uFD3F\uC3E1\u1248\u7B6D\u16FF\u3326\uC3CB\u8FEB\uFFF6\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u3115\uADC8\u929B\uD315\uC1B8\uBD3A\u5D8B\uC358\u3A38\u649A\u8C92\u2682\u7DE0\u5588\u0554\uFFE0\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0BBA\uFFA4\u7C96\u8F30\u91AA\u61EC\u1510\u3FF9\u1BF0\uF0E0\u59F7\uDA69\uE8AE\u14B4\u8392\uDFE7\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u528B\u0D17\u392C\u6CD9\u9037\u377C\uF7C8\u2B8F\u3B06\uA5A0\u05BF\uB475\u2480\uAF0C\u023F\uBFEE\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u5F8B\u00E4\uC3CD\u3F68\u3A56\uE3D9\u081F\u5526\uF537\uC95D\u0B91\uA874\u36B2\u2E4A\u814D\u9FF3\uFFF5\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u63EE\u4EBD\uB2E0\uC451\uF272\u07E4\u4F2F\uF5C7\uC2A2\uC659\uC598\u3C56\u8833\u3558\u0155\uFFF0\uFFF4\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u7D36\uB430\uA324\u0937\u0089\u4BBB\uA7E7\u3535\uFF63\u6465\uBA7E\u379E\uC257\uF5E0\u008F\uBFF7\uFFF4\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uF83C\u2F25\u9822\u2E91\u3C9B\u2D08\uB800\u8CD0\u549C\u1EE0\u6E27\uDE02\u8885\u5155\u0055\uFFF8\uFFF3\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00FF\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00FF\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u9EA7\u188F\u78D2\u2741\u1F91\u1E62\u8FE4\uB62F\uF453\u85F6\u4850\uDFEB\u0C26\u0144\u8024\uC004\uFFF3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA5E8\u3DEC\u0DE5\u6F19\u7062\uC72F\uF60E\u0DF9\u48B4\uAC84\uE20E\u6BC1\uA37A\u5A37\u4053\uA006\uFFF4\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDA77\uC869\u4B0F\u180E\uC8A7\uE456\u3BE7\u5E7D\u28BD\u1BF7\u46CC\uC724\u4EFD\uBD6E\u40E4\uE00C\uFFF4\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u04C8\uA14D\u208B\u2714\uCA81\u243B\uD6D9\uF5E4\uEA5B\uA485\u26AA\u569B\uE273\u19A3\u20F3\u900A\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4CD7\u9176\u0414\u5B94\u466F\u7613\uAA18\u018B\u3B9B\u8446\u7682\u5F69\u88EE\uE3E3\u21BB\uB00F\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u92FB\u9AEC\u552A\u7931\uC2EB\u7485\u870F\u179E\u043A\u96D8\uD761\u14D9\u7991\uC4F8\u22DC\uD015\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8C2D\uBED9\u6812\u8216\uAA82\u5AA4\u2A13\u4288\u7C40\u49A4\u135F\u661E\u1B6F\uC5E6\u2465\uF01C\uFFF5\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7939\uC412\u26BD\u6C08\uED6E\u3CE2\u134F\uDC58\u0352\uBC03\uBA0C\u9A31\u871E\u7898\u1333\u8812\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4A7F\uF77C\uFAD5\uA0BD\u1573\u8F39\u6A75\uCC0B\u8F7D\u1532\uE9C3\u7AD1\uAD41\u296F\u9478\u9816\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9B65\uACCC\u5C3E\uC06E\u0E9C\uC82A\u6288\u7640\u3EDE\uC470\uB66E\uF105\u50EC\uFC3C\u9608\uA81B\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u724E\u3E42\uC8F5\u6091\u8DA1\u618F\u9892\u24ED\u169A\uD312\uF30C\uD6AE\u2797\uF883\u17ED\uB821\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u978D\uAFC8\uEB67\u6F8E\u97DE\uBCB2\uAD0C\u830D\uC249\uF4D4\uACF8\uE6E2\uE388\u2689\u1A2F\uC827\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8DA7\u576B\u67AF\u7192\u34A2\u3054\u264A\u9C8F\u5FB4\uF2A6\u3CD9\u28BB\u4C00\u8F57\u9CD4\uD82D\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA82E\u8AEA\u2C4B\uDB74\uBA94\uE5B2\uD746\uD39E\u1C45\uA747\u96F5\u224A\u5564\u3CB3\u9FE6\uE834\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6068\uD23B\u4CCA\u9E38\u9EF4\uFB87\uE3BF\u157E\u7E80\u56C8\uB637\uD462\u3972\u3927\u236C\uF83C\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE9D6\u44A7\u75B0\uCA35\uF1E2\uD57C\u4848\u124D\u00ED\u8825\u1287\u3FF5\uC7BB\u47FE\u13B7\u8422\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0677\uE438\u77A5\uF775\u785C\uB59A\u3A91\u8496\u8A6A\u55F7\u679B\u1AB9\u323F\uA6A1\u55FA\u8C26\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u496F\uEDA9\u5668\u98A8\u745B\u1A71\u118F\u6767\u0CB4\u6C60\uB7AC\u17E4\uA9CD\u3EE1\uD884\u942A\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5EB2\uB665\u4651\uD091\u45DB\u5583\u6FAD\uE0E6\u950D\u48E3\u09C8\uFD1A\uCF0D\u1787\u9B58\u9C2F\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF263\uED5B\uA6FA\u176E\uF4AE\u9A20\uA435\u9DD7\u33B3\u9D0A\u2DDD\u318B\u21ED\u37BC\u9E7A\uA434\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFEE8\uB367\u6B1B\u08A8\uA3D1\u172A\u96BE\u1845\uD070\uC79F\u1E52\u9DD9\u0DBC\uA708\uE1EE\uAC39\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7DC0\u8357\uCCDF\uB294\uB10F\u68E2\uC473\u149E\u2EFD\uCE25\u1D99\u72DE\uF55A\u6D55\u65B9\uB43F\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u66DA\uB585\u462C\u83A3\u875B\u08E0\u44D7\u7B1A\u480D\uEF25\u1D62\uD7BD\u3F58\u92F1\u29DE\uBC45\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE96F\u7E7B\uB79A\uB820\u15A6\uBC67\u655F\u7696\uB59E\uF1EC\u1124\u7F92\u6227\u2086\u2E62\uC44B\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7262\u8B22\u2791\u3EC0\u3B4B\u4A50\u2827\u8082\uDF9D\u6D5C\uE1CD\u271E\uF03F\u1F22\u7348\uCC51\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1AE6\uA507\u2EB6\u87B6\u70F7\u17D7\uEE15\uA39D\uA8CB\u5FAE\uCC8B\uFAD0\uA44E\u9835\uF894\uD457\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0669\uC598\uA626\u2CC6\uCAE4\u7CF9\u113C\uD926\uD4DE\u9D5C\u0ACB\uE57A\u6D6B\u958E\uBE4B\uDC5E\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0531\u4D8A\u6FA1\uD841\u5A91\uA208\uA4EF\u8C30\uF443\uD789\uB5A8\uC81B\u7B41\u215E\uC471\uE465\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u76C5\u0142\u2A52\u447C\u3623\uE0BD\u39AE\u86E8\u75F4\u4375\uEB40\u9B1B\u4A46\u4638\u0B09\uEC6D\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9546\u00E6\u7697\u4229\u7F76\u0ACA\uA4F6\uB65F\u2D98\u4665\u5090\u7944\uAFEF\u0F0F\u9218\uF474\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEEDB\u037C\u2F0E\uE7EB\u3B9F\u0173\u76E6\u12A4\u2F15\uF53A\u1EBF\u94E5\uE6E7\u8739\u59A1\uFC7C\uFFF7\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3D56\u8821\u18B4\uE7CF\u258C\u1CE3\u2ABD\u6877\uEBBE\u5B13\u7F76\u8BBC\uCDA4\uDD36\u30D4\u8242\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5DCB\u1904\u60C1\u3BB6\u0B66\u1D68\u673E\u1819\u939C\u7390\u05EF\uF613\u7B6B\u5A61\u551A\u8646\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAB51\u27EB\u3056\uE7D3\u9FF4\u3ACD\uF038\uEA68\u4B7A\u8AFD\u32A7\u3ABC\uD69F\u4159\u99A3\u8A4A\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9903\uD575\u41B7\u314D\uB409\u1649\uD5D0\u3DDD\u9436\u8CB2\u6A59\u1759\u8426\u988D\uFE71\u8E4E\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u28E7\uBE52\u9888\u715B\u976C\u67ED\uA25D\u7139\u743C\u9A9D\u0BEE\u1C89\uFA1B\u669A\u8387\u9253\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u30A0\u2214\uD314\uC286\u3376\u89A1\u14B7\uB289\u145C\uB543\uBD07\uEAAF\u85EC\uB251\u28E6\u9658\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u644C\uEEB8\uC579\u5AC8\uA60F\uDA82\u9F46\u3E09\u4B17\u12D6\uBC41\u6517\u5280\u82B1\uEE91\u9A5C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0EED\u3CE9\uA04E\uEABE\uFB2E\uBF42\u3739\u4650\uD3A5\uD653\uA1DF\uDB94\u6E53\uDEEB\uD489\u9E61\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8DC6\u6462\u6139\u2B08\u2523\u8F29\u1A95\u99D4\u607F\u7ED3\u01CE\u2ADA\uD1A3\uCE61\uDAD1\uA266\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEEEE\u2D10\u1347\u9673\uD152\u617A\u9E73\u36F4\uBB5D\u9EA7\u6C02\uD3B3\u648C\u58A7\u016B\uA66C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u119A\u5877\uB3ED\u6548\uFF31\u43A0\u3327\u253F\u3828\u3240\u529F\u094C\u0538\u8580\u4858\uAA71\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB707\uC378\u6732\u6FCF\uA0B7\u115D\u8155\uB6C9\uA138\u48BB\u6762\uB6B6\u8DFB\u5CE0\uAF9B\uAE76\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u184A\u549D\u4CC7\uB5B8\u0E98\u4C75\uC32C\u5FB1\u679A\u9C7A\u0C2A\u7BDD\uDB86\uE6EE\u3735\uB27C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u38FE\u7BA1\uE93F\uE6C4\uED1B\uE0F2\u7E42\u990D\uA258\uE953\uB274\u23DE\u6935\uB190\u0724\uB47F\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD498\uECAA\u9009\uF82D\u5E4A\uB5E8\u41C1\u5E4E\u9415\uFA85\uE343\uDAE7\u9FFA\u9755\uBF46\uB884\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u668D\u173A\uEA6B\u780B\uF218\u9166\u9474\u9492\u7992\u5C71\u9BFF\u1775\uD5EB\u44FD\u97C5\uBC8A\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1466\u087D\uF250\u46E9\u03A6\uE6B3\uB40D\uA952\uDACD\uE874\uE4DD\u52E7\uA070\uC35A\u90A2\uC090\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6381\uE2B3\u3291\u1819\uFE70\uF856\u1825\uCC6E\u4D10\u277A\u71F8\uA889\uB30C\u1B6E\uA9E1\uC496\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9900\u8133\u4B06\u0A9B\u3E31\u0885\u71FD\uE657\u2587\u0DF9\uE85F\u269D\uE587\u566D\uE382\uC89C\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u42BA\uD294\u9D66\uAD4C\u51CC\uFC6A\u4B2D\u3556\u377C\u22C3\u2554\u180D\u3A1A\u7DBD\u3D88\uCCA3\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u856D\u9331\uF14F\u949D\uC916\uBE5F\u716B\u7B96\u5C05\u5EE8\u7092\u46DA\uE3A2\u9AF2\uB7F5\uD0A9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u50B8\uF375\u1365\u879A\uF8A4\u1182\uC779\u866A\uB452\uFAF7\u8CEA\u3796\u4BCF\uB7D6\u52CB\uD4B0\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1759\u66B6\u5534\u343B\u8F91\uC601\u93A8\uC040\uA058\uDD38\uA4CF\u5DFB\u1954\uDE60\u0E0C\uD8B7\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6EB8\uD2F4\u5337\u49B4\uE135\uC561\u6D57\uD62F\uA19A\u75D5\u1ABE\u4AE2\u361B\u18BA\uE9BB\uDCBD\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u782C\u6444\u3485\u32BB\u3AA9\uCAA8\u637F\u625D\u6FE5\u8A1E\u4FD9\uD3BD\uD576\u713F\uE5D8\uE0C4\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u796C\u7F6F\u1D29\uE15B\uB809\u711A\u8F7F\u6A8D\u3AD3\uBFB9\u7D5E\u33CF\u7A57\uF27D\u0266\uE4CC\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4BEF\uF0DE\u66F2\uD02A\u7280\u7473\u3004\u8923\u8086\uA492\uC805\u2743\uFD7F\uA730\u3F68\uE8D3\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE44F\u7A97\u2942\uAF06\u6520\u7FE3\u8CA6\u5B16\u55A5\u7954\uBEB9\u005D\u93BA\u9A49\u9CDF\uECDA\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u72E8\u0353\u2584\u5F82\u16A4\uCAAD\uDFA9\uDFBE\uFD62\u2AE6\u8085\uB6ED\uD412\uD6E7\u1ACD\uF0E2\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3296\uEC38\u667B\u5453\u8EE0\uD231\u7E05\u0855\u06B3\uACB3\uCFF1\uF237\uBE0B\u685D\uB935\uF4E9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6DAF\u32B3\uE127\u295A\u02E2\u5B11\u0973\u3F46\uCE4C\u49CE\u6482\u0D81\uBFD9\u5A2E\u7818\uF8F1\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8BC4\u9092\u90BB\u553F\u768D\u7626\uE844\uAA02\u7FE8\u87AC\uD568\u176C\uBC98\uB80F\u5778\uFCF9\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8722\u7602\u964E\uE925\uC8E8\uBD88\u1062\uC0BE\u7A45\uED00\u417C\u662D\u8946\u46F3\uABAC\u8080\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000")); /* qint64_t _LOG_INV_3_2[]: 129 entries */

        /* for 0 <= i < 64, T1_3[i] is a 256-bit nearest approximation of 2^(i/64),
           with error bounded by 2^-256 (both absolutely and relatively) */
        static qint64_t_table T1_3 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0E4C\u1F20\u75AC\uD080\u5C4D\u5E2E\u5165\u9EB8\uDEF4\uBD14\u6527\u7BE5\u0773\uBC03\uD1F3\u8164\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8A17\u6737\uF150\u2502\u5D7C\uBEFA\uA4AF\u29F1\u0BFF\u4652\u475B\u3E2A\uA1D7\uAC2B\u8698\u82CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC4A3\u09D9\uDDAD\u806B\u9D06\uEC4C\uB414\u0D96\u1582\u13FD\u2ECA\u1AF9\u4046\uACDE\u28C3\u843A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE859\uAF1E\uB362\u5D42\u5151\uE758\u0459\u148A\uC1B2\u2154\u5B8C\uC5C9\u7B14\uCC48\uC367\u85AA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u247B\u2C9B\uA735\u5229\uFCB3\u94F4\uC588\u259A\uA956\u7B52\u27C5\u3A17\u1010\u9E8D\u6196\u871F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC94D\uB118\u587F\u8BC3\uBA13\u3772\uD58B\uE623\u7562\u98C6\uD76C\u5DF8\u8527\u92DA\u0E80\u8898\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u007D\uE935\u2D22\uE9C3\uE910\u3D76\u4DF5\u259C\u80C2\u2C36\uA1D9\u080C\uFD9A\u496E\uD575\u8A14\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF734\u84A3\u35EE\u91E1\u349F\uEBAC\u4FFB\u1AA8\u3C90\u58A5\u6287\uFBE4\uD6E6\uEA8B\uC1E3\u8B95\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7476\u2543\u1663\u724A\u8DC2\u7D71\u26AE\u1839\uAD36\u8E41\uB496\uB4C7\uA9E5\u7E5B\uDF5B\u8D1A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u59B6\u00BF\uCE37\uEB90\u7828\u0B36\u3723\uA110\uD4C5\u8783\u144C\u2DC0\u53C0\u45CD\u398B\u8EA4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u03F1\u3F79\u8DFE\u6F39\u2132\uC200\u0E15\u43E9\u87E2\u494E\u14A8\u7758\uB1DC\u1466\uDC43\u9031\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB9B9\u65BF\u3CAF\uF120\u4F26\u16FB\uB348\u1942\uC9D8\uAE5A\uD8E0\u0FD6\uC336\uAB11\uD373\u91C3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2BB1\u52A2\uAB68\u583E\uA273\uEAFF\uC36E\u2748\u4EE7\u9D92\u940E\uD339\uE92B\u13E6\u2B2F\u935A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3A0F\uC2E6\uB634\u035F\u6C05\u01FF\u0469\u4856\uDE54\u2551\uFAD1\u2E8A\u0961\uFEF7\uEFA8\u94F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA2E4\u6BB6\uB152\u9A22\u5358\u200C\u8D9F\uE0E6\u22C4\u3A9C\u9B68\u48EA\u5A00\u2018\u2D37\u9694\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBB70\uEFA7\u65CB\uD78B\u8178\u14FA\u9A1B\u5E13\uF6F6\u2E42\u2318\u46AD\uA96F\u8DB8\uF051\u9837\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u11DC\u5DF9\uE51A\u1560\uA6B3\u9CEC\u81CA\u8AC9\uFCAE\u34B5\u86CB\uE430\uFA64\u20B7\u4593\u99E0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA786\uA908\uD9B0\u9769\uDF21\uE34C\uB5FC\u0928\u3F1F\uA3CC\u17A2\uA2A8\u5538\uD54E\u39B9\u9B8D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3E8A\u4FD5\uFE2D\u33A6\u89A0\u6775\u7C29\u1FF1\u9B0B\u50E9\u4CF0\uDE49\uB750\u2CFF\uD9A7\u9D3E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA118\u7C7F\u77FE\u21F9\uE2A2\u2133\u5C12\u65C1\uFDD1\uEBB9\u1F09\uA091\u11AD\u91A1\u3260\u9EF5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u629F\u78DC\uF7BC\u9F33\u1A20\uD02B\u0735\u782A\uD9A9\uDB0F\uC79E\u192D\u4FC2\uB971\u510F\uA0B0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8DE9\u2180\u7992\u5A7A\u8EAE\uBC2C\u384D\u9DA4\uDEA7\u80CF\u04EF\u9B7A\u6818\u0C49\u4303\uA270\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5BD0\u96CC\u4185\u4C72\u7376\uFBC0\u43AB\uBAE7\uE1EE\u1781\uB483\u0D1D\u809E\u09E6\u15AE\uA435\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD3F0\u8290\uC98A\u2589\uFC17\uE2BC\u70AC\u1DD1\u701B\u1710\u7F62\u1CBD\u38EA\uB151\uD6A9\uA5FE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u929C\u1D1E\u939A\uDD30\u999E\u94D3\u4BD1\u0142\u72AF\u039F\uB4D5\u9EC5\u3569\uE965\u93B4\uA7CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4517\u0350\u9E22\u325C\u824A\uC02D\uF214\u3951\uFA73\u3531\u24EC\u541E\u0EF8\uEA7C\u5AB4\uA9A1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF9F8\uB36D\u57D6\u9673\u6393\u0EBE\u9EC0\u7AD5\u0079\u759E\u23B2\u6580\uD337\uA93E\u39B5\uAB7A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u67DA\u833A\uF141\uB165\uFDED\u7034\u0940\u6BE4\u2EC4\uF59A\uA8C8\u4980\u4AC6\u42A1\u3EEA\uAD58\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6990\uAA94\u73BE\u5A8C\uDED9\uF429\u2C14\uA450\u5032\uCBB3\u101C\uDF26\u4374\u690A\u78AD\uAF3B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB0C0\uD5B0\uD890\u97CE\uC577\u13AD\uFB99\u757C\u5D8E\u6D21\u37E9\u87D0\u258F\uD2AC\uF581\uB123\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u54DF\u6843\u54CF\uBA1E\uC3FF\u6F8B\u051D\uFA6E\u519B\u798A\u14DC\u3ECF\u2489\uA911\uC412\uB311\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9915\u8333\uAC85\uED17\uA84C\u893B\u60BA\u1D6F\uBE9F\u754A\u89B3\u597D\u6484\uF9DE\uF333\uB504\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCD8F\u4A86\u0E77\u2085\u360E\u77DF\uBBE7\uF88A\u1A59\uDD54\u5F0D\u0716\u7791\u28D1\u91E3\uB6FD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA9A8\uED4D\u7893\u322D\u56ED\u4510\u16CF\uA5AB\u65A1\u566B\u9778\u1B87\u9EE9\u62FB\uAF47\uB8FB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8202\uC282\u3A75\u6C37\u516D\uDCAA\u0D0B\u02F3\u838C\u4593\u19D2\u74D5\u45FB\u133E\u5AB2\uBAFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE032\u23EC\u4BE0\u0D9A\u8F41\uB029\u4BBC\u15B3\uAF7A\u6D0F\u1FB6\uA881\u36BE\u580C\uA39F\uBD08\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u426D\u96BE\u9575\u83EA\uC830\uFAF9\uC7E6\uA13F\uB850\uCBF0\uD0AB\uE815\u1082\u7A73\u99B6\uBF17\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA33D\u2AE7\uFEE7\uDEFE\u969C\u07A9\u5DD6\u6B2E\u87B5\uA500\u7D59\u7C45\u9456\u6670\u4CCA\uC12C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEF19\u6C4F\u8D61\u5B71\uCB2B\uDABB\u89B7\u6B9F\u3A42\u28B8\u8561\u20EC\u6407\u2497\uCCDA\uC346\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC093\uE4E6\u6006\uC768\u1A36\u9825\u9399\u6B0F\u9F37\u64DD\uD0C9\u3E2A\uDADD\u5506\u2A11\uC567\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00D0\uBC99\u5224\uCEA6\uA304\uC574\u70A2\u4DA5\u277E\u76C0\u2E39\uC13A\uB15C\uABB9\u74C8\uC78D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7FFB\uF93C\u023F\uF4DD\u9377\u1F41\uC0DB\u257A\u697E\u0511\uF92A\u80E1\u27A2\u6E2F\uBD86\uC9B9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2626\u4096\uA6F9\u639A\u0426\uB40C\u25B7\uEB8A\uF6DC\u45EB\u7C8F\uF490\u7C5C\uF272\u14FE\uCBEC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u079F\uF35C\u398A\u2BBD\u485A\u8C36\u610B\u6F28\uC6ED\u95F2\u838F\uE235\u80E3\u1F84\u8C15\uCE24\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3E5D\uB05C\u269A\u2A33\u76D6\uA289\u6D3E\u1154\uD502\u59A4\u5C65\uD6D4\u2594\uEF2B\u33DA\uD063\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u357B\u3F05\u6303\uFA76\uBE57\u81F7\u9C0B\u5202\u4028\uC3DE\u8E57\u1224\uE45A\uF12A\u1D91\uD2A8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2417\u459A\u8009\uFA62\uDA5C\u5783\uA32E\uB8E7\u2C5A\uA626\uDEFF\u5921\uFA1F\uCFED\u5AAB\uD4F3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u829A\u0E77\u3ADA\uB5C1\u8B16\u2205\u3AF5\u1D73\u3FDE\u902D\u8BB9\u39A6\u6AF4\uD69D\uFCCA\uD744\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEB5D\uBDF6\uFBB1\uB70C\uE43D\u891B\uDA4D\uC0ED\u2BAB\uA3E1\u3DEC\uFE87\uD7B5\u78AF\u15C2\uD99D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD717\uBFA0\u0D1D\u613B\u2D56\u25B1\u1AB7\u481E\uAA64\u9E29\u0D5A\u3D84\u3755\uDAF2\uB797\uDBFB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF6B4\u643E\u90C8\uCC24\uF256\uEACD\u8495\u0143\u6859\uE846\uA2D9\uDD07\u9123\u5E0E\uF482\uDE60\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u98A2\u1FF2\u9D3F\u1CB9\u2002\u3309\u251B\u224B\u33CA\u8DD3\u9504\u0658\uE111\u2A94\uDEEC\uE0CC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u853F\uE85B\uCBB2\uFA8F\uEAEA\u68FC\uA8D3\uF358\u0EEC\u9598\uE907\u09BF\u5A51\uBE8A\u8972\uE33F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB818\u2A14\uD5B6\uCEFC\uF6AC\uB6E9\u6065\uAACD\uB0EC\u4EDB\u8F4A\u1E5E\u48A8\u7C83\u06E7\uE5B9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u261D\u409C\u6473\u3A1C\u5204\uFA66\u2F84\uFE31\uC7DD\uAC70\u90D0\u7917\uDC68\u3C4B\u6A50\uE839\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u880B\uCA31\uD1E8\u17D8\uF91C\u43B7\uACE0\uC4FA\u54FA\u706E\u75B3\uD02D\u392E\uDD24\uC6E7\uEAC0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6E6D\u0641\uC95B\uC8E7\uE4C9\u764A\u630A\u3787\uFB12\uA64B\u2DB6\u600D\u2B84\uD994\u301E\uED4F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1A53\u34F2\u8708\u9392\u925C\uDDAA\u77EA\uD4A2\uB912\u948D\u1CF6\u4656\uF5CB\uDCDA\uB99B\uEFE4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u228D\u5D43\uB0EA\u7C43\u70E9\uF0BD\uB49D\u2CF0\u7A4B\uC8F4\u0A9C\uE898\uB139\u59FF\u773C\uF281\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA2A0\u364A\u0329\uBDD8\u09F5\u6777\u0308\u6F51\u0FC3\uED98\u0C7A\u7B9D\uCC2C\u2486\u7D15\uF525\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB7C\uA11E\u97B5\uEF67\u93F1\u7237\uFFB4\uE914\uB6EA\uD60F\uD496\uFE90\u3BB8\u0AD1\uDF73\uF7D0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u18E8\uF4AF\uB29B\u4844\u14DC\uA95D\uFE21\u8006\u7FCC\u315D\uBB14\u7C25\u033A\u722A\uB2DB\uFA83\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDD61\u754E\u85B6\u9D22\u0791\u85A6\u7BB2\u061B\uEE03\u31E0\u3A59\u853F\uC174\uF486\u0C0C\uFD3E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* qint64_t T1_3[]: 64 entries */

        /* for 0 <= i < 64, T2_3[i] is a 256-bit nearest approximation of 2^(i/2^12),
           with error bounded by 2^-256 (both absolutely and relatively) */
        static qint64_t_table T2_3 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7D55\u120B\u3CA6\u945B\uD198\u7A85\u1871\u34A3\uCB93\uE549\u8B38\u1C71\u3B5D\u7FEE\u8BAF\u8005\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCE15\u9584\u37FF\u76CC\u3620\uAFF0\u988A\u36EE\uF2F0\uAE18\u54E2\u945E\u8FD0\u8202\u179C\u800B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0E10\u0D15\u9FEA\uE7A9\u5CDA\u9071\u1F60\u68B5\u5A07\u51C1\uD62D\u2B96\u3282\u08E7\uA3C7\u8010\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9423\uCAA4\uF71D\u49B8\u73F0\u6AED\u0521\u4036\uD008\u4D11\uDFE4\u3690\u7628\u1746\u302F\u8016\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u38D0\u411E\uEF0D\u9E66\u273C\u13FB\u95C2\u5BDD\u26F0\uD3E6\u986B\uE23A\uCB08\uAFCA\uBCD4\u801B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC4DE\uAF16\u2199\u92F5\uAFC4\uAA8C\uF874\u201C\uEB29\u888A\uADBC\u7BDB\uBEFB\uD51E\u49B7\u8021\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF0A8\u8420\uCE1E\u32BD\u9CE2\u2502\uD5D5\u84A6\uA2B6\u40D3\uBBFB\uB904\uFD69\u89EC\uD6D8\u8026\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC162\u6975\u18C0\u3D0B\uE20E\uB1FA\u82F5\u345F\uB3CE\u6797\uE94A\uFF8C\u4F50\uD0E0\u6436\u802C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5ABB\u46BF\u4AE2\u3CC8\u97D3\uE84C\u21E8\u8F63\u96B5\u901D\uB772\uAD9D\u9B43\uACA3\uF1D2\u8031\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC427\u7A66\uEF24\uB9C4\u387B\uC959\u2E96\uC043\uC682\uD7CF\u0BFF\u61CD\uE56A\u1FE1\u7FAC\u8037\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFCC8\u2D97\u9B27\u00B0\u5277\u768B\u1656\u34C5\uFFD4\uB96A\u6F71\u4345\u4F85\u2D46\u0DC3\u803D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDF14\uD81F\u14D2\u8365\u9365\u17F7\uE985\uAEDE\uC3C5\uFBA9\u841A\u49FC\u18ED\uD77C\u9C17\u8042\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0863\u682E\u9E11\uBEC6\uFB14\u6977\u7B1B\u1474\uC85E\u6C45\uB54F\u86F7\u9E95\u212E\u2AAA\u8048\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u781D\u1001\u080E\u9E86\u3561\u993E\u4B07\u6B99\uFE68\u1EFC\u1F7D\u6C9F\u5B0C\u0D09\uB97A\u804D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFA82\uB22F\u003A\u7407\uA74A\u6D20\uBB4D\u5629\u1F28\uEF1D\uB1CE\u171E\uE67D\u9DB7\u4887\u8053\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F9A\u154B\u0119\u9DC7\uA0F5\u864B\u0C3F\u2ADC\u4AA2\u08EE\u89F6\u94D5\uF6B0\uD5E5\uD7D2\u8058\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD44B\u365E\u03F4\u94D1\u266F\u125C\u99DA\uC40F\u2143\u472B\u8AB8\u2ED3\u5F0F\uB83F\u675B\u805E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1CC3\uBE54\uB4D5\u4C9B\uF0CE\u9923\u66F8\u8E5B\uF1A0\u378A\u2DE1\uB165\u10A1\u4770\uF722\u8063\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBBD6\u639B\u3638\u5CF7\u02BD\u79A0\u2B40\u930D\u0CAC\uA039\u9233\uB4AD\u1A12\u8624\u8726\u8069\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD451\u9B46\uFFD7\uD762\u248A\uF037\u4509\u7675\u1872\u66EB\uC5F9\uE54E\uA7AF\u7707\u1768\u806F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE5F9\uCC8D\u0911\u233E\uEA79\u6690\u0037\uF02C\u4AAA\uC11F\u4ECF\u4D20\u036B\u1CC7\uA7E8\u8074\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5D53\u1F78\uACC1\u3C5C\uB072\u09A2\uE643\u6DBF\uD1E4\u9BE2\uEF4D\u9BF3\u94DC\u7A0E\u38A5\u807A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCB2C\uE300\uC4E4\uDC2A\u8773\u9E82\u067D\u9FE6\u5D12\u3058\uAB22\u7068\uE142\u918A\uC9A0\u807F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB99E\u79C5\u9D56\u7889\u32D8\uACAF\u8FEF\uF0EB\uA66A\uC10E\u0A49\uA0CC\u8B83\u65E8\u5AD9\u8085\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA3A\uEAE4\uD299\uDFA0\u8619\u0885\u5F44\u9A87\u2767\u830F\u9BF6\u8409\u5430\uF9D4\uEC4F\u808A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u79F6\uD3E0\u7D37\u47DA\uE438\u014B\u713E\u8B22\uA8AA\uBC65\uB9CB\u3AA8\u1984\u4FFB\u7E04\u8090\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u655A\u7390\u8DAA\uFF7E\u9760\u989F\u1DA0\uD144\u3946\u28BA\u8C09\uF7D8\uD765\u6B09\u0FF6\u8096\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB7F0\u3DAA\uCB68\uFCDB\u3796\u9D53\uB24B\u212B\u3DB6\uBB70\u4F44\u4A8A\uA76A\u4DAD\uA226\u809B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u244F\uA773\u45C9\uAB94\uC866\u139D\u128A\u8712\uB773\uDD96\uDC50\u6699\uC0D4\uFA93\u3493\u80A1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2DBE\uF17D\u5640\u95DF\uBEF1\uDAE5\u7930\uC285\uA2DF\u4CCF\u72ED\u6E04\u7897\u7469\uC73F\u80A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA0E7\uC809\uE936\u9A33\u8ACA\uAC55\uFB22\u6765\u51BA\uC72E\uC7E0\uBA2D\u4157\uBDDC\u5A28\u80AC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF4FA\uBA4D\u55AC\u03C3\u1202\uB05F\u0261\u01F6\uFD20\uB6E6\u5719\u2533\uAB6C\uD999\uED4F\u80B1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6FA6\u08EF\uCB58\u2C64\u4EA4\uE241\u4A4A\u6816\u6AA4\u1784\uFA74\u534D\u64DF\uCA4F\u80B4\u80B7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA2E3\uC7BF\uDBAA\uAD82\u3D49\uA5B3\u0ABE\u6525\u6CCC\uD533\uC5C2\uFC41\u3970\u92AB\u1457\u80BD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4838\u109D\uB14B\uA1B8\u497D\u3A17\u9ECA\u533C\u3FDE\uED8F\u28BA\u34DC\u1297\u355B\uA838\u80C2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8A59\uE2CA\uE188\u86F4\u3CD2\u9F1B\u388D\u4704\u48C1\uA035\u575E\uB880\uF77F\uB50C\u3C56\u80C8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF542\u686D\u292A\u5B7E\u4887\u5B2D\uD595\u7E5E\u8C71\u0442\uF987\u32C1\u0D11\u146F\uD0B3\u80CD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1F8B\uD443\uD92D\u3896\u9D43\uBF68\uE58E\u1197\u5372\u5EB9\u222A\u890E\u95EC\u562F\u654D\u80D3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u70EC\u1891\u35DE\u1017\uA61A\u6EF6\uBE77\uC5F4\uD59A\u9CA9\u8EFD\u2462\uF26E\u7CFC\uFA25\u80D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7D4B\u2944\u250B\uEAE4\u6B38\u7EDD\u6893\u9BAD\u7FB0\u5AD5\u310F\u3B13\uA0AF\u8B85\u8F3B\u80DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA02\uCAFB\u5252\u235B\u23F0\u024F\u6C99\u9442\u6563\uEB61\uFEFA\u1A9D\u3C87\u8478\u248F\u80E4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB325\u0391\u88F1\u9BEA\uB012\u7AC4\u9BDD\u8518\uBF97\uD109\u1151\u718D\u7F8C\u6A83\uBA21\u80E9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8D94\u289D\u7174\uF586\uABF1\uDAFE\u53F8\uE184\uF04B\u2E25\u09DA\u9967\u4116\u4056\u4FF1\u80EF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7E6D\u05BF\uFB63\uB125\uD2F2\uEB20\u28B5\u8B6D\u6B0A\uACAA\uC640\uE0AD\u763E\u089F\uE5FF\u80F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7F7C\u9B72\u5DF8\uF1EB\u7E44\uCE7D\u61B5\u3707\u1283\u6B34\u5EDC\uD4EB\u31E1\uC60E\u7C4A\u80FA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5081\u4738\uDFFE\u97F6\u529C\u7F78\u25E0\u1185\u19E3\u8207\u7223\u8CCD\uA4A0\u7B51\u12D4\u8100\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC4D0\u3B39\u745D\u5301\u0568\uD5C9\uEFB7\u70F4\u4292\uB9CA\uBD6E\uF24E\u1CE1\u2B19\uA99C\u8105\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC85A\u6036\uB6F3\uADA5\uFFDE\uCA67\uFFC2\uA9C9\u654F\u14A6\u03AB\u0CEF\u06D4\uD814\u40A1\u810B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u01FC\u37A1\u2B12\u45FE\u0B0F\u0391\u96B9\u09EE\u9822\uD151\u4297\u4BF9\uEC6D\u84F1\uD7E5\u8110\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA8F0\u6B9A\u953C\uD499\u8AA9\u50A0\u0EF0\uB70C\uF15D\u966C\u372F\uD0D8\u756D\u3462\u6F67\u8116\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC996\u179C\uF11D\u215E\u1C29\u04FA\u5261\u135C\uE2EC\u7B7B\u31DB\uB979\u6760\uE915\u0726\u811C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8323\u3943\u9B1D\u717F\u6328\uFE95\u2808\uA771\u7047\uAB9C\u3B0E\u6ABD\uA59D\uA5BA\u9F24\u8121\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u95F2\u981C\u0E93\u6EBF\u18A9\u502E\u8AD7\uADA3\u1519\u6508\u88E9\uDAF8\u3148\u6D02\u3760\u8127\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDABF\u231E\uA10A\u5718\u370A\uD9D4\u742B\u8B2F\u122D\u1F46\u4682\uDC80\u2956\u419C\uCFDA\u812C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4B76\u21D9\uB377\u02E1\uFCE3\uF6BF\uA8BC\u1163\u027F\uA8D9\uAD73\u6846\uCA8B\u2638\u6892\u8132\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFA7F\u9145\uF1FA\uF9C7\u5654\u3035\u3C35\u9CEA\u1286\u1413\u724F\uE885\u6F7B\u1D88\u0188\u8138\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8244\uBCB9\uC4E3\u4794\u07D4\u89EB\u62EA\u6053\uF895\u519D\u8490\u8376\u9090\u2A3B\u9ABC\u813D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAEFB\u6124\u35AA\u91FE\uE61D\u936A\u3121\uA82B\uDE17\u5E25\u22B4\u661B\uC405\u4F02\u342E\u8143\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB28E\uCC33\u5ADB\u8AA3\uB0FB\uDEF6\u2801\u0093\uC6EE\uEF78\u430F\u0F11\uBDEC\u8E8E\uCDDE\u8148\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA941\uE6ED\uCA4A\u1AB6\u6F7C\u51B9\uAB21\u2555\uADC4\u944E\u5205\u9977\u502C\uEB90\u67CC\u814E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEC56\uF59D\uD0F8\uDDDF\u51C0\uD7A0\u1F1F\uDC94\u8260\u40D1\u463A\u07DE\u6A87\u68B8\u01F9\u8154\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6B9C\u2378\u55DD\u9518\u163D\u8BDE\uA3F2\u988D\u795F\u48DF\u0B67\u8F4A\u1A94\u08B8\u9C64\u8159\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7086\u9E87\uE237\u221C\u9207\uC631\uF07D\u4DB5\uAB9F\uCFE5\u4468\uE240\u8BC8\uCE40\u370C\u815F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* qint64_t T2_3[]: 64 entries */

        /* The following is a degree-18 polynomial generated by Sollya, with zero
           constant coefficient, which approximates log(1+z) for |z| < 2^-13,
           see sollya/approximations_r3.sollya.
           The coefficients of largest degree are first.
           The relative error is bounded by 2^-255.0786, and the absolute error by
           2^-268.1653 (according to Sollya).
           The coefficient of degree 18 has only one non-zero limb (hh),
           those of degree 11-17 have only two non-zero limbs (hh and hl),
           and the other ones have full 256-bit precision.
           Table obtained by output_P3() from the accompanying file qint.sage.
        */
        static qint64_t_table P_3 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B2F\u90F6\u39D4\uE38E\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD0F\u0334\u4300\uBBB3\uE1CF\uE1D4\uF1E1\uF0F0\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1E76\uA318\u33C5\uC176\u88B8\uFFFF\uFFFF\uFFFF\uFFFB\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u93BE\uB02F\u4426\u8F6A\u5088\u8888\u8888\u8888\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC980\u009F\u676C\u24A2\u9249\u4924\u2492\u9249\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u21F1\uA966\u89D5\uD8AB\u9D89\u89D8\uD89D\u9D89\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u192A\uA815\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE964\u899A\uBA2E\uA2E8\u2E8B\uE8BA\u8BA2\uBA2E\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u093E\u21BE\uFF4E\u1CEB\uDC51\u1418\u9148\u0CC4\uCCCD\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u683F\u7565\uC6F7\uFA2C\uED7D\uCEDB\uCE3D\uBA38\u38E3\uE38E\u8E38\u38E3\uE38E\u8E38\u38E3\uE38E\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1C58\u5491\uD587\u786B\u860A\u6072\uFFFC\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFC\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u2310\u6E1B\u8BCD\uF029\u0545\u1C93\u9248\u4924\u2492\u9249\u4924\u2492\u9249\u4924\u2492\u9249\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF089\u9485\u1A61\uD8B6\uAAB8\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\uD5EF\u3D01\u5D18\uCCC6\uCCD2\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uCCCC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA23C\uC3A6\uFFCD\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFD\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0B70\uAAB5\uAAA4\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u000D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\uFFFF\uFFFF\uFFFF\uFFFF\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* qint64_t P_3[]: 18 entries */

        /* The following is a degree-14 polynomial generated by Sollya,
           which approximates exp(z) for |z| < 0.00016923,
           see sollya/approximations_r3.sollya.
           The coefficients of largest degree are first.
           The absolute error is bounded by 2^-242.181, thus relative error bounded
           by 2^-242.181/exp(-0.00016923) < 2^-242.180.0
        */
        static qint64_t_table Q_3 => new qint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9429\uAF74\uA547\uC9CB\uFFDB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD7DB\uC73D\u309E\uB092\uFFDF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3F6D\u7803\uAB75\uCD9A\uBDA8\uC6C4\uC77F\u8F76\uFFE3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDCB9\uFD60\u37CB\u0B35\u1C7D\uAA27\u2B3F\uD732\uFFE6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE3D9\u554D\u69F6\u780B\uE397\uC4FA\u7DBB\u93F2\uFFEA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E66\u1A6A\u4474\u560E\u9C7D\uB639\u1D2A\uB8EF\uFFED\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u00CF\uD00D\u0D00\u00D0\uD00D\u0D00\u00D0\uD00D\uFFF0\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2936\u1525\uA7FA\uD236\u216B\u8F19\u8087\uCA5A\u00CE\uD00D\u0D00\u00D0\uD00D\u0D00\u00D0\uD00D\uFFF3\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u57E3\u6172\u9987\u800A\u2E60\uE6AC\uB60B\u0B60\u60B6\uB60B\u0B60\u60B6\uB60B\u0B60\u60B6\uB60B\uFFF6\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA714\uC535\uE687\u0F78\u6C5A\u0AC1\u8889\u8888\u8888\u8888\u8888\u8888\u8888\u8888\u8888\u8888\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u03D5\u51CD\uD4C2\u6B3A\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u499E\u374C\uC3DE\u4DF8\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uAAAA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE270\u1446\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE809\u262C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* qint64_t Q_3[]: 15 entries */

        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        /*
          Utility functions
        */

        // When x is a NaN, returns 1 if x is an sNaN and 0 if it is a qNaN
        static int is_signaling(double x) {
          b64u64_u _x = new() { f = x};

          return (_x.u & (1UL << 51)) == 0 ? 1 : 0;
        }

        /* Add a + b, such that *hi + *lo approximates a + b.
           Assumes |a| >= |b|.
           For rounding to nearest we have hi + lo = a + b exactly.
           For directed rounding, we have
           (a) hi + lo = a + b exactly when the exponent difference between a and b
               is at most 53 (the binary64 precision)
           (b) otherwise |(a+b)-(hi+lo)| <= 2^-105 min(|a+b|,|hi|)
               (see https://hal.inria.fr/hal-03798376)
           We also have |lo| < ulp(hi). */
        static void fast_two_sum(out double hi, out double lo, double a, double b) {
          double e;

          // assert (a == 0 || __builtin_fabs (a) >= __builtin_fabs (b));
          hi = a + b;
          e = hi - a; /* exact */
          lo = b - e; /* exact */
        }

        /* Algorithm 2 from https://hal.science/hal-01351529 */
        static void two_sum (out double s, out double t, double a, double b)
        {
          s = a + b;
          double a_prime = s - b;
          double b_prime = s - a_prime;
          double delta_a = a - a_prime;
          double delta_b = b - b_prime;
          t = delta_a + delta_b;
        }

        // Add a + (bh + bl), assuming |a| >= |bh|
        static void fast_sum(out double hi, out double lo, double a, double bh, double bl) {
          fast_two_sum(out hi, out lo, a, bh);
          /* |(a+bh)-(hi+lo)| <= 2^-105 |hi| and |lo| < ulp(hi) */
          lo += bl;
          /* |(a+bh+bl)-(hi+lo)| <= 2^-105 |hi| + ulp(lo),
             where |lo| <= ulp(hi) + |bl|. */
        }

        // Multiply exactly a and b, such that *hi + lo = a * b.
        static void a_mul(out double hi, out double lo, double a, double b) {
          hi = a * b;
          lo = __builtin_fma (a, b, -hi);
        }

        // Multiply a double with a double double : a * (bh + bl)
        static void s_mul (out double hi, out double lo, double a, double bh, double bl) {
          double s;

          a_mul (out hi, out s, a, bh); /* exact */
          lo = __builtin_fma (a, bl, s);
          /* the error is bounded by ulp(lo), where |lo| < |a*bl| + ulp(hi) */
        }

        // Returns (ah + al) * (bh + bl) - (al * bl)
        // We can ignore al * bl when assuming al <= ulp(ah) and bl <= ulp(bh)
        static void d_mul(out double hi, out double lo, double ah, double al, double bh, double bl) {
          double s, t;

          a_mul(out hi, out s, ah, bh);
          t = __builtin_fma(al, bh, s);
          lo = __builtin_fma(ah, bl, t);
        }

        static void d_square(out double hi, out double lo, double ah, double al) {
          double s, b = al + al;

          a_mul(out hi, out s, ah, ah);
          lo = __builtin_fma(ah, b, s);
        }

        static long dtoi(double x) { return (long)x; }

        // Returns 1 if x is an integer
        static int is_int(double x) { return x == roundeven_finite (x) ? 1 : 0; }

        // Returns (e, m) such that m is odd and x = 2^E \times m
        static void extract(out long e, out ulong m, double x) {
          b64u64_u _x = new() { f = x};

          e = (long)((_x.u >> 52) & 0x7ff);
          m = (_x.u & (~0UL >> 12)) + (e != 0 ? (1UL << 52) : 0);
          int t = __builtin_ctzll(m);
          m = m >> t;
          e = e + t - (0x433 - (e == 0 ? 1 : 0));
        }

        // Rounds a dint64_t value to 54 bits, a shortcut is taken as in `exact_pow`, we
        // only consider numbers that end with only ones or only zeroes
        static void round_54(out long G, out long k, in dint64_t x) {
          G = x.ex - 53;
          k = (long)((x.hi >> 10) + ((x.hi >> 9) & 0x1));
        }

        // Multiply x by 2^e
        static void pow2(ref double x, long e) {
          if ((e & 0x1) != 0)
            x *= 2.0;

          b64u64_u e2 = new() { u = ((ulong)((e >> 1) + 0x3ff) & 0x7ff) << 52};
          x = (x * e2.f) * e2.f;
        }

        // Convert a dint64_t value to an integer, rounding towards zero
        static long dint_toi(in dint64_t a) {
          if (a.ex < 0)
            return 0L;

          long r = (long)(a.hi >> (int)(63 - a.ex));

          return a.sgn != 0 ? -r : r;
        }

        // round a, assuming a is in the subnormal range
        // exact is non-zero iff x^y is exact
        static double dint_tod_subnormal(ref dint64_t a, int exact) {
          // (the C works out below whether to raise underflow)
          double ret = 0;

          ulong ex = (ulong)(-(1011 + a.ex)); // ex >= 12
          // we have to shift right hi,lo by ex bits so that the least significant
          // bit of hi corresponds to 2^-1074 (the number of extra bits is
          // -1022 - a.ex, and we add 11 = 64 - 53 since hi has 64 bits)

          ulong rb, sb;

          if (ex >= 64) { // all bits disappear: |a| < 2^-1074
            // (the C switches on the rounding mode here: .NET rounds to nearest)
              rb = (a.hi >> 63);        // only used when e=64
              sb = (a.hi << 1) | a.lo; // idem
              ret = (ex > 64 || rb == 0 || sb == 0) ? +0.0 : 5e-324;
              ret = (a.sgn != 0) ? -ret : ret;
            goto end;
          }

          // now ex < 64
          ulong hi;
          hi = a.hi >> (int)ex;
          rb = (a.hi >> (int)(ex - 1)) & 0x1; // round bit
          sb = (a.hi << (int)(65 - ex)) != 0 || a.lo != 0 ? 1UL : 0UL; // sticky bit

          // (the C switches on the rounding mode here: .NET rounds to nearest)
            // if ex=12 there is no underflow when hi rounds to 2^52 and rb=1
            // and the next bit is 1 too
            hi += sb != 0 ? rb : hi & rb;
            // (the C works out here whether to raise underflow)

          // now hi <= 2^52 stores the low bits of the result (up to sign)
          // (if hi has overflowed in 2^52 this is exactly what we want)

          b64u64_u v = new() { u = hi};
          v.u |= a.sgn << 63;
          ret = v.f;

         end:
          // (the C raises underflow here where the result is not exact)

          return ret;
        }

        // Convert a dint64_t value to a double
        // exact is non-zero iff x^y is exact
        static double dint_tod(ref dint64_t a, int exact) {
          if ((a.ex < -1022))
            return dint_tod_subnormal (ref a, exact);

          // r is the significand in [1,2)
          b64u64_u r = new() { u = (a.hi >> 11) | (0x3ffL << 52)};

          // round r
          double rd = 0.0;
          if (((a.hi >> 10) & 0x1) != 0)
            rd += 1.1102230246251565e-16;

          if ((a.hi & 0x3ff) != 0 || a.lo != 0)
            rd += 5.551115123125783e-17;

          if (a.sgn != 0)
            rd = -rd;

          r.u = r.u | a.sgn << 63;
          r.f += rd;

          b64u64_u e = default;

          if (a.ex > -1023) { // The result is a normal double
            if (a.ex > 1023) {
              if (a.ex == 1024) { // 2^1024 <= |a| < 2^1025
                r.f = r.f * 2.0;
                e.f = 8.98846567431158e+307;
              } else { // |a| >= 2^1025
                r.f = 1.7976931348623157e+308;
                e.f = 1.7976931348623157e+308;
              }
            }
            else
              e.u = (ulong)(((a.ex + 1023) & 0x7ff) << 52);
          } else { // subnormal case
            // (the C raises underflow here where the result is not exact)
            if (a.ex < -1074) {
              if (a.ex == -1075) {
                r.f = r.f * 0.5;
                e.f = 5e-324;
              } else {
                r.f = 5e-324;
                e.f = 5e-324;
              }
            } else {
              e.u = (ulong)(1L << (int)(a.ex + 1074));
            }
          }

          return r.f * e.f;
        }

        // Convert a double to the corresponding qint64_t value
        static void qint_fromd (ref qint64_t a, double b) {
          fast_extract (out a.ex, out a.hh, b);

          /* |b| = 2^(ex-52)*hi */

          uint t = (uint)__builtin_clzll (a.hh);

          a.sgn = b < 0.0 ? 1UL : 0UL;
          a.ex = a.ex - (t > 11 ? t - 12 : 0);
          a.hh = a.hh << (int)t;
          a.lh = 0;
          a.hl = 0;
          a.ll = 0;
          /* b = 2^ex*hh/2^64 where 1 <= hh/2^63 < 2 */
        }

        // Convert a qint64_t value to an integer
        static long qint_toi(in qint64_t a) {
          if (a.ex < 0)
            return 0L;

          long r = (long)(a.hh >> (int)(63 - a.ex));

          return a.sgn != 0 ? -r : r;
        }

        static void subnormalize_qint(ref qint64_t a) {
          if (a.ex > -1023)
            return;

          ulong ex = (ulong)(-(1011 + a.ex));

          ulong hi = a.hh >> (int)ex;
          ulong md = (a.hh >> (int)(ex - 1)) & 0x1;
          ulong lo = (a.hh & (~0UL >> (int)ex)) != 0 || a.hl != 0 || a.lh != 0 || a.ll != 0 ? 1UL : 0UL;

          // (the C switches on the rounding mode here: .NET rounds to nearest)
            hi += lo != 0 ? md : hi & md;

          a.hh = hi << (int)ex;
          a.hl = 0;
          a.lh = 0;
          a.ll = 0;

          if (a.hh == 0) {
            a.ex++;
            a.hh = (1UL << 63);
          }
        }

        // Convert a dint64_t value to a double
        static double qint_tod(ref qint64_t a) {
          subnormalize_qint(ref a);

          b64u64_u r = new() { u = (a.hh >> 11) | (0x3ffL << 52)};

          double rd = 0.0;
          if ((a.hh & 0x400) != 0)
            rd += 1.1102230246251565e-16;

          if ((a.hh & 0x3ff) != 0 || a.hl != 0 || a.lh != 0 || a.ll != 0)
            rd += 5.551115123125783e-17;

          if (a.sgn != 0)
            rd = -rd;

          r.u = r.u | a.sgn << 63;
          r.f += rd;

          b64u64_u e = default;

          if (a.ex > -1023) { // The result is a normal double
            if (a.ex > 1023)
              if (a.ex == 1024) {
                r.f = r.f * 2.0;
                e.f = 8.98846567431158e+307;
              } else {
                r.f = 1.7976931348623157e+308;
                e.f = 1.7976931348623157e+308;
              }
            else
              e.u = (ulong)(((a.ex + 1023) & 0x7ff) << 52);
          } else { // subnormal case
            // (the C raises FE_UNDERFLOW here)
            if (a.ex < -1074) {
              if (a.ex == -1075) {
                r.f = r.f * 0.5;
                e.f = 5e-324;
              } else {
                r.f = 5e-324;
                e.f = 5e-324;
              }
            } else {
              e.u = (ulong)(1L << (int)(a.ex + 1074));
            }
          }

          return r.f * e.f;
        }

        /*
          Approximation tables
        */

        /* for 181 <= i <= 362, r[i] = _INVERSE[i-181] is a 9-bit approximation of
           1/x[i], where i*2^-8 <= x[i] < (i+1)*2^-8.0
           More precisely r[i] is a 9-bit value such that r[i]*y-1 is representable
           exactly on 53 bits for for any y, i*2^-8 <= y < (i+1)*2^-8.0
           Moreover |r[i]*y-1| < 0.0040283203125.0
           Table generated with the accompanying pow.sage file,
           with l=inverse_centered(k=8,prec=9,maxbits=53,verbose=false) */
        static DoubleTable _INVERSE => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u9000\u3FF6\u0000\u0000\u7000\u3FF6\u0000\u0000\u5000\u3FF6\u0000\u0000\u3000\u3FF6\u0000\u0000\u1000\u3FF6\u0000\u0000\uF000\u3FF5\u0000\u0000\uE000\u3FF5\u0000\u0000\uC000\u3FF5\u0000\u0000\uA000\u3FF5\u0000\u0000\u8000\u3FF5\u0000\u0000\u6000\u3FF5\u0000\u0000\u4000\u3FF5\u0000\u0000\u3000\u3FF5\u0000\u0000\u1000\u3FF5\u0000\u0000\uF000\u3FF4\u0000\u0000\uE000\u3FF4\u0000\u0000\uC000\u3FF4\u0000\u0000\uA000\u3FF4\u0000\u0000\u8000\u3FF4\u0000\u0000\u7000\u3FF4\u0000\u0000\u5000\u3FF4\u0000\u0000\u4000\u3FF4\u0000\u0000\u2000\u3FF4\u0000\u0000\u0000\u3FF4\u0000\u0000\uF000\u3FF3\u0000\u0000\uD000\u3FF3\u0000\u0000\uC000\u3FF3\u0000\u0000\uA000\u3FF3\u0000\u0000\u9000\u3FF3\u0000\u0000\u7000\u3FF3\u0000\u0000\u6000\u3FF3\u0000\u0000\u4000\u3FF3\u0000\u0000\u3000\u3FF3\u0000\u0000\u2000\u3FF3\u0000\u0000\u0000\u3FF3\u0000\u0000\uF000\u3FF2\u0000\u0000\uD000\u3FF2\u0000\u0000\uC000\u3FF2\u0000\u0000\uB000\u3FF2\u0000\u0000\u9000\u3FF2\u0000\u0000\u8000\u3FF2\u0000\u0000\u7000\u3FF2\u0000\u0000\u5000\u3FF2\u0000\u0000\u4000\u3FF2\u0000\u0000\u3000\u3FF2\u0000\u0000\u1000\u3FF2\u0000\u0000\u0000\u3FF2\u0000\u0000\uF000\u3FF1\u0000\u0000\uE000\u3FF1\u0000\u0000\uC000\u3FF1\u0000\u0000\uB000\u3FF1\u0000\u0000\uA000\u3FF1\u0000\u0000\u9000\u3FF1\u0000\u0000\u7000\u3FF1\u0000\u0000\u6000\u3FF1\u0000\u0000\u5000\u3FF1\u0000\u0000\u4000\u3FF1\u0000\u0000\u3000\u3FF1\u0000\u0000\u2000\u3FF1\u0000\u0000\u0000\u3FF1\u0000\u0000\uF000\u3FF0\u0000\u0000\uE000\u3FF0\u0000\u0000\uD000\u3FF0\u0000\u0000\uC000\u3FF0\u0000\u0000\uB000\u3FF0\u0000\u0000\uA000\u3FF0\u0000\u0000\u9000\u3FF0\u0000\u0000\u8000\u3FF0\u0000\u0000\u7000\u3FF0\u0000\u0000\u6000\u3FF0\u0000\u0000\u5000\u3FF0\u0000\u0000\u4000\u3FF0\u0000\u0000\u3000\u3FF0\u0000\u0000\u2000\u3FF0\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FF0\u0000\u0000\uD000\u3FEF\u0000\u0000\uB000\u3FEF\u0000\u0000\u9000\u3FEF\u0000\u0000\u7000\u3FEF\u0000\u0000\u5000\u3FEF\u0000\u0000\u3000\u3FEF\u0000\u0000\u1000\u3FEF\u0000\u0000\u0000\u3FEF\u0000\u0000\uE000\u3FEE\u0000\u0000\uC000\u3FEE\u0000\u0000\uA000\u3FEE\u0000\u0000\u8000\u3FEE\u0000\u0000\u6000\u3FEE\u0000\u0000\u5000\u3FEE\u0000\u0000\u3000\u3FEE\u0000\u0000\u1000\u3FEE\u0000\u0000\uF000\u3FED\u0000\u0000\uD000\u3FED\u0000\u0000\uC000\u3FED\u0000\u0000\uA000\u3FED\u0000\u0000\u8000\u3FED\u0000\u0000\u7000\u3FED\u0000\u0000\u5000\u3FED\u0000\u0000\u3000\u3FED\u0000\u0000\u2000\u3FED\u0000\u0000\u0000\u3FED\u0000\u0000\uE000\u3FEC\u0000\u0000\uD000\u3FEC\u0000\u0000\uB000\u3FEC\u0000\u0000\u9000\u3FEC\u0000\u0000\u8000\u3FEC\u0000\u0000\u6000\u3FEC\u0000\u0000\u5000\u3FEC\u0000\u0000\u3000\u3FEC\u0000\u0000\u2000\u3FEC\u0000\u0000\u0000\u3FEC\u0000\u0000\uF000\u3FEB\u0000\u0000\uD000\u3FEB\u0000\u0000\uC000\u3FEB\u0000\u0000\uA000\u3FEB\u0000\u0000\u9000\u3FEB\u0000\u0000\u7000\u3FEB\u0000\u0000\u6000\u3FEB\u0000\u0000\u4000\u3FEB\u0000\u0000\u3000\u3FEB\u0000\u0000\u1000\u3FEB\u0000\u0000\u0000\u3FEB\u0000\u0000\uE000\u3FEA\u0000\u0000\uD000\u3FEA\u0000\u0000\uC000\u3FEA\u0000\u0000\uA000\u3FEA\u0000\u0000\u9000\u3FEA\u0000\u0000\u7000\u3FEA\u0000\u0000\u6000\u3FEA\u0000\u0000\u5000\u3FEA\u0000\u0000\u3000\u3FEA\u0000\u0000\u2000\u3FEA\u0000\u0000\u1000\u3FEA\u0000\u0000\uF000\u3FE9\u0000\u0000\uE000\u3FE9\u0000\u0000\uD000\u3FE9\u0000\u0000\uC000\u3FE9\u0000\u0000\uA000\u3FE9\u0000\u0000\u9000\u3FE9\u0000\u0000\u8000\u3FE9\u0000\u0000\u6000\u3FE9\u0000\u0000\u5000\u3FE9\u0000\u0000\u4000\u3FE9\u0000\u0000\u3000\u3FE9\u0000\u0000\u1000\u3FE9\u0000\u0000\u0000\u3FE9\u0000\u0000\uF000\u3FE8\u0000\u0000\uE000\u3FE8\u0000\u0000\uD000\u3FE8\u0000\u0000\uB000\u3FE8\u0000\u0000\uA000\u3FE8\u0000\u0000\u9000\u3FE8\u0000\u0000\u8000\u3FE8\u0000\u0000\u7000\u3FE8\u0000\u0000\u6000\u3FE8\u0000\u0000\u4000\u3FE8\u0000\u0000\u3000\u3FE8\u0000\u0000\u2000\u3FE8\u0000\u0000\u1000\u3FE8\u0000\u0000\u0000\u3FE8\u0000\u0000\uF000\u3FE7\u0000\u0000\uE000\u3FE7\u0000\u0000\uC000\u3FE7\u0000\u0000\uB000\u3FE7\u0000\u0000\uA000\u3FE7\u0000\u0000\u9000\u3FE7\u0000\u0000\u8000\u3FE7\u0000\u0000\u7000\u3FE7\u0000\u0000\u6000\u3FE7\u0000\u0000\u5000\u3FE7\u0000\u0000\u4000\u3FE7\u0000\u0000\u3000\u3FE7\u0000\u0000\u2000\u3FE7\u0000\u0000\u1000\u3FE7\u0000\u0000\u0000\u3FE7\u0000\u0000\uF000\u3FE6\u0000\u0000\uE000\u3FE6\u0000\u0000\uD000\u3FE6\u0000\u0000\uC000\u3FE6\u0000\u0000\uB000\u3FE6\u0000\u0000\uA000\u3FE6")); /* double _INVERSE[182]: 182 values */

        /* For 181 <= i <= 362, (h,l) = _LOG_INV[i-181] is a double-double nearest
           approximation of -log(r) for r=_INVERSE[i-181], h being an integer
           multiple of 2^-42.0
           Since |l| < 2^-43, the maximal error is 1/2 ulp(l) <= 2^-97.0 */
        static DoubleRows _LOG_INV => new DoubleRows(Intrinsics.ConstantData("\u9000\u70A7\uFF30\uBFD5\u5039\u9F10\u9E43\uBD2E\uD000\uB0F4\uA42A\uBFD5\uBA69\u2DF7\u63AF\u3CDE\uD000\uC3AD\u48A2\uBFD5\u1CF7\u6308\u167E\uBD23\u0000\u3260\uEC97\uBFD4\uD104\uAF04\u4D7A\uBD23\u1000\u8040\u9006\uBFD4\u0F8C\uFE1A\uBCCF\u3D38\uF000\u2A04\u32EF\uBFD4\u15AD\u9317\uB129\u3D3F\uA000\u8686\u0430\uBFD4\uF7D3\u3049\u8EF4\uBD3F\u4000\u5569\uA64C\uBFD3\u35D0\uBCD7\uA71C\uBD37\u8000\u9A98\u47DD\uBFD3\u8092\uD4C5\u594D\u3D25\u2000\uBAE1\uE8E2\uBFD2\u2BD8\u99B7\u7B1E\u3D26\u8000\u13DE\u895A\uBFD2\u13F0\uD24C\u8D7A\uBD3A\u8000\uFBCF\u2941\uBFD2\u0963\uF5EB\u6976\u3D3A\uA000\u9E48\uF8FF\uBFD1\uBE77\u040C\u946C\uBD27\u2000\u2DD4\u980D\uBFD1\u1C9A\u7A36\u7B3A\uBD2B\uB000\u0293\u3687\uBFD1\u7123\u99D6\u3E84\u3D3D\u5000\uF9AE\u058B\uBFD1\u52CD\u817D\uAB9D\u3D34\u9000\uE273\uA324\uBFD0\u030E\u7EF4\u6BEE\uBD0C\uD000\u94B4\u4025\uBFD0\u2D7F\u9EF4\u36B8\uBCF0\u4000\u6D5E\uB918\uBFCF\u3C87\uAB99\u572A\u3D0D\u8000\u564B\u550A\uBFCF\u02FE\uA092\u23E3\u3D23\u6000\u52AA\u8C02\uBFCE\uE6FF\u80E8\u805B\u3D26\u0000\u6E2B\u2707\uBFCE\u003C\u2AF0\u342C\u3D3A\uC000\u6B4F\u5C21\uBFCD\u681B\uBBCA\uBA91\u3D21\uA000\uC79A\u8FF7\uBFCC\u8434\u689F\u794F\u3D27\u2000\u558C\u2968\uBFCC\u8A40\uDEE3\uFD73\u3D2C\uC000\u9E8F\u5B51\uBFCB\u1F31\uEC01\uB722\u3D34\uC000\u4E80\uF3C9\uBFCA\u9066\u3FCD\u4E63\u3CBA\uC000\u1FE2\u23BC\uBFCA\u9F0B\u91DC\u39CD\u3D35\u0000\u2E7E\uBB36\uBFC9\u0FFC\uA1CE\uF2A8\u3D21\u6000\uDE88\uE928\uBFC8\u72D5\uB13D\u8154\uBD3A\uC000\u6520\u7FA0\uBFC8\u02FC\u4012\u2120\uBD32\uE000\u0210\uAB89\uBFC7\u4A58\u7253\uDB90\u3D2B\u4000\uF540\u40F8\uBFC7\u8AA1\u9901\uB66C\u3D30\uE000\uE719\uD60F\uBFC6\u4767\u5713\uC6E5\u3D3B\uA000\u70A7\uFF30\uBFC5\uEBF2\u183B\u586F\u3D38\u2000\uD998\u9338\uBFC5\u5D4A\uB755\uBA68\uBCF0\u6000\uF39A\uBA36\uBFC4\u19E5\uB3F2\u354B\u3D34\u8000\u6CCB\u4D2B\uBFC4\u783C\u6135\u0CC1\u3D17\uC000\uB0EC\uDFC2\uBFC3\uC13F\u62B8\uA72A\uBD28\u8000\u18E4\u03D7\uBFC3\uCB05\uCE3E\u80B5\u3CD6\u0000\uF820\u9552\uBFC2\u1DFC\uF447\uB967\u3D35\u6000\u190A\u266F\uBFC2\uE7F6\uB840\uD20A\u3D24\u4000\u8467\u4785\uBFC1\uC750\u1027\u6345\uBD15\u8000\u7CD0\uD77E\uBFC0\uF482\u2EE2\uB2CD\uBD3C\u6000\u12CA\u6715\uBFC0\u0A3D\u9CDC\u4757\u3D2A\u8000\uC011\u0A30\uBFBF\u8E91\u8336\u599E\u3D3D\u0000\u6E2B\u2707\uBFBE\u003C\u2AF0\u342C\u3D2A\uC000\uD66C\u4313\uBFBD\u5713\u7913\u4543\u3D29\uC000\u8F5B\u5E54\uBFBC\uBE06\u585F\u0C57\uBD1D\uC000\u3A4A\u926D\uBFBA\u2A9C\u0BD2\u6365\uBD35\u4000\u4620\uAB42\uBFB9\u7061\u2678\uA648\u3D28\u8000\uD631\uC345\uBFB8\u2A66\uACB4\u20F5\uBD3B\u0000\u6D7B\uDA76\uBFB7\uC89B\u4480\uCC84\uBD32\u4000\uA937\u0658\uBFB6\uC4F8\uDEE9\uC3B1\uBD30\u0000\u3F06\u1B07\uBFB5\u686A\u278E\u3F69\uBD38\u4000\uBEA6\u2EDC\uBFB4\u9ACD\uEA7C\uC0EE\uBD1B\uC000\u961B\u41D7\uBFB3\u7610\u9983\uD092\uBD31\u0000\u2F0A\u53F6\uBFB2\uA701\uFB69\u16F8\uBD34\u8000\uEEA3\u6536\uBFB1\uA309\u768F\u7C5E\u3D14\u8000\uC011\u0A30\uBFAF\u8E91\u8336\u599E\u3D2D\u0000\u8ADB\u276B\uBFAD\u64B0\uC78A\uA423\uBD16\u8000\u7119\u42DD\uBFAB\u704C\uE5D6\u827A\u3D1C\u0000\u0EC9\u5C83\uBFA9\uFEB8\u97C5\u1482\u3D2C\u0000\uF633\u7458\uBFA7\uAF09\uE586\u81DC\u3D31\u0000\uAFC9\u8A5B\uBFA5\uAD39\u9570\u2B73\u3D2B\u8000\uB9FE\u9E87\uBFA3\u9015\u80AD\uAFD4\uBD3E\u0000\u8924\uB0D9\uBFA1\u89BB\u9AE8\u401E\u3D33\u0000\u0E78\u829B\uBF9F\u09E4\u7C7E\u8026\uBD29\u0000\u27B0\u9FC0\uBF9B\u922A\u0AE6\u9A01\u3D3B\u0000\u07D6\uB91B\uBF97\uACE4\uB602\uB955\u3D33\u0000\u4347\uCEA4\uBF93\uA40B\u32D6\uA2C4\u3D36\u0000\uB0FC\uC0A8\uBF8F\uA69C\uF6D3\u1E7C\uBCDF\u0000\u5F82\uDC47\uBF87\uA1F5\u5B5D\uB124\u3D3E\u0000\u6B10\uE02A\uBF7F\u40E4\u0DDA\uE23F\uBD19\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1458\u1212\u3F78\u3F27\u8297\uD503\u3D1A\u0000\uF968\u1929\u3F84\u1368\u55D0\u77C7\u3D19\u0000\u84C8\u3173\u3F8C\uB9FE\uFCEF\u1F33\uBD34\u0000\u1FEA\u28FB\u3F92\u91FE\u2849\u13E3\u3D27\u0000\u7869\u3D61\u3F96\u6542\u8959\uABF3\u3D07\u0000\u48C6\u55F5\u3F9A\u03C9\u9F2D\uE070\uBD2D\u0000\u2814\u72BF\u3F9E\u4D47\u4977\uD751\uBD28\u8000\u89E7\u415D\u3FA0\uC516\uF461\uDDC7\uBD3D\u0000\u2F8D\u52F3\u3FA2\uB67B\uE021\u3E9A\u3D28\u0000\uD42E\u66AE\u3FA4\uFD28\u75BD\u1673\uBD2C\u8000\uF2D4\u7C94\u3FA6\uCA0C\u827C\uAC20\u3D3D\u8000\u149F\u94AA\u3FA8\u7661\u8BE9\uA19A\u3D39\u0000\uD0FB\uAEF2\u3FAA\uB42E\u353B\uFC1A\u3D20\u0000\uFC69\uBCEB\u3FAB\u7C2A\u8C31\uBF86\uBD17\u0000\uDC68\uDA8A\u3FAD\uE42F\u64D9\uB1AC\uBD21\u8000\u11AB\uFA69\u3FAF\u1A8F\u9838\u008C\u3D23\u0000\uB3CB\u0E45\u3FB1\u3465\u284A\uCF69\uBD37\u4000\u5C78\u207B\u3FB2\uC7BF\uFC10\u9D8C\u3D34\u0000\uA447\uAA04\u3FB2\uCB41\uA8B1\uA48B\u3D37\u0000\uA7D2\uBDF5\u3FB3\u5895\uAD12\u9BD0\uBD31\u8000\u5D20\uD311\u3FB4\uE1EF\u82F4\u3A25\uBCF5\u0000\u050E\u5E10\u3FB5\uC72E\u0C53\u1D74\u3D0C\u4000\u8936\u74F0\u3FB6\u3302\u4C9D\u7999\u3D3A\u8000\u263D\u8D02\u3FB7\u9FB7\u94B6\u9B57\u3D06\u0000\u2F41\u197E\u3FB8\u0041\u60D2\u0FE4\uBD3C\u4000\u5D59\u335E\u3FB9\u47DA\u3ABD\u115C\u3D23\uC000\u40B1\u4E76\u3FBA\u07C8\uB944\u42B6\uBD0E\u0000\uEE5B\uDC77\u3FBA\u1904\u09C3\u73B2\uBD35\uC000\u769F\uF968\u3FBB\u4283\u8D82\u218C\u3D24\u8000\u8821\u1797\u3FBD\uBEED\uB5EF\u6433\u3D33\u4000\u6384\uA727\u3FBD\u1733\u1FA7\u8940\u3D1A\u0000\u830A\uC739\u3FBE\uDD10\uA80C\u1FCB\u3D31\u0000\u7D90\u57BC\u3FBF\uB04E\u9EA8\u6A6C\u3D17\uE000\u0A51\u3CDC\u3FC0\uFC5C\uF169\u1A9C\u3D38\u4000\uB59E\u8598\u3FC0\u902C\u7009\uE5DD\uBD27\uE000\u8227\u178E\u3FC1\u07F2\uCE2D\uEF78\u3D21\u2000\u024B\u60C8\u3FC1\u9E3D\uA900\uC2D2\u3D2E\u6000\u25F2\uF3B9\u3FC1\u3633\u9B08\uF74E\uBD15\uC000\u2A49\u3D71\u3FC2\uDF5C\u8FD3\u0D23\u3D10\u8000\u0C86\uD161\u3FC2\uB4A1\uCB81\u9D6C\u3D03\u4000\u4D3A\u1B99\u3FC3\u0810\uE3A5\u098E\u3D3F\u0000\u6758\uB08B\u3FC3\u20FB\uF293\uADE8\uBD3A\u2000\uA599\uFB45\u3FC3\uE559\uC0CA\u9713\u3D31\uC000\u8333\u913D\u3FC4\u24C4\u5581\u3E43\uBD35\uC000\u897B\uDC7B\u3FC4\uFF0F\u0AE1\u79B6\u3D0C\u8000\uC901\u737C\u3FC5\u87F6\uA6B8\uBAA7\u3D39\u4000\u6B54\uBF40\u3FC5\u981C\uEB68\u7023\uBD12\u2000\uBE8C\u574E\u3FC6\uF462\u34F0\u8C1D\uBD39\uE000\uDABB\uA399\u3FC6\u15A6\uE66A\uF934\uBD38\u6000\u8B75\uF012\u3FC6\uEF0F\u0D31\u7739\u3D35\u4000\u8544\u898D\u3FC7\uAF3F\uE3DB\uE67B\u3D38\u6000\u3CAF\uD690\u3FC7\u01D7\u17C3\uC06B\uBD24\uE000\u3750\u7121\u3FC8\uAF75\u42F9\u28EB\u3D33\u0000\uEB39\uBEAF\u3FC8\u2CD1\uAAE9\u3D54\uBD07\uC000\uB9FC\u0C6D\u3FC9\uD7CA\u7718\u35F5\uBD19\uA000\u8DEB\uA877\u3FC9\uC390\u3EFE\u70FA\u3D34\uA000\u0708\uF6C4\u3FC9\u3F43\u4BCD\u37D9\uBD33\uA000\u82E6\u4540\u3FCA\u7171\uC81F\u0A77\u3D36\u2000\u6F67\uE2CA\u3FCA\uF550\uAE54\uA8D5\u3D37\uC000\u575B\u31D8\u3FCB\u63CB\u562A\u794E\u3D3C\u2000\u30B8\u8117\u3FCB\uD768\u3B9C\u9068\u3D1E\uE000\u383B\uD087\u3FCB\u12B6\u5954\u4BC4\uBD2D\u0000\uC6F0\u6FFB\u3FCC\u9D43\uD3A6\uE138\u3D3E\u4000\uC9DB\uC000\u3FCC\uAFF9\u5D57\u6D58\uBD1D\u6000\uF265\u1037\u3FCD\uF6E4\u75B6\u4A7E\uBD08\u8000\uB0D4\uB13D\u3FCD\u27E6\u8475\u806A\u3D32\u6000\uC623\u020C\u3FCE\u1424\uADB9\u2B00\uBD25\u2000\uFFE7\u530E\u3FCE\u7C18\uB13F\uDBDB\uBD3F\uA000\u9F04\uA444\u3FCE\u2A36\u6373\uE916\u3D35\u0000\u134E\u474B\u3FCF\u7B5E\uF1DF\uAE49\uBD3B\uC000\u6CB3\u991C\u3FCF\uC834\uCD7C\u0D04\uBD39\u0000\u33EA\uEB22\u3FCF\u938B\uDE00\u3418\u3D2F\uC000\u5626\u1EAE\u3FD0\u85AE\uFADE\u43DC\u3D3A\u8000\u0CDE\u47E6\u3FD0\u7F3C\u0D39\uBDF1\u3D2D\uC000\u72E6\u9AA5\u3FD0\u4342\uE173\u50A1\u3D3B\u6000\u6761\uC42D\u3FD0\uEAE9\u163C\u188B\u3D27\u8000\u60B7\uEDD0\u3FD0\u35F5\u2D84\u19B5\u3D00\uE000\u8227\u178E\u3FD1\u07F2\uCE2D\uEF78\u3D31\u7000\uEF36\u4167\u3FD1\uAAF5\u824D\u0C07\u3D3E\u0000\uCBAD\u6B5C\u3FD1\u74BF\u042D\u3299\uBD32\u7000\u635A\uBF99\u3FD1\u2125\u575C\uAC89\uBD31\uA000\u6788\uE9E1\u3FD1\uB65E\uD3C8\u2EAE\uBD38\uC000\u6D0E\u1445\u3FD2\u28A3\u28B7\uAF04\uBD3C\uC000\u991E\u3EC5\u3FD2\uE522\u48A2\uDBE4\uBD36\uE000\u1134\u6962\u3FD2\u2625\u1052\uB61F\uBD31\u7000\uFB18\u941A\u3FD2\uE28B\uB730\u10C2\uBD32\u9000\u7CDC\uBEF0\u3FD2\u04F4\u4A50\u9CFA\u3D2A\u6000\uE1D3\u14F1\u3FD3\u3CB8\uD321\uE27A\uBD28\uD000\u12AE\u401E\u3FD3\u291D\u556E\u7C73\uBD31\u1000\u76BE\u6B67\u3FD3\u77C8\uB0F1\u6ECD\u3D11\uC000\u359B\u96CE\u3FD3\u663D\u5663\u839C\uBD05\u3000\u7733\uC252\u3FD3\uBD5C\uB606\u3B54\u3D18\u7000\u63C1\uEDF4\u3FD3\u2C3F\u297F\u067C\uBD3F\uF000\u23D5\u19B4\u3FD4\uE3EC\u226D\uE379\uBD3C\uA000\uE053\u4591\u3FD4\u3D88\u9292\uE958\uBD06\uC000\uC271\u718D\u3FD4\u14C5\uFB4C\u6C18\u3D30\uC000\uF3BC\u9DA7\u3FD4\u4B9A\u4DAF\u7B33\u3D30\u3000\u9E17\uC9E0\u3FD4\uD8A4\u1B0A\u2089\uBD2E\uA000\uEBBA\uF637\u3FD4\u24B9\uCB31\uC158\uBD3F\uA000\u0738\u22AE\u3FD5\uC759\u8164\uBE70\u3D2E\uE000\u1B7B\u4F43\u3FD5\u0952\uC091\u8954\u3D1A\uD000\u53C8\u7BF7\u3FD5\u40EF\uEE5D\uADED\u3D1F\uE000\uDBBE\uA8CA\u3FD5\uECF8\u0AF7\uC79B\uBCF7\u6000\uDF59\uD5BD\u3FD5\u65DC\u08A4\u0B2A\uBD0A\u9000\u8AF0\u02D0\u3FD6\u3F65\u76DF\uBE91\u3D1E\uB000\u0B3A\u3003\u3FD6\uAE00\uE731\uB623\uBD2D"), 2); /* double _LOG_INV[182][2]: 364 values */

        /* For 0 <= i < 64, T1[i] = (h,l) such that h+l is the best double-double
           approximation of 2^(i/64). The approximation error is bounded as follows:
           |h + l - 2^(i/64)| < 2^-107.0 */
        static DoubleRows T1 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u8061\u3E77\u2C9A\u3FF0\u085D\u535B\u9083\uBC71\u8574\uD315\u59B0\u3FF0\uB465\uA475\u73E2\u3C8D\u9BC8\u1875\u8745\u3FF0\u84FF\u4BB2\u86BE\u3C61\u890F\u6CF9\uB558\u3FF0\u610B\u4ADC\uA62E\u3C98\uD1A2\u32D3\uE3EC\u3FF0\u7B53\u27C5\u3A17\u3C40\u5B51\uD012\u1301\u3FF1\u9B3A\u3944\uC510\uBC96\u2DE0\uAEA9\u429A\u3FF1\u369E\u9AF1\u2FBF\uBC93\u517B\u3C7D\u72B8\u3FF1\u8A76\uB9D7\u9041\uBC81\uCB75\uEB6F\uA35B\u3FF1\u68E4\u7B49\u5B4C\u3C8E\uB9AA\u3168\uD487\u3FF1\u643C\u00A2\u016E\u3C9E\u8CD6\u8862\u063B\u3FF2\u8495\u814A\uC775\u3C8D\u6238\u6E75\u387A\u3FF2\u0573\uB6C7\uB07E\u3C99\u7CDD\u65E2\u6B45\u3FF2\uE9D9\u9940\uBD33\u3C82\uDEE1\uF51F\u9E9D\u3FF2\u1255\uAFAD\u12E8\u3C86\u030B\uA6E4\uD285\u3FF2\u41D5\u54DB\u0247\u3C90\uB715\u0A31\u06FE\u3FF3\u82E4\uD231\uF46A\u3C86\u16FF\uB264\u3C08\u3FF3\u59A6\u8436\u2721\u3C93\uA9CB\u373A\u71A7\u3FF3\uEAE2\uBF42\u3AEA\uBC96\u9FF7\u34E5\uA7DB\u3FF3\uF5E3\uD661\uE436\uBC75\u3422\u4C12\uDEA6\u3FF3\u9EBC\u11F0\uDA09\u3C8A\u2E2A\u21F7\u160A\u3FF4\u9278\u1C30\uF369\uBC5E\u892D\u6061\u4E08\u3FF4\u80D0\u04EF\u9B7A\u3C48\u3CD0\uB5C1\u86A2\u3FF4\u62F0\uB690\uC1A3\u3C73\u2A27\uD536\uBFDA\u3FF4\u42E2\uAFEC\u4397\u3C7D\u2CA7\u769D\uF9B2\u3FF4\u57E3\uD259\uB309\uBC94\u4F82\u569D\u342B\u3FF5\u3CAD\u1DB1\u7ABE\uBC80\u27DA\u36B5\u6F47\u3FF5\u93AD\u011D\uBB2C\u3C99\u5429\uDD48\uAB07\u3FF5\u47AD\u0546\u324C\u3C96\u2148\u15AD\uE76F\u3FF5\uE65E\u3080\uA6F9\u3C9B\u5585\uB03A\u247E\u3FF6\uB497\u7E40\u83C1\uBC93\u2225\u8255\u6238\u3FF6\u1C34\u8759\uB609\uBC9B\u3BCD\u667F\uA09E\u3FF6\u6456\u13B2\uDD34\uBC9B\u1A2F\u3C65\uDFB2\u3FF6\u88AB\u683C\uBE3A\uBC6B\u5F74\uE8EC\u1F75\u3FF7\u7A99\u8688\u6E47\uBC81\u67C9\u5642\u5FEB\u3FF7\u6DD3\u5731\u2459\uBC90\u0187\u73EB\uA114\u3FF7\u992F\uEE04\u1577\uBC84\u4E62\u36CF\uE2F3\u3FF7\u797E\uBA15\u5D02\u3C70\uCE13\u994C\u2589\u3FF8\u32D8\uD415\u4C1D\uBC9D\u92ED\u9B44\u68D9\u3FF8\uF6BA\u9BD4\uC6F8\uBC9F\uA0DB\u422A\uACE5\u3FF8\u4B27\u5686\uE9F1\u3C96\u7736\u9915\uF1AE\u3FF8\u976C\uA2E3\uCC13\u3C85\uC5E5\uB0CD\u3737\u3FF9\u7EBC\u81B5\u5FC7\uBC67\u4E50\u9FDE\u7D82\u3FF9\u85D1\u7C1B\u185B\uBC9D\uF090\u82A3\uC491\u3FF9\uF2BE\uB071\u7C46\u3C7C\uE565\u7B5D\u0C66\u3FFA\uD533\u5D1C\u5949\uBC93\u255D\uB23E\u5503\u3FFA\u41E1\uDB8D\u2F6E\uBC9D\uFDBF\u5579\u9E6B\u3FFA\uFD31\u0EF7\uFAC9\u3C90\uD3AD\u995A\uE89F\u3FFA\uCC81\u345D\uA1CD\u3C97\u15FB\uB84F\u33A2\u3FFB\uD708\u3084\u805E\uBC62\u5E47\uF2FB\u7F76\u3FFB\uAC3B\u7E54\u584F\uBC75\uC1D2\u904B\uCC1E\u3FFB\u9E84\u7A2D\u3DD0\u3C82\u529C\uDD85\u199B\u3FFC\u48DD\u8950\u1065\u3C81\uD14B\u2E57\u67F1\u3FFC\u3CAD\uFF48\u884D\u3C92\u9069\uDCEF\uB720\u3FFC\u49DB\uD1E9\u03CB\u3C75\u897C\u4A07\u072D\u3FFD\u7A9C\u4379\uBC37\uBC9C\uA487\uDCFB\u5818\u3FFD\u3707\uD75B\uED02\u3C82\u3285\u03DB\uA9E6\u3FFD\uB532\u696D\u2300\u3C9C\u9B5F\u337B\uFC97\u3FFD\u4B5C\u4F18\uA5CD\uBC91\u3FF6\uE78B\u502E\u3FFE\uCC8F\u80A9\u9E89\u3C83\u90DA\uA2A4\uA4AF\u3FFE\u2893\u179C\u9C23\uBC9E\u5A27\uEE61\uFA1B\u3FFE\uB6B0\u86A4\uC7F4\u3C9D\u4540\u5B6E\u5076\u3FFF\uA18B\u2DD8\uD3E1\u3C99\u90D8\u819E\uA7C1\u3FFF\u931E\uF3A5\u4853\u3C87"), 2); /* double T1[][2]: 128 values */

        /* For 0 <= i < 64, T2[i] = (h,l) such that h+l is the best double-double
           approximation of 2^(i/2^12). The approximation error is bounded as follows:
           |h + l - 2^(i/2^12)| < 2^-107.0 */
        static DoubleRows T2 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\uFDC7\u75EF\u00B1\u3FF0\uC72A\u8C59\uE8E3\u3C9A\u4052\uF390\u0162\u3FF0\uA8F4\uD58E\uB5D0\uBC57\u1CE6\u78E1\u0214\u3FF0\u6A8E\uB6B1\u115C\u3C94\uE8CF\u05E2\u02C6\u3FF0\uBB2F\uF201\u7C96\uBC8D\uF959\u9A95\u0377\u3FF0\u5E9F\uD4C3\u4711\u3C98\uA3D8\u36FA\u0429\u3FF0\u3777\u4524\u4842\uBC80\u3DA0\uDB11\u04DA\u3FF0\u25F9\uDA20\uB237\uBC94\u1C0A\u86DA\u058C\u3FF0\uB30D\u62D6\uE00E\uBC75\u9473\u3A55\u063E\u3FF0\u9481\uEDBB\u1D6C\u3C9A\uFC3D\uF583\u06EF\u3FF0\u0142\u97A0\uACF1\uBC94\uA8CA\uB865\u07A1\u3FF0\u91A5\uA423\uAF2E\uBC6E\uEF83\u82FA\u0853\u3FF0\u5F75\u9083\uA93F\u3C7D\u25D4\u5544\u0905\u3FF0\u093C\u84AB\uA790\uBC86\uA12B\u2F41\u09B7\u3FF0\uE8F8\uF8FB\u6364\u3C98\uB6FD\u10F3\u0A69\u3FF0\u110E\u14E3\u2E8E\uBC88\uBCBF\uFA5A\u0B1A\u3FF0\u9F71\uA760\uF6B2\uBC84\u07EC\uEB77\u0BCC\u3FF0\uF71B\u8EA8\u1A25\uBC7E\uEE02\uE448\u0C7E\u3FF0\u26F1\uA5BC\u362C\u3C74\uC483\uE4D0\u0D30\u3FF0\u9D02\u6C91\u95A5\u3C90\uE0F5\uED0E\u0DE2\u3FF0\uA645\u4E81\u06AC\uBC64\u98E0\uFD03\u0E94\u3FF0\u7E09\u0276\u5A69\u3C9B\u41D3\u14AF\u0F47\u3FF0\u9321\u6085\u1B20\uBC99\u315C\u3412\u0FF9\u3FF0\u2306\u8AB2\u2706\u3C84\uBD11\u5B2C\u10AB\u3FF0\u4E08\u6052\u1D06\u3C9C\u3A8B\u89FF\u115D\u3FF0\u4BE8\uB320\u7BDF\uBC9E\uFF63\uC089\u120F\u3FF0\uBBC6\u8B9C\u43AA\u3C88\u613B\uFECD\u12C1\u3FF0\uDAE9\uEE7E\u4104\uBC73\uB5B5\u44C9\u1374\u3FF0\u6892\uB617\uB6AE\uBC72\u5278\u927F\u1426\u3FF0\u1BB3\u3B8A\u8CD3\u3C7A\u8D2F\uE7EE\u14D8\u3FF0\uA99A\u8E5D\uEDC0\u3C72\uBB88\u4517\u158B\u3FF0\u0C73\uDC7E\u7BA2\u3C85\u3335\uA9FB\u163D\u3FF0\uCDB7\u9AB8\u6129\u3C9B\u49ED\u1699\u16F0\u3FF0\u5F44\u902C\u0565\uBC99\u5567\u8AF2\u17A2\u3FF0\u2D53\u1C5C\u0FC4\u3C87\uAB62\u0706\u1855\u3FF0\uD76C\uE145\uB9A6\u3C94\uA19F\u8AD6\u1907\u3FF0\u2BF9\uF514\u08EF\uBC70\u8DE2\u1662\u19BA\u3FF0\uC7DE\uF033\u7669\uBC97\uC5F3\uA9AA\u1A6C\u3FF0\uAD0A\u8EEE\u9BB7\uBC90\u9F9E\u44AF\u1B1F\u3FF0\uECE5\u1477\u7123\u3C93\u70B4\uE771\u1BD1\u3FF0\uEB5B\u6621\uE762\u3C75\u8F08\u91F0\u1C84\u3FF0\u28A5\u1008\uC72B\uBC9B\u5070\u442D\u1D37\u3FF0\u8BBE\uBBAB\uE39C\uBC6C\u0AC8\uFE28\u1DE9\u3FF0\uA2E2\u709D\u6996\u3C81\u13EF\uBFE1\u1E9C\u3FF0\uF535\u239B\u11F5\uBC8C\uC1C6\u8958\u1F4F\u3FF0\uC6B3\uB5ED\u1D4E\u3C8E\u6A35\u5A8F\u2002\u3FF0\uE3F0\u946E\uFB99\uBC9A\u6324\u3385\u20B5\u3FF0\u8A32\u8A14\uF06D\uBC98\u0281\u143B\u2168\u3FF0\u4EB6\u0FC5\uBF31\uBC82\u9E3E\uFCB0\u221A\u3FF0\u4175\u35EB\u95A0\uBC9C\u8C4F\uECE6\u22CD\u3FF0\u834D\u3E46\u9179\uBC94\u22AD\uE4DD\u2380\u3FF0\u9091\uD9C4\uE8D0\uBC73\uB755\uE494\u2433\u3FF0\u8AA3\u1627\u14AA\uBC93\uA046\uEC0D\u24E6\u3FF0\u9651\u888E\u8DAF\u3C84\u3385\uFB48\u2599\u3FF0\u21F4\u0468\u6DC8\u3C85\uC719\u1244\u264D\u3FF0\u9D47\u356B\u5B42\u3C94\uB10E\u3103\u2700\u3FF0\u1D7E\u51B6\u82EF\uBC70\u4772\u5785\u27B3\u3FF0\u0A34\uD092\u106E\u3C72\uE059\u85C9\u2866\u3FF0\u5D0F\u26EA\uD4CF\uBC9F\uD1D8\uBBD1\u2919\u3FF0\u8084\u75E7\u9F87\uBC90\u720A\uF99D\u29CC\u3FF0\uCA27\uA902\u4CBB\u3C56\u170D\u3F2D\u2A80\u3FF0\uD207\uF231\u383E\u3C94\u1703\u8C81\u2B33\u3FF0\u3A47\u505B\uA47A\u3C94\uC811\uE199\u2BE6\u3FF0\u467F\u0223\u4712\u3C9E"), 2); /* double T2[][2]: 128 values */

        /* The following is a degree-8 polynomial generated by Sollya for
           log(1+x)-x+x^2/2 over [-0.0040283203125,0.0040283203125]
           with absolute error < 2^-81.63
           and relative error < 2^-72.423 (see sollya/P_1.sollya).
           The relative error is for x - x^2/2 + P(x) with respect to log(1+x). */
        static DoubleTable P_1 => new DoubleTable(Intrinsics.ConstantData("\u5558\u5555\u5555\u3FD5\u0003\u0000\u0000\uBFD0\uF535\u9981\u9999\u3FC9\u1EB4\u553D\u5555\uBFC5\u4A06\u26FD\u4945\u3FC2\uE8CE\u0C80\u001F\uBFC0")); /* double P_1[]: 6 values */

        /* The following is a degree-4 polynomial generated by Sollya for exp(x)
           over [-2^-12.905,2^-12.905]
           with absolute error < 2^-74.34 (see sollya/Q_1.sollya). */
        static DoubleTable Q_1 => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FE0\u7996\u5599\u5555\u3FC5\u9D8D\u5584\u5555\u3FA5")); /* double Q_1[]: 5 values */

        // PP? #ifndef 15

        // PP? #define ENABLE_FP (15 & 0x1)
        // PP? #define ENABLE_ZIV2 (15 & 0x2)
        // PP? #define ENABLE_EXACT (15 & 0x4)
        // PP? #define ENABLE_ZIV3 (15 & 0x8)

        // (the C's get_flag and set_flag, which save and restore the inexact and underflow flags, are not here: .NET has no flags)

        /***************** polynomial approximations of exp(z) ***********************/

        /* Given z such that |z| < 2^-12.905,
           this routine puts in qh+ql an approximation of exp(z) such that

           | (qh+ql) / exp(z) - 1 | < 2^-64.902632

           and |ql| <= 2^-51.999.0 See Lemma 6 from reference [5].
        */
        static void q_1 (out double qh, out double ql, double z) {
          double q, h0, h1, l1;

          q = __builtin_fma (Q_1[4], z, Q_1[3]);

          q = __builtin_fma (q, z, Q_1[2]);

          h0 = __builtin_fma (q, z, Q_1[1]);

          a_mul (out h1, out l1, z, h0);

          fast_sum (out qh, out ql, Q_1[0], h1, l1);
        }

        /* Given |y| < 0.00016923 < 2^-12.52, put in r an approximation of exp(y),
           with relative error bounded by 2^-122.29.0
         */
        static void q_2 (ref dint64_t r, ref dint64_t y) {
          mul_dint_11 (ref r, y, Q_2[0]);
          /* |y| < 2^-12.52 and |Q_2[0]| < 2^-12.29 thus |r| < 2^-24.81;
             mul_dint_11() is exact, and the low part of Q_2[0] is 0,
             but we ignore y.lo * Q_2[0], which is bounded by
             ulp64(2^-12.52)*2^-12.29 < 2^-88.29 */
          add_dint_11 (ref r, Q_2[1], r);
          /* |Q_2[1]| < 2^-9.49 and |r_in| < 2^-24.81 thus |r| < 2^-9.48;
             the rounding error on add_dint_11() is bounded by 2 ulps,
             thus < 2^-72.0 We also ignore the low part of r_in, which is
             bounded by ulp64(2^-24.81) = 2^-88.0
             The total error on r is thus < 2^-88.29 + 2^-72 + 2^-88 < 2^-71.99.0
             This error is multiplied by y^6 below, thus contributes to at most
             err1 = 2^-71.99*y^6 < 2^-147.16 */

          mul_dint_11 (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 2^-9.48 thus |r| < 2^-22.00;
             mul_dint_11() is exact;
             we ignore y * low(r_in) < 2^-12.52*ulp64(2^-9.48) = 2^-85.52;
             we also ignore low(y) * r_in < ulp64(2^-12.52)*2^-9.48 = 2^-85.48 */
          add_dint_11 (ref r, Q_2[2], r);
          /* |Q_2[2]| < 2^-6.90 and |r_in| < 2^-22.00 thus |r| < 2^-6.89;
             the rounding error on add_dint_11() is bounded by 2 ulps,
             thus < 2^-69.0 We also ignore the low part of r_in, which is
             bounded by ulp64(2^-22.00-eps) = 2^-86.0
             The total error on r is thus < 2^-85.52+2^-85.48+2^-69+2^-86 < 2^-68.99.0
             This error is multiplied by y^5 below, thus contributes to at most
             err2 = 2^-68.99*y^5 < 2^-131.64 */

          mul_dint_11 (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 2^-6.89 thus |r| < 2^-19.41;
             mul_dint_11() is exact;
             we ignore y * low(r_in) < 2^-12.52*ulp64(2^-6.89) = 2^-82.52;
             we also ignore low(y) * r_in < ulp64(2^-12.52)*2^-6.89 = 2^-82.89 */
          add_dint (ref r, Q_2[3], r);
          /* |Q_2[3]| < 2^-4.58 and |r_in| < 2^-19.41 thus |r| < 2^-4.57;
             the rounding error on add_dint() is bounded by 2 ulps,
             thus < 2^-131.0
             The total error on r is thus < 2^-82.52+2^-82.89+2^-131 < 2^-81.69.0
             This error is multiplied by y^4 below, thus contributes to at most
             err3 = 2^-81.69*y^4 < 2^-131.80 */

          mul_dint (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 2^-4.57 thus |r| < 2^-17.09;
             the rounding error of mul_dint() is bounded by 6 ulps,
             thus < 2^-142.41 */
          add_dint (ref r, Q_2[4], r);
          /* |Q_2[4]| < 2^-2.58 and |r_in| < 2^-17.09 thus |r| < 2^-2.57;
             the rounding error on add_dint() is bounded by 2 ulps,
             thus < 2^-129.0
             The total error on r is thus < 2^-142.41+2^-129 < 2^-128.99.0
             This error is multiplied by y^3 below, thus contributes to at most
             err4 = 2^-128.99*y^3 < 2^-166.57 */

          mul_dint (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 2^-2.57 thus |r| < 2^-15.09;
             the rounding error of mul_dint() is bounded by 6 ulps,
             thus < 2^-140.41 */
          add_dint (ref r, Q_2[5], r);
          /* |Q_2[5]| < 2^-0.99 and |r_in| < 2^-15.09 thus |r| < 2^-0.98;
             the rounding error on add_dint() is bounded by 2 ulps,
             thus < 2^-127.0
             The total error on r is thus < 2^-140.41+2^-127 < 2^-126.99.0
             This error is multiplied by y^2 below, thus contributes to at most
             err5 = 2^-126.99*y^2 < 2^-152.04 */

          mul_dint (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 2^-0.98 thus |r| < 2^-13.50;
             the rounding error of mul_dint() is bounded by 6 ulps,
             thus < 2^-138.41 */
          add_dint (ref r, Q_2[6], r);
          /* |Q_2[6]| < 1.01 and |r_in| < 2^-13.50 thus |r| < 1.02;
             the rounding error on add_dint() is bounded by 2 ulps,
             thus < 2^-126.0
             The total error on r is thus < 2^-138.41+2^-126 < 2^-125.99.0
             This error is multiplied by y below, thus contributes to at most
             err6 = 2^-125.99*y < 2^-138.51 */

          mul_dint (ref r, y, r);
          /* |y| < 2^-12.52 and |r_in| < 1.02 thus |r| < 2^-12.49;
             the rounding error of mul_dint() is bounded by 6 ulps,
             thus < 2^-137.41 */
          add_dint (ref r, Q_2[7], r);
          /* |Q_2[7]| < 1 and |r_in| < 2^-12.49 thus |r| < 1.01;
             the rounding error on add_dint() is bounded by 2 ulps,
             thus < 2^-126.0
             The total error on r is thus err7 < 2^-137.41+2^-126 < 2^-125.99.0 */

          /* Total absolute errors:
             err1 < 2^-147.16
             err2 < 2^-131.64
             err3 < 2^-131.80
             err4 < 2^-166.57
             err5 < 2^-152.04
             err6 < 2^-138.51
             err7 < 2^-125.99
             Total err1+...+err7 < 2^-125.93.0 Since |y| < 0.00016923, this translates
             into a relative error < 2^-125.93/exp(-0.00016923) < 2^-125.92.0
             We also have the approximation error from the Sollya polynomial,
             which is bounded by 2^-122.415 (relative).
             The total relative error is thus bounded with e1=2^-125.92 and
             e2=2^-122.415 by (1+e1)*(1+e2)-1 < 2^-122.29.0
          */
        }

        /* Given |y| < 0.00016923 < 2^-12.52, put in r an approximation of exp(y),
           with 0.999830 < r < 1.000170, absolute/relative error bounded by 2^-241.11.0
           The error analysis is from the analyze_q3() function in the accompanying
           file qint.sage. */
        static void q_3 (ref qint64_t r, ref qint64_t y) {
          /* the absolute error from the Sollya polynomial is at most 2^-242.181 */

          /* the coefficients of degree 13 and 14 (Q_3[0-1]) have 64 bits only */

          mul_qint_11 (ref r, y, Q_3[0]);
          /* here |y| < 0.00016923 and |Q_3[0]| < 2^-36.34 thus |r| < 2^-48.86;
             mul_qint_11() is exact (providing a 128-bit product), but we ignore
             the low part of y, which contributes to at most ulp64(y)*Q_3[0]
             < 2^-112.34.0 */
          add_qint_22 (ref r, Q_3[1], r);
          /* here |Q_3[1]| < 2^-32.53 and |r_in| < 2^-48.86, thus |r| < 2^-32.52;
             the rounding error of add_qint_22() is bounded by 2 ulps_128, thus 2^-159;
             the low part of Q_3[1] is 0, but we ignore the low part of r_in, which
             contributes to at most ulp128(r_in) = 2^-176.0
             The total error on for the two above instructions is thus bounded by
             2^-112.34 + 2^-159 + 2^-176 < 2^-112.34.0
             This error is multiplied by y^13 below, thus contributes to at most
             err1 < 2^-275.21 (confirmed by analyze_q3()).
          */

          /* the coefficients of degree 8 to 12 (Q_3[2-6]) have 128 bits only */

          for (int k = 2; k < 7; k++) {
            mul_qint_22 (ref r, y, r);
            /* mul_qint_22() is exact (with a 256-bit result), but we might ignore
               as input y*low(r) and low(y)*r, which accounts for y*ulp128(r_in)
               + ulp128(y)*r */
            add_qint_22 (ref r, Q_3[k], r);
            /* the rounding error in add_qint_22() is less than 2 ulps_128,
               we have no ignored part of Q_3[k],
               but we ignore the low 128 bits from r_in,
               and the error of these two instructions is multiplied by y^(15-k) */
          }

          /* the coefficients of degree 0 to 7 (Q_3[7-14]) have 256 bits,
             thus we use the full add_qint() routine to add them, but for
             the larger degrees, we truncate to 3 limbs */

          for (int k = 7; k < 12; k++) {
            mul_qint_33 (ref r, y, r);
            /* the rounding error of mul_qint_33() is at most 6 ulps(256),
               and we ignore as input y*low(r) and low(y)*r,
               which accounts for y*ulp192(r_in) + ulp192(y)*r */
            add_qint (ref r, Q_3[k], r);
            /* the rounding error of add_qint() is bounded by 2 ulps(256) */
          }

          for (int k = 12; k < 15; k++) {
            mul_qint (ref r, y, r);
            /* the rounding error of mul_qint() is at most 14 ulps, and there is
               no ignored part */
            add_qint (ref r, Q_3[k], r);
            /* the rounding error of add_qint() is bounded by 2 ulps(256) */
          }

          /* The function analyze_q3() from the accompanying qint.sage file gives
             a total absolute error bounded by 2^-241.113.0 Since r > exp(-0.00016923),
             this corresponds to a relative error < 2^-241.113/exp(-0.00016923)
             < 2^-241.11.0 */
        }

        /**************** polynomial approximations of log(1+x) **********************/

        /* Given |z| <= 33*2^-13, with z an integer multiple of 2^-61,
           this routine puts in ph+pl an approximation of log(1+z)-z such that

           | ph + pl - (log(1 + z) - z) | < 2^-75.492

           with |ph| < 2^-16.9, |pl| < 2^-25.446.0
           Moreover if z<>0, and assuming further |z| < 32*2^-13, the relative error
           satisfies:

           | (z + ph + pl) / log(1+z) - 1 | < 2^-67.441

           See Lemma 2 from reference [5].
        */
        static void p_1 (out double ph, out double pl, double z) {
          double wh, wl;
          a_mul (out wh, out wl, z, z);
          double t = __builtin_fma (P_1[5], z, P_1[4]);
          double u = __builtin_fma (P_1[3], z, P_1[2]);
          double v = __builtin_fma (P_1[1], z, P_1[0]);
          u = __builtin_fma (t, wh, u);
          v = __builtin_fma (u, wh, v);
          u = v * wh;
          ph = -0.5 * wh;
          pl = __builtin_fma (u, z, -0.5 * wl);
        }

        // Approximation for the second iteration
        // Return in r an approximation of log(1+z) for |z| <= 2^-13
        // The low part of z is assumed to be 0.0
        // with relative error bounded by 2^-124.82 and absolute error by 2^-137.95
        // The coefficients of degree 6 to 9 (P_2[0] to P_2[3]) have precision 64 bits only.
        // For the error analysis, see the analyze_p2() function in the
        // accompanying dint.sage file.
        static void p_2 (ref dint64_t r, ref dint64_t z) {
          /* the error analysis below first consider the absolute error, then we
             switch to the relative error after the final multiplication by z */
          mul_dint_11 (ref r, z, P_2[0]);
          /* here |z| <= 2^-13 and |P_2[0]| < 2^-3.16 thus |r| < 2^-16.16;
             mul_dint_11() is exact (the low part of z and P_2[0] is 0),
             but we ignore the low part of r below, which contributes to
             at most ulp64(2^-16.16) < 2^-80.0 */
          add_dint_11 (ref r, P_2[1], r);
          /* here |P_2[1]| < 2^-2.99 and |r_in| < 2^-16.16, thus |r| < 2^-2.98;
             the rounding error of add_dint_11() is bounded by 2 ulps_64, thus 2^-65;
             the low part of P_2[1] is 0, but we ignore the low part of r_in (see
             above).
             The total error for the two above instructions is thus bounded by
             2^-80+2^-65 < 2^-64.99.0 This error is multiplied by z^7
             below (not counting the final multiplication by z),
             thus contributes to at most err1 < 2^-155.99.0 */

          mul_dint_11 (ref r, z, r);
          /* here |z| <= 2^-13 and |r_in| < 2^-2.98 thus |r| < 2^-15.98;
             mul_dint_11() is exact (the low part of z and r_in is 0) */
          add_dint_11 (ref r, P_2[2], r);
          /* here |P_2[2]| < 2^-2.80 and |r_in| < 2^-15.98, thus |r| < 2^-2.79;
             the rounding error of add_dint_11() is bounded by 2 ulps_64, thus 2^-65;
             the low part of P_2[2] is 0, but we ignore the low part of r_in, which
             contributes to at most ulp_64(2^-15.98) < 2^-79.0
             The total error for the two above instructions is thus bounded by
             2^-65+2^-79 < 2^-64.99.0 This error is multiplied by z^6
             below (not counting the final multiplication by z),
             thus contributes to at most err2 < 2^-142.99.0 */

          mul_dint_11 (ref r, z, r);
          /* here |z| <= 2^-13 and |r_in| < 2^-2.79 thus |r| < 2^-15.79;
             mul_dint_11() is exact (the low part of z and r_in is 0) */
          add_dint_11 (ref r, P_2[3], r);
          /* here |P_2[3]| < 2^-2.58 and |r_in| < 2^-15.79, thus |r| < 2^-2.57;
             the rounding error of add_dint_11() is bounded by 2 ulps_64, thus 2^-65;
             the low part of P_2[3] is 0, but we ignore the low part of r_in, which
             contributes to at most ulp_64(2^-15.79) < 2^-79.0
             The total error for the two above instructions is thus bounded by
             2^-65+2^-79 < 2^-64.99.0 This error is multiplied by z^5
             below (not counting the final multiplication by z),
             thus contributes to at most err3 < 2^-129.99.0 */

          mul_dint_11 (ref r, z, r);
          /* here |z| <= 2^-13 and |r_in| < 2^-2.57 thus |r| < 2^-15.57;
             mul_dint_11() is exact (the low part of z and r_in is 0) */
          add_dint (ref r, P_2[4], r);
          /* here |P_2[4]| < 2^-2.32 and |r_in| < 2^-15.57, thus |r| < 2^-2.31;
             the rounding error of add_dint() is bounded by 2 ulps_128, thus 2^-129.0
             The total error for the two above instructions is thus bounded by 2^-129.0
             This error is multiplied by z^4 below (not counting the final
             multiplication by z), thus contributes to at most err4 < 2^-181.0 */

          mul_dint_21 (ref r, r, z);
          /* here |z| <= 2^-13 and |r_in| < 2^-2.31 thus |r| < 2^-15.31;
             the rounding error of mul_dint_21() is bounded by 2 ulps, thus 2^-142.0 */
          add_dint (ref r, P_2[5], r);
          /* here |P_2[5]| < 2^-1.999 and |r_in| < 2^-15.31, thus |r| < 2^-1.99;
             the rounding error of add_dint() is bounded by 2 ulps_128, thus 2^-128.0
             The total error for the two above instructions is thus bounded by
             2^-142+2^-128 < 2^-127.99.0 This error is multiplied by z^3
             below (not counting the final multiplication by z),
             thus contributes to at most err5 < 2^-166.99.0 */

          mul_dint_21 (ref r, r, z);
          /* here |z| <= 2^-13 and |r_in| < 2^-1.99 thus |r| < 2^-14.99;
             the rounding error of mul_dint_21() is bounded by 2 ulps, thus 2^-141.0 */
          add_dint (ref r, P_2[6], r);
          /* here |P_2[6]| < 2^-1.58 and |r_in| < 2^-14.99, thus |r| < 2^-1.57;
             the rounding error of add_dint() is bounded by 2 ulps_128, thus 2^-128.0
             The total error for the two above instructions is thus bounded by
             2^-141+2^-128 < 2^-127.99.0 This error is multiplied by z^2
             below (not counting the final multiplication by z),
             thus contributes to at most err6 < 2^-153.99.0 */

          mul_dint_21 (ref r, r, z);
          /* here |z| <= 2^-13 and |r_in| < 2^-1.57 thus |r| < 2^-14.57;
             the rounding error of mul_dint_21() is bounded by 2 ulps, thus 2^-141.0 */
          add_dint (ref r, P_2[7], r);
          /* here |P_2[7]| < 2^-1 and |r_in| < 2^-14.57, thus |r| < 2^-0.99;
             the rounding error of add_dint() is bounded by 2 ulps_128, thus 2^-127.0
             The total error for the two above instructions is thus bounded by
             2^-141+2^-127 < 2^-126.99.0 This error is multiplied by z
             below (not counting the final multiplication by z),
             thus contributes to at most err7 < 2^-133.99.0 */

          mul_dint_21 (ref r, r, z);
          /* here |z| <= 2^-13 and |r_in| < 2^-0.99 thus |r| < 2^-13.99;
             the rounding error of mul_dint_21() is bounded by 6 ulps, thus 2^-140.0 */
          add_dint (ref r, P_2[8], r);
          /* here P_2[8] = 1 and |r_in| < 2^-13.99, thus |r| < 1.0001;
             the rounding error of add_dint() is bounded by 2 ulps_128, thus 2^-126.0
             The total error for the two above instructions is thus bounded by
             err8 = 2^-140+2^-126 < 2^-125.99.0 */

          /* Maximal absolute error on r up to here:
             err1 < 2^-155.99
             err2 < 2^-142.99
             err3 < 2^-129.99
             err4 < 2^-181
             err5 < 2^-166.99
             err6 < 2^-153.99
             err7 < 2^-133.99
             err8 < 2^-125.99
             Total absolute error < err1+...+err8 < 2^-125.89.0
             We now transform this into relative error, knowing that
             |r| >= 1 - 2^-13.99, this gives a relative error < 2^-125.88
             (2^-125.90 with analyze_p2()).
          */

          mul_dint_21 (ref r, r, z);
          /* We bound both the absolute and relative error.

             Absolute error:
             here |z| <= 2^-13 and |r_in| < 1.01 thus |r| < 2^-12.98;
             the rounding error of mul_dint_21() is bounded by 2 ulps, thus 2^-139.0
             We add the previous total absolute error on r_in multiplied by z,
             which gives 2^-139+2^-125.88*2^-13 < 2^-137.93
             (2^-137.95 with analyze_p2()).

             The relative error on the Sollya polynomial is bounded by
             eps0 = 2^-128.316.0
             The relative error on r_in is bounded by eps1=2^-125.88
             and the error from mul_dint_21 is bounded by 2 ulps
             (which yields a relative error less than eps2=2*2^-127).
             This yields a relative error on r less than:
             |(1 + eps0) * (1 + eps1) * (1 + eps2) - 1| < 2^-124.80
             (2^-124.82 with analyze_p2()). */
        }

        /* Approximation of log(1+z) for the last iteration, with |z| <= 2^-13
           and z having only its upper limb being non-zero.
           For the error analysis, see function analyze_p3() in accompanying file
           qint.sage.
           Maximal relative error: 2^-252.66, maximal absolute error: 2^-265.67,
           and |r| < 0.0001221.0 */
        static void
        p_3 (ref qint64_t r, ref qint64_t z) {
          mul_qint_11 (ref r, P_3[0], z); /* coefficient of degree 18 */
          /* here |P_3[0]| < 2^-4.16 and |z| <= 2^-13 thus |r| < 2^-17.16;
             mul_qint_11() is exact giving a 128-bit product
             (note that P_3[0] and z have only their upper limb non-zero). */
          add_qint_22 (ref r, P_3[1], r); /* coefficient of degree 17 */
          /* here |P_3[1]| < 2^-4.08 and |r_in| < 2^-17.16, thus |r| < 2^-4.07;
             the rounding error of add_qint_22() is bounded by 2 ulps_128, thus 2^-131;
             and the low part of P_3[1] is 0.0
             The total error for the two above instructions is thus bounded by
             2^-131.0 This error is multiplied by z^16
             below (not counting the final multiplication by z),
             thus contributes to at most err1 < 2^-339.0 */

          /* the coefficients of degree 15-16 (P_3[2] to P_3[3]) have two non-zero
             limbs */
          for (int k = 2; k < 4 ; k++) {
            mul_qint_11 (ref r, r, z);
            /* mul_qint_11() is exact (giving a 128-bit product), but we ignore
               as input (r_in.hl)*z, which accounts for ulp64(r_in)*z */
            add_qint_22 (ref r, P_3[k], r);
            /* the rounding error in add_qint_22() is less than 2 ulps_128,
               and the error of these two instructions is multiplied by z^(17-k)
               (not counting the final multiplication by z). */
          }

          /* the coefficients of degree 11-14 (P_3[4] to P_3[7]) have two non-zero
             limbs */
          for (int k = 4; k < 8 ; k++) {
            mul_qint_21 (ref r, r, z);
            /* mul_qint_21() is exact (giving a 192-bit product), but we ignore the
               "lh" limb of r in add_qint_22() below, which accounts for ulp128(r) */
            add_qint_22 (ref r, P_3[k], r);
            /* the rounding error in add_qint_22() is less than 2 ulps_128,
               and the error of these two instructions is multiplied by z^(17-k)
               (not counting the final multiplication by z). */
          }

          /* the coefficients of degree 5-10 (P_3[8] to P_3[13]) have full 256-bit
             accuracy */
          for (int k = 8; k < 14 ; k++) {
            mul_qint_31 (ref r, r, z);
            /* mul_qint_31() is exact, but we ignore in input the 4th
               limb of r, which accounts for ulp192(r_in)*z (except for k=8
               since r was computed by add_qint_22() above, and we already took
               into account the truncated part of r) */
            add_qint (ref r, P_3[k], r);
            /* the rounding error in add_qint() is less than 2 ulps_256,
               and the error of these two instructions is multiplied by z^(17-k)
               (not counting the final multiplication by z). */
          }

          for (int k = 14; k < 18; k++) {
            mul_qint_41 (ref r, r, z);
            /* mul_qint_41() has an error < 2 ulps */
            add_qint (ref r, P_3[k], r);
            /* the rounding error in add_qint() is less than 2 ulps_256,
               and the error of these two instructions is multiplied by z^(17-k)
               (not counting the final multiplication by z). */
          }

          /* The total absolute error up to here is bounded by 2^-253.92 (see
             function analyze_p3 in accompanyng file qint.sage).
             We have r > 0.99993896, thus the relative error is bounded by
             2^-253.92/0.99993896 < 2^-253.91.0 */

          /* since the polynomial has zero constant coefficient, we multiply by z */
          mul_qint_41 (ref r, r, z);
          /* We bound both the absolute and relative error.

             Absolute error:
             here |z| <= 2^-13 and |r_in| < 1.01 thus |r| < 2^-12.98;
             the rounding error of mul_qint_41() is bounded by 2 ulps, thus 2^-267.0
             We add the previous total absolute error on r_in multiplied by z,
             which gives 2^-267+2^-253.92*2^-13 < 2^-265.95.0
             The absolute error on the Sollya polynomial is bounded by 2^-268.1653.0
             This yields a total absolute < 2^-265.95+2^-268.1653 < 2^-265.66.0
             (The analyze_p3() routine in the accompanying file yields 2^-265.67.0)

             The relative error on the Sollya polynomial is bounded by
             eps0 = 2^-255.0786,
             the relative error on r_in is bounded by eps1=2^-253.91
             and the error from mul_dint_41 is bounded by 2 ulps
             (which yields a relative error less than eps2=2*2^-255).
             This yields a relative error on r less than:
             |(1 + eps0) * (1 + eps1) * (1 + eps2) - 1| < 2^-252.65.0
             (The analyze_p3() routine in the accompanying file yields 2^-252.66.0) */
        }

        /* Given 2^-1074 <= x <= 1.7976931348623157e+308, this routine puts in h+l
           an approximation of log(x) such that |l| < 2^-23.89*|h| and

           | h + l - log(x) | <= elog * |log x|

           with elog = 2^-73.527  if x < 1/sqrt(2) or sqrt(2) < x,
           and  elog = 2^-67.0544 if 1/sqrt(2) < x < sqrt(2)
           (note that x cannot equal 1/sqrt(2) nor sqrt(2)).

           See Lemma 4 from reference [5].
        */
        static int log_1 (out double h, out double l, double x) {
          b64u64_u _x = new() { f = x};
          ulong _m = _x.u & (~0UL >> 12);
          long _e = (long)((_x.u >> 52) & 0x7ff);

          b64u64_u _t = default;

          if ((_e) != 0) {
            _t.u = _m | (0x3ffL << 52);
            _m += 1UL << 52;
            _e -= 0x3ff;
          } else { /* x is a subnormal double  */
            uint k = (uint)(__builtin_clzll (_m) - 11);

            _e = -0x3feL - k;
            _m <<= (int)k;
            _t.u = _m | (0x3ffL << 52);
          }

          /* now |x| = 2^_e*_t = 2^(_e-52)*m with 1 <= _t < 2,
             and 2^52 <= _m < 2^53 */

          //   log(x) = log(t) + E · log(2)
          double t = _t.f;

          // Find the lookup index
          ulong i;

          // If m > sqrt(2) we divide it by 2 so ensure 1/sqrt(2) < t < sqrt(2)
          ulong c = _m >= 0x16a09e667f3bcd ? 1UL : 0UL;
          DoubleTable cy = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FE0")); /* double cy[]: 2 values */
          UInt64Table cm = new UInt64Table(Intrinsics.ConstantData("\u002C\u0000\u0000\u0000\u002D\u0000\u0000\u0000")); /* ulong cm[]: 2 values */

          _e += (long)c;
          double E = _e;
          i = _m >> (int)cm[c]; /* i/2^8 <= t < (i+1)/2^8 */
          /* when c=1, we have 0x16a09e667f3bcd <= m < 2^53, thus 90 <= i <= 127;
             when c=0, we have 2^52 <= m < 0x16a09e667f3bcd, thus 128 <= i <= 181 */
          t *= cy[c];
          /* now 0.7071067811865476 <= t < 1.4142135623730951,
             and log(x) = E * log(2) + log(t) */

          double r = _INVERSE[i-181];
          double l1 = _LOG_INV[i-181][0];
          double l2 = _LOG_INV[i-181][1];

          double z = __builtin_fma (r, t, -1.0);

          double th, tl;
          th = __builtin_fma (E, 0.6931471805598903, l1);
          tl = __builtin_fma (E, 5.497923018708371e-14, l2);

          fast_sum (out h, out l, th, z, tl);
          double ph, pl;
          p_1 (out ph, out pl, z);
          fast_sum (out h, out l, h, ph, l + pl);

          if (_e == 0 && __builtin_fabs (l) > __builtin_fabs (h) * 5.960464477539063e-08)
          {
            fast_two_sum (out h, out l, h, l);
            return 1;
          }

          return 0;
        }

        /* Put in r an approximation of log(x), with relative error bounded by
           2^-122.88.0 */
        static void log_2 (ref dint64_t r, ref dint64_t x) {
          long E = x.ex;
          ushort i, j;

          /* x = 2^(E-63) * hi */

          // find the 1st lookup index i = floor(x*2^7)
          if (x.hi > 0xb504f333f9de6484) { /* hi/2^63 > sqrt(2) */
            E++;
            i = (ushort)(x.hi >> (63 + 1 - 7)); // the +1 accounts for the division x/2
          }
          else
            i = (ushort)(x.hi >> (63 - 7));

          /* now 90 <= i <= 181 */

          x.ex = x.ex - E;

          /* now sqrt(2)/2 < x < sqrt(2) */

          dint64_t z = default;
          mul_dint_11 (ref z, x, _INVERSE_2_1[i - 90]); /* exact */
          /* The low limb of z is zero, since x has 53 significant bits, and
             _INVERSE_2_1[i-90] has 9 significant bits, thus the product fits
             in 64 bits. We have 0.9921875 <= z <= 1.0078125 here. */

          // find the 2nd lookup index j = floor(x*2^13)
          j = (ushort)(z.hi >> (int)(63 - 13 - z.ex));

          mul_dint_11 (ref z, z, _INVERSE_2_2[j - 8128]); /* exact */
          /* here z.lo might be non-zero */
          /* we have 0.9998779296875 <= z <= 1.0001220703125 here */

          // subtract 1, since 1/2 < z < 2 this is exact */
          add_dint (ref z, M_ONE, z);

          /* _INVERSE_2_2[j-8128] has at most 14 significant bits, thus in principle
             before the subtraction of 1, z might have up to 53+9+14 = 76 significant
             bits. However for sqrt(2)/2 < x < 1, since x has 53 significant
             bits, x is an integer multiple of 2^-53; then _INVERSE_2_1[i-90] is an
             integer multiple of 2^-8, then x*_INVERSE_2_1[i-90] is an integer multiple
             of 2^-61.0 If 1 <= x < sqrt(2), x is an integer multiple of 2^-52 and
             _INVERSE_2_1[i-90] an integer multiple of 2^-9, thus again
             x*_INVERSE_2_1[i-90] an integer multiple of 2^-61.0
             Now _INVERSE_2_2[j-8128] is an integer multiple of 2^-14, thus
             z0 := x*_INVERSE_2_1[i-90]*_INVERSE_2_2[j-8128] is an integer multiple of
             2^-61*2^-14=2^-75.0
             Write z0 = 1 + t*2^-75 with t integer.
             Since 0.9998779296875 <= z0 <= 1.0001220703125, we deduce |t| <= 2^62,
             thus z0-1 is exactly representable on 64 bits. */

          /* now |z| <= 0.0001220703125 = 2^-13 */

          // E·log(2)
          mul_dint_int64 (ref r, LOG2, E);
          /* The rounding error in mul_dint_int64() is at most 1 ulp.
             Since |E| <= 1074, this is at most ulp(1074*log(2))=2^-118,
             and |r| <= 1074*log(2) < 2^9.55.0
             We also have the approximation error on log(2), which is < 2^-129.97,
             and multiplied by |E| <= 1074, thus < 2^-119.90.0
             This yields an absolute error < 2^-118+2^-119.90 < 2^-117.65.0
             The relative rounding error in mul_dint_int64() is bounded by 1 ulp thus
             2^-127, and that on log(2) is bounded by 1/2 ulp thus 2^-128, which
             yields (1+2^-127)*(1+2^-128)-1 < 2^-126.41.0
          */

          dint64_t p = default;

          p_2 (ref p, ref z); /* relative error < 2^-124.82, absolute error < 2^-137.95,
                           and |p| < 0.0001221 */

          add_dint (ref p, _LOG_INV_2_2[j - 8128], p);
          /* here we have |_LOG_INV_2_2[j-8128]| < 2^-6.99 and |p_in| < 0.0001221,
             thus |p| < 2^-6.96, and the rounding error of add_dint() is bounded
             by 2 ulps, thus < 2^-133 (absolute) and < 2^-126 (relative). */

          add_dint (ref p, _LOG_INV_2_1[i - 90], p);
          /* here we have |_LOG_INV_2_1[i-90]| < 2^-1.51 and |p_in| < 2^-6.96,
             thus |p| < 2^-1.47, and the rounding error of add_dint() is bounded
             by 2 ulps, thus < 2^-128 (absolute) and < 2^-126 (relative). */

          add_dint (ref r, p, r);
          /* here |p| < 2^-1.47 and |r_in| < 2^9.55, thus |r| < 2^9.56.0
             The rounding error of add_dint() is bounded is bounded by 2 ulps,
             thus < 2^-117 (absolute) or 2^-126 (relative). */

          /* We have the following rounding errors:
            (a) rounding error on E*log(2) which is bounded by 2^-117.65 (absolute)
                and 2^-126.41 (relative)
            (b) error on p_2() bounded by 2^-137.95 (absolute) and 2^-124.82 (relative)
            (c1) approximation error on _LOG_INV_2_1[i-90],
                bounded by 2^-130 (absolute) and 2^-128 (relative)
            (c2) approximation error on _LOG_INV_2_2[j-8128],
                bounded by 2^-136 (absolute) and 2^-128 (relative)
            (d1) rounding error on _LOG_INV_2_1[i-90]+p, bounded by 2^-128 (absolute)
                 and 2^-126 (relative)
            (d2) rounding error on _LOG_INV_2_2[j-8128]+p, bounded by 2^-133 (absolute)
                 and 2^-126 (relative)
            (e) rounding error on p + r, bounded by 2^-117 (absolute) and 2^-126
                (relative)
             We distinguish two cases here: E<>0 and E=0.0

             If E<>0, then |r_in| > 2^-0.53 and |p| < 2^-1.47, thus |r| > 2^-1.59.0
             The absolute errors (b), (c1), (c2), (d1), (d2) are bounded by
             2^-137.95 + 2^-130 + 2^-136 + 2^-128 + 2^-133 < 2^-127.63, which thus
             converts to 2^-127.63/2^-1.59 < 2^-126.04 as relative error.
             Together with the relative error (a) e1=2^-126.41 on E*log(2) and
             (e) e2=2^-126 on p+r, this yields with e3=2^-126.04:
             |(1+e1)*(1+e2)*(1+e3)-1| < 2^-124.55.0

             If E=0, then the rounding error (a) on E*log(2) vanishes, and likewise
             the rounding error (e) on p + r, since r=0.0 We further distinguish two
             cases: either i <> {127, 127}, or 127 <= i <= 128.0

             If E=0 and i <> {127, 128}: the errors (a) and (e) vanish since r=0.0
             Using interval arithmetic to analyze each of the possible (i,j) pairs,
             using the fact that the errors (c1) and (c2) are bounded by 1/2 ulp
             of the corresponding values, and that the errors (d1) and (d2) are
             bounded by 2 ulps of the corresponding result, we find (see routine
             max_rel_err_p2_case1 in the accompanying file dint.sage) that the
             maximal relative error is bounded by 2^-123.89, obtained for i=126
             and j=8256.0

             If E=0 and (i=127 or i=128), then we have _INVERSE_2_1[i-90]=1 thus
             _LOG_INV_2_1[i-90]=0, and the errors (c1) and (d1) also vanish.
             It only remains errors (b), (c2) and (d2). We further distinguish
             two sub-cases: either j <> {8191, 8192}, or 8191 <= j <= 8192.0

             If E=0, i in {127,128} and j <> {8191, 8192}, then using the same method
             as in case E=0 and i <> {127, 128}, we find that the relative error
             is bounded by 2^-122.88 (attained for j=8193). See routine
             max_rel_err_p2_case2() in the accompanying file dint.sage.

             It remains the case E=0, i in {127,128} and j in {8191, 8192}. In this
             case the errors (c2) and (d2) are also zero, it only remains error (b),
             which is bounded by 2^-124.82 (relative).

             In summary, the relative error is bounded:
             * if E<>0, by 2^-124.55
             * if E=0 and i <> {127, 128}, by 2^-123.89
             * if E=0, i in {127, 128}, j <> {8191, 8192}, by 2^-122.88
             * if E=0, i in {127, 128}, j in {8191, 8192}, by 2^-124.82

             In all cases, the relative error is bounded by 2^-122.88,
             where the largest bound comes from the case E=0, i in {127, 128},
             and j <> {8191, 8192}.
          */
        }

        /* put in r an approximation of log(x), with relative error < 2^-250.74 */
        static void log_3 (ref qint64_t r, ref qint64_t x) {
          long E = x.ex;

          // Find the lookup index: upper 8 bits of x
          ushort i, j;

          /* x = 2^(E-63) * hh */

          if (x.hh > 0xb504f333f9de6484) {
            E++;
            i = (ushort)(x.hh >> (63 + 1 - 7)); // the +1 accounts for the division x/2
          }
          else
            i = (ushort)(x.hh >> (63 - 7));

          /* now 90 <= i <= 181 */

          x.ex = x.ex - E;

          /* now sqrt(2)/2 < x < sqrt(2) */

          qint64_t z = default;
          mul_qint (ref z, x, _INVERSE_3_1[i - 90]);
          /* The above operation is exact since x has 53 significant bits,
             and _INVERSE_3_1[i - 90] has 9 significant bits.
             We have 0.9921875 <= z <= 1.0078125.0 */

            // find the 2nd lookup index j = floor(x*2^13)
          j = (ushort)(z.hh >> (int)(63 - 13 - z.ex));

          mul_qint (ref z, z, _INVERSE_3_2[j - 8128]); /* exact */
          /* here z.hl might be non-zero */
          /* we have 0.9998779296875 <= z <= 1.0001220703125 here */

          // subtract 1, since 1/2 < z < 2 this is exact */
          add_qint (ref z, M_ONE_Q, z);
          /* z fits into 64 bits (same analysis as in log_2) */

          /* now |z| <= 0.0001220703125 = 2^-13 */

          // E·log(2)
          mul_qint_2 (ref r, E, LOG2_Q);
          /* The rounding error in mul_qint_2() is at most 2 ulps.
             Since |E| <= 1074, this is at most 2*ulp_256(1074*log(2))=2^-245,
             and |r| <= 1074*log(2) < 2^9.55.0
             We also have the approximation error on log(2), which is < 2^-256.14,
             and multiplied by |E| <= 1074, thus < 2^-246.07.0
             This yields an absolute error < 2^-245+2^-246.07 < 2^-244.43.0
             The relative rounding error in mul_qint_2() is bounded by 2 ulps thus
             2^-254, and that on log(2) is bounded by 1/2 ulp thus 2^-256, which
             yields (1+2^-254)*(1+2^-256)-1 < 2^-253.67.0 */

          qint64_t p = default;
          p_3 (ref p, ref z); /* relative error < 2^-252.66, and |p| < 0.0001221 */

          /* We have to accumulate r which approximates E*log(2),
             _LOG_INV_3_1[i-90] which approximates -log(_INVERSE_3_1[i-90]),
             _LOG_INV_3_2[j-8128] which approximates -log(_INVERSE_3_2[i-8128]),
             and p which approximates log (z). We start by the smallest
             values to minimize the rounding error. */

          add_qint (ref p, _LOG_INV_3_2[j - 8128], p);
          /* here we have |_LOG_INV_3_2[j-8128]| < 0.0078432 and |p_in| < 0.0001221,
             thus |p| < 0.0079653, and the rounding error of add_qint() is bounded
             by 2 ulps, thus < 2^-261 (absolute) and 2^-254 (relative). */

          add_qint (ref p, _LOG_INV_3_1[i - 90], p);
          /* here we have |_LOG_INV_3_1[i-90]| < 0.34945 and |p_in| < 0.0079653,
             thus |p| < 0.3574153, and the rounding error of add_qint() is bounded
             by 2 ulps, thus < 2^-256 (absolute) and 2^-254 (relative). */

          add_qint (ref r, p, r);
          /* here |p| < 0.3574153 and |r_in| < 2^9.55, thus |r| < 2^9.56.0
             The rounding error of add_qint() is bounded by 2 ulps,
             thus < 2^-245 (absolute) or 2^-254 (relative). */

          /* We have the following rounding errors:
             (a) rounding error on E*log(2) which is bounded by 2^-244.43 (absolute)
                 and 2^-253.67 (relative)
             (b) error on p_3() bounded by 2^-265.67 (absolute) and 2^-252.66 (rel)
             (c1) approximation error on _LOG_INV_3_1[i-90], bounded by 2^-258
                 (absolute) and 2^-256 (relative) [1/2 ulp]
             (c2) approximation error on _LOG_INV_3_2[j-8128], bounded by 2^-263
                 (absolute) and 2^-256 (relative) [1/2 ulp]
             (d1) rounding error on _LOG_INV_3_1[i-90] + p, bounded by 2^-256
                  (absolute) and 2^-254 (relative)
             (d2) rounding error on _LOG_INV_3_2[j-8128] + p, bounded by 2^-261
                  (absolute) and 2^-254 (relative)
             (e) rounding error on p + r, bounded by 2^-245 (absolute) and
                 2^-254 (relative)
             We distinguish two cases here: E<>0 and E=0.0

             If E<>0, then |r_in| > 0.69314 and |p| < 0.3574153, thus |r| > 0.33572.0
             The absolute errors (b), (c1), (c2), (d1), (d2) are bounded by
             2^-265.67 + 2^-258 + 2^-263 + 2^-256 + 2^-261 < 2^-255.63, which thus
             converts to 2^-255.63/0.33572 < 2^-254.05 as relative error.
             Together with the relative error e1=2^-253.67 on E*log(2) and e2=2^-254
             on p+r, this yields with e3=2^-254.05:
             |(1+e1)*(1+e2)*(1+e3)-1| < 2^-252.31.0

             If E=0, then the rounding error (a) on E*log(2) vanishes, and likewise
             the rounding error (e) on p + r, since r=0.0 We further distinguish two
             cases: either i <> {127, 127}, or 127 <= i <= 128.0

             If E=0 and i <> {127, 128}: the errors (a) and (e) vanish since r=0.0
             Using interval arithmetic to analyze each of the possible (i,j) pairs,
             using the fact that the errors (c1) and (c2) are bounded by 1/2 ulp
             of the corresponding values, and that the errors (d1) and (d2) are
             bounded by 2 ulps of the corresponding result, we find (see routine
             max_rel_err_p3_case1 in the accompanying file qint.sage) that the
             maximal relative error is bounded by 2^-251.88, obtained for i=126
             and j=8256.0

             If E=0 and (i=127 or i=128), then we have _INVERSE_3_1[i-90]=1 thus
             _LOG_INV_3_1[i-90]=0, and the errors (c1) and (d1) also vanish.
             It only remains errors (b), (c2) and (d2). We further distinguish
             two sub-cases: either j <> {8191, 8192}, or 8191 <= j <= 8192.0

             If E=0, i in {127,128} and j <> {8191, 8192}, then using the same method
             as in case E=0 and i <> {127, 128}, we find that the relative error
             is bounded by 2^-250.74 (attained for j=8193). See routine
             max_rel_err_p3_case2() in the accompanying file dint.sage.

             It remains the case E=0, i in {127,128} and j in {8191, 8192}. In this
             case the errors (c2) and (d2) are also zero, it only remains error (b),
             which is bounded by 2^-252.66 (relative).

             In summary, the relative error is bounded:
             * if E<>0, by 2^-252.31
             * if E=0 and i <> {127, 128}, by 2^-251.88
             * if E=0, i in {127, 128}, j <> {8191, 8192}, by 2^-250.74
             * if E=0, i in {127, 128}, j in {8191, 8192}, by 2^-252.66

             In all cases, the relative error is bounded by 2^-250.74
             where the largest bound comes from the case E=0, i in {127, 128},
             and j <> {8191, 8192}.
          */
        }

        /* Given (-656.4652340719966) <= rh <= 709.7826672320183, |rl/rh| < 2^-23.8899 and |rl| < 2^-14.4187,
           this routine computes an approximation eh+el of exp(rh+rl) such that:

           | (eh+el) / exp(rh+rl) - 1 | < 2^-63.78597.0

           Moreover |el/eh| <= 2^-49.2999.0

           See Lemma 7 from reference [5].

           The result eh+el is multiplied by s (which is +1 or -1),
           where s=-1 can only happen when x < 0 and y is an integer.
        */
        static void
        exp_1 (out double eh, out double el, double rh, double rl, double s) {

        // #define (-656.4652340719966) -686.908811745049
        /* We increase the initial value of (-656.4652340719966) to avoid spurious underflow in
           the result value el. However, it is not possible to obtain a lower
           bound on |el| from the input value rh, thus this modified value of (-656.4652340719966)
           is obtained experimentally. */

          /* Section 7.12.17 from the C standard (N3220) says: "Relational operators
             may raise the "invalid" floating-point exception when argument
             values are NaNs". We thus first check rh != rh to detect NaNs,
             hoping this will not raise invalid. */
          if ((rh != rh || rh > 709.7826672320183)) {
            // again, first check rh == rh to detect NaNs
            if (rh == rh && rh > 709.7827585515907) {
              /* If rh > 709.7827585515907, we are sure there is overflow,
                 For s=1 we return eh = el = DBL_MAX, which yields
                 res_min = res_max = +Inf for rounding up or to nearest,
                 and res_min = res_max = DBL_MAX for rounding down or toward zero,
                 which will yield the correct rounding.
                 For s=-1 we return eh = el = -DBL_MAX, which similarly gives
                 res_min = res_max = -Inf or res_min = res_max = -DBL_MAX,
                 which is the correct rounding. */

              eh = 1.7976931348623157e+308 * s;
              el = 1.7976931348623157e+308 * s;
            }
            else
              /* If 709.7826672320183 < rh <= 709.7827585515907, we are in the intermediate region
                 where there might be overflow or not, thus we set eh = el = NaN,
                 which will set res_min = res_max = NaN, the comparison
                 res_min == res_max will fail: we defer to the 2nd phase. */
              eh = el = NAN;
            return;
          }

          if ((rh < (-656.4652340719966))) {
            if (rh < (-745.1332670341407))
            {
              eh = +0.0 * s;
              el = 5e-324 * (0.5 * s);
              /* For s=1, we have eh=el=+0 except for rounding up,
                 thus res_min=+0 or -0, res_max=+0 in the main code,
                 the rounding test succeeds, and we return res_max which is the
                 expected result in the underflow case.
                 For s=1 and rounding up, we have eh=+0, el=2^-1074,
                 thus res_min = res_max = 2^-1074, which is the expected result too.
                 For s=-1, we have eh=el=-0 except for rounding down,
                 thus res_min=-0 or +0, res_max=-0 in the main code,
                 the rounding test succeeds, and we return res_max which is the
                 expected result in the underflow case.
                 For s=-1 and rounding down, we have eh=-0, el=-2^-1074,
                 thus res_min = res_max = -2^-1074, which is the expected result too.
              */
            }
            else /* (-745.1332670341407) <= rh < (-656.4652340719966) or s < 0: we defer to the 2nd phase */
              eh = el = NAN;
            return;
          }

          /* Note: if the rounding mode is to nearest, we can save about 2 cycles
             (on an i7-8700) by replacing the computation of k by the following
             classical trick:
             const double magic = 6755399441055744.0;
             double k = __builtin_fma (rh, 5909.278887481194, magic) - magic;
          */
          double k = roundeven_finite (rh * 5909.278887481194);

          double zh, zl;
          zh = __builtin_fma (0.0001692253858788929, -k, rh);
          zl = __builtin_fma (5.661735385366942e-21, -k, rl);

          long K = (long)k; /* Note: k is an integer, this is just a conversion. */
          long M = (K >> 12) + 0x3ff;
          long i2 = (K >> 6) & 0x3f;
          long i1 = K & 0x3f;

          double t1h = T1[i2][0], t1l = T1[i2][1], t2h = T2[i1][0], t2l = T2[i1][1];
          d_mul (out eh, out el, t2h, t2l, t1h, t1l);

          double qh, ql;
          q_1 (out qh, out ql, zh + zl);

          d_mul (out eh, out el, eh, el, qh, ql);
          b64u64_u _d;

          /* we should have 1 < M < 2047 here, since we filtered out
             potential underflow/overflow cases at the beginning of this function */

          _d.u = (ulong) M << 52;
          _d.f *= s;
          eh *= _d.f;
          el *= _d.f;
        }

        /* put in r an approximation of exp(x), for |x| < 744.45,
           with relative error < 2^-121.70 */
        static void exp_2 (ref dint64_t r, ref dint64_t x) {
          dint64_t K = default, y = default;

          if (x.ex >= 10) // underflow or overflow
          {
            cp_dint (ref r, x);
            r.ex = (x.sgn == 0x1) ? -1076 : 1025;
            r.sgn = 0;
            return;
          }

          /* the following multiplication does not need to be fully accurate,
             since it is only used to round x*2^12/log(2) to the nearest integer k */
          mul_dint_11 (ref K, x, LOG2_INV);
          /* mul_dint_11() is exact, assuming the low part of x is zero, but it is not
             here, thus we ignore low(x)*LOG2_INV < ulp64(744.45)*LOG2_INV < 2^-41.47.0
             Since LOG2_INV approximates 2^12/log(2) with absolute error < 2^-52.96
             and |x| < 744.45, the error from LOG2_INV is bounded by 2^-43.41.0
             This gives a total error < 2^-41.13.0 This error is multiplied by LOG2
             below, and divided by 2^12, thus yields an error < 2^-53.65 on K in
             the add_dint() call. */

          long k = dint_toi (K); /* k = trunc(K) [rounded towards zero, exact] */

          /* |k| <= 4399162 */

          /* the following multiplication needs to be fully accurate, since we need
             to compute x - k*log(2)/2^12 to full accuracy */
          mul_dint_int64 (ref K, LOG2, k);
          /* The rounding error of mul_dint_int64() is bounded by 6 ulps, thus since
             |K| <= 4399162*log(2) < 3049267, the error on K is bounded by 2^-103.41.0
             This error is divided by 2^12 below, thus yields < 2^-115.41.0 */
          K.ex -= 12;
          K.sgn = K.sgn == 0 ? 1UL : 0UL;

          add_dint (ref y, x, K); /* exact because Sterbenz theorem applies */
          /* If all computations were exact above, we would have
             K = -(x/log(2)-eps/2^12)*log(2) with |eps| < 1 and eps of the same
             sign as x, thus x+K = eps*log(2)/2^12, and thus |y| < log(2)/2^12,
             with y of same sign as x.
             But we have a total rounded error < 2^-53.65 + 2^-115.41 < 2^-53.64
             thus |y| < log(2)/2^12 + 2^-53.64 < 0.00016923.0 */

          long M = k >> 12;
          long i2 = (k >> 6) & 0x3f;
          long i1 = k & 0x3f;

          q_2 (ref r, ref y); /* relative error bounded by 2^-122.29, with |r| < 1.0002 */

          mul_dint (ref r, T1_2[i2], r);
          /* the rounding error of mul_dint() is bounded by 6 ulps, which translates
             into 6*2^-127 for the relative error;
             the approximation error for T1_2[i2] is bounded by 2^-128 relatively. */

          mul_dint (ref r, T2_2[i1], r);
          /* the rounding error of mul_dint() is bounded by 6 ulps, which translates
             into 6*2^-127 for the relative error;
             the approximation error for T2_2[i2] is bounded by 2^-128 relatively. */

          /* Total relative errors:
             2^-122.29 from q_2()
             6*2^-127 and 2^-128 from the multiplication by T1_2[i2]
             6*2^-127 and 2^-128 from the multiplication by T2_2[i1].
             With e1=2^-122.29, e2=6*2^-127 and e3=2^-128, this gives:
             (1+e1)*(1+e2)^2*(1+e3)^2 - 1 < 2^-121.70.0 */

          r.ex = r.ex + M; /* exact */
        }

        /* put in r an approximation of exp(x), for |x| < 744.45,
           with relative error < 2^-241.10 */
        static void exp_3 (ref qint64_t r, ref qint64_t x) {
          qint64_t K = default, y = default;

          /* the following multiplication does not need to be fully accurate,
             since it is only used to round x*2^12/log(2) to the nearest integer k */
          mul_qint_11 (ref K, x, LOG2_INV_Q);
          /* mul_qint_11() is exact, assuming the low part of x is zero, but it is not
             here, thus we ignore low(x)*LOG2_INV_Q < ulp64(744.45)*LOG2_INV_Q
             < 2^-41.47.0
             Since LOG2_INV_Q approximates 2^12/log(2) with absolute error < 2^-52.96
             and |x| < 744.45, the error from LOG2_INV_Q is bounded by 2^-43.41.0
             This gives a total error < 2^-41.47 + 2^-43.41 < 2^-41.13.0 This error is
             multiplied by LOG2_Q below, thus yields an error < 2^-53.65 on K in
             the add_qint() call. */

          long k = qint_toi (K); /* k = trunc(K) [rounded towards zero, exact] */

          /* |k| <= 4399162 */

          /* the following multiplication needs to be fully accurate, since we need
             to compute x - k*log(2)/2^12 to full accuracy */
          mul_qint_2 (ref K, k, LOG2_Q);
          /* The rounding error of mul_qint_2() is bounded by 2 ulps, thus since
             |K| <= 4399162*log(2) < 3049267, the error on K is bounded by 2^-233.0
             This error is divided by 2^12 below, thus yields < 2^-245.0 */
          K.ex -= 12;
          K.sgn = K.sgn == 0 ? 1UL : 0UL;

          add_qint (ref y, x, K); /* exact because Sterbenz theorem applies */
          /* If all computations were exact above, we would have
             K = -(x/log(2)-eps/2^12)*log(2) with |eps| < 1 and eps of the same
             sign as x, thus x+K = eps*log(2)/2^12, and thus |y| < log(2)/2^12,
             with y of same sign as x.
             But we have a total rounded error < 2^-53.65 + 2^-245 < 2^-53.64
             thus |y| < log(2)/2^12 + 2^-53.64 < 0.00016923.0 */

          long M = k >> 12;
          long i2 = (k >> 6) & 0x3f;
          long i1 = k & 0x3f;

          q_3 (ref r, ref y); /* relative error bounded by 2^-241.11, with |r| < 1.0002 */

          mul_qint (ref r, T1_3[i2], r);
          /* the rounding error of mul_qint() is bounded by 14 ulps, which translates
             into 14*2^-255 for the relative error;
             the approximation error for T1_3[i2] is bounded by 2^-256 relatively. */

          mul_qint (ref r, T2_3[i1], r);
          /* the rounding error of mul_qint() is bounded by 14 ulps, which translates
             into 14*2^-127 for the relative error;
             the approximation error for T2_3[i2] is bounded by 2^-128 relatively. */

          /* Total relative errors:
             2^-241.11 from q_3()
             14*2^-255 and 2^-256 from the multiplication by T1_3[i2]
             14*2^-255 and 2^-256 from the multiplication by T2_3[i1].
             With e1=2^-241.11, e2=14*2^-255 and e3=2^-256, this gives:
             (1+e1)*(1+e2)^2*(1+e3)^2 - 1 < 2^-241.10.0 */

          r.ex = r.ex + M; /* exact */
        }

        /* The following are pairs (m,y) from the set S defined in [4]
           such that m^y is not exact nor a midpoint, but is at relative
           distance < 2^-112.55 from an exact value or a midpoint.
           All these values should fail the 2nd rounding test, and thus enter
           the exact_pow() routine.

           Note: in [4] the 2nd part of the set S is (x,y) = (m,2^F*n)
           for F integer, -5 <= F < 0, n odd integer, 3 <= n <= 34, m odd integer.
           We believe it should be read instead:
           (x,y) = (2^E*m,2^F*n) for E,F integers, -5 <= F < 0, n odd integer,
           3 <= n <= 34, m odd integer.
           The bound 35 from [2,3] was improved to 34 in [4].

           All these inputs are in the F < 0 case.

           The last entry is the denominator q of y as exact rational.
           If (x,y) is a worst case, any (2^(j*q)*x,y) is also one.
           For some x=2^E*n with n odd, if E is not divisible by q=2^-F,
           then no E+j*q will be, so the corresponding entry will be rejected
           by the "check that E is divisible by 2^-F" test.
           The only remaining one is the first one, where 2^-F divides E.
        */

        /*
          Computes x^y and returns 1 if the result fits into 54 bits, i.e. computes
          exactly x^y for exact and midpoint cases.
          Implements Algorithm detectRoundingBoundaryCase from [4].
          Requires that the relative error between x^y and the approximation z of
          x^y is less than 2^-117: z = x^y * (1 + eps) with |eps| < 2^-117.0
          Can return 1 only when (x,y) are in the set S from [4]:
          (a) either y is an integer, 2 <= y <= 34, or
          (b) x=2^E*m with m odd and y = 2^F*n with -5 <= F < 0, n odd, 3 <= n <= 34
          exact is non-zero iff x^y is exactly representable in binary64.
          Note: [2] says 2 <= y <= 35 and 3 <= n <= 35, but the value 35 is not
          possible, since 3^35 has 56 bits.
        */
        static int
        exact_pow (out double r, double x, double y, in dint64_t z, int exact)
        {
          r = 0; // (the C leaves *r as it is where it returns 0)
          long _s = z.sgn != 0 ? -1 : 1;

          // Check if x = 2^E
          ulong m;
          long E;
          extract (out E, out m, x); /* x = 2^E*m with m odd */

          /* x is a power of 2 */
          if (m == 1) {
            double G = (double) E * y;

            if (is_int (G) != 0) {
              r = z.sgn != 0 ? -1.0 : 1.0;
              long g = (long) G;
              pow2(ref r, g);
              return 1;
            }
            return 0;
          }

          if (y < 0.0 || y > 34.0)
            return 0;

          ulong n;
          long F;
          extract (out F, out n, y); /* y = 2^F*n with n odd */

          /* since y <= 34, if F >= 0, we have 2^F*n <= 34 */

          if (n > 34 || F < -5)
            return 0;

          if (F < 0) { /* case (b) */
            /* check that E is divisible by 2^-F */
            if ((((ulong)E & (~0UL >> (int)(64 + F)))) != 0)
              return 0;

            long G, g = (E >> (int)-F) * (long)n; // since F < 0, the shift by -F is ok
            /* g = E*y */
            long k;
            round_54 (out G, out k, z); /* z is rounded to k*2^G */

            /* In case exact=0, check condition at line 2 from [4]:
               if |2^G*k-z| >= 2^-116*z, then return false
               This test is not needed if the relative error from
               the 2nd phase is less than 2^-116, since if |2^G*k-z| >= 2^-116*z
               the rounding test from the 2nd phase did succeed.
            */
            if (exact == 0) {
              int cnt = __builtin_clzll ((ulong)k);
              dint64_t d = new() { hi = (ulong)k << cnt, lo = 0, ex = G + 63 - cnt,
                             sgn = 1 - z.sgn };
              add_dint (ref d, z, d); /* exact by Sterbenz theorem */
              /* multiply d by 2^116 */
              d.ex += 116;
            /* compare in absolute value with z */
              if (cmp_dint_abs (d, z) >= 0)
                return 0;
            }

            if (G > g)
              return 0;

            /* The following code is used when k is a multiple of a power of 2,
               to reduce to 2^X*r with odd r. It checks whether k is an odd number
               multiplied by 2^(g-G). */
            if (((((ulong)k & ~(~1UL << (int)(g - G))) == (1UL << (int)(g - G))))) {
              r = (double)((k >> (int)(g - G)) * _s);
              pow2(ref r, g);
              goto end;
            }
            return 0;
          }

          /* case (a) */

          /* no overflow in n << F since 2^F*n <= 34 */
          ulong t = n << (int)F;
          long k2 = 1; // the C's k

          /* Compute k = m^t which should fit into 54 bits.
             Invariant: k*m^t */
          while (t != 0) {
            if ((t & 0x1) != 0) {
              // k = m * k;
              if (__builtin_mul_overflow (m, k2, out k2)) /* m*k overflows */
                return 0;
            }
            t = t >> 1;
            // m *= m;
            if (t != 0 && __builtin_mul_overflow (m, m, out m)) /* m*m overflows */
              return 0;
          }

          /* check k has at most 54 bits */
          if ((k2 >> 54) != 0)
            return 0;

          r = (double)(k2 * _s);
          long G2 = E * (long)(n << (int)F); // the C's G
          pow2(ref r, G2);

         end:

          return 1;
        }

        // return non-zero if x^y is exact (and exactly representable as a double)
        static int
        is_exact (double x, double y)
        {
          /* All cases such that x^y might be exact are:
             (a) |x| = 1
             (b) y integer, 0 <= y <= 33
             (c) y<0: x=1 or (x=2^e and |y|=n*2^-k with 2^k dividing e)
             (d) y>0: y=n*2^f with -5 <= f <= -1 and 1 <= n <= 33
             In cases (b)-(d), the low 42 bits of the encoding of y are zero,
             thus we use that for an early exit test. */

          b64u64_u v = new() { f = x}, w = new() { f = y};
          if (((v.u << 1) != 0x7fe0000000000000UL &&
                                (w.u << 22) != 0))
            return 0;

          if (((v.u << 1) == 0x7fe0000000000000UL)) // |x| = 1
            return 1;

          // xmax[y] for 1<=y<=33 is the largest odd m such that m^y fits in 53 bits
          UInt64Table xmax = new UInt64Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\uFFFF\uFFFF\uFFFF\uFFFF\u2799\u05A8\u0000\u0000\u2CBF\u0003\u0000\u0000\u260D\u0000\u0000\u0000\u060F\u0000\u0000\u0000\u01C7\u0000\u0000\u0000\u00BD\u0000\u0000\u0000\u0061\u0000\u0000\u0000\u003B\u0000\u0000\u0000\u0027\u0000\u0000\u0000\u001B\u0000\u0000\u0000\u0015\u0000\u0000\u0000\u000F\u0000\u0000\u0000\u000D\u0000\u0000\u0000\u000B\u0000\u0000\u0000\u0009\u0000\u0000\u0000\u0007\u0000\u0000\u0000\u0007\u0000\u0000\u0000\u0005\u0000\u0000\u0000\u0005\u0000\u0000\u0000\u0005\u0000\u0000\u0000\u0005\u0000\u0000\u0000\u0004\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000\u0003\u0000\u0000\u0000")); /* ulong xmax[]: 34 values */
          if (y >= 0 && is_int (y) != 0) {
            /* let x = m*2^e with m an odd integer, x^y is exact when
               - y = 0 or y = 1
               - m = 1 or -1 and -1074 <= e*y < 1024
               - if |x| is not a power of 2, 2 <= y <= 33 and
                 m^y should fit in 53 bits
            */
            ulong m = v.u & 0xfffffffffffffUL;
            long e = (long)((v.u << 1) >> 53) - 0x433;
            if (e >= -1074)
              m |= 0x10000000000000UL;
            else // subnormal numbers
              e++;
            int t = __builtin_ctzll (m);
            m = m >> t;
            e += t;
            /* For normal numbers, we have x = m*2^e. */
            if (y == 0 || y == 1)
              return 1;
            if (m == 1)
              return -1074 <= y * e && y * e < 1024 ? 1 : 0;
            // now for y < 0 or 33 < y it cannot be exact
            if (y < 0 || 33 < y)
              return 0;
            // now 2 <= y <= 33
            int y_int = (int) y;
            if (m > xmax[y_int])
              return 0;
            // |x^y| = m^y * 2^(e*y)
            ulong my = m * m;
            for (int i = 2; i < y_int; i++)
              my = my * m;
            // my = m^y
            t = 64 - __builtin_clzll (m);
            // 2^(t-1) <= m^y < 2^t thus 2^(e*y + t - 1) <= |x^y| < 2^(e*y + t)
            long ez = e * y_int + t;
            if (ez <= -1074 || 1024 < ez)
              return 0;
            // since m is odd, x^y is an odd multiple of 2^(e*y)
            return e * y_int >= -1074 ? 1 : 0;
          }

          { // (a block of its own, as C# does not let a block reuse the names of an enclosing one)
          ulong n = w.u & 0xfffffffffffffUL;
          long f = (long)((w.u << 1) >> 53) - 0x433;
          if (f >= -1074)
            n |= 0x10000000000000UL;
          else // subnormal numbers
            f++;
          int t = __builtin_ctzll (n);
          n = n >> t;
          f += t;
          // |y| = n*2^f with n odd

          ulong m = v.u & 0xfffffffffffffUL;
          long e = (long)((v.u << 1) >> 53) - 0x433;
          if (e >= -1074)
            m |= 0x10000000000000UL;
          else // subnormal numbers
            e++;
          t = __builtin_ctzll (m);
          m = m >> t;
          e += t;
          // |x| = m*2^e with m odd

          /* if y < 0 and y is not an integer, the only case where x^y might be
             exact is when x = 2^e and n*e*2^f is an integer */
          if (y < 0)
          {
            if (m != 1) return 0;
            // now e <> 0 since the case |x|=1 has already been treated
            long ez;
            if (f >= 0)
              // if f >= 12, since n*e <> 0, (n*e)<<f cannot be in [-1074,1024)
              ez = (f < 12) ? (long)(((0UL - n) * (ulong)e) << (int)f) : 1024;
            else { // f < 0 thus 2^-f should divide e
              t = __builtin_ctzll ((ulong)e);
              if (-f > t) return 0; // 2^-f does not divide e
              ez = (-e >> (int)(-f)) * (long)n;
            }
            return -1074 <= ez && ez < 1024 ? 1 : 0;
          }

          /* now y > 0, y is not a integer, y = n*2^f with n odd and f < 0.0
             Since x^(n*2^f) = (x^(2^f))^n, and n is odd, necessarily
             x is an exact (2^k)th power with k=-f.
             This implies x is a square. Since x = m*2^e with m odd,
             necessarily m is a square, and e is even. */
          while (f++ != 0) {
            // try to extract a square from m*2^e
            if ((e&1) != 0) return 0;
            e = e / 2;
            double dm = (double) m;
            double s = __builtin_round (__builtin_sqrt (dm));
            if (s * s != dm)
              return 0;
            /* The above call of sqrt() might set the inexact flag, but in case
               it happens, m is not a square, thus x^y cannot be exact. */
            m = (ulong) s; // m remains odd (square root of an odd number)
          }

          // Now |x^y| = (m*2^e)^n with m, n odd integers
          // now for 33 < n it cannot be exact, unless m=1
          if (m > 1)
          {
            if (33 < n)
              return 0;
            // now n <= 33
            if (m > xmax[n])
              return 0;
          }
          // |x^y| = m^n * 2^(e*n) with m odd
          ulong my = m, n0 = n;
          while (n0-- > 1)
            my = my * m;
          // |x^y| = my * 2^(e*n)
          t = 64 - __builtin_clzll (my); // number of significant bits of m^n
          /* x^y is an odd multiple of 2^(e*n) thus we should have e*n >= -1074,
             we also have 2^(t-1) <= m^n thus 2^(e*n+t-1) <= |x^y| < 2^(e*n+t)
             and we need e*n+t <= 1024 */
          return -1074 <= e * (int) n && e * (int) n + t <= 1024 ? 1 : 0;
          }
        }

        // Correctly rounded power function
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_pow(double x, double y) {
          double s = 1.0; /* sign of the result */
          double x0 = x; // original value of x

          b64u64_u _x = new() { f = x};
          b64u64_u _y = new() { f = y};

          if (((_x.u >= 0x7ff0000000000000 || _y.u >= 0x7ff0000000000000))) {

            if (__builtin_isnan(x)) {
              // IEEE 754-2019: pow(x,+/-0) = 1 if x is not a signaling NaN
              if (y == 0.0 && is_signaling(x) == 0)
                return 1.0;

              /* pow(sNaN, y) = qNaN. This is implicit in IEEE 754-2019,
                 Section 7.2: "the default result of an operation that signals the
                 invalid operation exception shall be a quiet NaN" and "These
                 operations are: a) any general-computational operation on a signaling
                 NaN".

                 Moreover, in 6.2.3:
                 "An operation that propagates a NaN operand to its result and has a
                 single NaN as an input should produce a NaN with the payload of the
                 input NaN if representable in the destination format. If two or more
                 inputs are NaN, then the payload of the resulting NaN should be
                 identical to the payload of one of the input NaNs if representable in
                 the destination format. This standard does not specify which of the
                 input NaNs will provide the payload."

                 Returning x+x has the double effect to quiet the signaling bit
                 and to raise the invalid exception if x=sNaN. */
              return x + x;
            }

            if (__builtin_isnan(y)) {
              // IEEE 754-2019: pow(1,y) = 1 for any y (even a quiet NaN)
              if (x == 1.0 && is_signaling(y) == 0)
                return 1.0;

              // pow(x, sNaN) = qNaN (see above)
              return y + y;
            }

            switch (_x.u) {

            // x = +inf
            case 0x7ff0000000000000:
              if (y == 0.0)
                return 1.0;

              if (y < 0.0)
                return 0.0;

              if (y > 0.0)
                return INFINITY;

              break;

            // x = -inf
            case 0xfff0000000000000:

              /* first check y=+/-inf since is_int uses roundeven_finite
                 which might raise spurious invalid for Inf input */
              if (_y.u == 0x7ff0000000000000UL)
                return y; // -Inf^Inf = Inf

              if (_y.u == 0xfff0000000000000UL)
                return +0.0; // -Inf^-Inf = +0

              // y is an odd integer
              if (is_int(y) != 0 && is_int(y * 0.5) == 0) {

                // y is a negative odd integer
                if (y < 0.0)
                  return -0.0;

                // y is a positive odd integer
                else
                  return -INFINITY;
              }

              // y is a negative even integer or is negative non-integer
              if (y < 0.0)
                return 0.0;

              // y is a positive even integer or is positive non-integer
              if (y > 0.0)
                return INFINITY;

              break;
            }

            switch (_y.u) {

            // y = +inf
            case 0x7ff0000000000000:
              if (x == 0.0)
                return 0.0;

              if (x == -1.0 || x == 1.0)
                return 1.0;

              if (-1.0 < x && x < 1.0)
                return 0.0;

              if (x < -1.0 || 1.0 < x)
                return INFINITY;

              break;

            // y = -inf
            case 0xfff0000000000000:
                if (x == 0.0)
                  return INFINITY;

              if (x == -1.0 || x == 1.0)
                return 1.0;

              if (-1.0 < x && x < 1.0)
                return INFINITY;

              if (x < -1.0 || 1.0 < x)
                return 0.0;

              break;
            }
          } // From now on, x and y are finite values

          /* first deal with the case x <= 0 */
          if (x <= 0.0) {
            /* pow(x,+/-0) is 1 if x is not a signaling NaN. */
            if (y == 0.0)
              return 1.0;

            switch (_x.u) {

            // x = +0.0
            case 0x0:

              // y is an odd integer
              if (is_int(y) != 0 && is_int(y * 0.5) == 0) {

                // y is a negative odd integer
                if (y < 0.0) {
                  // (the C raises FE_DIVBYZERO here)
                  return INFINITY;
                }

                // y is a positive odd integer
                return 0.0;
              }

              // y is positive (non-integer or a positive even integer)
              if (y > 0.0)
                return 0.0;

              // y is negative, finite and an even integer or a non-integer
              // (the C raises FE_DIVBYZERO here)
              return INFINITY;

            // x = -0.0
            case 0x8000000000000000:

              // y is an odd integer
              if (is_int(y) != 0 && is_int(y * 0.5) == 0) {

                // y is a negative odd integer
                if (y < 0.0) {
                  // (the C raises FE_DIVBYZERO here)
                  return -INFINITY;
                }

                // y is a positive odd integer
                return -0.0;
              }

              // y is positive (non-integer or a positive even integer)
              if (y > 0.0)
                return 0.0;

              // y is negative, finite and an even integer or a non-integer
              // (the C raises FE_DIVBYZERO here)
              return INFINITY;

            }

            if (is_int(y) == 0) {
              // (the C raises FE_INVALID here)
              return NAN;
            }

            DoubleTable cs = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double cs[]: 2 values */

            // set sign to 1 for y even, to -1 for y odd
            int y_parity = __builtin_fabs (y) >= 9007199254740992.0 ? 0 : (int)((long) y & 0x1);
            s = cs[y_parity];

            // Set x to |x| for the rest of the computation
            x = -x;
          } /* end of case x <= 0 */

        // PP? #if ENABLE_FP > 0
          /* This is Algorithm phase_1 from reference [5]. */
          double res_h, res_l;

          double lh, ll;

          // (the C saves the inexact and underflow flags here)

          // approximate log(x)
          int cancel = log_1 (out lh, out ll, x);

          /* We should avoid a spurious underflow/overflow in y*log(x).
             Underflow: for x<>1, the smallest absolute value of log(x) is obtained
             for x=1-2^-53, with |log(x)| ~ 2^-53.0 Thus to avoid a spurious underflow
             we require |y| >= 2^-969.0
             Overflow: the largest absolute value of log(x) is obtained for x=2^-1074,
             with |log(x)| < 745.0 Thus to avoid a spurious overflow we require
             |y| < 2^1014.0 */
          int ey = (int)((_y.u >> 52) & 0x7ff);
          if ((ey < 0x36 || ey >= 0x7f5))
            lh = ll = NAN;

          // approximate y * log(x)
          double rh, rl;
          s_mul (out rh, out rl, y, lh, ll);

          /* We prove in Lemma 5 from reference [5] that if the exact product y*lh
             satisfies 2^-969 <= |y*lh| <= 709.7827, then 2^-970 <= |rh| <= 709.79,
             |rl| <= 2^-14.4187, |rl/rh| <= 2^-23.8899, |rh+rl| <= 709.79 and:

             |rh + rl - y log(x)| <= emul

             with emul = 2^-63.799 if x is not in (1/sqrt(2), sqrt(2))
             and  emul = 2^-57.580 if 1/sqrt(2) < x < sqrt(2)
          */

          exp_1 (out res_h, out res_l, rh, rl, s); /* 1 <= res_h < 2 */
          /* See Lemma 7 from reference [5] for the error analysis of exp_1(). */

          /* avoid a spurious underflow: if |rh| < 2^-511, then exp(rh+rl) will
             round to 1 */
          b64u64_u _rh = new() { f = rh};
          // (the C restores the inexact and underflow flags here where |rh| < 2^-511)

          /* The error bounds 2^-63.797 and 2^-57.579 are those from Algorithm
             phase_1 from reference [5]. */
          DoubleTable err = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u7000\u3BF2\u0000\u0000\u7000\u3C55")); /* double err[]: 2 values */
          double res_min, res_max;
          res_min = res_h + __builtin_fma (err[cancel], -res_h, res_l);
          res_max = res_h + __builtin_fma (err[cancel], res_h, res_l);
          /* if res_h < 0, we have res_max < res_min, but since we only check
             equality between res_min and res_max, it does not matter */

          int exact = is_exact (x, y);
          // (the C restores the inexact flag here where x^y is exact)

          if ((res_min == res_max)) {
            /* when res_min * ex is in the subnormal range, exp_1() returns NaN
               to avoid double-rounding issues */
            return res_max;
          }
          /* the idea of returning res_max instead of res_min is due to Laurent
             Théry: it is better in case of underflow since res_max = +0 always. */

          // Easy cases
          if (y == 1.0)
            return s * x;

          if (y == 2.0) {
            double z = x * x;
              return z;
          }

          if (y == 0.5)
            return __builtin_sqrt (x);

          if (y == 0.0)
            return 1.0;

          ulong rd; // used in the 2nd and 3rd phases

        // Second iteration of rounding
        // PP? #if ENABLE_ZIV2 > 0
          dint64_t X = default, Y = default;
          dint_fromd (ref X, x); /* exact: |x| = 2^(X.ex-63) * X.hi (X.lo = 0) */
          dint_fromd (ref Y, y); /* exact: |y| = 2^(Y.ex-63) * Y.hi (Y.lo = 0) */

          X.sgn = 0x0; /* force the sign of X to +1 */

          dint64_t R = default;
          log_2 (ref R, ref X); /* relative error bounded by 2^-122.88 */

          mul_dint_21 (ref R, R, Y);
          /* The rounding error of mul_dint_21() is bounded by 2 ulps, which is at most
             2*2^-127 in terms of relative error. Thus the relative error on R is
             bounded by (1+e1)*(1+e2)-1 with e1=2^-122.88 and e2=2*2^-127,
             which gives: R = y*log|x| * (1+eps1) with |eps1| < 2^-122.72 */

          exp_2 (ref R, ref R); /* relative error < 2^-121.70:
                             R = exp(R_in) * (1+eps2) with |eps2| < 2^-121.70 */

          /* We thus have R = |x|^y * exp(y*log|x|*eps1) * (1+eps2).
             Since y*log|x| < 744.45, we have |y*log|x|*eps1| < 744.45*2^-122.72
             < eps3 = 2^-113.179 thus the relative error is bounded by
             exp(eps3)*(1+eps2)-1 < 2^-113.17.0
             This corresponds to an error of at most 2^-113.17*2^128 < 29126 ulps. */

          /* Remark: since eps3 = 2^-113.179, it would suffice to get about 113 bits
             of accuracy in exp_2(). We tried to reduce the degree of the minimax
             polynomial in q_2() from 7 to 6, or to use only 64 bits for the degree-3
             coefficient, but in both cases the accuracy was too small. */

          // Rounding test

          // 2^R.ex <= R < 2^(R.ex+1)

          /* case R < 2^-1075: underflow case */
          if (R.ex < -1075) {
            return 0.5 * (s * 5e-324);
          }

          if (R.ex < -1022) { /* subnormal case */
            // for x^y = 2^-1022, we can have R < 2^-1022 here

            /* -1075 <= R.ex <= -1023 thus 2^-1075 <= R < 2^-1022 */
            ulong ex = (ulong)(-(1022 + R.ex)); /* 1 <= ex <= 53 */
            // the significand has to be shifted right by ex bits
            ulong m = R.lo >> (int)(10 + ex) | R.hi << (int)(54 - ex);

            /* We always have underflow when ex >= 2.0 However for ex=1,
               where 2^-1023 <= R < 2^-1022, we might not have underflow
               for rounding up if R >= 2^-1022 - 2^-1075, and for rounding
               to nearest for R >= 2^-1022 - 2^-1076.0 */

            /* In principle, the bound 28 which holds for the normal case below
               should be replaced by ceil(28/2^ex) since the relative error bound
               is the same as for the normal case, but since the round bit is 'shifted'
               by 'ex' bits to the left, we get 'ex' extra bits after the round bit.
               Since ex>=1 we replace 28 by 14.0 */

            rd = m + 14 > (2*14) ? 1UL : 0UL;

          } else {

            ulong lo = R.lo >> 10 | R.hi << 54;
            /* lo contains the 64 bits after the round bit */
            rd = lo + 28 > (2*28) ? 1UL : 0UL;
            /* The value 28 comes from floor(29126/2^10): rd is 0 when lo <= 28 or
               lo >= 2^64 - 28, which means that the approximation R is at distance
               < 29*2^10 = 29696 ulps of a rounding boundary */
          }

          R.sgn = s == -1.0 ? 1UL : 0UL;

          if (rd != 0)
            // dint_tod should deal with underflow/overflow/errno issues
            return dint_tod (ref R, exact);

        // PP? #if ENABLE_EXACT > 0
          // Detect rounding boundary cases
          double e;

          if (exact_pow (out e, x0, y, R, exact) != 0)
            return e;

          /* Note: exact and midpoint cases should be filtered by
             exact_pow() above, and should not enter the 2nd iteration.
             Thus check.sh might fail when 15 | 2 == 0
             or 15 | 4 == 0.0 */

        // PP? #if ENABLE_ZIV3
          // Hard to round cases
          qint64_t qX = default, qY = default;
          qint_fromd (ref qX, x); /* exact */
          qint_fromd (ref qY, y); /* exact */

          qX.sgn = 0x0; /* force the sign of X to +1 */

          qint64_t qR = default;
          log_3 (ref qR, ref qX); /* relative error bounded by 2^-250.74 */

          mul_qint_41 (ref qR, qR, qY);
          /* The rounding error of mul_qint_41() is bounded by 2 ulps, which is at most
             2*2^-255 in terms of relative error. Thus the relative error on qR is
             bounded by (1+e1)*(1+e2)-1 with e1=2^-250.74 and e2=2*2^-255,
             which gives a relative error less than 2^-250.59:
             qR = y*log|x| * (1+eps1) with |eps1| < 2^-250.59 */

          qint64_t qZ = default;
          exp_3 (ref qZ, ref qR); /* relative error < 2^-241.10:
                               qZ = exp(qR) * (1+eps2) with |eps2| < 2^-241.10 */

          /* We thus have qZ = |x|^y * exp(y*log|x|*eps1) * (1+eps2).
             Since y*log|x| < 744.45, we have |y*log|x|*eps1| < 744.45*2^-250.59
             < eps3 = 2^-241.049 thus the relative error is bounded by
             exp(eps3)*(1+eps2)-1 < 2^-240.07.0
             This corresponds to an error of at most 2^-240.07*2^256 < 62433 ulps. */

          /* extra rounding test */
        // PP? #define ERR_BND_3 60 /* floor(62433/2^10) */
          ulong r1 = qZ.hh << 54 | qZ.hl >> 10;
          ulong r2 = qZ.hl << 54 | qZ.lh >> 10;
          ulong r3 = qZ.lh << 54 | qZ.ll >> 10;
          rd = ((r1 == 0 && r2 == 0 && r3 <= 60 /* ERR_BND_3 */) ||
                 (~r1 == 0 && ~r2 == 0 && r3 + (2*60) <= 60)) ? 0UL : 1UL;

          if (rd != 0)
          {
            qZ.sgn = s == -1.0 ? 1UL : 0UL;
            qZ.ll = qZ.ll & (~0UL << 10);

            return qint_tod (ref qZ);
          }

          /* We can end up here for x^y very close to 1.0 For |qR| < 2^-55,
             we have 1-2^-54 < exp(qR) < 1+2^-53, thus exp(qR) rounds either
             to nextbelow(1), to 1 or to nextabove(1). */
          if (qR.ex < -56) /* the upper limb h of qR encodes h/2^63, thus a number
                              in [1, 2) */
            return (qR.sgn == 0x0) ? 1.0 + 7.888609052210118e-31 : 1.0 - 7.888609052210118e-31;

          // (the C prints x and y and exits here, on an input its error analysis says does not exist; the port rounds on)
          qZ.sgn = s == -1.0 ? 1UL : 0UL;
          qZ.ll = qZ.ll & (~0UL << 10);
          return qint_tod (ref qZ);

        // PP? #else (the #if above was taken)
        }
    }
}
