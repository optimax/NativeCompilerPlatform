// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/acos/acosf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arc-cosine function for binary32 value.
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

    public static unsafe class CoreMathAcosf
    {
        static float as_special(float x){
          const float pih = 3.1415927410125732f, pil = -5.960464477539063e-08f;
          b32u32_u t = new() { f = x};
          if(t.u == (0x7fu<<23)) return 0.0f; // x=1
          if(t.u == (0x17fu<<23)) return pih + pil;  // x=-1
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
        public static float cr_acosf(float x){
          const double pi2 = 1.5707963267948966; // approximates pi/2
          DoubleTable o = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u2D18\u5444\u21FB\u4009")); /* double o[]: 2 values */
          double xs = x, r;
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          if((ax>=0x7f<<24)) return as_special(x);
          if((ax<0x7ec2a1dcu)){ // |x| < 0.8801411390304565
            DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\uCCB8\uFFD9\uFFFF\u3FEF\u8007\u9483\u555C\u3FC5\u20FA\u4B7C\u2DED\u3FB3\u309E\uF703\u566D\u3FA8\uC9A3\u59BE\u80C9\uBF99\u8344\u0499\u6FBB\u3FE5\u9F52\uE4C4\u03D8\uC014\u11EA\uE9F3\u06C3\u403B\uC21F\uC4E2\uEA97\uC059\uC61B\u261C\u00B8\u4072\uA5C7\u2799\u274C\uC082\u19D3\u59CC\u558A\u408A\u9FF0\u6A52\uCA4B\uC08A\uF813\u4703\u2874\u4082\u2228\u0B32\u7DBB\uC06D\u0105\u8C0C\uC201\u4045")); /* double b[]: 16 values */
            /* avoid spurious underflow */
            if ((ax < 0x40000000u)) { // |x| < 2^-63
              const float pi2h = 1.5707963705062866f, pi2l = -4.371138828673793e-08f;
              return pi2h + pi2l;
            }
            double z = xs, z2 = z*z, z4 = z2*z2, z8 = z4*z4, z16=z8*z8;
            r = z*((((b[0] + z2*b[1]) + z4*(b[2] + z2*b[3])) + z8*((b[4] + z2*b[5]) + z4*(b[6] + z2*b[7]))) +
        		  z16*(((b[8] + z2*b[9]) + z4*(b[10] + z2*b[11])) + z8*((b[12] + z2*b[13]) + z4*(b[14] + z2*b[15]))));
            float ub = (float)(1.5707963270725467 - r), lb = (float)(1.5707963265172467 - r);
            if(ub==lb) return ub;
          }
          // accurate path
          if(ax<(0x7eu<<24)){
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u529C\u5555\u5555\u3FC5\uE0DD\u3337\u3333\u3FB3\u465E\uB3B4\uDB6D\u3FA6\uC306\uE13A\u1C72\u3F9F\u6BC4\uEBE0\uE89C\u3F96\u9094\uF528\uC6DC\u3F91\u6315\uCC7C\u6DBB\u3F8C\uE996\u2615\uF8DC\u3F88\u15E8\uB7BF\u5833\u3F7A\u665C\uACE1\u3F44\u3F94\u1C73\uDF88\uFB17\uBF90\uB2D6\uC026\u7520\u3FA0")); /* double c[]: 12 values */
            if(t.u == 0x328885a3u) return 1.5707963705062866f + 2.9802322387695312e-08f;
            if(t.u == 0x39826222u) return 1.5705476999282837f + 2.9802322387695312e-08f;
            double x2 = xs*xs;
            r = (pi2 - xs) - (xs*x2)*poly12(x2, c);
          } else {
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u3BCB\u667F\uA09E\u3FF6\u2DB9\uDDFF\u2B7D\u3FBE\u2DBC\u7AB4\u2724\u3F9B\u0744\uCC4E\u2995\u3F80\uC8EA\u276E\uFFB0\u3F65\u8DEC\u5A92\u3388\u3F50\uF8C7\uBE23\u11F2\u3F39\u37FD\u5D24\uC3C5\u3F24\uB461\uE1D7\uF477\u3F0A\u7DCB\uDFF6\uBD6B\u3F0A\uFA28\u86D0\u717E\uBEF1\u6023\u6DE4\uFF52\u3EF6")); /* double c[]: 12 values */
            double bx = __builtin_fabs(xs);
            double z = 1.0 - bx;
            double s = __builtin_copysign(__builtin_sqrt(z), xs);
            r = o[t.u>>31] + s*poly12(z, c);
          }
          return (float)r;
        }
    }
}
