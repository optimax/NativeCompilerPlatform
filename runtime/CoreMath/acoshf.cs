// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/acosh/acoshf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded inverse hyperbolic cosine function for binary32 format.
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

    public static unsafe class CoreMathAcoshf
    {
        static float as_special(float x){
          b32u32_u t = new() { f = x};
          if(t.u==0x3f800000u) return 0.0f;
          if((t.u<<1)>0xff000000u) return x + x; // nan
          if(t.u==0x7f800000u) return x; // inf
          /* We could return 0.0f/0.0f here, which will return NaN and raise the
             invalid exception, without any dependency on __builtin_nanf() nor
             on fenv.h, but we prefer to do the following, so that the code can
             be compiled with -ffinite-math-only (for which 0/0 would give 1).
             (The C raises FE_INVALID here, which .NET does not have.) */
          return __builtin_nanf();
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_acoshf(float x) {
          DoubleTable ix = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u01FC\uC07F\u3FEF\u0000\u1F82\u81F8\u3FEF\u0000\u9E4A\u4465\u3FEF\u0000\uF07C\u07C1\u3FEF\u0000\uB302\uCC07\u3FEE\u0000\uABF0\u9131\u3FEE\u0000\uC902\u573A\u3FEE\u0000\u1E1E\u1E1E\u3FEE\u0000\uE3F8\uE5D6\u3FED\u0000\u76BA\uAE60\u3FED\u0000\u54B8\u77B6\u3FED\u0000\u1D42\u41D4\u3FED\u0000\u8F6E\u0CB5\u3FED\u0000\u8904\uD856\u3FEC\u0000\u055E\uA4B3\u3FEC\u0000\u1C72\u71C7\u3FEC\u0000\u01C4\u3F8F\u3FEC\u0000\u0382\u0E07\u3FEC\u0000\u8994\uDD2B\u3FEB\u0000\u14C2\uACF9\u3FEB\u0000\u3DDA\u7D6C\u3FEB\u0000\uB4E8\u4E81\u3FEB\u0000\u406C\u2036\u3FEB\u0000\uBCA2\uF286\u3FEA\u0000\u1AC6\uC570\u3FEA\u0000\u606A\u98EF\u3FEA\u0000\uA6D0\u6D01\u3FEA\u0000\u1A42\u41A4\u3FEA\u0000\uF97A\u16D3\u3FEA\u0000\u9510\uEC8E\u3FE9\u0000\u4EE4\uC2D1\u3FE9\u0000\u999A\u9999\u3FE9\u0000\uF80C\u70E4\u3FE9\u0000\uFCD6\u48B0\u3FE9\u0000\u49D0\u20FB\u3FE9\u0000\u8F9C\uF9C1\u3FE8\u0000\u8D30\uD301\u3FE8\u0000\u0F6C\uACB9\u3FE8\u0000\uF0AC\u86E5\u3FE8\u0000\u1862\u6186\u3FE8\u0000\u7AB2\u3C97\u3FE8\u0000\u1818\u1818\u3FE8\u0000\uFD02\uF405\u3FE7\u0000\u417E\uD05F\u3FE7\u0000\u08E0\uAD22\u3FE7\u0000\u8178\u8A4C\u3FE7\u0000\uE434\u67DC\u3FE7\u0000\u745E\u45D1\u3FE7\u0000\u7F46\u2428\u3FE7\u0000\u5C0C\u02E0\u3FE7\u0000\u6B44\uE1F7\u3FE6\u0000\u16C2\uC16C\u3FE6\u0000\uD154\uA13C\u3FE6\u0000\u1682\u8168\u3FE6\u0000\u6A52\u61EC\u3FE6\u0000\u590C\u42C8\u3FE6\u0000\u7702\u23FA\u3FE6\u0000\u6058\u0581\u3FE6\u0000\uB8D0\uE75B\u3FE5\u0000\u2B94\uC988\u3FE5\u0000\u6B02\uAC05\u3FE5\u0000\u3082\u8ED2\u3FE5\u0000\u3C50\u71ED\u3FE5\u0000\u5556\u5555\u3FE5\u0000\u48F4\u3909\u3FE5\u0000\uEAE2\u1D07\u3FE5\u0000\u1502\u0150\u3FE5\u0000\uA730\uE5E0\u3FE4\u0000\u8726\uCAB8\u3FE4\u0000\uA052\uAFD6\u3FE4\u0000\uE3B2\u9539\u3FE4\u0000\u47AE\u7AE1\u3FE4\u0000\uC7F6\u60CB\u3FE4\u0000\u6562\u46F8\u3FE4\u0000\u25D6\u2D66\u3FE4\u0000\u1414\u1414\u3FE4\u0000\u3FB0\uFB01\u3FE3\u0000\uBCE4\uE22C\u3FE3\u0000\uA47C\uC995\u3FE3\u0000\u13B2\uB13B\u3FE3\u0000\u2C18\u991C\u3FE3\u0000\u1382\u8138\u3FE3\u0000\uF3DE\u698D\u3FE3\u0000\uFB2C\u521C\u3FE3\u0000\u5B58\u3AE4\u3FE3\u0000\u4A2C\u23E3\u3FE3\u0000\u0130\u0D19\u3FE3\u0000\uBDA2\uF684\u3FE2\u0000\uC04C\uE025\u3FE2\u0000\u4D82\uC9FB\u3FE2\u0000\uAD02\uB404\u3FE2\u0000\u29E4\u9E41\u3FE2\u0000\u1288\u88B0\u3FE2\u0000\uB882\u7350\u3FE2\u0000\u7080\u5E22\u3FE2\u0000\u924A\u4924\u3FE2\u0000\u789A\u3456\u3FE2\u0000\u8122\u1FB7\u3FE2\u0000\u0C68\u0B47\u3FE2\u0000\u7DC2\uF704\u3FE1\u0000\u3B40\uE2EF\u3FE1\u0000\uADA2\uCF06\u3FE1\u0000\u4046\uBB4A\u3FE1\u0000\u611A\uA7B9\u3FE1\u0000\u808C\u9453\u3FE1\u0000\u1182\u8118\u3FE1\u0000\u8942\u6E06\u3FE1\u0000\u5F76\u5B1E\u3FE1\u0000\u0E0A\u485F\u3FE1\u0000\u1136\u35C8\u3FE1\u0000\uE75E\u2358\u3FE1\u0000\u1112\u1111\u3FE1\u0000\u10FE\uFEF0\u3FE0\u0000\u6BE6\uECF5\u3FE0\u0000\uA890\uDB20\u3FE0\u0000\u4FBC\uC971\u3FE0\u0000\uEC26\uB7E6\u3FE0\u0000\u0A68\uA681\u3FE0\u0000\u3902\u953F\u3FE0\u0000\u0842\u8421\u3FE0\u0000\u0A48\u7326\u3FE0\u0000\uD2F2\u624D\u3FE0\u0000\uF7D8\u5197\u3FE0\u0000\u1042\u4104\u3FE0\u0000\uB520\u3091\u3FE0\u0000\u8102\u2040\u3FE0\u0000\u1010\u1010\u3FE0\u0000\u0000\u0000\u3FE0")); /* double ix[]: 129 values */

          DoubleTable lix = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u6789\u6B14\uE02A\u3F7F\u03E4\uB0FA\uC0A8\u3F8F\u311B\u07DE\uB91B\u3F97\u3300\u0E7C\u829B\u3F9F\u7D60\uB9FD\u9E87\u3FA3\uDCFC\uF63E\u7458\u3FA7\uB1BF\u7117\u42DD\u3FAB\u62A6\uC013\u0A30\u3FAF\uFAE1\uEEA7\u6536\u3FB1\u91D1\u9617\u41D7\u3FB3\u983F\u3F07\u1B07\u3FB5\uEB4C\u8AE3\uF0D2\u3FB6\u3B21\uD638\uC345\u3FB8\u5563\u3A47\u926D\u3FBA\uA743\u8F63\u5E54\u3FBC\uF2E6\u6E28\u2707\u3FBE\uAABB\u31DB\uEC91\u3FBF\u6E59\u7CCF\uD77E\u3FC0\u87A0\uD52F\uB72A\u3FC1\uB523\uF81E\u9552\u3FC2\u7F74\u201F\u71FC\u3FC3\uFD1E\u6CCB\u4D2B\u3FC4\u1438\uE3A4\u26E5\u3FC5\u13D4\u70A6\uFF30\u3FC5\u221D\uE717\uD60F\u3FC6\uB909\u0212\uAB89\u3FC7\u4911\u6521\u7FA0\u3FC8\u96B4\u9CF2\u525A\u3FC9\u2563\u1FE4\u23BC\u3FCA\uBFF3\u4E81\uF3C9\u3FCA\uACD6\u7430\uC286\u3FCB\u9A22\uC798\u8FF7\u3FCC\u5B91\u6B53\u5C21\u3FCD\u92E6\u6E2F\u2707\u3FCE\uD936\uCBE0\uF0AD\u3FCE\uBE2B\u6D5E\uB918\u3FCF\u1041\u94B5\u4025\u3FD0\u70E3\uE273\uA324\u3FD0\u7AD5\uF9AD\u058B\u3FD1\u660E\uABAA\u675C\u3FD1\u91FB\uC16B\uC898\u3FD1\uB966\uFBCF\u2941\u3FD2\u2EA3\u13DD\u895A\u3FD2\u7D31\uBADE\uE8E2\u3FD2\uFD55\u9A9A\u47DD\u3FD3\u05EA\u556B\uA64C\u3FD3\u77E4\u8688\u0430\u3FD4\uDEC2\uC219\u618B\u3FD4\uE0A1\u9579\uBE5F\u3FD4\u982D\u872C\u1AAD\u3FD5\u2A6C\u1743\u7677\u3FD5\u69CA\uBF56\uD1BD\u3FD5\u3795\uF2B8\u2C82\u3FD6\u64AF\u1E99\u86C8\u3FD6\u29E4\uAA29\uE08E\u3FD6\u5007\uF6B9\u39D7\u3FD7\u7FA2\u5FDB\u92A5\u3FD7\uEFC3\u3B82\uEAF8\u3FD7\uCB17\uDA1E\u42D1\u3FD8\u825B\u86BE\u9A33\u3FD8\u7AC7\u8734\uF11E\u3FD8\u26FB\u1C1F\u4794\u3FD9\u208B\u8119\u9D95\u3FD9\u984C\uECBD\uF323\u3FD9\uEB0A\u90E5\u4840\u3FDA\uF84A\u9A9C\u9CEC\u3FDA\u606B\u3245\uF129\u3FDA\u8F63\u7BC9\u44F7\u3FDB\u18FB\u9692\u9858\u3FDB\u6B7C\u9DA9\uEB4D\u3FDB\u354D\uA7D0\u3DD7\u3FDC\uDA22\uC79A\u8FF7\u3FDC\u5BEB\u0B85\uE1AF\u3FDC\u9BD5\u7E03\u32FE\u3FDD\u673E\u2587\u83E7\u3FDD\u04A1\u04C2\uD46A\u3FDD\uAC26\u1A7C\u2488\u3FDE\uA788\u61D8\u7442\u3FDE\u7CC0\uD245\uC399\u3FDE\u86ED\u5FAC\u128F\u3FDF\uC8AC\uFA71\u6123\u3FDF\u631F\u8F76\uAF58\u3FDF\u0C98\u0858\uFD2E\u3FDF\uF0FF\uA5A4\u2552\u3FE0\uB6D2\u9DA8\u4BDF\u3FE0\u4F40\u5C1B\u723E\u3FE0\u9521\u4F58\u986F\u3FE0\uCA83\uE423\uBE72\u3FE0\uF48C\u85D0\uE449\u3FE0\uE497\u9E2B\u09F3\u3FE1\u83BC\u9592\u2F71\u3FE1\uF5EA\uD2F4\u54C3\u3FE1\uC9A1\uBBD9\u79EA\u3FE1\u516F\uB466\u9EE6\u3FE1\u3C25\u1F72\uC3B8\u3FE1\uC0D0\u5E6E\uE85F\u3FE1\uF76E\uD193\u0CDC\u3FE2\uB743\uD7BE\u3130\u3FE2\u87CB\uCE98\u555B\u3FE2\u211B\u1288\u795E\u3FE2\u308B\uFEC2\u9D37\u3FE2\u768C\uED45\uC0E9\u3FE2\uAE68\u36E5\uE474\u3FE2\uF0BE\u334F\u07D7\u3FE3\u4571\u3913\u2B13\u3FE3\u39D3\u9D9B\u4E28\u3FE3\u1BB6\uB548\u7117\u3FE3\u9A1A\uD354\u93E0\u3FE3\u7823\u4A01\uB684\u3FE3\uEEFB\u6A70\uD902\u3FE3\uEB42\u84CF\uFB5B\u3FE3\uB2AE\uE844\u1D8F\u3FE4\u9267\uE2FB\u3F9F\u3FE4\u86C2\uC21D\u618B\u3FE4\u28DF\uD1E9\u8353\u3FE4\uDEBB\u5DB1\uA4F8\u3FE4\u323A\uAFCC\uC679\u3FE4\u7BB1\u11B7\uE7D8\u3FE4\u8C6B\uCBFF\u0913\u3FE5\uE5AB\u265B\u2A2D\u3FE5\u8498\u6799\u4B24\u3FE5\u4B99\uD5B3\u6BF9\u3FE5\uE989\uB5CB\u8CAD\u3FE5\uAF2D\u4C33\uAD40\u3FE5\uD765\uDC6A\uCDB1\u3FE5\u1E75\uA924\uEE02\u3FE5\uA8D9\uF447\u0E32\u3FE6\u39EF\uFEFA\u2E42\u3FE6")); /* double lix[]: 129 values */

          b32u32_u t = new() { f = x};
          if((t.u<=0x3f800000u)){
            return as_special(x);
          } else if((t.u<=0x3f99db23u)){
            float zf = x - 1.0f;
            double z = zf, a = __builtin_sqrt(2.0*z);
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u491E\u5555\u5555\uBFB5\uC200\u3319\u3333\u3F93\u5E0E\uA26E\uDB6D\uBF76\u00CE\u8B71\u1C69\u3F5F\u2DC2\u9E15\uE7CA\uBF46\u58BD\u1871\uB4CF\u3F31\u88E5\uF11A\u5137\uBF1B\u52B2\uC571\u56C6\u3F00")); /* double c[]: 8 values */
            double z2 = z*z, z4 = z2*z2;
            double f = ((c[0] + z*c[1]) + z2*(c[2] + z*c[3])) + z4*((c[4] + z*c[5]) + z2*(c[6] + z*c[7]));
            double r = a + (a*z)*f;
            return (float)r;
          } else if((t.u<0x7f800000u)){
            double xd = x, x2 = xd*xd;
            b64u64_u tp = new() { f = xd + __builtin_sqrt(x2 - 1)};
            ulong m = tp.u&(~(ulong)0>>12);
            int j = (int)((m + ((ulong)1<<(52-8)))>>(52-7));
            int e = (int)(tp.u>>52) - 0x3ff;
            b64u64_u w = new() { u = m | (ulong)0x3ff<<52};
            double z = w.f * ix[j] - 1.0;
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u6947\u0006\u0000\u3FF0\uD8CB\uF053\u0007\uBFE0\uD914\u0111\u5528\u3FD5")); /* double c[]: 3 values */
            double z2 = z*z;
            b64u64_u r = new() { f = ((lix[128]*e + lix[j]) + z*c[0]) + z2*(c[1] + z*c[2])};
            if((((r.u+259000)&0xfffffffL) < 260000)){ // accurate path
              DoubleTable cp = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFE0\u30BC\u5550\u5555\u3FD5\uB4E5\uFFF2\uFFFF\uBFCF\u42F2\u076A\u99B5\u3FC9\u647D\uC45A\u5570\uBFC5")); /* double cp[]: 6 values */
              z2 = z*z;
              double c0 = cp[0] + z*cp[1];
              double c2 = cp[2] + z*cp[3];
              double c4 = cp[4] + z*cp[5];
              c0 += z2*(c2 + z2*c4);
              const double ln2l = 1.4286068203094173e-06, ln2h = 0.693145751953125;
              double Lh = ln2h * e, Ll = ln2l * e;
              r.f = (z * c0 + (Ll + lix[j])) + Lh;
              if(((r.u&0xfffffffL) == 0)){
                double h = (z * c0 + (Ll + lix[j])) + (Lh - r.f);
        	r.f = r.f + 64.0*h;
              }
            }
            return (float)r.f;
          } else {
            return as_special(x);
          }
        }
    }
}
