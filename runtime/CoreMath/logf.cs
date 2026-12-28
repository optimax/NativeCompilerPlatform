// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/log/logf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded logarithm function for binary32 value.
//
// Copyright (c) 2023-2026 Alexei Sibidanov and Paul Zimmermann.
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

    public static unsafe class CoreMathLogf
    {
        static float as_special(float x){
          b32u32_u t = new() { f = x};
          uint ux = t.u, ax = ux<<1;
          if(ax == 0u){ // +/-0.0
            return -1.0f/0.0f; // to raise FE_DIVBYZERO
          }
          if(ux == 0x7f800000u) return x; // +inf
          if(ax > 0xff000000u) return x + x; // nan
          return 0.0f/0.0f; // to raise FE_INVALID and return nan
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_logf(float x){
          DoubleTable tr = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\u81F8\u3FEF\u0000\uF000\u07C1\u3FEF\u0000\uAC00\u9131\u3FEE\u0000\u1E00\u1E1E\u3FEE\u0000\u7700\uAE60\u3FED\u0000\u1D00\u41D4\u3FED\u0000\u8900\uD856\u3FEC\u0000\u1C00\u71C7\u3FEC\u0000\u0400\u0E07\u3FEC\u0000\u1500\uACF9\u3FEB\u0000\uB500\u4E81\u3FEB\u0000\uBD00\uF286\u3FEA\u0000\u6000\u98EF\u3FEA\u0000\u1A00\u41A4\u3FEA\u0000\u9500\uEC8E\u3FE9\u0000\u9A00\u9999\u3FE9\u0000\uFD00\u48B0\u3FE9\u0000\u9000\uF9C1\u3FE8\u0000\u0F00\uACB9\u3FE8\u0000\u1800\u6186\u3FE8\u0000\u1800\u1818\u3FE8\u0000\u4100\uD05F\u3FE7\u0000\u8100\u8A4C\u3FE7\u0000\u7400\u45D1\u3FE7\u0000\u5C00\u02E0\u3FE7\u0000\u1700\uC16C\u3FE6\u0000\u1700\u8168\u3FE6\u0000\u5900\u42C8\u3FE6\u0000\u6000\u0581\u3FE6\u0000\u2C00\uC988\u3FE5\u0000\u3100\u8ED2\u3FE5\u0000\u5500\u5555\u3FE5\u0000\uEB00\u1D07\u3FE5\u0000\uA700\uE5E0\u3FE4\u0000\uA000\uAFD6\u3FE4\u0000\u4800\u7AE1\u3FE4\u0000\u6500\u46F8\u3FE4\u0000\u1400\u1414\u3FE4\u0000\uBD00\uE22C\u3FE3\u0000\u1400\uB13B\u3FE3\u0000\u1400\u8138\u3FE3\u0000\uFB00\u521C\u3FE3\u0000\u4A00\u23E3\u3FE3\u0000\uBE00\uF684\u3FE2\u0000\u4E00\uC9FB\u3FE2\u0000\u2A00\u9E41\u3FE2\u0000\uB900\u7350\u3FE2\u0000\u9200\u4924\u3FE2\u0000\u8100\u1FB7\u3FE2\u0000\u7E00\uF704\u3FE1\u0000\uAE00\uCF06\u3FE1\u0000\u6100\uA7B9\u3FE1\u0000\u1200\u8118\u3FE1\u0000\u5F00\u5B1E\u3FE1\u0000\u1100\u35C8\u3FE1\u0000\u1100\u1111\u3FE1\u0000\u6C00\uECF5\u3FE0\u0000\u5000\uC971\u3FE0\u0000\u0A00\uA681\u3FE0\u0000\u0800\u8421\u3FE0\u0000\uD300\u624D\u3FE0\u0000\u1000\u4104\u3FE0\u0000\u8100\u2040\u3FE0\u0000\u0000\u0000\u3FE0")); /* double tr[]: 65 values */
          DoubleTable tl = new DoubleTable(Intrinsics.ConstantData("\u0628\u15CD\uB408\uBD23\uB514\u90FB\uC0A8\u3F8F\u0B98\u1E78\u829B\u3F9F\uC948\uF532\u7458\u3FA7\u4EF2\uC211\u0A30\u3FAF\uC7F7\u93BB\u41D7\u3FB3\u6172\u8D25\uF0D2\u3FB6\uCB89\u3A6A\u926D\u3FBA\uE90C\u722A\u2707\u3FBE\u896C\u7A90\uD77E\u3FC0\uF036\uF6FF\u9552\u3FC2\u7831\u6C5B\u4D2B\u3FC4\u8EE7\u6EE7\uFF30\u3FC5\uD41C\u0410\uAB89\u3FC7\u51C7\u9E34\u525A\u3FC9\uBB06\u4ED0\uF3C9\u3FCA\u9535\uC59A\u8FF7\u3FCC\uEDF9\u6D5A\u2707\u3FCE\u393E\u6B5E\uB918\u3FCF\u8E6D\uE38B\uA324\u3FD0\uA398\uACAB\u675C\u3FD1\u76EF\uFC0F\u2941\u3FD2\u1ABA\uBC31\uE8E2\u3FD2\u4373\u56B1\uA64C\u3FD3\u5C4C\uC31C\u618B\u3FD4\uF5B7\u874D\u1AAD\u3FD5\u0754\uBEA8\uD1BD\u3FD5\u1238\u1D33\u86C8\u3FD6\uCD90\uF6DB\u39D7\u3FD7\uAD4D\u3C82\uEAF8\u3FD7\u3FE4\u8581\u9A33\u3FD8\u1484\u1AA9\u4794\u3FD9\u95D5\uEDBF\uF323\u3FD9\u05D3\u9A42\u9CEC\u3FDA\u8CEC\u7C5C\u44F7\u3FDB\u1905\u9EA7\uEB4D\u3FDB\u97AB\uC69A\u8FF7\u3FDC\uE95F\u7F38\u32FE\u3FDD\uC22A\u0501\uD46A\u3FDD\u8511\u617E\u7442\u3FDE\u0476\u5EAF\u128F\u3FDF\uF0A8\u8DD8\uAF58\u3FDF\uCFC4\uA5ED\u2552\u3FE0\uDE05\u5C64\u723E\u3FE0\u2947\uE385\uBE72\u3FE0\u4B5C\u9D55\u09F3\u3FE1\uD4AE\uD2C4\u54C3\u3FE1\uC834\uB38B\u9EE6\u3FE1\u3F95\u5EF0\uE85F\u3FE1\uBE07\uD7FA\u3130\u3FE2\uAFE0\u1219\u795E\u3FE2\u8D50\uEC9C\uC0E9\u3FE2\u0F83\u337F\u07D7\u3FE3\uE098\u9CB4\u4E28\u3FE3\u28DE\uD42E\u93E0\u3FE3\u55BF\u6AD5\uD902\u3FE3\u7173\uE866\u1D8F\u3FE4\u5D87\uC1EC\u618B\u3FE4\u3D80\u5D30\uA4F8\u3FE4\u5A75\u127F\uE7D8\u3FE4\uC470\u26DB\u2A2D\u3FE5\uF25E\uD597\u6BF9\u3FE5\u9DF2\u4CB5\uAD40\u3FE5\u153A\uA928\uEE02\u3FE5\u38B4\uFEFA\u2E42\u3FE6")); /* double tl[]: 65 values */
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u42EA\u0063\u0000\u3FF0\u3977\u7FDC\u001F\uBFE0\uE9CF\uE5CA\u54A4\u3FD5")); /* double b[]: 3 values */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFE0\u71CA\u5555\u5555\u3FD5\u2D85\u0000\u0000\uBFD0\uC963\u87D0\u9999\u3FC9\uA8BB\u4059\u5555\uBFC5\uA38F\uCF71\u4AEB\u3FC2\uD758\u3915\u01C7\uBFC0")); /* double c[]: 7 values */
          b32u32_u t = new() { f = x};
          uint ux = t.u;
          if((ux<(1<<23) || ux >= 0x7f800000u)){
            if(ux==0 || ux >= 0x7f800000u) return as_special(x); // <=0, nan, inf
            // subnormal
            int n = __builtin_clz(ux) - 8;
            ux <<= n;
            ux -= (uint)(n<<23);
          }
          if((ux == 127u<<23)) return 0.0f;
          uint m = ux&((1<<23)-1), j = (m + (1<<(23-7)))>>(23-6);
          int e = ((int)ux>>23)-127;
          b64u64_u tz = new() { u = ((ulong)m|((long)1023<<23))<<(52-23)};
          double z = tz.f*tr[j] - 1, z2 = z*z;
          double r = ((e*0.6931471805599453 + tl[j]) + z*b[0]) + z2*(b[1] + z*b[2]);
          float ub = (float)r, lb = (float)(r + 2.2572521629626863e-10);
          if((ub != lb)){
            double f = z2*((c[0] + z*c[1]) + z2*((c[2] + z*c[3]) + z2*(c[4] + z*c[5] + z2*c[6])));
            if((__builtin_fabsf(x-1.0f)<0.0009765625f)) {
              return (float)(z + f);
            }
            f -= 1.8641886737243033e-15*e;
            f += z;
            f += tl[j]-tl[0];
            double el = e*0.6931471805599472;
            r = el + f;
            ub = (float)r;
            tz.f = r;
            if(((tz.u&((1u<<28)-1u)) == 0) ){
              double dr = (el - r) + f;
              r += dr*64.0;
              ub = (float)r;
            }
          }
          return ub;
        }
    }
}
