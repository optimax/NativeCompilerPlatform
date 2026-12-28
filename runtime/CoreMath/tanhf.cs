// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/tanh/tanhf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded hyperbolic tangent function for binary32 value.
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

    public static unsafe class CoreMathTanhf
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_tanhf(float x){
          double z = x;
          b32u32_u t = new() { f = x};
          uint ux = t.u;
          int e = (int)((ux>>23)&0xff);
          if ((e==0xff)){
            if((ux<<9) != 0) return x + x; // x = nan
            FloatTable ir = new FloatTable(Intrinsics.ConstantData("\u0000\u3F80\u0000\uBF80")); /* float ir[]: 2 values */
            return ir[ux>>31]; // x = +-inf
          }
          if ((e<115)){ // |x| < 2^-13
            if ((e<102)){ // |x| < 2^-26
              if(((ux<<1)==0)) return x;
              float res = __builtin_fmaf(-x, __builtin_fabsf(x), x);
              return res;
            }
            float x2 = x*x;
            return __builtin_fmaf(x, -0.3333333432674408f*x2, x);
          }
          if((ux<<1)>(0x41102cb3u<<1))
            return __builtin_copysignf(1.0f, x) - __builtin_copysignf(2.9802322387695312e-08f, x);
          double z2 = z*z, z4 = z2*z2, z8 = z4*z4;
          DoubleTable cn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u2D33\uB8B7\u0877\u3FC3\u9E5E\u09AE\u94AA\u3F76\uB729\u77AB\u1013\u3F14\u0018\uB1DB\u0392\u3E9E\u46F7\u56E5\u5337\u3E12\uAE8A\uABE6\u62E5\u3D6D\u82DE\u5341\u06BE\u3C9B")); /* double cn[]: 8 values */
          DoubleTable cd = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\uEBEA\u31B0\uD991\u3FDE\u5A69\uD6C9\uD27E\u3FA0\u9FCC\uCA0E\uCBDA\u3F47\u578E\uB892\u4E60\u3EDB\u71AB\u7C5C\u6F70\u3E5A\uD94C\u6E2C\u5A8B\u3DC3\uAA01\u0677\uA823\u3D0C")); /* double cd[]: 8 values */
          double n0 = cn[0] + z2*cn[1], n2 = cn[2] + z2*cn[3], n4 = cn[4] + z2*cn[5], n6 = cn[6] + z2*cn[7];
          n0 += z4*n2;
          n4 += z4*n6;
          n0 += z8*n4;
          double d0 = cd[0] + z2*cd[1], d2 = cd[2] + z2*cd[3], d4 = cd[4] + z2*cd[5], d6 = cd[6] + z2*cd[7];
          d0 += z4*d2;
          d4 += z4*d6;
          d0 += z8*d4;
          double r = z*n0/d0;
          return (float)r;
        }
    }
}
