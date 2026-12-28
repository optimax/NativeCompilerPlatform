// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/atanh/atanhf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded inverse hyperbolic tangent function for binary32 value.
//
// Copyright (c) 2023-2025 Alexei Sibidanov.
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

    public static unsafe class CoreMathAtanhf
    {
        static float as_special(float x){
          b32u32_u t = new() { f = x};
          uint ax = t.u<<1;
          if(ax == 0x7f000000u){ // +-1
            return x/0.0f; // to raise FE_DIVBYZERO
          }
          if(ax > 0xff000000u) return x + x; // nan
          return 0.0f/0.0f; // to raise FE_INVALID
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_atanhf(float x){
          // Calculate atanh(x) using the difference of two logarithms -- atanh(x) = (ln(1+x) - ln(1-x))/2
          DoubleTable tr = new DoubleTable(Intrinsics.ConstantData("\u0000\u0200\uC07F\u3FEF\u0000\u9E00\u4465\u3FEF\u0000\uB300\uCC07\u3FEE\u0000\uC900\u573A\u3FEE\u0000\uE400\uE5D6\u3FED\u0000\u5500\u77B6\u3FED\u0000\u8F00\u0CB5\u3FED\u0000\u0500\uA4B3\u3FEC\u0000\u0200\u3F8F\u3FEC\u0000\u8A00\uDD2B\u3FEB\u0000\u3E00\u7D6C\u3FEB\u0000\u4000\u2036\u3FEB\u0000\u1B00\uC570\u3FEA\u0000\uA700\u6D01\u3FEA\u0000\uF900\u16D3\u3FEA\u0000\u4F00\uC2D1\u3FE9\u0000\uF800\u70E4\u3FE9\u0000\u4A00\u20FB\u3FE9\u0000\u8D00\uD301\u3FE8\u0000\uF100\u86E5\u3FE8\u0000\u7B00\u3C97\u3FE8\u0000\uFD00\uF405\u3FE7\u0000\u0900\uAD22\u3FE7\u0000\uE400\u67DC\u3FE7\u0000\u7F00\u2428\u3FE7\u0000\u6B00\uE1F7\u3FE6\u0000\uD100\uA13C\u3FE6\u0000\u6A00\u61EC\u3FE6\u0000\u7700\u23FA\u3FE6\u0000\uB900\uE75B\u3FE5\u0000\u6B00\uAC05\u3FE5\u0000\u3C00\u71ED\u3FE5\u0000\u4900\u3909\u3FE5\u0000\u1500\u0150\u3FE5\u0000\u8700\uCAB8\u3FE4\u0000\uE400\u9539\u3FE4\u0000\uC800\u60CB\u3FE4\u0000\u2600\u2D66\u3FE4\u0000\u4000\uFB01\u3FE3\u0000\uA400\uC995\u3FE3\u0000\u2C00\u991C\u3FE3\u0000\uF400\u698D\u3FE3\u0000\u5B00\u3AE4\u3FE3\u0000\u0100\u0D19\u3FE3\u0000\uC000\uE025\u3FE2\u0000\uAD00\uB404\u3FE2\u0000\u1300\u88B0\u3FE2\u0000\u7100\u5E22\u3FE2\u0000\u7900\u3456\u3FE2\u0000\u0C00\u0B47\u3FE2\u0000\u3B00\uE2EF\u3FE1\u0000\u4000\uBB4A\u3FE1\u0000\u8100\u9453\u3FE1\u0000\u8900\u6E06\u3FE1\u0000\u0E00\u485F\u3FE1\u0000\uE700\u2358\u3FE1\u0000\u1100\uFEF0\u3FE0\u0000\uA900\uDB20\u3FE0\u0000\uEC00\uB7E6\u3FE0\u0000\u3900\u953F\u3FE0\u0000\u0A00\u7326\u3FE0\u0000\uF800\u5197\u3FE0\u0000\uB500\u3091\u3FE0\u0000\u1000\u1010\u3FE0")); /* double tr[]: 64 values */
          DoubleTable tl = new DoubleTable(Intrinsics.ConstantData("\u6789\u6910\uE02A\u3F6F\uB11B\u1155\uB91B\u3F87\uBD60\uBA1E\u9E87\u3F93\u71BF\u7139\u42DD\u3F9B\u7AE1\uEE63\u6536\u3FA1\u183F\u3C96\u1B07\u3FA5\u9B21\uDA01\uC345\u3FA8\uC743\u92AB\u5E54\u3FAC\uEABB\u2FBB\uEC91\u3FAF\u67A0\uD33F\uB72A\u3FB1\u8F74\u1F6E\u71FC\u3FB3\uB438\uE5A1\u26E5\u3FB5\uD21D\uE601\uD60F\u3FB6\uC911\u6438\u7FA0\u3FB8\uB563\u223A\u23BC\u3FBA\u8CD6\u73A5\uC286\u3FBB\uBB91\u6B8F\u5C21\u3FBD\u5936\uCAEC\uF0AD\u3FBE\uD041\u9530\u4025\u3FC0\u4AD5\uF8D2\u058B\u3FC1\u99FB\uC09D\uC898\u3FC1\u86A3\u13E2\u895A\u3FC2\u7D55\u9A44\u47DD\u3FC3\uA7E4\u8716\u0430\u3FC4\u78A1\u963B\uBE5F\u3FC4\u5A6C\u1801\u7677\u3FC5\uC795\uF3A5\u2C82\u3FC6\uA1E4\uAB13\uE08E\u3FC6\u47A2\u5FE1\u92A5\u3FC7\u8B17\uD992\u42D1\u3FC8\u62C7\u873A\uF11E\u3FC8\uE08B\u8207\u9D95\u3FC9\uBB0A\u90C1\u4840\u3FCA\u786B\u324B\uF129\u3FCA\u10FB\u9707\u9858\u3FCB\uAD4D\uA6DD\u3DD7\u3FCC\uF3EB\u0B65\uE1AF\u3FCC\u2F3E\u2502\u83E7\u3FCD\u6C26\u197C\u2488\u3FCE\u8CC0\uD3D6\uC399\u3FCE\u28AC\uFAC0\u6123\u3FCF\uF498\u07E7\uFD2E\u3FCF\u26D2\u9E3B\u4BDF\u3FD0\u3521\u4FA9\u986F\u3FD0\uCC8C\u8651\uE449\u3FD0\uEFBC\u9595\u2F71\u3FD1\u99A1\uBB0A\u79EA\u3FD1\u3C25\u1E93\uC3B8\u3FD1\uAB6E\uD0E0\u0CDC\u3FD2\uF7CB\uCF50\u555B\u3FD2\uB08B\uFF34\u9D37\u3FD2\u0268\u3764\uE474\u3FD2\u1D71\u3840\u2B13\u3FD3\u47B6\uB5C1\u7117\u3FD3\uFC23\u4A13\uB684\u3FD3\u6F42\u857F\uFB5B\u3FD3\uCE67\uE2F7\u3F9F\u3FD4\u88DF\uD114\u8353\u3FD4\uEE3A\uB014\uC679\u3FD4\u686B\uCC03\u0913\u3FD5\u9498\u6825\u4B24\u3FD5\u7989\uB57D\u8CAD\u3FD5\u1765\uDCAA\uCDB1\u3FD5\u88D9\uF467\u0E32\u3FD6")); /* double tl[]: 64 values */
          DoubleTable ln2n = new DoubleTable(Intrinsics.ConstantData("\u2A44\uFEDB\u2E42\u3FD6\uB21A\uFEEA\u2E42\u3FE6\uE789\u3F33\uA2B2\u3FF0\u7604\uFEF2\u2E42\u3FF6\u0480\uBEB1\uB9D3\u3FFB\uC97E\u3F37\uA2B2\u4000\u10BC\u9F17\u687A\u4003\u57FA\uFEF6\u2E42\u4006\u9F38\u5ED5\uF40B\u4008\uE676\uBEB4\uB9D3\u400B\u2DB4\u1E94\u7F9C\u400E\uBA79\u3F39\uA2B2\u4010\u5E18\u6F29\u0596\u4012\u01B7\u9F19\u687A\u4013\uA556\uCF08\uCB5E\u4014\u48F5\uFEF8\u2E42\u4016\uEC93\u2EE7\u9127\u4017\u9032\u5ED7\uF40B\u4018\u33D1\u8EC7\u56EF\u401A\uD770\uBEB6\uB9D3\u401B\u7B0F\uEEA6\u1CB7\u401D\u1EAE\u1E96\u7F9C\u401E\uC24D\u4E85\uE280\u401F\uB2F6\u3F3A\uA2B2\u4020")); /* double ln2n[]: 24 values */
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u5A6A\uFFCE\uFFFF\u3FDF\u0AB8\u81EC\u001F\uBFD0\u79A5\uF53D\u55A0\u3FC5")); /* double b[]: 3 values */
          DoubleTable s = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double s[]: 2 values */

          b32u32_u t = new() { f = x};
          uint ux = t.u, ax = ux<<1;
          if((ax<0x7a300000u || ax >= 0x7f000000u)){
            // |x| < 0.042259734123945236 or x is NaN/Inf
            if((ax >= 0x7f000000u)) return as_special(x); // NaN/Inf
            if((ax < 0x73713744u)) { // |x| < 0.00047842165804468095
              if(ax == 0) return x; // x = +-0
              return __builtin_fmaf(x, 2.9802322387695312e-08f, x); // |x| < 0.000352112(0.0003521117032505572)
            } else { // |x| < 0.037109375
              DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u5527\u5555\u5555\u3FD5\u4EE8\u99BA\u9999\u3FC9\u990A\uC280\u4922\u3FC2\u09C6\uAAE8\u8236\u3FBC")); /* double c[]: 4 values */
              double z = x, z2 = z*z, z4 = z2*z2, r0 = c[0] + z2*c[1] + z4*(c[2] + z2*c[3]); // the C's r, in its own block
              return (float)(z + (z*z2)*r0);
            }
          }
          double sgn = s[ux>>31];
          uint e = ax>>24, md = (uint)(((ulong)(ux<<8)|1UL<<31)>>(int)(126-e)), mn = 0u - md;
          int nz = __builtin_clz(mn) + 1;
          mn <<= nz;
          uint jn = mn>>26, jd = md>>26;
          b64u64_u tn = new() { u = (ulong)(((long)mn<<20) | ((long)1023<<52))},
                   td = new() { u = (ulong)(((long)md<<20) | ((long)1023<<52))};
          double zn = tn.f*tr[jn] - 1, zd = td.f*tr[jd] - 1, zn2 = zn*zn, zd2 = zd*zd;
          double rn = ((tl[jn] - ln2n[nz-1]) + zn*b[0]) + zn2*(b[1] + zn*b[2]);
          double rd = (tl[jd] + zd*b[0]) + zd2*(b[1] + zd*b[2]);
          double r = sgn*(rd - rn);
          float ub = (float)r, lb = (float)(r + sgn*0.226e-9);
          if((ub != lb)){
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FE0\u001B\u0000\u0000\uBFD0\u55BA\u5555\u5555\u3FC5\uD72E\uFF26\uFFFF\uBFBF\u3500\u9890\u9999\u3FB9\uEE80\u9CB9\u55C3\uBFB5\u14A1\uD8B0\u4992\u3FB2")); /* double c[]: 7 values */
            double zn4 = zn2*zn2, zd4 = zd2*zd2;
            double fn = zn*(((c[0] + zn*c[1]) + zn2*(c[2] + zn*c[3])) + zn4*((c[4] + zn*c[5]) + zn2*c[6]));
            fn += 9.320943368621517e-16*nz;
            fn += tl[jn];
            double en = nz*0.3465735902799736;
            double fd = zd*(((c[0] + zd*c[1]) + zd2*(c[2] + zd*c[3])) + zd4*((c[4] + zd*c[5]) + zd2*c[6]));
            fd += tl[jd];
            r = fd - fn + en;
            ub = (float)(sgn*r);
          }
          return ub;
        }
    }
}
