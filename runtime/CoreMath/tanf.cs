// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/tan/tanf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded tangent of binary32 value.
//
// Copyright (c) 2022-2025 Alexei Sibidanov.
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

    public static unsafe class CoreMathTanf
    {
        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        // argument reduction
        // for |z| < 2^28, return r such that 2/pi*x = q + r
        static double rltl(float z, out int q){
          double x = z;
          /* The constants in idh, idl approximate 2/pi. Since idh is representable
             on 28 bits, and x on 24 bits, idh is exact */
          double idl = -3.944788223297384e-10*x, idh = 0.6366197727620602*x, id = roundeven_finite(idh);
          q = (int)(long)id;
          return (idh - id) + idl;
        }

        // argument reduction
        // same as rltl, but for |x| >= 2^28
        static double  rbig(uint u, out int q){
          UInt64Table ipi = new UInt64Table(Intrinsics.ConstantData("\uC562\uDEBB\u63AB\uFE51\u9041\u3C43\u9599\uDB62\uDDC0\uF534\u57D1\uFC27\u1529\u4E44\u836E\uA2F9")); /* ulong ipi[]: 4 values */
          int e = (int)((u>>23)&0xff), i;
          ulong m = (u&(~0u>>9))|1u<<23;
          UInt128 p0 = (UInt128)m*ipi[0];
          UInt128 p1 = (UInt128)m*ipi[1]; p1 += p0>>64;
          UInt128 p2 = (UInt128)m*ipi[2]; p2 += p1>>64;
          UInt128 p3 = (UInt128)m*ipi[3]; p3 += p2>>64;
          ulong p3h = (ulong)(p3>>64), p3l = (ulong)p3, p2l = (ulong)p2, p1l = (ulong)p1;
          long a;
          int k = e-127, s = k-23;
          /* in cr_tanf(), rbig() is called in the case 127+28 <= e < 0xff
             thus 155 <= e <= 254, which yields 28 <= k <= 127 and 5 <= s <= 104 */

          if (s<64) {
            i = (int)(p3h<<s|p3l>>(64-s));
            a = (long)(p3l<<s|p2l>>(64-s));
          } else if(s==64) {
            i = (int)p3l;
            a = (long)p2l;
          } else { /* s > 64 */
            i = (int)(p3l<<(s-64)|p2l>>(128-s));
            a = (long)(p2l<<(s-64)|p1l>>(128-s));
          }
          int sgn = (int)u; sgn >>= 31;
          long sm = a>>63;
          i -= (int)sm;
          double z = (a^sgn)*5.421010862427522e-20;
          i = (i^sgn) - sgn;
          q = i;
          return z;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_tanf(float x){
          b32u32_u t = new() { f = x};
          int e = (int)((t.u>>23)&0xff), i;
          double z;
          if ((e<127+28)){ // |x| < 2^28
            if ((e<115)){ // |x| < 2^-13
              if ((e<102)) { // |x| < 2^-26
        	return __builtin_fmaf(x, __builtin_fabsf(x), x);
              }
              float x2 = x*x;
              return __builtin_fmaf(x, 0.3333333432674408f*x2, x);
            }
            z = rltl(x, out i);
          } else if (e<0xff){
            z = rbig(t.u, out i);
          } else {
            if((t.u<<9) != 0) return x + x; // nan
            return __builtin_nanf(); // inf (C raises FE_INVALID, which .NET does not have)
          }
          double z2 = z*z, z4 = z2*z2;
          DoubleTable cn = new DoubleTable(Intrinsics.ConstantData("\u2D18\u5444\u21FB\u3FF9\u289F\uE573\uD226\uBFDF\uC9F6\uC8DA\u7A60\u3F9B\u33E5\uB40F\u25BE\uBF27")); /* double cn[]: 4 values */
          DoubleTable cd = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u829D\u47FB\u3953\uBFF2\u9C36\u60F2\u3136\u3FC2\uD1C1\uAB98\uA707\uBF69")); /* double cd[]: 4 values */
          DoubleTable s = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0")); /* double s[]: 2 values */
          double n = cn[0] + z2*cn[1], n2 = cn[2] + z2*cn[3]; n += z4*n2;
          double d = cd[0] + z2*cd[1], d2 = cd[2] + z2*cd[3]; d += z4*d2;
          n *= z;
          double s0 = s[i&1], s1 = s[1-(i&1)];
          double r1 = (n*s1 - d*s0)/(n*s0 + d*s1);
          b64u64_u tr = new() { f = r1};
          ulong tail = (tr.u + 7)&(~(ulong)0>>35);
          if((tail<=14)){
            // the C's table st[] of {arg, rh, rl}, searched in order
            uint ax = t.u&(~0u>>1), sgn = t.u>>31;
            float rh, rl;
            if (ax == asuint(1.079082727432251f)) { rh = 1.8670953512191772f; rl = -3.409718953073569e-16f; }
            else if (ax == asuint(225260880.0f)) { rh = 0.23828700184822083f; rl = 4.358793082672146e-18f; }
            else if (ax == asuint(474309780832256.0f)) { rh = 0.3445502519607544f; rl = -3.268032112391647e-17f; }
            else if (ax == asuint(4512995942072320.0f)) { rh = 1.7895326614379883f; rl = 2.1771658420191705e-16f; }
            else if (ax == asuint(9.316613437639948e+21f)) { rh = 0.6748017072677612f; rl = 1.7449127529366843e-16f; }
            else if (ax == asuint(6.955935609971147e+25f)) { rh = -3.9000706672668457f; rl = 8.173074377011539e-16f; }
            else if (ax == asuint(1.277849588535595e+26f)) { rh = -0.8855070471763611f; rl = -1.2783292861530832e-16f; }
            else if (ax == asuint(7.17103545462961e+30f)) { rh = -1.8912676572799683f; rl = -2.4787918922562627e-16f; }
            else return (float)r1;
            if (sgn != 0)
              return -rh - rl;
            else
              return  rh + rl;
          }
          return (float)r1;
        }
    }
}
