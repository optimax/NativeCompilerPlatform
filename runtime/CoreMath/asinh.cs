// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/asinh/asinh.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded inverse hyperbolic sine function for binary64.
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

    public static unsafe class CoreMathAsinh
    {
        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double adddd(double xh, double xl, double ch, double cl, out double l) {
          double s = xh + ch, d = s - xh;
          l = ((ch - d) + (xh + (d - s))) + (xl + cl);
          return s;
        }

        static double muldd_acc(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += alhh + ahlh;
          ch = ahhh + ahhl;
          l = (ahhh - ch) + ahhl;
          return ch;
        }

        static double mulddd(double xh, double xl, double ch, out double l){
          double ahlh = ch*xl, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += ahlh;
          ch = ahhh + ahhl;
          l = (ahhh - ch) + ahhl;
          return ch;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, ref double l){
          int i = n-1;
          double ch = c[i][0] + l, cl = ((c[i][0] - ch) + l) + c[i][1];
          while(--i>=0){
            ch = muldd_acc(xh, xl, ch, cl, out cl);
            double th = ch + c[i][0], tl = (c[i][0] - th) + ch;
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        static double  as_asinh_zero(double x, double x2h, double x2l){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5\u5555\u5555\u5555\uBC65\u3333\u3333\u3333\u3FB3\u49DF\u9999\u9999\u3C49\u6DB7\uB6DB\uDB6D\uBFA6\u1B0C\u9609\u4924\u3C32\u71C7\uC71C\u1C71\u3F9F\u0671\u5CFA\u71A3\u3C1C\uA2E9\u2E8B\uE8BA\uBF96\uCF81\u7248\u7F93\u3C31\uEC4F\u4EC4\uC4EC\u3F91\u4C3D\u1DFD\u4E3C\uBC37\u9977\u9999\u9999\uBF8C\uCC55\u467E\u8E7A\uBC23\u6C7E\u7878\uA878\u3F87\u55EB\uBACE\u83C7\u3C2A\u4083\u0D76\uFDE5\uBF83\u0542\uF7FA\u024D\uBC2D\u4D12\uCEAE\u2EF3\u3F81\u261F\u3DEB\uA9C1\uBC2B\uA267\u104A\uF3BD\uBF7D\uB32A\u9BC5\u46DA\uBC15\u7A04\uC5DE\u685F\u3F7A\u67F9\u4A1D\u0D28\u3C14"), 2); /* double ch[][2]: 24 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\uC800\u553E\u828D\uBF77\uE368\uF7BE\u1712\u3F75\uBCC6\u8527\uE6D9\uBF72\u392C\uA47B\u095D\u3F70\u192C\u6368\uB92D\uBF63")); /* double cl[]: 5 values */
          double y2 = x2h * (cl[0] + x2h * (cl[1] + x2h * (cl[2] + x2h * (cl[3] + x2h * (cl[4])))));
          double y1 = polydd(x2h, x2l, 12, ch, ref y2);

          y1 = muldd_acc(y1,y2, x2h,x2l, out y2);
          y1 = mulddd(y1,y2, x, out y2);
          double y0 = fasttwosum(x, y1, out y1);
          y1 = fasttwosum(y1,y2,out y2);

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

        static UShortShortRows B => new UShortShortRows(Intrinsics.ConstantData("\u012D\u6BAD\u1C15\u60D2\u3447\u5697\u49EB\u4CF0\u5D25\u43D1\u6E18\u3B2E\u7CE1\u32FE\u899F\u2B38\u946C\u23D5\u9D60\u1CCC\uA491\u1619\uAA16\u0FB4\uAE02\u0999\uB068\u03C2\uB157\uFE2C\uB0E1\uF8D2\uAF15\uF3B1\uAC00\uEEC4\uA7B1\uEA0A\uA232\uE57E\u9B91\uE11F\u93D8\uDCEA\u8B12\uD8DC\u8149\uD4F4\u7685\uD12F\u6AD1\uCD8C\u5E33\uCA08\u50B5\uC6A3\u425D\uC35A\u3333\uC02D\u233E\uBD1A\u1284\uBA1F")); /* struct {ushort c0; short c1;} B[]: 32 rows */
        static DoubleTable r1 => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u5076\u3FEF\u0000\u0000\uA4B0\u3FEE\u0000\u0000\uFC98\u3FED\u0000\u0000\u5818\u3FED\u0000\u0000\uB720\u3FEC\u0000\u0000\u199C\u3FEC\u0000\u0000\u7F76\u3FEB\u0000\u0000\uE8A0\u3FEA\u0000\u0000\u5504\u3FEA\u0000\u0000\uC492\u3FE9\u0000\u0000\u3738\u3FE9\u0000\u0000\uACE6\u3FE8\u0000\u0000\u258A\u3FE8\u0000\u0000\uA114\u3FE7\u0000\u0000\u1F76\u3FE7\u0000\u0000\uA09E\u3FE6\u0000\u0000\u247E\u3FE6\u0000\u0000\uAB08\u3FE5\u0000\u0000\u342C\u3FE5\u0000\u0000\uBFDA\u3FE4\u0000\u0000\u4E08\u3FE4\u0000\u0000\uDEA6\u3FE3\u0000\u0000\u71A8\u3FE3\u0000\u0000\u06FE\u3FE3\u0000\u0000\u9E9E\u3FE2\u0000\u0000\u387A\u3FE2\u0000\u0000\uD488\u3FE1\u0000\u0000\u72B8\u3FE1\u0000\u0000\u1302\u3FE1\u0000\u0000\uB558\u3FE0\u0000\u0000\u59B0\u3FE0\u0000\u0000\u0000\u3FE0")); /* double r1[]: 33 values */
        static DoubleTable r2 => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\uFA74\u3FEF\u0000\u0000\uF4EA\u3FEF\u0000\u0000\uEF62\u3FEF\u0000\u0000\uE9DA\u3FEF\u0000\u0000\uE452\u3FEF\u0000\u0000\uDECC\u3FEF\u0000\u0000\uD946\u3FEF\u0000\u0000\uD3C2\u3FEF\u0000\u0000\uCE3E\u3FEF\u0000\u0000\uC8BC\u3FEF\u0000\u0000\uC33A\u3FEF\u0000\u0000\uBDBA\u3FEF\u0000\u0000\uB83A\u3FEF\u0000\u0000\uB2BC\u3FEF\u0000\u0000\uAD3E\u3FEF\u0000\u0000\uA7C2\u3FEF\u0000\u0000\uA246\u3FEF\u0000\u0000\u9CCA\u3FEF\u0000\u0000\u9750\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\u0000\u8C60\u3FEF\u0000\u0000\u86E8\u3FEF\u0000\u0000\u8172\u3FEF\u0000\u0000\u7BFE\u3FEF\u0000\u0000\u768A\u3FEF\u0000\u0000\u7116\u3FEF\u0000\u0000\u6BA4\u3FEF\u0000\u0000\u6632\u3FEF\u0000\u0000\u60C2\u3FEF\u0000\u0000\u5B52\u3FEF\u0000\u0000\u55E4\u3FEF\u0000\u0000\u5076\u3FEF")); /* double r2[]: 33 values */
        static DoubleRows l1 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u15B3\u0383\u69E2\uBD12\u0000\uACD4\u2E4E\u3F96\uFC47\u8BDD\uF255\uBD23\u8000\uE721\u2E3C\u3FA6\uEFB5\u3C34\u7EA1\u3D20\uC000\u6D3E\uA2AB\u3FB0\uD3BA\u7084\uF3E7\u3D38\uC000\u86D8\u2E4A\u3FB6\u1A7E\u005F\uD92A\uBD18\uC000\u7062\uB9DB\u3FBB\uBFE5\uE799\u8239\u3D35\uC000\uA22C\uA2B1\u3FC0\u93B7\uF5F5\u93FC\uBD3A\u8000\u0A29\u687F\u3FC3\uD2B5\uC32F\uB4CA\uBD1D\u4000\u16B6\u2E41\u3FC6\u0F3B\u92EE\uE65A\uBD10\u6000\uE4DF\uF409\u3FC8\u75F1\u83D4\u2613\uBD38\uC000\u5001\uB9D1\u3FCB\u513B\u6207\u5988\uBD33\u0000\u8C94\u7F9A\u3FCE\uCEB7\u7496\u11F8\u3D38\uB000\u52DD\uA2B0\u3FD0\u435C\uC6CB\u991E\u3D34\u3000\u5EF7\u0595\u3FD2\u8927\uBFEB\u581A\uBD34\u1000\uD912\u687B\u3FD3\u2703\uF694\uAB48\u3D3C\u5000\u8F2B\uCB5E\u3FD4\uE132\u52FD\uF2C4\uBD0D\u0000\u20E2\u2E44\u3FD6\u74BD\u4FDB\u109F\u3D26\uA000\u2C46\u9129\u3FD7\u7696\uBDAC\uB95F\uBD36\u7000\uF84E\uF40A\u3FD8\uCBDA\uA880\u394F\u3D17\u5000\u8F86\u56ED\u3FDA\uCCAB\uA94E\u0B06\uBD15\u4000\u505B\uB9D6\u3FDB\u8989\uF0B3\uE2AB\uBD3B\u8000\u1E72\u1CB9\u3FDD\uDA04\u1E34\uD6BF\uBD37\u2000\u139E\u7F9D\u3FDE\uE6ED\uE14D\u23C1\uBD34\uE000\uB9B0\uE27D\u3FDF\uBBC2\uA0EF\u46F1\u3D3C\uA800\u5060\uA2B2\u3FE0\u6018\u4E3E\u34FE\u3D28\uA000\u4482\u5424\u3FE1\uB650\u0F02\uA03D\u3D16\u8800\u3129\u0597\u3FE2\u6F30\u5652\u4370\u3D3D\uE000\u145D\uB707\u3FE2\u05C5\u7284\u0233\uBD2A\u2800\u0E0B\u687B\u3FE3\u2BF1\uA10D\uDBDD\uBD24\u6800\u5D3F\u19EC\u3FE4\u54F2\u25D1\u7D0A\u3D3F\u2000\u9FC0\uCB5F\u3FE4\u3B18\u4D80\u5EDE\u3D31\uA800\u8421\u7CD2\u3FE5\u6730\u93C7\uF357\u3D2E\u3800\uFEFA\u2E42\u3FE6"), 2); /* double l1[][2]: 66 values */
        static DoubleRows l2 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E99\uC363\uABDA\u3D35\u0000\u81E0\u31EC\u3F46\uE239\uE9BB\u6B8B\uBD21\u0000\u1270\u2FD8\u3F56\u42EB\u3155\u64C6\uBD33\u0000\u0508\uA252\u3F60\uC900\uE459\u34AB\u3D27\u0000\uC1D0\u2DAD\u3F66\u31BF\u7614\uCF8A\u3D30\u0000\u94D0\uB9FF\u3F6B\u8708\u8EB7\uA271\u3D2D\u0000\uDEF8\uA2A2\u3F70\u9B93\u62C5\u4ADA\u3D33\u0000\uFAE4\u68C0\u3F73\u82D4\u3766\u09AB\u3D3D\u0000\uE4F8\u2E58\u3F76\u9211\u9432\uCB7B\uBD23\u0000\uD28C\uF46B\u3F78\u41D0\u297C\uEC5C\uBD2E\u0000\u3120\uB9F8\u3F7B\uD150\u9395\u411B\uBD36\u0000\u8F30\u7FFF\u3F7E\u053C\u9A43\uC0E5\uBD31\u0000\u006E\uA2C0\u3F80\u77B6\u96E0\u5065\u3D16\u0000\uB6F0\u05BD\u3F82\uAA27\uCE6F\u256B\u3D3E\u0000\uC86E\u6877\u3F83\uC8D1\u67B0\uD424\u3CCB\u0000\u5578\uCB6F\u3F84\uF0F0\u132F\u4F92\uBD3C\u0000\u0E8C\u2E23\u3F86\uB390\u8BFA\u0BE0\uBD38\u0000\u40F6\u9114\u3F87\uB1F7\u19CE\u0B13\uBD3F\u0000\u020A\uF443\u3F88\uE99B\uFB8D\u65FC\u3D2A\u0000\uBEF4\u572D\u3F8A\u779C\u85D3\u2338\u3D14\u0000\u49A6\uB9D4\u3F8B\u6EDB\u9E64\u46A5\u3D3F\u0000\u491C\u1CB8\u3F8D\u1446\u11C1\u3D2F\uBD3C\u0000\uD2AA\u7FD9\u3F8E\uE0CC\u78A1\u763F\u3D27\u0000\uF978\uE2B6\u3F8F\uC043\uFC60\u4C37\u3D3B\u0000\uC7A5\uA2A7\u3F90\u9BE3\u2285\uB8A8\uBD15\u0000\uCA86\u5412\u3F91\u6400\u9FC0\u2D8C\uBD3F\u0000\u9005\u059C\u3F92\u378D\u9C20\u80E7\uBD3E\u0000\uF49B\uB703\u3F92\u9BDB\uE432\u8256\u3D36\u0000\u1A8D\u688A\u3F93\u48C3\u1DA2\uE974\u3D37\u0000\uC7BA\u19ED\u3F94\u602B\uCCCE\u330D\u3D2E\u0000\u34FA\uCB70\u3F94\uEEFB\u5D18\uF32B\u3CE2\u0000\u1187\u7CD0\u3F95\u15B3\u0383\u69E2\uBD12\u0000\uACD4\u2E4E\u3F96"), 2); /* double l2[][2]: 66 values */
        static DoubleTable c => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFE0\u5530\u5555\u5555\u3FD5\uFFA0\uFFFF\uFFFF\uBFCF\u6366\uE33A\u9999\u3FC9\u525F\u9EF9\u5555\uBFC5")); /* double c[]: 5 values */

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_asinh(double x){
          double ax = __builtin_fabs(x);
          b64u64_u ix = new() { f = ax};
          ulong u = ix.u;
          if((u<0x3fbb000000000000UL)){ // |x| < 0.10546875
            // for |x| < 2.1491193328908213e-08, asinh(x) rounds to x to nearest
            // for |x| < 2.2250738585072014e-308 we have underflow but not for 2.2250738585072014e-308 (to nearest)
            if((u<0x3e57137449123ef7UL)){ // |x| < 2.1491193328908213e-08
              /* we need to check x=0 separately because fma(-2^-60,-0,-0) yields +0
                 for rounding to nearest */
              if((u == 0)) return x;
              double res = __builtin_fma(-8.673617379884035e-19,x,x);
              return res;
            }
            double x2h0 = x*x, x2l0 = __builtin_fma(x, x, -x2h0); // the C's names: C# forbids the names of the enclosing block's later locals
            double x3h = x2h0*x, sl;
            if((u<0x3f93000000000000UL)){ // |x| < 0.0185546875
              if((u<0x3f30000000000000UL)){ // |x| < 0.000244140625
        	if((u<0x3e5a000000000000UL)){ // |x| < 2.421438694000244e-08
        	  DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5")); /* double cl[]: 1 values */
        	  sl = x3h*cl[0];
        	} else {
        	  DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5\u7C60\u27C5\u3333\u3FB3")); /* double cl[]: 2 values */
        	  sl = x3h*(cl[0] + x2h0*cl[1]);
        	}
              } else {
        	DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5\uF2FF\u3332\u3333\u3FB3\u5159\u9A66\uDB6D\uBFA6\u75F0\u66D7\u1868\u3F9F")); /* double cl[]: 4 values */
        	sl = x3h*(cl[0] + x2h0*(cl[1] + x2h0*(cl[2] + x2h0*cl[3])));
              }
            } else { // 0.0185546875 <= |x| < 0.10546875
              /* p = x + cl[0]*x^3 + ... + cl[6]*x^15 is a minimax polynomial
                 with relative error < 2^-63.091 on [0.0185546875, 0.10546875].
                 This branch (0.0185546875 <= x < 0.10546875) was tested exhaustively
                 by Vincenzo Innocente (both with/without FMA) with revision 702a447.
                 All found failures were added to asinh.wc. */
              DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFC5\u3310\u3333\u3333\u3FB3\u466C\uB6DA\uDB6D\uBFA6\u7BE4\uC2EA\u1C71\u3F9F\u9D72\u51B0\uE8B6\uBF96\u69C2\uFC0E\uC309\u3F91\uE000\u33C1\uAB78\uBF8B")); /* double cl[]: 7 values */
              double c1 = cl[1] + x2h0*cl[2];
              double c3 = cl[3] + x2h0*cl[4];
              double c5 = cl[5] + x2h0*cl[6];
              double x4 = x2h0*x2h0;
              sl = x3h*(cl[0] + x2h0*(c1 + x4*(c3 + x4*c5)));
            }
            double eps0 = 1.6349768761081407e-16*x3h;
            // revision 03523e1 fails with 0.999*eps0 and x=0.06289273254250448 (rndz)
            double lb0 = x + (sl - eps0), ub0 = x + (sl + eps0);
            if(lb0 == ub0) return lb0;
            return as_asinh_zero(x,x2h0,x2l0);
          }
          // |x| >= 0.10546875
          double x2h = 0, x2l = 0;
          double ah, al;
          int off = 0x3ff;
          if((u<0x4190000000000000UL)){ // |x| < 67108864.0
            double th, tl;
            x2h = x * x;
            x2l = __builtin_fma(x, x, -x2h);
            if((u<0x3ff0000000000000UL)){
              th = fasttwosum(1, x2h, out tl);
            } else {
              th = fasttwosum(x2h, 1, out tl);
            }
            tl += x2l;
            ah = __builtin_sqrt(th); double rs = 0.5/th;
            al = (tl - __builtin_fma(ah,ah,-th))*(rs*ah);
            ah = fasttwosum(ah, ax, out tl);
            al += tl;
          } else if(u<0x4330000000000000UL){ // |x| < 4503599627370496.0
            /* this branch was tested exhaustively with/without FMA by Vincenzo
               Innocente from 2^51 to 2^52 (commit 1bd85b8) */
            ah = 2*ax;
            al = 0.5/ax;
          } else { // |x| >= 4503599627370496.0
            if((u>=(ulong)0x7ff0000000000000UL)) return x + x; // +-inf or nan
            off = 0x3fe;
            ah = ax;
            al = 0;
          }

          b64u64_u t = new() { f = ah};
          int ex = (int)(t.u>>52), e = ex - off;
          t.u &= ~(ulong)0>>12;
          double ed = e;
          ulong i = t.u>>(52-5);
          long d = (long)(t.u & (~(ulong)0>>17));
          ulong j = (t.u + ((ulong)B[i].c0<<33) + (ulong)((long)B[i].c1*(d>>16)))>>(52-10);
          t.u |= (ulong)0x3ff<<52;
          int i1 = (int)(j>>5), i2 = (int)(j&0x1f);
          double r = r1[i1]*r2[i2], dx = __builtin_fma(r, t.f, -1), dx2 = dx*dx;
          double f = dx2*((c[0] + dx*c[1]) + dx2*((c[2] + dx*c[3]) + dx2*c[4]));
          const double l2h = 0.6931471805598903, l2l = 5.497923018708371e-14;
          double lh = l2h*ed + (l1[i1][1] + l2[i2][1]);
          double ll = l2l*ed + l1[i1][0] + l2[i2][0] + al/ah + f;
          ll += dx;
          lh *= __builtin_copysign(1, x);
          ll *= __builtin_copysign(1, x);
          double eps = 1.63e-19;
          // revision 03523e1 fails with eps=0.997*eps, x=1.47310509672166e+141 and rndz
          double lb = lh + (ll - eps), ub = lh + (ll + eps);
          if (lb == ub) return lb;
          if(ax<0.25) return as_asinh_zero(x,x2h,x2l);
          return as_asinh_refine(x, ah, al, 1.4426950408889634*__builtin_fabs(lb));
        }

        static double
        as_asinh_database(double x, double f){
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\u0863\u7645\u0F94\u3FD0\u343C\u067F\uCB35\u3FCF\u0000\u0000\u0000\u3C60\uB287\u9315\uF0A7\u3FD1\uFEBA\uAE88\uB68A\u3FD1\u0000\u0000\u0000\u3C70\uACB7\u8FF7\uB961\u3FD2\u4E25\uD9AA\u7781\u3FD2\u0000\u0000\u0000\uBC70\u3AA7\u683F\u89EF\u3FD3\uF1AF\uDB6D\u3F52\u3FD3\u0000\u0000\u0000\u3C70\u9DDA\u0C77\uB07E\u3FD3\uD8F6\u3E1A\u6430\u3FD3\u0000\u0000\u0000\u3C70\uB6D3\uDF33\u8441\u3FD4\uF0A4\u5800\u2E38\u3FD4\u0000\u0000\u0000\u3C70\u1C1E\u068C\u87BD\u3FD6\u9226\u75D4\u16CC\u3FD6\u0000\u0000\u0000\uBC70\uA056\u4453\u740C\u3FD8\u2A1D\uAD13\uE4F2\u3FD7\u0000\u0000\u0000\u3C70\u167E\uDA11\u91AC\u3FD8\u3FFD\u924A\u009D\u3FD8\u0000\u0000\u0000\u3C70\uC9CC\u479F\uAFC3\u3FDB\uE7D2\u3250\uE377\u3FDA\u0000\u0000\u0000\u3C70\uB483\u9F17\u5986\u3FDC\u5C95\u9191\u7EFA\u3FDB\u0000\u0000\u0000\u3C70\u7986\u7978\u8BE8\u3FDC\uFE0A\u85E0\uAD04\u3FDB\u0000\u0000\u0000\uBC70\u01E1\u6ABB\u73B4\u3FDE\uAB53\u9861\u6803\u3FDD\u0000\u0000\u0000\u3C70\u68B0\u6DA2\uD623\u3FDE\u8126\u8F63\uC0CB\u3FDD\u0000\u0000\u0000\u3C70\u1951\uBAFC\u399E\u3FDF\uAB77\u519F\u1A4F\u3FDE\u0000\u0000\u0000\uBC70\uD471\u5AB0\u7097\u3FDF\u6EA6\u8BCD\u4BAE\u3FDE\u0000\u0000\u0000\u3C70\u60B7\uA377\uBDD4\u3FDF\u8C09\u6EB8\u90F1\u3FDE\u0000\u0000\u0000\u3C70\uBFDD\uEFB4\uEE72\u3FDF\uBED8\u1A88\uBC79\u3FDE\u0000\u0000\u0000\u3C70\uB741\uD6BD\u2339\u3FE0\u4555\u64E3\u0B22\u3FDF\u0000\u0000\u0000\u3C70\u1A23\u831B\u9E7C\u3FE0\u9138\uC3C8\uE694\u3FDF\u0000\u0000\u0000\u3C70\uFC3B\uC862\u6D32\u3FE1\u66DB\u3340\uA9C9\u3FE0\u0000\u0000\u0000\uBC80\u083D\u4132\u5795\u3FE8\u5C88\uFE57\u7425\u3FE6\u0000\u0000\u0000\uBC80\u7E11\uB60F\uA5C3\u3FE8\u5A17\uD441\uB23A\u3FE6\u0000\u0000\u0000\uBC80\uDD04\uB419\u740E\u3FE9\uD47D\u7535\u54AB\u3FE7\u0000\u0000\u0000\u3C80\u011A\uCC06\u16D9\u3FEA\u1062\u5D85\uD375\u3FE7\u0000\u0000\u0000\uBC80\u13D1\uBE22\uB635\u3FEB\uCFA9\uCAE3\u1167\u3FE9\u0000\u0000\u0000\u3C80\u42F0\uEBF5\u4B21\u3FED\u47D1\uE4DD\u3FC7\u3FEA\u0000\u0000\u0000\uBC80\u2406\u6FFD\uB851\u3FF7\u914A\uB178\uF5D3\u3FF2\u0000\u0000\u0000\u3C90\uE2E2\u9116\u295B\u3FF9\u9760\u8863\uBFFA\u3FF3\u0000\u0000\u0000\u3C90\u7140\u5E32\uEDC6\u3FFF\u4F9B\u1E84\u10F9\u3FF7\u0000\u0000\u0000\u3C90\u0B4B\u7B3F\u7E37\u4005\u1415\u73F4\u6E2C\u3FFB\u0000\u0000\u0000\u3C90\u1918\u06A2\u056B\u4026\u5288\u6D05\uC0A2\u4008\u0000\u0000\u0000\u3CA0\u979C\uB5E5\u43E1\u4038\uEB84\u8201\u0F97\u400F\u0000\u0000\u0000\u3CA0\uCD25\u69C4\uEE8F\u409F\u1E90\uEBB5\uA19A\u4020\u0000\u0000\u0000\uBCC0\u1C90\uC02B\uFBC6\u4170\uBB69\uCD53\u6369\u4031\u0000\u0000\u0000\u3CD0"), 3); /* double db[][3]: 105 values */
          double ax = __builtin_fabs(x);
          int a = 0, b = 35 - 1, /* the C's sizeof(db)/sizeof(db[0]) */ m = (a + b)/2;
          while (a <= b) { // binary search
            if (db[m][0] < ax)
              a = m + 1;
            else if (db[m][0] == ax) {
              double sgn = __builtin_copysign(1,x);
              f = sgn*db[m][1] + sgn*db[m][2];
              break;
            } else
              b = m - 1;
            m = (a + b)/2;
          }
          return f;
        }

        static double as_asinh_refine(double x, double zh, double zl, double a){
          DoubleTable t1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uA000\uA4AF\u3FEE\u0000\uE000\u5818\u3FED\u0000\uE000\u199B\u3FEC\u0000\u9800\uE89F\u3FEA\u0000\u8000\uC491\u3FE9\u0000\u4000\uACE5\u3FE8\u0000\u7000\uA114\u3FE7\u0000\u6800\uA09E\u3FE6\u0000\uE000\uAB07\u3FE5\u0000\uD800\uBFDA\u3FE4\u0000\u5000\uDEA6\u3FE3\u0000\u0800\u06FE\u3FE3\u0000\u7000\u387A\u3FE2\u0000\u4000\u72B8\u3FE1\u0000\u7000\uB558\u3FE0\u0000\u0000\u0000\u3FE0")); /* double t1[]: 17 values */
          DoubleTable t2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u6800\uE9D9\u3FEF\u0000\u2800\uD3C2\u3FEF\u0000\u3800\uBDBA\u3FEF\u0000\u8000\uA7C1\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\uB000\u7BFD\u3FEF\u0000\u7800\u6632\u3FEF\u0000\u5800\u5076\u3FEF\u0000\u4800\u3AC9\u3FEF\u0000\u3800\u252B\u3FEF\u0000\u2000\u0F9C\u3FEF\u0000\uF000\uFA1B\u3FEE\u0000\uA000\uE4AA\u3FEE\u0000\u3000\uCF48\u3FEE\u0000\u8800\uB9F4\u3FEE")); /* double t2[]: 16 values */
          DoubleTable t3 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\uFE9D\u3FEF\u0000\u5800\uFD3A\u3FEF\u0000\u9800\uFBD7\u3FEF\u0000\uE800\uFA74\u3FEF\u0000\u4800\uF912\u3FEF\u0000\uB800\uF7AF\u3FEF\u0000\u3800\uF64D\u3FEF\u0000\uC800\uF4EA\u3FEF\u0000\u6800\uF388\u3FEF\u0000\u1800\uF226\u3FEF\u0000\uD000\uF0C3\u3FEF\u0000\uA000\uEF61\u3FEF\u0000\u7800\uEDFF\u3FEF\u0000\u6800\uEC9D\u3FEF\u0000\u6000\uEB3B\u3FEF")); /* double t3[]: 16 values */
          DoubleTable t4 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uD000\uFFE9\u3FEF\u0000\uA000\uFFD3\u3FEF\u0000\u7800\uFFBD\u3FEF\u0000\u4800\uFFA7\u3FEF\u0000\u1800\uFF91\u3FEF\u0000\uE800\uFF7A\u3FEF\u0000\uC000\uFF64\u3FEF\u0000\u9000\uFF4E\u3FEF\u0000\u6000\uFF38\u3FEF\u0000\u3800\uFF22\u3FEF\u0000\u0800\uFF0C\u3FEF\u0000\uD800\uFEF5\u3FEF\u0000\uA800\uFEDF\u3FEF\u0000\u8000\uFEC9\u3FEF\u0000\u5000\uFEB3\u3FEF")); /* double t4[]: 16 values */
          DoubleCube LL = new DoubleCube(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B24\u2E43\u3F96\u54B8\u34BB\u45AF\uBD57\uDE70\uC05C\u7E3E\uB9E1\u0000\uE4A8\u2E42\u3FA6\u3120\uEADF\u11A4\u3D31\uB119\u27AB\uFF30\u3A2C\u0000\u33F1\uA2B2\u3FB0\uAF80\uEC78\u8AC4\uBD58\u5DFD\u7CA7\uFA08\u3A24\u0000\u056C\u2E43\u3FB6\uB700\uE8B0\uBD65\u3D16\u2C24\u6036\u18E1\uBA0B\u0000\uCBD6\uB9D3\u3FBB\uC2B0\uA55E\uE14A\u3D5D\u2A6B\uF186\u6AC3\uBA1C\u0000\u44DA\uA2B2\u3FC0\uEA70\u487F\u4DEF\u3D59\u1ACF\uA458\uEAD1\uBA1D\u8000\uA9B7\u687A\u3FC3\uB220\uA50D\uCEC9\u3D49\u8E0E\u684F\u4A70\u3A23\u0000\uFABA\u2E42\u3FC6\uEB00\u7A3A\u6904\uBD3D\u44E2\uF791\uE061\uBA04\u8000\u56D2\uF40B\u3FC8\u2E20\u55FD\uE7D7\u3D5D\u1489\uCF00\uDC7E\u3A1B\u0000\uB61F\uB9D3\u3FCB\u1200\u445B\u14F1\u3D1C\u5B58\uCBDC\u1D78\u3A2A\u8000\u11F0\u7F9C\u3FCE\uAE70\u000D\uE3E0\uBD46\uDE98\u9FAD\uA455\u3A16\u4000\u42EC\uA2B2\u3FD0\u5FE8\u852A\uB7CF\u3D5B\u43BD\u11EE\u6AEF\u3A2A\u4000\u6C76\u0596\u3FD2\u2940\uF214\uD3A5\u3D2A\u0652\u4FA1\uCC34\u3A25\uC000\u98AA\u687A\u3FD3\u2F00\u7184\u6236\u3D21\u9E43\uFE1F\uB428\uBA10\u4000\uC93F\uCB5E\u3FD4\u5130\u80EA\uD509\u3D53\uB1C4\uA083\u7F0E\u3A26\u4000\uFEFA\u2E42\u3FD6\u2640\u1B0E\u432A\uBD38\u40F3\uF6AF\u03F2\u3A28\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B40\u2E46\u3F56\u7318\u03B9\u61D0\u3D50\u2E1E\uE66A\u7FAE\u3A2D\u0000\uC920\u2E44\u3F66\u2390\uFF5E\u5A7B\u3D59\u1350\u8A87\u7E78\uBA0F\u0000\uE330\uA2B1\u3F70\uA3A0\uA65A\uA3A1\u3D42\u5442\uC960\u4599\uBA25\u0000\u67C0\u2E43\u3F76\uDDC0\uB6D9\uA995\uBD24\u4F33\u9B25\u6BB7\uB9B5\u0000\u49A0\uB9D4\u3F7B\u9BC0\uC42E\uA119\u3D58\u61F1\uD8D6\uECF7\uBA28\u0000\uF190\uA2B1\u3F80\u10A8\u71BD\u8637\u3D58\u0155\uDE7F\u9731\u3A1E\u0000\uD110\u687A\u3F83\uA1C8\u347C\u026A\u3D5E\u444D\u2522\uADC6\u39EF\u0000\u6F28\u2E43\u3F86\u70B8\uF71B\u5B84\u3D52\u2D27\u9861\uCB3F\uB9FF\u0000\u7B38\uF40B\u3F88\u7580\u4FD4\u2A0A\uBD46\uF6A1\u35D9\uCB3C\u3A23\u0000\uABB0\uB9D3\u3F8B\u7860\uF94D\uEC48\uBD50\u4CC7\u410E\uB47D\uBA26\u0000\uB230\u7F9B\u3F8E\u7A00\uCBC9\u4415\u3D4E\u7231\uDB67\u729F\uBA23\u0000\u2478\uA2B2\u3F90\uB030\u4505\uB73F\uBD5C\u370A\uA3BC\uB3B3\uBA21\u0000\u91E8\u0596\u3F92\u2640\u412F\uBCC3\uBD4A\u8673\u98E4\uE6E9\uBA0F\u0000\u7680\u687A\u3F93\u7A90\uE5C9\u3901\uBD54\u5D88\uD52A\u54CD\u39FB\u0000\uB5D8\uCB5E\u3F94\u13B8\uF00F\uF106\uBD58\uE148\uF5FC\uF793\uBA28\u0000\u2B24\u2E43\u3F96\u54B8\u34BB\u45AF\uBD57\uDE70\uC05C\u7E3E\uB9E1\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2E7B\u3F16\uA680\u5640\u6862\uBD38\u0F65\uDB91\u4BF0\uBA23\u0000\uF600\u2E35\u3F26\u96A0\u96B6\uEE3D\uBD42\u8655\uCD55\u2948\u3A1A\u0000\uB200\uA2B4\u3F30\u6500\uCF11\u3EDB\u3D05\uD0E4\uCCF6\uFC26\uB9EC\u0000\uE100\u2E4B\u3F36\u4000\u3461\u83E3\u3CB7\uE63A\uDA30\u4B96\uBA20\u0000\u8500\uB9E0\u3F3B\uCB20\uF20A\u0785\uBD46\uDFF1\u9BF7\u3336\uB9FF\u0000\u4D00\uA2B9\u3F40\u3530\uA273\uD4B3\u3D5F\uEFF1\u5575\u85A3\uB9F6\u0000\u0F80\u6881\u3F43\u1300\u6DC8\uDED2\u3D07\u79BF\uABCA\uC4D1\uB9F4\u0000\u8780\u2E47\u3F46\uF630\uE9A1\uD2BE\u3D57\uD130\u3B7A\u6023\u3A28\u0000\uB480\uF40C\u3F48\u71C0\uEAF4\uF034\uBD5A\u57B7\u822D\uE748\u3A1A\u0000\u9400\uB9D0\u3F4B\u20F0\u013A\uA223\uBD57\u75B6\u0870\uE499\uBA21\u0000\u2C80\u7FA3\u3F4E\u9BD0\uB1B5\u2E67\uBD4B\u0FA6\uEDA3\u4A41\uBA25\u0000\u3700\uA2B2\u3F50\uC7A0\uFF4A\uAD97\uBD37\u71DD\uA913\u932D\u3A2F\u0000\u3380\u059A\u3F52\uF400\uD90D\u6422\uBD39\u2ED3\uFBBF\u0800\uBA19\u0000\u8240\u6879\u3F53\u8120\u4001\uF905\u3D30\u8F9A\u01E4\u567E\u3A29\u0000\u2C00\uCB60\u3F54\u0B50\uA5EC\uD709\uBD40\u35D2\uD446\u53DF\u3A12\u0000\u2B40\u2E46\u3F56\u7318\u03B9\u61D0\u3D50\u2E1E\uE66A\u7FAE\u3A2D\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\u3007\u3ED6\uAAA0\u8E5A\uB0E3\uBD4D\u15B9\uB948\u59A7\u3A22\u0000\u6000\u300F\u3EE6\u4380\u5580\uB1C7\u3D32\uE3E4\uBA01\u8CAB\u3A27\u0000\u5000\uA211\u3EF0\u7590\u3730\uFF22\uBD55\uE49D\uEACF\u074F\u3A08\u0000\uC000\u2E1E\u3EF6\uCE40\u6487\u5D6F\uBD28\u9276\u074B\u5485\u3A20\u0000\u1000\uBA30\u3EFB\u9210\u8A7C\uF5D5\uBD4A\uFF5F\u0FD2\u0A8C\uBA23\u0000\u9800\uA322\u3F00\u3BD0\uA088\u90FA\u3D45\u9947\uDA99\u5E9B\u3A29\u0000\u1000\u682F\u3F03\uFAF8\u376E\u0224\u3D5F\u0D10\u0DB5\u843C\uBA25\u0000\u8000\u2E3D\u3F06\uD4A0\u3DAE\u42C1\uBD41\uCE87\u1183\u68A6\u3A2C\u0000\uD800\uF44D\u3F08\u9310\uF399\uA489\uBD4A\u54EA\u3768\u1C5C\u3A11\u0000\u1000\uB960\u3F0B\u3638\u8B6A\u904D\u3D59\u3C8F\u5449\uC895\u3A28\u0000\u4000\u7F74\u3F0E\uCBA8\uDBE7\u785D\u3D55\uD70C\uCDE7\u7FF3\u3A1E\u0000\u3000\uA2C5\u3F10\u0D50\u780D\uD9E8\uBD46\u6693\u7810\uD9C1\u3A1A\u0000\u3400\u05D1\u3F12\uFCC0\uE893\u14A2\uBD42\u9822\u500C\u48A9\u3A25\u0000\u2800\u685E\u3F13\u1030\u8646\u2358\u3D4E\u2D88\u26DA\uA97B\u3A12\u0000\u1800\uCB6C\u3F14\uE0D8\uCEA9\uB7CF\u3D52\uB824\u48A6\u0950\uBA25\u0000\u0000\u2E7B\u3F16\uA680\u5640\u6862\uBD38\u0F65\uDB91\u4BF0\uBA23"), 17, 3); /* double LL[4][17][3]: 204 values */
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FE0\u6E3B\uEE51\u4B67\u3902\u0000\u0000\u0000\uBFD0\u9A8D\u4319\u32CE\uB919\u5555\u5555\u5555\u3FC5\uF91F\uC15C\u5540\u3C65"), 2); /* double ch[][2]: 6 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFC0\u754F\u99A0\u9999\u3FB9\u3157\u555C\u5555\uBFB5")); /* double cl[3]: 3 values */
          b64u64_u t = new() { f = zh};

          int ex = (int)(t.u>>52), e = ex - 0x3ff + (zl==0.0 ? 1 : 0);
          t.u &= ~(ulong)0>>12;
          t.u |= (ulong)0x3ff<<52;
          double ed = e;
          b64u64_u v = new() { f = a - ed + 1.0000076293945312};
          ulong i = (v.u - ((ulong)0x3ff<<52))>>(52-16);
          int i1 = (int)((i>>12)&0x1f), i2 = (int)((i>>8)&0xf), i3 = (int)((i>>4)&0xf), i4 = (int)(i&0xf);
          const double l20 = 0.34657359027994517, l21 = 2.7489615093542512e-14, l22 = -6.562349208892628e-28;
          double el2 = l22*ed, el1 = l21*ed, el0 = l20*ed;
          double* L = stackalloc double[3]; // the C's double L[3]
          L[0] = LL[0][i1][0] + LL[1][i2][0] + (LL[2][i3][0] + LL[3][i4][0]);
          L[1] = LL[0][i1][1] + LL[1][i2][1] + (LL[2][i3][1] + LL[3][i4][1]);
          L[2] = LL[0][i1][2] + LL[1][i2][2] + (LL[2][i3][2] + LL[3][i4][2]);
          L[0] += el0;
          double t12 = t1[i1]*t2[i2], t34 = t3[i3]*t4[i4];
          double th = t12*t34, tl = __builtin_fma(t12,t34,-th);
          double dh = th*t.f, dl = __builtin_fma(th,t.f,-dh);
          double sh = tl*t.f, sl = __builtin_fma(tl,t.f,-sh);
          double xl, xh = fasttwosum(dh-1, dl, out xl);
          if(zl != 0.0){
            t.f = zl;
            t.u -= (ulong)((long)e<<52);
            xl += th*t.f;
          }
          xh = adddd(xh, xl, sh, sl, out xl);
          sl = xh*(cl[0] + xh*(cl[1] + xh*cl[2]));
          sh = polydd(xh, xl, 3, ch, ref sl);
          sh = muldd_acc(xh, xl, sh, sl, out sl);
          sh = adddd(sh, sl, el1, el2, out sl);
          sh = adddd(sh, sl, L[1], L[2], out sl);
          double v2, v0 = fasttwosum(L[0], sh, out v2);
          double v1 = fasttwosum(v2, sl, out v2);
          v0 = fasttwosum(v0,v1, out v1);
          v1 = fasttwosum(v1,v2, out v2);
          v0 *= __builtin_copysign(2,x);
          v1 *= __builtin_copysign(2,x);
          v2 *= __builtin_copysign(2,x);
          t.f = v1;
          if(((t.u&(~(ulong)0>>12)) == 0)){
            b64u64_u w = new() { f = v2};
            if(((w.u^t.u)>>63) != 0)
              t.u--;
            else
              t.u++;
            v1 = t.f;
          }
          b64u64_u t0 = new() { f = v0};
          ulong er = ((t.u + 41) & (~(ulong)0>>12)), de = ((t0.u>>52)&0x7ff) - ((t.u>>52)&0x7ff);
          double res = v0 + v1;
          if((de>99 || er<80)) return as_asinh_database(x,res);
          return res;
        }
    }
}
