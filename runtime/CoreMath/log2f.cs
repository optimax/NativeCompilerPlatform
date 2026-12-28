// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/log2/log2f.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded binary logarithm function for binary32 value.
//
// Copyright (c) 2022-2026 Alexei Sibidanov <sibid@uvic.ca>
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

    public static unsafe class CoreMathLog2f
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
        public static float cr_log2f(float x) {
          DoubleTable ix = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\u81F8\u3FEF\u0000\uF000\u07C1\u3FEF\u0000\uAC00\u9131\u3FEE\u0000\u1E00\u1E1E\u3FEE\u0000\u7700\uAE60\u3FED\u0000\u1D00\u41D4\u3FED\u0000\u8900\uD856\u3FEC\u0000\u1C00\u71C7\u3FEC\u0000\u0400\u0E07\u3FEC\u0000\u1500\uACF9\u3FEB\u0000\uB500\u4E81\u3FEB\u0000\uBD00\uF286\u3FEA\u0000\u6000\u98EF\u3FEA\u0000\u1A00\u41A4\u3FEA\u0000\u9500\uEC8E\u3FE9\u0000\u9A00\u9999\u3FE9\u0000\uFD00\u48B0\u3FE9\u0000\u9000\uF9C1\u3FE8\u0000\u0F00\uACB9\u3FE8\u0000\u1800\u6186\u3FE8\u0000\u1800\u1818\u3FE8\u0000\u4100\uD05F\u3FE7\u0000\u8100\u8A4C\u3FE7\u0000\u7400\u45D1\u3FE7\u0000\u5C00\u02E0\u3FE7\u0000\u1700\uC16C\u3FE6\u0000\u1700\u8168\u3FE6\u0000\u5900\u42C8\u3FE6\u0000\u6000\u0581\u3FE6\u0000\u2C00\uC988\u3FE5\u0000\u3100\u8ED2\u3FE5\u0000\u5500\u5555\u3FE5\u0000\uEB00\u1D07\u3FE5\u0000\uA700\uE5E0\u3FE4\u0000\uA000\uAFD6\u3FE4\u0000\u4800\u7AE1\u3FE4\u0000\u6500\u46F8\u3FE4\u0000\u1400\u1414\u3FE4\u0000\uBD00\uE22C\u3FE3\u0000\u1400\uB13B\u3FE3\u0000\u1400\u8138\u3FE3\u0000\uFB00\u521C\u3FE3\u0000\u4A00\u23E3\u3FE3\u0000\uBE00\uF684\u3FE2\u0000\u4E00\uC9FB\u3FE2\u0000\u2A00\u9E41\u3FE2\u0000\uB900\u7350\u3FE2\u0000\u9200\u4924\u3FE2\u0000\u8100\u1FB7\u3FE2\u0000\u7E00\uF704\u3FE1\u0000\uAE00\uCF06\u3FE1\u0000\u6100\uA7B9\u3FE1\u0000\u1200\u8118\u3FE1\u0000\u5F00\u5B1E\u3FE1\u0000\u1100\u35C8\u3FE1\u0000\u1100\u1111\u3FE1\u0000\u6C00\uECF5\u3FE0\u0000\u5000\uC971\u3FE0\u0000\u0A00\uA681\u3FE0\u0000\u0800\u8421\u3FE0\u0000\uD300\u624D\u3FE0\u0000\u1000\u4104\u3FE0\u0000\u8100\u2040\u3FE0\u0000\u0000\u0000\u3FE0")); /* double ix[]: 65 values */

          DoubleTable lix = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u8AC5\u6EAD\uE796\uBF96\uA13A\u8119\uBAD3\uBFA6\uF560\u9EE9\uEB38\uBFB0\u678D\uFC3A\u63F6\uBFB6\u8321\u3D40\uC842\uBFBB\uF8E9\u8E79\u8C58\uBFC0\uC362\uE28F\u2AE9\uBFC3\u7F74\u3CDE\uC01A\uBFC5\u05A9\uCCF0\u4C2B\uBFC8\u6D8F\u2C15\uCF5E\uBFCA\uC47C\u4B90\u49EE\uBFCD\u143B\uB67C\uBC16\uBFCF\u5FEC\uDC44\u1307\uBFD1\uDC03\uABF4\u4407\uBFD2\u831F\uCEDE\u7124\uBFD3\uC715\u4A5B\u9A78\uBFD4\uCC38\u3965\uC01A\uBFD5\uB868\uCC2B\uE221\uBFD6\u10B6\u64AA\u00A5\uBFD8\u6B7F\u8A90\u1BBA\uBFD9\uB56E\u0ADB\u3376\uBFDA\u417C\uF91D\u47EB\uBFDB\u8F8E\uAF02\u592F\uBFDC\u3E85\uE1A4\u6753\uBFDD\u7F61\uA215\u726A\uBFDE\u1CBD\u67CD\u7A85\uBFDF\uEA1C\u8A93\u3FDA\uBFE0\u4FEE\u00ED\uC105\uBFE0\u8F7F\uFB5A\u40C9\uBFE1\uFB44\u1DAE\uBF31\uBFE1\uEDC1\uD317\u3C41\uBFE2\u250C\u47F8\uB803\uBFE2\u2222\u6A75\u327C\uBFE3\u0128\uFB08\uABB3\uBFE3\u14E5\u7F51\u23B0\uBFE4\u7150\u4B14\u9A78\uBFE4\uB871\u87E9\u1011\uBFE5\uC7C3\u26C6\u8482\uBFE5\u8F2A\uF3DE\uF7CF\uBFE5\uDE91\u8D8E\u6A00\uBFE6\u04AA\u694A\uDB19\uBFE6\uE715\uD6B5\u4B1F\uBFE7\uE2A5\uF99C\uBA18\uBFE7\u9BA9\uD4D7\u2809\uBFE8\u5047\u49CF\u94F7\uBFE8\uC2F7\u15BA\u00E6\uBFE9\u5160\uD16F\u6BDA\uBFE9\uBAEF\uFE08\uD5D9\uBFE9\uA7EB\uF3E4\u3EE7\uBFEA\u7FE0\uF4DE\uA708\uBFEA\u68FE\u25CA\u0E41\uBFEB\u72B0\u8F9A\u7494\uBFEB\uC9E2\u1B77\uDA07\uBFEB\u3F99\uA419\u3E9C\uBFEC\u7814\uDD39\uA258\uBFEC\u3325\u6D54\u053F\uBFED\uAA39\uDFED\u6753\uBFED\u4B31\uAA87\uC899\uBFED\u8B3D\u2F2E\u2914\uBFEE\u14AE\uB41B\u88C6\uBFEE\u4414\u718B\uE7B4\uBFEE\uB090\u8C87\u45E0\uBFEF\u8785\u117D\uA34E\uBFEF\u0000\u0000\u0000\uBFF0")); /* double lix[]: 65 values */
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\uB2B5\u65BA\u1547\u3FF7\u9F6C\uD693\u1574\uBFE7\uA47F\u584C\uC60B\u3FDE")); /* double b[]: 3 values */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u8314\u652B\u1547\u3FF7\u7F67\u652B\u1547\uBFE7\u2C63\uDB87\uC709\u3FDE\u4CDF\u6B06\u1547\uBFD7\u441F\u2C15\u77C7\u3FD2\u4C31\u35B6\uC4FF\uBFCE")); /* double c[]: 6 values */

          b32u32_u t = new() { f = x};
          uint ux = t.u;
          if((ux >= 0x7f800000u)) return as_special(x); // <=-0, nan, inf
          if((ux<(1u<<23))){ // subnormal
            if((ux == 0u)) return as_special(x); // +0
            int n = __builtin_clz(ux) - 8;
            ux <<= n;
            ux -= (uint)(n<<23);
          }
          int e = ((int)ux>>23) - 0x7f;
          uint m = ux&(~0u>>9);
          if((m == 0)) return e;
          int j = (int)((m + (1<<(23-7)))>>(23-6));
          b64u64_u xd = new() { u = (ulong)m<<(52-23) | 0x3ffUL<<52};
          double z = xd.f*ix[j] - 1.0, z2 = z*z, el = e - lix[j];
          double f = (el + z*b[0]) + z2*(b[1] + z*b[2]);
          float lb = (float)f , ub = (float)(f + 3.256559466535691e-10);
          if((lb==ub)) return lb;
          double c0 = c[0] + z*c[1];
          double c2 = c[2] + z*c[3];
          double c4 = c[4] + z*c[5];
          c0 += z2*(c2 + z2*c4);
          return (float)(el + z*c0);
        }
    }
}
