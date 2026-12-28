// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/log10/log10f.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded radix-10 logarithm function for binary32 value.
//
// Copyright (c) 2022-2026 Alexei Sibidanov <sibid@uvic.ca>.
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

    public static unsafe class CoreMathLog10f
    {
        static float as_special(float x){
          b32u32_u t = new() { f = x};
          uint ux = t.u, ax = ux<<1;
          if(ax == 0u){ // x = +/-0.0
            t.u = 0x1ffu<<23; // (C raises FE_DIVBYZERO, which .NET does not have)
            return t.f;
          }
          if(ux == 0x7f800000u) return x; // x=+inf
          if(ax > 0xff000000u) return x + x; // x=nan
          t.u = 0x1ff8u<<19; // (C raises FE_INVALID, which .NET does not have)
          return t.f; // x<0
        }

        /// <summary>The C's st[k].u: the bits of 10^n at k = (bits of 10^n >> 24) mod 16, 0 elsewhere.</summary>
        static uint st_u(uint k) => k switch
        {
            0 => asuint(10000000000.0f), 1 => asuint(10.0f), 2 => asuint(100.0f), 3 => 0u, 4 => asuint(1000.0f), 5 => 0u,
            6 => asuint(10000.0f), 7 => asuint(100000.0f), 8 => 0u, 9 => asuint(1000000.0f), 10 => 0u, 11 => asuint(10000000.0f),
            12 => asuint(100000000.0f), 13 => 0u, 14 => asuint(1000000000.0f), _ => asuint(1.0f),
        };

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_log10f(float x){
          // reciprocal of 1+i/64 (i=0.0.64) rounded to 29 bits
          DoubleTable tr = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\u81F8\u3FEF\u0000\uF000\u07C1\u3FEF\u0000\uAC00\u9131\u3FEE\u0000\u1E00\u1E1E\u3FEE\u0000\u7700\uAE60\u3FED\u0000\u1D00\u41D4\u3FED\u0000\u8900\uD856\u3FEC\u0000\u1C00\u71C7\u3FEC\u0000\u0400\u0E07\u3FEC\u0000\u1500\uACF9\u3FEB\u0000\uB500\u4E81\u3FEB\u0000\uBD00\uF286\u3FEA\u0000\u6000\u98EF\u3FEA\u0000\u1A00\u41A4\u3FEA\u0000\u9500\uEC8E\u3FE9\u0000\u9A00\u9999\u3FE9\u0000\uFD00\u48B0\u3FE9\u0000\u9000\uF9C1\u3FE8\u0000\u0F00\uACB9\u3FE8\u0000\u1800\u6186\u3FE8\u0000\u1800\u1818\u3FE8\u0000\u4100\uD05F\u3FE7\u0000\u8100\u8A4C\u3FE7\u0000\u7400\u45D1\u3FE7\u0000\u5C00\u02E0\u3FE7\u0000\u1700\uC16C\u3FE6\u0000\u1700\u8168\u3FE6\u0000\u5900\u42C8\u3FE6\u0000\u6000\u0581\u3FE6\u0000\u2C00\uC988\u3FE5\u0000\u3100\u8ED2\u3FE5\u0000\u5500\u5555\u3FE5\u0000\uEB00\u1D07\u3FE5\u0000\uA700\uE5E0\u3FE4\u0000\uA000\uAFD6\u3FE4\u0000\u4800\u7AE1\u3FE4\u0000\u6500\u46F8\u3FE4\u0000\u1400\u1414\u3FE4\u0000\uBD00\uE22C\u3FE3\u0000\u1400\uB13B\u3FE3\u0000\u1400\u8138\u3FE3\u0000\uFB00\u521C\u3FE3\u0000\u4A00\u23E3\u3FE3\u0000\uBE00\uF684\u3FE2\u0000\u4E00\uC9FB\u3FE2\u0000\u2A00\u9E41\u3FE2\u0000\uB900\u7350\u3FE2\u0000\u9200\u4924\u3FE2\u0000\u8100\u1FB7\u3FE2\u0000\u7E00\uF704\u3FE1\u0000\uAE00\uCF06\u3FE1\u0000\u6100\uA7B9\u3FE1\u0000\u1200\u8118\u3FE1\u0000\u5F00\u5B1E\u3FE1\u0000\u1100\u35C8\u3FE1\u0000\u1100\u1111\u3FE1\u0000\u6C00\uECF5\u3FE0\u0000\u5000\uC971\u3FE0\u0000\u0A00\uA681\u3FE0\u0000\u0800\u8421\u3FE0\u0000\uD300\u624D\u3FE0\u0000\u1000\u4104\u3FE0\u0000\u8100\u2040\u3FE0\u0000\u0000\u0000\u3FE0")); /* double tr[]: 65 values */
          // logarithms of the reciprocals with offset
          DoubleTable tl = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBD12\u0DFA\u8931\u9476\u3F7B\uD11B\u9C96\u5E90\u3F8B\u1E08\u59ED\u5F4F\u3F94\u8BC1\u2CBD\uF5F9\u3F9A\uDCDE\uA606\uBA01\u3FA0\u29CD\u9B9A\uED11\u3FA3\uED14\u4298\u1483\u3FA7\u564C\uD983\u30A9\u3FAA\u0665\u1267\u41D5\u3FAD\u5442\uC0F6\u2428\u3FB0\uCB67\u44EE\uA234\u3FB1\u4BDD\u543F\u1B30\u3FB3\uFC2D\uD39B\u8F3E\u3FB4\uE34B\u49A0\uFE80\u3FB5\u9F30\u0A6A\u6914\u3FB7\u8BDB\u36C9\uCF18\u3FB8\u40CA\uD555\u30A9\u3FBA\u8167\uD1EE\u8DE4\u3FBB\uA20F\u202C\uE6E4\u3FBC\uCD30\uACCA\u3BC1\u3FBE\uAAFD\u83B5\u8C96\u3FBF\u9A03\u68CA\u6CBD\u3FC0\uF6C5\uF19D\u1142\u3FC1\uA913\u1FA7\uB3E7\u3FC1\u4677\uD37A\u54B4\u3FC2\uBE9C\u912C\uF3B6\u3FC2\u581A\u8311\u90F6\u3FC3\uC53D\u7FFF\u2C7E\u3FC4\u8CD1\u08C7\uC658\u3FC4\u1BEA\u5075\u5E8C\u3FC5\uC36C\u45DE\uF524\u3FC5\u1195\u8C3F\u8A28\u3FC6\u0CAD\u7BDF\u1DA1\u3FC7\uAF6E\u3608\uAF97\u3FC7\u250E\u952A\u4011\u3FC8\uE9F4\u37A7\uCF18\u3FC8\u436A\u891E\u5CB2\u3FC9\u6974\uB0F8\uE8E7\u3FC9\uB121\uAA5D\u73BE\u3FCA\u5867\u3945\uFD3E\u3FCA\uD985\uF060\u856C\u3FCB\u1F90\u34DE\u0C51\u3FCC\uC934\u371B\u91F1\u3FCC\u3EE8\uFFCD\u1652\u3FCD\u5E09\u6F63\u997C\u3FCD\u0ED0\u3AB9\u1B73\u3FCE\uC7EB\uEADA\u9C3C\u3FCE\uA29A\uEC43\u1BDE\u3FCF\uA392\u7A5F\u9A5E\u3FCF\u2EF5\u5AC0\u0BE0\u3FD0\uA29E\u4D81\u4A05\u3FD0\u57C5\u8359\u87A0\u3FD0\u94E1\u5709\uC4B4\u3FD0\uFE1B\u1AA1\u0143\u3FD1\u8DA2\u08B9\u3D4F\u3FD1\uB85C\u53ED\u78DA\u3FD1\u9D22\u1E9F\uB3E7\u3FD1\uDEB7\u7DEF\uEE77\u3FD1\uE205\u7B48\u288D\u3FD2\uE469\u0F52\u622B\u3FD2\u62DE\u2A4C\u9B52\u3FD2\u0F4A\uB0E3\uD404\u3FD2\uFBAF\u78F3\u0C44\u3FD3\u78DF\u509F\u4413\u3FD3")); /* double tl[]: 65 values */
          // 10^n
          // (the C's table st[] of these floats, read as their bits: st_u)
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u5067\u15D3\uCB7B\u3FDB\uCBAF\uCD29\uCBB1\uBFCB\uCE4E\u2624\u870E\u3FC2")); /* double b[]: 3 values */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\uE50E\u1526\uCB7B\u3FDB\uE53D\u1526\uCB7B\uBFCB\u3FA2\u636F\u87A7\u3FC2\u14B3\u146A\uCB7B\uBFBB\u19CB\u7D52\u3C62\u3FB6\u762D\u36C8\u8807\uBFB2\u961A\uF913\uC1EC\u3FAF")); /* double c[]: 7 values */
          // ln(2)/ln(10)
          const double ln10 = 0.3010299956639812, ln10h = 0.30102999566398125, ln10l = -5.8314879359043e-17;
          b32u32_u t = new() { f = x};
          uint ux = t.u;
          if((ux >= 0x7f800000u)) return as_special(x); // <=-0, nan, inf
          if((ux == st_u((ux>>24)&0xf))) { // x = 10^n
            uint je = (uint)(((int)ux>>23) - 126);
            je = (je*0x4d104d4)>>28;
            return je;
          }
          if((ux <  0x00800000u)){
            if((ux == 0u)) return as_special(x); // x=+0
            // subnormal
            int n = __builtin_clz(ux) - 8;
            ux <<= n;
            ux -= (uint)(n<<23);
          }
          int e = ((int)ux>>23)-127;
          long m = ux&((1<<23)-1), j = (m + (1<<(23-7)))>>(23-6);
          b64u64_u tz = new() { u = (ulong)(m<<(52-23))|(0x3ffUL<<52)};
          double z = tz.f*tr[j] - 1, z2 = z*z;
          double r = ((e*ln10 + tl[j]) + z*b[0]) + z2*(b[1] + z*b[2]);
          float ub = (float)r, lb = (float)(r + 9.802997302799099e-11);
          if((ub != lb)){
            double f = z*((c[0] + z*c[1]) + z2*((c[2] + z*c[3]) + z2*(c[4] + z*c[5] + z2*c[6])));
            f += ln10l*e;
            f += tl[j]-tl[0];
            double el = e*ln10h;
            r = el + f;
            ub = (float)r;
            tz.f = r;
            if((((tz.u)&((1<<28)-1)) == 0) ){
              double dr = (el - r) + f;
              r += dr*32;
              ub = (float)r;
            }
          }
          return ub;
        }
    }
}
