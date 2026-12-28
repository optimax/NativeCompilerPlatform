// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/cos/cosf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded cosine of binary32 value.
//
// Copyright (c) 2022-2023 Alexei Sibidanov.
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

    public static unsafe class CoreMathCosf
    {
        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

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
          int k = e-124, s = k-23;
          /* in cr_cosf(), rbig() is called in the case 127+28 <= e < 0xff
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

        static double rltl(float z, out int q){
          double x = z;
          double idl = -3.1558305786379073e-09*x, idh = 5.092958182096481*x, id = roundeven_finite(idh);
          b64u64_u Q = new() { f = 6755399441055744.0 + id}; q = (int)Q.u;
          return (idh - id) + idl;
        }

        static double rltl0(double x, out int q){
          double idh = 5.092958178940651*x, id = roundeven_finite(idh);
          b64u64_u Q = new() { f = 6755399441055744.0 + id}; q = (int)Q.u;
          return idh - id;
        }

        static float  as_cosf_database(float x, double r){
          // the C's table st[] of {arg, rh, rl}, searched in order
          b32u32_u t = new() { f = x};
          uint ax = t.u&(~0u>>1);
          if (asuint(4.71238899230957f) == ax) return 1.1924880638503055e-08f + -2.220446049250313e-16f;
          if (asuint(2861650809978880.0f) == ax) return 0.5339164137840271f + -1.4901161193847656e-08f;
          if (asuint(2.3127222067920896e+16f) == ax) return 0.4887744188308716f + 7.450580596923828e-09f;
          if (asuint(1.100467763087514e+19f) == ax) return 0.996410071849823f + 1.4901161193847656e-08f;
          if (asuint(1.7269983397793917e+20f) == ax) return 0.9690579771995544f + -1.4901161193847656e-08f;
          return (float)r;
        }

        static DoubleTable b => new DoubleTable(Intrinsics.ConstantData("\u45DC\uC9BE\uBD3C\u3F93\u0833\u081B\u3C1F\uBF10\uAC1F\u6FC9\u5D3C\u3E75\uB40D\uF281\u1D3F\uBDCE")); /* double b[]: 4 values */
        static DoubleTable a => new DoubleTable(Intrinsics.ConstantData("\u2D17\u5444\u21FB\u3FC9\u6A39\uE625\uABBC\uBF54\u8C16\u5A51\u66BC\u3EC4\u4FF6\u6107\u2BDC\uBE23")); /* double a[]: 4 values */
        static DoubleTable tb => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u5CB0\uCFF7\u6297\u3FEF\u8D46\uCF32\u906B\u3FED\uA1A3\u290E\u9B66\u3FEA\u3BCD\u667F\uA09E\u3FE6\u68C8\u39AE\uC73B\u3FE1\uA963\uA6AE\u7DE2\u3FD8\uA60B\u3C69\uF8B8\u3FC8\u0000\u0000\u0000\u0000\uA60B\u3C69\uF8B8\uBFC8\uA963\uA6AE\u7DE2\uBFD8\u68C8\u39AE\uC73B\uBFE1\u3BCD\u667F\uA09E\uBFE6\uA1A3\u290E\u9B66\uBFEA\u8D46\uCF32\u906B\uBFED\u5CB0\uCFF7\u6297\uBFEF\u0000\u0000\u0000\uBFF0\u5CB0\uCFF7\u6297\uBFEF\u8D46\uCF32\u906B\uBFED\uA1A3\u290E\u9B66\uBFEA\u3BCD\u667F\uA09E\uBFE6\u68C8\u39AE\uC73B\uBFE1\uA963\uA6AE\u7DE2\uBFD8\uA60B\u3C69\uF8B8\uBFC8\u0000\u0000\u0000\u0000\uA60B\u3C69\uF8B8\u3FC8\uA963\uA6AE\u7DE2\u3FD8\u68C8\u39AE\uC73B\u3FE1\u3BCD\u667F\uA09E\u3FE6\uA1A3\u290E\u9B66\u3FEA\u8D46\uCF32\u906B\u3FED\u5CB0\uCFF7\u6297\u3FEF")); /* double tb[]: 32 values */

        static float  as_cosf_big(float x){
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          if((ax>=0xffu<<24)){ // nan or +-inf
            if((ax<<8) != 0) return x + x; // nan
            return 0.0f/0.0f; // to raise FE_INVALID
          }
          int ia;
          double z = rbig(t.u, out ia);
          double z2 = z*z, z4 = z2*z2;
          double aa = (a[0] + z2*a[1]) + z4*(a[2] + z2*a[3]);
          double bb = (b[0] + z2*b[1]) + z4*(b[2] + z2*b[3]);
          double s0 = tb[(ia+8u)&31], c0 = tb[ia&31];
          double r = c0 + z*(aa*s0 - bb*(z*c0));
          b64u64_u tr = new() { f = r}; ulong tail = (tr.u + 6)&(~(ulong)0>>36);
          if((tail<=12)) return as_cosf_database(x, r);
          return (float)r;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_cosf(float x){
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          int ia;
          double z0 = x, z;
          if ((ax>0x99000000u || ax<0x74000000u)){
            // |x| > 67108864.0 or |x| < 0.00048828125
            if (ax<0x74000000u) // |x| < 0.00048828125
              /* For |x| < 2^-11, cos(x) rounds to the same value as 1-x^2/2
                 for all rounding modes. However, __builtin_fmaf (x/2, -x, 1.0f)
                 would raise a spurious underflow for x/2, which the following
                 formula avoids. */
              return 0.5f * __builtin_fmaf (x, -x, 2.0f);
            return as_cosf_big(x); // |x| > 67108864.0
          }
          if((ax<0x82a41896u)){
            if((ax==0x812d97c8u)) return as_cosf_database(x, 0.0);
            z = rltl0(z0, out ia);
          } else {
            z = rltl((float)z0, out ia);
          }
          double z2 = z*z, z4 = z2*z2;
          double aa = (a[0] + z2*a[1]) + z4*(a[2] + z2*a[3]);
          double bb = (b[0] + z2*b[1]) + z4*(b[2] + z2*b[3]);
          double c0 = tb[ia&31], s0 = tb[(ia+8)&31];
          double r = c0 + aa*(z*s0) - bb*(z2*c0);
          return (float)r;
        }
    }
}
