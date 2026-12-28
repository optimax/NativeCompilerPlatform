// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/pow/powf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded power function for binary32 values.
//
// Copyright (c) 2022-2025 Alexei Sibidanov and Paul Zimmermann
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

    public static unsafe class CoreMathPowf
    {
        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        static int is_signalingf(float x) {
          b32u32_u u = new() { f = x};
          /* To keep the following comparison simple, toggle the quiet/signaling bit,
           so that it is set for sNaNs.  This is inverse to IEEE 754-2008 (as well as
           common practice for IEEE 754-1985).  */
          u.u ^= 0x00400000;
          /* We have to compare for greater (instead of greater or equal), because x's
             significand being all-zero designates infinity not NaN.  */
          return (u.u & 0x7fffffff) > 0x7fc00000 ? 1 : 0;
        }

        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += alhh + ahlh;
          ch = ahhh + ahhl;
          l = (ahhh - ch) + ahhl;
          return ch;
        }

        static double mulddd(double xh, double xl, double ch, out double l){
          double ahlh = ch*xl, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += ahlh;
          ch = ahhh + ahhl;
          l = (ahhh - ch) + ahhl;
          return ch;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, out double l){
          int i = n-1;
          double ch = c[i][0], cl = c[i][1];
          while(--i>=0){
            ch = muldd(xh,xl,ch,cl,out cl);
            double th = ch + c[i][0], tl = (c[i][0] - th) + ch;
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        static int isint(float y0){
          b32u32_u wy = new() { f = y0};
          int ey = (int)((wy.u>>23) & 0xff) - 127, s = ey + 9;
          if(ey>=0){
            if(s>=32) return 1;
            return (wy.u<<s) == 0 ? 1 : 0;
          }
          if((wy.u<<1) == 0) return 1;
          return 0;
        }

        static int isodd(float y0){
          b32u32_u wy = new() { f = y0};
          int ey = (int)((wy.u>>23) & 0xff) - 127, s = ey + 9, odd = 0;
          if(ey>=0){
            if(s<32 && (wy.u<<s) == 0) odd = (int)((wy.u>>(32-s))&1);
            if(s==32) odd = (int)(wy.u&1);
          }
          return odd;
        }

        // (get_flag and set_flag, which keep C's inexact flag, are left out: .NET has no floating-point flags)

        // return non-zero if x^y is exact (and exactly representable as a float)
        static int
        is_exact (float x, float y)
        {
          /* All cases such that x^y might be exact are:
             (a) |x| = 1
             (b) y integer, 0 <= y <= 15
                 (where 15 is the largest integer k such that 3^k fits in 24 bits)
             (c) y<0: x=1 or (x=2^e and |y|=n*2^-k with 2^k dividing e)
             (d) y>0: y=n*2^f with -4 <= f <= -1 and 1 <= n <= 15
             In cases (b)-(d), the low 16 bits of the encoding of y are zero,
             thus we use that for an early exit test.
             (For case (c), x=2.0 and y=-149.0, only 16 low bits of the
             encoding of y are zero.) */

          b32u32_u v = new() { f = x}, w = new() { f = y};
          if (((v.u << 1) != 0x7f000000 && // |x| <> 1
                                (w.u << (32 - 16)) != 0))
            return 0;

          if (((v.u << 1) == 0x7f000000)) // |x| = 1
            return 1;

          // xmax[y] for 1<=y<=15 is the largest odd m such that m^y fits in 24 bits
          UInt32Table xmax = new UInt32Table(Intrinsics.ConstantData("\u0000\u0000\uFFFF\u00FF\u0FFF\u0000\u00FF\u0000\u003F\u0000\u001B\u0000\u000F\u0000\u0009\u0000\u0007\u0000\u0005\u0000\u0005\u0000\u0003\u0000\u0003\u0000\u0003\u0000\u0003\u0000\u0003\u0000")); /* uint xmax[]: 16 values */
          if (y >= 0 && isint (y) != 0) {
            /* let x = m*2^e with m an odd integer, x^y is exact when
               - y = 0 or y = 1
               - m = 1 or -1 and -149 <= e*y < 128
               - if |x| is not a power of 2, 2 <= y <= 15 and
                 m^y should fit in 24 bits
            */
            // (The C's m, e, t and my of this block are m0, e0, t0 and my0 here: C# forbids reusing the names of the
            // function's later locals.)
            uint m0 = v.u & 0x7fffff; // low 23 bits of significand
            int e0 = (int)((v.u << 1) >> 24) - 0x96;
            if (e0 >= -149)
              m0 |= 0x800000;
            else // subnormal numbers
              e0++;
            int t0 = __builtin_ctz (m0);
            m0 = m0 >> t0;
            e0 += t0;
            /* For normal numbers, we have x = m*2^e. */
            if (y == 0 || y == 1)
              return 1;
            if (m0 == 1)
              return -149 <= y * e0 && y * e0 < 128 ? 1 : 0;
            // now for y < 0 or 15 < y it cannot be exact
            if (y < 0 || 15 < y)
              return 0;
            // now 2 <= y <= 15
            int y_int = (int) y;
            if (m0 > xmax[y_int])
              return 0;
            // |x^y| = m^y * 2^(e*y)
            ulong my0 = m0 * m0;
            for (int i = 2; i < y_int; i++)
              my0 = my0 * m0;
            // my = m^y
            t0 = 32 - __builtin_clz (m0);
            // 2^(t-1) <= m^y < 2^t thus 2^(e*y + t - 1) <= |x^y| < 2^(e*y + t)
            int ez = e0 * y_int + t0;
            if (ez <= -149 || 128 < ez)
              return 0;
            // since m is odd, x^y is an odd multiple of 2^(e*y)
            return e0 * y_int >= -149 ? 1 : 0;
          }

          uint n = w.u & 0x7fffff;
          int f = (int)((w.u << 1) >> 24) - 0x96;
          if (f >= -149)
            n |= 0x800000;
          else // subnormal numbers
            f++;
          int t = __builtin_ctz (n);
          n = n >> t;
          f += t;
          // |y| = n*2^f with n odd

          uint m = v.u & 0x7fffff;
          int e = (int)((v.u << 1) >> 24) - 0x96;
          if (e >= -149)
            m |= 0x800000;
          else // subnormal numbers
            e++;
          t = __builtin_ctz (m);
          m = m >> t;
          e += t;
          // |x| = m*2^e with m odd

          /* if y < 0, the only cases where x^y might be exact are:
           * if y = -n*2^f with f >= 0
           * if y = -n*2^f with f < 0, if x = 2^e with 2^(-f) dividing e
           */
          if (y < 0)
          {
            int ez;
            if (m != 1) return 0;
            // now x = 2^e
            // (C's int * uint32_t is unsigned, then converted to int)
            if (f >= 0)
              ez = (int)((uint)((e >= 0) ? -(e << f) : (-e << f)) * n);
            else {
              // y = -n*2^f thus k = -f
              // now e <> 0
              t = __builtin_ctz ((uint)e);
              if (-f > t) return 0; // 2^k does not divide e
              ez = (int)((uint)(-e >> (-f)) * n);
            }
            return -149 <= ez && ez < 128 ? 1 : 0;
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
            float dm = (float) m;
            float s = __builtin_roundf (__builtin_sqrtf (dm));
            if (s * s != dm)
              return 0;
            /* The above call of sqrtf() might set the inexact flag, but in case
               it happens, m is not a square, thus x^y cannot be exact. */
            m = (uint) s;
          }

          // Now |x^y| = (m*2^e)^n with m, n odd integers
          // now for 15 < n it cannot be exact, unless m=1
          if (m > 1)
          {
            if (15 < n)
              return 0;
            // now n <= 15
            if (m > xmax[n])
              return 0;
          }
          // |x^y| = m^n * 2^(e*n) with m odd
          uint my = m, n0 = n;
          while (n0-- > 1)
            my = my * m;
          // |x^y| = my * 2^(e*n)
          t = 32 - __builtin_clz (my); // number of significant bits of m^n
          /* x^y is an odd multiple of 2^(e*n) thus we should have e*n >= -149,
             we also have 2^(t-1) <= m^n thus 2^(e*n+t-1) <= |x^y| < 2^(e*n+t)
             and we need e*n+t <= 128 */
          return -149 <= e * (int) n && e * (int) n + t <= 128 ? 1 : 0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_powf(float x0, float y0){
          DoubleTable ix = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uF07C\u07C1\u3FEF\u0000\u1E1E\u1E1E\u3FEE\u0000\u1D42\u41D4\u3FED\u0000\u1C72\u71C7\u3FEC\u0000\u14C2\uACF9\u3FEB\u0000\uBCA2\uF286\u3FEA\u0000\u1A42\u41A4\u3FEA\u0000\u999A\u9999\u3FE9\u0000\u8F9C\uF9C1\u3FE8\u0000\u1862\u6186\u3FE8\u0000\u417D\uD05F\u3FE7\u0000\u745D\u45D1\u3FE7\u0000\u16C1\uC16C\u3FE6\u0000\u590B\u42C8\u3FE6\u0000\u2B93\uC988\u3FE5\u0000\u5555\u5555\u3FE5\u0000\uA72F\uE5E0\u3FE4\u0000\u47AE\u7AE1\u3FE4\u0000\u1414\u1414\u3FE4\u0000\u13B1\uB13B\u3FE3\u0000\uFB2B\u521C\u3FE3\u0000\uBDA1\uF684\u3FE2\u0000\u29E4\u9E41\u3FE2\u0000\u9249\u4924\u3FE2\u0000\u7DC1\uF704\u3FE1\u0000\u611A\uA7B9\u3FE1\u0000\u5F75\u5B1E\u3FE1\u0000\u1111\u1111\u3FE1\u0000\u4FBD\uC971\u3FE0\u0000\u0842\u8421\u3FE0\u0000\u1041\u4104\u3FE0\u0000\u0000\u0000\u3FE0")); /* double ix[]: 33 values */

          DoubleRows lix = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\uBFA6\u3F89\uB87F\uB229\u3F04\u0000\u0000\u6000\uBFB6\u5799\u5423\uB7D6\uBF0F\u0000\u0000\u8000\uBFC0\uC87B\uB2C9\uB119\uBF38\u0000\u0000\uC000\uBFC5\u294D\u6533\u39FA\uBECA\u0000\u0000\uC000\uBFCA\uD4B8\u663D\uBC5B\uBF3E\u0000\u0000\uC000\uBFCF\uA46F\uFE0F\u4A37\u3F1F\u0000\u0000\u4000\uBFD2\u3E6B\u3310\u1EAC\uBF30\u0000\u0000\uA000\uBFD4\u25E0\uD157\u1ED0\u3F36\u0000\u0000\uE000\uBFD6\u9BA9\uEB49\u0E6C\uBF21\u0000\u0000\u2000\uBFD9\u837D\u8ADA\u15DB\u3F31\u0000\u0000\u4000\uBFDB\uD7AE\uE266\uAFDC\uBF3F\u0000\u0000\u6000\uBFDD\u906F\uCD19\u4F80\uBF3D\u0000\u0000\u8000\uBFDF\u7396\uCD0A\uEA5C\u3F35\u0000\u0000\u8000\u3FDE\u62EB\u67FE\u500D\uBF20\u0000\u0000\u8000\u3FDC\u4626\u41AA\uDC2D\u3F19\u0000\u0000\u8000\u3FDA\u1344\uFF32\uF2E2\u3F4F\u0000\u0000\uA000\u3FD8\u3A3E\u7F4C\u3015\u3F41\u0000\u0000\uC000\u3FD6\u29CC\uCAD9\u1ED0\u3F46\u0000\u0000\u0000\u3FD5\u7949\u632D\u089A\uBF42\u0000\u0000\u2000\u3FD3\uD21A\uDFB2\uFDC6\u3F47\u0000\u0000\u6000\u3FD1\u88F3\uC360\u80A6\u3F43\u0000\u0000\u6000\u3FCF\u81AC\uC7BA\uAB7D\uBED3\u0000\u0000\u0000\u3FCC\uF1A2\u061E\uC2C0\uBF1C\u0000\u0000\uA000\u3FC8\uBBE0\u7C97\u3015\u3F31\u0000\u0000\u6000\u3FC5\u4128\uF34C\uE14F\u3F1E\u0000\u0000\u2000\u3FC2\uDE69\u4C4F\u5B85\u3F3B\u0000\u0000\u0000\u3FBE\uB0B5\uDF7C\u35D1\u3F26\u0000\u0000\uE000\u3FB7\u101E\u636C\uF6D2\uBF23\u0000\u0000\uC000\u3FB1\u93A4\uF1B1\u3567\uBF13\u0000\u0000\u8000\u3FA7\uA71D\u5313\uD66C\uBF18\u0000\u0000\u4000\u3F97\u0E00\uEE20\u7430\u3EEF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"), 2); /* double lix[][2]: 66 values */
          double x = x0, y = y0;
          b64u64_u tx = new() { f = x}, ty = new() { f = y};
          int xsgn = 0;
          if((tx.u<<1 == (ulong)0x3ff<<53)){ // |x|=1
            if((tx.u>>63) != 0){ // x=-1
              if((ty.u<<1) > (ulong)0x7ff<<53) return y0 + y0; // y=nan
              if(isint(y0) != 0) return (isodd(y0) != 0) ? x0 : -x0;
              return (float)((x - x) / (x - x));  // NaN /  (-1)^y for non-integer y, should raise 'Invalid operation' exception.
            }
            return is_signalingf (y0) != 0 ? x0 + y0 : x0; // 1^y = 1 except for y = sNaN
          }
          if((ty.u<<1 == 0))
            return is_signalingf (x0) != 0 ? x0 + y0 : 1.0f; // x^0 = 1 except for x = sNaN
          if((ty.u == (0x3ffUL<<52)))
            return is_signalingf (x0) != 0 ? x0 + y0 : x0; // x^1 = x except for x = sNaN
          if(((ty.u<<1) >= (ulong)0x7ff<<53)){ // y=Inf/NaN
            // the case |x|=1 was already checked above
            if((tx.u<<1) > (ulong)0x7ff<<53) return x0 + y0; // x=NaN
            if((ty.u<<1) == (ulong)0x7ff<<53){
              if(((((tx.u<<1) < ((ulong)0x3ff<<53)) ? 1UL : 0UL) ^ (ty.u>>63)) != 0){
        	return 0;
              } else {
        	return __builtin_inff();
              }
            }
            return x0 + y0;
          }
          if((tx.u >= (ulong)0x7ff<<52)){ // x is Inf, NaN or less than 0
            if((tx.u<<1) == (ulong)0x7ff<<53){ // x is +Inf or -Inf
              if(isodd(y0) == 0) x0 = __builtin_fabsf(x0);
              if((ty.u>>63) != 0)return 1/x0; else return x0;
            }
            if((tx.u<<1) > (ulong)0x7ff<<53) return x0 + x0; // x is NaN
            if((tx.u > (ulong)0x7ff<<52)){ // x <= 0
              xsgn = 1;
              if(isint(y0) == 0 && x != 0) {
        	return (float)((x - x) / (x - x));  // NaN, should raise 'Invalid operation' exception.
              }
            }
          }
          if(((tx.u<<1) == 0)){ // x=+0 or -0
            if((ty.u>>63) != 0){ // y < 0
              if(isodd(y0) != 0) {
        	return 1.0f/__builtin_copysignf(0.0f,x0);
              }  else {
        	return 1.0f/0.0f;
              }
            } else { // y > 0
              if(isodd(y0) != 0)
        	return __builtin_copysignf(1.0f,x0)*0.0f;
              else
        	return 0.0f;
            }
          }
          ulong m = tx.u & ~(ulong)0>>12;
          int e = (int)((tx.u>>52)&0x7ff) - 0x3ff;
          int j = (int)((m + ((ulong)1<<(52-6)))>>(52-5)), k = j>13 ? 1 : 0;
          e += k;
          b64u64_u xd = new() { u = m | (ulong)0x3ff<<52};
          double z = __builtin_fma(xd.f, ix[j], -1.0);
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u82FE\u652B\u1547\u3FF7\u82FE\u652B\u1547\uBFE7\u2D0B\uDC3A\uC709\u3FDE\uC4A9\u652B\u1547\uBFD7\u72E0\u441B\u776C\u3FD2\u53EC\uBDF4\uC709\uBFCE\uB877\uEFD4\u6406\u3FCA\u20F7\u24A5\u17D8\uBFC7")); /* double c[]: 8 values */
          double z2 = z*z, z4 = z2*z2;
          double c6 = c[6] + z*c[7];
          double c4 = c[4] + z*c[5];
          double c2 = c[2] + z*c[3];
          double c0 = c[0] + z*c[1];
          c0 += z2*c2;
          c4 += z2*c6;
          c0 += z4*c4;
          double l = z*c0 - lix[j][1];
          y *= 16;
          double zt = (e - lix[j][0])*y;
          z = l*y + zt;
          if((z>2048)){
            if(isodd(y0) != 0)
              return __builtin_copysignf(1.7014118346046923e+38f, x0)*1.7014118346046923e+38f;
            else {
              return 1.7014118346046923e+38f*1.7014118346046923e+38f;
            }
          }
          if((z<-2400)){
            if(isodd(y0) != 0)
              return __builtin_copysignf(1.1754943508222875e-38f, x0)*1.1754943508222875e-38f;
            else
              /* Warning: the expression 1.1754943508222875e-38f*1.1754943508222875e-38f should be evaluated
                 at run time, with the current rounding mode, and not constant folded
                 at compile time. See the comment about -frounding-math in README. */
              return 1.1754943508222875e-38f*1.1754943508222875e-38f;
          }
          if(__builtin_fabs(z)<1.4901161193847656e-08) return (float)(1.0 + z);
          double ia = __builtin_floor(z), h = __builtin_fma(l, y, zt - ia);
          DoubleTable ce = new DoubleTable(Intrinsics.ConstantData("\u398B\uFEFA\u2E42\u3FA6\u555A\uFF84\uBFBD\u3F4E\u86D3\uD4AD\u6B08\u3EEC\u16A2\u1B17\uB2AD\u3E83\uCE9D\u2718\uD747\u3E15\uAC56\uF457\uA1D7\u3DA4")); /* double ce[]: 6 values */
          DoubleTable tb = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u890F\u6CF9\uB558\u3FF0\u517B\u3C7D\u72B8\u3FF1\u6238\u6E75\u387A\u3FF2\uB715\u0A31\u06FE\u3FF3\u3422\u4C12\uDEA6\u3FF3\u2A27\uD536\uBFDA\u3FF4\u5429\uDD48\uAB07\u3FF5\u3BCD\u667F\uA09E\u3FF6\u0187\u73EB\uA114\u3FF7\uA0DB\u422A\uACE5\u3FF8\uF090\u82A3\uC491\u3FF9\uD3AD\u995A\uE89F\u3FFA\u529C\uDD85\u199B\u3FFC\uA487\uDCFB\u5818\u3FFD\u90DA\uA2A4\uA4AF\u3FFE")); /* double tb[]: 16 values */
          long il = (long)ia, jl = il&0xf, el = il - jl;
          el >>= 4;
          double s = tb[jl];
          b64u64_u su = new() { u = ((ulong)el + (ulong)0x3ff)<<52};
          s *= su.f;
          double h2 = h*h;
          c0 = ce[0] + h*ce[1];
          c2 = ce[2] + h*ce[3];
          c4 = ce[4] + h*ce[5];
          c0 += h2*(c2 + h2*c4);
          double w = s*h;
          b64u64_u rr = new() { f = s + w*c0};
          // with off=467, fails for x,y=0.9942833185195923,-14870.04296875 and RNDZ
          ulong off = 468;
          if(((rr.u+off)&0xfffffff) <= 2*off)
            return as_powf_accurate2 (x0, y0, is_exact (x0, y0));
          if((xsgn != 0 && isodd(y0) != 0)) rr.f = -rr.f;
          float res = (float)rr.f;
          return res;
        }

        // (in the C, when is_exact is non-zero, a flag argument is the original inexact flag, restored at the end)
        static float as_powf_accurate2(float x0, float y0, int is_exact){
          DoubleTable o = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u4000")); /* double o[]: 2 values */
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u82FE\u652B\u1547\u4007\u2B89\uFFDA\u77D0\u3C87\u03FD\uDC3A\uC709\u3FEE\u3B3A\u4FF7\u27F0\u3C8D\u9BFE\u50EF\u776C\u3FE2\uD0EC\u4251\u4B51\u3C8E\uDED9\u2A7A\u6176\u3FDA\u6998\uDC7F\uE632\u3C6D\u02AE\u3D7C\u84B1\u3FD4\uDDB3\uC342\u320E\u3C7A\uFD48\u4993\uC9A8\u3FD0\u74A4\uCE9A\u6425\uBC6E\uBEAF\u68D8\u68F5\u3FCC\uFEAB\u5487\u3A17\uBC60\u7DFB\u1465\u9F3B\u3FC8\uBCF7\uACF0\u04A3\u3C6F\u12A0\u2F2D\uB9AD\u3FC5\u5A6F\uF681\u8FDF\uBC56\u8ACB\u65B8\u7021\u3FC3\u6C8E\u2ACE\u5B05\u3C34\uF005\u60F2\u998F\u3FC1\uB524\uF62F\u9A94\uBC67\u0809\u28E3\u9BC4\u3FBF\uE470\u3387\u1F06\uBC45\u296A\uB871\uAC0A\u3FC1\u625B\u2E1A\uBA6A\u3C62"), 2); /* double ch[][2]: 26 values */
          DoubleRows ce = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u26C4\u5999\u7D70\u39DF\u39EF\uFEFA\u2E42\u3FE6\u856B\u3B39\uBC9E\u3C7A\uC58F\uFF82\uBFBD\u3FCE\u283D\u540C\uE43A\uBC65\uA0C0\uD704\u6B08\u3FAC\u51E6\u2774\u3316\uBC4D\u4E77\u6FBA\uB2AB\u3F83\u7F85\u03BA\uE660\u3C14\u6731\uE78A\uD87F\u3F55\u9697\uD46A\u7183\u3BD0\uC787\u2F86\u3091\u3F24\uC930\uFCA4\uC81A\u3BCB\uB0C7\uC588\uFCBF\u3EEF\u6F4C\uF011\u63F6\uBB8E\uC826\u23A5\u2C02\u3EB6\uA4A5\uD98E\u0542\uBB53\uE7C6\uD395\u5253\u3E7B\uE05E\u132C\u285A\uBAF9\u7B01\u158B\u4CF5\u3E3E\u1B88\uACAE\uAC1F\uBAC9\uA7A8\u7351\u8CAC\u3DFE\uD76B\uADEB\uFB82\uBA44\u746D\u5182\u3BD6\u3DBC\u30E0\u689D\u4AD0\u3A48\u65C3\u31D7\u1619\u3D78\u79CE\u5352\u54C6\uBA02\uC9E2\u3A26\u1494\u3D33\uFB82\uDC14\u4F2F\uB9DF\u9602\u3B45\u36E5\u3CEC\u3C41\uA5A6\u0D06\u398F\u76A4\u7B38\u9763\u3CA3\uE458\u551A\u632C\uB945\uDB51\uEFDD\u8FBF\u3C59\u52B4\u923D\uD134\uB8CF"), 2); /* double ce[][2]: 36 values */
          double x = x0, y = y0;
          b64u64_u t = new() { f = x};
          int e = (int)((t.u>>52)&0x7ff) - 0x3ff, xsgn = (int)(t.u>>63);
          t.u &= ~(ulong)0>>12;
          int k = t.u > 0x6a09e667f3bcdUL ? 1 : 0;
          e += k;
          t.u |= (ulong)0x3ff<<52;
          x = t.f;
          double xm = x-o[k], xp = x+o[k], zh = xm/xp, zl = __builtin_fma(zh,-xp,xm)/xp;
          double z2l, z2h = muldd(zh, zl, zh, zl, out z2l);
          z2h = polydd(z2h,z2l, 13, ch, out z2l);
          zh = muldd(zh,zl, z2h,z2l, out zl);
          zh = mulddd(zh,zl, y, out zl);
          double ey = e*y, eh = ey + zh, el = ((ey - eh) + zh) + zl, ee = roundeven_finite(eh);
          eh -= ee;
          eh = polydd(eh, el, 18, ce, out el);
          b64u64_u r = new() { u = ((ulong)0x3ff+(ulong)(long)ee)<<52};
          b64u64_u ll = new() { f = el}, lh = new() { f = eh};
          if((is_exact == 0 && (lh.u&0xfffffff) == 0) || (is_exact != 0 && ((lh.u+1)&0xfffffff) <= 2)){
            if(__builtin_fabs(ll.f)>4.0389678347315804e-28){
              if(el<0){
        	lh.u--;
        	eh = lh.f;
              } else {
        	lh.u++;
        	eh = lh.f;
              }
            }
          }
          eh *= r.f;
          if(xsgn != 0 && isodd(y0) != 0) eh = -eh;
          float res = (float)eh;
          return res;
        }
    }
}
