// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/cbrt/cbrt.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded cubic root of binary64 value.
//
// Copyright (c) 2021-2022 Alexei Sibidanov.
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

    public static unsafe class CoreMathCbrt
    {
        // (The C's get_rounding_mode and set_flags, which read the rounding mode and save and restore the exception flags,
        // are not here: .NET rounds to nearest, the C's mode 0, and has no flags.)

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_cbrt(double x)
        {
          DoubleTable escale = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u728B\uF98D\u28A2\u3FF4\u6E3D\uA53D\u65FE\u3FF9")); /* double escale[3]: 3 values */
          /* the polynomial c0+c1*x+c2*x^2+c3*x^3 approximates x^(1/3) on [1,2]
             with maximal error < 9.2e-5 (attained at x=2) */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\uEF9C\uBCCF\uB0BA\u3FE1\u1DA5\uE94D\uC9A3\u3FE2\uDDBA\uB1A1\uDC30\uBFC4\u9B07\uE4EC\uA8D3\u3F97")); /* double c[]: 4 values */
          const double u0 = 0.3333333333333333, u1 = 0.2222222222222222;
          DoubleTable rsc = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0\u0000\u0000\u0000\u3FE0\u0000\u0000\u0000\uBFE0\u0000\u0000\u0000\u3FD0\u0000\u0000\u0000\uBFD0")); /* double rsc[]: 6 values */
          DoubleTable off = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3CA0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000")); /* double off[]: 4 values */
          uint rm = 0; // the C's get_rounding_mode: 0 for rounding to nearest, .NET's (other values for directed roundings)
          b64u64_u cvt0 = new() { f = x};
          ulong hx = cvt0.u, mant = hx&((~(ulong)0)>>12), sign = hx>>63;
          uint e = (uint)((hx>>52)&0x7ff);
          if((((e+1)&0x7ff)<2)){
            ulong ix = hx&((~(ulong)0)>>1);
            if(e==0x7ff||ix==0) return x + x; /* 0, inf, nan: we return x + x instead of simply x,
                                                 to that for x a signaling NaN, it correctly triggers
                                                 the invalid exception. */
            /* use __builtin_clzll otherwise ix might be truncated to 32 bits
               on 32-bit processors */
            int nz = __builtin_clzll(ix) - 11;  /* subnormal */
            mant <<= nz;
            mant &= (~((ulong)0))>>12;
            e -= (uint)(nz - 1);
          }
          e += 3072;
          b64u64_u cvt1 = new() { u = mant|((ulong)0x3ff<<52)}, cvt5 = new() { u = cvt1.u};
          uint et = e/3, it = e%3;
          /* 2^(3k+it) <= x < 2^(3k+it+1), with 0 <= it <= 3 */
          cvt5.u += (ulong)it<<52;
          cvt5.u |= sign<<63;
          double zz = cvt5.f;
          /* cbrt(x) = cbrt(zz)*2^(et-1365) where 1 <= |zz| < 8 */
          ulong isc = asuint64(escale[it]); // the C reads the table's bits through a pointer
          isc |= sign<<63;
          b64u64_u cvt2 = new() { u = isc};
          double z = cvt1.f;
          /* cbrt(zz) = cbrt(z)*isc, where isc encodes 1, 2^(1/3) or 2^(2/3),
             and 1 <= z < 2 */
          double r = 1/z, rr = r*rsc[it<<1|sign], z2 = z*z;
          double c0 = c[0] + z*c[1], c2 = c[2] + z*c[3];
          double y = c0 + z2*c2, y2 = y*y;
          /* y is an approximation of z^(1/3) */
          double h = y2*(y*r) - 1;
          /* h determines the error between y and z^(1/3) */
          y -= (h*y)*(u0 - u1*h);
          /* The correction y -= (h*y)*(u0 - u1*h) corresponds to a cubic variant
             of Newton's method, with the function f(y) = 1-z/y^3.0 */
          y *= cvt2.f;
          /* Now y is an approximation of zz^(1/3),
             and rr an approximation of 1/zz. We now perform another iteration of
             Newton-Raphson, this time with a linear approximation only. */
          y2 = y*y; double y2l = __builtin_fma(y,y,-y2);
          /* y2 + y2l = y^2 exactly */
          double y3 = y2*y, y3l = __builtin_fma(y,y2,-y3) + y*y2l;
          /* y3 + y3l approximates y^3 with about 106 bits of accuracy */
          h = ((y3 - zz) + y3l)*rr;
          double dy = h*(y*u0);
          /* the approximation of zz^(1/3) is y - dy */
          double y1 = y - dy;
          dy = (y - y1) - dy;
          /* the approximation of zz^(1/3) is now y1 + dy, where |dy| < 1/2 ulp(y)
             (for rounding to nearest) */
          double ady = __builtin_fabs(dy);
          /* For directed roundings, ady0 is tiny when dy is tiny, or ady0 is near
             from ulp(1);
             for rounding to nearest, ady0 is tiny when dy is near from 1/2 ulp(1),
             or from 3/2 ulp(1). */
          double ady0 = __builtin_fabs(ady - off[rm]);
          double ady1 = __builtin_fabs(ady - (2.220446049250313e-16+off[rm]));
          if((ady0<2.6469779601696886e-23 || ady1<2.6469779601696886e-23)){
            y2 = y1*y1; y2l = __builtin_fma(y1,y1,-y2);
            y3 = y2*y1; y3l = __builtin_fma(y1,y2,-y3) + y1*y2l;
            h = ((y3 - zz) + y3l)*rr;
            dy = h*(y1*u0);
            y = y1 - dy;
            dy = (y1 - y) - dy;
            y1 = y;
            ady = __builtin_fabs(dy);
            ady0 = __builtin_fabs(ady - off[rm]);
            ady1 = __builtin_fabs(ady - (2.220446049250313e-16+off[rm]));
            if((ady0<3.1554436208840472e-30 || ady1<3.1554436208840472e-30)){
              double azz = __builtin_fabs(zz);
              if(azz == 3.2146036897957497) // ~ 1.4758508835342132
        	y1 = __builtin_copysign(1.4758508835342132, zz);
              if(azz == 6.531417795099968) // ~ 1.86925759992312
        	y1 = __builtin_copysign(1.86925759992312, zz);
              if(rm>0){
        	DoubleRows wlist = new DoubleRows(Intrinsics.ConstantData("\u22DB\uD7F0\uA9CC\u3FF3\u9B93\u60BA\u2361\u3FF1\uC6FE\u2FAA\u845D\u3FF7\uE49C\uE657\u3115\u3FF2\uBE71\u1CBB\u1EF8\u3FFD\uCF5A\u44CD\u88FB\u3FF3\u987C\u4F62\uA201\u4000\uC1E8\uF47D\u6BCB\u3FF4\u5501\u044A\uE18A\u400F\uC904\uFEC9\u5DEC\u3FF9\u147B\uC803\u6BB8\u401A\u01DE\u5A64\u0533\u3FFE\u1CBD\u8A03\uC853\u401A\u8DE8\u8709\u281D\u3FFE"), 2); /* double wlist[][2]: 14 values */
        	for(int i=0;i<7;i++){
        	  if(azz == wlist[i][0])
        	    y1 = __builtin_copysign(wlist[i][1] + ((rm+sign == 2) ? 2.220446049250313e-16 : 0), zz);
        	}
              }
            }
          }
          b64u64_u cvt3 = new() { f = y1};
          cvt3.u += (ulong)(et - 342 - 1023)<<52;
          long m0 = (long)(cvt3.u<<30), m1 = m0>>63;
          if(((ulong)(m0^m1)<=(1UL<<30))){
            b64u64_u cvt4 = new() { f = y1};
            cvt4.u = (cvt4.u + (1UL<<15))&0xffffffffffff0000UL;
            if( __builtin_fabs((cvt4.f - y1) - dy) < 8.673617379884035e-19 || __builtin_fabs(zz) == 1.0 ){
              cvt3.u = (cvt3.u + (1UL<<15))&0xffffffffffff0000UL;
              // (the C restores the exception flags it saved: .NET has none)
            }
          }
          return cvt3.f;
        }
    }
}
