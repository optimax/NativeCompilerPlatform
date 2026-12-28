// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/asin/asin.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded binary64 arcsine function.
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

    public static unsafe class CoreMathAsin
    {
        /* __builtin_roundeven was introduced in gcc 10:
           https://gcc.gnu.org/gcc-10/changes.html,
           and in clang 17 */

        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double fastsum(double xh, double xl, double yh, double yl, out double e){
          double sl, sh = fasttwosum(xh, yh, out sl);
          e = (xl + yl) + sl;
          return sh;
        }

        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double ahhh = ch*xh;
          l = (cl*xh + ch*xl) + __builtin_fma(ch, xh, -ahhh);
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
        public static double cr_asin(double x){
          // coefficients of a polynomial approximation of asin(x):
          // asin(x) = x*(cc[j][0] + cc[j][1] + t*P(t, cc[j] + 2))
          // where t = x^2 - j/128
          DoubleRows cc = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u5555\u5555\u5555\u3FC5\u33E4\u3333\u3333\u3FB3\u1F82\uB6D3\uDB6D\u3FA6\u9397\uF688\u1C71\u3F9F\u5B46\uB704\uE874\u3F96\u71E2\u1322\uF753\u3F91\uD033\u27E0\u055A\u3FF0\uC062\u0494\u9BA1\uBC9D\u6C4D\uCB5D\u7C00\u3FC5\u9A75\uF564\u7881\u3FB3\u94DD\u49D4\u59AF\u3FA7\uDA2E\u864D\u02E1\u3FA0\uCDD9\uD468\uC2D5\u3F97\u5357\u4C02\u9283\u3F92\u9E1E\u0C12\u0ABE\u3FF0\uD42A\uEE49\uCEB0\u3C67\u7BA5\u5D5C\uA338\u3FC5\u6637\u056F\uBF51\u3FB3\u4B37\u6B12\uDBA7\u3FA7\u94C4\uB02E\u7BE4\u3FA0\u3F01\u9251\uA6BB\u3F98\u5AEC\u4C61\u6AFD\u3F93\u6ACD\uCFFD\u102B\u3FF0\u2E86\uC65D\u2294\uBC8C\u1901\u1735\uCAFF\u3FC5\uFEB3\uBC04\u07AB\u3FB4\u5949\uB800\u6179\u3FA8\u4E72\u20BD\uF975\u3FA0\uF3DF\u5C89\u950C\u3F99\uB664\u44E7\u4F23\u3F94\u0F1C\u97CF\u15A3\u3FF0\u3EE3\uCCFE\uEBD6\uBC8E\uB08B\u1BE7\uF358\u3FC5\uE531\uDF1A\u519D\u3FB4\u5E92\u6EE3\uEB4B\u3FA8\uCD46\u5414\u7BC8\u3FA1\uFCF9\u95E3\u8E58\u3F9A\u9400\uDC62\u3FAF\u3F95\u1EEB\u8881\u1B25\u3FF0\u915F\u5D0A\u193E\u3C47\u05D2\uA672\u1C46\u3FC6\uAE0B\uA6EE\u9D33\u3FB4\uC014\u8563\u7943\u3FA9\u7F05\uAE97\u0316\u3FA2\u3AA4\uAFB5\u9339\u3F9B\u2D0A\u02C4\u3D6B\u3F96\u0575\uC7DF\u20B1\u3FF0\uC1E5\uE329\uD547\uBC8D\u01BB\u0AB9\u45CE\u3FC6\uC7A6\uC34F\uEA79\u3FB4\u40EC\uC089\u0B8A\u3FAA\u629B\uABD0\u8F9B\u3FA2\uA55E\uCF90\uA452\u3F9C\u30EF\u0167\u492B\u3F97\u5D71\u7C8C\u2648\u3FF0\u3B6E\u68DC\uFD9B\uBC95\u5D70\uB67D\u6FF1\u3FC6\u73EB\u6133\u397D\u3FB5\uEB4A\uCE3A\uA24B\u3FAA\u50AC\u10B1\u2196\u3FA3\u03F1\u8251\uC251\u3F9D\u2532\uA393\u63D5\u3F98\u87CD\uCE0B\u2BE9\u3FF0\u0F04\uDA2E\u5D09\u3C7E\uC359\u325B\u9AB5\u3FC6\uAAB3\u3097\u8A4C\u3FB5\u46F2\u605F\u3DB3\u3FAB\u2CAB\u2174\uB948\u3FA3\u2A15\u7DA7\uEDEE\u3F9E\uE9A0\u79A3\u8E61\u3F99\u83F1\uE4C4\u3195\u3FF0\uEACB\uAD66\uDB10\uBC95\u08F0\u22D9\uC61C\u3FC6\uF2CB\u6AB9\uDCF4\u3FB5\u1F4D\u49BB\uDDF0\u3FAB\uC768\uDB6A\u56F7\u3FA4\u7BB3\u38BD\u13F7\u3FA0\u3D21\u3978\uC9D7\u3F9A\u0C9F\uEA0C\u374C\u3FF0\u1C76\uF524\u17BF\uBC99\u2EC0\u497B\uF22A\u3FC6\u9DB5\uD8A7\u3184\u3FB6\u946E\u9CAF\u8333\u3FAC\u19D4\u3310\uFAEF\u3FA4\uD678\u7547\uB891\u3FA0\u7E1C\u3F14\u1753\u3F9C\uFCC8\u082A\u3D0F\u3FF0\u49EB\uCDDB\u18BB\uBC90\uDF06\u85EF\u1EE3\u3FC7\u3885\uDA2D\u880C\u3FB6\uE54D\uCBFA\u2DB0\u3FAD\u0C5E\u56B5\uA57C\u3FA5\u98B2\uA400\u6535\u3FA1\uEBB8\u30B8\u7807\u3F9D\uFFBF\u6A65\u42DC\u3FF0\u95D1\u8DCE\u7EA2\uBC8C\u2F9E\uD741\u4C4B\u3FC7\u72BC\u6D2B\uE09C\u3FB6\u53DE\uCDA2\uDD9D\u3FAD\u5001\uF62B\u56F1\u3FA6\u77EE\uE2AC\u1A5A\u3FA2\u7F0E\uCA06\uED3B\u3F9E\u907B\u3D05\u48B5\u3FF0\uE2A6\uFED6\u34FF\u3C96\u78BE\u5D19\u7A67\u3FC7\u3415\u3558\u3B44\u3FB7\uBBF3\u402E\u9333\u3FAE\uF73F\u8FD9\u0FA7\u3FA7\u4FE1\u4D93\uD880\u3FA2\u281C\u691A\u3C29\u3FA0\u4BCD\uAD5E\u4E99\u3FF0\u27E0\u2FE8\u97A7\uBC9E\u200C\u5917\uA93A\u3FC7\u1C05\u8473\u9815\u3FB7\uFAE2\u9268\u4EAC\u3FAF\u9721\uC3B1\uCFF9\u3FA7\u0145\u9C1E\uA02D\u3FA3\u6953\uA0E5\u0D64\u3FA1\u9995\uE9D9\u5489\u3FF0\u6A2B\u37EC\u1776\u3C8D\u4681\u3031\uD8C9\u3FC7\u32E4\u62F5\uF722\u3FB7\u9013\u16E3\u0824\u3FB0\uDDF4\uAC80\u984A\u3FA8\u8EB8\uCAF1\u71F3\u3FA4\uD570\uCE6D\uEB1C\u3FA1\uB16B\u21FE\u5A86\u3FF0\u7C5F\uB140\u5B33\uBC7E\u57DD\u6C2E\u0918\u3FC8\u2DC8\u9944\u587D\u3FB8\uCB7F\uD1DF\u6C23\u3FB0\uDD22\u4036\u6902\u3FA9\uAF33\uD4D2\u4E6D\u3FA5\u2A31\u439F\uD62F\u3FA2\uFF30\u867B\u608E\u3FF0\u0027\uD858\uBEF5\u3C8C\u8BA2\uBD2D\u3A2C\u3FC8\u4C6E\uB972\uBC3A\u3FB8\u0C39\uEF1E\uD377\u3FB0\uDF84\uB7AD\u428E\u3FAA\u1FF2\u7BC0\u3641\u3FA6\uB2A0\uCC7E\uCF8A\u3FA3\uEC8D\u4930\u66A3\u3FF0\uDAD1\u45FE\u80F4\uBC94\u7A74\uFB44\u6C0A\u3FC8\u8D9C\u2994\u226E\u3FB9\uA3A6\uA9B5\u3E44\u3FB1\uB3FE\uFEA8\u2564\u3FAB\u2458\u23D9\u2A20\u3FA7\u3485\u3CEC\uD831\u3FA4\u146C\u9D38\u6CC4\u3FF0\uC07B\u4F4F\u5539\uBC8B\uFEED\u2831\u9EB8\u3FC8\uBB23\u2EB9\u8B2D\u3FB9\uB414\u1E9A\uACB0\u3FB1\u00C6\u2CBD\u1201\u3FAC\u5C38\uC1D1\u2AC7\u3FA8\uEDCA\u25C6\uF139\u3FA5\uE601\uB6F1\u72F2\u3FF0\u9970\u0541\uDCBB\uBC92\uAEBB\u7127\uD239\u3FC8\uA51D\uF88D\uF68D\u3FB9\u62A1\u6A4F\u1EE2\u3FB2\uAE6F\u07F7\u08E7\u3FAD\uFEB0\uDEE3\u3903\u3FA9\u7B59\uB5C5\u1BCF\u3FA7\uBD20\uCC0F\u792D\u3FF0\u9D54\uEE4F\uBF23\uBC75\u508A\u30AB\u0694\u3FC9\uCD85\uADB4\u64A7\u3FBA\u8349\uC8B4\u9505\u3FB2\uFA60\u921C\u0AA2\u3FAE\u4322\uB46F\u55AE\u3FAA\uBECE\uCAD3\u593A\u3FA8\u761D\u139F\u7F76\u3FF0\uBB82\u6481\uA104\u3C9F\uCCA6\uF091\u3BCD\u3FC9\uC42F\u78ED\uD592\u3FBA\u1652\uB726\u0F46\u3FB3\u843E\uA17C\u17C8\u3FAF\u15B5\u619E\u81B2\u3FAB\u5AE4\u395F\uAADB\u3FA9\u83C1\uC617\u85CB\u3FF0\u0176\uEFA2\uA6E9\u3C90\u31E4\u6C15\u71EC\u3FC9\u8912\u9706\u4967\u3FBB\u0184\u1914\u8DD4\u3FB3\u7BBB\uC335\u187B\u3FB0\uFE26\u3DCA\uBE0A\u3FAC\u99D0\u4FA4\u122F\u3FAB\u8E4C\u1D63\u8C2F\u3FF0\u4A3D\u5953\u47C1\u3C7B\u8624\u9207\uA8F5\u3FC9\u7AB2\u65B5\uC041\u3FBB\uED1D\u5F4B\u10DF\u3FB4\u8C71\uDF47\uAB6B\u3FB0\u5C64\u4A94\u0BC4\u3FAE\u5701\u9BCD\u90D5\u3FAC\uA2FC\u54F1\u92A0\u3FF0\u9830\u224E\uF657\uBC92\u3A2C\u8724\uE0EF\u3FC9\uA278\u7366\u3A3B\u3FBC\u2175\uB22E\u989C\u3FB4\uAD39\u5BA7\u450E\u3FB1\uEF93\uC8F0\u6C02\u3FAF\u182C\uFC8D\u288F\u3FAE\uFBF4\uA9BF\u991F\u3FF0\uBBF4\u0A1A\uA114\uBC5C\u3B80\uA882\u19E0\u3FCA\u9C24\u900F\uB772\u3FBC\uBB2E\u1F0C\u2543\u3FB5\u04E1\uD068\uE5C2\u3FB1\uA6B8\uFA7A\u6FFE\u3FB0\uA347\u04DC\uDB47\u3FAF\u68F9\u5A6B\u9FAD\u3FF0\u964E\u6E92\uA1F0\u3C7A\uC50E\u8E28\u53CF\u3FCA\uE350\uDF1D\u3804\u3FBD\u98DC\uC8FA\uB70C\u3FB5\u979B\u298C\u8DEF\u3FB2\u7EEB\uF634\u3482\u3FB1\u358C\uDE48\uD586\u3FB0\u61F2\uA73E\uA649\u3FF0\uE9C7\uD817\u4AC0\u3C87\u3891\u0DC9\u8EC3\u3FCA\u0625\uEA95\uBC11\u3FBD\u16D3\u1D56\u4E37\u3FB6\u6249\u2393\u3E00\u3FB3\u066A\u6263\u0442\u3FB2\u9723\uE462\uCD12\u3FB1\uCCC4\uD240\uACF4\u3FF0\u0BD3\uF3B4\uA890\u3C9D\u7797\u3DA0\uCAC2\u3FCA\u1A98\uB774\u43BA\u3FBE\u1819\u0C63\uEB03\u3FB6\u516E\uD2EB\uF669\u3FB3\u05AE\u6AE5\uE000\u3FB2\u7C82\u0445\uD582\u3FB2\u80BB\u1F48\uB3AF\u3FF0\u32BA\uB78D\u450F\u3C7F\u63AF\u7782\u07D4\u3FCB\uE0EF\uDB7B\uCF21\u3FBE\u13E4\u4650\u8DB5\u3FB7\u0996\u376F\uB7A8\u3FB4\uF221\u9F2E\uC88F\u3FB3\u9753\uD9EB\uF02A\u3FB3\u9260\uD40A\uBA78\u3FF0\uE242\uA441\u7B07\uBC95\u6262\u5C12\u4601\u3FCB\u3F3D\u9471\u5E6B\u3FBF\uFECF\u7D0A\u3696\u3FB8\u07B9\uDD17\u823F\u3FB5\u9DC2\u5526\uBED3\u3FB4\u21CF\u0651\u1E83\u3FB5\u7366\u382D\uC152\u3FF0\uC2A6\u3347\uE691\uBC9E\uFB6E\uD62B\u8550\u3FCB\u3CAD\uE0FA\uF1BD\u3FBF\u0989\uAB55\uE5F3\u3FB8\uEBAF\u8B38\u56BE\u3FB6\uA099\u3008\uC3C1\u3FB5\u4F77\u5A1B\u6222\u3FB6"), 8); /* double cc[][8]: 264 values */

          b64u64_u ix = new() { f = x};
          ulong ax = ix.u<<1;
          double t,z,zl,jd,f0h,f0l,eps;
          /* exhaustive search done for 2^-4 <= x < 1 with and without FMA
             contraction */
          if(ax>0x7fc0000000000000UL){ // |x|>0.5
            DoubleRows off = new DoubleRows(Intrinsics.ConstantData("\u2D18\u5444\u21FB\u3FF9\u5C07\u3314\uA626\u3C91\u2D18\u5444\u21FB\uBFF9\u5C07\u3314\uA626\uBC91"), 2); /* double off[][2]: 4 values */
            long k = (long)(ix.u>>63);
            f0h = off[k][0];
            f0l = off[k][1];
            if((ax>=0x7fe0000000000000UL)){ // |x| >= 1
              if(ax==0x7fe0000000000000UL) return f0h + f0l; // |x| = 1
              if(ax>0xffe0000000000000UL) return x + x; // nan
              return 0.0/0.0; // |x|>1
            }
            // for |x|>0.5 we use range reduction for double angle formula
            // asin(x) = pi/2 - 2*asin(sqrt((1-x)/2)) and for x<-0.5 acos(x) = -pi/2 +
            // 2*asin(sqrt((1-|x|)/2))
            t = 2 - 2*__builtin_fabs(x);
            jd = roundeven_finite(t*32.0);
            z = __builtin_copysign(__builtin_sqrt(t), -x);
            zl = __builtin_fma(z,z,-t)*((-0.5/t)*z);
            t = 0.25*t - jd*0.0078125;
            // fails with 3.5388358909926865e-16 and x=0.6235887240328293 (rndz, no fma)
            eps = __builtin_fabs(z*t)*3.5475095083725705e-16;
          } else { // |x|<=0.5
            // for |x| < 2.149119332890821e-08 |asin(x) - x| is less than half of ulp of asin(x)
            if((ax<0x7cae26e892247decUL)) {
              return __builtin_fma(2.7755575615628914e-17,x,x);
            }
            f0h = 0;
            f0l = 0;
            t = x*x;
            jd = roundeven_finite(t*128.0);
            t = __builtin_fma(x,x,-0.0078125*jd);
            z = x;
            zl = 0;
            // fails for 3.2439329000766293e-16 with x=0.4733858873342125 (rndz, no FMA)
            eps = __builtin_fabs(z*t)*3.2526065174565133e-16;
          }
          // asin(xh+xl) = (xh + xl)*(cc[j][0] + (cc[j][1] + t*Poly(t, cc[j]+2)))
          // where t = xh^2 - j/128 and j = round(128*xh^2)
          long j = (long)jd;
          DoubleTable c = cc[j]; // the C's const double *c, a row of cc
          double t2 = t*t, d = t*((c[2] + t*c[3]) + t2*((c[4] + t*c[5]) + t2*(c[6] + t*c[7])));
          double fh = c[0], fl = c[1] + d;
          fh = muldd(z,zl, fh,fl, out fl);
          fh = fastsum(f0h,f0l, fh,fl, out fl);
          double lb = fh + (fl - eps), ub = fh + (fl + eps);
          if((lb!=ub)) return as_asin_refine(x, lb);
          return lb;
        }

        static double as_asin_refine(double x, double phi){
          // Consider x as sin(phi) then cos(phi) is ch + cl = sqrt(1-x^2)
          // Using angle rotation formula bring the argument close to zero
          // where the asin Taylor expansion works well.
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

          double jf = roundeven_finite(__builtin_fabs(phi) * 20.371832715762604);
          long j = (long) jf;
          // jf = round(|phi|*64/pi)
          // sin(pi/64*j) in the double-double format (smallest term first)
          // this is the same table as in acos.c
          DoubleRows s = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9A90\u0D56\u12BD\uBC29\uD814\uF10D\u1F65\u3FA9\uD688\uD26E\u2718\uBC3E\uB42C\uBC29\u17A6\u3FB9\u11E0\uA89A\u3000\u3C51\u613A\u6E8E\uC810\u3FC2\u8D82\uB9FF\u6D19\uBC62\uA60B\u3C69\uF8B8\u3FC8\uA2C4\uF11D\u2DEE\uBC64\u5F1B\u7B21\u19F9\u3FCF\u612D\uA2C4\uD28D\uBC75\u9F06\u2ED5\u9406\u3FD2\uF620\uD58C\uFDC0\uBC1E\u1FDD\u75AB\u8F9A\u3FD5\uA610\uD3D5\u2CED\uBC67\uA963\uA6AE\u7DE2\u3FD8\u4183\uCB97\uB362\u3C65\u5CC0\u09E1\u5D10\u3FDB\u6841\u1D3C\u0D89\u3C5E\uF63B\u3806\u2B5D\u3FDE\u406C\u4347\u5A01\uBC8A\uFFEE\u9922\u7387\u3FE0\u6600\u267F\u25DD\u3C8B\u68C8\u39AE\uC73B\u3FE1\u4A6F\u26F7\uFCC6\uBC6E\u7035\uFCE1\u0FF7\u3FE3\uC6B3\u2CFD\u076A\u3C68\u1DD6\u2509\u4CF3\u3FE4\uFBB2\u992B\u5720\uBC87\uECA0\u348C\u7D69\u3FE5\u6456\u13B2\uDD34\uBC8B\u3BCD\u667F\uA09E\u3FE6\u0AD7\uACDF\uF537\uBC70\uAFAF\u226A\uB5DF\u3FE7\u336D\u2ED1\uC5E1\uBC82\u1741\u6B15\uBC80\u3FE8\u2474\u8671\u0EE2\uBC83\u8741\u47F3\uB3E0\u3FE9\uDAC8\uE8B6\uF630\u3C39\uA1A3\u290E\u9B66\u3FEA\u6D61\u324E\uC69F\uBC8B\u6E3E\u4519\u7283\u3FEB\u8D07\u757C\uE0B1\uBC76\uBDB1\uF180\u38B2\u3FEC\u58AE\uB5AB\u7B6B\uBC5E\uC773\uF43C\uED7A\u3FEC\u1AC2\u1023\u57E6\u3C74\u8D46\uCF32\u906B\u3FED\u6527\u6C12\u14C7\uBC80\u86E5\u04F6\u2121\u3FEE\uF81E\uE2E3\u60B1\u3C87\u2DDA\u56C6\u9F41\u3FEE\u4989\uDC6B\u2C7A\u3C75\u30D7\uFB92\u0A7E\u3FEF\u1FD3\u2A36\u6217\u3C75\u5CB0\uCFF7\u6297\u3FEF\u571F\uCA13\uA0A8\uBC87\uA517\u7F08\uA755\u3FEF\u11C7\u3788\u7DF6\uBC88\u2526\uA3D1\uD88D\u3FEF\uAA15\u2E24\u57BC\uBC6C\u6D7E\uE379\uF621\u3FEF\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0"), 2); /* double s[33][2]: 66 values */
          // 0 <= j <= 32
          double Ch = s[32-j][1], Cl = s[32-j][0], Sh = s[j][1], Sl = s[j][0];

          double ax = __builtin_fabs(x);
          double dsh = ax - Sh, dsl = -Sl;
          double dch = ch - Ch, dcl = cl - Cl;

          double Sc = __builtin_fma(Sh, dch, 0.09375) - 0.09375;
          double dSc = __builtin_fma(Sh, dch, -Sc);

          double Cs = __builtin_fma(Ch, dsh, 0.09375) - 0.09375;
          double dCs = __builtin_fma(Ch, dsh, -Cs);

          double v = Cs - Sc;
          double dv =  (Ch*dsl + Cl*dsh) - (Sh*dcl + Sl*dch) - (dSc - dCs);
          v = fasttwosum(v,dv,out dv);
          double sgn = __builtin_copysign(1.0, x), jt = jf*sgn;
          // 0 <= jt <= 64
          DoubleRows c = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u515B\u6456\uC2C7\uB93F\u5555\u5555\u5555\u3FC5\u3513\u5562\u5555\u3C65\u3333\u3333\u3333\u3FB3\u441B\u3427\u997E\u3C49\u6DB7\uB6DB\uDB6D\u3FA6\u58E6\uF086\uB95F\uBC1C\u6D5B\uC71C\u1C71\u3F9F\uC89E\uCCDC\u125B\u3C3B"), 2); /* double c[][2]: 10 values */
          DoubleTable ct = new DoubleTable(Intrinsics.ConstantData("\uCB69\u2EC8\uE8BA\u3F96\uC997\u7A15\uC4EA\u3F91\uBB67\u5D39\uA835\u3F8C")); /* double ct[]: 3 values */
          double dv2, v2 = muldd(v,dv, v,dv, out dv2);
          v *= sgn;
          dv *= sgn;
          double fl = v2*(ct[0] + v2*(ct[1] + v2*ct[2])), fh = polydd(v2,dv2, 5,c, ref fl);
          fh = muldd(v,dv, fh,fl, out fl);

          double ph = jt * 0.04908738521234035, pl = 1.684469643174416e-16*jt, ps = -3.917809439666406e-31*jt;

          // since 0 <= jt <= 64, ph and pl are exact
          pl = fastsum(fh,fl, pl,ps, out ps);
          ph = fasttwosum(ph,pl, out pl);
          pl = fasttwosum(pl,ps, out ps);
          ph = fasttwosum(ph,pl, out pl);
          pl = fasttwosum(pl,ps, out ps);

          b64u64_u th = new() { f = ph}, tl = new() { f = pl}, tn;
          tn.u = (th.u&(0x7ffUL<<52)) - (53UL<<52);
          tl.u &= ~0UL>>1;
          ulong gap = tn.u - tl.u;
          // dn=-2 for x=0.00010763481001671434 (rndn)
          // de=48 for x=0.4631883863152047 (rndz)
          bool hard = (gap <= 2) || ((gap >> 52) > 47);
          double res = ph + pl;
          if (hard) res = as_asin_database(x,res);
          return res;
        }

        static double as_asin_database(double x, double f){
          // db[] is 64-bit encoding of |x| for x exceptional cases
          // sorted by increasing first values
          // those marked with * are required only without FMA contraction
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\u3EF6\u4912\u1374\u3E57\u3EF7\u4912\u1374\u3E57\uFFFF\uFFFF\uFFFF\uBAFF\uA27E\u0AF1\u12ED\u3E5D\uA27F\u0AF1\u12ED\u3E5D\u69AA\uAA79\u3676\uB796\u78F5\u9607\u1C4B\u3E85\u790D\u9607\u1C4B\u3E85\uFFFF\uFFFF\uFFFF\u3B2F\uA414\uA006\uCFC2\u3E93\uA465\uA006\uCFC2\u3E93\u367C\uC303\uE68B\uB7C1\uB559\u5DAD\uBAA9\u3E9C\uB650\u5DAD\uBAA9\u3E9C\uC3D3\u3EF4\u4259\u37F7\uD8F1\uF89A\uCD69\u3EBA\uE57A\uF89A\uCD69\u3EBA\u9B3C\uE3E2\u0DDF\u381B\u233B\uFFFC\uBFFF\u3EF2\u6DDD\u0000\uC000\u3EF2\uC230\u2054\uC26F\uB851\u2E9D\u022B\uF0F3\u3EFF\u65E7\u0240\uF0F3\u3EFF\uFFFE\uFFFF\uFFFF\uBB9F\u0D1D\u83D7\u2177\u3F13\uFBEF\u841F\u2177\u3F13\uFFFF\uFFFF\uFFFF\uBBBF\uD79B\uF4AA\u373F\u3F1C\uD65B\uF594\u373F\u3F1C\uFFFF\uFFFF\uFFFF\uBBBF\uAD2F\u593C\u3F28\u3F6B\uBC66\uA40D\u3F2B\u3F6B\u4481\u0C68\u7CA2\uB8B2\u5E6E\uF6BB\u17B3\u3F8E\u7797\uEFAC\u17FA\u3F8E\u4D1B\u9518\u5A1C\uB8F1\u82ED\uA76A\u1D60\u3F94\u6126\u71D9\u1DB5\u3F94\uF353\uCDAC\uF34B\uB8DD\u6537\uA048\u21C0\u3F99\u3224\u0523\u2266\u3F99\u96D5\u2F16\u8E67\uB933\u681A\uA8DD\uC360\u3F99\u1440\uD62C\uC412\u3F99\u7BAF\u6116\uEDD2\u3911\u7E01\uF7EE\u6315\u3F9D\u769A\u6D5E\u641E\u3F9D\uF5B9\uC023\uF7DE\uB92A\uC61A\uC56F\uA6FD\u3F9E\u88E5\uE3E9\uA829\u3F9E\u6F9A\u9032\u358E\uB92F\u9C6D\uC4D1\u749D\u3FA2\u01EC\uD78C\u75A3\u3FA2\uBD11\u1C17\u9AB7\u3914\uBB00\uDC89\u9768\u3FA6\u1FB1\uB3D5\u9949\u3FA6\u50E8\u3186\u4B91\uB8E1\u6707\uB206\u4816\u3FAA\u54D5\uFB04\u4B0B\u3FAA\uFFFF\uFFFF\uFFFF\u3C4F\u30D6\u17F2\u77B1\u3FAD\u049F\uD778\u7BDC\u3FAD\uE093\u1A59\uAFC3\u38DA\u49AA\u7B25\uC7A0\u3FAF\uAD1F\u252C\uCCDC\u3FAF\u159A\uDAC5\uC02F\uB92D\u4F1B\u4215\uDF05\u3FB2\u8740\u13A9\uE368\u3FB2\uA4DA\uA885\u3ABA\uB936\u1956\uDB1B\u1CF5\u3FB5\uA885\u416B\u231B\u3FB5\uBEC3\u45D0\u1E3F\uB93E\u1BA9\u9900\u0EF7\u3FCD\u82C5\uE6FE\u5064\u3FCD\uE241\uCB11\u4B9E\uB928\u38E3\uA96E\uA8E1\u3FD4\uF87B\uB7BB\u0954\u3FD5\uEF42\uCFB1\u9F88\uB93B\uD1C9\u8154\uEEE6\u3FDC\u09BC\uE0A8\u05B0\u3FDE\u2594\uAECD\u17D6\u3941\u17A5\uE6C7\uA4E0\u3FDD\uC916\u5EB8\uD25C\u3FDE\u44A5\u0E57\u9E12\uB928\u4696\u730C\u9950\u3FDE\u0F6D\u739D\uE767\u3FDF\u73F3\u667A\u6376\u3871"), 3); /* double db[][3]: 87 values */
          double ax = __builtin_fabs (x);
          int a = 0, b = 29; // the C's sizeof(db)/sizeof(db[0])
          while (a + 1 < b) { // binary search with invariant db[a][0] <= x < db[b][0]
            int m = (a + b) / 2;
            if (db[m][0] <= ax)
              a = m;
            else
              b = m;
          }
          return (db[a][0] == ax) ?
            (x > 0) ? db[a][1] + db[a][2] : -db[a][1] - db[a][2]
            : f;
        }
    }
}
