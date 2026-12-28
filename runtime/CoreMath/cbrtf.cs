// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/cbrt/cbrtf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded cubic root of binary32 value.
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

    public static unsafe class CoreMathCbrtf
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_cbrtf(float x){
          DoubleTable escale = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u728B\uF98D\u28A2\u3FF4\u6E3D\uA53D\u65FE\u3FF9")); /* double escale[3]: 3 values */
          b32u32_u t = new() { f = x};
          uint u = t.u, au = u<<1, sgn = u>>31, e = au>>24;
          if((au<1u<<24 || au>=0xffu<<24)){
            if(au>=0xffu<<24) return x + x; /* inf, nan */
            if(au==0) return x; /* +-0 */
            int nz = __builtin_clz(au) - 7;  /* subnormal */
            au <<= nz;
            e -= (uint)(nz-1);
          }
          uint mant = au&0xffffff;
          b64u64_u cvt1 = new() { u = (ulong)mant<<28|((ulong)0x3ff<<52)};
          e += 899;
          uint et = e/3, it = e%3;
          ulong isc = asuint64(escale[it]);
          isc += (ulong)(et - 342)<<52;
          isc |= (ulong)sgn<<63;
          b64u64_u cvt2 = new() { u = isc};
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\uA5D5\u352E\u319D\u3FE2\u8D1A\uEE25\u7AD8\u3FE6\uBAD9\uDF9C\u342E\uBFD9\u0A75\uFC51\u6388\u3FCB\u9E2F\u5559\u0024\uBFB6\u92C4\u9361\uB096\u3F97\u8BF8\u187E\u5577\uBF6E\uC34E\u81D6\u69EF\u3F31")); /* double c[]: 8 values */
          double z = cvt1.f, r0 = -0.024975246527242426/z, z2 = z*z, z4 = z2*z2;
          double f = ((c[0] + z*c[1]) + z2*(c[2] + z*c[3])) + z4*((c[4] + z*c[5]) + z2*(c[6] + z*c[7])) + r0;
          double r = f * cvt2.f;
          float ub = (float)r, lb = (float)(r - cvt2.f*1.4182e-9);
          if((ub==lb)){
            cvt2.f = r;
            return ub;
          }
          const double u0 = -13.34654827009379;
          double h = f*f*f - z;
          f -= (f*r0*u0)*h;
          r = f * cvt2.f;
          cvt1.f = r;
          ub = (float)r;
          long m0 = (long)(cvt1.u<<19), m1 = m0>>63;
          if(((m0^m1)<((long)1<<31))){
            cvt1.u = (cvt1.u + ((ulong)1<<31))&(ulong)0xffffffff00000000UL;
            ub = (float)cvt1.f;
          }
          return ub;
        }
    }
}
