// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/atanh/atanh.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded inverse hyperbolic tangent function for binary64.
//
// Copyright (c) 2023-2025 Alexei Sibidanov <sibid@uvic.ca>.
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

    public static unsafe class CoreMathAtanh
    {
        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double fasttwosub(double x, double y, out double e){
          double s = x - y, z = x - s;
          e = z - y;
          return s;
        }

        static double adddd(double xh, double xl, double ch, double cl, out double l) {
          double s = xh + ch, d = s - xh;
          l = ((ch - d) + (xh + (d - s))) + (xl + cl);
          return s;
        }

        /* Note: in revision 085972b, we replaced the last two lines
           ch = ahhh + ahhl and l = (ahhh - ch) + ahhl by fasttwosum (ahhh, ahhl, l).
           Indeed, these last two lines did emulate a FastTwoSum.
           However, they did emulate another variant of fasttwosum, with
           z = x - s and e = z + y.
           Note that these two variants differ when the fasttwosum condition
           |x| >= |y| is not satisfied.
           Take for example with precision 3 and rounding upwards, x=-7 and
           y=28.0 Then s = RU(x + y) = 24.0 With the first variant, z = RU(s-x) = 32
           and e = RU(y - z) = -4, thus s + e = 20.0 With the second variant,
           z = RU(x-s) = -28 and e = RU(z + y) = 0, thus s + e = 24.0 In this case,
           the first variant is closer to the sum x + y = 21.0
           Still with precision 3 and rounding upwards, now take x=7 and
           y=-28.0 Then s = RU(x + y) = -20.0 With the first variant, z = RU(s-x) = -24
           and e = RU(y - z) = -4, thus s + e = -28.0 With the second variant,
           z = RU(x-s) = 28 and e = RU(z + y) = 0, thus s + e = -20.0 In this case,
           the second variant is closer to the sum x + y = -21.0
        */
        static double muldd_acc(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
         ahhl += alhh + ahlh;
         return fasttwosum (ahhh, ahhl, out l);
        }

        // same as muldd_acc, but without the fasttwosum() normalization
        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
         l = ahhl + (alhh + ahlh);
         return ahhh;
        }

        static double mulddd(double xh, double xl, double ch, out double l){
          double hh = xh*ch;
          l = __builtin_fma(ch, xh, -hh) + xl*ch;
          return hh;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, ref double l){
          int i = n-1;
          double ch, cl;
          ch = fasttwosum(c[i][0], l, out cl);
          cl += c[i][1];
          while(--i>=0){
            ch = muldd_acc(xh, xl, ch, cl, out cl);
            double th, tl;
            th = fasttwosum(c[i][0], ch, out tl);
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        static double  as_atanh_zero(double x){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\u3FD5\u5555\u5555\u5555\u3C75\u999A\u9999\u9999\u3FC9\u611C\u9999\u9999\uBC69\u2492\u9249\u4924\u3FC2\u6B25\u90F7\u4924\u3C62\uC71C\u1C71\u71C7\u3FBC\uA112\u5C38\u71CD\u3C5C\u1746\u745D\u45D1\u3FB7\uF4CA\u4165\u556C\uBC47\u3B14\u13B1\uB13B\u3FB3\u052E\u3B36\u893C\uBC4B\u1105\u1111\u1111\u3FB1\uED1F\uD723\uE1AF\u3C44\u2678\u1E1E\u1E1E\u3FAE\u1435\u96FB\u86EA\uBC4F\u90CC\uBC9F\uF286\u3FAA\uFDE9\u6E54\uE51A\u3C31\u79B6\u18C7\u6186\u3FA8\uC3BF\uDE95\uB913\uBC2A\u83EB\u4AA3\u42C8\u3FA6\u1B12\u4764\u32E7\u3C46\u013C\uD205\u7AE2\u3FA4\uCFF2\u7E7B\uC961\uBC30\u73F9\uD604\uF664\u3FA2\uF35E\uE2B7\uADB3\u3C23"), 2); /* double ch[][2]: 26 values */ // degree 27

          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u92AF\u1FD6\uA9A9\u3FA1\u7F44\uB35E\u6DFB\u3FA0\u588F\uD4D7\u37BE\u3FA0\u20D6\uD6D7\uACA6\u3F95\u53A5\u700D\u9EA5\u3FA9")); /* double cl[]: 5 values */ // degree 37

          double x2 = x*x , x2l = __builtin_fma(x, x,-x2);
          double y2 = x2 * (cl[0] + x2 * (cl[1] + x2 * (cl[2] + x2 * (cl[3] + x2 * (cl[4])))));
          double y1 = polydd(x2, x2l, 13, ch, ref y2);
          y1 = mulddd(y1, y2, x, out y2);
          y1 = muldd_acc(x2, x2l, y1, y2, out y2);
          double y0 = fasttwosum(x, y1, out y1);
          y1 = fasttwosum(y1, y2, out y2);
          /* We have 22 failures (only for RNDN, 11 up to sign) if we disable this
             check, all with 53 or 54 identical bits after the round bit.
             For example x=0.001756438177918245 we have y0=0.0017564399841694684
             and y1=-1.0842021724855044e-19.0 */
          b64u64_u t = new() { f = y1};
          if(((t.u&(~(ulong)0>>12)) == 0)){
            b64u64_u w = new() { f = y2};
            if(((w.u^t.u)>>63) != 0)
              t.u--;
            else
              t.u++;
            y1 = t.f;
          }
          return y0 + y1;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_atanh(double x){
          double ax = __builtin_fabs(x);
          b64u64_u ix = new() { f = ax};
          ulong aix = ix.u;
          if((aix>=0x3ff0000000000000UL)){ // |x| >= 1
            if(aix==0x3ff0000000000000UL){ // |x| = 1
              return __builtin_copysign(1, x) / 0.0;
            }
            if(aix>0x7ff0000000000000UL) return x + x; // nan
            return __builtin_sqrt(-1.0);
          }

          if((aix<0x3fd0000000000000UL)){ // |x| < 0.25
            // atanh(x) rounds to x to nearest for |x| < 1.3538603431225864e-08
            if((aix<0x3e4d12ed0af1a27fUL)) {
              // |x| < 1.3538603431225864e-08
              /* We have underflow exactly when 0 < |x| < 2^-1022:
                 for RNDU, atanh(2^-1022-2^-1074) would round to 2^-1022-2^-1075
                 with unbounded exponent range */
              return __builtin_fma(x,2.7755575615628914e-17,x);
            }
            /* checked exhautively this branch (with and without FMA):
             * for 1.3538603431225864e-08 <= x < 2^-24
             */
            double x2 = x * x; // the C's names: C# forbids the names of the enclosing block's later locals
            /* the polynomial c_0(x) = c_0[0]+c_0[1]*x^2+...+c_0[8]*x^16 is a minimax
               approximation of (atanh(x) - x - x^3/3)/x^5, which yields for
               p(x) = x + (0.3333333333333333 + 1.850371707708594e-17) x^3 + x^5 c_0(x)
               an approximation of atanh(x) with relative error <= 2^-64.377
               on [1.3538603431225864e-08,1/4], cf atanh.sollya */
            DoubleTable c_0 = new DoubleTable(Intrinsics.ConstantData("\u999A\u9999\u9999\u3FC9\u2244\u9249\u4924\u3FC2\u715F\u1C79\u71C7\u3FBC\u7723\u6F77\u45D1\u3FB7\u4634\uA417\uB13C\u3FB3\u89BD\u7249\u10C9\u3FB1\u5B2E\u608A\u2D17\u3FAE\uBA0B\u308C\u0B56\u3FAA\uAD2E\u1208\uB634\u3FAF")); /* double c_0[]: 9 values */
            double dx2_0 = __builtin_fma(x,x,-x2);
            double x4 = x2*x2, x3 = x2*x, x8 = x4*x4;
            double dx3 = __builtin_fma(x2,x,-x3) + dx2_0*x;
            /* following the C standard, the following is equivalent to (a + b) + c_0,
               where a = c_0[0] + x2*c_0[1], b = x4*(...) and c_0 = x8*(...) */
            double p = (c_0[0] + x2*c_0[1]) + x4*(c_0[2] + x2*c_0[3]) + x8*((c_0[4] + x2*c_0[5]) + x4*(c_0[6] + x2*c_0[7]) + x8*c_0[8]);
            double t_0 = __builtin_fma (x2, p, 1.850371707708594e-17);
            double pl_0, ph_0 = fasttwosum(0.3333333333333333, t_0, out pl_0);
            ph_0 = muldd(ph_0, pl_0,  x3, dx3, out pl_0);
            double tl_0;
            ph_0 = fasttwosum(x,ph_0,out tl_0);
            pl_0 += tl_0;
            double eps_0 = x*(x4*2.0122792321330962e-16 + 9.860761315262648e-32);
            // revision 221543c fails with 0.737*eps_0 and x=0.002314801493367678 (rndu)
            double lb_0 = ph_0 + (pl_0 - eps_0), ub_0 = ph_0 + (pl_0 + eps_0);
            if((lb_0 == ub_0)) return lb_0;
            return as_atanh_zero(x);
          }

          /* We have performed an exhaustive search of branch |x| >= 0.25 on 221543c
             both with default CFLAGS (with FMA) and with CFLAGS="-O3 -march=x86-64"
             (no FMA). We found no failure, except the ones in atanh.wc which are fixed
             in a later commit. */
          double pl, ph = fasttwosum(1,ax,out pl), ql, qh = fasttwosub(1,ax,out ql), iqh = 1/qh, th = ph*iqh,
             tl = __builtin_fma(ph,iqh,-th) + (pl + ph*(__builtin_fma(-qh,iqh,1) - ql*iqh))*iqh;

          UShortShortRows B = new UShortShortRows(Intrinsics.ConstantData("\u012D\u6BAD\u1C15\u60D2\u3447\u5697\u49EB\u4CF0\u5D25\u43D1\u6E18\u3B2E\u7CE1\u32FE\u899F\u2B38\u946C\u23D5\u9D60\u1CCC\uA491\u1619\uAA16\u0FB4\uAE02\u0999\uB068\u03C2\uB157\uFE2C\uB0E1\uF8D2\uAF15\uF3B1\uAC00\uEEC4\uA7B1\uEA0A\uA232\uE57E\u9B91\uE11F\u93D8\uDCEA\u8B12\uD8DC\u8149\uD4F4\u7685\uD12F\u6AD1\uCD8C\u5E33\uCA08\u50B5\uC6A3\u425D\uC35A\u3333\uC02D\u233E\uBD1A\u1284\uBA1F")); /* struct {ushort c0; short c1;} B[]: 32 rows */
          DoubleTable r1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u5076\u3FEF\u0000\u0000\uA4B0\u3FEE\u0000\u0000\uFC98\u3FED\u0000\u0000\u5818\u3FED\u0000\u0000\uB720\u3FEC\u0000\u0000\u199C\u3FEC\u0000\u0000\u7F76\u3FEB\u0000\u0000\uE8A0\u3FEA\u0000\u0000\u5504\u3FEA\u0000\u0000\uC492\u3FE9\u0000\u0000\u3738\u3FE9\u0000\u0000\uACE6\u3FE8\u0000\u0000\u258A\u3FE8\u0000\u0000\uA114\u3FE7\u0000\u0000\u1F76\u3FE7\u0000\u0000\uA09E\u3FE6\u0000\u0000\u247E\u3FE6\u0000\u0000\uAB08\u3FE5\u0000\u0000\u342C\u3FE5\u0000\u0000\uBFDA\u3FE4\u0000\u0000\u4E08\u3FE4\u0000\u0000\uDEA6\u3FE3\u0000\u0000\u71A8\u3FE3\u0000\u0000\u06FE\u3FE3\u0000\u0000\u9E9E\u3FE2\u0000\u0000\u387A\u3FE2\u0000\u0000\uD488\u3FE1\u0000\u0000\u72B8\u3FE1\u0000\u0000\u1302\u3FE1\u0000\u0000\uB558\u3FE0\u0000\u0000\u59B0\u3FE0\u0000\u0000\u0000\u3FE0")); /* double r1[]: 33 values */
          DoubleTable r2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\uFA74\u3FEF\u0000\u0000\uF4EA\u3FEF\u0000\u0000\uEF62\u3FEF\u0000\u0000\uE9DA\u3FEF\u0000\u0000\uE452\u3FEF\u0000\u0000\uDECC\u3FEF\u0000\u0000\uD946\u3FEF\u0000\u0000\uD3C2\u3FEF\u0000\u0000\uCE3E\u3FEF\u0000\u0000\uC8BC\u3FEF\u0000\u0000\uC33A\u3FEF\u0000\u0000\uBDBA\u3FEF\u0000\u0000\uB83A\u3FEF\u0000\u0000\uB2BC\u3FEF\u0000\u0000\uAD3E\u3FEF\u0000\u0000\uA7C2\u3FEF\u0000\u0000\uA246\u3FEF\u0000\u0000\u9CCA\u3FEF\u0000\u0000\u9750\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\u0000\u8C60\u3FEF\u0000\u0000\u86E8\u3FEF\u0000\u0000\u8172\u3FEF\u0000\u0000\u7BFE\u3FEF\u0000\u0000\u768A\u3FEF\u0000\u0000\u7116\u3FEF\u0000\u0000\u6BA4\u3FEF\u0000\u0000\u6632\u3FEF\u0000\u0000\u60C2\u3FEF\u0000\u0000\u5B52\u3FEF\u0000\u0000\u55E4\u3FEF\u0000\u0000\u5076\u3FEF")); /* double r2[]: 33 values */
          DoubleRows l1 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2038\u269E\u32C1\uBE45\u0000\u0000\u2E50\u3F86\u4E84\u81B5\uE42D\u3E4C\u0000\u0000\u2E3C\u3F96\uEC3D\uF815\u5826\uBE52\u0000\u0000\uA2AC\u3FA0\uEE11\u1E7C\uDB1B\u3E50\u0000\u0000\u2E4A\u3FA6\u5003\uC6C9\uF3A8\uBE51\u0000\u0000\uB9DC\u3FAB\uC30D\u4FB8\u74CD\uBE57\u0000\u0000\uA2B2\u3FB0\u0A0A\u6C03\u52E5\u3E24\u0000\u0000\u687F\u3FB3\uA79A\u4966\uB63C\u3E36\u0000\u0000\u2E41\u3FB6\u525E\u1CCB\u20A2\uBE3B\u0000\u0000\uF40A\u3FB8\u8F85\uFB3D\u006C\u3E54\u0000\u0000\uB9D1\u3FBB\u0C41\u6B31\uDB02\uBE5C\u0000\u0000\u7F9B\u3FBE\uF16D\uFDC0\u9124\uBE56\u0000\u8000\uA2B0\u3FC0\u2727\u6CDC\u8465\uBE50\u0000\u8000\u0595\u3FC2\u57FD\u8B03\u76FA\uBE53\u0000\u0000\u687C\u3FC3\u7B4A\u55A4\u56AE\u3E3E\u0000\u8000\uCB5E\u3FC4\uEEB4\u8834\u70FF\u3E50\u0000\u0000\u2E44\u3FC6\uF4FE\u6109\u2351\u3E56\u0000\u0000\u9129\u3FC7\uBDAC\uB95F\uC656\uBE2E\u0000\u0000\uF40B\u3FC8\uF510\uE729\u0CA2\u3E3F\u0000\u8000\u56ED\u3FCA\u354A\uA858\uD260\uBE57\u0000\u8000\uB9D6\u3FCB\u03D3\u0755\u7279\u3E4E\u0000\u0000\u1CB9\u3FCD\u3873\u0A50\u9E1A\u3E43\u0000\u0000\u7F9D\u3FCE\uC3D6\u7B87\uD86D\u3E5C\u0000\u8000\uE27D\u3FCF\u341E\u88DE\u60AB\u3E50\u0000\u4000\uA2B2\u3FD0\u9390\u0D3F\u0A86\u3E32\u0000\u4000\u5424\u3FD1\u2F10\u95FC\uACEE\uBE4D\u0000\u4000\u0597\u3FD2\u0ACA\uA86E\u5DE3\u3E54\u0000\u0000\uB707\u3FD2\u91AF\uBFB9\u164C\u3E4C\u0000\u0000\u687B\u3FD3\u25EF\uB242\u3F66\u3E5D\u0000\u4000\u19EC\u3FD4\u44BA\uEFA1\uC023\u3E5F\u0000\u8000\uCB5F\u3FD4\u26C0\uAF6F\u86A8\u3E30\u0000\u8000\u7CD2\u3FD5\u6C39\u0CA8\u5C61\uBE10\u0000\u0000\u2E43\u3FD6"), 2); /* double l1[][2]: 66 values */
          DoubleRows l2 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9E4E\u2A12\u7E15\uBE33\u0000\u0000\u3200\u3F36\uBE9C\u16B8\uF6C9\uBE53\u0000\u0000\u3000\u3F46\u39D5\u9367\u0505\u3E52\u0000\u0000\uA240\u3F50\u41BA\u8CB5\u3E2E\uBE52\u0000\u0000\u2DC0\u3F56\u4F5E\u83AC\uCB79\uBDFA\u0000\u0000\uBA00\u3F5B\u63AE\u689C\uF7C7\u3E36\u0000\u0000\uA2A0\u3F60\uC58B\u95B4\u5CA6\u3E1F\u0000\u0000\u68C0\u3F63\u3226\uBD95\u6C18\uBE4C\u0000\u0000\u2E60\u3F66\u46BD\uC348\uA516\u3E57\u0000\u0000\uF460\u3F68\u8530\uDD8B\u3B83\uBE4F\u0000\u0000\uBA00\u3F6B\u4E57\u046E\u3459\uBE0C\u0000\u0000\u8000\u3F6E\u79F6\u34CB\u5C7E\u3D9B\u0000\u0000\uA2C0\u3F70\uA692\u9AF9\u487E\uBE42\u0000\u0000\u05C0\u3F72\u79CE\uC4AD\u21BB\u3E5F\u0000\u0000\u6870\u3F73\uB731\uC857\u50FF\uBE25\u0000\u0000\uCB70\u3F74\u7B34\uEC1B\u7458\u3E48\u0000\u0000\u2E20\u3F76\uEE81\uFE83\u03D4\u3E51\u0000\u0000\u9110\u3F77\u398C\u3D3B\u1048\u3E48\u0000\u0000\uF440\u3F78\u608E\uB340\u085C\uBE42\u0000\u0000\u5730\u3F7A\uC42F\uA119\u2698\u3E51\u0000\u0000\uB9D0\u3F7B\u4C33\u172B\uDB8C\uBE5E\u0000\u0000\u1CC0\u3F7D\uE238\u87A5\uB55B\uBE58\u0000\u0000\u7FE0\u3F7E\uF78A\u7763\uE5E1\u3E5B\u0000\u0000\uE2B0\u3F7F\u073E\u6790\u2D49\uBE1C\u0000\u0000\uA2A8\u3F80\uBEEC\u523A\u542F\u3E56\u0000\u0000\u5410\u3F81\u93F8\uE5B1\u7FDB\uBE5B\u0000\u0000\u05A0\u3F82\u0C7C\u2FE3\uA4D4\u3E5F\u0000\u0000\uB700\u3F82\uDC86\uD04A\uD46A\u3E50\u0000\u0000\u6888\u3F83\u7C4C\u02D1\uC22D\uBE51\u0000\u0000\u19F0\u3F84\uCCCE\u330D\u7D1E\u3E1A\u0000\u0000\uCB70\u3F84\u6BA3\u5E65\u8702\u3E01\u0000\u0000\u7CD0\u3F85\u2038\u269E\u32C1\uBE45\u0000\u0000\u2E50\u3F86"), 2); /* double l2[][2]: 66 values */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFF0\u5530\u5555\u5555\u3FF5\uFFA0\uFFFF\uFFFF\uBFFF\u6366\uE33A\u9999\u4009\u525F\u9EF9\u5555\uC015")); /* double c[]: 5 values */

          b64u64_u t = new() { f = th};
          int ex = (int)(t.u>>52), e = ex - 0x3ff;
          t.u &= ~(ulong)0>>12;
          double ed = e;
          ulong i = t.u>>(52-5);
          long d = (long)(t.u & (~(ulong)0>>17));
          ulong j = (t.u + ((ulong)B[i].c0<<33) + (ulong)((long)B[i].c1*(d>>16)))>>(52-10);
          t.u |= (ulong)0x3ff<<52;
          int i1 = (int)(j>>5), i2 = (int)(j&0x1f);
          double r = (0.5*r1[i1])*r2[i2], dx = __builtin_fma(r, t.f, -0.5), dx2 = dx*dx, rx = r*t.f, dxl = __builtin_fma(r,t.f,-rx);
          double f = dx2*((c[0] + dx*c[1]) + dx2*(c[2] + dx*c[3] + dx2*c[4]));
          const double l2h = 0.3465735902799736, l2l = -9.320943368621517e-16;
          double lh = (l1[i1][1] + l2[i2][1]) + l2h*ed, ll;
          lh = fasttwosum(lh,rx-0.5,out ll);
          ll += l2l*ed + (l1[i1][0] + l2[i2][0]) + dxl + 0.5*tl/th;
          ll += f;
          lh *= __builtin_copysign(1,x);
          ll *= __builtin_copysign(1,x);
          double eps = 38e-24 + dx2*1.7763568394002505e-15;
          // revision bbe3f8c fails with 0.989 * eps and x=0.9608211498303515 (rndz)
          double lb = lh + (ll - eps), ub = lh + (ll + eps);
          if((lb==ub)) return lb;
          th = fasttwosum(th, tl, out tl);
          return as_atanh_refine(x, th, tl, 2.8853900817779268*__builtin_fabs(lh + ll));
        }

        static double as_atanh_database(double x, double f){
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\u1363\uB1C9\uDBB7\u3FD2\u264D\uD51C\u6F33\u3FD3\u0000\u0000\u0000\u3C70\uE4A5\uC899\u493D\u3FDC\uB608\uA58A\u611A\u3FDE\u0000\u0000\u0000\uBC70"), 3); /* double db[][3]: 6 values */
          double ax = __builtin_fabs(x), sgn = __builtin_copysign(1,x);
          int a = 0, b = 2 - 1, /* the C's sizeof(db)/sizeof(db[0]) */ m = (a + b)/2;
          while (a <= b) { // binary search
            if (db[m][0] < ax)
              a = m + 1;
            else if (db[m][0] == ax) {
              f = sgn*db[m][1] + sgn*db[m][2];
              break;
            } else
              b = m - 1;
            m = (a + b)/2;
          }
          return f;
        }

        static double as_atanh_refine(double x, double zh, double zl, double a){
          DoubleTable t1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uA000\uA4AF\u3FEE\u0000\uE000\u5818\u3FED\u0000\uE000\u199B\u3FEC\u0000\u9800\uE89F\u3FEA\u0000\u8000\uC491\u3FE9\u0000\u4000\uACE5\u3FE8\u0000\u7000\uA114\u3FE7\u0000\u6800\uA09E\u3FE6\u0000\uE000\uAB07\u3FE5\u0000\uD800\uBFDA\u3FE4\u0000\u5000\uDEA6\u3FE3\u0000\u0800\u06FE\u3FE3\u0000\u7000\u387A\u3FE2\u0000\u4000\u72B8\u3FE1\u0000\u7000\uB558\u3FE0\u0000\u0000\u0000\u3FE0")); /* double t1[]: 17 values */
          DoubleTable t2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u6800\uE9D9\u3FEF\u0000\u2800\uD3C2\u3FEF\u0000\u3800\uBDBA\u3FEF\u0000\u8000\uA7C1\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\uB000\u7BFD\u3FEF\u0000\u7800\u6632\u3FEF\u0000\u5800\u5076\u3FEF\u0000\u4800\u3AC9\u3FEF\u0000\u3800\u252B\u3FEF\u0000\u2000\u0F9C\u3FEF\u0000\uF000\uFA1B\u3FEE\u0000\uA000\uE4AA\u3FEE\u0000\u3000\uCF48\u3FEE\u0000\u8800\uB9F4\u3FEE")); /* double t2[]: 16 values */
          DoubleTable t3 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\uFE9D\u3FEF\u0000\u5800\uFD3A\u3FEF\u0000\u9800\uFBD7\u3FEF\u0000\uE800\uFA74\u3FEF\u0000\u4800\uF912\u3FEF\u0000\uB800\uF7AF\u3FEF\u0000\u3800\uF64D\u3FEF\u0000\uC800\uF4EA\u3FEF\u0000\u6800\uF388\u3FEF\u0000\u1800\uF226\u3FEF\u0000\uD000\uF0C3\u3FEF\u0000\uA000\uEF61\u3FEF\u0000\u7800\uEDFF\u3FEF\u0000\u6800\uEC9D\u3FEF\u0000\u6000\uEB3B\u3FEF")); /* double t3[]: 16 values */
          DoubleTable t4 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uD000\uFFE9\u3FEF\u0000\uA000\uFFD3\u3FEF\u0000\u7800\uFFBD\u3FEF\u0000\u4800\uFFA7\u3FEF\u0000\u1800\uFF91\u3FEF\u0000\uE800\uFF7A\u3FEF\u0000\uC000\uFF64\u3FEF\u0000\u9000\uFF4E\u3FEF\u0000\u6000\uFF38\u3FEF\u0000\u3800\uFF22\u3FEF\u0000\u0800\uFF0C\u3FEF\u0000\uD800\uFEF5\u3FEF\u0000\uA800\uFEDF\u3FEF\u0000\u8000\uFEC9\u3FEF\u0000\u5000\uFEB3\u3FEF")); /* double t4[]: 16 values */
          DoubleCube LL = new DoubleCube(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B24\u2E43\u3F96\u54B8\u34BB\u45AF\uBD57\uDE70\uC05C\u7E3E\uB9E1\u0000\uE4A8\u2E42\u3FA6\u3120\uEADF\u11A4\u3D31\uB119\u27AB\uFF30\u3A2C\u0000\u33F1\uA2B2\u3FB0\uAF80\uEC78\u8AC4\uBD58\u5DFD\u7CA7\uFA08\u3A24\u0000\u056C\u2E43\u3FB6\uB700\uE8B0\uBD65\u3D16\u2C24\u6036\u18E1\uBA0B\u0000\uCBD6\uB9D3\u3FBB\uC2B0\uA55E\uE14A\u3D5D\u2A6B\uF186\u6AC3\uBA1C\u0000\u44DA\uA2B2\u3FC0\uEA70\u487F\u4DEF\u3D59\u1ACF\uA458\uEAD1\uBA1D\u8000\uA9B7\u687A\u3FC3\uB220\uA50D\uCEC9\u3D49\u8E0E\u684F\u4A70\u3A23\u0000\uFABA\u2E42\u3FC6\uEB00\u7A3A\u6904\uBD3D\u44E2\uF791\uE061\uBA04\u8000\u56D2\uF40B\u3FC8\u2E20\u55FD\uE7D7\u3D5D\u1489\uCF00\uDC7E\u3A1B\u0000\uB61F\uB9D3\u3FCB\u1200\u445B\u14F1\u3D1C\u5B58\uCBDC\u1D78\u3A2A\u8000\u11F0\u7F9C\u3FCE\uAE70\u000D\uE3E0\uBD46\uDE98\u9FAD\uA455\u3A16\u4000\u42EC\uA2B2\u3FD0\u5FE8\u852A\uB7CF\u3D5B\u43BD\u11EE\u6AEF\u3A2A\u4000\u6C76\u0596\u3FD2\u2940\uF214\uD3A5\u3D2A\u0652\u4FA1\uCC34\u3A25\uC000\u98AA\u687A\u3FD3\u2F00\u7184\u6236\u3D21\u9E43\uFE1F\uB428\uBA10\u4000\uC93F\uCB5E\u3FD4\u5130\u80EA\uD509\u3D53\uB1C4\uA083\u7F0E\u3A26\u4000\uFEFA\u2E42\u3FD6\u2640\u1B0E\u432A\uBD38\u40F3\uF6AF\u03F2\u3A28\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B40\u2E46\u3F56\u7318\u03B9\u61D0\u3D50\u2E1E\uE66A\u7FAE\u3A2D\u0000\uC920\u2E44\u3F66\u2390\uFF5E\u5A7B\u3D59\u1350\u8A87\u7E78\uBA0F\u0000\uE330\uA2B1\u3F70\uA3A0\uA65A\uA3A1\u3D42\u5442\uC960\u4599\uBA25\u0000\u67C0\u2E43\u3F76\uDDC0\uB6D9\uA995\uBD24\u4F33\u9B25\u6BB7\uB9B5\u0000\u49A0\uB9D4\u3F7B\u9BC0\uC42E\uA119\u3D58\u61F1\uD8D6\uECF7\uBA28\u0000\uF190\uA2B1\u3F80\u10A8\u71BD\u8637\u3D58\u0155\uDE7F\u9731\u3A1E\u0000\uD110\u687A\u3F83\uA1C8\u347C\u026A\u3D5E\u444D\u2522\uADC6\u39EF\u0000\u6F28\u2E43\u3F86\u70B8\uF71B\u5B84\u3D52\u2D27\u9861\uCB3F\uB9FF\u0000\u7B38\uF40B\u3F88\u7580\u4FD4\u2A0A\uBD46\uF6A1\u35D9\uCB3C\u3A23\u0000\uABB0\uB9D3\u3F8B\u7860\uF94D\uEC48\uBD50\u4CC7\u410E\uB47D\uBA26\u0000\uB230\u7F9B\u3F8E\u7A00\uCBC9\u4415\u3D4E\u7231\uDB67\u729F\uBA23\u0000\u2478\uA2B2\u3F90\uB030\u4505\uB73F\uBD5C\u370A\uA3BC\uB3B3\uBA21\u0000\u91E8\u0596\u3F92\u2640\u412F\uBCC3\uBD4A\u8673\u98E4\uE6E9\uBA0F\u0000\u7680\u687A\u3F93\u7A90\uE5C9\u3901\uBD54\u5D88\uD52A\u54CD\u39FB\u0000\uB5D8\uCB5E\u3F94\u13B8\uF00F\uF106\uBD58\uE148\uF5FC\uF793\uBA28\u0000\u2B24\u2E43\u3F96\u54B8\u34BB\u45AF\uBD57\uDE70\uC05C\u7E3E\uB9E1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2E7B\u3F16\uA680\u5640\u6862\uBD38\u0F65\uDB91\u4BF0\uBA23\u0000\uF600\u2E35\u3F26\u96A0\u96B6\uEE3D\uBD42\u8655\uCD55\u2948\u3A1A\u0000\uB200\uA2B4\u3F30\u6500\uCF11\u3EDB\u3D05\uD0E4\uCCF6\uFC26\uB9EC\u0000\uE100\u2E4B\u3F36\u4000\u3461\u83E3\u3CB7\uE63A\uDA30\u4B96\uBA20\u0000\u8500\uB9E0\u3F3B\uCB20\uF20A\u0785\uBD46\uDFF1\u9BF7\u3336\uB9FF\u0000\u4D00\uA2B9\u3F40\u3530\uA273\uD4B3\u3D5F\uEFF1\u5575\u85A3\uB9F6\u0000\u0F80\u6881\u3F43\u1300\u6DC8\uDED2\u3D07\u79BF\uABCA\uC4D1\uB9F4\u0000\u8780\u2E47\u3F46\uF630\uE9A1\uD2BE\u3D57\uD130\u3B7A\u6023\u3A28\u0000\uB480\uF40C\u3F48\u71C0\uEAF4\uF034\uBD5A\u57B7\u822D\uE748\u3A1A\u0000\u9400\uB9D0\u3F4B\u20F0\u013A\uA223\uBD57\u75B6\u0870\uE499\uBA21\u0000\u2C80\u7FA3\u3F4E\u9BD0\uB1B5\u2E67\uBD4B\u0FA6\uEDA3\u4A41\uBA25\u0000\u3700\uA2B2\u3F50\uC7A0\uFF4A\uAD97\uBD37\u71DD\uA913\u932D\u3A2F\u0000\u3380\u059A\u3F52\uF400\uD90D\u6422\uBD39\u2ED3\uFBBF\u0800\uBA19\u0000\u8240\u6879\u3F53\u8120\u4001\uF905\u3D30\u8F9A\u01E4\u567E\u3A29\u0000\u2C00\uCB60\u3F54\u0B50\uA5EC\uD709\uBD40\u35D2\uD446\u53DF\u3A12\u0000\u2B40\u2E46\u3F56\u7318\u03B9\u61D0\u3D50\u2E1E\uE66A\u7FAE\u3A2D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\u3007\u3ED6\uAAA0\u8E5A\uB0E3\uBD4D\u15B9\uB948\u59A7\u3A22\u0000\u6000\u300F\u3EE6\u4380\u5580\uB1C7\u3D32\uE3E4\uBA01\u8CAB\u3A27\u0000\u5000\uA211\u3EF0\u7590\u3730\uFF22\uBD55\uE49D\uEACF\u074F\u3A08\u0000\uC000\u2E1E\u3EF6\uCE40\u6487\u5D6F\uBD28\u9276\u074B\u5485\u3A20\u0000\u1000\uBA30\u3EFB\u9210\u8A7C\uF5D5\uBD4A\uFF5F\u0FD2\u0A8C\uBA23\u0000\u9800\uA322\u3F00\u3BD0\uA088\u90FA\u3D45\u9947\uDA99\u5E9B\u3A29\u0000\u1000\u682F\u3F03\uFAF8\u376E\u0224\u3D5F\u0D10\u0DB5\u843C\uBA25\u0000\u8000\u2E3D\u3F06\uD4A0\u3DAE\u42C1\uBD41\uCE87\u1183\u68A6\u3A2C\u0000\uD800\uF44D\u3F08\u9310\uF399\uA489\uBD4A\u54EA\u3768\u1C5C\u3A11\u0000\u1000\uB960\u3F0B\u3638\u8B6A\u904D\u3D59\u3C8F\u5449\uC895\u3A28\u0000\u4000\u7F74\u3F0E\uCBA8\uDBE7\u785D\u3D55\uD70C\uCDE7\u7FF3\u3A1E\u0000\u3000\uA2C5\u3F10\u0D50\u780D\uD9E8\uBD46\u6693\u7810\uD9C1\u3A1A\u0000\u3400\u05D1\u3F12\uFCC0\uE893\u14A2\uBD42\u9822\u500C\u48A9\u3A25\u0000\u2800\u685E\u3F13\u1030\u8646\u2358\u3D4E\u2D88\u26DA\uA97B\u3A12\u0000\u1800\uCB6C\u3F14\uE0D8\uCEA9\uB7CF\u3D52\uB824\u48A6\u0950\uBA25\u0000\u0000\u2E7B\u3F16\uA680\u5640\u6862\uBD38\u0F65\uDB91\u4BF0\uBA23"), 17, 3); /* double LL[4][17][3]: 204 values */
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FE0\u6E3B\uEE51\u4B67\u3902\u0000\u0000\u0000\uBFD0\u9A8D\u4319\u32CE\uB919\u5555\u5555\u5555\u3FC5\uF91F\uC15C\u5540\u3C65"), 2); /* double ch[][2]: 6 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFC0\u754F\u99A0\u9999\u3FB9\u3157\u555C\u5555\uBFB5")); /* double cl[3]: 3 values */
          b64u64_u t = new() { f = zh};
          int ex = (int)(t.u>>52), e = ex-0x3ff;
          t.u &= ~(ulong)0>>12;
          t.u |= (ulong)0x3ff<<52;
          double ed = e;
          b64u64_u v = new() { f = a - ed + 1.0000076293945312};
          ulong i = (v.u - ((ulong)0x3ff<<52))>>(52-16);
          int i1 = (int)(i>>12), i2 = (int)((i>>8)&0xf), i3 = (int)((i>>4)&0xf), i4 = (int)(i&0xf);
          const double l20 = 0.3465735902799736, l21 = -9.320943368621517e-16, l22 = 9.735225461903722e-32;
          double el2 = l22*ed, el1 = l21*ed, el0 = l20*ed;
          double* L = stackalloc double[3]; // the C's double L[3]
          L[0] = LL[0][i1][0] + LL[1][i2][0] + (LL[2][i3][0] + LL[3][i4][0]) + el0;
          L[1] = LL[0][i1][1] + LL[1][i2][1] + (LL[2][i3][1] + LL[3][i4][1]);
          L[2] = LL[0][i1][2] + LL[1][i2][2] + (LL[2][i3][2] + LL[3][i4][2]);
          double t12 = t1[i1]*t2[i2], t34 = t3[i3]*t4[i4];
          double th = t12*t34, tl = __builtin_fma(t12,t34,-th);
          double dh = th*t.f, dl = __builtin_fma(th,t.f,-dh);
          double sh = tl*t.f, sl = __builtin_fma(tl,t.f,-sh);
          double xl, xh = fasttwosum(dh-1, dl, out xl);
          t.f = zl;
          t.u -= (ulong)((long)e<<52);
          xl += th*t.f;
          xh = adddd(xh, xl, sh, sl, out xl);
          sl = xh*(cl[0] + xh*(cl[1] + xh*cl[2]));
          sh = polydd(xh, xl, 3, ch, ref sl);
          sh = muldd_acc(xh, xl, sh, sl, out sl);
          sh = adddd(sh, sl, el1, el2, out sl);
          sh = adddd(sh, sl, L[1], L[2], out sl);
          double v2, v0 = fasttwosum(L[0], sh, out v2), v1 = fasttwosum(v2, sl, out v2);
          t.f = v1;
          if(((t.u&(~(ulong)0>>12)) == 0)){ // is v1 a power of 2?
            /* we enter here only for 5 values up to sign:
             * 0.2666572131426731: 49 identical bits after round bit
             * 0.29466049539433053: 50 identical bits after round bit
             * 0.4419702967639501: 50 identical bits after round bit (only with FMA)
             * 0.4650874392328906: 49 identical bits after round bit (only without FMA)
             * 0.6956147696402665: 50 identical bits after round bit (only without FMA)
             In all cases v1 and v2 are of same sign, thus we add sign(v1)*ulp(v1) to v1.
             */
            t.u++;
            v1 = t.f;
          }
          b64u64_u t0 = new() { f = v0};
          ulong er = ((t.u + 1) & (~(ulong)0>>12)), de = ((t0.u>>52)&0x7ff) - ((t.u>>52)&0x7ff);
          v0 *= __builtin_copysign(1,x);
          v1 *= __builtin_copysign(1,x);
          double res = v0 + v1;
          if((de>104 || er<3))
            return as_atanh_database(x,res);
          return res;
        }
    }
}
