// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/acosh/acosh.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded inverse hyperbolic cosine function for the
//    binary64 floating point format.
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

    public static unsafe class CoreMathAcosh
    {
        /* References:
           [1] Tight and rigourous error bounds for basic building blocks of
               double-word arithmetic, by Mioara Joldeş, Jean-Michel Muller,
               and Valentina Popescu, ACM Transactions on Mathematical Software,
               44(2), 2017.0
        */

        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        /* Reference: Handbook of Floating-Point Arithmetic, Algorithm 4.4.0
           Theorem 4.1 from "On the Robustness of the 2Sum and Fast2Sum Algorithms"
           by Sylvie Boldo, Stef Graillat and Jean-Michel Muller,
           ACM Transactions on Mathematical Software, 2017 says:
           t = (a+b) - s + alpha with |alpha| <= 2^(-p+1) ulp(s) [here p=53] */
        static double twosum(double a, double b, out double t){
          double s = a + b;
          double a_prime = s - b;
          double b_prime = s - a_prime;
          double delta_a = a - a_prime;
          double delta_b = b - b_prime;
          t = delta_a + delta_b;
          return s;
        }

        // this function returns twosum(xh,ch) + (xl + cl)
        static double adddd(double xh, double xl, double ch, double cl, out double l) {
          double s = twosum (xh, ch, out l);
          l += xl + cl;
          return s;
        }

        /* This function implements Algorithm 10 (DWTimesDW1) from [1]
           Its relative error (for round-to-nearest ties-to-even) is bounded by 7u^2
           (Theorem 5.1 of [1]), where u = 2^-53 for double precision,
           assuming xh = RN(xh + xl), which implies |xl| <= 1/2 ulp(xh),
           and similarly for ch, cl. */
        static double muldd_acc(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += alhh + ahlh;
          return fasttwosum(ahhh, ahhl, out l);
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
          double cl, ch = fasttwosum (c[i][0], l, out cl);
          cl += c[i][1];
          while(--i>=0){
            ch = muldd_acc(xh, xl, ch, cl, out cl);
            double tl, th = fasttwosum (c[i][0], ch, out tl);
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        static double  as_acosh_one(double x, double sh, double sl){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFB5\u4AF1\u5555\u5555\uBC55\u3333\u3333\u3333\u3F93\u3F0E\u9893\u9999\u3C29\u6DB7\uB6DB\uDB6D\uBF76\uC6B7\uB16E\u4929\u3C02\u71C7\uC71C\u1C71\u3F5F\u5E2C\u5E26\u56D4\u3BDC\uA2E9\u2E8B\uE8BA\uBF46\u8D3D\uE718\uD50C\u3BE6\uEC43\u4EC4\uC4EC\u3F31\u399A\uD1CF\u6791\u3BDC\u914F\u9999\u9999\uBF1C\u2E2A\u408A\uE0D9\u3BBE\u48E2\u7876\uA878\u3F07\u8012\u81E0\uCEA2\uBBA1\uB4B9\u0D0C\uFDE5\uBEF3\u3D9D\u0140\u3351\u3B70\u0A74\uBF8A\u2EF3\u3EE1\u7043\u5178\u9C6B\u3AFF"), 2); /* double ch[][2]: 20 values */

          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u6EA9\uD129\uF3B9\uBECD\u98EB\u7D22\u681D\u3EBA\uA449\u7B1C\u7EAD\uBEA7\u721F\uDDB3\uEDD2\u3E94\uEE23\u3531\uBF17\uBE81\uE255\u9230\u1322\u3E66")); /* double cl[]: 6 values */

          double y2 = x * (cl[0] + x * (cl[1] + x * (cl[2] + x * (cl[3] + x * (cl[4] + x * (cl[5]))))));
          double y1 = polydd(x, 0, 10, ch, ref y2);
          y1 = mulddd(y1, y2, x, out y2);
          double y0 = fasttwosum(1, y1, out y1);
          y1 += y2;
          y0 = muldd_acc(y0, y1, sh, sl, out y1);
          return y0 + y1;
        }

        // coefficient of a linear piece-wise approximation of log2(x) in [1,2] range with an error ~< 5.8e-4
        static UShortShortRows B => new UShortShortRows(Intrinsics.ConstantData("\u012D\u6BAD\u1C15\u60D2\u3447\u5697\u49EB\u4CF0\u5D25\u43D1\u6E18\u3B2E\u7CE1\u32FE\u899F\u2B38\u946C\u23D5\u9D60\u1CCC\uA491\u1619\uAA16\u0FB4\uAE02\u0999\uB068\u03C2\uB157\uFE2C\uB0E1\uF8D2\uAF15\uF3B1\uAC00\uEEC4\uA7B1\uEA0A\uA232\uE57E\u9B91\uE11F\u93D8\uDCEA\u8B12\uD8DC\u8149\uD4F4\u7685\uD12F\u6AD1\uCD8C\u5E33\uCA08\u50B5\uC6A3\u425D\uC35A\u3333\uC02D\u233E\uBD1A\u1284\uBA1F")); /* struct {ushort c0; short c1;} B[]: 32 rows */
        // 20-bit approximation of 2^(-i/32)
        static DoubleTable r1 => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u5076\u3FEF\u0000\u0000\uA4B0\u3FEE\u0000\u0000\uFC98\u3FED\u0000\u0000\u5818\u3FED\u0000\u0000\uB720\u3FEC\u0000\u0000\u199C\u3FEC\u0000\u0000\u7F76\u3FEB\u0000\u0000\uE8A0\u3FEA\u0000\u0000\u5504\u3FEA\u0000\u0000\uC492\u3FE9\u0000\u0000\u3738\u3FE9\u0000\u0000\uACE6\u3FE8\u0000\u0000\u258A\u3FE8\u0000\u0000\uA114\u3FE7\u0000\u0000\u1F76\u3FE7\u0000\u0000\uA09E\u3FE6\u0000\u0000\u247E\u3FE6\u0000\u0000\uAB08\u3FE5\u0000\u0000\u342C\u3FE5\u0000\u0000\uBFDA\u3FE4\u0000\u0000\u4E08\u3FE4\u0000\u0000\uDEA6\u3FE3\u0000\u0000\u71A8\u3FE3\u0000\u0000\u06FE\u3FE3\u0000\u0000\u9E9E\u3FE2\u0000\u0000\u387A\u3FE2\u0000\u0000\uD488\u3FE1\u0000\u0000\u72B8\u3FE1\u0000\u0000\u1302\u3FE1\u0000\u0000\uB558\u3FE0\u0000\u0000\u59B0\u3FE0\u0000\u0000\u0000\u3FE0")); /* double r1[]: 33 values */
        // 20-bit approximation of 2^(-i/1024)
        static DoubleTable r2 => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\uFA74\u3FEF\u0000\u0000\uF4EA\u3FEF\u0000\u0000\uEF62\u3FEF\u0000\u0000\uE9DA\u3FEF\u0000\u0000\uE452\u3FEF\u0000\u0000\uDECC\u3FEF\u0000\u0000\uD946\u3FEF\u0000\u0000\uD3C2\u3FEF\u0000\u0000\uCE3E\u3FEF\u0000\u0000\uC8BC\u3FEF\u0000\u0000\uC33A\u3FEF\u0000\u0000\uBDBA\u3FEF\u0000\u0000\uB83A\u3FEF\u0000\u0000\uB2BC\u3FEF\u0000\u0000\uAD3E\u3FEF\u0000\u0000\uA7C2\u3FEF\u0000\u0000\uA246\u3FEF\u0000\u0000\u9CCA\u3FEF\u0000\u0000\u9750\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\u0000\u8C60\u3FEF\u0000\u0000\u86E8\u3FEF\u0000\u0000\u8172\u3FEF\u0000\u0000\u7BFE\u3FEF\u0000\u0000\u768A\u3FEF\u0000\u0000\u7116\u3FEF\u0000\u0000\u6BA4\u3FEF\u0000\u0000\u6632\u3FEF\u0000\u0000\u60C2\u3FEF\u0000\u0000\u5B52\u3FEF\u0000\u0000\u55E4\u3FEF\u0000\u0000\u5076\u3FEF")); /* double r2[]: 33 values */
        // natural logarithm of 1/r1[i]
        static DoubleRows l1 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u15B3\u0383\u69E2\uBD12\u0000\uACD4\u2E4E\u3F96\uFC47\u8BDD\uF255\uBD23\u8000\uE721\u2E3C\u3FA6\uEFB5\u3C34\u7EA1\u3D20\uC000\u6D3E\uA2AB\u3FB0\uD3BA\u7084\uF3E7\u3D38\uC000\u86D8\u2E4A\u3FB6\u1A7E\u005F\uD92A\uBD18\uC000\u7062\uB9DB\u3FBB\uBFE5\uE799\u8239\u3D35\uC000\uA22C\uA2B1\u3FC0\u93B7\uF5F5\u93FC\uBD3A\u8000\u0A29\u687F\u3FC3\uD2B5\uC32F\uB4CA\uBD1D\u4000\u16B6\u2E41\u3FC6\u0F3B\u92EE\uE65A\uBD10\u6000\uE4DF\uF409\u3FC8\u75F1\u83D4\u2613\uBD38\uC000\u5001\uB9D1\u3FCB\u513B\u6207\u5988\uBD33\u0000\u8C94\u7F9A\u3FCE\uCEB7\u7496\u11F8\u3D38\uB000\u52DD\uA2B0\u3FD0\u435C\uC6CB\u991E\u3D34\u3000\u5EF7\u0595\u3FD2\u8927\uBFEB\u581A\uBD34\u1000\uD912\u687B\u3FD3\u2703\uF694\uAB48\u3D3C\u5000\u8F2B\uCB5E\u3FD4\uE132\u52FD\uF2C4\uBD0D\u0000\u20E2\u2E44\u3FD6\u74BD\u4FDB\u109F\u3D26\uA000\u2C46\u9129\u3FD7\u7696\uBDAC\uB95F\uBD36\u7000\uF84E\uF40A\u3FD8\uCBDA\uA880\u394F\u3D17\u5000\u8F86\u56ED\u3FDA\uCCAB\uA94E\u0B06\uBD15\u4000\u505B\uB9D6\u3FDB\u8989\uF0B3\uE2AB\uBD3B\u8000\u1E72\u1CB9\u3FDD\uDA04\u1E34\uD6BF\uBD37\u2000\u139E\u7F9D\u3FDE\uE6ED\uE14D\u23C1\uBD34\uE000\uB9B0\uE27D\u3FDF\uBBC2\uA0EF\u46F1\u3D3C\uA800\u5060\uA2B2\u3FE0\u6018\u4E3E\u34FE\u3D28\uA000\u4482\u5424\u3FE1\uB650\u0F02\uA03D\u3D16\u8800\u3129\u0597\u3FE2\u6F30\u5652\u4370\u3D3D\uE000\u145D\uB707\u3FE2\u05C5\u7284\u0233\uBD2A\u2800\u0E0B\u687B\u3FE3\u2BF1\uA10D\uDBDD\uBD24\u6800\u5D3F\u19EC\u3FE4\u54F2\u25D1\u7D0A\u3D3F\u2000\u9FC0\uCB5F\u3FE4\u3B18\u4D80\u5EDE\u3D31\uA800\u8421\u7CD2\u3FE5\u6730\u93C7\uF357\u3D2E\u3800\uFEFA\u2E42\u3FE6"), 2); /* double l1[][2]: 66 values */
        // natural logarithm of 1/r2[i]
        static DoubleRows l2 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u8E99\uC363\uABDA\u3D35\u0000\u81E0\u31EC\u3F46\uE239\uE9BB\u6B8B\uBD21\u0000\u1270\u2FD8\u3F56\u42EB\u3155\u64C6\uBD33\u0000\u0508\uA252\u3F60\uC900\uE459\u34AB\u3D27\u0000\uC1D0\u2DAD\u3F66\u31BF\u7614\uCF8A\u3D30\u0000\u94D0\uB9FF\u3F6B\u8708\u8EB7\uA271\u3D2D\u0000\uDEF8\uA2A2\u3F70\u9B93\u62C5\u4ADA\u3D33\u0000\uFAE4\u68C0\u3F73\u82D4\u3766\u09AB\u3D3D\u0000\uE4F8\u2E58\u3F76\u9211\u9432\uCB7B\uBD23\u0000\uD28C\uF46B\u3F78\u41D0\u297C\uEC5C\uBD2E\u0000\u3120\uB9F8\u3F7B\uD150\u9395\u411B\uBD36\u0000\u8F30\u7FFF\u3F7E\u053C\u9A43\uC0E5\uBD31\u0000\u006E\uA2C0\u3F80\u77B6\u96E0\u5065\u3D16\u0000\uB6F0\u05BD\u3F82\uAA27\uCE6F\u256B\u3D3E\u0000\uC86E\u6877\u3F83\uC8D1\u67B0\uD424\u3CCB\u0000\u5578\uCB6F\u3F84\uF0F0\u132F\u4F92\uBD3C\u0000\u0E8C\u2E23\u3F86\uB390\u8BFA\u0BE0\uBD38\u0000\u40F6\u9114\u3F87\uB1F7\u19CE\u0B13\uBD3F\u0000\u020A\uF443\u3F88\uE99B\uFB8D\u65FC\u3D2A\u0000\uBEF4\u572D\u3F8A\u779C\u85D3\u2338\u3D14\u0000\u49A6\uB9D4\u3F8B\u6EDB\u9E64\u46A5\u3D3F\u0000\u491C\u1CB8\u3F8D\u1446\u11C1\u3D2F\uBD3C\u0000\uD2AA\u7FD9\u3F8E\uE0CC\u78A1\u763F\u3D27\u0000\uF978\uE2B6\u3F8F\uC043\uFC60\u4C37\u3D3B\u0000\uC7A5\uA2A7\u3F90\u9BE3\u2285\uB8A8\uBD15\u0000\uCA86\u5412\u3F91\u6400\u9FC0\u2D8C\uBD3F\u0000\u9005\u059C\u3F92\u378D\u9C20\u80E7\uBD3E\u0000\uF49B\uB703\u3F92\u9BDB\uE432\u8256\u3D36\u0000\u1A8D\u688A\u3F93\u48C3\u1DA2\uE974\u3D37\u0000\uC7BA\u19ED\u3F94\u602B\uCCCE\u330D\u3D2E\u0000\u34FA\uCB70\u3F94\uEEFB\u5D18\uF32B\u3CE2\u0000\u1187\u7CD0\u3F95\u15B3\u0383\u69E2\uBD12\u0000\uACD4\u2E4E\u3F96"), 2); /* double l2[][2]: 66 values */
        /* x+c[0]*x^2+c[1]*x^3+...+c[4]*x^6 is a degree-6 approximation of log(1+x),
           with absolute error bounded by 2^-85.878 for |x| < 2^-11.296 */
        static DoubleTable c => new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFE0\u5530\u5555\u5555\u3FD5\uFFA0\uFFFF\uFFFF\uBFCF\u6366\uE33A\u9999\u3FC9\u525F\u9EF9\u5555\uBFC5")); /* double c[]: 5 values */

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_acosh(double x){
          b64u64_u ix = new() { f = x};
          if((ix.u>=0x7ff0000000000000UL)){ // x<0 or NaN/Inf
              ulong aix = ix.u<<1;
              if(ix.u==0x7ff0000000000000UL || aix>((ulong)0x7ff<<53)) return x + x; // +inf or nan
              return 0.0 / 0.0; // return sNaN and raises invalid
          }

          if(((long)ix.u<=0x3ff0000000000000L)){ // 0 <= x <= 1
            if(ix.u==0x3ff0000000000000UL) return 0; // x=1
            return 0.0 / 0.0; // return sNaN and raises invalid
          }
          // now x > 1
          double g, eps;
          int off = 0x3fe;
          b64u64_u t = ix;
          if(ix.u<0x3ff1e83e425aee63UL){ // 1 < x < 1.1192
            /* this branch was checked exhaustively, with and without FMA
               contraction */
            double z = x-1;
            double iz = (-0.25)/z, zt = 2*z;
            double sh = __builtin_sqrt(zt), sl = __builtin_fma(sh,sh,-zt)*(sh*iz);
            DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFB5\u2F95\u3333\u3333\u3F93\u534C\uB6D5\uDB6D\uBF76\u4356\uC1E0\u1C71\u3F5F\u0D58\uE3E4\uE8B8\uBF46\uC4FE\u825A\uC4BA\u3F31\u6D9E\u534E\u9045\uBF1C\uA76B\uAE26\u1FED\u3F07\u5342\u8CC6\u1F4F\uBEEF")); /* double cl[]: 9 values */
            double z2 = z*z, z4 = z2*z2, ds = __builtin_fma(sh*z,(cl[0] + z*(((cl[1] + z*cl[2]) + z2*(cl[3] + z*cl[4])) + z4*((cl[5] + z*cl[6]) + z2*(cl[7] + z*cl[8])))), sl);
            /* fails with eps = ds*8.864436962241484e-16 - 4.930380657631324e-32*sh, x=1.0025634919659567
               and rndz (both with/without FMA contraction) */
            eps = ds*8.881784197001252e-16 - 4.930380657631324e-32*sh;
            double lb1 = sh + (ds - eps), ub1 = sh + (ds + eps); // the C's names: C# forbids the names of the enclosing block's later locals
            if(lb1 == ub1) return lb1;
            return as_acosh_one(z, sh, sl);
          } else if((ix.u<0x405bf00000000000UL)){
            /* 1.1192 <= x < 111.75: this branch was checked
               exhaustively with/without FMA contraction */
            off = 0x3ff;
            double x2h = x*x, wh = x2h - 1, wl = __builtin_fma(x,x,-x2h);
            double sh = __builtin_sqrt(wh), ish = 0.5/wh, sl = (wl - __builtin_fma(sh,sh,-wh))*(sh*ish);
            double tl, th = fasttwosum(x, sh, out tl); tl += sl;
            t.f = th;
            g = tl/th;
            eps = 1.6305384234645282e-19;
          } else if(ix.u<0x4087100000000000UL){
            /* 111.75 <= x < 738: this branch was tested exhaustively
               with/without FMA contraction */
            DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u16E2\u1488\uC4B6\u3BD5\u005C\u0000\u0000\uBFD0\u3E6C\uFEBF\uFFFF\uBFB7\uBAE7\u91F2\uAB66\uBFAA")); /* double cl[]: 4 values */
            double z = 1/(x*x);
            g = cl[0] + z*(cl[1] + z*(cl[2] + z*cl[3]));
            eps = 1.9100592960584473e-19;
          } else if(ix.u<0x40e0100000000000UL){
            /* 738 <= x < 32896: this branch was tested exhaustively
               with/without FMA contraction */
            DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\uC6C6\u8429\uF77C\uBBC7\uF214\uFFFF\uFFFF\uBFCF\u1BFE\u6864\u0002\uBFB8")); /* double cl[]: 3 values */
            double z = 1/(x*x);
            g = cl[0] + z*(cl[1] + z*cl[2]);
            eps = 1.7364175418713157e-19;
          } else if(ix.u<0x41ea000000000000UL){ // 32896 <= x < 3489660928.0
            /* this branch was tested exhaustively with/without FMA contraction
               only for 32896 <= x < 2^16.0 */
            DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\uDD10\u2EFF\uA0ED\u3BC7\uD048\u0017\u0000\uBFD0")); /* double cl[]: 2 values */
            double z = 1/(x*x);
            g = cl[0] + z*cl[1];
            eps = 1.7321823771350442e-19;
          } else { // 3489660928.0 <= x
            g = 0;
            eps = 1.8380614955418317e-19;
          }
          int ex = (int)(t.u>>52), e = ex - off;
          t.u &= ~(ulong)0>>12; // zero out the exponent field
          double ed = e; // 2*x = (1+t/2^52)*2^ed
          ulong i = t.u>>(52-5); // upper 5 bits of the significand (without leading 1)
          long d = (long)(t.u & (~(ulong)0>>17)); // low 47 bits of the significand
          ulong j = (t.u + ((ulong)B[i].c0<<33) + (ulong)((long)B[i].c1*(d>>16)))>>(52-10);
          t.u |= (ulong)0x3ff<<52;
          int i1 = (int)(j>>5), i2 = (int)(j&0x1f);
          double r = r1[i1]*r2[i2], dx = __builtin_fma(r, t.f, -1), dx2 = dx*dx;
          double f = dx2*((c[0] + dx*c[1]) + dx2*((c[2] + dx*c[3]) + dx2*c[4]));
          /* l2h+l2l is a double-double approximation of log(2), with error less
             than 2^-102.018, and l2h representable on 42 bits, so that l2h*ed
             is exact */
          const double l2h = 0.6931471805598903, l2l = 5.497923018708371e-14;
          double lh = (l1[i1][1] + l2[i2][1]) + l2h*ed;
          double t1 = (l2l*ed) + (l1[i1][0] + l2[i2][0]);
          double t2 = f + t1;
          double t3 = g + t2;
          double ll = dx + t3;
          double lb = lh + (ll - eps), ub = lh + (ll + eps);
          if((lb==ub)) return lb;
          // 1.4426950408889634 approximates 1/log(2)
          return as_acosh_refine(x, 1.4426950408889634*lb);
        }

        static double
        as_acosh_database(double x, double f){
          // exceptional values sorted by increasing value
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\u60FE\u41B2\uBFF0\u3FF5\u93BA\uCD5F\u6031\u3FEA\u0000\u0000\u0000\u3C80\u700A\uA62B\uEFDC\u3FF9\u13A1\u48F1\u04B6\u3FF1\u0000\u0000\u0000\u3C90\uE4B2\uACFD\u5BF3\u3FFA\u5CD9\u20F3\u5857\u3FF1\u0000\u0000\u0000\uBC90\uC71F\u60DD\u5EA1\u4064\u6782\u1DCF\u2581\u4017\u0000\u0000\u0000\u3CB0\u67CE\uE4B5\uA686\u4092\u1E65\u8E7F\u1C92\u401F\u0000\u0000\u0000\u3CB0\uBD78\uEC26\uB62E\u40EC\u4D56\uAD4C\u59A2\u4027\u0000\u0000\u0000\u3CC0\u8DC0\u0964\uBF80\u40F3\uC653\u5EA5\uFCE9\u4027\u0000\u0000\u0000\uBCA0"), 3); /* double db[][3]: 21 values */
          int a = 0, b = 7 - 1, /* the C's sizeof(db)/sizeof(db[0]) */ m = (a + b)/2;
          while (a <= b) { // binary search
            if (db[m][0] < x)
              a = m + 1;
            else if (db[m][0] == x) {
              f = db[m][1] + db[m][2];
              break;
            } else
              b = m - 1;
            m = (a + b)/2;
          }
          return f;
        }

        // a is an approximation of acosh(x)/log(2)
        static double as_acosh_refine(double x, double a){
          // for 0 <= i <= 16, t1[i] is a 26-bit approximation of 2^(-i/2^4)
          DoubleTable t1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uA000\uA4AF\u3FEE\u0000\uE000\u5818\u3FED\u0000\uE000\u199B\u3FEC\u0000\u9800\uE89F\u3FEA\u0000\u8000\uC491\u3FE9\u0000\u4000\uACE5\u3FE8\u0000\u7000\uA114\u3FE7\u0000\u6800\uA09E\u3FE6\u0000\uE000\uAB07\u3FE5\u0000\uD800\uBFDA\u3FE4\u0000\u5000\uDEA6\u3FE3\u0000\u0800\u06FE\u3FE3\u0000\u7000\u387A\u3FE2\u0000\u4000\u72B8\u3FE1\u0000\u7000\uB558\u3FE0\u0000\u0000\u0000\u3FE0")); /* double t1[]: 17 values */
          // for 0 <= i < 16, t2[i] is a 26-bit approximation of 2^(-i/2^8)
          DoubleTable t2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u6800\uE9D9\u3FEF\u0000\u2800\uD3C2\u3FEF\u0000\u3800\uBDBA\u3FEF\u0000\u8000\uA7C1\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\uB000\u7BFD\u3FEF\u0000\u7800\u6632\u3FEF\u0000\u5800\u5076\u3FEF\u0000\u4800\u3AC9\u3FEF\u0000\u3800\u252B\u3FEF\u0000\u2000\u0F9C\u3FEF\u0000\uF000\uFA1B\u3FEE\u0000\uA000\uE4AA\u3FEE\u0000\u3000\uCF48\u3FEE\u0000\u8800\uB9F4\u3FEE")); /* double t2[]: 16 values */
          // for 0 <= i < 16, t3[i] is a 26-bit approximation of 2^(-i/2^12)
          DoubleTable t3 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\uFE9D\u3FEF\u0000\u5800\uFD3A\u3FEF\u0000\u9800\uFBD7\u3FEF\u0000\uE800\uFA74\u3FEF\u0000\u4800\uF912\u3FEF\u0000\uB800\uF7AF\u3FEF\u0000\u3800\uF64D\u3FEF\u0000\uC800\uF4EA\u3FEF\u0000\u6800\uF388\u3FEF\u0000\u1800\uF226\u3FEF\u0000\uD000\uF0C3\u3FEF\u0000\uA000\uEF61\u3FEF\u0000\u7800\uEDFF\u3FEF\u0000\u6800\uEC9D\u3FEF\u0000\u6000\uEB3B\u3FEF")); /* double t3[]: 16 values */
          // for 0 <= i < 16, t4[i] is a 26-bit approximation of 2^(-i/2^16)
          DoubleTable t4 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uD000\uFFE9\u3FEF\u0000\uA000\uFFD3\u3FEF\u0000\u7800\uFFBD\u3FEF\u0000\u4800\uFFA7\u3FEF\u0000\u1800\uFF91\u3FEF\u0000\uE800\uFF7A\u3FEF\u0000\uC000\uFF64\u3FEF\u0000\u9000\uFF4E\u3FEF\u0000\u6000\uFF38\u3FEF\u0000\u3800\uFF22\u3FEF\u0000\u0800\uFF0C\u3FEF\u0000\uD800\uFEF5\u3FEF\u0000\uA800\uFEDF\u3FEF\u0000\u8000\uFEC9\u3FEF\u0000\u5000\uFEB3\u3FEF")); /* double t4[]: 16 values */
          DoubleCube LL = new DoubleCube(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B24\u2E43\u3F96\u54B8\u34BB\u45AF\uBD57\uDE70\uC05C\u7E3E\uB9E1\u0000\uE4A8\u2E42\u3FA6\u3120\uEADF\u11A4\u3D31\uB119\u27AB\uFF30\u3A2C\u0000\u33F1\uA2B2\u3FB0\uAF80\uEC78\u8AC4\uBD58\u5DFD\u7CA7\uFA08\u3A24\u0000\u056C\u2E43\u3FB6\uB700\uE8B0\uBD65\u3D16\u2C24\u6036\u18E1\uBA0B\u0000\uCBD6\uB9D3\u3FBB\uC2B0\uA55E\uE14A\u3D5D\u2A6B\uF186\u6AC3\uBA1C\u0000\u44DA\uA2B2\u3FC0\uEA70\u487F\u4DEF\u3D59\u1ACF\uA458\uEAD1\uBA1D\u8000\uA9B7\u687A\u3FC3\uB220\uA50D\uCEC9\u3D49\u8E0E\u684F\u4A70\u3A23\u0000\uFABA\u2E42\u3FC6\uEB00\u7A3A\u6904\uBD3D\u44E2\uF791\uE061\uBA04\u8000\u56D2\uF40B\u3FC8\u2E20\u55FD\uE7D7\u3D5D\u1489\uCF00\uDC7E\u3A1B\u0000\uB61F\uB9D3\u3FCB\u1200\u445B\u14F1\u3D1C\u5B58\uCBDC\u1D78\u3A2A\u8000\u11F0\u7F9C\u3FCE\uAE70\u000D\uE3E0\uBD46\uDE98\u9FAD\uA455\u3A16\u4000\u42EC\uA2B2\u3FD0\u5FE8\u852A\uB7CF\u3D5B\u43BD\u11EE\u6AEF\u3A2A\u4000\u6C76\u0596\u3FD2\u2940\uF214\uD3A5\u3D2A\u0652\u4FA1\uCC34\u3A25\uC000\u98AA\u687A\u3FD3\u2F00\u7184\u6236\u3D21\u9E43\uFE1F\uB428\uBA10\u4000\uC93F\uCB5E\u3FD4\u5130\u80EA\uD509\u3D53\uB1C4\uA083\u7F0E\u3A26\u4000\uFEFA\u2E42\u3FD6\u2640\u1B0E\u432A\uBD38\u40F3\uF6AF\u03F2\u3A28\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2B40\u2E46\u3F56\u7318\u03B9\u61D0\u3D50\u2E1E\uE66A\u7FAE\u3A2D\u0000\uC920\u2E44\u3F66\u2390\uFF5E\u5A7B\u3D59\u1350\u8A87\u7E78\uBA0F\u0000\uE330\uA2B1\u3F70\uA3A0\uA65A\uA3A1\u3D42\u5442\uC960\u4599\uBA25\u0000\u67C0\u2E43\u3F76\uDDC0\uB6D9\uA995\uBD24\u4F33\u9B25\u6BB7\uB9B5\u0000\u49A0\uB9D4\u3F7B\u9BC0\uC42E\uA119\u3D58\u61F1\uD8D6\uECF7\uBA28\u0000\uF190\uA2B1\u3F80\u10A8\u71BD\u8637\u3D58\u0155\uDE7F\u9731\u3A1E\u0000\uD110\u687A\u3F83\uA1C8\u347C\u026A\u3D5E\u444D\u2522\uADC6\u39EF\u0000\u6F28\u2E43\u3F86\u70B8\uF71B\u5B84\u3D52\u2D27\u9861\uCB3F\uB9FF\u0000\u7B38\uF40B\u3F88\u7580\u4FD4\u2A0A\uBD46\uF6A1\u35D9\uCB3C\u3A23\u0000\uABB0\uB9D3\u3F8B\u7860\uF94D\uEC48\uBD50\u4CC7\u410E\uB47D\uBA26\u0000\uB230\u7F9B\u3F8E\u7A00\uCBC9\u4415\u3D4E\u7231\uDB67\u729F\uBA23\u0000\u2478\uA2B2\u3F90\uB030\u4505\uB73F\uBD5C\u370A\uA3BC\uB3B3\uBA21\u0000\u91E8\u0596\u3F92\u2640\u412F\uBCC3\uBD4A\u8673\u98E4\uE6E9\uBA0F\u0000\u7680\u687A\u3F93\u7A90\uE5C9\u3901\uBD54\u5D88\uD52A\u54CD\u39FB\u0000\uB5D8\uCB5E\u3F94\u13B8\uF00F\uF106\uBD58\uE148\uF5FC\uF793\uBA28\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2E7B\u3F16\uA680\u5640\u6862\uBD38\u0F65\uDB91\u4BF0\uBA23\u0000\uF600\u2E35\u3F26\u96A0\u96B6\uEE3D\uBD42\u8655\uCD55\u2948\u3A1A\u0000\uB200\uA2B4\u3F30\u6500\uCF11\u3EDB\u3D05\uD0E4\uCCF6\uFC26\uB9EC\u0000\uE100\u2E4B\u3F36\u4000\u3461\u83E3\u3CB7\uE63A\uDA30\u4B96\uBA20\u0000\u8500\uB9E0\u3F3B\uCB20\uF20A\u0785\uBD46\uDFF1\u9BF7\u3336\uB9FF\u0000\u4D00\uA2B9\u3F40\u3530\uA273\uD4B3\u3D5F\uEFF1\u5575\u85A3\uB9F6\u0000\u0F80\u6881\u3F43\u1300\u6DC8\uDED2\u3D07\u79BF\uABCA\uC4D1\uB9F4\u0000\u8780\u2E47\u3F46\uF630\uE9A1\uD2BE\u3D57\uD130\u3B7A\u6023\u3A28\u0000\uB480\uF40C\u3F48\u71C0\uEAF4\uF034\uBD5A\u57B7\u822D\uE748\u3A1A\u0000\u9400\uB9D0\u3F4B\u20F0\u013A\uA223\uBD57\u75B6\u0870\uE499\uBA21\u0000\u2C80\u7FA3\u3F4E\u9BD0\uB1B5\u2E67\uBD4B\u0FA6\uEDA3\u4A41\uBA25\u0000\u3700\uA2B2\u3F50\uC7A0\uFF4A\uAD97\uBD37\u71DD\uA913\u932D\u3A2F\u0000\u3380\u059A\u3F52\uF400\uD90D\u6422\uBD39\u2ED3\uFBBF\u0800\uBA19\u0000\u8240\u6879\u3F53\u8120\u4001\uF905\u3D30\u8F9A\u01E4\u567E\u3A29\u0000\u2C00\uCB60\u3F54\u0B50\uA5EC\uD709\uBD40\u35D2\uD446\u53DF\u3A12\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uC000\u3007\u3ED6\uAAA0\u8E5A\uB0E3\uBD4D\u15B9\uB948\u59A7\u3A22\u0000\u6000\u300F\u3EE6\u4380\u5580\uB1C7\u3D32\uE3E4\uBA01\u8CAB\u3A27\u0000\u5000\uA211\u3EF0\u7590\u3730\uFF22\uBD55\uE49D\uEACF\u074F\u3A08\u0000\uC000\u2E1E\u3EF6\uCE40\u6487\u5D6F\uBD28\u9276\u074B\u5485\u3A20\u0000\u1000\uBA30\u3EFB\u9210\u8A7C\uF5D5\uBD4A\uFF5F\u0FD2\u0A8C\uBA23\u0000\u9800\uA322\u3F00\u3BD0\uA088\u90FA\u3D45\u9947\uDA99\u5E9B\u3A29\u0000\u1000\u682F\u3F03\uFAF8\u376E\u0224\u3D5F\u0D10\u0DB5\u843C\uBA25\u0000\u8000\u2E3D\u3F06\uD4A0\u3DAE\u42C1\uBD41\uCE87\u1183\u68A6\u3A2C\u0000\uD800\uF44D\u3F08\u9310\uF399\uA489\uBD4A\u54EA\u3768\u1C5C\u3A11\u0000\u1000\uB960\u3F0B\u3638\u8B6A\u904D\u3D59\u3C8F\u5449\uC895\u3A28\u0000\u4000\u7F74\u3F0E\uCBA8\uDBE7\u785D\u3D55\uD70C\uCDE7\u7FF3\u3A1E\u0000\u3000\uA2C5\u3F10\u0D50\u780D\uD9E8\uBD46\u6693\u7810\uD9C1\u3A1A\u0000\u3400\u05D1\u3F12\uFCC0\uE893\u14A2\uBD42\u9822\u500C\u48A9\u3A25\u0000\u2800\u685E\u3F13\u1030\u8646\u2358\u3D4E\u2D88\u26DA\uA97B\u3A12\u0000\u1800\uCB6C\u3F14\uE0D8\uCEA9\uB7CF\u3D52\uB824\u48A6\u0950\uBA25\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"), 17, 3); /* double LL[4][17][3]: 204 values */
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FE0\u6E3B\uEE51\u4B67\u3902\u0000\u0000\u0000\uBFD0\u9A8D\u4319\u32CE\uB919\u5555\u5555\u5555\u3FC5\uF91F\uC15C\u5540\u3C65"), 2); /* double ch[][2]: 6 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\uBFC0\u754F\u99A0\u9999\u3FB9\u3157\u555C\u5555\uBFB5")); /* double cl[3]: 3 values */
          b64u64_u ix = new() { f = x};
          double zh,zl;
          int huge = 0; // exponent adjustment
          if(ix.u<0x4190000000000000UL){ // x < 2^26
            double x2h = x*x, x2l = __builtin_fma(x,x,-x2h);
            double wl, wh = x2h - 1;
            wh = fasttwosum(wh,x2l,out wl);
            double sh1 = __builtin_sqrt(wh), // the C's names: C# forbids the names of the enclosing block's later locals
              sl1 = (wl - __builtin_fma(sh1,sh1,-wh)) / (2.0 * sh1);
            zh = fasttwosum(x, sh1, out zl); zl += sl1;
            zh = fasttwosum(zh, zl, out zl);
          } else if(ix.u<0x4330000000000000UL){ // x < 2^52
            zh = 2*x;
            zl = -0.5/x;
          } else { // x >= 2^52
            /* we don't set zh = 2*x since this will overflow for x > 2^1023,
               instead we add 1 to e below with zl == 0 */
            zh = x;
            zl = 0;
            huge = 1; // to avoid overflow in zh=2*x
          }
          /* zh+zl is a double-double approximation of x+sqrt(x^2-1),
             or of (x+sqrt(x^2-1))/2 for x >= 2^52 */
          b64u64_u t = new() { f = zh};
          int ex = (int)(t.u>>52), e = ex - 0x3ff + huge; // 0 <= e <= 1024
          t.u &= ~(ulong)0>>12;
          t.u |= (ulong)0x3ff<<52;
          // now 1 <= t < 2 and x=sqrt(x^2-1) ~ t*2^e
          double ed = e;
          b64u64_u v = new() { f = a - ed + 1.0000076293945312};
          // since a ~ log2(x+sqrt(x^2-1)) and x+sqrt(x^2-1) ~ 2^e*t
          // we have a ~ e+log2(t) thus a-e ~ log2(t)
          ulong i = (v.u - ((ulong)0x3ff<<52))>>(52-16); // i = floor(2^16*(v-1))
          int i1 = (int)((i>>12)&0x1f), i2 = (int)((i>>8)&0xf), i3 = (int)((i>>4)&0xf), i4 = (int)(i&0xf);
          const double l20 = 0.34657359027994517, l21 = 2.7489615093542512e-14, l22 = -6.562349208892628e-28;
          double el2 = l22*ed, el1 = l21*ed, el0 = l20*ed;
          double* L = stackalloc double[3]; // the C's double L[3]
          /* since all LL[.][.][0] are multiples of 2^-40, |LL[0][i1][0]| < 0.347,
             |LL[1][i2][0]| < 0.021, |LL[2][i3][0]| < 0.002, |LL[3][i4][0]| < 0.001,
             the sum L[0] is exact and less than 0.371 */
          L[0] = LL[0][i1][0] + LL[1][i2][0] + (LL[2][i3][0] + LL[3][i4][0]);
          /* since all LL[.][.][1] are multiples of 2^-91 and less than 2^-41 in
             absolute value, the sum L[1] is exact and less than 2^-39 */
          L[1] = LL[0][i1][1] + LL[1][i2][1] + (LL[2][i3][1] + LL[3][i4][1]);
          /* since all  LL[.][.][2] are less than 2^-92, the sum L[2] is less
             than 2^-90 */
          L[2] = LL[0][i1][2] + LL[1][i2][2] + (LL[2][i3][2] + LL[3][i4][2]);
          L[0] += el0;
          double t12 = t1[i1]*t2[i2], t34 = t3[i3]*t4[i4];
          double th = t12*t34, tl = __builtin_fma(t12,t34,-th);
          double dh = th*t.f, dl = __builtin_fma(th,t.f,-dh);
          double sh = tl*t.f, sl = __builtin_fma(tl,t.f,-sh);
          double xl, xh = fasttwosum(dh-1, dl, out xl);
          if(zl != 0.0){
            t.f = zl;
            t.u -= (ulong)((long)e<<52); // divide by 2^e like t was zh/2^e
            xl += th*t.f;
          }
          xh = adddd(xh, xl, sh, sl, out xl);
          sl = xh*(cl[0] + xh*(cl[1] + xh*cl[2]));
          sh = polydd(xh, xl, 3, ch, ref sl);
          sh = muldd_acc(xh, xl, sh, sl, out sl);
          sh = adddd(sh, sl, el1, el2, out sl);
          sh = adddd(sh, sl, L[1], L[2], out sl);
          double v2, v0 = fasttwosum(L[0], sh, out v2), v1 = fasttwosum(v2, sl, out v2);
          v0 *= 2;
          v1 *= 2;
          v2 *= 2;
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
          ulong er = ((t.u + 7) & (~(ulong)0>>12)), de = ((t0.u>>52)&0x7ff) - ((t.u>>52)&0x7ff);
          double res = v0 + v1;
          if((de>102 || er<15)) return as_acosh_database(x,res);
          return res;
        }
    }
}
