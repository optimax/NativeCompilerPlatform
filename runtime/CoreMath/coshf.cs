// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/cosh/coshf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded hyperbolic cosine function for binary32 value.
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

    public static unsafe class CoreMathCoshf
    {
        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_coshf(float x){
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\uC4E7\uFEF4\u2E42\u3F96\uF475\uB232\uBFD1\u3F2E\uCD93\u384E\u6B19\u3EBC")); /* double c[]: 4 values */
          DoubleTable ch = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u39EF\uFEFA\u2E42\u3F96\uC58F\uFF82\uBFBD\u3F2E\uE0ED\uD702\u6B08\u3EBC\u2E5E\u6FB9\uB2AB\u3E43\u4203\uE6D5\uD886\u3DC5\uE6EF\u6B8C\u3097\u3D44")); /* double ch[]: 7 values */
          UInt64Table tb = new UInt64Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FE0\u8574\uD315\u59B0\u3FE0\u890F\u6CF9\uB558\u3FE0\u5B51\uD012\u1301\u3FE1\u517B\u3C7D\u72B8\u3FE1\uB9AA\u3168\uD487\u3FE1\u6238\u6E75\u387A\u3FE2\uDEE1\uF51F\u9E9D\u3FE2\uB715\u0A31\u06FE\u3FE3\uA9CB\u373A\u71A7\u3FE3\u3422\u4C12\uDEA6\u3FE3\u892D\u6061\u4E08\u3FE4\u2A27\uD536\uBFDA\u3FE4\u4F82\u569D\u342B\u3FE5\u5429\uDD48\uAB07\u3FE5\u5585\uB03A\u247E\u3FE6\u3BCD\u667F\uA09E\u3FE6\u5F74\uE8EC\u1F75\u3FE7\u0187\u73EB\uA114\u3FE7\uCE13\u994C\u2589\u3FE8\uA0DB\u422A\uACE5\u3FE8\uC5E5\uB0CD\u3737\u3FE9\uF090\u82A3\uC491\u3FE9\u255D\uB23E\u5503\u3FEA\uD3AD\u995A\uE89F\u3FEA\u5E47\uF2FB\u7F76\u3FEB\u529C\uDD85\u199B\u3FEC\u9069\uDCEF\uB720\u3FEC\uA487\uDCFB\u5818\u3FED\u9B5F\u337B\uFC97\u3FED\u90DA\uA2A4\uA4AF\u3FEE\u4540\u5B6E\u5076\u3FEF")); /* ulong tb[]: 32 values */
          const double iln2 = 46.16624130844683;
          b32u32_u t = new() { f = x};
          double z = x;
          uint ax = t.u<<1;
          if((ax>0x8565a9f8u)){ // |x| >~ 89.4
            if(ax>=0xff000000u) return x * x; // inf or nan
            float r0 = 2.0f*3.4028234663852886e+38f; // the C's r, in its own block
            return r0;
          }
          if((ax<0x7c000000u)){ // |x| < 0.125
            if((ax<0x74000000u)){ // |x| < 0.00048828125
              if((ax<0x66000000u)) // |x| < 5.960464477539063e-08
        	return __builtin_fmaf(__builtin_fabsf(x), 2.9802322387695312e-08f, 1.0f);
              return (0.5f*x)*x + 1.0f;
            }
            DoubleTable cp = new DoubleTable(Intrinsics.ConstantData("\uFFE3\uFFFF\uFFFF\u3FDF\u23CF\u5557\u5555\u3FA5\u5986\uEE4A\uC16B\u3F56\u28F7\uFC03\u0483\u3EFA")); /* double cp[]: 4 values */
            double z2 = z*z, z4 = z2*z2;
            return (float)(1.0 + z2*((cp[0] + z2*cp[1]) + z4*(cp[2] + z2*(cp[3]))));
          }
          double a = iln2*z, ia = roundeven_finite(a), h = a - ia, h2 = h*h;
          b64u64_u ja = new() { f = ia + 6755399441055744.0};
          long jp = (long)ja.u, jm = -jp;
          b64u64_u sp = new() { u = tb[jp&31] + ((ulong)(jp>>5)<<52)}, sm = new() { u = tb[jm&31] + ((ulong)(jm>>5)<<52)};
          double te = c[0] + h2*c[2], to = (c[1] + h2*c[3]);
          double rp = sp.f*(te + h*to), rm = sm.f*(te - h*to), r = rp + rm;
          float ub = (float)r, lb = (float)(r  - 1.45e-10*r);
          if((ub != lb)){
            const double iln2h = 46.16624128818512, iln2l = 2.026170940661134e-08;
            h = (iln2h*z - ia) + iln2l*z;
            h2 = h*h;
            te = ch[0] + h2*ch[2] + (h2*h2)*(ch[4] + h2*ch[6]);
            to = ch[1] + h2*(ch[3] + h2*ch[5]);
            r = sp.f*(te + h*to) + sm.f*(te - h*to);
            ub = (float)r;
          }
          return ub;
        }
    }
}
