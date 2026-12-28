// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/acos/acos.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arc cosine of binary64 value.
//
// Copyright (c) 2024-2025 Alexei Sibidanov.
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

    public static unsafe class CoreMathAcos
    {
        /* References:
           [1] Handbook of Mathematical Functions, Milton Abramowitz and Irene A.
           Stegun, https://personal.math.ubc.ca/~cbm/aands/abramowitz_and_stegun.pdf
           [2] IA-64 and Elementary Functions, Peter Markstein, Hewlett-Packard
           Professional Books, 2000.0
        */

        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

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

        static double fastsum(double xh, double xl, double yh, double yl, out double e){
          double sl, sh = fasttwosum(xh, yh, out sl);
          e = (xl + yl) + sl;
          return sh;
        }

        static double sum(double xh, double xl, double ch, double cl, out double l){
          double sl, sh = twosum(xh,ch, out sl);
          l = (xl + cl) + sl;
          return sh;
        }

        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double ahhh = xh*ch;
          l = (xh*cl + xl*ch) + __builtin_fma(xh, ch, -ahhh);
          return ahhh;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, ref double l){
          int i = n-1;
          double ch = fasttwosum(c[i][0], l, out l), cl = c[i][1] + l;
          while(--i>=0){
            ch = muldd(xh,xl, ch,cl, out cl);
            ch = fastsum(c[i][0],c[i][1], ch,cl, out cl);
          }
          l = cl;
          return ch;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_acos(double x){
          // coefficients of a polynomial approximation of asin(x):
          // asin(x) = x*(cc[j][0] + cc[j][1] + t*P(t, cc[j] + 2))
          // where t = x^2 - j/128
          DoubleRows cc = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u5555\u5555\u5555\u3FC5\u33E4\u3333\u3333\u3FB3\u1F82\uB6D3\uDB6D\u3FA6\u9397\uF688\u1C71\u3F9F\u5B46\uB704\uE874\u3F96\u71E2\u1322\uF753\u3F91\uD033\u27E0\u055A\u3FF0\uC062\u0494\u9BA1\uBC9D\u6C4D\uCB5D\u7C00\u3FC5\u9A75\uF564\u7881\u3FB3\u94DD\u49D4\u59AF\u3FA7\uDA2E\u864D\u02E1\u3FA0\uCDD9\uD468\uC2D5\u3F97\u5357\u4C02\u9283\u3F92\u9E1E\u0C12\u0ABE\u3FF0\uD42A\uEE49\uCEB0\u3C67\u7BA5\u5D5C\uA338\u3FC5\u6637\u056F\uBF51\u3FB3\u4B37\u6B12\uDBA7\u3FA7\u94C4\uB02E\u7BE4\u3FA0\u3F01\u9251\uA6BB\u3F98\u5AEC\u4C61\u6AFD\u3F93\u6ACD\uCFFD\u102B\u3FF0\u2E86\uC65D\u2294\uBC8C\u1901\u1735\uCAFF\u3FC5\uFEB3\uBC04\u07AB\u3FB4\u5949\uB800\u6179\u3FA8\u4E72\u20BD\uF975\u3FA0\uF3DF\u5C89\u950C\u3F99\uB664\u44E7\u4F23\u3F94\u0F1C\u97CF\u15A3\u3FF0\u3EE3\uCCFE\uEBD6\uBC8E\uB08B\u1BE7\uF358\u3FC5\uE531\uDF1A\u519D\u3FB4\u5E92\u6EE3\uEB4B\u3FA8\uCD46\u5414\u7BC8\u3FA1\uFCF9\u95E3\u8E58\u3F9A\u9400\uDC62\u3FAF\u3F95\u1EEB\u8881\u1B25\u3FF0\u915F\u5D0A\u193E\u3C47\u05D2\uA672\u1C46\u3FC6\uAE0B\uA6EE\u9D33\u3FB4\uC014\u8563\u7943\u3FA9\u7F05\uAE97\u0316\u3FA2\u3AA4\uAFB5\u9339\u3F9B\u2D0A\u02C4\u3D6B\u3F96\u0575\uC7DF\u20B1\u3FF0\uC1E5\uE329\uD547\uBC8D\u01BB\u0AB9\u45CE\u3FC6\uC7A6\uC34F\uEA79\u3FB4\u40EC\uC089\u0B8A\u3FAA\u629B\uABD0\u8F9B\u3FA2\uA55E\uCF90\uA452\u3F9C\u30EF\u0167\u492B\u3F97\u5D71\u7C8C\u2648\u3FF0\u3B6E\u68DC\uFD9B\uBC95\u5D70\uB67D\u6FF1\u3FC6\u73EB\u6133\u397D\u3FB5\uEB4A\uCE3A\uA24B\u3FAA\u50AC\u10B1\u2196\u3FA3\u03F1\u8251\uC251\u3F9D\u2532\uA393\u63D5\u3F98\u87CD\uCE0B\u2BE9\u3FF0\u0F04\uDA2E\u5D09\u3C7E\uC359\u325B\u9AB5\u3FC6\uAAB3\u3097\u8A4C\u3FB5\u46F2\u605F\u3DB3\u3FAB\u2CAB\u2174\uB948\u3FA3\u2A15\u7DA7\uEDEE\u3F9E\uE9A0\u79A3\u8E61\u3F99\u83F1\uE4C4\u3195\u3FF0\uEACB\uAD66\uDB10\uBC95\u08F0\u22D9\uC61C\u3FC6\uF2CB\u6AB9\uDCF4\u3FB5\u1F4D\u49BB\uDDF0\u3FAB\uC768\uDB6A\u56F7\u3FA4\u7BB3\u38BD\u13F7\u3FA0\u3D21\u3978\uC9D7\u3F9A\u0C9F\uEA0C\u374C\u3FF0\u1C76\uF524\u17BF\uBC99\u2EC0\u497B\uF22A\u3FC6\u9DB5\uD8A7\u3184\u3FB6\u946E\u9CAF\u8333\u3FAC\u19D4\u3310\uFAEF\u3FA4\uD678\u7547\uB891\u3FA0\u7E1C\u3F14\u1753\u3F9C\uFCC8\u082A\u3D0F\u3FF0\u49EB\uCDDB\u18BB\uBC90\uDF06\u85EF\u1EE3\u3FC7\u3885\uDA2D\u880C\u3FB6\uE54D\uCBFA\u2DB0\u3FAD\u0C5E\u56B5\uA57C\u3FA5\u98B2\uA400\u6535\u3FA1\uEBB8\u30B8\u7807\u3F9D\uFFBF\u6A65\u42DC\u3FF0\u95D1\u8DCE\u7EA2\uBC8C\u2F9E\uD741\u4C4B\u3FC7\u72BC\u6D2B\uE09C\u3FB6\u53DE\uCDA2\uDD9D\u3FAD\u5001\uF62B\u56F1\u3FA6\u77EE\uE2AC\u1A5A\u3FA2\u7F0E\uCA06\uED3B\u3F9E\u907B\u3D05\u48B5\u3FF0\uE2A6\uFED6\u34FF\u3C96\u78BE\u5D19\u7A67\u3FC7\u3415\u3558\u3B44\u3FB7\uBBF3\u402E\u9333\u3FAE\uF73F\u8FD9\u0FA7\u3FA7\u4FE1\u4D93\uD880\u3FA2\u281C\u691A\u3C29\u3FA0\u4BCD\uAD5E\u4E99\u3FF0\u27E0\u2FE8\u97A7\uBC9E\u200C\u5917\uA93A\u3FC7\u1C05\u8473\u9815\u3FB7\uFAE2\u9268\u4EAC\u3FAF\u9721\uC3B1\uCFF9\u3FA7\u0145\u9C1E\uA02D\u3FA3\u6953\uA0E5\u0D64\u3FA1\u9995\uE9D9\u5489\u3FF0\u6A2B\u37EC\u1776\u3C8D\u4681\u3031\uD8C9\u3FC7\u32E4\u62F5\uF722\u3FB7\u9013\u16E3\u0824\u3FB0\uDDF4\uAC80\u984A\u3FA8\u8EB8\uCAF1\u71F3\u3FA4\uD570\uCE6D\uEB1C\u3FA1\uB16B\u21FE\u5A86\u3FF0\u7C5F\uB140\u5B33\uBC7E\u57DD\u6C2E\u0918\u3FC8\u2DC8\u9944\u587D\u3FB8\uCB7F\uD1DF\u6C23\u3FB0\uDD22\u4036\u6902\u3FA9\uAF33\uD4D2\u4E6D\u3FA5\u2A31\u439F\uD62F\u3FA2\uFF30\u867B\u608E\u3FF0\u0027\uD858\uBEF5\u3C8C\u8BA2\uBD2D\u3A2C\u3FC8\u4C6E\uB972\uBC3A\u3FB8\u0C39\uEF1E\uD377\u3FB0\uDF84\uB7AD\u428E\u3FAA\u1FF2\u7BC0\u3641\u3FA6\uB2A0\uCC7E\uCF8A\u3FA3\uEC8D\u4930\u66A3\u3FF0\uDAD1\u45FE\u80F4\uBC94\u7A74\uFB44\u6C0A\u3FC8\u8D9C\u2994\u226E\u3FB9\uA3A6\uA9B5\u3E44\u3FB1\uB3FE\uFEA8\u2564\u3FAB\u2458\u23D9\u2A20\u3FA7\u3485\u3CEC\uD831\u3FA4\u146C\u9D38\u6CC4\u3FF0\uC07B\u4F4F\u5539\uBC8B\uFEED\u2831\u9EB8\u3FC8\uBB23\u2EB9\u8B2D\u3FB9\uB414\u1E9A\uACB0\u3FB1\u00C6\u2CBD\u1201\u3FAC\u5C38\uC1D1\u2AC7\u3FA8\uEDCA\u25C6\uF139\u3FA5\uE601\uB6F1\u72F2\u3FF0\u9970\u0541\uDCBB\uBC92\uAEBB\u7127\uD239\u3FC8\uA51D\uF88D\uF68D\u3FB9\u62A1\u6A4F\u1EE2\u3FB2\uAE6F\u07F7\u08E7\u3FAD\uFEB0\uDEE3\u3903\u3FA9\u7B59\uB5C5\u1BCF\u3FA7\uBD20\uCC0F\u792D\u3FF0\u9D54\uEE4F\uBF23\uBC75\u508A\u30AB\u0694\u3FC9\uCD85\uADB4\u64A7\u3FBA\u8349\uC8B4\u9505\u3FB2\uFA60\u921C\u0AA2\u3FAE\u4322\uB46F\u55AE\u3FAA\uBECE\uCAD3\u593A\u3FA8\u761D\u139F\u7F76\u3FF0\uBB82\u6481\uA104\u3C9F\uCCA6\uF091\u3BCD\u3FC9\uC42F\u78ED\uD592\u3FBA\u1652\uB726\u0F46\u3FB3\u843E\uA17C\u17C8\u3FAF\u15B5\u619E\u81B2\u3FAB\u5AE4\u395F\uAADB\u3FA9\u83C1\uC617\u85CB\u3FF0\u0176\uEFA2\uA6E9\u3C90\u31E4\u6C15\u71EC\u3FC9\u8912\u9706\u4967\u3FBB\u0184\u1914\u8DD4\u3FB3\u7BBB\uC335\u187B\u3FB0\uFE26\u3DCA\uBE0A\u3FAC\u99D0\u4FA4\u122F\u3FAB\u8E4C\u1D63\u8C2F\u3FF0\u4A3D\u5953\u47C1\u3C7B\u8624\u9207\uA8F5\u3FC9\u7AB2\u65B5\uC041\u3FBB\uED1D\u5F4B\u10DF\u3FB4\u8C71\uDF47\uAB6B\u3FB0\u5C64\u4A94\u0BC4\u3FAE\u5701\u9BCD\u90D5\u3FAC\uA2FC\u54F1\u92A0\u3FF0\u9830\u224E\uF657\uBC92\u3A2C\u8724\uE0EF\u3FC9\uA278\u7366\u3A3B\u3FBC\u2175\uB22E\u989C\u3FB4\uAD39\u5BA7\u450E\u3FB1\uEF93\uC8F0\u6C02\u3FAF\u182C\uFC8D\u288F\u3FAE\uFBF4\uA9BF\u991F\u3FF0\uBBF4\u0A1A\uA114\uBC5C\u3B80\uA882\u19E0\u3FCA\u9C24\u900F\uB772\u3FBC\uBB2E\u1F0C\u2543\u3FB5\u04E1\uD068\uE5C2\u3FB1\uA6B8\uFA7A\u6FFE\u3FB0\uA347\u04DC\uDB47\u3FAF\u68F9\u5A6B\u9FAD\u3FF0\u964E\u6E92\uA1F0\u3C7A\uC50E\u8E28\u53CF\u3FCA\uE350\uDF1D\u3804\u3FBD\u98DC\uC8FA\uB70C\u3FB5\u979B\u298C\u8DEF\u3FB2\u7EEB\uF634\u3482\u3FB1\u358C\uDE48\uD586\u3FB0\u61F2\uA73E\uA649\u3FF0\uE9C7\uD817\u4AC0\u3C87\u3891\u0DC9\u8EC3\u3FCA\u0625\uEA95\uBC11\u3FBD\u16D3\u1D56\u4E37\u3FB6\u6249\u2393\u3E00\u3FB3\u066A\u6263\u0442\u3FB2\u9723\uE462\uCD12\u3FB1\uCCC4\uD240\uACF4\u3FF0\u0BD3\uF3B4\uA890\u3C9D\u7797\u3DA0\uCAC2\u3FCA\u1A98\uB774\u43BA\u3FBE\u1819\u0C63\uEB03\u3FB6\u516E\uD2EB\uF669\u3FB3\u05AE\u6AE5\uE000\u3FB2\u7C82\u0445\uD582\u3FB2\u80BB\u1F48\uB3AF\u3FF0\u32BA\uB78D\u450F\u3C7F\u63AF\u7782\u07D4\u3FCB\uE0EF\uDB7B\uCF21\u3FBE\u13E4\u4650\u8DB5\u3FB7\u0996\u376F\uB7A8\u3FB4\uF221\u9F2E\uC88F\u3FB3\u9753\uD9EB\uF02A\u3FB3\u9260\uD40A\uBA78\u3FF0\uE242\uA441\u7B07\uBC95\u6262\u5C12\u4601\u3FCB\u3F3D\u9471\u5E6B\u3FBF\uFECF\u7D0A\u3696\u3FB8\u07B9\uDD17\u823F\u3FB5\u9DC2\u5526\uBED3\u3FB4\u21CF\u0651\u1E83\u3FB5\u7366\u382D\uC152\u3FF0\uC2A6\u3347\uE691\uBC9E\uFB6E\uD62B\u8550\u3FCB\u3CAD\uE0FA\uF1BD\u3FBF\u0989\uAB55\uE5F3\u3FB8\uEBAF\u8B38\u56BE\u3FB6\uA099\u3008\uC3C1\u3FB5\u4F77\u5A1B\u6222\u3FB6"), 8); /* double cc[33][8]: 264 values */

          b64u64_u ix = new() { f = x};
          ulong ax = ix.u<<1;
          double t,z,zl,jd,f0h,f0l,eps;
          if(ax>0x7fc0000000000000UL){ // |x|>0.5
            DoubleRows off = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u2D18\u5444\u21FB\u4009\u5C07\u3314\uA626\u3CA1"), 2); /* double off[][2]: 4 values */
            long k = (long)(ix.u>>63);
            f0h = off[k][0];
            f0l = off[k][1];
            if((ax>=0x7fe0000000000000UL)){ // |x| >= 1
              if(ax==0x7fe0000000000000UL) return f0h + f0l; // |x| = 1
              if(ax>0xffe0000000000000UL) return x + x; // nan
              return 0.0/0.0; // |x|>1
            }
            /* For x>0.5 we use range reduction for double angle formula
               acos(x) = 2*asin(sqrt((1-x)/2)) and for x<-0.5, acos(x) = pi -
               2*asin(sqrt((1+x)/2)). These formulas are obtained using
               acos(x) = pi/2 - asin(x) (formula 4.4.2 from [1]),
               asin(x) = pi/2 - 2*asin(sqrt((1-x)/2)) (formula (14.2.1) from [2]),
               and asin(-x) = -asin(x). */
            t = 2 - 2*__builtin_fabs(x);
            jd = roundeven_finite(t*32.0);
            z = __builtin_copysign(__builtin_sqrt(t), x);
            zl = __builtin_fma(z,z,-t)*((-0.5/t)*z);
            t = 0.25*t - jd*0.0078125;
            // fails with 3.426078865054194e-16 for x=-0.6220892123923624 (no FMA)
            eps = __builtin_fabs(z*t)*3.434752482434078e-16 + 2.465190328815662e-32;
          } else { // |x|<=0.5
            f0h = 1.5707963267948966;
            f0l = 6.123233995736766e-17;

            if ((ax <= 0x7e00000000000000UL)) { // |x| < 2^-15
              const double c1 = -0.16666666666666666; // the C's c, lb and ub: C# forbids the names of the enclosing block's later locals
              /* Avoid a spurious underflow for |x| <= x0 := 4.978996051474466e-17;
                 moreover for |x| <= x0 we always have lb1=ub1, thus the accurate
                 path is never called. */
              double v = (ax <= 0x791967670d2e8fe8UL) ? 0 : (x * x) * (c1 * x);
              double h, w;
              h = fasttwosum (f0h, -x, out w);
              double l = v + (w + f0l);
              const double eps1 = 1.990403348955723e-24;
              double lb1 = h + (l - eps1), ub1 = h + (l + eps1);
              if((lb1!=ub1)) return as_acos_refine(x, lb1);
              return lb1;
            }

            // for 2^-15 <= |x| <= 0.5 we use acos(x) = pi/2 - asin(x) so the argument
            // range for asin is the same for both branches to reuse the lookup
            // tables.
            t = x*x;
            jd = roundeven_finite(t*128.0);
            t = __builtin_fma(x,x,-0.0078125*jd);
            z = -x;
            zl = 0;
            // eps < 0 for x > 0, but the rounding test is still correct
            /* for |x| < 2^-4 (case j=0), fails with 2.0252896582029223e-16 and
               x=0.0003630714960052847;
               for 2^-4 <= |x| < 0.5, fails with 3.3306690738754696e-16 and x=-0.49770735038850233
               (no FMA, rndz) */
            eps = (z*t)*3.3393426912553537e-16;
          }
          /* an exhaustive search was performed in [-1,-2^-4] and [2^-4,1]
             with and without FMA contraction */

          // asin(xh+xl) = (xh + xl)*(cc[j][0] + (cc[j][1] + t*Poly(t, cc[j]+2)))
          // where t = xh^2 - j/128 and j = round(128*xh^2)
          long j = (long)jd;
          DoubleTable c = cc[j]; // the C's const double *c, a row of cc
          double t2 = t*t, d = t*((c[2] + t*c[3]) + t2*((c[4] + t*c[5]) + t2*(c[6] + t*c[7])));
          double fh = c[0], fl = c[1] + d;
          fh = muldd(z,zl, fh,fl, out fl);
          fh = fastsum(f0h,f0l, fh,fl, out fl);
          double lb = fh + (fl - eps), ub = fh + (fl + eps);
          if((lb!=ub)) return as_acos_refine(x, lb);
          return lb;
        }

        // phi is the fast path approximation of acos(x)

        static double as_acos_refine(double x, double phi){
          // Consider x as cos(phi) then sin(phi) is ch + cl = sqrt(1-x^2)
          // Using angle rotation formula bring the argument close to zero
          // where the asin Taylor expansion works well:
          // acos(x) = asin(sqrt(1-x^2)) for x > 0
          // acos(x) = pi+asin(-sqrt(1-x^2)) for x < 0
          double s2 = x*x, dx2 = __builtin_fma(x,x,-s2);
          // s2+dx2 = x^2
          double c2l, c2h = fasttwosum(1.0,-s2,out c2l);
          c2l -= dx2;
          c2h = fasttwosum(c2h,c2l,out c2l);
          // c2h+c2l approximates 1-x^2

          double ch = __builtin_sqrt(c2h);
          /* let eps = ch^2-c2h, then c2h + c2l = ch^2 + c2l - eps,
             thus sqrt(c2h + c2l) = sqrt(ch^2*(1+(c2l-eps)/ch^2))
             ~ ch*(1 + (c2l-eps)/ch^2/2) = ch + (c2l-eps)/ch/2 */
          double cl = (c2l - __builtin_fma(ch,ch,-c2h))*(0.5/ch);
          // now ch+cl approximates sqrt(1-x^2)

          int jf = (int)roundeven_finite(__builtin_fabs(phi - 1.5707963267948966) * 20.371832715762604);
          // jf = round(|phi-pi/2|*64/pi)
          // sin(pi/64*j) in the double-double format (smallest term first)
          DoubleRows s = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9A90\u0D56\u12BD\uBC29\uD814\uF10D\u1F65\u3FA9\uD688\uD26E\u2718\uBC3E\uB42C\uBC29\u17A6\u3FB9\u11E0\uA89A\u3000\u3C51\u613A\u6E8E\uC810\u3FC2\u8D82\uB9FF\u6D19\uBC62\uA60B\u3C69\uF8B8\u3FC8\uA2C4\uF11D\u2DEE\uBC64\u5F1B\u7B21\u19F9\u3FCF\u612D\uA2C4\uD28D\uBC75\u9F06\u2ED5\u9406\u3FD2\uF620\uD58C\uFDC0\uBC1E\u1FDD\u75AB\u8F9A\u3FD5\uA610\uD3D5\u2CED\uBC67\uA963\uA6AE\u7DE2\u3FD8\u4183\uCB97\uB362\u3C65\u5CC0\u09E1\u5D10\u3FDB\u6841\u1D3C\u0D89\u3C5E\uF63B\u3806\u2B5D\u3FDE\u406C\u4347\u5A01\uBC8A\uFFEE\u9922\u7387\u3FE0\u6600\u267F\u25DD\u3C8B\u68C8\u39AE\uC73B\u3FE1\u4A6F\u26F7\uFCC6\uBC6E\u7035\uFCE1\u0FF7\u3FE3\uC6B3\u2CFD\u076A\u3C68\u1DD6\u2509\u4CF3\u3FE4\uFBB2\u992B\u5720\uBC87\uECA0\u348C\u7D69\u3FE5\u6456\u13B2\uDD34\uBC8B\u3BCD\u667F\uA09E\u3FE6\u0AD7\uACDF\uF537\uBC70\uAFAF\u226A\uB5DF\u3FE7\u336D\u2ED1\uC5E1\uBC82\u1741\u6B15\uBC80\u3FE8\u2474\u8671\u0EE2\uBC83\u8741\u47F3\uB3E0\u3FE9\uDAC8\uE8B6\uF630\u3C39\uA1A3\u290E\u9B66\u3FEA\u6D61\u324E\uC69F\uBC8B\u6E3E\u4519\u7283\u3FEB\u8D07\u757C\uE0B1\uBC76\uBDB1\uF180\u38B2\u3FEC\u58AE\uB5AB\u7B6B\uBC5E\uC773\uF43C\uED7A\u3FEC\u1AC2\u1023\u57E6\u3C74\u8D46\uCF32\u906B\u3FED\u6527\u6C12\u14C7\uBC80\u86E5\u04F6\u2121\u3FEE\uF81E\uE2E3\u60B1\u3C87\u2DDA\u56C6\u9F41\u3FEE\u4989\uDC6B\u2C7A\u3C75\u30D7\uFB92\u0A7E\u3FEF\u1FD3\u2A36\u6217\u3C75\u5CB0\uCFF7\u6297\u3FEF\u571F\uCA13\uA0A8\uBC87\uA517\u7F08\uA755\u3FEF\u11C7\u3788\u7DF6\uBC88\u2526\uA3D1\uD88D\u3FEF\uAA15\u2E24\u57BC\uBC6C\u6D7E\uE379\uF621\u3FEF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0"), 2); /* double s[33][2]: 66 values */    

          /* let y = acos(x) and assume y = pi/2 -/+ jf*pi/64 - delta,
             with |delta| < pi/128,
             where -/+ means - for x > 0, and + for x < 0:
             delta = pi/2 -/+ jf*pi/64 - y thus
             sin(delta) = sin(pi/2 -/+ jf*pi/64 - y)
                        = cos(-/+jf*pi/64 - y)
                        = cos(-/+jf*pi/64)*cos(y) + sin(-/+jf*pi/64)*sin(y)
                        = cos(jf*pi/64)*x -/+ sin(jf*pi/64)*sqrt(1-x^2)
          */

          // 0 <= jf <= 32
          double Ch = s[32-jf][1], Cl = s[32-jf][0], Sh = s[jf][1], Sl = s[jf][0];
          /* Ch+Cl approximates cos(jf*pi/64), Sh+Sl approximates sin(jf*pi/64)
             thus sin(delta) = (Ch+Cl)*x -/+ (Sh+Sl)*sqrt(1-x^2)
                             ~ sgn(x) * [ (Ch+Cl)*|x| - (Sh+Sl)*(ch+cl)] */

          double ax = __builtin_fabs(x);
          double dsh = ax - Sh, dsl = -Sl;
          double dch = ch - Ch, dcl = cl - Cl;
          /* now |x| = Sh+Sl + dsh+dsl, ch+cl = Ch+Cl + dch+dcl
             thus sin(delta) ~ sgn(x) *
             [ (Ch+Cl)*(Sh+Sl + dsh+dsl) - (Sh+Sl)*(Ch+Cl + dch+dcl)]
             ~ sgn(x) * [(Ch+Cl)*(dsh+dsl) - (Sh+Sl)*(dch+dcl)].
             Since |delta| < pi/128 and y = pi/2 -/+ jf*pi/64 - delta,
             |dsh|, |dch| < pi/128 < 0.0246 */

          /* Remark: we could reduce magic to 0.046875, then Cs - Sc below would
             still be exact, but this would add one exceptional case
             (x=-0.3309951327626493) and save one, thus there is no benefit. */
          double Sc = __builtin_fma(Sh, dch, 0.09375) - 0.09375;
          double dSc = __builtin_fma(Sh, dch, -Sc);
          // Sc + dSc approximates Sh*dch, with Sc multiple of 2^-56 and |Sc| < 2^-5

          double Cs = __builtin_fma(Ch, dsh, 0.09375) - 0.09375;
          double dCs = __builtin_fma(Ch, dsh, -Cs);
          // Cs+dCs approximates Ch*dsh, with Cs multiple of 2^-56 and |Cs| < 2^-5

          double v = Cs - Sc; // exact since |Cs - Sc| multiple of 2^-56 and < 2^-4
          // v approximates Ch*dsh - Sh*dch
          double dv =  (Ch*dsl + Cl*dsh) - (Sh*dcl + Sl*dch) - (dSc - dCs);
          // v+dv approximates (Ch+Cl)*(dsh+dsl) - (Sh+Sl)*(dch+dcl)
          // thus approximates by sgn(x) * sin(delta)
          v = fasttwosum(v,dv,out dv);
          double sgn = __builtin_copysign(1.0, x), jt = 32 - jf*sgn;
          // pi/2 -/+ jf*pi/64 = jt*pi/64 thus y = jt*pi/64 - delta
          // with 0 <= jt <= 64
          DoubleRows c = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u515B\u6456\uC2C7\uB93F\u5555\u5555\u5555\u3FC5\u3513\u5562\u5555\u3C65\u3333\u3333\u3333\u3FB3\u441B\u3427\u997E\u3C49\u6DB7\uB6DB\uDB6D\u3FA6\u58E6\uF086\uB95F\uBC1C\u6D5B\uC71C\u1C71\u3F9F\uC89E\uCCDC\u125B\u3C3B"), 2); /* double c[][2]: 10 values */
          DoubleTable ct = new DoubleTable(Intrinsics.ConstantData("\uCB69\u2EC8\uE8BA\u3F96\uC997\u7A15\uC4EA\u3F91\uBB67\u5D39\uA835\u3F8C")); /* double ct[]: 3 values */
          /* c[0]*x+c[1]*x^3+...+c[4]*x^9+ct[0]*x^11+...+ct[2]*x^15 is a
             polynomial approximation of asin(x) at x=0 */
          double dv2, v2 = muldd(v,dv, v,dv, out dv2);
          v *= -sgn;
          dv *= -sgn;
          double fl = v2*(ct[0] + v2*(ct[1] + v2*ct[2])), fh = polydd(v2,dv2, 5,c, ref fl);
          fh = muldd(v,dv, fh,fl, out fl);
          // now fh+fl approximates -delta

          /* h+l+s with h=0.04908738521234035, l=1.684469643174416e-16,
             s=-3.917809439666406e-31 approximates pi/64 with error bounded
             by 2^-155, thus ph+pl+ps approximates jt*pi/64 with error bounded
             by 2^-149 */
          double ph = jt * 0.04908738521234035, pl = 1.684469643174416e-16*jt, ps = -3.917809439666406e-31*jt;
          // since 0 <= jt <= 64, ph and pl are exact
          pl = sum(fh,fl, pl,ps, out ps);
          ph = fasttwosum(ph,pl, out pl);
          pl = fasttwosum(pl,ps, out ps);
          ph = fasttwosum(ph,pl, out pl);
          pl = fasttwosum(pl,ps, out ps);
          b64u64_u t = new() { f = pl};
          long e = (long)((t.u>>52)&0x7ff) - 1023;
          e = 52-(107+e);
          e = e<0?0:e;
          e = e>52?52:e;
          ulong m = ((ulong)1<<52)-((ulong)1<<(int)e);
          e = (e == 0) ? 64 : e;
          if((((t.u+((ulong)1<<(int)(e-1)))&m) == 0)){
            if(x== 0.999999999999936 ) return 3.5762786865234566e-07 + 1.3234889800848443e-23;
            if(x== 0.08298723566019295 ) return 1.4877135408445967  + 5.551115123125783e-17;
            if(x== 0.0009717008771394217) return 1.5698246257648432  + 1.6653345369377348e-16;
            if(x== 0.999999999999984 ) return 1.788139343261721e-07 + 6.617444900424222e-24;
            if(x== 0.038214879531014476 ) return 1.5325721397906955  - 1.5407439555097887e-33;
            b64u64_u w = new() { f = ps};
            if(((w.u^t.u)>>63) != 0)
              t.u--;
            else
              t.u++;
            pl = t.f;
          }
          return ph + pl;
        }
    }
}
