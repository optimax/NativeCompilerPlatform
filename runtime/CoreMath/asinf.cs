// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/asin/asinf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arc-sine function for binary32 value.
//
// Copyright (c) 2023 Alexei Sibidanov.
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

    public static unsafe class CoreMathAsinf
    {
        static float as_special(float x){
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          if(ax>(0xffu<<24)) return x + x; // nan
          return 0.0f/0.0f; // to raise FE_INVALID
        }

        static double poly12(double z, DoubleTable c){
          double z2 = z*z, z4 = z2*z2;
          double c0 = c[0] + z*c[1];
          double c2 = c[2] + z*c[3];
          double c4 = c[4] + z*c[5];
          double c6 = c[6] + z*c[7];
          double c8 = c[8] + z*c[9];
          double c10 = c[10] + z*c[11];
          c0 += c2*z2;
          c4 += c6*z2;
          c8 += z2*c10;
          c0 += z4*(c4 + z4*c8);
          return c0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_asinf(float x){
          const double pi2 = 1.5707963267948966;
          double xs = x, r;
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          if((ax>0x7f<<24)) return as_special(x);
          if((ax<0x7ec29000u)){ // |x| < 1.4902900457382202
            if ((ax<115<<24)) { // |x| < 0.000244140625
              return __builtin_fmaf(x, 2.9802322387695312e-08f, x);
            }
            DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u0005\u0000\u0000\u3FF0\u105D\uAECA\u5557\u3FC5\u7D12\uC3DB\u314E\u3FB3\u6F92\u8A5A\u7573\u3FA7\u8538\uCE1C\uD5F7\u3F75\u40F0\uD587\u05C6\u3FD6\u73C6\u732D\u728B\uC005\u51EB\u70F1\u1521\u402F\u992E\uA3CA\u962E\uC04F\u75A0\uE173\u1971\u4067\uA230\u2B4B\u6051\uC078\uDB14\u8D4B\u6A3B\u4082\u8B51\uA569\u6F2E\uC083\uFA2E\u2AEB\u3D72\u407B\u1289\u703B\uCF89\uC066\u5E2D\uF6A6\u518A\u4041")); /* double b[]: 16 values */
            double z = xs, z2 = z*z, z4 = z2*z2, z8 = z4*z4, z16 = z8*z8;
            r = z*((((b[0] + z2*b[1]) + z4*(b[2] + z2*b[3])) + z8*((b[4] + z2*b[5]) + z4*(b[6] + z2*b[7]))) +
        		  z16*(((b[8] + z2*b[9]) + z4*(b[10] + z2*b[11])) + z8*((b[12] + z2*b[13]) + z4*(b[14] + z2*b[15]))));
            float ub = (float)r, lb = (float)(r - z*9.015999891115456e-10);
            if(ub==lb) return ub;
          }
          if(ax<(0x7eu<<24)){
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u529C\u5555\u5555\u3FC5\uE0DD\u3337\u3333\u3FB3\u465E\uB3B4\uDB6D\u3FA6\uC306\uE13A\u1C72\u3F9F\u6BC4\uEBE0\uE89C\u3F96\u9094\uF528\uC6DC\u3F91\u6315\uCC7C\u6DBB\u3F8C\uE996\u2615\uF8DC\u3F88\u15E8\uB7BF\u5833\u3F7A\u665C\uACE1\u3F44\u3F94\u1C73\uDF88\uFB17\uBF90\uB2D6\uC026\u7520\u3FA0")); /* double c[]: 12 values */
            double z = xs, z2 = z*z, c0 = poly12(z2, c);
            r = z + (z*z2)*c0;
          } else {
            if((ax == 0x7e55688au)) return __builtin_copysignf(0.7299242615699768f, x) + __builtin_copysignf(1.4901161193847656e-08f, x);
            if((ax == 0x7e107434u)) return __builtin_copysignf(0.5611220598220825f, x) + __builtin_copysignf(1.4901161193847656e-08f, x);
            double bx = __builtin_fabs(xs);
            double z = 1.0 - bx;
            double s = __builtin_sqrt(z);
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u3BCB\u667F\uA09E\u3FF6\u2DB9\uDDFF\u2B7D\u3FBE\u2DBC\u7AB4\u2724\u3F9B\u0744\uCC4E\u2995\u3F80\uC8EA\u276E\uFFB0\u3F65\u8DEC\u5A92\u3388\u3F50\uF8C7\uBE23\u11F2\u3F39\u37FD\u5D24\uC3C5\u3F24\uB461\uE1D7\uF477\u3F0A\u7DCB\uDFF6\uBD6B\u3F0A\uFA28\u86D0\u717E\uBEF1\u6023\u6DE4\uFF52\u3EF6")); /* double c[]: 12 values */
            r = pi2 - s*poly12(z, c);
            r = __builtin_copysign(r, xs);
          }
          return (float)r;
        }
    }
}
