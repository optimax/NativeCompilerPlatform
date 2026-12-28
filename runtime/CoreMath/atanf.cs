// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/atan/atanf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arc-tangent of binary32 value.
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

    public static unsafe class CoreMathAtanf
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_atanf(float x){
          const double pi2 = 1.5707963267948966;
          b32u32_u t = new() { f = x};
          int e = (int)((t.u>>23)&0xff), gt = e>=127 ? 1 : 0;
          uint ta = t.u & 0x7fffffff;
          if((ta >= 0x4c700518u)) { // |x| >= 62919776.0
            if (ta > 0x7f800000u) return x + x; // nan
            return (float)__builtin_copysign(pi2,(double)x); // inf or |x| >= 62919776.0
          }
          if ((e<127-13)){ // |x| < 2^-13
            if ((e<127-25)){ // |x| < 2^-25
              if((t.u<<1) == 0) return x;
              float res = __builtin_fmaf(-x, __builtin_fabsf(x), x);
              return res;
            }
            return __builtin_fmaf(-0.3333333432674408f*x, x*x, x);
          }
          /* now |x| >= 0.0001220703125 */
          double z = x;
          if (gt != 0) z = 1/z; /* gt is non-zero for |x| >= 1 */
          double z2 = z*z, z4 = z2*z2, z8 = z4*z4;
          /* polynomials generated using rminimax
             (https://gitlab.inria.fr/sfilip/rminimax) with the following command:
             ./ratapprox --function="atan(x)" --dom=[0.000122070,1] --num=[x,x^3,x^5,x^7,x^9,x^11,x^13] --den=[1,x^2,x^4,x^6,x^8,x^10,x^12] --output=atanf.sollya --log
             (see output atanf.sollya)
             The coefficient cd[0] was slightly reduced from the original value
             0.33000489885804146 to avoid an exceptional case for |x| = 0.06905200332403183
             and rounding to nearest.
          */
          DoubleTable cn = new DoubleTable(Intrinsics.ConstantData("\u5D67\uDE07\u1ECC\u3FD5\uF2F2\u5637\u76BB\u3FEA\uDE88\uED20\u1E0E\u3FE8\uD11D\uCA67\u76C8\u3FD3\u2AC6\u6920\uEC7B\u3FAA\uC73E\u99AC\u5618\u3F69\uE600\u5B67\uF9FA\u3EFB")); /* double cn[]: 7 values */
          DoubleTable cd = new DoubleTable(Intrinsics.ConstantData("\u5D66\uDE07\u1ECC\u3FD5\u2D28\u7B39\uFBDD\u3FED\u0000\u0000\u0000\u3FF0\u9B54\uF0E8\uD22B\u3FDF\u6282\u8B57\u91FF\u3FBD\u9BB0\u99FC\u53EA\u3F86\u340A\uC202\uE7FC\u3F31")); /* double cd[]: 7 values */
          double cn0 = cn[0] + z2*cn[1];
          double cn2 = cn[2] + z2*cn[3];
          double cn4 = cn[4] + z2*cn[5];
          double cn6 = cn[6];
          cn0 += z4*cn2;
          cn4 += z4*cn6;
          cn0 += z8*cn4;
          cn0 *= z;
          double cd0 = cd[0] + z2*cd[1];
          double cd2 = cd[2] + z2*cd[3];
          double cd4 = cd[4] + z2*cd[5];
          double cd6 = cd[6];
          cd0 += z4*cd2;
          cd4 += z4*cd6;
          cd0 += z8*cd4;
          double r = cn0/cd0;
          if (gt == 0) return (float)r; /* for |x| < 1, (float) r is correctly rounded */

          const double PI_OVER2_H = 1.5625, PI_OVER2_L = 0.008296326794896619; // the C's macros
          /* now r approximates atan(1/x), we use atan(x) + atan(1/x) = sign(x)*pi/2,
             where PI_OVER2_H + PI_OVER2_L approximates pi/2.0
             With sign(z)*L + (-r + sign(z)*H), it fails for x=6540.14501953125 and
             rounding upward.
             With sign(z)*PI - r, where PI is a double approximation of pi to nearest,
             it fails for x=1.8670953512191772 and rounding upward. */
          r = (__builtin_copysign(PI_OVER2_L, z) - r) + __builtin_copysign(PI_OVER2_H, z);
          return (float)r;
        }
    }
}
