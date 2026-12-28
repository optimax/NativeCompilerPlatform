// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/tan/tan.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded tangent function for binary64 value.
//
// Copyright (c) 2022-2025 Paul Zimmermann and Tom Hubrecht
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

    public static unsafe class CoreMathTan
    {
        /******************** code copied from dint.h and pow.[ch] *******************/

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

        // Extract both the mantissa and exponent of a double
        static void fast_extract (out long e, out ulong m, double x) {
          b64u64_u _x = new() { f = x};

          e = (long)((_x.u >> 52) & 0x7ff);
          m = (_x.u & (~0UL >> 12)) + (e != 0 ? (1UL << 52) : 0);
          e = e - 0x3fe;
        }

        // Return non-zero if a = 0
        static int
        dint_zero_p (in dint64_t a)
        {
          return a.hi == 0 ? 1 : 0;
        }

        static int cmp(long a, long b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        static int cmpu128 (UInt128 a, UInt128 b) { return (a > b ? 1 : 0) - (a < b ? 1 : 0); }

        /* ZERO is a dint64_t representation of 0, which ensures that
           dint_tod(ZERO) = 0 */
        static dint64_t ZERO => new dint64_t {hi = 0x0, lo = 0x0, ex = -1076, sgn = 0x0};
        /* ONE is a dint64_t representation of 1 */
        static dint64_t ONE => new dint64_t {
            hi = 0x8000000000000000, lo = 0x0, ex = 1, sgn = 0x0};
        // MAGIC is a dint64_t representation of 1/2^11
        static dint64_t MAGIC => new dint64_t {hi = 0x8000000000000000, lo = 0x0, ex = -10, sgn = 0x0};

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

        // Copy a dint64_t value
        static void cp_dint(ref dint64_t r, in dint64_t a) {
          r.ex = a.ex;
          r.r = a.r;
          r.sgn = a.sgn;
        }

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
          // if ex=1, then ex(r) = ex(a) + ex(b)
          // if ex=0, then ex(r) = ex(a) + ex(b) - 1
          r.ex = a.ex + b.ex + (long)ex - 1;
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
          r.ex = a.ex + b.ex + (long)ex - 1;
          r.sgn = a.sgn ^ b.sgn;

          /* The ignored part can be as large as 1 ulp before the shift (truncated
             part of lo). After the shift this can be as large as 2 ulps. */
        }

        /* for 0 <= i < 256, Tinv[i] = floor(2^127/(2^63+i*2^55+2^55-1)) */
        static UInt64Table Tinv => new UInt64Table(Intrinsics.ConstantData("\uFF02\uFF00\uFF00\uFF00\u80FF\uE03F\uF80F\uFE03\u8E56\u0FD0\uE550\uFD08\uFC11\u0FC0\uC0FC\uFC0F\uABA7\u06DD\u8565\uFB18\u8AC1\u5213\u2CF2\uFA23\uA867\u1855\uB221\uF92F\u3E11\uE0F8\u0F83\uF83E\u0F76\u2C70\u3FC2\uF74E\u03DB\u0F66\u3D98\uF660\u5742\uD00F\u03D5\uF574\u3952\u85BB\u8D5F\uF489\u2338\uBA87\uD52C\uF3A0\u9D66\u0F2B\uD648\uF2B9\u99FC\uE0D3\u8BCE\uF1D4\uF0F2\uF0F0\uF0F0\uF0F0\uF010\u0F00\u00F0\uF00F\u5239\uC434\uB71F\uEF2E\u5010\u00EE\u0EE5\uEE50\uD731\uCC0E\u03B5\uED73\u4DA3\uF3FC\u9118\uEC97\u9C8D\uC161\uB2A5\uEBBD\u9010\uAB95\u6403\uEAE5\uEA10\u0EA0\uA0EA\uEA0E\uD35D\uE2D8\u651F\uE939\uA198\u7603\uAC7B\uE865\u30DA\u25FE\u72E2\uE793\u568A\u1CD8\uB448\uE6C2\u36CC\u0E5F\u6CB0\uE5F3\u880F\uF70C\u982A\uE525\u100F\uDC52\u32D7\uE459\uE38F\u8E38\u38E3\uE38E\u2E11\u6A4C\uA688\uE2C4\u80E3\u1FC7\u780E\uE1FC\uE137\u7500\uA9C9\uE135\u0383\u0E07\u381C\uE070\u5760\u346C\u1F74\uDFAC\uBA58\uA037\u5C4C\uDEE9\uD9D2\u41F3\uEB2C\uDE27\u7C8B\u0DD6\uC8A6\uDD67\u1AB9\uC7F9\uF158\uDCA8\u5959\uD19C\u61EE\uDBEB\u291A\uF770\u171D\uDB2F\u740F\u40DA\u0DA7\uDA74\u6E92\uC036\u4256\uD9BA\uC80F\u6406\uB203\uD901\u1F44\uC915\u598E\uD84A\u435F\u0D79\u35E5\uD794\uF00E\uA482\u43FC\uD6DF\uD62C\u2B80\u80D6\uD62B\uE552\u3F5F\uE97C\uD578\uEC0E\u531D\u7B03\uD4C7\uC52E\u870A\u3289\uD417\u680E\u80D3\u0D36\uD368\u50AC\u4452\u083B\uD2BA\uD20E\u0D20\u20D2\uD20D\u0275\u28E5\u543E\uD161\u0D0C\uD258\u9FCB\uD0B6\uD00E\u0D00\u00D0\uD00D\uC8EA\u819E\u74A8\uCF64\u69CC\u5B41\uF8BB\uCEBC\u0CE2\u2508\u8A77\uCE16\uD243\uA886\u2752\uCD71\uCCCE\uCCCC\uCCCC\uCCCC\uF99F\u7607\u786C\uCC29\u93E1\u65C3\u27C0\uCB87\u6C96\u1BBD\uD85F\uCAE5\u032A\uB74F\u87E6\uCA45\u300D\uD967\u33FC\uC9A6\u46AD\u8711\uDA4E\uC907\uA78A\u0C86\u7890\uC86A\uCE0D\uE0C7\u0C7C\uC7CE\uF839\u89B9\u93D7\uC732\u980D\u80C6\u0C69\uC698\uD00D\u17F9\u7403\uC5FE\u4D1C\u5F9D\uC87B\uC565\uE07C\u0C4C\u07B0\uC4CE\u4CA6\u5D82\u2F85\uC437\uC774\u0495\u3DE6\uC3A1\uC30D\u0C30\u30C3\uC30C\u9E02\uC030\u0613\uC278\uE948\u95F6\uBBD5\uC1E4\u00C2\u1525\u500C\uC152\uC0C1\uC0C0\uC0C0\uC0C0\u300D\u00C0\u0C03\uC030\u02FF\u0BFA\u2FE8\uBFA0\uE8DE\uD278\u2A8A\uBF11\uA0BF\uE82F\uFA0B\uBE82\uDF5A\u700B\u9C91\uBDF5\u1AA3\u0766\u1047\uBD69\u5B7C\uB1CC\u535D\uBCDD\u40BD\uC526\u640B\uBC52\u69A1\uD630\u408C\uBBC8\u880C\uA54D\uE721\uBB3E\u6562\u0BAB\u5610\uBAB6\u2E8C\uE8BA\u8BA2\uBA2E\u6588\u0FF4\u862A\uB9A7\uE02F\u36F5\u43FA\uB921\u453B\uE3E0\uC36C\uB89B\u8171\u5C0B\u02E0\uB817\uB794\u9300\u00B7\uB793\u3659\u19BE\uBB5A\uB70F\u07D9\u0E43\u3134\uB68D\uB60C\u0B60\u60B6\uB60B\uE7E4\u18D1\u4855\uB58A\u8220\u9B94\uE68A\uB509\uFE97\u4685\u39D4\uB48A\uB40C\u0B40\u40B4\uB40B\uCF9B\u0B38\uF9B0\uB38C\uC80C\u8917\u6352\uB30F\u19D0\uDA55\u7C29\uB292\u2165\u590B\u42C8\uB216\uF00C\u5606\uB5C4\uB19A\uFD3C\u0B11\uD3B8\uB11F\u9D54\u8D74\u9B41\uB0A5\u2C0B\uC0B0\u0B02\uB02C\uDF0F\u496F\u21A1\uAFB3\u3ADE\u80AF\uDDC6\uAF3A\u29A5\u6715\u3E1F\uAEC3\uB931\u9882\u415C\uAE4C\u8A87\u3FD4\uE632\uADD5\u02B6\u0AD6\u2B58\uAD60\u51BC\u1E65\u0F89\uACEB\u6919\u0AC7\u9184\uAC76\u00AC\uC02B\uB00A\uAC02\uCD12\u8359\u69E2\uAB8F\u0F60\uE297\uBDD3\uAB1C\uAAAB\uAAAA\uAAAA\uAAAA\uF00B\uDC17\u2F35\uAA39\u5638\uA07F\u4A47\uA9C8\u55FF\u402A\uFAB5\uA957\uA8E9\u17C0\u3F57\uA8E8\u2B70\u8E26\u1708\uA879\uA80B\u0A80\u80A8\uA80A\uD422\uEA64\u7B16\uA79C\uCBC2\u7829\u0539\uA72F\u5C80\uE162\u1DF6\uA6C2\u73A8\u2D7B\uC439\uA655\u0721\u347F\uF6ED\uA5E9\uD40B\u95FA\uB502\uA57E\u5140\uB00A\uFD6B\uA513\u3751\u9683\uCF1D\uA4A9\u0291\u0A44\u2910\uA440\uD70B\u70A3\u0A3D\uA3D7\u3129\uCB03\u71A2\uA36E\uD0E0\uAE7C\u5E3F\uA306\u500A\u3BB6\uCF16\uA29E\uD772\u16CF\uC32B\uA237\u68EE\u5F72\u3985\uA1D1\u377D\uA8FC\u312E\uA16B\u891F\uF2CA\uA932\uA105\uA0A1\uA0A0\uA0A0\uA0A0\u3032\u732B\u1688\uA03C\uD80A\u809F\u09FD\u9FD8\u36D0\u2D78\u7A15\u9F74\u13E2\u2548\u65E7\u9F11\u2DDF\u53AE\uCC8D\u9EAE\u3A20\uDD5F\uAD23\u9E4C\uA416\u194A\u06C9\u9DEB\u9D8A\u89D8\uD89D\u9D89\u1308\uD641\u21C3\u9D29\u19B9\uC3FB\uE160\u9CC8\u6DFA\u3044\u169B\u9C69\u9C0A\u09C0\uC09C\u9C09\u6E10\u4A2F\uDE8E\u9BAA\u3CAA\uF03A\u6F9E\u9B4C\uC10F\uF957\u72FC\u9AEE\u09A9\u5BC6\uE7D9\u9A90\u33CE\u009A\uCD67\u9A33\u8F06\uBDE5\u22DA\u99D7\uD00A\u50EF\uE76B\u997A\uFB37\u5885\u1A51\u991F\uB00A\u4F5D\uBAC7\u98C3\u8099\u868C\uC809\u9868\u01C8\u2013\u4156\u980E\u425F\u097B\u25ED\u97B4\u58AF\uF68A\u750F\u975A\uB80A\u5C04\u2E02\u9701\u0097\u6A85\u5009\u96A8\uFDA7\u0964\uDA6C\u964F\u87E9\uD1B8\uCC72\u95F7\u0257\u095A\u2568\u95A0\u29FD\u9E08\uE497\u9548\uF209\u2094\u094F\u94F2\u26E5\uC025\u92DD\u949B\u9446\u4580\u8094\u9445\u6B7C\u0E72\uD1C5\u93EF\uA85C\u0939\u85C4\u939A\u345A\uB009\u9BE6\u9345\u889C\u0497\u1384\u92F1\u90E5\u8BBD\uEBF4\u929C\u9249\u4924\u2492\u9249\uD9CD\uBB02\uBCB8\u91F5\uF809\uD5E6\uB3C4\u91A2\u5009\u0091\u0915\u9150\uC091\u0FDB\uBC09\u90FD\u3009\u42AF\uCC02\u90AB\uC43B\u3E06\u3863\u905A\u9009\u0900\u0090\u9009\u823F\u08FB\u23EE\u8FB8\u6179\uFDC2\uA1E3\u8F67\uA219\uFDC3\u79D9\u8F17\uE41D\u7255\uAB39\u8EC7\uE783\u1408\u356D\u8E78\uC6CE\uE702\u17E0\u8E29\u4809\u3769\u5202\u8DDA\u1590\u95D7\uE33F\u8D8B\uB08D\uD3DC\uCB08\u8D3D\uF009\u008C\u08CF\u8CF0\uE023\u6514\u9C04\u8CA2\uD5CA\u815E\u841C\u8C55\u8C09\u08C0\uC08C\u8C08\u20C0\uDEB4\u50C8\u8BBC\uC75B\u139B\u344A\u8B70\u08B2\uE190\u6A87\u8B24\u6823\uA938\uF2FB\u8AD8\u465C\uEEAE\uCD1F\u8A8D\uDB46\u5669\uF870\u8A42\u20E0\uA239\u7469\u89F8\u89AE\uAE40\u4089\u89AE\u5DEC\u6E05\u5C4F\u8964\u9B50\uE981\uC73A\u891A\u33D7\u3A41\u80CD\u88D1\u8889\u8888\u8888\u8888\uFDDF\u0883\uDDF0\u883F\u87F8\uF780\u8087\u87F7\u0D40\u992D\u6FD5\u87AF\u7EF1\u34E4\uAB5F\u8767\u8720\u1300\u32AC\u8720\uACC6\u7A34\u0544\u86D9\uCE96\uACF1\u22B1\u8692\uD608\uE6D1\u8A7D\u864B\u8473\u5A0B\u3C34\u8605\u3C9B\u2CEE\u3761\u85BF\uAB89\u7765\u7B91\u8579\u3408\u4085\u0853\u8534\u0085\u7C1B\uDD35\u84EE\u9F9D\u084A\uF9C8\u84A9\u1008\uAB2F\u5D9B\u8465\u2108\u1084\u0842\u8421\u0CE1\uC757\uF94D\u83DC\u3368\u3FBE\u3052\u8399\uDB10\uC897\uACE3\u8355\uDF3B\u8D4F\u6E97\u8312\u3319\u93AC\u7503\u82CF\u20A3\uB9A0\uBFBE\u828C\u2BC5\uB326\u4E60\u824A\u8208\u0820\u2082\u8208\uDF8E\u123F\u35BC\u81C6\uD277\uFAF0\u8DA8\u8184\u462F\uB94F\u27E3\u8143\u4081\u1020\u0408\u8102\uBA98\u8BD1\u21B2\u80C1\u8081\u8080\u8080\u8080\u0201\u0804\u2010\u8040\u0000\u0000\u0000\u8000")); /* ulong Tinv[256]: 256 values */

        // PP? #if 0
        // Prints a dint64_t value for debugging purposes
        // (the C's print_dint, a debugging printer, is not here)

        /* put in r an approximation of 1/a, assuming a is not zero,
           with error bounded by 4.003 ulps (relative error < 2^-124.999) */
        static void inv_dint (ref dint64_t r, ref dint64_t a)
        {
          ulong h = a.hi; /* 2^63 <= h < 2^64 */
          /* First compute a 64-bit inverse t of h, such that
             t*h ~ 2^127, see routine inv_dint() in tan.sage.
             We note a = h/2^63, then 1 <= a < 2, and we write x = t/2^64 for
             the approximation of 1/a, with 1/2 <= x < 1.0 */
          int i = (int)((h>>55) & 0xff);
          ulong t = Tinv[i];
          /* now t is accurate to about 8 bits, more precisely the integer residual
             2^127 - h*t is bounded by 662027951208051476078044039717322752 < 2^118.995
             (attained for i=0 and h=2^63). The integer residual 2^127 - t*h
             equals 2^127*(1-a*x), thus 0 <= 1-ax < 2^-8.005.0 */

          /* first Newton iteration */
          UInt128 e = (((UInt128) 1) << 127) - (UInt128) h * (UInt128) t; // exact
          /* as Tinv was computed, we have 0 < e < 2^119 */
          e = (UInt128) t * (e >> 55);
          t += (ulong)(e >> 72);
          /* If we had no truncation, the residual 1-ax is squared at each iteration,
             thus we would get 2^127 - h*t < 2^(2*118.995)/2^127 <= 2^110.99.0
             The truncation e>>55 induces an error of at most t < 2^64 on the
             value of e after e = (UInt128) t * (e >> 55), thus of at most 2^-8 on t,
             while the truncation e >> 72 induces an error of at most 1 on t,
             thus the error on t is at most 1+2^-8.0
             Since h < 2^64, this can increase by at most 2^64*(1+2^-8) the value
             of 2^127 - h*t:
             2^127 - h*t < 2^110.99 + 2^64*(1+2^-8) < 2^110.991.0
          */

          /* second Newton iteration */
          e = (((UInt128) 1) << 127) - (UInt128) h * (UInt128) t; // 0 <= e < 2^111
          e = (UInt128) t * (e >> 47);
          t += (ulong)(e >> 80);
          /* With the same reasoning as above, the truncation e >> 47 induces an
             error of at most 2^-16 on t, and the truncation e >> 80 an error of
             at most 1, giving a total of 1+2^-16.0
             Since h < 2^64, this can increase by at most 2^64*(1+2^-16) the value
             of 2^127 - h*t:
             2^127 - h*t < 2^(2*110.991)/2^127 + 2^64*(1+2^-16) < 2^94.9821.0 */


          /* third Newton iteration */
          e = (((UInt128) 1) << 127) - (UInt128) h * (UInt128) t; // 0 <= e < 2^95
          e = (UInt128) t * (e >> 31);
          t += (ulong)(e >> 96);
          /* With the same reasoning as above, the truncation e >> 31 induces an
             error of at most 2^-32 on t, and the truncation e >> 96 an error of
             at most 1, giving a total of 1+2^-32.0
             Since h < 2^64, this can increase by at most 2^64*(1+2^-32) the value
             of 2^127 - h*t:
             2^127 - h*t < 2^(2*94.9821)/2^127 + 2^64*(1+2^-32) < 2^64.574.0
             This corresponds to:
             1 - a*x < 2^64.574/2^127 = 2^-62.426, thus the relative error is at
             most 2^-62.426.0 */

          dint64_t q = default; // the C's dint64_t q[1];
          r.hi = t;
          r.lo = 0;
          /* if a.ex = 0, then 1/2 <= a < 1, thus we should have
             1 < 1/a <= 2, thus r.ex = 1 */
          r.ex = 1 - a.ex;
          r.sgn = 1;
          /* we use Newton's iteration: r . r + r*(1-a*r) */
          mul_dint_21 (ref q, a, r);     /* -a*r, error <= 2 ulps */
          r.sgn = 0;                /* restore sign */
          add_dint (ref q, ONE, q);     /* 1-a*r, error <= 2 ulps */
          mul_dint (ref q, r, q);        /* r*(1-a*r), error <= 6 ulps */
          add_dint (ref r, r, q);        /* error <= 2 ulps */
          /* If all computations were exact, the residual would be squared,
             thus we would get 1-a*r = 2^(-2*62.426) = 2^-124.852.0
             To simplify the error analysis, we assume 1 <= a < 2 and thus
             1/2 <= r <= 1.0
             * since |ar| <= 1, the error of at most 2 ulps from mul_dint_21()
               translates to an absolute error of at most 2^-127; this error
               is multiplied by r <= 1, thus contributes to at most 2^-127 in the
               final value of r.
             * since 1-a*r < 2^-62.426, the error of at most 2 ulps in
               add_dint (ref q, ONE, q) translates to an absolute error of at most
               2^-189; this error is multiplied by r <= 1, thus contributes to at most
               2^-189 in the final value of r.
             * since q < 2^-62.426 and r < 1, the value of q after mul_dint()
               satisfies q < 2^-62.426, thus the error of at most 6 ulps translates
               into an absolute error of at most 2^-187 in the final value of r.
             * since r <= 1, the error of at most 2 ulps in add_dint (ref r, r, q)
               translates into an absolute error of at most 2^-127 in the final
               value of r.
             This yields a maximal absolute error of 2^-127+2^-189+2^-187+2^-127
             < 2^-125.999.0 Since r >= 1/2, this corresponds to a relative error
             bounded by 2^-124.999, or to less than 4.003 ulps, since in the
             binade [1/2,1), the ulp is 2^-128.0
          */
        }

        /* put in r an approximation of b/a, assuming a is not zero,
           with relative error < 2^-123.67 */
        static void div_dint (ref dint64_t r, ref dint64_t b, ref dint64_t a)
        {
          inv_dint (ref r, ref a);    // relative error bounded by 2^-124.999
          mul_dint (ref r, r, b); // error bounded by 6 ulps
          /* The error bound of 6 ulps for mul_dint() corresponds to a maximal
             error of 6*2^-128 in the binade [1/2,1), thus to a maximal relative
             error of 12*2^-128:
             r = b/a * (1 + eps1) * (1 + eps2)
             with |eps1| < 2^-124.999 and |eps2| < 12*2^-128,
             thus r = b/a * (1 + eps) with eps < (1 + 2^-124.999) * (1 + 12*2^-128) - 1
             < 2^-123.67.0 */
        }

        // Convert a non-zero double to the corresponding dint64_t value
        static void dint_fromd (ref dint64_t a, double b) {
          fast_extract (out a.ex, out a.hi, b);

          /* |b| = 2^(ex-52)*hi */

          uint t = (uint)__builtin_clzll (a.hi);

          a.sgn = b < 0.0 ? 1UL : 0UL;
          a.hi = a.hi << (int)t;
          a.ex = a.ex - (t > 11 ? t - 12 : 0);
          /* b = 2^ex*hi/2^64 where 1/2 <= hi/2^64 < 1 */
          a.lo = 0;
        }

        static void subnormalize_dint(ref dint64_t a) {
          if (a.ex > -1023)
            return;

          ulong ex = (ulong)(-(1011 + a.ex));

          ulong hi = a.hi >> (int)ex;
          ulong md = (a.hi >> (int)(ex - 1)) & 0x1;
          ulong lo = (a.hi & (~0UL >> (int)ex)) != 0 || a.lo != 0 ? 1UL : 0UL;

          // (the C switches on the rounding mode here: .NET rounds to nearest)
          hi += lo != 0 ? md : hi & md;

          a.hi = hi << (int)ex;
          a.lo = 0;

          if (a.hi == 0) {
            a.ex++;
            a.hi = (1UL << 63);
          }
        }

        // Convert a dint64_t value to a double
        static double dint_tod(ref dint64_t a) {
          subnormalize_dint (ref a);

          b64u64_u r = new() { u = (a.hi >> 11) | (0x3ffL << 52)};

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

          if (a.ex > -1022) { // The result is a normal double
            if (a.ex > 1024)
              if (a.ex == 1025) {
                r.f = r.f * 2.0;
                e.f = 8.98846567431158e+307;
              } else {
                r.f = 1.7976931348623157e+308;
                e.f = 1.7976931348623157e+308;
              }
            else
              e.u = (ulong)(((a.ex + 1022) & 0x7ff) << 52);
          } else {
            if (a.ex < -1073) {
              if (a.ex == -1074) {
                r.f = r.f * 0.5;
                e.f = 5e-324;
              } else {
                r.f = 5e-324;
                e.f = 5e-324;
              }
            } else {
              e.u = (ulong)(1L << (int)(a.ex + 1073));
            }
          }

          return r.f * e.f;
        }

        /**************** end of code copied from dint.h and pow.[ch] ****************/

        /* This table approximates 1/(2pi) downwards with precision 1280:
           1/(2*pi) ~ T[0]/2^64 + T[1]/2^128 + ... + T[i]/2^((i+1)*64) + ...
           Computed with computeT() from sin.sage. */
        static UInt64Table T => new UInt64Table(Intrinsics.ConstantData("\u054A\u9391\u60DB\u28BE\u3770\u7D4D\uD5F4\u7F09\uE410\u4F10\uA566\u36D8\uF158\uF7AE\u58EA\u7F94\u74B8\u9093\u1B8E\u6DC9\u6487\u8274\u4BBA\u0192\u69CF\u2C4A\u7AC7\u3F87\uD121\u4BAE\u8D7D\uBA20\uDF90\uAD17\u1C09\u3A67\uCE7D\u60D4\u758E\u4E64\u4A0E\uEF7E\u17E2\u2721\u6603\uF781\u25FF\uC7FE\u9B47\uD682\uC462\uFBCB\uC26D\uC9F2\u9FB3\uDB4D\uFA8B\uA797\u8FD9\uD3D1\u7C5E\uFAF9\uEEB1\u5D49\uA4BA\uE294\uCE7D\uCF41\u5742\u47E3\uD7EC\u9AFE\uDAEA\uBF1E\uCC11\u1580\u0D87\u26BD\uEF08\uFC33")); /* ulong T[20]: 20 values */

        /* Table containing 128-bit approximations of sin2pi(i/2^11) for 0 <= i < 256
           (to nearest).
           Each entry is to be interpreted as (hi/2^64+lo/2^128)*2^ex*(-1)*sgn.
           Generated with computeS() from sin.sage. */
        static dint64_t_table S => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0765\uB647\u7956\u480F\uD257\u6525\uC5F6\uC90F\uFFF8\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1BAA\uD4D8\uF35B\uCB3F\u88D5\u3803\u87F3\uC90F\uFFF9\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD9D1\u91B9\u0056\uB767\u1770\u84B8\u5872\u96CB\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA9FC\uB39E\uD06D\uF1D7\u2330\uF63C\u8FE6\uC90E\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u76D6\uF9AF\uE031\uD784\u541A\uCCBE\u4B55\uFB51\uFFFA\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7DCA\uD646\uE371\uF91E\uE9B5\u1877\uB5DF\u96C9\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u56DF\uAE3C\u3C87\uF56E\u2EF3\uD591\u690F\uAFEA\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCF2C\uFDA0\uEDCB\uC539\uEFC9\u1B33\uAFBD\uC90A\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4A4F\u9274\u21E3\u8500\uE453\u29D8\u7A67\uE22A\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAAC3\uBC9C\u1CCE\u00B2\u07F6\u8E78\uB98E\uFB49\uFFFB\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBE9C\uD174\u1068\uDE5B\uF5AE\u160B\u2EDA\u8A34\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA3C0\uD5FC\uDD49\u37B2\u68B4\uA2AE\u2BAC\u96C3\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD5A3\u6D4A\u07D1\uB560\uC889\uC30B\uCB7F\uA351\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1DA7\u1C2E\uD275\uCD34\u1B44\u866A\u0694\uAFE0\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4012\uD646\uFCA3\uF10B\u2EB5\u3A34\uD52C\uBC6D\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5171\u2B7C\u954B\u6A17\u9F37\u6EC0\u2F88\uC8FB\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA390\u72F4\u4724\u73D1\uB534\uFC18\u0DEA\uD588\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2541\uAECD\u4A73\u438B\u1676\u06BF\u6896\uE214\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2935\uA2F4\u2D01\uC4E9\u4844\u0476\u37CC\uEEA0\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7350\u000C\uE36A\uF0A0\uFF68\uC106\u73CF\uFB2B\uFFFC\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u61AF\u3F61\u8231\u60E7\u1D8F\u3183\u0A72\u83DB\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9BC4\u2A66\u4A2B\u7772\u9402\uB84D\u09A6\u8A20\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB55D\uD177\uA8B0\u56E0\u640C\u6A22\uB3A7\u9064\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u35C4\u4D3C\u7409\uF775\uAE65\u70CF\u0496\u96A9\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF1FA\uCAA7\uE4F5\u50FF\uC822\u2D14\uF896\u9CEC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDAFA\u768B\uB7F2\uDEC1\uAD69\u3904\u8BC9\uA330\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8C79\u8659\uC639\u76F8\u50D9\u6A68\uBA52\uA973\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4C2D\u3659\uFC09\uFDD2\uC60B\uD520\u8054\uAFB6\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9852\u600F\uEF13\u924B\u45D6\uCD89\uD9F3\uB5F8\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u87F1\u7326\uE106\uEB13\u0ABE\uEAD9\uC352\uBC3A\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1F6F\u1637\uA039\uB228\u0433\u0985\u3896\uC27C\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7389\u4BBF\u6C89\uC739\u5F0E\u4DA1\u35E1\uC8BD\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u037E\u4E5B\uB8C4\u6B47\uE1E9\u2542\uB759\uCEFD\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u16CB\uF707\u412C\u7337\u1BCA\u4AE0\uB922\uD53D\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8337\uE11C\u6D23\uBB28\u63B6\uC7B2\u3761\uDB7D\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6E62\u137C\u3B30\u3188\uA7AC\uF616\u2E3C\uE1BC\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA2F2\u3340\uF9C3\uEEB8\u098F\u83EE\u99D9\uE7FA\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u18AE\uAF6C\uB994\uED16\u4897\u74FE\u765D\uEE38\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAB96\u8EAE\uA548\u14E1\uF5B9\u2551\uBFEF\uF475\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8A37\u56D7\u29AE\u7047\u71A2\u4B98\u72B5\uFAB2\uFFFD\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3E5E\uF111\u8308\u3EAC\uD967\u7DC2\u456B\u8077\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2198\u8C9C\u7011\uDB1F\uE919\uD418\u023D\u8395\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4DB5\uFAAD\uDECD\uC5A9\u2E8E\u933C\u6DE5\u86B2\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4E44\u60C3\u5C98\u9796\uB55B\uD7AB\u8676\u89CF\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u116A\uC73B\uA90C\uDCDC\u39E8\uF127\u4A05\u8CEC\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA9DA\u75CC\uDF59\uA6E3\u75B7\u63DE\uB6A7\u9008\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEC22\u37FE\u4DE7\u899C\u4B4E\uE9A0\uCA6F\u9324\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC1FE\u1E07\u89A1\u000A\uD113\u7309\u8374\u9640\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB217\uE522\u863D\u49C4\u3A54\u28B5\uDFCA\u995B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFCA4\u1D0B\u0811\uE7BC\u9DCC\u6C68\uDD86\u9C76\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB85E\u4AAD\u913A\uF3FF\u98DF\uDA44\u7ABE\u9F91\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1260\u84EE\uEE60\uA5DB\uCED7\u49F2\uB589\uA2AB\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8619\u19F5\uB11E\u69FC\u436A\uCFD4\u8BFB\uA5C5\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB095\u6AB6\u2A1F\u0CD1\u8FCC\uBE2F\uFC2C\uA8DE\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u176B\u1179\uC4C9\u8C95\uF190\uA65E\u0432\uABF8\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF10D\u58B1\uF3BB\u3FEE\u32A6\u59FE\uA224\uAF10\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u855D\uD4FC\u1A34\u1603\u69AD\uEC18\uD418\uB228\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD302\u8D45\uFB5D\uCD73\u91F0\uB255\u9827\uB540\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4D70\u9071\u26D2\u187E\uFA4C\u4627\uEC68\uB857\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB1D3\u65D6\u8A03\uBDDD\u8A3A\u85F9\uCEF2\uBB6E\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC666\uE22F\uB074\uDFE1\uDC60\u9658\u3DDE\uBE85\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB26F\u48F6\u41DE\uAD5A\u2DCD\uE326\u3744\uC19B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u23A0\u409B\uE426\uDAB4\u213F\u20C0\uB93E\uC4B0\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD850\u4FCC\uC00E\u5CC8\u55B2\u4D30\uC1E3\uC7C5\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEFC3\u0AB2\u7120\uFA61\uCF77\uB157\u4F4D\uCADA\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDFD5\uDFB7\u132A\u65A3\u332C\uE21B\u5F96\uCDEE\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u209F\u1EBA\u580A\uAADB\uD1C1\uC18E\uF0D8\uD101\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAA02\u6A64\u05EF\uDF40\u84F0\u8022\u012D\uD415\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8912\uD1CC\uDF36\u1779\u5B55\u9DCD\u8EAF\uD727\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE8AA\u7AF8\uAEB9\uCBAB\u1377\uEB39\u9779\uDA39\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1E28\uCECF\uF445\uECE7\u6515\u8AED\u19A7\uDD4B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u83CD\uE6CA\u61AD\u0EBC\u17E5\uF27B\u1353\uE05C\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6266\uB4F1\uEECD\u26A0\uE720\uEBA6\u829A\uE36C\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8123\uDF80\uAECA\u82B0\u3123\u9594\u6598\uE67C\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7E80\u416E\uAF23\uB91C\u725F\u65EF\uBA69\uE98B\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u983B\uF591\uEE20\u7244\u8AEB\u2A18\u7F2A\uEC9A\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u182F\u2F34\uCDF2\u1050\uCDFC\u084C\uB1F8\uEFA8\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD27D\u44E2\u3FA0\u587F\uDA8D\u80D0\u50F0\uF2B6\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u81BD\u93BA\u20DE\u6437\u3C80\u6F1A\u5A31\uF5C3\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u598D\uA772\uDC4B\u4221\uD57A\u0AF8\uCBD9\uF8CF\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1920\uDA49\u3023\uD24D\u0CCA\uE9C0\uA405\uFBDB\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8FC2\u08AB\uFE25\u8B74\uC5A4\uFF6F\uE0D6\uFEE6\uFFFE\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9E6B\uE8B4\u8D68\uFD95\u8D76\uCFEE\uC035\u80F8\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF008\u9F0C\u9236\uFB4C\u6FFA\uBFED\uC071\u827D\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u72A7\u7B03\uB25A\uCB07\uF2A9\u5B30\u702F\u8402\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u96F4\u0068\uC689\u9D3D\u809D\uDEDC\uCE7E\u8586\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3F70\u5ECE\u5275\u009D\u6D49\uBA4E\uDA70\u870A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4306\u5334\u56F5\u9841\uBB04\u8FB3\u9315\u888E\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uC329\u6C38\u1D93\uA66D\uC245\u349B\uF77E\u8A11\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAFEF\u6BE0\u3336\u575F\uB922\uB28B\u06BB\u8B95\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u77C9\uF64E\u0D74\uCB59\u1AC8\u4792\uBFDF\u8D17\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u89D4\uE627\u3ECA\uF2BE\uEE8D\u66D9\u21FA\u8E9A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE724\u5CFE\u9CFF\u632B\uEE39\uB93D\u2C1E\u901C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u76EC\u3DD6\u464B\u609C\u8B33\u1DDB\uDD5E\u919D\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6E28\uE639\uF8BF\u6A1F\uD23A\uAAA5\u34CA\u931F\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF754\uDA6B\uA773\uAE4B\u2D45\uACF8\u3176\u94A0\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u301D\u5B8E\u955A\uE06A\u0339\uAA29\uD274\u9620\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2D50\uB21F\u7184\uFC8B\u3515\u601C\u16D7\u97A1\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE4DF\u18A2\uEEDF\u9DD1\u783D\uC5D5\uFDB1\u9920\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6C62\uF3C2\u0D23\u9FFA\u8D86\u0C0A\u8617\u9AA0\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7BE5\u577E\uB478\uDAB6\u54AF\u9DB5\uAF1A\u9C1F\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0D60\u528D\u5384\uDB89\uBBE6\u20A5\u77D0\u9D9E\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDEFE\u5EBC\uD355\u98DB\u8B02\u7613\uDF4B\u9F1C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCC0B\uA303\u5F44\u2F89\u0A19\uBB30\uE4A0\uA09A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD00C\u24AC\u23A6\uD29D\u8316\u49B7\u86E4\uA218\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7CC2\u1BA8\u3640\u2BE0\u9DFC\uB882\uC52A\uA395\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE348\uAD5B\u495E\u82D9\u976A\uDC17\u9E88\uA512\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4C5A\u857F\u8792\u1721\u5124\uC73B\u1213\uA68F\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u324A\u2B88\uF470\u3269\u3C27\uCB82\u1EE0\uA80B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1556\u8532\uDF80\u8E3B\u1C0A\u79E1\uC405\uA986\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1B46\uA008\u4B64\uC165\uA341\uA33D\u0097\uAB02\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF83E\u84EF\u9539\u811F\uE7F0\u58FE\uD3AD\uAC7C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4E4D\u6FE9\u18AC\u9A53\uB0F3\uED9D\u3C5C\uADF7\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5E2C\u4896\uF4EA\u9FE5\u9AC6\uF534\u39BC\uAF71\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4898\uBAE7\u6682\u63C6\u13ED\u4610\uCAE4\uB0EA\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB09B\u090B\u5332\u695A\u3088\uF93E\uEEE9\uB263\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3C37\u021E\u96E5\u992D\u54BB\u6B1E\uA4E5\uB3DC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4378\u09AD\u4DA7\u971F\uB58E\u3BF0\uEBEE\uB554\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u9137\u9F20\uACD7\u35EB\uAFEE\u5065\uC31C\uB6CC\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE3B8\u746D\uEF36\u9CC3\uF576\uD22C\u2987\uB844\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u484B\u4E58\u531C\uCDB0\u8EAD\u3084\u1E49\uB9BB\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB897\u658B\u2083\u55B9\uB256\u20C7\uA079\uBB31\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u36A5\uFC50\u0D21\u0A4B\u7182\u9EFD\uAF30\uBCA7\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7E01\uF46C\u0F79\uD1F9\u380C\uEE67\u4988\uBE1D\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8C67\u7965\uB5EB\u91A1\u2127\u9A0F\u6E9B\uBF92\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA934\uE528\u53F8\u7218\u1F9B\u7556\u1D82\uC107\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u104D\u0675\uBD47\uCDC2\uF96D\u9C81\u5557\uC27B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uDC37\u9EFD\uC2A5\u3122\u168D\u754B\u1535\uC3EF\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBE89\uAB6E\u2895\uF4FF\u222F\uAF6A\u5C36\uC562\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uE2E9\uDE27\u4739\u14D2\u7E8D\u4525\u2976\uC6D5\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uFA74\u6AD4\uE024\u004C\u8A98\u7BDE\u7C0F\uC847\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCB84\u5B0D\uE5AD\u4319\uB968\uE49E\u531D\uC9B9\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5EE2\u75A6\uDFE6\uFAA3\u7AF5\u5CA4\uADBD\uCB2A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uA6C3\u7555\u3B3C\u2E66\uF5D4\u0DEF\u8B0A\uCC9B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uAF38\uEC47\u0A9E\u3C54\u9192\u6FCF\uEA20\uCE0B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u62E4\uBAAD\u90BD\uA812\u516D\u476C\uCA1D\uCF7B\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u88F1\u604E\u2788\uB930\uFEFD\uA855\u2A1D\uD0EB\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2456\uA1D4\uC87B\u721F\u2482\uF50F\u093E\uD25A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uCEC4\uFDCE\u7926\u8796\uD680\uDF98\u669E\uD3C8\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6B4B\u611C\u2346\u1DF2\u4C54\u69FE\u415B\uD536\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u418C\uB12C\uD44D\u3090\u4764\uE6E0\u9892\uD6A3\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4BA5\u9043\uF2AA\uA573\u48A0\uFA00\u6B63\uD810\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2A6A\uE3FB\u9483\u2E34\u93F5\u98CB\uB8ED\uD97C\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3030\u182E\uB974\u362C\u015B\u0AE6\u804F\uDAE8\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uED8B\u2328\uA398\u3CCC\u9B35\uEAB4\uC0A7\uDC53\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u8D7E\u9D40\uD926\u1A5B\u099E\u25E8\u7918\uDDBE\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u54DF\uE2BF\u634B\uCCE2\uCA56\uFE06\uA8BF\uDF28\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u84EA\uBF3E\u95D5\u8AA8\u34FD\u08F7\u4EC0\uE092\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u3B6B\u9BA1\uF9BD\uF7A1\u4B38\u3189\u6A39\uE1FB\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u4E51\u3182\uC72E\u7B32\u5482\uB800\uFA4C\uE363\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u89E5\u989F\u9E6B\uD40E\u453A\u329C\uFE1C\uE4CB\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uD1CD\uFC7A\uCE1B\u2872\uF0B4\u8E22\u74C9\uE633\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0262\uFD78\u5CC5\uF1B6\u05DC\u0E69\u5D77\uE79A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uBDDA\u0485\u26C1\u4316\uD637\u4EDA\uB747\uE900\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u60B1\uC299\u9CFC\u0CC3\uE6C8\u4304\u815D\uEA66\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1140\uAE95\uF780\u1D90\u4AAA\u371C\uBADC\uEBCB\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uF9D4\u72B6\uEBC3\uC71D\uC6F0\uD086\u62E7\uED30\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u5CCB\uAEC8\u164D\u2A24\uBF86\u0E62\u78A4\uEE94\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u32BB\u0D34\u33B4\u5272\uECB1\u4A0E\uFB35\uEFF7\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u0F1E\u420B\uE9E3\u6C48\uD8F0\u37B1\uE9C0\uF15A\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u6323\u178C\u2AEE\u7F23\u26D3\uE6C1\u4369\uF2BD\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u337C\u458C\u10DB\u3C7F\u9E84\uC288\u0757\uF41F\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u7527\uC432\u6107\u93FA\u02A7\u92B1\u34AF\uF580\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uEF46\u233F\u9824\uE107\uAC45\u7BC6\uCA97\uF6E0\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u570C\u067C\u6012\uA9A5\uED66\uFFBF\uC835\uF840\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u1A18\u71DE\u8944\u08DA\u3A0D\uFE83\u2CB1\uF9A0\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u2AF3\uA7D4\uFBF4\u0343\u1742\uB66D\uF732\uFAFE\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\uB8D1\u1290\u7C91\u27C0\uCFDA\uC4D5\u26DF\uFC5D\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u52FA\u99C0\u7C37\u0237\uEEA4\u2696\uBAE1\uFDBA\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u539F\u0490\u6BA5\u0A9C\u7DAD\u3890\uB25F\uFF17\uFFFF\uFFFF\uFFFF\uFFFF\u0000\u0000\u0000\u0000\u77FF\u2F14\u873E\u6F53\u0525\u5C17\u0641\u803A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBC22\u973A\u83DC\u5CA1\uB6CB\u61F5\uE43A\u80E7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD24C\uF0C4\u97FD\u9FBA\uAC84\u6DEC\u72AF\u8195\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6E22\uEDFA\u123F\u6FB2\uD372\u7110\uB135\u8242\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u200A\u1F1A\u6593\u91A9\uB70E\u8DC5\u9F61\u82EF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0ABF\uF288\u9717\uBFD7\u6CB4\u17FF\u3CC9\u839C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u064A\u30CB\uFCFF\u246E\u6099\u9584\u8901\u8448\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD5F5\u857F\u7CAC\u5191\u0403\uBE2F\u83A0\u84F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u687B\u4B62\u88FE\u3278\u5CA5\u7C2F\u2C3C\u85A0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD18D\uC9BD\u3222\u8504\u74E5\uEC4C\u826A\u864B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u71A2\u5484\u9B07\u7E0B\uACF5\u5E25\u85C2\u86F6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0712\uE243\u1160\u4E09\uEC89\u5473\u35D9\u87A1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0291\uE456\uC8AF\u4F14\uB50B\u854A\u9246\u884B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC84C\u61D8\uCA83\uB892\u1421\uDA59\u9AA0\u88F5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE54A\u1AFC\u02A3\uC883\u765E\u712A\u4E7F\u899F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u130A\u2136\u58A0\u6605\u59F3\u9B67\uAD79\u8A48\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFA19\uEAD8\u7D79\u545F\uE13C\uDF15\uB726\u8AF1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0BC4\u5158\u675F\u21A6\u4502\uF6DA\u6B1E\u8B9A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB43\uCB9F\u5ADB\u101A\u2644\uD237\uC8F9\u8C42\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCD80\u15AE\uCBAF\u4D49\uBF66\u95CD\uD04F\u8CEA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7CBE\uB67A\u43C6\uDE2D\uF49B\u9B9D\u80B8\u8D92\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4867\uBFF5\uCFEC\uBBA4\u4364\u7346\uD9CD\u8E39\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u24B4\uF3BD\u2345\uAF0E\u90F8\uE243\uDB26\u8EE0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0F72\u59AA\uA824\u9311\uD777\uE430\u845D\u8F87\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB39A\u7A30\u016C\uB144\uB1B7\uAB06\uD50B\u902D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2292\u09B7\u072E\u09D1\uC58B\u9F5A\uCCC9\u90D3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8CC4\u25B7\uFE69\u6714\u0C54\u609F\u6B31\u9179\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u54AD\uA8C9\uA284\u33D0\uF9C5\uC560\uAFDC\u921E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA767\u04E4\u81E7\u1F84\u809D\uDB88\u9A65\u92C3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC16E\u1E71\u2191\uB178\uF544\uE896\u2A66\u9368\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1A42\u9767\u489A\u0001\uCE1C\u69E5\u5F7A\u940C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6FD9\uD5C1\uAF02\uD6C7\u4156\u14E5\u393B\u94B0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF023\u0F4E\u0665\uAC01\uC03F\uD75A\uB743\u9553\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u73B9\u46E9\uE1A4\uD9F8\u4FBA\uD79F\uD92F\u95F6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uABC1\u3B33\u556C\uA7A7\uBDE3\u74DD\u9E9A\u9699\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE19B\uF0CC\u3934\uC0A0\uB49C\u4750\u071F\u973C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC144\u43A2\uAA08\uD243\uA8ED\u2080\u125A\u97DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA5C6\uAC87\uC845\u19CE\uA708\u0B81\uBFE7\u987F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB9BD\u7FB9\u92A3\uC4B9\uFACB\u4D30\u0F62\u9921\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u57B6\u2357\u2D43\u1AB4\uB4A8\u6472\u0068\u99C2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6B85\u656E\uC655\u7E92\u0AB0\u0A6F\u9296\u9A62\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA043\u0326\u94F5\u698B\u95C0\u32CF\uC588\u9B02\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAC6F\uFFBE\u14E8\u9A56\u6A88\u0BFC\u98DC\u9BA2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD8AA\u94E6\u9541\uC7FD\u0E5F\uFF59\u0C2E\u9C42\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5779\uE8FD\u627D\u3E93\u47B1\uB181\u1F1E\u9CE1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAE68\u9638\u3954\uE25E\uC9E3\u0285\uD149\u9D7F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u35D8\u5C9C\u377D\u2CAD\uBC94\u0E28\u224C\u9E1E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0C8B\uC646\u1E10\uCC14\u1DFB\u2C1A\u11C6\u9EBC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBF8D\u834B\u5F46\uA88D\u0061\uF034\u9F55\u9F59\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8AA0\u0C11\u118A\u22CC\uA26D\u2AB6\uCA9A\u9FF6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u67CF\uBEA1\u6DF5\u7CEC\u6237\uE884\u9331\uA093\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0C35\u1936\uEA28\u71AC\u8AF6\u735D\uF8BC\uA12F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u402F\uBB3C\u36E7\u166C\uFD1B\u521B\uFAD9\uA1CB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u234E\u359A\u67EE\u3B51\uB0C0\u48EE\u9928\uA267\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u377C\u20D4\u372E\u9443\u1243\u5995\uD349\uA302\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC69C\u20D4\uA8A7\u0CA9\u38E5\uC39A\uA8DC\uA39D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2DDE\u301A\u3CF5\uBF62\uF747\u048F\u1983\uA438\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u75CC\u8D79\u51CC\u23D2\uC5B0\uD849\u24DC\uA4D2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA2B\uE11A\u39FF\u189D\u85DB\u3917\uCA8B\uA56B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u01FB\uAA85\uEBF3\u8C33\u2049\u6000\u0A2F\uA605\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u83D9\u0221\uD6E4\u9B3A\uFADC\uC4FB\uE36A\uA69D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u68A3\u9934\u6E75\u149F\u489E\u1F2F\u55DF\uA736\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9781\u56A6\u39F8\u6B2A\u3291\u6524\u612E\uA7CE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCC55\uE6E9\uA2C2\u3463\uD969\uCD04\u04FA\uA866\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE82D\u53E2\u4C4F\u6CC1\u2FFD\uCCD5\u40E6\uA8FD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9AF8\uDA92\u625F\uD147\uAE5E\u1AAC\u1495\uA994\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4B9D\uB53B\uEE81\uB714\uDD63\uACEF\u7FA8\uAA2A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9BFD\uDBDA\uDFC4\uE1B3\uBA8A\uBA89\u81C4\uAAC0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uECDE\uB0D2\uEE69\uF17C\uF410\uBB24\u1A8C\uAB56\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA94C\u89C1\uDA80\u1BEC\uFD15\u6764\u49A4\uABEB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB59\uE982\uA0DD\uF86B\uF9A9\uB91E\u0EAF\uAC80\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDB96\u8608\u1626\u44BF\u82AF\uEB92\u6952\uAD14\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF1FB\uEB04\uD4CF\u9D30\u4151\u7BA2\u5932\uADA8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2565\u6542\u8178\u3D53\u620D\u280C\uDDF3\uAE3B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF326\u42E8\u0990\uF74D\uDF10\uF1A2\uF739\uAECE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u95BF\u726B\u9B8F\uA89A\uA1DE\u1B83\uA4AC\uAF61\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2D51\uFC46\u9E67\u8C67\u7C06\u2B50\uE5EF\uAFF3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBCD2\u5C94\uD00D\uE4CA\uF6DA\uE966\uBAA8\uB085\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE614\uD576\uE132\u8D8B\uF9F9\u6117\u227F\uB117\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE5BD\uC3E3\u4F32\u2478\u4889\uE0DF\u1D18\uB1A8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD5AE\u05FF\uD4BD\u8CC7\uD507\uFA9A\uAA1B\uB238\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEF59\uC469\u7EBB\uAC9F\uEB87\u83C1\uC92F\uB2C8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF740\u9164\u3510\u5D66\u323C\u959C\u79FA\uB358\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8C60\uF6C1\u468E\uA156\u802E\u8D78\uBC24\uB3E7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8C55\u6901\u350F\u4A85\u89FD\u0CE3\u8F55\uB476\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* dint64_t S[256]: 256 entries */

        /* Table containing 128-bit approximations of cos2pi(i/2^11) for 0 <= i < 256
           (to nearest).
           Each entry is to be interpreted as (hi/2^64+lo/2^128)*2^ex*(-1)*sgn.
           Generated with computeC() from sin.sage. */
        static dint64_t_table C => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB9DF\u7ECC\u437D\u3031\u0E95\u10E8\uB10B\uFFFF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEC68\u9EDF\u1077\u38E3\u926B\u7454\uC42C\uFFFE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB047\u0DED\uF9AE\u69FF\u75BA\uBC62\u3964\uFFFD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8EE2\uA19F\u03F7\uB479\uDABB\uDC96\u10B4\uFFFB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE13F\uD508\u93C5\u8CC1\u8571\u29DE\u4A1E\uFFF8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u54FF\u66FD\u6DF6\u4336\u095B\u5A8D\uE5A2\uFFF4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE5D1\u47C9\uED06\u5428\uBB13\u865B\uE343\uFFF0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1732\u6696\u5523\u5657\u65D9\u2668\u4304\uFFEC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDC21\uBB0A\u9423\u53AA\uC508\u1533\u04E7\uFFE7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u864E\uD42D\u9F32\u7D20\uC17A\u8E9F\u28EF\uFFE1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC436\u449E\uF038\u4FD8\u72DB\u2FED\uAF21\uFFDA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB9C5\uD541\u49B4\u6646\uE4E9\uF7BA\u977F\uFFD3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE09C\u421A\uCA3F\u5595\uA0A9\u4600\uE210\uFFCB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE545\uAA3B\u6208\u1C67\uF98B\uDC0E\u8ED6\uFFC3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7C48\u9109\uD60A\uCCFE\u1E83\uDC8B\u9DD8\uFFBA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u453E\uAF59\u8EDA\u421E\uEF1D\uCB6B\u0F1B\uFFB1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7844\uDA3E\u65C2\uD2C6\u947D\u8DF6\uE2A5\uFFA6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u938B\uA089\u62CC\u1E18\uDE6A\u6ABA\u187C\uFF9C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u710F\u5A05\uD319\u2DAB\u6443\u098F\uB0A7\uFF90\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAE6B\u73CC\u3149\u519C\u6A03\u738D\uAB2C\uFF84\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u016F\uDDA3\uF30A\u3EA4\u893C\u130C\u0814\uFF78\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u28FB\u979F\u5851\u1B9D\u1E19\uB39E\uC765\uFF6A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB0F1\u6EE3\uBB6A\u50A7\u7867\u8208\uE929\uFF5C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u858A\uF1AB\u8633\u0F66\uD0A9\u0C41\u6D68\uFF4E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u296A\u8F69\uC182\uB085\u0134\u416B\u542A\uFF3F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC09C\uE2EE\u1939\u27E3\u0364\u71CA\u9D79\uFF2F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0EA9\uA354\u1326\uF597\u30D7\u4EC4\u495F\uFF1F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC3F8\u4271\u0154\u1F19\u48D1\uEAD8\u57E5\uFF0E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF725\uB64D\uD3A9\uE0AB\u39A5\uB998\uC917\uFEFC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2740\u87EF\u413E\uEC34\uAE54\u8FA2\u9CFF\uFEEA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF96C\uA72F\uB949\u2F88\u603B\uA29C\uD3A8\uFED7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE9EF\uC726\u0EFD\u4139\u2CF0\u8929\u6D1E\uFEC4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC817\uC3AB\uCC53\uB7B6\uF04D\u3AE4\u696D\uFEB0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1C20\uF210\u6EE4\uD3AF\u22A5\u105C\uC8A1\uFE9B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5E10\u1050\u70C9\u0B4F\u3B2E\uC304\u8AC6\uFE86\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEAC2\u3F6F\uCF2B\u2907\uD6A2\u6D33\uAFEB\uFE70\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA8F6\u4B7D\uAA36\uD54F\uA224\u8A1A\u381C\uFE5A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u18A4\u73A8\u8753\u87B8\u0A62\uF5B9\u2367\uFE43\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCAF7\uC429\u98C2\u0085\uAEFC\uECD7\u71DB\uFE2B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u74EF\u9DB6\u1D95\u90CD\u9A3D\u0CFE\u2387\uFE13\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBDCD\uE91C\u5C51\u9BFE\u3D28\u546C\u3878\uFDFA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u23FD\u626A\uD247\uE276\u2FD4\u220C\uB0BF\uFDE0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u539D\u1D19\uDB33\u499D\uB62F\u356D\u8C6B\uFDC6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6470\uC07A\u397C\uFAC7\u091B\uAEBA\uCB8C\uFDAB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6977\u0A18\u7074\uD6E2\u6401\u0EAA\u6E34\uFD90\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFC78\u2696\uB8CD\u61BE\uD6C5\u367D\u7472\uFD74\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD91\uF346\u6582\u6C69\uDC39\u67EE\uDE58\uFD57\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uABBE\u1C1D\uBD95\uEAE6\uB50B\u4528\uABF8\uFD3A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAD7E\u8F11\u8725\u863B\u8735\uD0BC\uDD63\uFD1C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6709\u9D10\uAB9F\uA06F\u41F2\u6D96\u72AD\uFCFE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u99F4\u8F49\u6430\uA4E0\u464C\uDEF1\u6BE7\uFCDF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7E73\u3891\u2B4D\uA3E2\uD43A\u484C\uC926\uFCBF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u391C\u7CB4\u2CAC\u5D58\u3C60\u2D60\u8A7C\uFC9F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2955\uF2E6\u0268\u0288\uD673\u720E\uAFFD\uFC7E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA4BD\u6C8D\u254B\u1C0D\uBC4B\u5A5B\u39BE\uFC5D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1769\uCB5C\u78FF\u2567\u49AB\u8A5D\u27D3\uFC3B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7EA2\u8941\uB492\u9433\u60C2\u0630\u7A52\uFC18\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2C5F\uDBA1\uFD7F\u25AA\u7375\u31EB\u314F\uFBF5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF1B8\u99DF\uC948\u7190\u516E\uD191\u4CE0\uFBD1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u473C\u2B84\uE863\uE63A\uBB09\u0903\uCD1D\uFBAC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD459\uEC3D\u66F0\u75DF\uB917\u5BF5\uB21A\uFB87\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1487\uF5A8\u9D5E\u61CE\uB985\uADDD\uFBEF\uFB61\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9C17\u879C\u4683\uB4B5\u70F7\u41E7\uAAB4\uFB3B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u722F\uFD2A\uA361\u2172\u8156\uBAE5\uBE7F\uFB14\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u48AC\u4503\u880C\u2079\uE559\u1B42\u376A\uFAED\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0AB1\u67F9\u8AA3\u4A18\u211F\uC4F4\u158B\uFAC5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u71D8\u5CC7\u5ECD\u1065\u37D4\u7968\u58FD\uFA9C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB237\u3FB5\u96A5\u1FE1\u6671\u5979\u01D8\uFA73\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1E24\u7A59\u77C7\uD243\uA3A3\uE55D\u1035\uFA49\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDA65\u7F62\u393C\u431C\uE4E0\uFC96\u842F\uFA1E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDC8F\u10ED\uBF45\uBA5D\u28AB\uDDE3\u5DE0\uF9F3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2980\uD19B\uAE08\u4504\u4628\u272C\u9D63\uF9C7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uECDC\u0F80\u5D85\u7868\u81EB\uD577\u42D1\uF99B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F02\uF80E\uC17B\u80E8\uE82A\u44D4\u4E48\uF96E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF292\u2ED7\uA135\uC0E2\u6C45\u304E\uBFE2\uF940\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0BD2\u6A92\u6E4D\u68FC\uCDBE\uB1D6\u97BB\uF912\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBCD7\u7F8F\u914C\u9701\u42A0\u4238\uD5F1\uF8E3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBC14\u4FF5\u07F5\uAC9F\uE76C\uB902\u7A9F\uF8B4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC1E1\uADAF\u9DFA\uB36A\uF48A\u4C7A\u85E4\uF884\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u91BB\u9888\uC6B4\uC7AD\uB952\u9186\uF7DC\uF853\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFE05\uD284\u175B\uA776\u5CB5\u7B9C\uD0A6\uF822\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD41C\u19AE\u7EFC\uA76F\u6390\u5CAF\u1060\uF7F1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAA1E\u3F78\u8581\u7307\uFCB8\uE51D\uB728\uF7BE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u33CA\uE9DD\uFFCE\u214C\u12C6\u239E\uC51F\uF78B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC197\u7680\uAD88\u4BEC\u23B2\u852A\u3A62\uF758\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1330\u0D63\u07E5\uF991\uDE49\uD4ED\u1712\uF724\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEED7\uB18B\u117E\u50CA\u8589\u3C32\u5B50\uF6EF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFC23\uCC1F\u1F59\u2C79\u19E8\u424B\u073B\uF6BA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF8A7\u97CD\u4551\uCE8C\u48A4\uCC80\u1AF4\uF684\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3956\uE049\u358D\u119D\u2119\u1DFC\u969E\uF64D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F24\u4C5A\uE595\u9DC7\u9026\uD7B5\u7A58\uF616\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD6B5\u2768\u15E7\uC8C6\uA1C6\uF85B\uC646\uF5DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD13F\u62ED\uD4BF\uED0D\u88CA\uDC40\u7A8A\uF5A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6C8A\u2BAB\u2BBB\u275A\u6CDA\u3D44\u9747\uF56D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFEBC\uAAA0\u4484\u8DA6\uFEB9\u32BF\u1C9F\uF534\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u18C5\u03B7\u5C7F\u163C\uD2EC\u316E\u0AB6\uF4FA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u37BF\uFA6A\uC4AA\u890A\u82B7\u0B59\u61B0\uF4BF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD52\u7D11\uD3B8\uF8F9\u939B\uEFBF\u21B0\uF484\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC369\u6C07\u0686\u667E\u254B\u6B01\u4ADD\uF448\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u96E5\u1F58\u794A\u5019\u662F\u6688\uDD5A\uF40B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7A3D\u7FFA\u535A\u18EF\uCE8A\u28B2\uD94D\uF3CE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1C37\u49F3\u9B4B\u50F2\u2242\u54BA\u3EDB\uF391\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC3E4\uCF6B\u1ACD\u0D98\u3966\uEA9D\u0E2A\uF353\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u56A2\u455D\u6BDC\uA548\u8F74\u4708\u4762\uF314\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE9E6\u92EC\uE53F\u431B\u997D\u233E\uEAA8\uF2D4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8F6C\u915E\uCDBF\uEBAD\uE320\u94FF\uF823\uF294\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1E55\uE8C5\uED81\uAF0E\uF286\u0E72\u6FFC\uF254\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC0C7\u103C\u2E89\uE711\uF350\u5E0B\u5259\uF213\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB713\uDDC2\u6A35\u844E\u28A2\uAE74\u9F63\uF1D1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u88B0\u9880\uAC72\u8F6B\u2643\u8671\u5743\uF18F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB42B\u758F\u081C\u2730\uD0F4\uC8CB\u7A21\uF14C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7316\u5B28\u7DB3\u6712\u25FD\uB437\u0827\uF109\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3185\u19EF\u57B1\uC4E5\uCA0F\uE336\u017E\uF0C5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u125F\u3ED5\uA990\u973E\u5F7E\u4C05\u6651\uF080\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1D28\u5C56\u39EC\u992D\uA3E8\u407A\u36C9\uF03B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD1D4\u5319\uF7B5\u62AE\u555D\u6DF1\u7311\uEFF5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB641\uE16A\u18A5\uF03A\uDF0F\uDD2C\u1B54\uEFAF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC085\uD33B\u0E8A\u767C\uCDA6\uF23E\u2FBE\uEF68\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8CDE\uEEB2\u8BF0\uE239\u0B37\u6C6C\uB07B\uEF20\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB01B\uB664\uC20F\u86F8\uE307\u6611\u9DB6\uEED8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u279F\u18A9\uC3D0\uA1D2\uCD0F\u548A\uF79C\uEE8F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u68BE\u30D3\u7738\u7872\u016B\u0813\uBE5A\uEE46\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3B4A\uBFA1\uA1EE\uFEE6\uD3B1\uABAC\uF21C\uEDFC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF5DF\uB9FB\u5196\u1181\uD652\uC504\u9311\uEDB2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u25E5\u76A1\u1020\u7289\uC601\u3455\uA167\uED67\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA031\u4F8A\uE98C\uDDFF\u3D4F\u344C\u1D4B\uED1C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8AB0\u3857\u2EB2\uA839\u306F\u59EA\u06EC\uECD0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6181\uAC1D\u0231\u7E61\u3145\u946A\u5E79\uEC83\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0889\uE3DD\u047A\u0278\u7BD1\u2D22\u2422\uEC36\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2CA6\uADC6\uCCB9\u1E99\uCB00\uC767\u5815\uEBE8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0661\u656E\u311E\u0DAE\uF5FF\u606F\uFA84\uEB99\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u655D\u2AB3\u9C6C\u39E3\u5617\u4F34\u0B9E\uEB4B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF1D7\u156B\uBBB5\u3383\uF52F\u4453\u8B94\uEAFB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u47A1\u3A06\u98AD\u24DB\u84FE\u49F5\u7A97\uEAAB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1C83\u449B\uA5EA\u4A0C\u1F05\uC3A9\uD8D8\uEA5A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE823\uA1B5\u45B4\u15AD\uCD62\u6E49\uA68A\uEA09\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC826\u1056\uD4BD\uCD24\uDC8B\u5FDE\uE3DE\uE9B7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBAFA\u9ADF\u2B19\u89A9\uF60F\u077C\u9107\uE965\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAE02\u06E5\uC26A\uACB1\u045D\u2D27\uAE37\uE912\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E1F\uB3D9\u2AFF\uF897\uDFBB\uF1AE\u3BA1\uE8BF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6186\uC437\u1E78\u9FEC\uC46F\uCE95\u397A\uE86B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7B6F\uBFB8\u378A\uBFE8\u9232\u95EC\uA7F5\uE816\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u80FE\u6C6F\u0FE5\uDBFB\uD508\u7233\u8746\uE7C1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA92F\u9D48\u2952\u1251\u9786\uE63B\uD7A1\uE76B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE02E\uCE96\u81B9\uE2BA\uFE9C\uCD02\u993C\uE715\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4D76\uC643\uEDB4\u82FC\uAF06\u5997\uCC4C\uE6BE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9960\uC385\u3E32\uDD2A\uFC59\u16F4\u7106\uE667\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3130\u6AB0\uB68F\u7613\uE1E5\uE7E2\u879F\uE60F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBD79\u7C93\u5CD6\u9B69\uC560\u06D4\u1050\uE5B7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE7EA\u3A15\u210A\u5A7C\u0388\u05C8\u0B4D\uE55E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2554\u8029\uA58C\uE1F5\u46BC\uCE22\u78CD\uE504\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u515D\u67F5\u85AE\u1227\uA7B4\uA08F\u5909\uE4AA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD6AC\u9E3C\u3B5B\u20D6\u9856\u14E0\uAC38\uE44F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4E99\uAE07\u2551\u5699\u98D9\u19E7\u7291\uE3F4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3176\u12C6\u97DC\u0D11\uB732\uF556\uAC4C\uE398\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u351A\uFAD8\u3E2F\u3656\uD8EC\u439C\u59A4\uE33C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA4A2\u2E60\u4DD2\uD6FE\uCF83\uF7C2\u7ACF\uE2DF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u08ED\uA2D5\u138A\uFD39\u3751\u5B48\u1009\uE282\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE6F5\u1A1B\u1DF0\uE052\u2123\u0E00\u198A\uE224\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5810\u2F8C\uA837\uF4E8\u8691\u05ED\u978C\uE1C5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0325\u0F4D\uD460\uE2F9\u892C\u8F1F\u8A49\uE166\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7899\uBA87\uA9D9\u6BA8\u7C96\u4B8D\uF1FD\uE106\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7946\u7981\u98FE\u6D6C\uBB9C\u32F2\uCEE2\uE0A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7367\uA519\u6038\u55FF\u486C\u92AA\u2133\uE046\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD884\u6547\u88FF\u7205\u37F5\u0D8A\uE92D\uDFE4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u78DD\u013D\u350F\uAB01\uE890\u9BBE\u270A\uDF83\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u85DD\u1034\u8B2F\u64A5\u0404\u8AA6\uDB08\uDF20\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAE6D\uFEC3\uAA71\u4B19\u4CFB\u7CA9\u0563\uDEBE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u69CA\u548F\u8F15\u0424\u3805\u6919\uA658\uDE5A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6659\u0167\uB10A\uD597\u5037\u9C07\uBE24\uDDF6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3B5E\u8219\u45B9\u739C\u678A\uB620\u4D05\uDD92\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCAAC\u76CB\uE0EA\u49C6\u92FD\uAC86\u5339\uDD2D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB4E8\uB482\u9FD0\uB206\uF2AA\uC8AA\uD0FE\uDCC7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u64E5\u375B\u017E\uACA8\u45D5\uA827\uC693\uDC61\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF4A1\uD543\uFD40\uCCB7\u4B0E\u3C97\u3437\uDBFB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u43FC\u53DA\uB632\u2C19\uEC87\uCB71\u1A28\uDB94\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uECBC\uBEF2\u479C\u5A98\u38A9\uEDE2\u78A7\uDB2C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAB62\uCFF0\u7C1B\u5B26\u2710\u90A0\u4FF4\uDAC4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uDC1A\u3D83\uBDE7\uE257\u29F4\uF3C9\uA04E\uDA5B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u91AC\u6DAB\u1DCB\u28E8\u8C29\uAAB8\u69F7\uD9F2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFF6F\uFC2F\uDC69\uC4E4\u9BBB\u9BDF\uAD2F\uD988\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4B67\uD2E7\u5AD6\u1BB3\uA15A\u009D\u6A38\uD91E\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB632\u78F1\uA8FF\u1ED1\uA48B\u6517\uA152\uD8B3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u74A4\u6635\uFE00\u24B9\uFCDB\uA80F\u52C0\uD848\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u03DB\u99B8\u2D28\uCED1\uB011\uFABD\u7EC4\uD7DC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA1B8\uE67B\u8E80\u0CB7\u9D8B\uE0A3\u25A1\uD770\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u562B\u5B38\uBFD6\u6CB3\u76CC\u2F67\u479A\uD703\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u11D7\u5706\u082B\u083F\u8570\u0EA8\uE4F1\uD695\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7D99\u5E9F\uEFC0\u7AFB\u3E7E\uF7D6\uFDE9\uD627\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4F18\u535D\uB755\u7190\uA351\uB606\u92C8\uD5B9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4096\uABAA\uAE97\u7D00\u7018\u65CC\uA3D1\uD54A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3E69\uDAC8\uE8B6\uF630\u1819\u750D\u3148\uD4DB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u98D2\u1686\u63A3\uDC46\u8FC9\uA2D6\u3B72\uD46B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8591\uD0EE\u4F6B\uB77D\uE4D0\uFF34\uC294\uD3FA\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u94DC\u1A63\uAC74\uA8FA\uA41C\uEB07\uC6F4\uD389\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE0DD\u2F00\uDDB7\uEEEA\u0E16\u17D7\u48D8\uD318\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u07E5\u1CE5\uFD1C\u4300\u1918\u87A9\u4884\uD2A6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u275F\u2537\uA7E4\u981B\u4236\u8CD6\uC640\uD233\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEB4C\uAEFF\u85A5\uDA74\u2C86\uC9DE\uC252\uD1C0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uEF92\uE8AB\uEA20\u744F\u0EED\u313C\u3D02\uD14D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCDE5\u3D2E\u8EB1\u77A1\uF098\u053A\u3696\uD0D9\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1C21\u6CB6\u685F\u6B8A\uB43E\uD7C9\uAF55\uD064\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2D10\u8121\u00DD\uDAF2\uF23C\u8A4E\uA789\uCFEF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF973\u5C1B\u6044\uDFCB\uA1B1\u4D7C\u1F79\uCF7A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u454E\uF10C\u7090\u04D2\u90AC\uA123\u176D\uCF04\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7892\u6DEF\uBFF6\uF5BA\uAB8B\u5406\u8FAF\uCE8D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4684\u1A03\u9186\u93E3\u13B3\u83AE\u8887\uCE16\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA4AA\u7179\u31DB\u23AF\u059E\u9C3A\u023F\uCD9F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB9D3\u6B8D\u74E3\u6494\u8E7D\u5835\uFD21\uCD26\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF0B0\uD7AA\u07FB\u83E9\u1177\uC069\u7976\uCCAE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB50\uE08B\uCE18\uF839\u9CA1\u2BAC\u778A\uCC35\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u51BE\u3434\uB7F3\u70CB\u0DD5\u3EBA\uF7A6\uCBBB\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u40AB\uE511\u661B\u2293\u0777\uEBFF\uFA15\uCB41\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u46D8\u6318\u4BE1\uD994\uB553\u736E\u7F24\uCAC7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u84DE\u3E67\uEDEB\u5328\u61A9\u6253\u871D\uCA4C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3225\uE169\u241B\u8335\uDA7A\u931F\u124C\uC9D1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC2B0\u1249\uE96E\u83B0\uA74B\u2D40\u20FE\uC955\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE771\uB34E\u2C00\u0B56\u0F62\uA4ED\uB37E\uC8D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u82E0\uB833\u2939\u6586\uF0A7\uBAF7\uCA1A\uC85B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFD2C\u6877\u1BC8\u02B3\u6749\u7CA0\u651F\uC7DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u59F1\u9E90\u4950\uD5C1\u4634\u4362\u84DA\uC760\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE2A4\uA6B4\uC1B1\uCFE6\u608E\uB4C6\u2998\uC6E2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uFB41\uAF5A\u503B\uE993\uA43C\uC232\u53A8\uC663\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u326B\u9267\u25D9\u43DA\u05A7\uA8BA\u0358\uC5E4\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7E74\u7550\u9060\u0AB4\u3CCA\uF0EC\u38F6\uC564\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u92FA\uF1ED\u950C\uDD40\u53B6\u6EA5\uF4D2\uC4E3\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE85C\u0CA8\u68F3\u9DD7\u06A3\u40DD\u373A\uC463\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCDB2\u6665\u7813\uA87E\uF5A4\uD175\u007D\uC3E2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBABB\u6E4C\uE138\u8AC9\uA830\uD50C\u50EC\uC360\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uA9E0\uD986\uF010\u74C8\u628B\u4AC6\u28D7\uC2DE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8B0D\uC8C1\u1E9B\uB704\uCD38\u7C1F\u888D\uC25B\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0BD7\uB8B2\u715C\uBDF0\u6E90\uFCBB\u705F\uC1D8\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0A22\u216E\u8573\u1785\uF69A\uAA2F\uE09F\uC154\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u854A\u933C\u5328\u2BDA\u5D44\uABD6\uD99D\uC0D0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1957\uE0ED\u6968\u6DD0\uD322\u7297\u5BAB\uC04C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6E78\uDD13\u2D86\uE4E6\u84C6\uB8BB\u671A\uBFC7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2455\u6B01\u655D\u0D46\u30DB\u81B4\uFC3D\uBF41\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3355\uF854\uEF03\u2715\u9116\u19ED\u1B66\uBEBC\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB177\u7D43\uF7B6\u29D7\u9630\u1699\uC4E7\uBE35\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6D5D\u528D\u320F\uAC85\u76F0\u557D\uF913\uBDAE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uE213\uD5D8\u6923\u2EA3\u9279\uFCBE\uB83D\uBD27\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u336D\u34BE\u4967\u4A48\u25EA\u7AAF\u02BA\uBCA0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uAF56\uFC73\u405F\u727C\uD583\u859A\uD8DC\uBC17\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u25B6\u68E8\uD840\uFCE8\u095C\u1B93\u3AF8\uBB8F\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u250C\u1C1A\uE35E\u5120\u1DDC\u823B\u2961\uBB06\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u47D8\u3474\u1477\u3320\u6802\u4694\uA46D\uBA7C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0024\u1444\u32D0\u39DB\u0DB3\u3CCA\uAC70\uB9F2\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uF4DB\u2B8B\uE3B2\u9DE1\uB21A\u7FFC\u41BF\uB968\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u85C9\u8285\uF4F0\uA726\uF647\u720D\u64B0\uB8DD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FDB\uA5FB\u1D1E\u1C04\uCE26\uBB6B\u1598\uB852\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uD035\u3F3E\u3572\u2E7A\uA9F2\u4ADB\u54CE\uB7C6\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u496A\uB23F\uF63B\u7F86\u7448\u5545\u22A7\uB73A\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC88C\u943D\u28EF\uEB2D\u64F2\u557E\u7F7A\uB6AD\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u87F7\u12B9\u015F\uEA7C\uA892\u0C13\u6B9E\uB620\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8D13\u4B60\uD282\u737D\uDD4A\u7F14\uE769\uB592\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* dint64_t C[256]: 256 entries */

        /* The following is a degree-7 polynomial with odd coefficients
           approximating sin2pi(x) for -2^-24 < x < 2^-11+2^-24
           with relative error 2^-77.306.0
           Generated with sin_fast.sollya. */
        static DoubleTable PSfast => new DoubleTable(Intrinsics.ConstantData("\u2D18\u5444\u21FB\u4019\u6203\u4544\uA626\u3CB1\uBE53\uE625\uABBC\uC044\u8D63\u678D\u66BC\u4054\u9669\u4CA1\u3155\uC053")); /* double PSfast[]: 5 values */

        /* The following is a degree-6 polynomial with even coefficients
           approximating cos2pi(x) for -2^-24 < x < 2^-11+2^-24
           with relative error 2^-75.188.0
           Generated with cos_fast.sollya. */
        static DoubleTable PCfast => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u5C00\u2301\uBB29\u45DE\uC9BE\uBD3C\uC033\uD892\u080A\u3C1F\u4050\u9E6A\u590F\u5A5C\uC055")); /* double PCfast[]: 5 values */

        /* The following is a degree-11 polynomial with odd coefficients
           approximating sin2pi(x) for 0 <= x < 2^-11 with relative error 2^-127.75.0
           Generated with sin_accurate.sollya. */
        static dint64_t_table PS => new dint64_t_table(Intrinsics.ConstantData("\u1CD1\u80DC\u628B\uC4C6\uC234\u2168\uDAA2\uC90F\u0003\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u7DB4\u2AA5\u2F71\u5DC7\u95F5\u2DF2\uE731\uA55D\u0006\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u54D2\u21AA\uBE00\u3F33\u0E92\uAD57\uE33B\uA335\u0007\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2025\u509A\u6AB8\uE59D\u2D9D\u15EC\u6673\u9969\u0007\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u74ED\uFA7D\u8F76\u7D5F\u6485\uBF1C\u1A43\uA83C\u0006\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB3C5\u13B8\u3391\uA7F0\u62F9\u8EAE\uB289\uF16A\u0004\u0000\u0000\u0000\u0001\u0000\u0000\u0000")); /* dint64_t PS[]: 6 entries */

        /* The following is a degree-10 polynomial with even coefficients
           approximating cos2pi(x) for 0 <= x < 2^-11 with relative error 2^-137.246.0
           Generated with cos_accurate.sollya. */
        static dint64_t_table PC => new dint64_t_table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8000\u0001\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1949\u808C\u6CD9\u56E2\uF2D2\uF22E\uE64D\u9DE9\u0005\u0000\u0000\u0000\u0001\u0000\u0000\u0000\u655E\u30CB\uF006\u9980\u1D9A\uDAD6\uF840\u81E0\u0007\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6249\u3400\u5095\uA508\uCFE2\uE5FF\uE3F1\uAAE9\u0007\u0000\u0000\u0000\u0001\u0000\u0000\u0000\uEEBA\u7044\u03CE\u0E06\uE094\u8DD1\u8344\uF0FA\u0006\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uBFFA\u807E\u3157\u0EC6\uFE49\u207C\uF6F4\uD368\u0005\u0000\u0000\u0000\u0001\u0000\u0000\u0000")); /* dint64_t PC[]: 6 entries */

        /* Table generated with ./buildSC 15 using accompanying buildSC.c.
           For each i, 0 <= i < 256, xi=i/2^11+SC[i][0], with
           SC[i][1] and SC[i][2] approximating sin2pi(xi) and cos2pi(xi)
           respectively, both with 53+15 bits of accuracy. */
        static DoubleRows SC => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u0000\u0000\u0F6C\uBDCC\u00FE\u92B9\u21F8\u3F69\u3FA0\u2162\uFFF6\u3FEF\u0000\u5E00\uC793\uBDC9\uCE01\uEA27\u21F0\u3F79\uCA2E\u858E\uFFD8\u3FEF\u0000\uAC00\u14D1\uBDDD\uB0BB\uF779\uD96A\u3F82\u6392\u2C98\uFFA7\u3FEF\u0000\u6A80\uBA8F\uBDED\u0A1C\uCE2D\u21D1\u3F89\uDDAA\u169D\uFF62\u3FEF\u0000\uDF00\u6B7C\u3DFA\u3770\uBDB7\u6A29\u3F8F\u2419\u43C0\uFF09\u3FEF\u0000\u8D00\u4961\u3DEB\u6F3D\uD150\uD936\u3F92\u29C0\uB448\uFE9C\u3FEF\u0000\uFC00\u98D6\uBDC3\uDE6D\u1E21\uFD4D\u3F95\u74B1\u6871\uFE1C\u3FEF\u0000\u8C80\u9E9A\uBE0E\u1E0A\u9779\u2155\u3F99\uAFCF\u6097\uFD88\u3FEF\u0000\u4C00\u4E84\uBDF3\u80C7\u2E94\u454F\u3F9C\u5933\u9CE9\uFCE0\u3FEF\u0000\uA400\u89A8\uBDF9\u4F92\u09B9\u6937\u3F9F\uAC0C\u1DFB\uFC25\u3FEF\u0000\u9900\u4A9B\u3E10\uA571\u0E69\u4686\u3FA1\u5C43\uE40A\uFB55\u3FEF\u0000\uC000\u6947\uBDB5\u74AD\u7487\uD865\u3FA2\u95D1\uEFFF\uFA72\u3FEF\u0000\u6800\u3487\uBDCC\u121A\u6D34\u6A39\u3FA4\u8451\u420A\uF97C\u3FEF\u0000\u5200\uE805\u3DF9\uC65C\uE6E4\uFC00\u3FA5\u8761\uDACD\uF871\u3FEF\u0000\u7400\uF11D\u3DD3\u99EB\uA970\u8DBA\u3FA7\uAF95\uBB18\uF753\u3FEF\u0000\uF400\u039A\u3DEC\uBC0A\uFC0A\u1F65\u3FA9\uCA7A\uE370\uF621\u3FEF\u0000\u8000\u3E1F\u3DC5\uAC2E\uBF74\uB101\u3FAA\u0181\u54B0\uF4DC\u3FEF\u0000\u4900\u14A6\u3E21\u20E9\u7DE9\u428D\u3FAC\u9043\u0F2E\uF383\u3FEF\u0000\uF400\uDF0E\u3E0A\uCDFB\u23A3\uD407\u3FAD\uD9AD\u14B9\uF216\u3FEF\u0000\u9180\u21F5\uBE1D\u59CD\u1E9E\u656E\u3FAF\u3D77\u65E8\uF095\u3FEF\u0000\u7080\uF54D\uBE14\uE078\u2D6B\u7B61\u3FB0\u34E3\u02C6\uEF01\u3FEF\u0000\u9A00\uEFEC\uBE11\u7BD0\u18BA\u4401\u3FB1\u42DA\uECF3\uED58\u3FEF\u0000\uA880\uC17B\u3E2C\u7EED\uCF0A\u0C96\u3FB2\u6FA6\u2464\uEB9D\u3FEF\u0000\uE400\u21DB\u3DE1\uEDF0\u9628\uD520\u3FB2\u9CFF\uACF9\uE9CD\u3FEF\u0000\u1000\uECF6\uBDD9\uF7F7\u103B\u9D9F\u3FB3\u6B08\u854E\uE7EA\u3FEF\u0000\u8E00\u4EDE\uBE00\u9E5C\u6C62\u6611\u3FB4\uE201\uAF4E\uE5F3\u3FEF\u0000\uEC00\u821C\uBE01\u20C7\u3C99\u2E77\u3FB5\u4108\u2C0E\uE3E9\u3FEF\u0000\u2600\uDEC7\u3E0C\uF0B2\u2131\uF6D0\u3FB5\u1A24\uFC7F\uE1CA\u3FEF\u0000\u4D00\uDECE\uBE0E\u648C\u2653\uBF1B\u3FB6\u230C\u233C\uDF99\u3FEF\u0000\u1C00\uAA4D\uBE02\u5F0F\u5BC4\u8758\u3FB7\u11D9\uA01D\uDD53\u3FEF\u0000\u9200\u4615\u3DFD\uCF68\u1E32\u4F87\u3FB8\u6482\u74F1\uDAFA\u3FEF\u0000\u7280\u0CBD\u3E2F\u2956\u1D3D\u17A7\u3FB9\u302E\uA29F\uD88D\u3FEF\u0000\u7000\u8324\uBE15\u5B06\uC986\uDFB6\u3FB9\uA6B1\u2E14\uD60D\u3FEF\u0000\uF400\uE81B\uBE12\uDBBA\u06BF\uA7B7\u3FBA\uFF50\u1484\uD379\u3FEF\u0000\u4180\u3941\uBE31\u5C27\u80A0\u6FA6\u3FBB\u8471\u5A4B\uD0D1\u3FEF\u0000\uFF00\u1098\u3E17\u2B42\uEBA1\u3785\u3FBC\uDCCF\uFCED\uCE15\u3FEF\u0000\uE800\u3519\uBDFC\u0590\u302F\uFF53\u3FBC\u69E1\u03B9\uCB47\u3FEF\u0000\uA500\uF522\u3E42\uF16E\uB84A\uC70F\u3FBD\uFC1D\u6987\uC864\u3FEF\u0000\uD800\uE9BE\uBDEA\u89E2\uF8A5\u8EB7\u3FBE\uCA3A\u3B91\uC56E\u3FEF\u0000\uB200\u8868\u3E1F\u330F\u87D2\u564E\u3FBF\u9A09\u701F\uC264\u3FEF\u0000\u5F80\u0798\uBE2B\u51F4\u8350\u0EE8\u3FC0\u7439\u105F\uBF47\u3FEF\u0000\u9400\uBDAA\u3E1C\u4D8E\u5E1D\u72A0\u3FC0\u9E36\u172A\uBC16\u3FEF\u0000\u9080\u7C5B\u3E33\u9F0D\uF961\uD64D\u3FC0\u5327\u8B63\uB8D1\u3FEF\u0000\uFC80\u68B5\uBE30\u17F5\u9BC6\u39F0\u3FC1\uDA85\u7351\uB579\u3FEF\u0000\u8180\uEA66\uBE28\u4EC8\u19FA\u9D89\u3FC1\u8AFF\uC7DA\uB20D\u3FEF\u0000\uEB80\u278C\u3E36\u0B87\u19D5\u0117\u3FC2\u427F\u8BD4\uAE8E\u3FEF\u0000\u8400\u96DF\uBE20\u763A\u3433\u6499\u3FC2\uA356\uCBFC\uAAFB\u3FEF\u0000\u4F00\uB253\u3E29\uBF70\u967B\uC810\u3FC2\u987E\u7D8D\uA755\u3FEF\u0000\uE000\u15B4\u3DD2\uC91B\uFA25\u2B7B\u3FC3\u954B\uAC71\uA39B\u3FEF\u0000\u9100\u4DB8\uBE19\uB39D\u9D29\u8EDB\u3FC3\u0A6D\u5670\u9FCE\u3FEF\u0000\u7B80\u727F\u3E27\uCE3A\u7C3C\uF22F\u3FC3\u8D8C\u7B8C\u9BED\u3FEF\u0000\u0380\uCB33\uBE20\uD530\u971D\u5576\u3FC4\u3C83\u25D5\u97F9\u3FEF\u0000\u0600\u0711\uBE09\u1E22\u75C7\uB8B1\u3FC4\u8022\u4FEB\u93F1\u3FEF\u0000\uE780\u2741\u3E26\u30D5\uA7EA\u1BDF\u3FC5\uFAC8\uFE3E\u8FD5\u3FEF\u0000\uD0C0\u8E16\u3E3F\u6E12\uE80E\u7F00\u3FC5\uCEB1\u33A1\u8BA7\u3FEF\u0000\uCA00\u6ACB\uBE07\uC1C2\u3B7B\uE214\u3FC5\uE9BF\uFAD5\u8764\u3FEF\u0000\u3A00\uA0F7\uBE10\u1746\u7641\u451A\u3FC6\u32D8\u4AD2\u830F\u3FEF\u0000\u1BC0\uA11D\u3E3C\uD143\u5D7B\uA813\u3FC6\u5AF7\u25EB\u7EA6\u3FEF\u0000\u6280\u2F23\uBE20\u1191\u7407\u0AFD\u3FC7\u182A\u9D3F\u7A29\u3FEF\u0000\uB800\u34DC\u3E2B\u4B5C\u0854\u6DDA\u3FC7\u7ECD\uA1AC\u7599\u3FEF\u0000\u4000\u61FF\u3DF1\u4ABA\uBF2D\uD0A7\u3FC7\uDA74\u4322\u70F6\u3FEF\u0000\uB400\u49B8\uBE0C\uDE23\uDDB3\u3366\u3FC8\u2707\u7E7C\u6C3F\u3FEF\u0000\u5100\u1DA8\u3E22\u4290\u43B1\u9617\u3FC8\u6BA2\u552A\u6775\u3FEF\u0000\uDA00\uC63E\u3E1A\u8588\u5109\uF8B8\u3FC8\uCDD6\uCEF0\u6297\u3FEF\u0000\u89C0\u7EF4\u3E42\u2CEB\u5B9F\u5B4A\u3FC9\u0551\uE782\u5DA6\u3FEF\u0000\u7000\uE893\u3E1A\u0146\u0790\uBDCC\u3FC9\u9C82\uB068\u58A2\u3FEF\u0000\u7E00\uB48C\u3E2E\u950E\u4A4F\u203E\u3FCA\u2049\u1D39\u538B\u3FEF\u0000\u2F00\uFD28\uBE2B\u0D79\uFAAD\u829F\u3FCA\uF1AA\u3D51\u4E60\u3FEF\u0000\u3800\uCCF6\u3E27\uE1B5\uFA80\uE4F1\u3FCA\uEF9E\u04C5\u4922\u3FEF\u0000\u5780\u435C\uBE32\uBC86\uB72E\u4732\u3FCB\u1E72\u890E\u43D0\u3FEF\u0000\uEC00\u293F\u3E10\uF866\u4155\uA963\u3FCB\u2EA4\uBB6C\u3E6B\u3FEF\u0000\u9200\uBB1F\uBE27\u65E0\u461F\u0B82\u3FCC\u9AFC\uAE6F\u38F3\u3FEF\u0000\uBC00\u7AAE\u3E22\uCF65\u6FAA\u6D90\u3FCC\u17A2\u589E\u3368\u3FEF\u0000\uD500\uE2BC\uBE42\uA6C9\u3F74\uCF8C\u3FCC\uFA74\uCFB5\u2DC9\u3FEF\u0000\uAC00\uF070\uBE16\u18A8\u3BA2\u3177\u3FCD\u045B\uFD4D\u2817\u3FEF\u0000\uFC00\u69AD\u3E24\u9E57\u0477\u9350\u3FCD\u122D\uF59C\u2252\u3FEF\u0000\u1800\uF51C\u3DF4\u377A\u4301\uF516\u3FCD\uA3EF\uBDEA\u1C7A\u3FEF\u0000\uDA00\u8E44\u3E27\u807C\u4202\u56CA\u3FCE\uD5D5\u51C5\u168F\u3FEF\u0000\uF800\u9BB5\u3DF4\u7E9B\u4A1B\uB86B\u3FCE\u6800\uBC4B\u1090\u3FEF\u0000\u4100\u7BA5\uBE36\u5E93\u369D\u19F9\u3FCF\u937F\uFFDC\u0A7E\u3FEF\u0000\u9500\u0CAB\u3E2C\u19D2\uAB72\u7B74\u3FCF\uE594\u1219\u045A\u3FEF\u0000\u3200\uB77E\uBE12\u288D\u0CA3\uDCDC\u3FCF\uC751\u0CF5\uFE22\u3FEE\u0000\uB000\u0D8C\uBDEE\u8362\u054C\u1F18\u3FD0\u347D\uE54C\uF7D6\u3FEE\u0000\u9C00\uCD5B\uBE2E\u5D68\uF6D3\u4FB7\u3FD0\uA987\uA6F9\uF178\u3FEE\u0000\uE500\uB24D\u3E2E\u9FF2\u1D36\u804E\u3FD0\uFDF0\u4934\uEB07\u3FEE\u0000\uC400\uA897\u3E14\uD042\uD7B0\uB0D9\u3FD0\uCDE0\uE14B\uE482\u3FEE\u0000\u7600\u36C3\u3E13\u7BEC\u555E\uE15B\u3FD0\uCA8C\u6908\uDDEB\u3FEE\u0000\u9000\u952D\uBE03\u48B8\u5EFD\u11D2\u3FD1\u8DD6\uE7EB\uD740\u3FEE\u0000\uD400\uC2A5\u3E0F\uE1BD\uF5C7\u423E\u3FD1\u4E89\u5DC2\uD083\u3FEE\u0000\u3700\u88ED\u3E2A\u61DA\uEB83\u72A0\u3FD1\u8288\uD0EC\uC9B2\u3FEE\u0000\uB940\uCA4C\uBE48\u6D70\uB10B\uA2F7\u3FD1\u117C\u55D6\uC2CF\u3FEE\u0000\u2400\u1445\u3E40\uCD3F\u6FD0\uD344\u3FD1\u2F96\uC1D6\uBBD8\u3FEE\u0000\u0C00\uBF81\uBE3A\uF89A\u5B85\u0385\u3FD2\u4132\u5745\uB4CF\u3FEE\u0000\uD580\uD4C5\u3E35\u0561\uCCA4\u33BB\u3FD2\u46CA\uE407\uADB2\u3FEE\u0000\u5800\u1B0C\uBE2A\uD714\u85B1\u63E6\u3FD2\u7754\u96D8\uA683\u3FEE\u0000\uAC00\u7C8D\uBE27\uB611\u1D2E\u9406\u3FD2\u93C8\u5973\u9F41\u3FEE\u0000\u0E00\u1554\u3E19\u14CF\u5800\uC41A\u3FD2\uB87F\u348F\u97EC\u3FEE\u0000\u9B00\uBB6D\uBE3A\u990C\uB2D0\uF422\u3FD2\uB996\u3C55\u9084\u3FEE\u0000\uD580\u8EE5\uBE3B\u2836\u8CEA\u241F\u3FD3\u8C49\u6226\u8909\u3FEE\u0000\u8280\uCD29\uBE31\u6266\uA839\u5410\u3FD3\uC094\uAF85\u817B\u3FEE\u0000\uF000\u216A\uBDFE\u83E2\uE082\u83F5\u3FD3\u8B0A\u2A18\u79DB\u3FEE\u0000\u3000\u4AFC\uBE02\u3C0B\uF699\uB3CE\u3FD3\u2004\uDBF8\u7227\u3FEE\u0000\u7C00\uA165\uBE0A\u7224\uE476\uE39B\u3FD3\u5274\uC62D\u6A61\u3FEE\u0000\uFA00\u5B65\uBE1C\u85BB\u8984\u135C\u3FD4\uFEA5\uEE07\u6288\u3FEE\u0000\u7800\u3E89\u3DF2\u284B\uDE3C\u4310\u3FD4\uD26C\u54BB\u5A9D\u3FEE\u0000\u7A00\uB1D7\uBE22\u498D\u976D\u72B8\u3FD4\u187D\u06CB\u529F\u3FEE\u0000\u4800\uAAA3\uBE0D\uEFD1\uCB97\uA253\u3FD4\u31A2\u0072\u4A8E\u3FEE\u0000\u7080\u22F5\uBE33\u3422\u260C\uD1E2\u3FD4\u6E33\u500F\u426A\u3FEE\u0000\uE800\u4758\u3E26\uB337\uECA0\u0163\u3FD5\uB722\uE996\u3A33\u3FEE\u0000\u2780\u2486\u3E31\uE007\u9A17\u30D8\u3FD5\u917B\uE3FB\u31EA\u3FEE\u0000\u6CC0\uC341\uBE46\uD8A3\uCF8C\u603F\u3FD5\u579B\u502A\u298F\u3FEE\u0000\uFF00\uB481\u3E2A\uA209\u896A\u8F9A\u3FD5\u14FC\u016E\u2121\u3FEE\u0000\u8B00\uEB83\uBE26\u890B\u7AAF\uBEE7\u3FD5\u4DF5\u32EB\u18A0\u3FEE\u0000\u8000\u159B\uBDFD\uEEF5\u34EF\uEE27\u3FD5\uBD78\uCAA6\u100C\u3FEE\u0000\uA000\u42E4\uBDDA\uEABC\u5BED\u1D59\u3FD6\u915E\uD944\u0766\u3FEE\u0000\uC000\u3D0D\uBE14\u0CD1\uD5CC\u4C7D\u3FD6\u3034\u6390\uFEAE\u3FED\u0000\uB700\uC7BD\uBE48\u2122\u53CA\u7B94\u3FD6\u2EAE\u7848\uF5E3\u3FED\u0000\uD600\uC0EA\u3E11\u980A\u844C\uAA9D\u3FD6\u3A52\uF6A2\uED05\u3FED\u0000\u0000\uD526\u3E07\u0D92\u67E9\uD998\u3FD6\uB2E2\u0E97\uE416\u3FED\u0000\u3680\u24E0\u3E39\uC816\u55D3\u0885\u3FD7\u4E37\uAFB1\uDB13\u3FED\u0000\u3E00\u4B7C\uBE17\uBA09\uC09F\u3763\u3FD7\u5416\uF533\uD1FE\u3FED\u0000\uD000\u943A\uBE17\uC982\u0685\u6634\u3FD7\u567A\uCCF2\uC8D7\u3FED\u0000\u1400\u9DD6\u3E27\u2B88\uF752\u94F5\u3FD7\uA5C3\u402A\uBF9E\u3FED\u0000\u3200\uB64F\u3E17\u2D81\u39C3\uC3A9\u3FD7\u0DB1\u607E\uB652\u3FED\u0000\uCE80\uBEA5\uBE32\u141C\uB825\uF24D\u3FD7\uB5B0\u3268\uACF4\u3FED\u0000\u2400\u33C0\u3E17\u15A0\uB8BF\u20E3\u3FD8\uD887\uA7AE\uA383\u3FED\u0000\uC940\uAC0F\uBE4E\u77B3\u51D0\u4F6A\u3FD8\u4537\uEFD8\u9A00\u3FED\u0000\u3380\uCA37\u3E4A\u4F98\uF470\u7DE2\u3FD8\uF4DA\uBF17\u906B\u3FED\u0000\uF000\u10C4\uBE19\uD986\u7DC0\uAC4B\u3FD8\u5D6E\u862B\u86C4\u3FED\u0000\u6000\u3BB8\uBE03\uC041\u2B4D\uDAA5\u3FD8\uA559\u0374\u7D0B\u3FED\u0000\u0700\u9E15\uBE46\uD220\u408A\u08EF\u3FD9\uC3BC\u5E71\u733F\u3FED\u0000\uF080\uFFAC\u3E4C\u4D36\uB778\u372A\u3FD9\u86C9\u61D7\u6961\u3FED\u0000\u9F00\u629D\uBE58\u49AB\u2B08\u6555\u3FD9\uAE23\u90EE\u5F71\u3FED\u0000\u0000\u1500\u3E14\u64F3\u687C\u9371\u3FD9\uD9DD\u5155\u556F\u3FED\u0000\uAD80\uD37A\uBE4B\u15CB\uF407\uC17C\u3FD9\u8386\u2CAF\u4B5B\u3FED\u0000\uE700\u02CD\u3E5D\u995D\uEA4D\uEF79\u3FD9\uB246\uAC5E\u4134\u3FED\u0000\uAC00\u0547\uBE11\uDF5E\u3D9A\u1D65\u3FDA\u1602\u7D29\u36FC\u3FED\u0000\u2280\u1A1A\uBE40\u120B\uF9C0\u4B40\u3FDA\u236B\u2B45\u2CB2\u3FED\u0000\uAC00\uCE2B\u3E23\u6B9A\uE205\u790C\u3FDA\u11A5\uC3AE\u2255\u3FED\u0000\u6000\uCB4A\uBDFC\u4EA8\u28DB\uA6C8\u3FDA\uE3E2\u74D4\u17E7\u3FED\u0000\u0000\uDB4B\u3E25\u9847\u21F2\uD473\u3FDA\uB122\u2BC0\u0D67\u3FED\u0000\u6E00\u2F6A\u3E23\u5E23\u7A28\u020D\u3FDB\uD334\uFB84\u02D4\u3FED\u0000\u9BC0\uF8E3\u3E5C\u7494\uC27F\u2F97\u3FDB\u8C5E\uC224\uF830\u3FEC\u0000\uB000\u927B\u3E18\u750A\u129A\u5D10\u3FDB\uB105\uF22C\uED7A\u3FEC\u0000\uC100\uDEC3\uBE33\uBBC5\uF8D0\u8A77\u3FDB\uD6CD\u2E50\uE2B3\u3FEC\u0000\u3600\u6BA5\uBE32\u290D\u08F0\uB7CF\u3FDB\u3B1E\u8FCF\uD7D9\u3FEC\u0000\u8E00\u3C56\u3E22\uAA53\u24E3\uE515\u3FDB\uD56E\u1DA3\uCCEE\u3FEC\u0000\uF000\u3B3A\uBE2F\uF2F6\uC1F5\u1249\u3FDC\u1E24\uF95E\uC1F0\u3FEC\u0000\u4700\u286A\uBE31\u054B\u2EF7\u3F6D\u3FDC\u7E81\u0FF3\uB6E2\u3FEC\u0000\u4E00\u4121\u3E26\u03D9\u5940\u6C7F\u3FDC\u1B60\u65BF\uABC1\u3FEC\u0000\uC900\uCDA7\u3E40\uFCCB\uF2BF\u997F\u3FDC\u434C\u0DEE\uA08F\u3FEC\u0000\uC900\u557A\uBE35\uE8F1\u7B42\uC66E\u3FDC\uA62E\u28BC\u954B\u3FEC\u0000\u6200\u55EB\u3E35\u67A1\uCCC5\uF34B\u3FDC\u20F3\u7F6E\u89F5\u3FEC\u0000\u6100\uE0E3\uBE34\uE39A\uCBB5\u2016\u3FDD\u9E1F\u5999\u7E8E\u3FEC\u0000\u1E00\u46DA\u3E24\uED05\u39D0\u4CD0\u3FDD\u70EB\u85F9\u7315\u3FEC\u0000\u2800\u03D3\u3E21\u8DEC\u6763\u7977\u3FDD\uAFE1\u3174\u678B\u3FEC\u0000\u6000\u814D\u3E35\uDC22\u7AE9\uA60C\u3FDD\uE6FB\u522B\u5BEF\u3FEC\u0000\u1E00\uE232\uBE25\uBB3F\u054C\uD28F\u3FDD\u8C42\u052C\u5042\u3FEC\u0000\uFE00\u259F\uBE2A\u4631\u5485\uFEFF\u3FDD\uBC7D\u3611\u4483\u3FEC\u0000\u8000\uF28D\uBE04\u5B35\u3466\u2B5D\u3FDE\uEA7E\uF278\u38B2\u3FEC\u0000\u0000\uE571\uBDBD\u7F20\u6D13\u57A8\u3FDE\u05C2\u493D\u2CD1\u3FEC\u0000\u1400\u0D8D\u3E2E\uBFB4\uFFB7\u83E0\u3FDE\uEA07\u3A08\u20DE\u3FEC\u0000\u8E00\u2A85\uBE31\uBAF4\u7E48\uB006\u3FDE\u511E\uE2BD\u14D9\u3FEC\u0000\u0300\uA174\u3E49\u4431\u997A\uDC19\u3FDE\u9B2E\u1308\u08C4\u3FEC\u0000\u3600\u8C86\u3E26\u1BC0\u163D\u0819\u3FDF\u8F32\u2156\uFC9D\u3FEB\u0000\uB800\uCC5E\u3E24\uE11D\uA482\u3405\u3FDF\u0FC9\uDD58\uF064\u3FEB\u0000\uD800\uCE7C\uBE4F\u11D4\u8F3F\u5FDE\u3FDF\u6B97\u798F\uE41B\u3FEB\u0000\u9000\uF816\uBE2A\u9816\uC98A\u8BA4\u3FDF\uF14B\uB1A7\uD7C0\u3FEB\u0000\u2000\uE39E\u3DE6\uA750\u5D1E\uB757\u3FDF\uDDE5\uCAC5\uCB54\u3FEB\u0000\u5600\u0F92\u3E33\uD168\u65DC\uE2F6\u3FDF\u17B0\uBD1E\uBED7\u3FEB\u0000\u2000\u26DE\u3E06\u5FBB\uCA0D\u0740\u3FE0\uE7A3\u9F9F\uB249\u3FEB\u0000\u3000\uCC70\u3E15\uEA0E\u8AFE\u1CFC\u3FE0\uD495\u650D\uA5AA\u3FEB\u0000\u6000\u191E\uBDF6\u4057\u54FE\u32AE\u3FE0\uA5E6\u2065\u98FA\u3FEB\u0000\u5000\uB148\uBE06\u28C8\u24C3\u4856\u3FE0\u37BC\uD397\u8C38\u3FEB\u0000\u3A00\u1FBC\uBE21\u716D\uE66A\u5DF3\u3FE0\u0FD0\u8A58\u7F66\u3FEB\u0000\uF000\uECA7\uBE40\u89EC\u8255\u7387\u3FE0\u4517\u52C4\u7283\u3FEB\u0000\uC9E0\u073B\uBE68\u284D\u9EF1\u8910\u3FE0\u12ED\u6301\u658F\u3FEB\u0000\uAD00\uDCF0\uBE49\u3E29\u5160\u9E90\u3FE0\u750F\u13AB\u588A\u3FEB\u0000\uF000\u6EA9\uBE20\u78E7\u820E\uB405\u3FE0\uC07B\u0D3C\u4B74\u3FEB\u0000\u0C00\u6A8D\uBE13\uA4E5\u4A1E\uC970\u3FE0\u524D\u40F5\u3E4D\u3FEB\u0000\u3000\u3D1F\u3E16\uA533\uBC01\uDED0\u3FE0\u28AF\uA3A6\u3115\u3FEB\u0000\uF140\u3181\u3E5F\u87BF\u0E47\uF427\u3FE0\uC779\u1314\u23CD\u3FEB\u0000\u7800\u269B\uBE2F\uC5CF\u3E75\u0972\u3FE1\uEBDB\u30CF\u1674\u3FEB\u0000\uC080\uD84D\u3E41\uDB52\u6BC9\u1EB3\u3FE1\uEE88\u4915\u090A\u3FEB\u0000\u0680\u8E60\uBE40\u61D8\uBA00\u33E9\u3FE1\u6527\uE69A\uFB8F\u3FEA\u0000\uAB00\uDA72\u3E4C\uA7C9\uD557\u4915\u3FE1\uAEE0\u9BC0\uEE04\u3FEA\u0000\u5000\u32F9\uBE1F\uBB55\uDFB6\u5E36\u3FE1\u1699\uF699\uE068\u3FEA\u0000\u2D00\u3809\u3E31\uD7F0\u6F34\u734D\u3FE1\uE1F5\u96C1\uD2BC\u3FEA\u0000\uDD40\uB382\u3E56\u76A5\u5AE3\u8859\u3FE1\uDB6D\u962B\uC4FF\u3FEA\u0000\uFA00\u12FA\uBE3F\uA587\uF592\u9D59\u3FE1\uEB57\u6685\uB732\u3FEA\u0000\u5A00\u909E\uBE32\u7AC6\u0AED\uB250\u3FE1\uF815\u823C\uA954\u3FEA\u0000\u9780\u66A8\uBE6D\u0CF9\uA015\uC73A\u3FE1\u503F\u8FB0\u9B66\u3FEA\u0000\u8600\u11EA\u3E43\u4DB1\u7DB7\uDC1B\u3FE1\u6CC8\u5D9C\u8D67\u3FEA\u0000\uB800\u1C02\uBE04\u06A4\u8A1A\uF0F0\u3FE1\u4309\u53BB\u7F58\u3FEA\u0000\uED00\uA1F4\uBE5C\u1271\u5721\u05BA\u3FE2\u958F\u1146\u7139\u3FEA\u0000\u7700\u10CE\uBE39\u326B\u88F8\u1A79\u3FE2\u202F\u2626\u6309\u3FEA\u0000\uBEE0\uBFAD\u3E62\uFAB6\uC71A\u2F2D\u3FE2\uD0D9\uCD9F\u54C8\u3FEA\u0000\u2A80\uF1C0\uBE45\uFB93\uDF4A\u43D5\u3FE2\u5E73\uDBBE\u4678\u3FEA\u0000\u9000\uB12B\uBE1D\u93A4\u47F4\u5873\u3FE2\uDF23\u4DB0\u3818\u3FEA\u0000\u0000\uB29E\uBE17\u2F61\u490F\u6D05\u3FE2\u0B49\uA2F4\u29A7\u3FEA\u0000\uA400\u3DDC\uBE2B\u0629\uE693\u818B\u3FE2\u70D7\uD8F0\u1B26\u3FEA\u0000\u4400\u1127\u3E2E\u2BCD\u30FF\u9607\u3FE2\u5E0E\uE3DF\u0C95\u3FEA\u0000\u6600\u2697\uBE35\uBBF4\uDAFC\uAA76\u3FE2\uDF6F\uFAE1\uFDF4\u3FE9\u0000\uE100\u9777\uBE30\u4E15\u1B6B\uBEDB\u3FE2\uE162\uF6CB\uEF43\u3FE9\u0000\u1F00\uE205\u3E3A\u7F25\uE461\uD333\u3FE2\u680E\uE148\uE082\u3FE9\u0000\uED80\u6F6C\uBE43\u180E\uCB47\uE780\u3FE2\u83C3\u07F3\uD1B2\u3FE9\u0000\u6B00\u3FDC\uBE32\u2F44\u3FBA\uFBC2\u3FE2\u30A7\u1971\uC2D1\u3FE9\u0000\uE000\uC540\u3DEB\u967D\uFD6D\u0FF7\u3FE3\u961B\u478B\uB3E0\u3FE9\u0000\uD700\uFB4E\uBE3C\uF0E9\uDA0B\u2421\u3FE3\u9326\uB1C8\uA4DF\u3FE9\u0000\uAEC0\u5802\u3E55\u2B1D\u42A9\u3840\u3FE3\u0D11\u0692\u95CF\u3FE9\u0000\uE400\u0719\u3E36\u3A92\u608E\u4C52\u3FE3\u837E\uE6D6\u86AE\u3FE9\u0000\u4800\uBF2E\uBE1C\u63B6\uAC88\u6058\u3FE3\uC986\uF832\u777E\u3FE9\u0000\u3200\u061C\u3E49\u07D0\u3AB7\u7453\u3FE3\uE2EC\u2AD7\u683F\u3FE9\u0000\uFE00\uA84D\uBE4D\u488F\u60F9\u8841\u3FE3\uD50A\u00FD\u58F0\u3FE9\u0000\u7400\u2E8A\u3E29\uB22A\uEBA6\u9C23\u3FE3\uEE51\uDD9C\u4990\u3FE9\u0000\u9A00\uFF5D\uBE2B\u6BDD\u2075\uAFFA\u3FE3\u084A\u5056\u3A22\u3FE9\u0000\u0000\uC462\u3DB4\u98EB\u498E\uC3C4\u3FE3\u951C\u1FBB\u2AA4\u3FE9\u0000\uE900\u4613\uBE3E\uFF62\u261D\uD782\u3FE3\uD706\u7E92\u1B16\u3FE9\u0000\u6400\uEB29\u3E10\u9BBE\uED57\uEB33\u3FE3\u043C\u4146\u0B79\u3FE9\u0000\uC200\u0ABE\uBE26\u4D8A\u4C83\uFED9\u3FE3\u3479\uA958\uFBCC\u3FE8\u0000\u7700\u9549\u3E46\uAC03\u81DD\u1272\u3FE4\u3553\u8508\uEC10\u3FE8\u0000\uC200\u16FE\u3E2A\u1235\u1F84\u25FF\u3FE4\u28D3\u2CA3\uDC45\u3FE8\u0000\uD300\u7BCD\uBE42\u44F2\u44AA\u397F\u3FE4\uE165\u8771\uCC6A\u3FE8\u0000\uD400\u0DDE\uBE36\u63DB\u17A5\u4CF3\u3FE4\u2736\u7612\uBC80\u3FE8\u0000\u05C0\uA8F4\uBE59\uD705\u2B02\u605A\u3FE4\uF3EF\u5232\uAC87\u3FE8\u0000\uDC00\u2777\u3E43\u5A67\u32BC\u73B5\u3FE4\u120C\u8713\u9C7E\u3FE8\u0000\u7B00\u418A\uBE51\u20E2\u06CA\u8703\u3FE4\uA774\u0A0E\u8C67\u3FE8\u0000\u2E00\uED18\uBE3F\u5340\u886B\u9A44\u3FE4\u05E5\u1FDF\u7C40\u3FE8\u0000\uD800\u6144\u3E48\u410C\u6EA1\uAD79\u3FE4\uACC5\u04DB\u6C0A\u3FE8\u0000\u6000\uBC2E\u3DE1\uD2AF\u4640\uC0A1\u3FE4\u14C2\u1AA1\u5BC5\u3FE8\u0000\uFE00\u53D2\uBE3F\u8CD5\u5AAA\uD3BC\u3FE4\u0A13\u21B3\u4B71\u3FE8\u0000\uA000\uE100\uBE12\u56BE\uB915\uE6CA\u3FE4\u6CCC\u0E6B\u3B0E\u3FE8\u0000\u6200\uA58C\uBE2F\uFDDE\u1C69\uF9CC\u3FE4\uB463\u1C1A\u2A9C\u3FE8\u0000\uE000\uB491\u3DEB\uBD92\u9FDC\u0CC0\u3FE5\uF858\u3342\u1A1B\u3FE8\u0000\u1000\u1154\u3E3A\uA029\u2C3A\u1FA8\u3FE5\u8509\u67EA\u098B\u3FE8\u0000\uD300\uB0A5\u3E4A\u96B6\uB20B\u3282\u3FE5\u9530\uC791\uF8EC\u3FE7\u0000\u3800\uBA04\uBE3C\u7D7C\uE43A\u454F\u3FE5\u78A0\u96AF\uE83F\u3FE7\u0000\uA400\uDD83\uBE20\u1573\u33A8\u5810\u3FE5\u20EC\u712E\uD783\u3FE7\u0000\u9900\u9A82\uBE3E\u8253\u3FBB\u6AC3\u3FE5\u0FA6\uACF9\uC6B8\u3FE7\u0000\uAA00\u25C4\u3E22\uB513\u39D4\u7D69\u3FE5\u8065\u1DA1\uB5DF\u3FE7\u0000\uE000\u2E66\uBE48\u4D79\uB9E6\u9001\u3FE5\uCFDF\u2157\uA4F7\u3FE7\u0000\u3540\u1A6A\u3E55\uD597\u5B36\uA28D\u3FE5\u9023\u2A7C\u9400\u3FE7\u0000\uF400\u3917\u3E51\uBEC1\u4E10\uB50B\u3FE5\u7BA2\uF6DC\u82FA\u3FE7\u0000\uCC00\u9310\u3E14\uB4EF\uC15A\uC77B\u3FE5\u942E\u5C43\u71E7\u3FE7\u0000\u3C00\u4D49\u3E12\u49DB\uE9DE\uD9DE\u3FE5\u17B0\u29BC\u60C5\u3FE7\u0000\uF700\u4638\uBE50\uE0F4\u7044\uEC34\u3FE5\u9720\uB0AF\u4F94\u3FE7\u0000\u2800\uF41B\uBE23\u600C\uB834\uFE7C\u3FE5\u5160\u936A\u3E55\u3FE7\u0000\u5C00\u5F6F\uBE1A\u1562\u515D\u10B7\u3FE6\u14EB\u3B82\u2D08\u3FE7\u0000\uE000\u9FB2\u3E31\uFBC1\u59EA\u22E4\u3FE6\u0592\u8C7B\u1BAC\u3FE7\u0000\u2B00\u6D2C\uBE35\u4E62\u96FE\u3503\u3FE6\u1665\uBEC5\u0A42\u3FE7\u0000\uC200\uC156\uBE33\uED93\u385B\u4715\u3FE6\u9708\uA496\uF8CA\u3FE6\u0000\u7600\u23E5\uBE2F\uD57F\u1D2F\u5919\u3FE6\uF711\u5D74\uE744\u3FE6\u0000\u3800\uE4BE\u3E11\u84C4\u41D4\u6B0F\u3FE6\u938D\uECD4\uD5AF\u3FE6\u0000\u8D80\u97CC\uBE43\u73DF\u6EAC\u7CF7\u3FE6\u5F63\u8962\uC40D\u3FE6\u0000\u8600\u02F6\uBE32\u0551\uE099\u8ED1\u3FE6\uC350\uF728\uB25C\u3FE6"), 3); /* double SC[256][3]: 768 values */

        // Multiply exactly a and b, such that *hi + lo = a * b. 
        static void a_mul(out double hi, out double lo, double a, double b) {
          hi = a * b;
          lo = __builtin_fma (a, b, -hi);
        }

        /* Multiply a double with a double double : a * (bh + bl)
           with error bounded by ulp(lo) */
        static void s_mul (out double hi, out double lo, double a, double bh, double bl) {
          a_mul (out hi, out lo, a, bh); /* exact */
          lo = __builtin_fma (a, bl, lo);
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

        static void
        fast_two_sum(out double hi, out double lo, double a, double b)
        {
          double e;

          hi = a + b;
          e = hi - a; /* exact */
          lo = b - e; /* exact */
        }

        /* Put in h+l an approximation of sin2pi(xh+xl),
           for -2^-24 <= xh+xl < 2^-11 + 2^-24,
           and |xl| < 2^-52*|xh|, with relative error < 2^-71.61
           (see evalPSfast_all(K=8) in tan.sage).
           Assume uh + ul approximates (xh+xl)^2.0 */
        static void
        evalPSfast (out double h, out double l, double xh, double xl, double uh, double ul)
        {
          double t;
          h = PSfast[4]; // degree 7
          h = __builtin_fma (h, uh, PSfast[3]); // degree 5
          h = __builtin_fma (h, uh, PSfast[2]); // degree 3
          s_mul (out h, out l, h, uh, ul);
          fast_two_sum (out h, out t, PSfast[0], h);
          l += PSfast[1] + t;
          // multiply by xh+xl
          d_mul (out h, out l, h, l, xh, xl);
        }

        /* Put in h+l an approximation of cos2pi(xh+xl),
           for -2^-24 <= xh+xl < 2^-11 + 2^-24,
           and |xl| < 2^-52.36, with relative error < 2^-69.96
           (see evalPCfast(rel=true) in tan.sage).
           Assume uh + ul approximates (xh+xl)^2.0 */
        static void
        evalPCfast (out double h, out double l, double uh, double ul)
        {
          double t;
          h = PCfast[4]; // degree 6
          h = __builtin_fma (h, uh, PCfast[3]); // degree 4
          h = __builtin_fma (h, uh, PCfast[2]); // degree 2
          s_mul (out h, out l, h, uh, ul);
          fast_two_sum (out h, out t, PCfast[0], h);
          l += PCfast[1] + t;
        }

        /* Put in Y an approximation of sin2pi(X), for 0 <= X < 2^-11,
           where X2 approximates X^2.0
           Absolute error bounded by 2^-132.999 with 0 <= Y < 0.003068
           (see evalPS() in sin.sage), and relative error bounded by
           2^-124.648 (see evalPSrel(K=8) in sin.sage). */
        static void
        evalPS (ref dint64_t Y, ref dint64_t X, ref dint64_t X2)
        {
          mul_dint_21 (ref Y, X2, PS[5]); // degree 11
          add_dint (ref Y, Y, PS[4]);     // degree 9
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PS[3]);     // degree 7
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PS[2]);     // degree 5
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PS[1]);     // degree 3
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PS[0]);     // degree 1
          mul_dint (ref Y, Y, X);        // multiply by X
        }

        /* Put in Y an approximation of cos2pi(X), for 0 <= X < 2^-11,
           where X2 approximates X^2.0
           Absolute/relative error bounded by 2^-125.999 with 0.999995 < Y <= 1
           (see evalPC() in sin.sage). */
        static void
        evalPC (ref dint64_t Y, ref dint64_t X2)
        {
          mul_dint_21 (ref Y, X2, PC[5]); // degree 10
          add_dint (ref Y, Y, PC[4]);     // degree 8
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PC[3]);     // degree 6
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PC[2]);     // degree 4
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PC[1]);     // degree 2
          mul_dint (ref Y, Y, X2);
          add_dint (ref Y, Y, PC[0]);     // degree 0
        }

        // normalize X such that X.hi has its most significant bit set (if X <> 0)
        static void
        normalize (ref dint64_t X)
        {
          int cnt;
          if (X.hi != 0)
          {
            cnt = __builtin_clzll (X.hi);
            if (cnt != 0)
            {
              X.hi = (X.hi << cnt) | (X.lo >> (64 - cnt));
              X.lo = X.lo << cnt;
            }
            X.ex -= cnt;
          }
          else if (X.lo != 0)
          {
            cnt = __builtin_clzll (X.lo);
            X.hi = X.lo << cnt;
            X.lo = 0;
            X.ex -= 64 + cnt;
          }
        }

        /* Approximate X/(2pi) mod 1.0 If Xin is the input value, and Xout the
           output value, we have:
           |Xout - (Xin/(2pi) mod 1)| < 2^-126.67*|Xout|
           Assert X is normalized at input, and normalize X at output.
        */
        static void
        reduce (ref dint64_t X)
        {
          int e = (int)X.ex;
          UInt128 u;

          if (e <= 1) // |X| < 2
          {
            /* multiply by T[0]/2^64 + T[1]/2^128, where
               |T[0]/2^64 + T[1]/2^128 - 1/(2pi)| < 2^-130.22 */
            u = (UInt128) X.hi * (UInt128) T[1];
            ulong tiny0 = (ulong)u; // the C's tiny
            X.lo = (ulong)(u >> 64);
            u = (UInt128) X.hi * (UInt128) T[0];
            X.lo += (ulong)u;
            X.hi = (ulong)(u >> 64) + (X.lo < (ulong) u ? 1UL : 0UL);
            /* hi + lo/2^64 + tiny/2^128 = hi_in * (T[0]/2^64 + T[1]/2^128) thus
               |hi + lo/2^64 + tiny/2^128 - hi_in/(2*pi)| < hi_in * 2^-130.22
               Since X is normalized at input, hi_in >= 2^63, and since T[0] >= 2^61,
               we have hi >= 2^(63+61-64) = 2^60, thus the normalize() below
               perform a left shift by at most 3 bits */
            e = (int)X.ex;
            normalize (ref X);
            e = e - (int)X.ex;
            // put the upper e bits of tiny into X.lo
            if (e != 0)
              X.lo |= tiny0 >> (64 - e);
            /* The error is bounded by 2^-130.22 (relative) + ulp(lo) (absolute).
               Since now X.hi >= 2^63, the absolute error of ulp(lo) converts into
               a relative error of less than 2^-127.0
               This yields a maximal relative error of:
               (1 + 2^-130.22) * (1 + 2^-127) - 1 < 2^-126.852.0
            */
            return;
          }

          // now 2 <= e <= 1024

          /* The upper 64-bit word X.hi corresponds to hi/2^64*2^e, if multiplied by
             T[i]/2^((i+1)*64) it yields hi*T[i]/2^128 * 2^(e-i*64).
             If e-64i <= -128, it contributes to less than 2^-128;
             if e-64i >= 128, it yields an integer, which is 0 modulo 1.0
             We thus only consider the values of i such that -127 <= e-64i <= 127,
             i.e., (-127+e)/64 <= i <= (127+e)/64.0
             Up to 4 consecutive values of T[i] can contribute (only 3 when e is a
             multiple of 64). */
          int i = (e < 127) ? 0 : (e - 127 + 64 - 1) / 64; // ceil((e-127)/64)
          // 0 <= i <= 15
          ulong* c = stackalloc ulong[5]; // the C's ulong c[5]
          u = (UInt128) X.hi * (UInt128) T[i+3]; // i+3 <= 18
          c[0] = (ulong)u;
          c[1] = (ulong)(u >> 64);
          u = (UInt128) X.hi * (UInt128) T[i+2];
          c[1] += (ulong)u;
          c[2] = (ulong)(u >> 64) + (c[1] < (ulong) u ? 1UL : 0UL);
          u = (UInt128) X.hi * (UInt128) T[i+1];
          c[2] += (ulong)u;
          c[3] = (ulong)(u >> 64) + (c[2] < (ulong) u ? 1UL : 0UL);
          u = (UInt128) X.hi * (UInt128) T[i];
          c[3] += (ulong)u;
          c[4] = (ulong)(u >> 64) + (c[3] < (ulong) u ? 1UL : 0UL);

          /* up to here, the ignored part hi*(T[i+4]+T[i+5]+...) can contribute by
             less than 2^64 in c[0], thus less than 1 in c[1] */

          int f = e - 64 * i; // hi*T[i]/2^128 is multiplied by 2^f
          /* {c, 5} = hi*(T[i]+T[i+1]/2^64+T[i+2]/2^128+T[i+3]/2^192) */
          /* now shift c[0.0.4] by f bits to the left */
          ulong tiny;
          if (f < 64)
          {
            X.hi = (c[4] << f) | (c[3] >> (64 - f));
            X.lo = (c[3] << f) | (c[2] >> (64 - f));
            tiny = (c[2] << f) | (c[1] >> (64 - f));
            /* the ignored part was less than 1 in c[1],
               thus less than 2^(f-64) <= 1/2 in tiny */
          }
          else if (f == 64)
          {
            X.hi = c[3];
            X.lo = c[2];
            tiny = c[1];
            /* the ignored part was less than 1 in c[1],
               thus less than 1 in tiny */
          }
          else /* 65 <= f <= 127: this case can only occur when e >= 65 */
          {
            int g = f - 64; /* 1 <= g <= 63 */
            /* we compute an extra term */
            u = (UInt128) X.hi * (UInt128) T[i+4]; // i+4 <= 19
            u = u >> 64;
            c[0] += (ulong)u;
            c[1] += (c[0] < u ? 1UL : 0UL);
            c[2] += (c[0] < u) && c[1] == 0 ? 1UL : 0UL;
            c[3] += (c[0] < u) && c[1] == 0 && c[2] == 0 ? 1UL : 0UL;
            c[4] += (c[0] < u) && c[1] == 0 && c[2] == 0 && c[3] == 0 ? 1UL : 0UL;
            X.hi = (c[3] << g) | (c[2] >> (64 - g));
            X.lo = (c[2] << g) | (c[1] >> (64 - g));
            tiny = (c[1] << g) | (c[0] >> (64 - g));
            /* the ignored part was less than 1 in c[0],
               thus less than 1/2 in tiny */
          }
          /* The approximation error between X/in(2pi) mod 1 and
             X.hi/2^64 + X.lo/2^128 + tiny/2^192 is:
             (a) the ignored part in tiny, which is less than ulp(tiny),
                 thus less than 1/2^192;
             (b) the ignored terms hi*T[i+4] + ... or hi*T[i+5] + ...,
                 which accumulate to less than ulp(tiny) too, thus
                 less than 1/2^192.0
             Thus the approximation error is less than 2^-191 (absolute).
          */
          X.ex = 0;
          normalize (ref X);
          /* the worst case (for 2^25 <= x < 2^1024) is X.ex = -61, attained
             for |x| = 2.1277490593306166e+256 */
          if (X.ex < 0) // put the upper -ex bits of tiny into low bits of lo
            X.lo |= tiny >> (int)(64 + X.ex);
          /* Since X.ex >= -61, it means X >= 2^-62 before the normalization,
             thus the maximal absolute error of 2^-191 yields a relative error
             bounded by 2^-191/2^-62 = 2^-129.0
             There is an additional truncation error (for tiny) of at most 1 ulp
             of X.lo, thus at most 2^-127.0
             The relative error is thus bounded by 2^-126.67.0 */
        }

        /* Given Xin:=X with 0 <= Xin < 1, return i and modify X such that
           Xin = i/2^11 + Xout, with 0 <= Xout < 2^-11.0
           This operation is exact. */
        static int
        reduce2 (ref dint64_t X)
        {
          if (X.ex <= -11)
            return 0;
          int sh = (int)(64 - 11 - X.ex);
          int i = (int)(X.hi >> sh);
          X.hi = X.hi & ((1UL << sh) - 1);
          normalize (ref X);
          return i;
        }

        /* h+l <- c1/2^64 + c0/2^128, rounded towards zero */
        static void
        set_dd (out double h, out double l, ulong c1, ulong c0)
        {
          ulong e, f, g;
          b64u64_u t = default;
          if (c1 != 0)
            {
              e = (ulong)__builtin_clzll (c1);
              if (e != 0)
                {
                  c1 = (c1 << (int)e) | (c0 >> (int)(64 - e));
                  c0 = c0 << (int)e;
                }
              f = 0x3fe - e;
              t.u = (f << 52) | ((c1 << 1) >> 12);
              h = t.f;
              c0 = (c1 << 53) | (c0 >> 11);
              if (c0 != 0)
                {
                  g = (ulong)__builtin_clzll (c0);
                  if (g != 0)
                    c0 = c0 << (int)g;
                  t.u = ((f - 53 - g) << 52) | ((c0 << 1) >> 12);
                  l = t.f;
                }
              else
                l = 0;
            }
          else if (c0 != 0)
            {
              e = (ulong)__builtin_clzll (c0);
              f = 0x3fe - 64 - e;
              c0 = c0 << (int)(e+1); // most significant bit shifted out
              /* put the upper 52 bits of c0 into h */
              t.u = (f << 52) | (c0 >> 12);
              h = t.f;
              /* put the lower 12 bits of c0 into l */
              c0 = c0 << 52;
              if (c0 != 0)
                {
                  g = (ulong)__builtin_clzll (c0);
                  c0 = c0 << (int)(g+1);
                  t.u = ((f - 64 - g) << 52) | (c0 >> 12);
                  l = t.f;
                }
              else
                l = 0;
            }
          else
            h = l = 0;
          /* Since we truncate from two 64-bit words to a double-double,
             we have another truncation error of less than 2^-106, thus
             the absolute error is bounded as follows:
             | h + l - frac(x/(2pi)) | < 2^-75.999 + 2^-106 < 2^-75.998 */
        }

        /* Assuming 2.149119332890821e-08 < x < +Inf,
           return i and set h,l such that i/2^11+h+l approximates frac(x/(2pi)):

           | i/2^11 + h + l - frac(x/(2pi)) | < 2^-104.815,
           with |h| < 2^-11 and |l| < 2^-52.36.0
        */
        static int
        reduce_fast (out double h, out double l, double x)
        {
          if ((x <= 6.283185307179585)) // x < 2*pi
            {
              /* | 0.15915494309189535+(-9.839338337591243e-18) - 1/(2pi) | < 2^-110.523 */

              a_mul (out h, out l, 0.15915494309189535, x);            // exact
              l = __builtin_fma ((-9.839338337591243e-18), x, l);
              /* The error in the above fma() is at most ulp(l),
                 where |l| <= (-9.839338337591243e-18)*|x|+|l_in|.
                 Let xmax = 6.283185307179585.0
                 We have x <= xmax and we can check that 0.15915494309189535 * xmax < 1.0
                 Then h <= 1 and |l_in| <= ulp(0.5) = 2^-53,
                 where l_in is the value of l after a_mul.
                 Then |l| <= |(-9.839338337591243e-18)|*xmax + 2^-53 < 2^-52.361.0
                 The rounding error of the fma() is bounded by
                 ulp(l) <= ulp(2^-52.361) = 2^-105.0
                 The error due to the approximation of 1/(2pi)
                 is bounded by 2^-110.523*xmax <= 2^-107.871.0
                 Adding both errors yields:
                 |h + l - x/(2pi)| < 2^-105 + 2^-107.871 < 2^-104.815.0
              */
            }
          else // x > 6.283185307179585
            {
              b64u64_u t = new() { f = x};
              int e = (int)((t.u >> 52) & 0x7ff); /* 1025 <= e <= 2046 */
              /* We have 2^(e-1023) <= x < 2^(e-1022), thus
                 ulp(x) is a multiple of 2^(e-1075), for example
                 if x is just above 2*pi, e=1025, 2^2 <= x < 2^3,
                 and ulp(x) is a multiple of 2^-50.0
                 On the other side 1/(2pi) ~ T[0]/2^64 + T[1]/2^128 + T[2]/2^192 + ...
                 Let i be the smallest integer such that 2^(e-1075)/2^(64*(i+1))
                 is not an integer, i.e., e - 1139 - 64i < 0, i.e.,
                 i >= (e-1138)/64.0 */
              ulong m = (1UL << 52) | (t.u & 0xfffffffffffffUL);
              ulong* c = stackalloc ulong[3]; // the C's ulong c[3]
              UInt128 u, v;
              // x = m/2^53 * 2^(e-1022)
              if (e <= 1074) // 1025 <= e <= 1074: 2^2 <= x < 2^52
                {
                  v = (UInt128) m * (UInt128) T[2];
                  u = (UInt128) m * (UInt128) T[1];
                  c[0] = (ulong)(u + (v >> 64));
                  c[1] = (ulong)(u >> 64) + (c[0] < (ulong) u ? 1UL : 0UL);
                  /* There can be no overflow in (u >> 64) + (c[0] < u) since
                     u <= (2^64-1)*T[1] thus (u >> 64) < T[1], and T[1]+1
                     does not overflow. */
                  u = (UInt128) m * (UInt128) T[0];
                  c[1] += (ulong)u;
                  c[2] = (ulong)(u >> 64) + (c[1] < (ulong) u ? 1UL : 0UL);
                  /* Up to here, we multiplied exactly m by T[0] and T[1] and
                     took into account the upper part of m*T[2]:
                     c[2]*2^128+c[1]*2^64+c[0] = m*(T[1]+2^64*T[0])+floor(m*T[2]/2^64)
                     |c[2]*2^128+c[1]*2^64+c[0]-m/(2pi)*2^128|
                        < frac(m*T[2]/2^64) + (T[3]+1)/2^128
                        < (2^64-1)/2^64 + (2^64-1)/2^128 < 1
                     thus:
                     | (c[2]*2^128+c[1]*2^64+c[0])*2^(e-1203) - x/(2pi) | < 2^(e-1203)
                     | c[2]*2^(e-1075)+c[1]*2^(e-1139)+c[0]*2^(e-1203) - x/(2pi) |
                       < 2^(e-1203)
                     The low 1075-e bits of c[2] contribute to frac(x/(2pi)),
                     and the ignored part is bounded by 1 with respect to c[0]. */
                  e = 1075 - e; // 1 <= e <= 50
                  // e is the number of low bits of c[2] contributing to frac(x/(2pi))
                }
              else // 1075 <= e <= 2046, 2^52 <= x < 2^1024
                {
                  int i = (e - 1138 + 63) / 64; // i = ceil((e-1138)/64), 0 <= i <= 15
                  /* m*T[i] contributes to f = 1139 + 64*i - e bits to frac(x/(2pi))
                     with 1 <= f <= 64
                     m*T[i+1] contributes a multiple of 2^(-f-64),
                              and at most to 2^(53-f)
                     m*T[i+2] contributes a multiple of 2^(-f-128),
                              and at most to 2^(-11-f)
                     m*T[i+3] contributes a multiple of 2^(-f-192),
                              and at most to 2^(-75-f) <= 2^-76
                  */
                  v = (UInt128) m * (UInt128) T[i+3];
                  u = (UInt128) m * (UInt128) T[i+2];
                  c[0] = (ulong)(u + (v >> 64));
                  /* There can be no overflow in (u >> 64) + (c[0] < u) since
                     u <= (2^64-1)*T[i+2] thus (u >> 64) < T[i+2], and T[i+2]+1
                     does not overflow. */
                  c[1] = (ulong)(u >> 64) + (c[0] < (ulong) u ? 1UL : 0UL);
                  u = (UInt128) m * (UInt128) T[i+1];
                  c[1] += (ulong)u;
                  c[2] = (ulong)(u >> 64) + (c[1] < (ulong) u ? 1UL : 0UL);
                  u = (UInt128) m * (UInt128) T[i];
                  c[2] += (ulong)u;
                  e = 1139 + (i<<6) - e; // 1 <= e <= 64
                  /* Like in the previous case, the ignored part due to the
                     ignored low part of m*T[i+3], and to the further terms
                     m*T[i+4], ..., is at most 1 relative to c[0]. */
                }
              // e is the number of bits of c[2] to ignore
              if (e == 64)
                {
                  /* we ignore all bits of c[0]: the ignored part with respect to
                     the new value of c[0] is (2^64-1)/2^64 + 1/2^64 < 1 */
                  c[0] = c[1];
                  c[1] = c[2];
                }
              else
                {
                  /* we ignore the low bits of c[0]: the ignored part with respect to
                     the new value of c[0] is (2^64-1)/2^64 + 1/2^64 < 1 */
                  c[0] = (c[1] << (64 - e)) | c[0] >> e;
                  c[1] = (c[2] << (64 - e)) | c[1] >> e;
                }
              /* In all cases the ignored contribution from low(x*T[2]) and
                 x*(T[i+3] + T[i+4] + ...) is less than 1 with respect to c[0],
                 thus since we consider (c[1]*2^64+c[0])/2^128, it is < 2^-128.0 */
              set_dd (out h, out l, c[1], c[0]);
              /* set_dd() ensures |h| < 1 and |l| < ulp(h) <= 2^-53,
                 with truncation error < 2^-106, thus the absolute error is
                 bounded by 2^-106 + 2^-128 < 2^-105.999:
                 |h + l - fracx/(2pi)| < 2^-105.999.0 */
            }

          /* In case x < 2pi we have:
             |h + l - x/(2pi)| < 2^-104.815,
          and in case 2pi < x we have:
          |h + l - frac(x/(2pi))| < 2^-105.999,
          thus in all cases:
          |h + l - frac(x/(2pi))| < 2^-104.815.0

          Since we exclude |h+l| < 2^-37, the induced error
          relative to sin2pi(h+l) is bounded by
          2^-104.815/sin2pi(2^-37) < 2^-70.466.0 */

          double fi = __builtin_floor (h * 2048.0); // the C's i
          h = __builtin_fma (fi, -0.00048828125, h);
          return (int)fi;
        }

        /* h + l <- (bh + bl) / (ah + al) with |bl|, |al| < 2^-49.47
           with relative error bounded by 2^-96.99:
           | h + l - (bh + bl) / (ah + al) | < 2^-96.99 * |h + l|. */
        static void
        fast_div (out double h, out double l, double bh, double bl, double ah, double al)
        {
          /* We use here Karp-Markstein's trick for division:
             let b = bh+bl, a = ah+al, y = o(1/a), and z = o(b*y),
             then the approximation of b/a is z' = z + y*(b-a*z):
             b-a*z' = b-a*(z + y*(b-a*z)) = (b-a*z)*(1-a*y).
             We distinguish two errors:
             * the mathematical error, assuming z + y*(b-a*z) is computed exactly
               (but taking into account that y is not exactly 1/a, and z is not
               exactly b/a
             * the rounding errors in z + y*(b-a*z)
             For the error analysis, we assume 1 <= ah, bh < 2 for now.
          */

          double y = 1.0 / ah;
          /* y = 1/ah / (1 + eps1) with |eps1| < 2^-52.0
             |1-ah*y| < |eps1| < 2^-52.0 */
          h = bh * y;
          /* h = bh * y / (1 + eps2) with |eps2| < 2^-52
               = bh/ah / (1 + eps1) / (1 + eps2)
             thus writing z = h:
             bh = ah*z * (1 + eps1) * (1 + eps2)
             |bh - ah*z| < ah*z * (eps1 + eps2 + eps1*eps2)
             Since ah < 2 and z <= bh*y < 2, we have:
             |bh - ah*z| < 4 * (2*2^-52 + 2^-104) < 2^-48.999.0
             It follows |bh-ah*z'| < (bh-ah*z)*(1-ah*y) < 2^-48.999*2^-52 < 2^-100.999
             Dividing by ah>=1 yields: |bh/ah-z'| < 2^-100.999 too.
             We assume the same bound hold for b,a: |b/a-z'| < 2^-100.999.0
          */

          double eh = __builtin_fma (ah, -h, bh);
          /* from the analysis above, we have |eh| < 2^-48.999 thus the rounding error
             is bounded by ulp(2^-48.999) = 2^-101 */
          double el = __builtin_fma (al, -h, bl);
          /* here |al|, |bl| < 2^-49.47 and |h| < 2, thus |el| < 3*2^-49.47 and
             the rounding error is bounded by ulp(3*2^-49.47) = 2^-100.0 */
          l = y * (eh + el);
          /* we have |eh+el| < 2^-48.999+3*2^-49.47 < 2^-47.33 thus the rounding error
             on eh+el is bounded by ulp(2^-47.33) = 2^-100.0
             Then since y <= 1, the rounding error on l is bounded by 2^-100 too.
             The total rounding error is thus bounded by:
             2^-101+3*2^-100 < 2^-98.19.0
             Adding the mathematical error yields:
             2^-100.999 + 2^-98.19 < 2^-97.99:
             | h + l - (bh + bl) / (ah + al) | < 2^-97.99.0

             This was assuming 1 <= a,b < 2, thus with 1/2 <= h+l <= 2.0
             For the relative error, this corresponds to 2^-97.99/(1/2) = 2^-96.99
             where 1/2 is the smallest possible value of h+l. */
        }

        /* given a finite input x with |x| > 1.3538603431225862e-08,
           put in h + l an approximation of tan(x),
           return the maximal absolute error err such that
           | h + l - tan(x) | < err */
        static double
        tan_fast (out double h, out double l, double x)
        {
          int neg = x < 0 ? 1 : 0, is_tan = 1;
          double absx = neg != 0 ? -x : x;

          /* now absx > 1.3538603431225862e-08 */
          int i = reduce_fast (out h, out l, absx);
          /* | i/2^11 + h + l - frac(x/(2pi)) | < 2^-104.815 */

          // if i >= 2^10: 1/2 <= frac(x/(2pi)) < 1 thus pi <= x <= 2pi
          // we use tan(pi+x) = tan(x)
          i = i & 0x3ff;
          // | i/2^11 + h + l - frac(x/(2pi)) | mod 1/2 < 2^-104.815

          // now i < 2^10
          // if i >= 2^9: 1/4 <= frac(x/(2pi)) < 1/2 thus pi/2 <= x <= pi
          // we use tan(pi/2+x) = -cot(x)
          is_tan = is_tan ^ (i >> 9);
          neg = neg ^ (i >> 9);
          i = i & 0x1ff;
          // | i/2^11 + h + l - frac(x/(2pi)) | mod 1/4 < 2^-104.815

          // now 0 <= i < 2^9
          // if i >= 2^8: 1/8 <= frac(x/(2pi)) < 1/4
          // we use tan(pi/2-x) = cot(x)
          if ((i & 0x100) != 0) // case pi/4 <= x_red <= pi/2
            {
              is_tan = is_tan == 0 ? 1 : 0;
              i = 0x1ff - i;
              /* 0.00048828125 - h is exact below: indeed, reduce_fast first computes
                 a first value of h (say h0, with 0 <= h0 < 1), then i = floor(h0*2^11)
                 and h1 = h0 - 2^11*i with 0 <= h1 < 2^-11.0
                 If i >= 2^8 here, this implies h0 >= 1/2^3, thus ulp(h0) >= 2^-55:
                 h0 and h1 are integer multiples of 2^-55.0
                 Thus h1 = k*2^-55 with 0 <= k < 2^44 (since 0 <= h1 < 2^-11).
                 Then 0.00048828125 - h = (2^44-k)*2^-55 is exactly representable.
                 We can have a huge cancellation in 0.00048828125 - h, for example for
                 x = 1.241672507613542e+308 where we have before this operation
                 h = 0.000488281249999889, and h = 1.1102230246251565e-16 afterwards. */
              h = 0.00048828125 - h;
              l = -l;
            }

          /* The analysis of reduce_fast() proves that if we except i=0 and h<2^-37,
             then the error of reduce_fast() relative to both sin2pi(R) and cos2pi(R)
             is bounded by 2^-70.466:
             | R - frac(x/(2pi)) mod 1/4 | < 2^-70.466 * |sin2pi(R)|
             | R - frac(x/(2pi)) mod 1/4 | < 2^-70.466 * |cos2pi(R)|
             where R = i/2^11 + h + l, thus since the derivative of sin2pi and
             cos2pi is bounded by 2*pi and 2*pi*2^-70.466 < 2^-67.814:
             | sin2pi(R) - sin(x mod pi/2) | < 2^-67.814 * |sin2pi(R)|.
             | cos2pi(R) - cos(x mod pi/2) | < 2^-67.814 * |cos2pi(R)|.
             For i=0 and h<2^-37, we defer to the slow path. */
          if ((i==0 && h < 7.275957614183426e-12))
            return 1.0;

          /* Now 0 <= i < 256 and 0 <= h+l < 2^-11
             with | i/2^11 + h + l - frac(x/(2pi)) | cmod 1/4 < 2^-104.815
             If is_tan=1, tan |x| = tan2pi (R + err1) with |err1| < 2^-104.815,
             if is_tan=0, tan |x| = cot2pi (R + err1) with |err1| < 2^-104.815.0
             In both cases R = i/2^11 + h + l, 0 <= R < 1/4.0
          */
          double sh, sl, ch, cl;
          /* since the SC[] table evaluates at i/2^11 + SC[i][0] and not at i/2^11,
             we must subtract SC[i][0] from h+l */
          /* Here h = k*2^-55 with 0 <= k < 2^44, and SC[i][0] is an integer
             multiple of 2^-62, with |SC[i][0]| < 2^-24, thus SC[i][0] = m*2^-62
             with |m| < 2^38.0 It follows h-SC[i][0] = (k*2^7 + m)*2^-62 with
             2^51 - 2^38 < k*2^7 + m < 2^51 + 2^38, thus h-SC[i][0] is exact. */
          h -= SC[i][0];
          /* the following fast_two_sum() guarantees that |l| <= ulp(h) thus
             |l| <= 2^-52 |h| at input of evalPSfast() and evalPCfast() */
          fast_two_sum (out h, out l, h, l);
          // now -2^-24 < h < 2^-11+2^-24
          // from comments in reduce_fast() we have |l| < 2^-52.36
          double uh, ul;
          a_mul (out uh, out ul, h, h);
          ul = __builtin_fma (h + h, l, ul);
          // uh+ul approximates (h+l)^2
          evalPSfast (out sh, out sl, h, l, uh, ul);
          /* the relative error of evalPSfast() is less than 2^-71.61 from
             routine evalPSfast_all(K=8) in tan.sage:
             | sh + sh - sin2pi(h+l) | < 2^-71.61 * |sin2pi(h+l)| */
          evalPCfast (out ch, out cl, uh, ul);
          /* the relative error of evalPCfast() is less than 2^-69.96 from
             routine evalPCfast() in sin.sage:
             | ch + cl - cos2pi(h+l) | < 2^-69.96 * |cos2pi(h+l)| */

          double sh0, sl0, ch0, cl0, h1, l1;
          s_mul (out sh0, out sl0, SC[i][2], sh, sl);
          s_mul (out ch0, out cl0, SC[i][1], ch, cl);
          fast_two_sum (out h1, out l1, ch0, sh0);
          l1 += sl0 + cl0;
          /* relative error bounded by 2^-67.777
             from global_error(is_sin=true,rel=true) in tan.sage:
             | h1 + l1 - sin2pi (R) | < 2^-67.777 * |sin2pi(R)|
             with in addition |l1| < 2^-49.47 */

          double h2, l2;
          s_mul (out ch, out cl, SC[i][2], ch, cl);
          s_mul (out sh, out sl, SC[i][1], sh, sl);
          fast_two_sum (out h2, out l2, ch, -sh);
          l2 += cl - sl;
          /* relative error bounded by 2^-68.073
             from global_error(is_sin=false,rel=true) in sin.sage:
             | h2 + l2 - cos2pi (R) | < 2^-68.073 * |cos2pi(R)|
             (where cos|x| has to be replaced by sin|x| for is_tan=0)
             with in addition |l2| < 2^-49.62 */

          /* here we have |l1|, |l1| < 2^-49.47 */
          if (is_tan != 0)
            fast_div (out h, out l, h1, l1, h2, l2);
            /* |h_out+l_out - (h_in+l_in)/(hh+ll)| < 2^-96.99 * |h_out+l_out| */
          else
            fast_div (out h, out l, h2, l2, h1, l1);

          /* In summary we have when is_tan=1:
             h1+l1 = sin2pi(R) * (1 + eps1) with |eps1| < 2^-67.777
             h2+l2 = cos2pi(R) * (1 + eps2) with |eps2| < 2^-68.073
             sin2pi(R) = sin(x mod pi/2) * (1 + eps3) with |eps3| < 2^-67.814
             cos2pi(R) = cos(x mod pi/2) * (1 + eps4) with |eps4| < 2^-67.814
             h+l = (h1+l1)/(h2+l2) * (1 + eps5) with |eps5| < 2^-96.99
             This yields:
             h+l = tan(x mod pi/2) * (1+eps1)*(1+eps3)*(1+eps5)/(1+eps2)/(1+eps4)
             The largest value is obtained when eps1,eps3,eps5 are maximum, and
             eps2,eps4 minimum, and we get:
             h+l = tan(x mod pi/2) * (1+eps) with |eps| < 2^-65.864
             (the same bound holds for eps1,eps3,eps5 minimum and eps2,eps4 maximum).
             When is_tan=0, we get the same reasoning with inverse ratio, but the
             bounds are the same.
          */

          DoubleTable sgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double sgn[2]: 2 values */
          h *= sgn[neg];
          l *= sgn[neg];
          return h * 1.4928955695357043e-20; // 2^-65.864 < 1.4928955695357043e-20
        }

        /* Assume x is a regular number, and |x| > 1.3538603431225862e-08.0 */
        static double
        tan_accurate (double x)
        {
          double absx = (x > 0) ? x : -x;

          dint64_t X = default; // the C's dint64_t X[1];
          dint_fromd (ref X, absx);

          /* reduce argument */
          reduce (ref X);

          // now |X - x/(2pi) mod 1| < 2^-126.67*X, with 0 <= X < 1.0

          int is_tan = 1, neg = x < 0 ? 1 : 0;

          // Write X = i/2^11 + r with 0 <= r < 2^11.0
          int i = reduce2 (ref X); // exact

          i = i & 0x3ff; // if pi <= x < 2*pi, tan(x) = tan(x-pi)

          // now i < 2^10

          if ((i & 0x200) != 0) // pi/2 <= x < pi: tan(x) = -1/tan(x-pi/2)
          {
            is_tan = 0;
            neg = neg == 0 ? 1 : 0;
            i = i & 0x1ff;
          }

          // now 0 <= i < 2^9

          if ((i & 0x100) != 0)
            // pi/4 <= x < pi/2: tan(x) = 1/tan(pi/2-x)
          {
            is_tan = is_tan == 0 ? 1 : 0;
            X.sgn = 1; // negate X
            add_dint (ref X, MAGIC, X); // X . 2^-11 - X
            // here: 256 <= i <= 511
            i = 0x1ff - i;
            // now 0 <= i < 256
          }

          // now 0 <= i < 256 and 0 <= X < 2^-11

          /* If is_tan=1, tan |x| = tan2pi (R * (1 + eps))
                (cases 0 <= x < pi/4 and 3pi/4 <= x < pi)
             if is_tan=0, tan |x| = cot2pi (R * (1 + eps))
                (case pi/4 <= x < 3pi/4)
             In both cases R = i/2^11 + X, 0 <= R < 1/4, and |eps| < 2^-126.67.0
          */

          dint64_t U = default, V = default, X2 = default; // the C's dint64_t U[1], V[1], X2[1];
          mul_dint (ref X2, X, X);       // X2 approximates X^2
          evalPC (ref U, ref X2);    // cos2pi(X)
          /* since 0 <= X < 2^-11, we have 0.999 < U <= 1 */
          evalPS (ref V, ref X, ref X2); // sin2pi(X)
          /* since 0 <= X < 2^-11, we have 0 <= V < 0.0005 */

          // sin2pi(R) ~ sin2pi(i/2^11)*cos2pi(X)+cos2pi(i/2^11)*sin2pi(X)
          dint64_t Sin = default, UU = default, VV = default; // the C's dint64_t Sin[1], UU[1], VV[1];
          mul_dint (ref UU, S[i], U);
          /* since 0 <= S[i] < 0.705 and 0.999 < Uin <= 1, we have
             0 <= U < 0.705 */
          mul_dint (ref VV, C[i], V);
          add_dint (ref Sin, UU, VV);
          /* For the error analysis, we distinguish the case i=0.0
             For i=0, we have S[i]=0 and C[1]=1, thus V is the value computed
             by evalPS() above, with relative error < 2^-124.648.0

             For 1 <= i < 256, analyze_sin_case1(rel=true) from sin.sage gives a
             relative error bound of -122.797 (obtained for i=1).
             In all cases, the relative error for the computation of
             sin2pi(i/2^11)*cos2pi(X)+cos2pi(i/2^11)*sin2pi(X) is bounded by -122.797
             not taking into account the approximation error in R:
             |S - sin2pi(R)| < |S| * 2^-122.797.0

             For the approximation error in R, we have:
             sin |x| = sin2pi (R * (1 + eps))
             R = i/2^11 + X, 0 <= R < 1/4, and |eps| < 2^-126.67.0
             Thus sin|x| = sin2pi(R+R*eps)
             = sin2pi(R)+R*eps*2*pi*cos2pi(theta), theta in [R,R+R*eps]
             Since 2*pi*R/sin(2*pi*R) < pi/2 for R < 1/4, it follows:
             | sin|x| - sin2pi(R) | < pi/2*R*|sin(2*pi*R)|
             | sin|x| - sin2pi(R) | < 2^-126.018 * |sin2pi(R)|.

             Adding both errors we get:
             | sin|x| - S | < |S| * 2^-122.797 + 2^-126.018 * |sin2pi(R)|
             < |S| * 2^-122.797 + 2^-126.018 * |S| * (1 + 2^-122.797)
             < |S| * 2^-122.650.0
          */

          // cos2pi(R) ~ cos2pi(i/2^11)*cos2pi(X)-sin2pi(i/2^11)*sin2pi(X)
          dint64_t Cos = default; // the C's dint64_t Cos[1];
          mul_dint (ref U, C[i], U);
          mul_dint (ref V, S[i], V);
          V.sgn = 1 - V.sgn; // negate V
          add_dint (ref Cos, U, V);
          /* For 0 <= i < 256, analyze_sin_case2(rel=true) from sin.sage gives a
             relative error bound of -123.540 (obtained for i=0):
             |C - cos2pi(R)| < |C| * 2^-123.540.0

             For the approximation error in R, we have:
             sin |x| = cos2pi (R * (1 + eps))
             R = i/2^11 + X, 0 <= R < 1/4, and |eps| < 2^-126.67.0
             Thus sin|x| = cos2pi(R+R*eps)
                         = cos2pi(R)-R*eps*2*pi*sin2pi(theta), theta in [R,R+R*eps]
             Since we have R < 1/4, we have cos2pi(R) >= sqrt(2)/2,
             and it follows:
             | sin|x|/cos2pi(R) - 1 | < 2*pi*R*eps/(sqrt(2)/2)
                                      < pi/2*eps/sqrt(2)          [since R < 1/4]
                                      < 2^-126.518.0
             Adding both errors we get:
             | cos|x| - C | < |C| * 2^-123.540 + 2^-126.518 * |cos2pi(R)|
                            < |C| * 2^-123.540 + 2^-126.518 * |C| * (1 + 2^-123.540)
                            < |C| * 2^-123.367.0
          */

          /* Now if is_tan=1 we compute S/C, otherwise we compute C/S. */
          if (is_tan != 0)
            div_dint (ref U, ref Sin, ref Cos);
          else
            div_dint (ref U, ref Cos, ref Sin);

          /* Relative error on S < eps1 = 2^-122.650
             Relative error on C < eps2 = 2^-123.367
             Relative error of div_dint() < eps3 = 2^-123.67
             Total relative error < (1+eps1)*(1+eps2)*(1+eps3)-1 < 2^-121.578,
             this is less than 2^-121.578/2^-128 < 86 ulps. */

          ulong err = 86;
          ulong hi0, hi1, lo0, lo1;
          lo0 = U.lo - err;
          hi0 = U.hi - (lo0 > U.lo ? 1UL : 0UL);
          lo1 = U.lo + err;
          hi1 = U.hi + (lo1 < U.lo ? 1UL : 0UL);
          /* check the upper 54 bits are equal */
          if ((hi0 >> 10) != (hi1 >> 10))
            {
              DoubleRows exceptions = new DoubleRows(Intrinsics.ConstantData("\uFF1F\uFFFF\uFFFF\u3E9D\u0151\u0000\u0000\u3E9E\uFFFF\uFFFF\uFFFF\u3B3F\uFC7C\uFFFF\uFFFF\u3EAD\u0546\u0000\u0000\u3EAE\uE1D4\uEDB6\u58BC\uB6C6"), 3); /* double exceptions[2][3]: 6 values */
              for (int j = 0; j < 2; j++)
                {
                  if (__builtin_fabs (x) == exceptions[j][0])
                    return (x > 0) ? exceptions[j][1] + exceptions[j][2]
                      : -exceptions[j][1] - exceptions[j][2];
                }
              /* if we go here, we have a hard-to-round case, but since all hard-to-round
                 cases are known and pass all tests, we are ok */
            }

          if (neg != 0)
            U.sgn = 1 - U.sgn;

          double y = dint_tod (ref U);

          return y;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_tan(double x)
        {
          b64u64_u t = new() { f = x};
          int e = (int)((t.u >> 52) & 0x7ff);

          if ((e == 0x7ff)) /* NaN, +Inf and -Inf. */
          {
            if ((t.u << 1) == 0x7ffUL<<53) { // +/-Inf
              return x - x; // raises invalid
            }
            return x + x; // NaN
          }

          /* now x is a regular number */

          /* For |x| <= 1.3538603431225862e-08, tan(x) rounds to x (to nearest):
             we can assume x >= 0 without loss of generality since tan(-x) = -tan(x),
             we have x < tan(x) < x + x^3/3 for say 0 < x <= 1 thus
             |tan(x) - x| < x^3/3.0
             Write x = c*2^e with 1/2 <= c < 1.0
             Then ulp(x)/2 = 2^(e-54), and x^3/3 = c^3/3*2^(3e), thus
             x^3/3 < ulp(x)/2 rewrites as c^3/3*2^(3e) < 2^(e-54),
             or c^3*2^(2e+54) < 3 (1).
             For e <= -27, since c^3 < 1, we have c^3*2^(2e+54) < 1 < 3.0
             For e=-26, (1) rewrites 4*c^3 < 3 which yields c <= 0.9085602964160697.0
          */
          ulong ux = t.u & 0x7fffffffffffffff;
          if (ux <= 0x3e4d12ed0af1a27eUL) { // |x| <= 1.3538603431225862e-08
            if (x == 0)
              return x;
            // Taylor expansion of tan(x) is x + x^3/3 around zero
              /* We have underflow exactly when 0 < |x| < 2^-1022:
                 for RNDU, tan(2^-1022-2^-1074) would round to 2^-1022-2^-1075
                 with unbounded exponent range */
            return __builtin_fma (x, 5.551115123125783e-17, x);
          }

          double h, l, err;
          err = tan_fast (out h, out l, x);
          double left  = h + (l - err), right = h + (l + err);
          if ((left == right))
            return left;

          return tan_accurate (x);
        }
    }
}
