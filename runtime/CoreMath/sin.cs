// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/sin/sin.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded sine function for binary64 value.
//
// Copyright (c) 2026 Paul Zimmermann and Alexei Sibidanov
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

    public static unsafe class CoreMathSin
    {
        /* References:
           [1] Handbook of Floating-Point Arithmetic (2nd edition),
           Muller, Jean-Michel and Brunie, Nicolas and de Dinechin, Florent and
           Jeannerod, Claude-Pierre and Joldes, Mioara and Lefèvre, Vincent and
           Melquiond, Guillaume and Revol, Nathalie and Torres, Serge,
           Birkhäuser, 2018.0
           [2] Computing hard-to-round cases of sin, cos, tan in double precision,
           Vincent Lefèvre, Tue Ly, Paul Zimmermann,
           ARITH 2026 - 33rd IEEE International Symposium on Computer Arithmetic,
           2026.0
         */

        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        // round (-1)^s*r/2^128 to double, assuming r is non-zero and not in the
        // subnormal region
        static double u128_tod (UInt128 r, int s)
        {
          ulong sh = (ulong)__builtin_clzll ((ulong)(r >> 64));
          /* since the smallest distance from a binary64 number to a multiple of pi/2
             is 2^-60.888 (see [1]), the smallest value of r/2^128 is about 2^-60.888
             too (taking into account approximation errors), thus sh <= 60.0
             This proves that r>>64 cannot be 0, thus __builtin_clzll() is valid. */
          ulong h = (ulong)(r >> (int)(75 - sh)); // upper 53 non-zero bits
          int rbit = (int)((r >> (int)(74 - sh)) & 1); // round bit
          DoubleTable Sgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3CA0\u0000\u0000\u0000\uBCA0")); /* double Sgn[]: 2 values */
          b64u64_u v = new() { f = Sgn[s]};
          v.u -= sh << 52; // scale by 2^-sh
          DoubleTable Low = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FD8\u0000\u0000\u0000\u3FE8")); /* double Low[]: 2 values */
          double a = h * v.f, b = Low[rbit] * v.f;
          /* Assume sin(x) > 0, thus s=0.0 When rbit is 0, we have b < ulp(a)/2,
             and the result is rounded to a to nearest, which is what we want.
             When rbit is 1, we have b > ulp(a)/2, and the result is rounded to
             nextup(a), which is what we want too.
             In both case it is proven in sin.pdf that the approximation error
             cannot make the result cross a rounding boundary, except maybe for
             hard-to-round cases, which are checked by sin.wc. */
          return a + b;
        }

        /* This table approximates 1/(2pi) downwards with precision 1280:
           1/(2*pi) ~ T[0]/2^0 + T[1]/2^64 + ... + T[i]/2^(i*64) + ...
           Computed with computeT() from sin.sage, and manually added entry 0.0 */
        static UInt64Table _T => new UInt64Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u054A\u9391\u60DB\u28BE\u3770\u7D4D\uD5F4\u7F09\uE410\u4F10\uA566\u36D8\uF158\uF7AE\u58EA\u7F94\u74B8\u9093\u1B8E\u6DC9\u6487\u8274\u4BBA\u0192\u69CF\u2C4A\u7AC7\u3F87\uD121\u4BAE\u8D7D\uBA20\uDF90\uAD17\u1C09\u3A67\uCE7D\u60D4\u758E\u4E64\u4A0E\uEF7E\u17E2\u2721\u6603\uF781\u25FF\uC7FE\u9B47\uD682\uC462\uFBCB\uC26D\uC9F2\u9FB3\uDB4D\uFA8B\uA797\u8FD9\uD3D1\u7C5E\uFAF9\uEEB1\u5D49\uA4BA\uE294\uCE7D\uCF41\u5742\u47E3\uD7EC\u9AFE\uDAEA\uBF1E\uCC11\u1580")); /* ulong _T[20]: 20 values */

        // PP? #define U128(l,h) (((UInt128)h)<<64 | (UInt128)l) // little endian

        /* The following is a degree-7 polynomial with odd coefficients
           approximating sin(2*pi/8*x) for 0 <= x < 2^-11 with absolute error
           < 2^-128.605.0 Coefficients of degree 1, 3, 5 are PS[i]/2^128,
           with that of degree 7 is PS[i]/2^64 (fixed point).
           Generated with sinlarge_acc.sollya. */
        static UInt128Table PS => new UInt128Table(Intrinsics.ConstantData("\uED80\u80DB\u628B\uC4C6\uC234\u2168\uDAA2\uC90F\u5B03\u6CA4\uE550\uABB8\u52BE\u25BE\uBCE6\u14AB\u7635\u5BB9\u5499\u044C\u570E\u3BAD\u35E3\u00A3\u06C4\u999D\u65A5\u0002\u0000\u0000\u0000\u0000")); /* u128 PS[]: 4 values */

        /* The following is a degree-8 polynomial with even coefficients
           approximating cos(2*pi/8*x) for 0 <= x < 2^-11, with absolute error < 2^-128.0
           Coefficients are PC[i]/2^128 (fixed precision),
           except degree-8 coefficient which is PC[i]/2^64.0
           Generated with coslarge_acc.sollya. */
        static UInt128Table PC => new UInt128Table(Intrinsics.ConstantData("\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uB096\uBCF0\u366C\u2B71\u7969\uF917\uF326\u4EF4\u8FED\u3DB7\u076E\uD4C9\uB0EC\u06D6\u07C2\u040F\u7C41\u68FB\u9623\uEEC6\uBEF9\u7E3C\u5D3C\u0015\u5510\u845B\u3C3E\u0000\u0000\u0000\u0000\u0000")); /* u128 PC[]: 5 values */

        static UInt128 mhUU (UInt128 a, UInt128 b){
          ulong ah = (ulong)(a>>64), al = (ulong)a;
          ulong bh = (ulong)(b>>64), bl = (ulong)b;
          UInt128 ahbh = (UInt128)ah*bh;
          UInt128 ahbl = (UInt128)ah*bl;
          UInt128 albh = (UInt128)al*bh;
          return ahbh += (ahbl>>64)+(albh>>64);
        }

        /* Return Sr such that Sr/2^128 approximates sin2pi(r), for 0 <= r < 2^-14,
           where u/2^128 approximates r'=8*r, u2/2^128 approximates r'^2,
           u4/2^128 approximates r'^4, and u2h = floor(u2/2^64). */
        static UInt128
        evalPS (UInt128 u, UInt128 u2, UInt128 u2h, UInt128 u4)
        {
          UInt128 s;
          /* we perform the computation in fixed point, where each variable a is
             interpreted as a/2^128, thus multiplying two variables a and b mean
             taking floor(a*b/2^128) */
          // since signs of coefficients are alternating, and each new coefficient
          // dominates the lower terms, we subtract each time the lower terms from
          // the (absolute value of) the new coefficient
          // use Estrin's scheme: evaluate separately the degree-{1,3} part,
          // and the degree-{5,7} part, multiplied by r^4
          UInt128 sh = PS[2] - PS[3] * u2h;
          sh = mhUU (sh, u4);
          s = mhUU (PS[1], u2);
          s = PS[0] - s;
          s = s + sh;
          return mhUU (s, u); // multiply by r
        }

        /* Return Cr such that Cr/2^128 approximates cos2pi(r), for 0 <= r < 2^-14,
           where u2/2^128 approximates r'^2, u4/2^128 approximates r'^4, and
           u2h = floor(u2/2^64), with r'=8*r. */
        static UInt128
        evalPC (UInt128 u2, UInt128 u2h, UInt128 u4)
        {
          // use Estrin's scheme
          UInt128 sh = PC[3] - u2h * PC[4];
          sh = PC[2] - mhUU (sh, u2);
          UInt128 s = mhUU (PC[1], u2);
          s = PC[0] - s;
          return s + mhUU (sh, u4);
        }

        // argument reduction for x >= 2^31 (x is assumed to be positive)
        // return k and r such that
        // x/(2pi) mod 1 = k/2^15 + r + s with 0 <= r < 2^-15 and 0 <= s < 2^-67.988
        static ulong
        reduce_large (out double r, double x)
        {
          b64u64_u t = new() { f = x};
          int e = (int)((t.u >> 52) & 0x7ff); /* 1054 <= e <= 2046 */
          ulong m = (1UL << 52) | (t.u & 0xfffffffffffffUL);
          // x = m * 2^(e-1075)
          /* _T[j] corresponds to _T[j]/2^(64*j) thus _T[j]*x corresponds to
             m*_T[j]*2^(e-1075-64*j). To get a non-zero fractional value,
             we need e-1075-64*j < 0, thus 64*j > e-1075 or 64*j >= e-1074.0 */
          int i = (e - 1011) / 64; // i = ceil((e-1074)/64), 0 <= i <= 16
          int f = (e - 1011) & 0x3f;
          /* the number of fractional bits from m*_T[i] is 64-f, thus we have to
             shift _T[i] by f bits to get 64 fractional bits */
          ulong V0, V1;
          if (f == 0) {
            V0 = _T[i];
            V1 = _T[i+1];
          } else {
            V0 = (_T[i] << f) | (_T[i+1] >> (64-f));
            V1 = (_T[i+1] << f) | (_T[i+2] >> (64-f));
          }
          /* Remark: computing directly u with 128-bit arithmetic from _T[i],
             _T[i+1] and _T[i+2] is slower (surely because 128-bit arithmetic is
             emulated.) */
          UInt128 u = (UInt128) V1 | (((UInt128) V0) << 64);
          u = (UInt128) m * u;
          // round r to nearest, where 0x810000000000000 = 2^59 + 2^52
          UInt128 magic = ((UInt128) 1 << 112) + 0x810000000000000UL;
          u += magic;
          t.f = (ulong)((u << 15) >> 75); // next 53 bits of u after the first 15
          r = t.f * 3.3881317890172014e-21 - 1.52587890625e-05;
          return (ulong)(u >> 113);
          // since we return 15 bits in i and 53 in h, the accuracy is at most 2^-68
        }

        static double fasttwosum (double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double fastsum (double xh, double xl, double yh, double yl, out double e){
          double sl, sh = fasttwosum (xh, yh, out sl);
          e = (xl + yl) + sl;
          return sh;
        }

        static double muldd (double xh, double xl, double ch, double cl, out double l){
          double ahhh = xh*ch;
        // PP? #if 1
          l = (xh*cl + xl*ch) + __builtin_fma (xh, ch, -ahhh);
        // PP? #else (the #if above was taken)
          return ahhh;
        }

        /* for each j, 0 <= j < 128, U1[j] contains sh, sl, ch, cl where
           sh+sl is a double-double approximation of sin(j*pi/2^7) and
           ch+cl is a double-double approximation of cos(j*pi/2^7).
           Generated by U1() from sin.sage.
           There are some symmetries: U1[i][0,1] = U1[128-i][0,1] and
           U1[i][2,3] = -U1[128-i][2,3], but reducing the size of U1 to
           the first half to exploit symmetries leads to slower code. */
        static DoubleRows U1 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u667E\uF7A3\u2155\u3F99\u0130\u091A\u1D63\uBBFB\uCD0D\u6084\uFD88\u3FEF\uE4CB\u4556\u354D\uBC81\uD814\uF10D\u1F65\u3FA9\u9A90\u0D56\u12BD\uBC29\u6D7E\uE379\uF621\u3FEF\uAA15\u2E24\u57BC\uBC6C\u19F6\u92CE\uD520\u3FB2\u6B2C\uA8BF\uA088\uBC49\u883A\uAD01\uE9CD\u3FEF\u7E35\uD0C6\u21EC\u3C65\uB42C\uBC29\u17A6\u3FB9\uD688\uD26E\u2718\uBC3E\u2526\uA3D1\uD88D\u3FEF\u11C7\u3788\u7DF6\uBC88\u730E\u56A9\u564E\u3FBF\uE56D\u729A\u2704\u3C4A\u9FD3\u70E1\uC264\u3FEF\uACEE\u68EC\uEC86\u3C81\u613A\u6E8E\uC810\u3FC2\u11E0\uA89A\u3000\u3C51\uA517\u7F08\uA755\u3FEF\u571F\uCA13\uA0A8\uBC87\u3FC6\u448B\uE214\u3FC5\uDAC6\u779D\u31FF\u3C65\u4BA9\uFA71\u8764\u3FEF\uFCB6\u778F\uB256\u3C7A\uA60B\u3C69\uF8B8\u3FC8\u8D82\uB9FF\u6D19\uBC62\u5CB0\uCFF7\u6297\u3FEF\u1FD3\u2A36\u6217\u3C75\u4F63\u6A7E\u0B82\u3FCC\u1935\u9E52\uF143\uBC1A\uE589\uAC64\u38F3\u3FEF\u72E6\uB51F\u7BAF\uBC7D\u5F1B\u7B21\u19F9\u3FCF\uA2C4\uF11D\u2DEE\uBC64\u30D7\uFB92\u0A7E\u3FEF\u4989\uDC6B\u2C7A\u3C75\uF677\u62B1\u11D2\u3FD1\uAA9A\u0AB7\u24C2\u3C78\u4963\uE768\uD740\u3FEE\u9CC2\u91F5\u82C7\u3C7E\u9F06\u2ED5\u9406\u3FD2\u612D\uA2C4\uD28D\uBC75\u2DDA\u56C6\u9F41\u3FEE\uF81E\uE2E3\u60B1\u3C87\u6601\u9417\u135C\u3FD4\u2518\u4AFA\uC97C\u3C70\uE112\uEC48\u6288\u3FEE\u7754\uF284\u6B56\uBC61\u1FDD\u75AB\u8F9A\u3FD5\uF620\uD58C\uFDC0\uBC1E\u86E5\u04F6\u2121\u3FEE\u6527\u6C12\u14C7\uBC80\u459F\u30FA\u0885\u3FD7\u4C5D\uE086\u4B19\uBC74\uC23C\uB6CC\uDB13\u3FED\u7DB3\uC610\u3C37\u3C88\uA963\uA6AE\u7DE2\u3FD8\uA610\uD3D5\u2CED\uBC67\u8D46\uCF32\u906B\u3FED\u1AC2\u1023\u57E6\u3C74\uED8A\u43A8\uEF79\u3FD9\uDBAB\u290B\uDA81\u3C66\uC93A\uD14D\u4134\u3FED\u5AF2\u95D2\uEF52\uBC84\u5CC0\u09E1\u5D10\u3FDB\u4183\uCB97\uB362\u3C65\uC773\uF43C\uED7A\u3FEC\u58AE\uB5AB\u7B6B\uBC5E\uC45E\u9931\uC66E\u3FDC\u7F8F\u59C3\u850E\u3C56\u11F5\u2134\u954B\u3FEC\u6603\u1E94\uFB76\uBC52\uF63B\u3806\u2B5D\u3FDE\u6841\u1D3C\u0D89\u3C5E\uBDB1\uF180\u38B2\u3FEC\u8D07\u757C\uE0B1\uBC76\u9ABA\uDBF8\u8BA4\u3FDF\u76B8\uC1B7\uEC1F\uBC32\u952A\uAC6F\uD7C0\u3FEB\u700A\u32AC\u25A7\uBC88\uFFEE\u9922\u7387\u3FE0\u406C\u4347\u5A01\uBC8A\u6E3E\u4519\u7283\u3FEB\u6D61\u324E\uC69F\uBC8B\u4B23\u541B\u1EB3\u3FE1\uE4F1\u69AB\uF23B\uBC8E\u0200\u5815\u090A\u3FEB\uFCCE\u300F\u26DA\uBC89\u68C8\u39AE\uC73B\u3FE1\u6600\u267F\u25DD\u3C8B\uA1A3\u290E\u9B66\u3FEA\uDAC8\uE8B6\uF630\u3C39\u12DF\u4CDD\u6D05\u3FE2\u770C\u3EF3\uDA74\uBC85\u2782\uA046\u29A7\u3FEA\uF175\u015D\u28BB\uBC71\u7035\uFCE1\u0FF7\u3FE3\u4A6F\u26F7\uFCC6\uBC6E\u8741\u47F3\uB3E0\u3FE9\u2474\u8671\u0EE2\uBC83\u50B9\u2920\uAFFA\u3FE3\u4964\uE395\u3E25\u3C7E\u63FB\u4992\u3A22\u3FE9\uDF0B\uA920\uD419\u3C83\u1DD6\u2509\u4CF3\u3FE4\uC6B3\u2CFD\u076A\u3C68\u1741\u6B15\uBC80\u3FE8\u336D\u2ED1\uC5E1\uBC82\uE5E9\uBBE3\uE6CA\u3FE4\uB327\uEDCE\uC293\u3C63\u976E\u0BFF\u3B0E\u3FE8\u3475\uF8EA\uF420\uBC76\uECA0\u348C\u7D69\u3FE5\uFBB2\u992B\u5720\uBC87\uAFAF\u226A\uB5DF\u3FE7\u0AD7\uACDF\uF537\uBC70\u2CDF\u551D\u10B7\u3FE6\u2A37\u52FF\u51B3\uBC72\uFF96\u37EF\u2D08\u3FE7\u915C\u0F1D\uD4EF\u3C80\u3BCD\u667F\uA09E\u3FE6\u6456\u13B2\uDD34\uBC8B\u3BCD\u667F\uA09E\u3FE6\u6456\u13B2\uDD34\uBC8B\uFF96\u37EF\u2D08\u3FE7\u915C\u0F1D\uD4EF\u3C80\u2CDF\u551D\u10B7\u3FE6\u2A37\u52FF\u51B3\uBC72\uAFAF\u226A\uB5DF\u3FE7\u0AD7\uACDF\uF537\uBC70\uECA0\u348C\u7D69\u3FE5\uFBB2\u992B\u5720\uBC87\u976E\u0BFF\u3B0E\u3FE8\u3475\uF8EA\uF420\uBC76\uE5E9\uBBE3\uE6CA\u3FE4\uB327\uEDCE\uC293\u3C63\u1741\u6B15\uBC80\u3FE8\u336D\u2ED1\uC5E1\uBC82\u1DD6\u2509\u4CF3\u3FE4\uC6B3\u2CFD\u076A\u3C68\u63FB\u4992\u3A22\u3FE9\uDF0B\uA920\uD419\u3C83\u50B9\u2920\uAFFA\u3FE3\u4964\uE395\u3E25\u3C7E\u8741\u47F3\uB3E0\u3FE9\u2474\u8671\u0EE2\uBC83\u7035\uFCE1\u0FF7\u3FE3\u4A6F\u26F7\uFCC6\uBC6E\u2782\uA046\u29A7\u3FEA\uF175\u015D\u28BB\uBC71\u12DF\u4CDD\u6D05\u3FE2\u770C\u3EF3\uDA74\uBC85\uA1A3\u290E\u9B66\u3FEA\uDAC8\uE8B6\uF630\u3C39\u68C8\u39AE\uC73B\u3FE1\u6600\u267F\u25DD\u3C8B\u0200\u5815\u090A\u3FEB\uFCCE\u300F\u26DA\uBC89\u4B23\u541B\u1EB3\u3FE1\uE4F1\u69AB\uF23B\uBC8E\u6E3E\u4519\u7283\u3FEB\u6D61\u324E\uC69F\uBC8B\uFFEE\u9922\u7387\u3FE0\u406C\u4347\u5A01\uBC8A\u952A\uAC6F\uD7C0\u3FEB\u700A\u32AC\u25A7\uBC88\u9ABA\uDBF8\u8BA4\u3FDF\u76B8\uC1B7\uEC1F\uBC32\uBDB1\uF180\u38B2\u3FEC\u8D07\u757C\uE0B1\uBC76\uF63B\u3806\u2B5D\u3FDE\u6841\u1D3C\u0D89\u3C5E\u11F5\u2134\u954B\u3FEC\u6603\u1E94\uFB76\uBC52\uC45E\u9931\uC66E\u3FDC\u7F8F\u59C3\u850E\u3C56\uC773\uF43C\uED7A\u3FEC\u58AE\uB5AB\u7B6B\uBC5E\u5CC0\u09E1\u5D10\u3FDB\u4183\uCB97\uB362\u3C65\uC93A\uD14D\u4134\u3FED\u5AF2\u95D2\uEF52\uBC84\uED8A\u43A8\uEF79\u3FD9\uDBAB\u290B\uDA81\u3C66\u8D46\uCF32\u906B\u3FED\u1AC2\u1023\u57E6\u3C74\uA963\uA6AE\u7DE2\u3FD8\uA610\uD3D5\u2CED\uBC67\uC23C\uB6CC\uDB13\u3FED\u7DB3\uC610\u3C37\u3C88\u459F\u30FA\u0885\u3FD7\u4C5D\uE086\u4B19\uBC74\u86E5\u04F6\u2121\u3FEE\u6527\u6C12\u14C7\uBC80\u1FDD\u75AB\u8F9A\u3FD5\uF620\uD58C\uFDC0\uBC1E\uE112\uEC48\u6288\u3FEE\u7754\uF284\u6B56\uBC61\u6601\u9417\u135C\u3FD4\u2518\u4AFA\uC97C\u3C70\u2DDA\u56C6\u9F41\u3FEE\uF81E\uE2E3\u60B1\u3C87\u9F06\u2ED5\u9406\u3FD2\u612D\uA2C4\uD28D\uBC75\u4963\uE768\uD740\u3FEE\u9CC2\u91F5\u82C7\u3C7E\uF677\u62B1\u11D2\u3FD1\uAA9A\u0AB7\u24C2\u3C78\u30D7\uFB92\u0A7E\u3FEF\u4989\uDC6B\u2C7A\u3C75\u5F1B\u7B21\u19F9\u3FCF\uA2C4\uF11D\u2DEE\uBC64\uE589\uAC64\u38F3\u3FEF\u72E6\uB51F\u7BAF\uBC7D\u4F63\u6A7E\u0B82\u3FCC\u1935\u9E52\uF143\uBC1A\u5CB0\uCFF7\u6297\u3FEF\u1FD3\u2A36\u6217\u3C75\uA60B\u3C69\uF8B8\u3FC8\u8D82\uB9FF\u6D19\uBC62\u4BA9\uFA71\u8764\u3FEF\uFCB6\u778F\uB256\u3C7A\u3FC6\u448B\uE214\u3FC5\uDAC6\u779D\u31FF\u3C65\uA517\u7F08\uA755\u3FEF\u571F\uCA13\uA0A8\uBC87\u613A\u6E8E\uC810\u3FC2\u11E0\uA89A\u3000\u3C51\u9FD3\u70E1\uC264\u3FEF\uACEE\u68EC\uEC86\u3C81\u730E\u56A9\u564E\u3FBF\uE56D\u729A\u2704\u3C4A\u2526\uA3D1\uD88D\u3FEF\u11C7\u3788\u7DF6\uBC88\uB42C\uBC29\u17A6\u3FB9\uD688\uD26E\u2718\uBC3E\u883A\uAD01\uE9CD\u3FEF\u7E35\uD0C6\u21EC\u3C65\u19F6\u92CE\uD520\u3FB2\u6B2C\uA8BF\uA088\uBC49\u6D7E\uE379\uF621\u3FEF\uAA15\u2E24\u57BC\uBC6C\uD814\uF10D\u1F65\u3FA9\u9A90\u0D56\u12BD\uBC29\uCD0D\u6084\uFD88\u3FEF\uE4CB\u4556\u354D\uBC81\u667E\uF7A3\u2155\u3F99\u0130\u091A\u1D63\uBBFB\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uCD0D\u6084\uFD88\u3FEF\uE4CB\u4556\u354D\uBC81\u667E\uF7A3\u2155\uBF99\u0130\u091A\u1D63\u3BFB\u6D7E\uE379\uF621\u3FEF\uAA15\u2E24\u57BC\uBC6C\uD814\uF10D\u1F65\uBFA9\u9A90\u0D56\u12BD\u3C29\u883A\uAD01\uE9CD\u3FEF\u7E35\uD0C6\u21EC\u3C65\u19F6\u92CE\uD520\uBFB2\u6B2C\uA8BF\uA088\u3C49\u2526\uA3D1\uD88D\u3FEF\u11C7\u3788\u7DF6\uBC88\uB42C\uBC29\u17A6\uBFB9\uD688\uD26E\u2718\u3C3E\u9FD3\u70E1\uC264\u3FEF\uACEE\u68EC\uEC86\u3C81\u730E\u56A9\u564E\uBFBF\uE56D\u729A\u2704\uBC4A\uA517\u7F08\uA755\u3FEF\u571F\uCA13\uA0A8\uBC87\u613A\u6E8E\uC810\uBFC2\u11E0\uA89A\u3000\uBC51\u4BA9\uFA71\u8764\u3FEF\uFCB6\u778F\uB256\u3C7A\u3FC6\u448B\uE214\uBFC5\uDAC6\u779D\u31FF\uBC65\u5CB0\uCFF7\u6297\u3FEF\u1FD3\u2A36\u6217\u3C75\uA60B\u3C69\uF8B8\uBFC8\u8D82\uB9FF\u6D19\u3C62\uE589\uAC64\u38F3\u3FEF\u72E6\uB51F\u7BAF\uBC7D\u4F63\u6A7E\u0B82\uBFCC\u1935\u9E52\uF143\u3C1A\u30D7\uFB92\u0A7E\u3FEF\u4989\uDC6B\u2C7A\u3C75\u5F1B\u7B21\u19F9\uBFCF\uA2C4\uF11D\u2DEE\u3C64\u4963\uE768\uD740\u3FEE\u9CC2\u91F5\u82C7\u3C7E\uF677\u62B1\u11D2\uBFD1\uAA9A\u0AB7\u24C2\uBC78\u2DDA\u56C6\u9F41\u3FEE\uF81E\uE2E3\u60B1\u3C87\u9F06\u2ED5\u9406\uBFD2\u612D\uA2C4\uD28D\u3C75\uE112\uEC48\u6288\u3FEE\u7754\uF284\u6B56\uBC61\u6601\u9417\u135C\uBFD4\u2518\u4AFA\uC97C\uBC70\u86E5\u04F6\u2121\u3FEE\u6527\u6C12\u14C7\uBC80\u1FDD\u75AB\u8F9A\uBFD5\uF620\uD58C\uFDC0\u3C1E\uC23C\uB6CC\uDB13\u3FED\u7DB3\uC610\u3C37\u3C88\u459F\u30FA\u0885\uBFD7\u4C5D\uE086\u4B19\u3C74\u8D46\uCF32\u906B\u3FED\u1AC2\u1023\u57E6\u3C74\uA963\uA6AE\u7DE2\uBFD8\uA610\uD3D5\u2CED\u3C67\uC93A\uD14D\u4134\u3FED\u5AF2\u95D2\uEF52\uBC84\uED8A\u43A8\uEF79\uBFD9\uDBAB\u290B\uDA81\uBC66\uC773\uF43C\uED7A\u3FEC\u58AE\uB5AB\u7B6B\uBC5E\u5CC0\u09E1\u5D10\uBFDB\u4183\uCB97\uB362\uBC65\u11F5\u2134\u954B\u3FEC\u6603\u1E94\uFB76\uBC52\uC45E\u9931\uC66E\uBFDC\u7F8F\u59C3\u850E\uBC56\uBDB1\uF180\u38B2\u3FEC\u8D07\u757C\uE0B1\uBC76\uF63B\u3806\u2B5D\uBFDE\u6841\u1D3C\u0D89\uBC5E\u952A\uAC6F\uD7C0\u3FEB\u700A\u32AC\u25A7\uBC88\u9ABA\uDBF8\u8BA4\uBFDF\u76B8\uC1B7\uEC1F\u3C32\u6E3E\u4519\u7283\u3FEB\u6D61\u324E\uC69F\uBC8B\uFFEE\u9922\u7387\uBFE0\u406C\u4347\u5A01\u3C8A\u0200\u5815\u090A\u3FEB\uFCCE\u300F\u26DA\uBC89\u4B23\u541B\u1EB3\uBFE1\uE4F1\u69AB\uF23B\u3C8E\uA1A3\u290E\u9B66\u3FEA\uDAC8\uE8B6\uF630\u3C39\u68C8\u39AE\uC73B\uBFE1\u6600\u267F\u25DD\uBC8B\u2782\uA046\u29A7\u3FEA\uF175\u015D\u28BB\uBC71\u12DF\u4CDD\u6D05\uBFE2\u770C\u3EF3\uDA74\u3C85\u8741\u47F3\uB3E0\u3FE9\u2474\u8671\u0EE2\uBC83\u7035\uFCE1\u0FF7\uBFE3\u4A6F\u26F7\uFCC6\u3C6E\u63FB\u4992\u3A22\u3FE9\uDF0B\uA920\uD419\u3C83\u50B9\u2920\uAFFA\uBFE3\u4964\uE395\u3E25\uBC7E\u1741\u6B15\uBC80\u3FE8\u336D\u2ED1\uC5E1\uBC82\u1DD6\u2509\u4CF3\uBFE4\uC6B3\u2CFD\u076A\uBC68\u976E\u0BFF\u3B0E\u3FE8\u3475\uF8EA\uF420\uBC76\uE5E9\uBBE3\uE6CA\uBFE4\uB327\uEDCE\uC293\uBC63\uAFAF\u226A\uB5DF\u3FE7\u0AD7\uACDF\uF537\uBC70\uECA0\u348C\u7D69\uBFE5\uFBB2\u992B\u5720\u3C87\uFF96\u37EF\u2D08\u3FE7\u915C\u0F1D\uD4EF\u3C80\u2CDF\u551D\u10B7\uBFE6\u2A37\u52FF\u51B3\u3C72\u3BCD\u667F\uA09E\u3FE6\u6456\u13B2\uDD34\uBC8B\u3BCD\u667F\uA09E\uBFE6\u6456\u13B2\uDD34\u3C8B\u2CDF\u551D\u10B7\u3FE6\u2A37\u52FF\u51B3\uBC72\uFF96\u37EF\u2D08\uBFE7\u915C\u0F1D\uD4EF\uBC80\uECA0\u348C\u7D69\u3FE5\uFBB2\u992B\u5720\uBC87\uAFAF\u226A\uB5DF\uBFE7\u0AD7\uACDF\uF537\u3C70\uE5E9\uBBE3\uE6CA\u3FE4\uB327\uEDCE\uC293\u3C63\u976E\u0BFF\u3B0E\uBFE8\u3475\uF8EA\uF420\u3C76\u1DD6\u2509\u4CF3\u3FE4\uC6B3\u2CFD\u076A\u3C68\u1741\u6B15\uBC80\uBFE8\u336D\u2ED1\uC5E1\u3C82\u50B9\u2920\uAFFA\u3FE3\u4964\uE395\u3E25\u3C7E\u63FB\u4992\u3A22\uBFE9\uDF0B\uA920\uD419\uBC83\u7035\uFCE1\u0FF7\u3FE3\u4A6F\u26F7\uFCC6\uBC6E\u8741\u47F3\uB3E0\uBFE9\u2474\u8671\u0EE2\u3C83\u12DF\u4CDD\u6D05\u3FE2\u770C\u3EF3\uDA74\uBC85\u2782\uA046\u29A7\uBFEA\uF175\u015D\u28BB\u3C71\u68C8\u39AE\uC73B\u3FE1\u6600\u267F\u25DD\u3C8B\uA1A3\u290E\u9B66\uBFEA\uDAC8\uE8B6\uF630\uBC39\u4B23\u541B\u1EB3\u3FE1\uE4F1\u69AB\uF23B\uBC8E\u0200\u5815\u090A\uBFEB\uFCCE\u300F\u26DA\u3C89\uFFEE\u9922\u7387\u3FE0\u406C\u4347\u5A01\uBC8A\u6E3E\u4519\u7283\uBFEB\u6D61\u324E\uC69F\u3C8B\u9ABA\uDBF8\u8BA4\u3FDF\u76B8\uC1B7\uEC1F\uBC32\u952A\uAC6F\uD7C0\uBFEB\u700A\u32AC\u25A7\u3C88\uF63B\u3806\u2B5D\u3FDE\u6841\u1D3C\u0D89\u3C5E\uBDB1\uF180\u38B2\uBFEC\u8D07\u757C\uE0B1\u3C76\uC45E\u9931\uC66E\u3FDC\u7F8F\u59C3\u850E\u3C56\u11F5\u2134\u954B\uBFEC\u6603\u1E94\uFB76\u3C52\u5CC0\u09E1\u5D10\u3FDB\u4183\uCB97\uB362\u3C65\uC773\uF43C\uED7A\uBFEC\u58AE\uB5AB\u7B6B\u3C5E\uED8A\u43A8\uEF79\u3FD9\uDBAB\u290B\uDA81\u3C66\uC93A\uD14D\u4134\uBFED\u5AF2\u95D2\uEF52\u3C84\uA963\uA6AE\u7DE2\u3FD8\uA610\uD3D5\u2CED\uBC67\u8D46\uCF32\u906B\uBFED\u1AC2\u1023\u57E6\uBC74\u459F\u30FA\u0885\u3FD7\u4C5D\uE086\u4B19\uBC74\uC23C\uB6CC\uDB13\uBFED\u7DB3\uC610\u3C37\uBC88\u1FDD\u75AB\u8F9A\u3FD5\uF620\uD58C\uFDC0\uBC1E\u86E5\u04F6\u2121\uBFEE\u6527\u6C12\u14C7\u3C80\u6601\u9417\u135C\u3FD4\u2518\u4AFA\uC97C\u3C70\uE112\uEC48\u6288\uBFEE\u7754\uF284\u6B56\u3C61\u9F06\u2ED5\u9406\u3FD2\u612D\uA2C4\uD28D\uBC75\u2DDA\u56C6\u9F41\uBFEE\uF81E\uE2E3\u60B1\uBC87\uF677\u62B1\u11D2\u3FD1\uAA9A\u0AB7\u24C2\u3C78\u4963\uE768\uD740\uBFEE\u9CC2\u91F5\u82C7\uBC7E\u5F1B\u7B21\u19F9\u3FCF\uA2C4\uF11D\u2DEE\uBC64\u30D7\uFB92\u0A7E\uBFEF\u4989\uDC6B\u2C7A\uBC75\u4F63\u6A7E\u0B82\u3FCC\u1935\u9E52\uF143\uBC1A\uE589\uAC64\u38F3\uBFEF\u72E6\uB51F\u7BAF\u3C7D\uA60B\u3C69\uF8B8\u3FC8\u8D82\uB9FF\u6D19\uBC62\u5CB0\uCFF7\u6297\uBFEF\u1FD3\u2A36\u6217\uBC75\u3FC6\u448B\uE214\u3FC5\uDAC6\u779D\u31FF\u3C65\u4BA9\uFA71\u8764\uBFEF\uFCB6\u778F\uB256\uBC7A\u613A\u6E8E\uC810\u3FC2\u11E0\uA89A\u3000\u3C51\uA517\u7F08\uA755\uBFEF\u571F\uCA13\uA0A8\u3C87\u730E\u56A9\u564E\u3FBF\uE56D\u729A\u2704\u3C4A\u9FD3\u70E1\uC264\uBFEF\uACEE\u68EC\uEC86\uBC81\uB42C\uBC29\u17A6\u3FB9\uD688\uD26E\u2718\uBC3E\u2526\uA3D1\uD88D\uBFEF\u11C7\u3788\u7DF6\u3C88\u19F6\u92CE\uD520\u3FB2\u6B2C\uA8BF\uA088\uBC49\u883A\uAD01\uE9CD\uBFEF\u7E35\uD0C6\u21EC\uBC65\uD814\uF10D\u1F65\u3FA9\u9A90\u0D56\u12BD\uBC29\u6D7E\uE379\uF621\uBFEF\uAA15\u2E24\u57BC\u3C6C\u667E\uF7A3\u2155\u3F99\u0130\u091A\u1D63\uBBFB\uCD0D\u6084\uFD88\uBFEF\uE4CB\u4556\u354D\u3C81"), 4); /* double U1[128][4]: 512 values */

        /* for each j, 0 <= j < 128, U2[j] contains sh, sl, ch, cl where
           sh+sl is a double-double approximation of sin(j*pi/2^14) and
           ch+cl is a double-double approximation of cos(j*pi/2^14).
           Generated by U2() from sin.sage */
        static DoubleRows U2 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\uB57C\u51AE\u21FB\u3F29\uC435\u4916\u6E1D\uBBCA\u619C\uF621\uFFFF\u3FEF\u8FE6\uBBBD\u507D\uBC87\u4EA6\u49EE\u21FB\u3F39\u453E\u744A\u894D\u3BDE\u8675\uD885\uFFFF\u3FEF\u8EAB\u5474\u9F0E\uBC87\u3A75\u6DC2\uD97C\u3F42\u3849\u2725\uC277\uBBD1\u6E9D\uA72C\uFFFF\u3FEF\u5C29\u2A0E\uFA0E\u3C7F\uB360\u2AEC\u21FB\u3F49\u6B4C\u7E56\u7615\u3BE8\u1A34\u6216\uFFFF\u3FEF\uB9C4\uB1F9\u36DC\uBC61\u5EBA\uD896\u6A79\u3F4F\uA396\u1670\u2A95\uBBEA\u8963\u0942\uFFFF\u3FEF\uC0B0\uFBA9\uF505\u3C82\u8497\u396F\uD97C\u3F52\u0FB1\uCC3D\u5CB4\uBBD4\uBC62\u9CB1\uFFFE\u3FEF\u8EC9\uA347\uFE9F\u3C70\u3FBB\u7AF3\uFDBB\u3F55\u101D\uA5D5\u0C37\u3BEC\uB373\u1C63\uFFFE\u3FEF\u7E56\u55E8\u50F1\u3C8A\u472E\uAEE6\u21FA\u3F59\u9DF8\u284A\uE52E\uBBFE\u6EE6\u8858\uFFFD\u3FEF\uAE5B\uF173\uAF64\u3C81\u815A\uD358\u4639\u3F5C\u4DCC\uE86B\uFFA0\u3BA0\uEF16\uE08F\uFFFC\u3FEF\uBF59\u0A03\u2E42\u3C59\uD4B6\uE659\u6A78\u3F5F\uAC80\uB355\uB8A9\u3BFC\u346A\u250A\uFFFC\u3FEF\u0C58\u0228\u099C\u3C7D\u13E2\uF2FD\u475B\u3F61\u97CC\uED97\uAE6D\uBC04\u3F56\u55C7\uFFFB\u3FEF\u963A\u1596\uE2AE\u3C8E\uB087\u6824\uD97B\u3F62\uF97F\u9DD4\uDAE6\uBC09\u105B\u72C7\uFFFA\u3FEF\u2371\u4A45\u64EC\uBC85\uB397\uD1AB\u6B9A\u3F64\u9DC6\u950E\uC1B1\uBBFA\uA803\u7C09\uFFF9\u3FEF\u58F1\u9918\u61EC\uBC79\u1066\u2E9A\uFDBA\u3F65\uA608\uABAA\u1ED8\u3BFF\u06E7\u718F\uFFF8\u3FEF\uFC9A\u8EE3\u9393\u3C67\uBA51\u7DF7\u8FD9\u3F67\uA856\u0C9B\uF258\uBC02\u2DAC\u5357\uFFF7\u3FEF\u3227\u689B\uDF4D\uBC65\uA4BA\uBECC\u21F8\u3F69\uB5B2\u7BCA\uBA40\u3C02\u1D02\u2162\uFFF6\u3FEF\u2813\uEBC8\uACFC\uBC76\uC310\uF020\uB417\u3F6A\u781A\u9AE3\uFB6C\u3BE7\uD5A6\uDBAF\uFFF4\u3FEF\uBC3F\uE84E\u017D\uBC8D\u08C9\u10FC\u4637\u3F6C\u01CF\uBEF8\u621B\uBBFF\u5860\u8240\uFFF3\u3FEF\u34E0\u83D8\u9493\uBC2F\u6965\u2066\uD856\u3F6D\u345A\uECD8\uA1A4\u3BE5\uA606\u1513\uFFF2\u3FEF\u31CF\u39CC\uE48B\u3C7E\uD871\u1D67\u6A75\u3F6F\uFF59\uF183\u6BDE\uBC06\uBF7A\u9429\uFFF0\u3FEF\u3A63\uDED1\uABD3\uBC8C\u24C1\u0384\u7E4A\u3F70\uBEC7\u6ED9\uE688\u3C07\uA5A7\uFF82\uFFEE\u3FEF\uE273\uCF23\uEFC1\u3C86\uD81F\u6E27\u4759\u3F71\u714A\uEDBA\uBFE9\uBC1B\u5989\u571E\uFFED\u3FEF\u03CF\uE155\u51C0\u3C81\u0028\uCE23\u1068\u3F72\u798D\uCA79\uCE44\u3C06\uDC25\u9AFC\uFFEB\u3FEF\u6B9F\uF945\u2C5A\u3C63\u96BC\u22F9\uD978\u3F72\uAA3E\u5ED6\uE5A1\u3C13\u2E8D\uCB1E\uFFE9\u3FEF\uD601\u663F\u0F44\uBC81\u95C0\u6C2F\uA287\u3F73\u6F7E\u05A3\u3F58\u3C00\u51DE\uE782\uFFE7\u3FEF\u800C\u34C8\u9B88\u3C88\uF720\uA948\u6B96\u3F74\u87DA\u884C\uFBFF\uBBE3\u4744\uF029\uFFE5\u3FEF\u55FC\uBDC8\uE809\u3C85\uB4D0\uD9C9\u34A5\u3F75\u3BF5\u3B3F\u653D\uBC18\u0FF5\uE513\uFFE3\u3FEF\uA2D6\u3D6C\uD94F\u3C68\uC8CB\uFD35\uFDB4\u3F75\uB437\u73E9\uB73D\uBC14\uAD33\uC63F\uFFE1\u3FEF\u2C47\u8EB0\u29D0\u3C84\u2D15\u1311\uC6C4\u3F76\uB2A8\u3985\u6691\uBC0C\u204E\u93AF\uFFDF\u3FEF\u9483\u2D9F\uADE2\uBC74\uDBBA\u1ADF\u8FD3\u3F77\u893D\uBEE2\u3BF7\uBBF0\u6AA0\u4D61\uFFDD\u3FEF\u8595\u0E8C\u2271\uBC84\uCECF\u1425\u58E2\u3F78\u1C3C\uEFB3\uAF2B\uBC05\u8D90\uF356\uFFDA\u3FEF\u22AC\uDC3A\u9C62\u3C59\u0071\uFE67\u21F0\u3F79\u7A9B\uFE6B\uB967\u3BFA\u8A92\u858E\uFFD8\u3FEF\uBCF7\u1883\u59C7\u3C83\u6AC8\uD927\uEAFF\u3F79\uAFC7\uE5CC\u58E4\uBC15\u6326\u0409\uFFD6\u3FEF\uF436\uD1C1\uD6BD\uBC37\u0803\uA3EB\uB40E\u3F7A\uF257\u8E15\uFE2A\uBBC7\u18D7\u6EC7\uFFD3\u3FEF\uA7E4\uFCFB\uC59F\uBC75\uD25D\u5E35\u7D1D\u3F7B\u2CD7\u7F19\uCFE6\u3C19\uAD3D\uC5C7\uFFD0\u3FEF\u21E9\u906D\u9D99\uBC81\uC41B\u078B\u462C\u3F7C\uDA3C\u9A6A\uF6DB\u3C19\u21FC\u090B\uFFCE\u3FEF\uE5EF\u38F7\u3891\uBC80\uD78C\u9F70\u0F3A\u3F7D\u2DF4\u8B73\u08E4\uBBEA\u78C4\u3891\uFFCB\u3FEF\uD578\u1FE7\u883B\u3C72\u0709\u2569\uD849\u3F7D\uD6DA\u939B\u441C\uBC10\uB352\u545A\uFFC8\u3FEF\u984B\uC68F\u1157\u3C86\u4CF7\u98F8\uA157\u3F7E\uC595\u0FE0\uD41D\uBC1B\uD36F\u5C66\uFFC5\u3FEF\u9CD6\u6FCF\uB98D\uBC5A\uA3C6\uF9A2\u6A65\u3F7F\uF3AE\u8783\uE8C4\uBC1D\uDAEF\u50B5\uFFC2\u3FEF\u81CD\u6570\u3B48\uBC81\u02F9\u2376\u19BA\u3F80\u927D\u7145\u479C\uBC22\uCBB3\u3147\uFFBF\u3FEF\u6E21\uC121\uA078\uBC86\u3701\u402C\u7E41\u3F80\u4D27\uA2A0\u3E58\uBBC9\uA7A8\uFE1C\uFFBB\u3FEF\uCFAE\u2E41\u98B8\uBC76\uEB46\u52B5\uE2C8\u3F80\uC41D\u5E4E\uB849\uBC29\u70C8\uB734\uFFB8\u3FEF\u6442\uBE39\uC4E4\uBC8B\u1D17\u5AD5\u474F\u3F81\u330D\u50F9\u0FB8\uBC1A\u2917\u5C8F\uFFB5\u3FEF\uEB51\u0576\uAF54\u3C86\uC9CB\u584B\uABD6\u3F81\u70CC\u7D96\u1B92\u3C22\uD2A9\uEE2C\uFFB1\u3FEF\u5F1D\u959A\uEE83\uBC73\uEEC0\u4ADB\u105D\u3F82\uDCF7\u5742\uE6ED\u3C24\u6F9A\u6C0D\uFFAE\u3FEF\uB720\u2CB5\u02FD\uBC71\u895A\u3247\u74E4\u3F82\u34EA\u5394\u6CA3\uBC04\u0214\uD631\uFFAA\u3FEF\u759A\u443A\u8629\u3C8B\u9703\u0E50\uD96B\u3F82\u2DC9\u1FF5\uE913\uBC01\u8C4F\u2C97\uFFA7\u3FEF\u8F91\u0032\u2CB0\uBC82\u152D\uDEB9\u3DF1\u3F83\uF892\u35DB\u5FB9\u3C1F\u108B\u6F41\uFFA3\u3FEF\u05C6\u8299\u5D1C\u3C65\u0152\uA343\uA278\u3F83\u5518\u8285\uC26D\uBC02\u9118\u9E2D\uFF9F\u3FEF\u95E0\u0F34\u02F9\u3C61\u58F1\u5BB0\u06FF\u3F84\uD327\uF4BC\uE66F\u3C26\u1050\uB95D\uFF9B\u3FEF\u5F83\u0DB0\uFB68\u3C87\u1993\u07C3\u6B86\u3F84\uCED6\uC2A2\u1D1A\u3C29\u909B\uC0CF\uFF97\u3FEF\uCF02\u1F88\u418B\uBC6B\u40C8\uA73D\uD00C\u3F84\uDBD1\u69C8\uAE74\uBC2F\u146B\uB485\uFF93\u3FEF\uB373\u406F\u3E02\uBC84\uCC25\u39E0\u3493\u3F85\u8F27\uEA8E\uC016\uBBFE\u9E3F\u947D\uFF8F\u3FEF\uE75C\u02EB\uCEFD\uBC42\uB94B\uBF6F\u9919\u3F85\u1E18\u61E5\uCA72\uBC11\u30A3\u60B9\uFF8B\u3FEF\uAB90\u1FDC\u7DBE\u3C79\u05E1\u37AC\uFDA0\u3F85\u74EE\uF4B5\uF59B\uBC2F\uCE2F\u1937\uFF87\u3FEF\uBE32\u49F0\u8DAE\uBC63\uAF95\uA257\u6226\u3F86\uAFC8\u66DF\uCD7A\u3C23\u7986\uBDF9\uFF82\u3FEF\u3E3B\uE291\u07B1\uBC65\uB421\uFF34\uC6AC\u3F86\u7197\u8BBE\u0379\u3C0B\u3558\u4EFE\uFF7E\u3FEF\u3A16\u5D87\uBE42\u3C6E\u1144\u4E05\u2B33\u3F87\uEF35\uF425\uAF2D\u3C1C\u0462\uCC46\uFF79\u3FEF\uB92A\u4412\uC8D9\uBC86\uC4C8\u8E8A\u8FB9\u3F87\uF3A5\u2816\u5520\uBC25\uE96B\u35D0\uFF75\u3FEF\u299B\uFF41\u5727\uBC7C\uCC7D\uC087\uF43F\u3F87\uD253\u3A85\u0A2A\u3C20\uE748\u8B9E\uFF70\u3FEF\uE85A\u5CEF\uFF8F\uBC37\u2640\uE3BE\u58C5\u3F88\u92D8\u1051\uE9C7\uBC1E\u00DA\uCDB0\uFF6B\u3FEF\uCD16\uE4F5\u5348\uBC66\uCFF3\uF7EF\uBD4B\u3F88\u6109\u846E\u6640\u3C06\u390D\uFC04\uFF66\u3FEF\u756C\u04F2\u7F57\u3C87\uC784\uFCDE\u21D1\u3F89\u6D9D\uBE83\u878E\u3C29\u92DB\u169B\uFF62\u3FEF\uBD0D\uC81F\uDDA3\u3C85\u0AEA\uF24D\u8657\u3F89\u06D2\u1D18\u1D4D\u3C21\u1149\u1D76\uFF5D\u3FEF\u2875\uF31E\u7B86\u3C0E\u9825\uD7FC\uEADD\u3F89\u3669\uADFD\uADB5\uBC15\uB768\u1093\uFF58\u3FEF\uAE4C\u9513\uEEEE\uBC83\u6D3E\uADAF\u4F63\u3F8A\u26DC\u8DD7\u838D\uBBFF\u8855\uEFF4\uFF52\u3FEF\uDE3F\u2E82\u1453\uBC65\u8849\u7327\uB3E9\u3F8A\u353C\u5A18\u5B14\u3C23\u873A\uBB98\uFF4D\u3FEF\u2252\u3DC9\u5766\u3C88\uE765\u2826\u186F\u3F8B\uE88C\u2921\uB3B3\uBC26\uB74E\u737F\uFF48\u3FEF\u81E7\u0C16\u462B\uBC5D\u88B8\uCC6F\u7CF4\u3F8B\u5330\u4623\u2C6A\uBC13\u1BD2\u17AA\uFF43\u3FEF\uB637\u9355\uA003\uBC86\u6A75\u5FC3\uE17A\u3F8B\uFC51\u48ED\u4045\u3C0C\uB814\uA817\uFF3D\u3FEF\u30C0\uE147\uB464\uBC82\u8AD9\uE1E4\u45FF\u3F8C\u2E79\u4BD3\u060E\u3C04\u8F6F\u24C8\uFF38\u3FEF\u6980\uF3FE\uD820\uBC8E\uE82B\u5294\uAA85\u3F8C\u34DE\uA798\uCA8F\u3BDE\uA549\u8DBC\uFF32\u3FEF\uDC1C\uF321\uCA1A\uBC86\u80BD\uB196\u0F0A\u3F8D\u4102\u2F8A\u9C61\uBBFE\uFD15\uE2F3\uFF2C\u3FEF\u122F\u8BDB\u2CCF\uBC76\u52EC\uFEAB\u738F\u3F8D\u7C8C\uC525\u110B\uBC1C\u9A52\u246E\uFF27\u3FEF\uF55F\u46F3\u6D63\uBC41\u5D20\u3995\uD815\u3F8D\u7F01\u880C\uAF6D\uBC2E\u808B\u522C\uFF21\u3FEF\uAF6E\u2D2E\u190E\u3C7A\u9DCB\u6216\u3C9A\u3F8E\u5E32\u33E3\u6663\u3C26\uB358\u6C2D\uFF1B\u3FEF\u833C\uA9AD\u4664\uBC7F\u136E\u77F1\uA11F\u3F8E\uACB8\u506A\uA617\uBC17\u365B\u7272\uFF15\u3FEF\u4760\u4386\u4EF6\u3C64\uBC91\u7AE6\u05A4\u3F8F\uBE66\uB936\u935B\uBBF0\u0D45\u64FA\uFF0F\u3FEF\u8D2D\uB9BB\uC9AC\uBC7A\u97CB\u6AB9\u6A29\u3F8F\u7033\uD8FE\u2943\uBC2F\u3BD1\u43C5\uFF09\u3FEF\uD158\uF361\u7399\uBC84\uA3BC\u472B\uCEAE\u3F8F\u3960\u1804\uA08B\uBBF3\uC5C7\u0ED3\uFF03\u3FEF\u47E8\u1DC0\u504B\uBC82\u6F89\u87FF\u1999\u3F90\u2556\uEF2E\uDACC\u3C38\uAEFB\uC625\uFEFC\u3FEF\u1603\uD6AF\uBB0D\u3C4F\uA444\uE27A\u4BDB\u3F90\u956D\u06C6\uC87A\u3C30\uFB4E\u69BA\uFEF6\u3FEF\u177B\u5318\u5A4E\uBC5B\u6F72\u32E8\u7E1E\u3F90\u0463\u5DDE\u4014\uBC3F\uAEAC\uF993\uFEEF\u3FEF\u163B\u34BE\u9DB3\uBC59\uD07A\u7929\uB060\u3F90\u54E7\u780D\u989B\u3C2F\uCD0E\u75AF\uFEE9\u3FEF\u0ECD\uB932\uDF82\uBC82\uC6CE\uB51F\uE2A2\u3F90\u212F\u8AAA\uCA11\uBC22\u5A78\uDE0F\uFEE2\u3FEF\uC1B0\u17AC\uDAA2\u3C59\u51E2\uE6AB\u14E4\u3F91\uFFC5\uD5E0\u0D53\u3C11\u5AFC\u32B2\uFEDC\u3FEF\u4487\u7B0D\uB89D\uBBFB\u7133\u0DAD\u4727\u3F91\u1800\u00E0\u769E\u3C08\uD2B7\u7398\uFED5\u3FEF\u4CF3\uB638\uBB0D\uBC80\u2443\u2A07\u7969\u3F91\uFE27\u77F2\u40C9\u3C3D\uC5D2\uA0C2\uFECE\u3FEF\uCB4F\u10E4\uA22A\uBC87\u6A9D\u3B99\uABAB\u3F91\u91D3\uEF23\u21A2\uBC3E\u3882\uBA30\uFEC7\u3FEF\u0E1A\uC710\u209E\u3C7B\u43CE\u4245\uDDED\u3F91\uA70B\u3D03\uECDB\u3C22\u2F0A\uBFE1\uFEC0\u3FEF\u90ED\u3B40\uB148\u3C78\uAF6F\u3DEB\u102F\u3F92\u10EA\uA37E\u5A1E\uBC14\uADB7\uB1D5\uFEB9\u3FEF\u4370\u3C2F\u5B36\u3C8D\uAD1C\u2E6D\u4271\u3F92\uD1B9\u8CE1\u317D\u3C30\uB8E4\u900D\uFEB2\u3FEF\u1D60\u6630\u8F6A\u3C61\u3C7A\u13AC\u74B3\u3F92\u7E7E\u9ACF\u29E4\u3C3B\u54F6\u5A89\uFEAB\u3FEF\uEBFA\uFE4C\u652C\u3C80\u5D35\uED88\uA6F4\u3F92\u9966\u3D8F\uA8A1\uBC35\u8660\u1148\uFEA4\u3FEF\u69F9\u735C\u77E2\u3C8B\u0EFD\uBBE3\uD936\u3F92\u1D64\uEE37\u5F91\u3C2B\u51A1\uB44B\uFE9C\u3FEF\u6670\u66DF\uB433\u3C75\u518D\u7E9D\u0B78\u3F93\uF42A\u940D\u620C\u3C3B\uBB43\u4391\uFE95\u3FEF\uEF1A\u77BE\uDD53\u3C7D\u24A6\u3598\u3DBA\u3F93\u32A8\u0B5F\uC402\uBC26\uC7DE\uBF1B\uFE8D\u3FEF\uBCD0\u831C\uC391\uBC8C\u880E\uE0B4\u6FFB\u3F93\uE07B\u26F4\uB880\u3C24\u7C13\u26E9\uFE86\u3FEF\uCAF7\u525F\uDB27\u3C7C\u7B96\u7FD3\uA23D\u3F93\uA5D5\u49A0\uD9E8\uBC3D\uDC94\u7AFA\uFE7E\u3FEF\uB02C\u5B06\uB122\uBC8D\uFF12\u12D5\uD47F\u3F93\u5DD4\uEAB2\uDD51\u3C3A\uEE1A\uBB4F\uFE76\u3FEF\u89C6\uAE9E\uC43D\uBC60\u1263\u999D\u06C0\u3F94\uDDCF\uEEA1\uF7CB\uBC2C\uB56E\uE7E8\uFE6E\u3FEF\uB7BC\u48A7\uECAC\u3C57\uB56C\u1409\u3902\u3F94\u7AE2\uC74C\u1352\u3C18\u3764\u00C5\uFE67\u3FEF\uFD49\u302A\uF502\uBC84\uE81B\u81FC\u6B43\u3F94\u5BE3\u9FB6\uF9F8\u3C3F\u78DB\u05E5\uFE5F\u3FEF\uCC13\u469E\u71F7\uBC7B\uAA66\uE357\u9D84\u3F94\u6698\u73E3\u1433\uBC29\u7EC0\uF749\uFE56\u3FEF\u0B30\uA8D4\uDF92\uBC8D\uFC48\u37FA\uCFC6\u3F94\uD5BA\uBB15\u3541\uBC3A\u4E0A\uD4F1\uFE4E\u3FEF\u0BA1\u8B2F\u4847\u3C7E\uDDC5\u7FC7\u0207\u3F95\u7D96\uA834\u5236\u3C32\uEBBF\u9EDC\uFE46\u3FEF\uBC53\u57D6\uFC75\u3C88\u4EEB\uBA9F\u3448\u3F95\uC695\uE30E\u6ADD\u3C2E\u5CF0\u550C\uFE3E\u3FEF\u192E\uAE72\u8FB3\uBC85\u4FCE\uE862\u6689\u3F95\uE5B3\u2D3E\u967A\uBC2B\uA6B8\uF77F\uFE35\u3FEF\u429A\uB121\u7661\uBC6A\uE089\u08F1\u98CB\u3F95\u16B4\u34C2\u6F9C\u3C35\uCE41\u8636\uFE2D\u3FEF\uB5A4\u168A\u4243\u3C6B\u0142\u1C2F\uCB0C\u3F95\u436C\uAC4D\u2C42\u3C3C\uD8C0\u0131\uFE25\u3FEF\u89D3\u9D57\uD2D0\u3C8E\uB226\u21FA\uFD4D\u3F95\u851C\u1C37\uC0A9\uBC20\uCB77\u6870\uFE1C\u3FEF\u323E\u4768\u9AA1\u3C88\uF369\u1A35\u2F8E\u3F96\u133F\u3E20\u4AB9\uBC34\uABB3\uBBF3\uFE13\u3FEF\u9B1D\uEE28\u721E\u3C86\uC548\u04C1\u61CF\u3F96\uFF57\u7CE6\uD6CC\u3C33\u7ECE\uFBBA\uFE0A\u3FEF\u4044\u8146\uECD9\u3C66\u280B\uE17F\u940F\u3F96\uC420\u988C\u4BF8\uBC38\u4A2D\u27C5\uFE02\u3FEF\u13E2\uD70E\uEED1\u3C8E\u1BFE\uB04F\uC650\u3F96\uFA0C\u2471\u3E38\u3BA5\u1344\u4014\uFDF9\u3FEF\u2DAC\u248C\u63FC\uBC8A\uA179\u7112\uF891\u3F96\u9445\uAD6E\u6DE0\u3C3B\uDF8F\u44A6\uFDF0\u3FEF\uD8B1\uB498\u98CF\uBC87\uB8DD\u23AA\u2AD2\u3F97\u3B4A\u0AD1\uF17A\uBC3C\uB499\u357D\uFDE7\u3FEF\uFF5A\uDEB3\u9337\u3C40\u6290\uC7F8\u5D12\u3F97\u5AAE\u7349\u7D84\uBC30\u97F9\u1298\uFDDE\u3FEF\uDB6B\u86DE\u4E87\u3C84\u9F04\u5DDC\u8F53\u3F97\uAA97\uD9B1\u194A\u3C2B\u8F52\uDBF7\uFDD4\u3FEF\u323D\u9A26\u1667\u3C82\u6EB4\uE538\uC193\u3F97\u60E7\u8C28\u2511\u3C07\uA053\u919A\uFDCB\u3FEF\uE6F6\uE37A\u5C1C\uBC75\uD222\u5DEC\uF3D4\u3F97\u809D\uFE80\uFE8C\u3C32\uD0B6\u3381\uFDC2\u3FEF\u3FED\uF960\u0D15\u3C60\uC9DB\uC7DA\u2614\u3F98\u18C6\u11AC\u95F0\u3C0E\u2643\uC1AD\uFDB8\u3FEF\uA0CB\u1744\u7947\u3C7E\u5674\u22E3\u5855\u3F98\u94C1\u6C58\u5A76\uBC3D\uA6CE\u3C1C\uFDAF\u3FEF\uA422\u834F\uC0F0\uBC79\u788A\u6EE7\u8A95\u3F98\uF726\uD12F\u9DFB\u3C21\u5835\uA2D0\uFDA5\u3FEF\u8E25\u05FF\uDBC4\u3C86\u30C7\uABC8\uBCD5\u3F98\uA311\u9F14\u7D60\uBC3F\u4066\uF5C8\uFD9B\u3FEF\u828D\uA6CE\u5167\uBC83\u7FDA\uD966\uEF15\u3F98\u2A70\u9BA8\u68DC\uBC36\u6557\u3504\uFD92\u3FEF\u6FB2\u1661\u3C6E\uBC7C"), 4); /* double U2[128][4]: 512 values */

        const double pih = -0.00019174759848570515;
        const double pil = -7.474650873702107e-21;

        // argument reduction for accurate path
        // return k and r such that
        // x/(2pi) mod 1 = k/2^13 + r/2^128 + eps with |r/2^128| <= 2^-14
        // and 0 <= eps < 2^-128 + 2^-139 < 2^-127.999
        // neg=0 if r >= 0, neg=1 if r < 0
        static ulong
        reduce_large_acc (out UInt128 r, out int neg, double x)
        {
          b64u64_u t = new() { f = x};
          int e = (int)((t.u >> 52) & 0x7ff); /* 1054 <= e <= 2046 */
          ulong m = (1UL << 52) | (t.u & 0xfffffffffffffUL);
          // x = m * 2^(e-1075)
          /* _T[j] corresponds to _T[j]/2^(64*j) thus _T[j]*x corresponds to
             m*_T[j]*2^(e-1075-64*j). To get a non-zero fractional value,
             we need e-1075-64*j < 0, thus 64*j > e-1075 or 64*j >= e-1074.0 */
          int i = -1 + (e - 947) / 64; // i = ceil((e-1074)/64), 0 <= i <= 16
          int f = (e - 1011) & 0x3f;
          // shift the table entries
          ulong V0 = (i >= 0) ? _T[i] : 0, V1 = _T[i+1], V2 = _T[i+2];
          if (f != 0) {
            V0 = (V0 << f) | (V1 >> (64-f));
            V1 = (V1 << f) | (V2 >> (64-f));
            V2 = (V2 << f) | (_T[i+3] >> (64-f));
          }
          /* m*V0 contributes to 64 bits to the fractional part of x/(2pi),
             from weight 2^-1 to 2^-64,
             m*V1 contributes to 53+64 bits from weight 2^-12 to 2^-128,
             m*V2 contributes to 53+64 bits from weight 2^-76 to 2^-192,
             the ignored part m*(V3+V4+...) contributes to less than 2^-139 */
          UInt128 u = (UInt128) V1 | (((UInt128) V0) << 64);
          u = (UInt128) m * u;
          UInt128 v = (UInt128) m * (UInt128) V2;
          u += v >> 64; // add contribution of m*V2 from 2^-76 to 2^-128
          // the ignored part of v contributes to less than 2^-128
          ulong k = (ulong)(u >> (128-13));
          UInt128 mask = U128(0xffffffffffffffffUL, 0x7ffffffffffffUL);
          u &= mask; // ignore leading 13 bits
          // round k to nearest to have |r/2^128| < 2^-14
          neg = (int)(u >> 114);
          if (neg != 0) { // add 1 to k and subtract 1/2^13 to r
            k = (k+1) & ((1UL<<13)-1);
            u = mask + 1 - u;
          }
          // now store u in r
          r = u;
          return k;
        }

        /* For 0 <= i <= 32, S1u[i] contains a 128-bit uinteger m
           such that m/2^128 approximates sin(pi*i/2^6) to nearest.
           The entry for i=32 is capped to 2^128-1.0
           Generated by computeS1u() from sin.sage (truncated to first 33 entries). */
        static UInt128Table S1u => new UInt128Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC517\uB2B7\u7954\u76A1\u09F3\u86EC\uB2F8\u0C8F\uEE71\u2977\u2D91\uD8E7\u2BE1\u29B4\uA6BC\u1917\uF080\u4781\uA268\uC002\u7444\u1CC2\u20DD\u2590\u3614\u93F3\u3003\u9732\u156C\uD34C\u7078\u31F1\u9663\uE9DC\u7712\u9088\u355E\u42BE\uF2F6\u3E33\uFBAA\uED35\uD3B9\uD725\u16A2\u567C\u18BB\u4A50\uFC1F\uC277\uCA9C\u408F\u73F8\uAC7F\u69D6\u563E\uEE1C\uCF7E\u6152\u9891\u8B46\uBAA5\u8A9A\u61F7\u1818\u0C17\u5CBA\u9B16\u00AD\u8573\u4027\u6D74\u878F\uA105\u74F1\u3624\uEC78\u1BD8\u74E0\u78AD\u0ABF\uF288\u9717\uBFD7\u6CB4\u17FF\u3CC9\u839C\u4867\uBFF5\uCFEC\uBBA4\u4364\u7346\uD9CD\u8E39\uA5C6\uAC87\uC845\u19CE\uA708\u0B81\uBFE7\u987F\u234E\u359A\u67EE\u3B51\uB0C0\u48EE\u9928\uA267\uA94C\u89C1\uDA80\u1BEC\uFD15\u6764\u49A4\uABEB\uBE9F\u754A\u89B3\u597D\u6484\uF9DE\uF333\uB504\u6D5D\u528D\u320F\uAC85\u76F0\u557D\uF913\uBDAE\u326B\u9267\u25D9\u43DA\u05A7\uA8BA\u0358\uC5E4\uA4AA\u7179\u31DB\u23AF\u059E\u9C3A\u023F\uCD9F\u3E69\uDAC8\uE8B6\uF630\u1819\u750D\u3148\uD4DB\u43FC\u53DA\uB632\u2C19\uEC87\uCB71\u1A28\uDB94\u5810\u2F8C\uA837\uF4E8\u8691\u05ED\u978C\uE1C5\uA92F\u9D48\u2952\u1251\u9786\uE63B\uD7A1\uE76B\u6181\uAC1D\u0231\u7E61\u3145\u946A\u5E79\uEC83\u7316\u5B28\u7DB3\u6712\u25FD\uB437\u0827\uF109\u18C5\u03B7\u5C7F\u163C\uD2EC\u316E\u0AB6\uF4FA\u91BB\u9888\uC6B4\uC7AD\uB952\u9186\uF7DC\uF853\u722F\uFD2A\uA361\u2172\u8156\uBAE5\uBE7F\uFB14\uABBE\u1C1D\uBD95\uEAE6\uB50B\u4528\uABF8\uFD3A\uE9EF\uC726\u0EFD\u4139\u2CF0\u8929\u6D1E\uFEC4\u453E\uAF59\u8EDA\u421E\uEF1D\uCB6B\u0F1B\uFFB1\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF")); /* u128 S1u[33]: 33 values */

        /* For 0 <= i < 64, S2u[i] contains a 128-bit uinteger m
           such that m/2^128 approximates sin(pi*i/2^12) to nearest.
           Generated by computeS2u() from sin.sage. */
        static UInt128Table S2u => new UInt128Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u62F8\uB35A\uABF2\uC3B0\u66C0\u55D9\u43F6\u0032\u834A\u5620\u1D7B\u11AD\u1CB6\uBB99\u87EA\u0064\u1E70\u60D0\u2C45\uC4A3\u8434\u4125\uCBDB\u0096\u4707\u56B6\u0F79\u5748\u25D2\uF665\u0FC5\u00C9\uD698\u8014\u21CF\u3284\uC385\uEB3E\u53A8\u00FB\u6208\uAA8F\u57B5\uF968\u6BC4\u2F99\u9782\u012D\u5049\u92F2\uA305\uD230\u8CAA\uD35C\uDB4F\u015F\uB037\uB7A9\u7FE6\uAB96\u0711\uE670\u1F0F\u0192\u0D10\uB68F\uE69A\u7DB6\u41B6\u78BC\u62C0\u01C4\u607B\u0314\uDE1F\u85CE\u3C58\u9A2A\uA65F\u01F6\uAFB5\uB33C\uEBC1\u7C11\uA2D9\u5AA3\uE9EB\u0228\uE767\u5A46\u9C01\uC2DD\uE05D\uCA12\u2D61\u025B\uE94D\u676A\u6151\u8E8D\u326C\uF863\u70C0\u028D\uF0AB\u4588\u05A5\u0532\uBC10\uF580\uB406\u02BF\uA970\u862D\uEBF4\u556F\u98F5\uD158\uF731\u02F1\u7AA8\uB6CE\u5F41\uC3C7\uF08C\u9BD8\u3A3F\u0324\u3A8C\u1A9E\u2D0C\uAD8A\u0929\u64F1\u7D2E\u0356\u2291\u65CF\uC97A\u80C1\u5B22\u3C91\uBFFC\u0388\u7765\uC07F\u3BF9\uA849\uA3F0\u32AB\u02A7\u03BB\uBDDB\uC7E6\u1380\u6B5E\uF950\u5732\u452D\u03ED\u05BE\uFB9D\uA221\uBFEB\uDC60\uBA1B\u878C\u041F\u08BB\u0300\uC01C\u0ED3\u4CC3\u6B5C\uC9C3\u0451\u89DA\u7BC5\u5720\uE978\uDBBA\u7AEB\u0BCF\u0484\u33EE\u8EB2\uF71B\uAFC8\uBF4D\uF8C3\u4DAE\u04B6\u8F5A\u5A2A\uB65F\u2617\uE562\uF4DE\u8F5F\u04E8\uA455\u5BE2\u9FB6\uF9F8\u06DF\u7F3A\uD0E0\u051A\u531D\u634A\uF187\u356E\uBACF\uA7D3\u122E\u054D\uE2B7\u3D71\u71E4\u9FAB\u8977\u7EAC\u5348\u057F\u05D5\u38FD\u1C12\u0A9F\uFF80\u13C6\u942C\u05B1\u97F0\uD54B\u6CD8\u8CA5\uC10D\u7727\uD4D7\u05E3\u4FFE\u6B3F\u93A7\uA589\u9CE2\uB8D5\u1548\u0616\u0679\u5FED\uCF6E\u4E29\u9F7E\uE8D9\u557D\u0648\u1757\u7A0F\u3EDB\uF1FC\u263A\u173F\u9575\u067A\uBAB4\u422C\u6C83\u51B8\uF26D\u5413\uD52C\u06AC\u7E2D\uEB17\uE062\u4E68\u3C83\uAF68\u14A1\u06DF\uA252\u1C93\u010F\u9C28\uC722\u394E\u53D3\u0711\u096F\u1CB1\u8FD4\u5BCB\uF247\u01DC\u92BF\u0743\u5CC3\u3D7F\u0C03\u9AC2\uCE62\u192A\uD163\u0775\u8975\u2457\u4AA8\uB865\u2F78\u8F53\u0FBD\u07A8\uE556\u75E4\u90E6\uB005\uC03F\u7473\u4DCC\u07DA\u13BA\uAE5F\u804D\u46F0\u153D\uD8AD\u8B8D\u080C\uC284\u6FF8\u2585\u1DB7\uBFE5\uCC22\uC8FF\u083E\uE69E\u5A5B\u7AD0\uA3F6\u61B6\u5EFB\u0620\u0871\u4BEA\u8D17\uB106\uEDE5\uBF5A\uA160\u42ED\u08A3\uDF54\u4C17\u92D3\u6AED\uD3C2\uA37F\u7F65\u08D5\u910B\uD89E\u5732\u7C8C\uE342\u7588\uBB86\u0907\u412D\u728E\u3966\uECC9\u8EB2\u27AF\uF74E\u0939\uCA3C\u9D5F\u2DD4\u437B\uE68B\uCA2A\u32BA\u096C\u92C4\u3178\u0C93\uF9A6\u7DFF\u6D35\u6DCA\u099E\u7B04\u75FD\u8BA7\u8A31\u7E1F\u210D\uA87B\u09D0\u94F2\u787B\u645E\u5F3D\uB8EF\uF5F4\uE2CA\u0A02\uAD5A\u16D4\u007D\u9B56\uBC88\uFC30\u1CB7\u0A35\uCD3E\uB4B9\u0D6B\uBDCD\uE634\u440A\u5640\u0A67\uC44C\u6093\u54ED\u2179\u758A\uDDD0\u8F61\u0A99\u79B7\u3BFB\u3C65\u5521\u9F88\uD9D2\uC81A\u0ACB\uE1DA\u51C2\u4D27\u4CD3\uA1B4\u4866\u0069\u0AFE\u7682\u9EFD\u29D3\u6B70\uD534\u39E5\u384B\u0B30\u102F\uF565\u5642\u63A9\uC1EC\uBEAD\u6FBE\u0B62\uDA18\u83D6\u391D\uEFB8\u3198\uE720\uA6C1\u0B94\u6401\u3D64\uBFCA\u5F10\u42EB\uC3A3\uDD52\u0BC6\uD756\u0886\u0F05\uF953\u7CA4\u64A1\u136F\u0BF9\u12E2\u9656\uAC0F\u35BF\uE0B2\uDA89\u4915\u0C2B\uA612\uFD2A\u8C1D\uC671\uFF45\u35CF\u7E44\u0C5D")); /* u128 S2u[64]: 64 values */

        /* Table C1u is not needed, since cos(x) = sin(pi/2+x) for 0 <= x < pi/2,
           and cos(x) = -sin(x-pi/2) for pi/2 <= x < pi, thus
           C1u[i] = S1u[32+i] for 0 <= i < 32,
           and C1u[i] = -S1u[i-32] for 32 <= i < 64.0 */

        /* For 0 <= i < 64, C2u[i] contains a 128-bit uinteger m
           such that m/2^128 approximates cos(pi*i/2^12) to nearest.
           Generated by computeC2u() from sin.sage. */
        static UInt128Table C2u => new UInt128Table(Intrinsics.ConstantData("\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uFFFF\uA12E\u31E0\u7032\u491A\u9F76\uB0D1\uFB10\uFFFF\u5F2C\uCB52\u2E75\uEC9E\u3235\uC377\uEC42\uFFFF\u105E\u91DE\uB75B\u6276\uD553\u3882\uD396\uFFFF\uB9DF\u7ECC\u437D\u3031\u0E95\u10E8\uB10B\uFFFF\uDEE6\uB397\u25D8\u8584\uCC6A\u4DFB\u84A1\uFFFF\u3920\u3FD9\u3805\u1773\u65DE\uF174\u4E58\uFFFF\uB96E\u88D8\uD605\u3A11\u9A85\uFD69\u0E31\uFFFF\uEC68\u9EDF\u1077\u38E3\u926B\u7454\uC42C\uFFFE\uF22B\u4213\uE103\uEDD8\uDDF8\u590F\u7048\uFFFE\u56CF\uC655\u51EF\u96F3\u75D8\uAED7\u1285\uFFFE\u710F\u6A19\uAEDD\uEA80\uBAD5\u7948\uAAE4\uFFFD\uB047\u0DED\uF9AE\u69FF\u75BA\uBC62\u3964\uFFFD\uA44A\u87EC\u03B9\uF3A7\uD725\u7C84\uBE06\uFFFC\uBA36\u0E70\uB07A\u928D\u7763\uBE71\u38C9\uFFFC\uDCBA\u6653\u0BED\u8D80\u563A\u874B\uA9AE\uFFFB\u8EE2\uA19F\u03F7\uB479\uDABB\uDC96\u10B4\uFFFB\uEB19\u4A48\uB924\uECC7\uD30A\uC439\u6DDC\uFFFA\u6082\uD001\u8032\uFBE1\u7424\u447B\uC126\uFFF9\u4D1E\uF6DA\uD2EA\u90E2\u59A1\u6404\u0A91\uFFF9\uE13F\uD508\u93C5\u8CC1\u8571\u29DE\u4A1E\uFFF8\u477E\uA713\u2D07\u8933\u5F99\u9D75\u7FCC\uFFF7\u140C\u61AA\u38F6\u9E49\uB5E8\uC695\uAB9C\uFFF6\uB75F\u6DFB\u85E8\u66C7\uBBAB\uAD6D\uCD8E\uFFF5\u54FF\u66FD\u6DF6\u4336\u095B\u5A8D\uE5A2\uFFF4\u2A83\uFA87\u9F29\uDBB4\u9C49\uD6E4\uF3D7\uFFF3\uE0BD\u3ECC\u9613\uE08B\uD648\u2BC6\uF82F\uFFF2\uEF20\uDA3D\u31BC\u098A\u7D4E\u62E7\uF2A8\uFFF1\uE5D1\u47C9\uED06\u5428\uBB13\u865B\uE343\uFFF0\u3DAE\u4A72\u6E7A\u807B\u1CB3\uA09A\uCA00\uFFEF\u7821\u4791\u44C6\uCCF3\u9242\uBC7A\uA6DF\uFFEE\u24F1\uBDE0\uCB05\uF0F7\u6E63\uE536\u79E0\uFFED\u1732\u6696\u5523\u5657\u65D9\u2668\u4304\uFFEC\uF10A\uBCA2\uE99F\u9195\u8F12\u8C0C\u0249\uFFEB\u7F45\uAA6F\uF31A\u191D\u61B6\u2280\uB7B1\uFFE9\u6B2D\uF77B\u790B\u3B57\uB627\uF682\u633A\uFFE8\uDC21\uBB0A\u9423\u53AA\uC508\u1533\u04E7\uFFE7\u082A\u9688\uF7D9\u3E71\u26B9\u8C15\u9CB5\uFFE5\uB8A6\uC7CF\u8FBE\u0BE2\uD2D2\u6909\u2AA6\uFFE4\uBE24\u3FE7\u5434\uF1ED\u1F99\uBA56\uAEB9\uFFE2\u864E\uD42D\u9F32\u7D20\uC17A\u8E9F\u28EF\uFFE1\uD420\u5573\u6EE0\u008E\uCA6F\uF4ED\u9947\uFFDF\u530A\uD85B\u28B8\u44BD\uA970\uFCA8\uFFC2\uFFDD\uB914\uC304\u951F\u75A8\u29DC\uB59A\u5C60\uFFDC\uC436\u449E\uF038\u4FD8\u72DB\u2FED\uAF21\uFFDA\uF023\uB1D8\u11F0\u8C96\u06BE\u7C2F\uF804\uFFD8\uA9D2\uDC7F\uD437\u8D3C\uC25E\uAB4C\u370A\uFFD7\u65F5\uDB0A\u035E\u45BD\uDC73\uCE95\u6C33\uFFD5\uB9C5\uD541\u49B4\u6646\uE4E9\uF7BA\u977F\uFFD3\uCFDE\u4BED\uAC75\uC42A\uC433\u38CD\uB8EF\uFFD1\uB4A6\uF146\u552B\u01FD\uBA99\uA441\uD081\uFFCF\u6989\u853A\u87BB\u76F4\u5F7D\u4CEB\uDE37\uFFCD\uE09C\u421A\uCA3F\u5595\uA0A9\u4600\uE210\uFFCB\u62E5\u3A7A\u6908\u11B3\uC18B\uA318\uDC0C\uFFC9\uE41F\u9679\uA601\u05C2\u5A76\u782C\uCC2C\uFFC7\uDCB7\uE424\u07CF\u5792\u57DD\uD995\uB26F\uFFC5\uE545\uAA3B\u6208\u1C67\uF98B\uDC0E\u8ED6\uFFC3\uF831\u1D94\u54E8\uBC8D\uD1D3\u94B5\u6161\uFFC1\u6C7C\u3D90\u27F3\u9658\uC4C5\u1907\u2A10\uFFBF\uEF39\uB29E\u07FC\uE0AA\u0754\u7EE4\uE8E2\uFFBC\u7C48\u9109\uD60A\uCCFE\u1E83\uDC8B\u9DD8\uFFBA\u1FEB\u98AB\uD9A2\uE907\uDE86\u489E\u48F3\uFFB8\uAC02\uAEA7\uCE09\uBFDF\u69E5\uDA22\uEA31\uFFB5\u1116\u1EF5\uE70A\uBADF\u3097\uA87A\u8194\uFFB3")); /* u128 C2u[64]: 64 values */

        // accurate path for |x| >= 2^-16
        static double 
        sin_large_accurate (double x)
        {
          UInt128 r;
          int neg;
          ulong k = reduce_large_acc (out r, out neg, x);

          r = r << 3; // replace r by 8*r
          UInt128 u2 = mhUU (r,r), u4 = mhUU (u2,u2), u2h = u2 >> 64;

          /* x/(2*pi) mod 1 = k/2^13 + r + eps with |r| <= 2^-14 and 0 <= eps < 2^-127.999
             then sin(x) ~ sin(pi*k/2^12 + 2*pi*r)
                         ~ sin(pi*k/2^12)*cos(2*pi*r) + cos(pi*k/2^12)*sin(2*pi*r)
             Write k = 2^12*s + 2^6*i1 + i2 and t1=pi*i1/2^6, t2 = pi*i2/2^12
             then sin(pi*k/2^12) = (-1)^s*[sin(t1)*cos(t2)+cos(t1)*sin(t2)]
             and  cos(pi*k/2^12) = (-1)^s*[cos(t1)*cos(t2)-sin(t1)*sin(t2)]
          */
          int sbit = (x > 0) ? 0 : 1;
          sbit = sbit ^ (int)(k >> 12);
          int i1 = (int)((k >> 6) & 0x3f), i2 = (int)(k & 0x3f);

          UInt128 s1u, c1u, t;
          // approximate |sin(z)| in s1u/2^128
          UInt128 s1 = (i1 <= 32) ? S1u[i1] : S1u[64-i1]; // use sin(pi-x) = sin(x)
          // since cos(x) = sin(x+pi/2), we have |C1u[i1]| = |S1u[(i1+32) mod 64]|
          UInt128 c1 = (i1 <= 32) ? S1u[32-i1] : S1u[i1-32];
          s1u = mhUU (s1, C2u[i2]);
          t = mhUU (c1, S2u[i2]);
          // if i1 >= 32, we have to subtract t
          /* s1u/2^128 approximates sin(t1)*cos(t2), and t/2^128 approximates (up to sign)
             sin(t2)*cos(t1), thus s1u +/- t approximates sin(z=t1+t2), but since
             sin(z) >= 0 (0 <= z < pi), we have s1u +/- t >= 0.0 */
          s1u = (i1 < 32) ? s1u + t : s1u - t;

          // approximate cos(z) in c1u/2^128
          c1u = mhUU (c1, C2u[i2]);
          t = mhUU (s1, S2u[i2]);
          c1u = (i1 < 32) ? c1u - t : c1u + t;

          UInt128 Sr = evalPS (r, u2, u2h, u4); // Sr/2^128 approximates |sin(2*pi*r)|
          UInt128 Cr = evalPC (u2, u2h, u4);    // Cr/2^128 approximates cos(2*pi*r)

          // now combine: sin(x) ~ s1*C + c1*S
          s1u = mhUU (s1u,Cr);
          c1u = mhUU (c1u,Sr);

          /* s1u/2^128 approximates sin(z)*cos(r) which is always >= 0, while
             c1u/2^128 approximates cos(z)*sin(r), where cos(z) > 0 for i1 < 32,
             and cos(z) <= 0 for i1 >= 32, and sign(r) has the sign of r. */
          if ((i1 < 32) ^ (neg != 0)) // cos(z) * r > 0
            s1u += c1u;
          else if (s1u < c1u) {
            s1u = c1u - s1u;
            sbit ^= 1;
          } else
            s1u -= c1u;
          return u128_tod (s1u, sbit);
        }

        // accurate path for |x| < 2^-16
        static double
        sin_small_accurate (double x)
        {
          /* x + (c3h+c3l)*x^3 + c5*x^5 approximates sin(x) on [0,2^-16] with relative
             error < 2^-112.743, cf sinsmall_acc.sollya, where c3h = c[0], c3l = c[1]
             and c5 = c[2]. */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5\uE7E8\uB00D\u5554\uBC65\u8480\u1110\u1111\u3F81")); /* double c[]: 3 values */
          double h, l, t, x2h = x * x, x2l = __builtin_fma (x, x, -x2h);
          h = c[2] * x2h; // relative error less than ulp(c5*x^4)/ulp(x) ~ 2^-123
          h += c[1];      // relative error less than ulp(c3l*x^2)/ulp(x) ~ 2^-141
          h = fasttwosum (c[0], h, out l);
          h = muldd (h, l, x2h, x2l, out l);
          h = muldd (h, l, x, 0, out l);
          h = fasttwosum (x, h, out t);
          l += t;
          return h + l;
        }

        // fast path for 2^-26 < |x| < 2^31
        // sbit is the sign bit of x (0 for x > 0, 1 for x < 0)
        // see proof of correctness in sin.pdf
        static double
        cr_sin_moderate (double x, int sbit)
        {
          double ax = __builtin_fabs (x);
          const double invpi = 5215.189175235227;
          // |invpi/2^14 - 1/pi| < 2^-55.496
          double k = roundeven_finite (invpi * ax);
          // |2^14*(pih + pil) + pi| < 2^-108.041
          double rh = __builtin_fma (k, pih, ax), rl = k * pil; // rh is exact

          double r = rh + rl; // |r| < 2^-13.339 (see sin.pdf)
          double r2 = r * r;
          long j = (long)k;
          sbit ^= (int)((j >> 14) & 1); // reduction by an odd multiple of pi?
          int i1 = (int)((j >> 7) & 0x7f), i2 = (int)(j & 0x7f);
          double s1h, s1l, s2h, s2l;
          s1h = muldd (U1[i1][0], U1[i1][1], U2[i2][2], U2[i2][3], out s1l);
          s2h = muldd (U2[i2][0], U2[i2][1], U1[i1][2], U1[i1][3], out s2l);
          double Sh, Sl;
          Sh = fastsum (s1h, s1l, s2h, s2l, out Sl);
          double Ch = U1[i1][2] * U2[i2][2] - U1[i1][0] * U2[i2][0];

          /* for |r| <= 2^-13.339, the polynomial r - 0.16666666659950335 * r^3
             approximates sin(r) with absolute error < 2^-76.494, and the polynomial
             -0.5 * r^2 + 0.041666666655141404 * r^4 approximates cos(r)-1 with
             absolute error < 2^-92.723 (cf sinmoderate.sollya) */
          double sh =  r * ( 1.0 - 0.16666666659950335 * r2);
          double ch = r2 * (-0.5 + 0.041666666655141404 * r2);
          double fh = Sh, fl = Sl + Sh*ch + Ch*sh;
          DoubleTable Sgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double Sgn[]: 2 values */
          fh = Sgn[sbit] * fh;
          fl = Sgn[sbit] * fl;
          const double eps = 1.0122043719688889e-19;
          double lb = fh + (fl - eps), ub = fh + (fl + eps);
          if ((ub == lb)) return lb;
          if (__builtin_fabs (x) < 1.52587890625e-05) return sin_small_accurate (x);
          return sin_large_accurate (x);
        }

        // fast path for |x| >= 2^31
        static double 
        cr_sin_large (double x)
        {
          double ax = __builtin_fabs (x);
          double r;
          ulong j = reduce_large (out r, ax);
          // now x/(2pi) ~ k + j/2^15 + r with 0 <= r < 2^-15
          int sbit = (x > 0) ? 0 : 1;

          double r2 = r * r;
          sbit = sbit ^ (int)(j >> 14); // reduction by an odd multiple of pi?
          int i1 = (int)((j >> 7) & 0x7f), i2 = (int)(j & 0x7f);
          double s1h, s1l, s2h, s2l;
          s1h = muldd (U1[i1][0], U1[i1][1], U2[i2][2], U2[i2][3], out s1l);
          s2h = muldd (U2[i2][0], U2[i2][1], U1[i1][2], U1[i1][3], out s2l);
          double Sh, Sl;
          Sh = fastsum (s1h, s1l, s2h, s2l, out Sl);
          double Ch = U1[i1][2] * U2[i2][2] - U1[i1][0] * U2[i2][0];

          double sh = r * (6.283185307179586 - 41.341700961418276 * r2);
          double ch = r2 * (-19.739208802178716 + 64.93938786554104 * r2);
          double fh = Sh, fl = Sl + Sh*ch + Ch*sh;
          DoubleTable Sgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double Sgn[]: 2 values */
          fh = Sgn[sbit] * fh;
          fl = Sgn[sbit] * fl;
          // fails with eps=8.110340469959926e-20 and x=7.175195998424464e+67 (rndz, no FMA)
          const double eps = 1.088437337221776e-19;
          double lb = fh + (fl - eps), ub = fh + (fl + eps);
          if ((lb == ub)) return lb;
          return sin_large_accurate (x);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_sin(double x)
        {
          b64u64_u t = new() { f = x};
          int e = (int)((t.u>>52)&0x7ff);
          // deal with tiny x to avoid underflow
          if ((e < 0x3ff-26)) { // |x| < 2^-26
            // for |x| < 2^-26  |sin(x) - x| < 1/2 ulp
            ulong au = t.u<<1;
            if (au == 0) return x;
            // Taylor expansion of sin(x) is x - x^3/6 around zero
            // for x=-0, fma (x, -5.551115123125783e-17, x) returns +0
            /* We have underflow when 0 < |x| < 2^-1022 or when |x| = 2^-1022
               and rounding towards zero. */
            double res = __builtin_fma (x, -5.551115123125783e-17, x);
            return res;
          }
          if ((e < 0x3ff+31))
            return cr_sin_moderate (x, (int)(t.u>>63)); // |x| < 2^31

          if ((e == 0x7ff)) /* NaN, +Inf and -Inf. */
            {
              ulong au = t.u<<1;
              // (the C raises FE_INVALID here for Inf or sNaN, which .NET does not have)
              t.u = 0x7ff8000000000000UL;
              return t.f;
            }
          // now |x| >= 2^31
          return cr_sin_large (x);
        }
    }
}
