// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/tanh/tanh.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly rounded hyperbolic tangent function for binary64 values.
//
// Copyright (c) 2023-2026 Alexei Sibidanov, Cyprien Peignier, Paul Zimmermann
//
// Alexei Sibidanov designed the original algorithm, while Cyprien Peignier and
// Paul Zimmermann extended the fma formula for |x0| <= 0x1.d12ed0af1a27fp-27,
// and improved the minimax polynomial for x0 <= |x| < 0.25.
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

    public static unsafe class CoreMathTanh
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

        static double muldd_acc(double xh, double xl, double ch, double cl, out double l){
          double plh = xl*ch, phl = xh*cl, phh = xh*ch, phh_rest = __builtin_fma(xh, ch, -phh);
          phh_rest += (phl + plh);  
          return fasttwosum(phh, phh_rest, out l);
        }

        static double mulddd_acc(double xh, double xl, double c, out double l){
          double pl = xl*c, ph = xh*c, ph_rest = __builtin_fma(xh, c, -ph);
          ph_rest += pl;
          return fasttwosum(ph, ph_rest, out l);
        }

        /* at input, l is the approximation of the upper part of the polynomial
           (evaluated with double arithmetic only) */
        static double polydd(double xh, double xl, int n, DoubleRows c, ref double l){
          int i = n-1;
          double ch, cl, t;
          ch = fasttwosum(c[i][0], l, out t);
          cl = t + c[i][1];
          // ch + cl ~= c[i][0] + c[i][1] + *l 
          while(--i>=0){
            ch = muldd_acc(xh, xl, ch, cl, out cl);
            double th,tl;
            th = fasttwosum(c[i][0], ch, out tl);
            ch = th;
            cl = (cl + c[i][1]) + tl;
          }
          l = cl;
          return ch;
        }

        static double  as_exp_accurate(double x, double t, double th, double tl, out double l){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u535D\uD194\uC16B\u3A16\u0000\u0000\u0000\u3FE0\uD34F\u904F\u259D\uBA28\u5555\u5555\u5555\u3FC5\u6E62\uE9F2\u3E93\u3C65"), 2); /* double ch[][2]: 6 values */
          const double l2h = 0.00016922538588914904, l2l = 1.0256140314162804e-14, l2ll = 3.2042720746546034e-31;
          double dx = x - l2h*t, dxl = l2l*t, dxll = l2ll*t + __builtin_fma(l2l,t,-dxl);
          double dxh = dx + dxl; dxl = ((dx - dxh) + dxl) + dxll;
          double fl = dxh*(0.041666666666666664 + dxh *(0.008333333338507347 + dxh *0.0013888888882434365));
          double fh = polydd(dxh,dxl,3,ch, ref fl);
          fh = muldd_acc(dxh,dxl,fh,fl,out fl);
          fh = muldd_acc(th,tl,fh,fl,out fl);
          double zh = th + fh, zl = (th-zh) + fh;
          double uh = zh + tl, ul = ((zh-uh) + tl) + zl;
          double vh = uh + fl, vl = ((uh-vh) + fl) + ul;
          l = vl;
          return vh;
        }

        static double  as_tanh_zero(double x){ // |x|<0.25
            DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFD5\u4CC4\u5555\u5555\uBC75\u1111\u1111\u1111\u3FC1\u0178\u0F8C\u1111\u3C41\uBA1C\u1BA1\uA1BA\uBFAB\u6FF5\u1D67\u917C\u3C47\u10FA\u882C\u64F4\u3F96\uAF28\u27C0\uD5CB\uBC09\uC23C\u55E6\u26E3\uBF82\u13F3\u5869\u9674\uBC2C\u7DB3\u0E15\u6D3D\u3F6D\uCE94\uFA06\u1376\uBBE7\u5E46\u452B\uDA36\uBF57\u9C00\u51BD\uBA8D\uBBEA\uA32D\u47FA\u5582\u3F43\uEDFD\u423A\u0CFB\uBBEE\u0928\u6EA3\u57D7\uBF2F\uCAE9\u1213\u3060\uBBCC"), 2); /* double ch[][2]: 18 values */
            DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\uA836\uA63C\u67E0\u3F19\u77D1\u9D2A\u97B9\uBF04\uCBDE\u6258\uAE34\u3EF0\uF076\u8FB2\uADE6\uBEDA\u671F\u9BF8\u2E60\u3EC2")); /* double cl[]: 5 values */
            double x2 = x * x, x2l = __builtin_fma(x, x, -x2);
            double y2 = x2 * (cl[0] + x2 * (cl[1] + x2 * (cl[2] + x2 * (cl[3] + x2 * cl[4]))));
            double y1 = polydd(x2, x2l, 9, ch, ref y2);
            y1 = mulddd_acc(y1, y2, x, out y2);
            y1 = muldd_acc(y1, y2, x2, x2l, out y2);
            double y0 = fasttwosum(x, y1, out y1);
            y1 = fasttwosum(y1, y2, out y2);
            b64u64_u t = new() { f = y1};
            if (((t.u & (~0UL >> 12)) == 0)) {
                b64u64_u w = new() { f = y2};
                if (((w.u ^ t.u) >> 63) != 0)
                    t.u--;
                else
                    t.u++;
                y1 = t.f;
                if (__builtin_fabs (x) == 0.2090839974007307)
                  return as_tanh_database(x, y0 + y1);
            }
          return y0 + y1;
        }

        static double as_tanh_database(double x, double f){
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\uFEC4\uB179\uC343\u3FCA\u3078\u99C5\u6124\u3FCA\u0000\u0000\u0000\u3C60\uBF73\uA988\u0764\u3FD0\u703B\u84C0\u6764\u3FCF\u0000\u0000\u0000\uB970\u711F\u8A63\u7D1E\u3FD1\u2D96\u6A6C\u10E9\u3FD1\u0000\u0000\u0000\uB960\u5276\u01A0\u91C6\u3FD2\u3743\uD0C0\u10B7\u3FD2\u0000\u0000\u0000\u3C70\u264D\uD51C\u6F33\u3FD3\u1363\uB1C9\uDBB7\u3FD2\u0000\u0000\u0000\uB950\u49C3\uA236\u3EAE\u3FD4\u8641\uED02\u9877\u3FD3\u0000\u0000\u0000\uBC80\u2826\u550B\u88D7\u3FDD\u6AFD\u3736\u9A36\u3FDB\u0000\u0000\u0000\u3C70\uB608\uA58A\u611A\u3FDE\uE4A6\uC899\u493D\u3FDC\u0000\u0000\u0000\uBC80\uC15D\u7AC8\u1EFE\u3FE0\u4821\u1B52\uC3FE\u3FDD\u0000\u0000\u0000\uB970\uCABB\uC0BC\u005E\u3FE1\u7DED\uC855\u20B1\u3FDF\u0000\u0000\u0000\uBC80\u4BFE\uB0FA\u3DFE\u3FE3\u6E99\u9EE7\u372F\u3FE1\u0000\u0000\u0000\u3C80\uAC35\uAC5C\u9F24\u3FE4\u6104\u5FF0\u2C49\u3FE2\u0000\u0000\u0000\uB970"), 3); /* double db[][3]: 36 values */
          int a = 0, b = 12 - 1, /* the C's sizeof(db)/sizeof(db[0]) */ m = (a + b)/2;
          double ax = __builtin_fabs(x);
          while (a <= b) {
            if (db[m][0] < ax)
              a = m + 1;
            else if (db[m][0] == ax) {
              f = __builtin_copysign(1, x)*db[m][1] + __builtin_copysign(1, x)*db[m][2];
              break;
            } else
              b = m - 1;
            m = (a + b)/2;
          }
          return f;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_tanh(double x){
          /*
            The function tanh(x) is approximated by minimax polynomial for
            |x|<0.25.0  For other values we use this identity tanh(|x|) = 1 -
            2*exp(-2*|x|)/(1 + exp(-2*|x|)).  For large |x|>3.683 the term
            2*exp(-2*|x|)/(1 + exp(-2*|x|)) becomes small and we can use less
            precise formula for exponential.
          */
          DoubleRows t0 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u085E\u535B\u9083\uBC71\u8061\u3E77\u2C9A\u3FF0\uB466\uA475\u73E2\u3C8D\u8574\uD315\u59B0\u3FF0\u8500\u4BB2\u86BE\u3C61\u9BC8\u1875\u8745\u3FF0\u610A\u4ADC\uA62E\u3C98\u890F\u6CF9\uB558\u3FF0\u7B52\u27C5\u3A17\u3C40\uD1A2\u32D3\uE3EC\u3FF0\u9B3A\u3944\uC510\uBC96\u5B51\uD012\u1301\u3FF1\u369E\u9AF1\u2FBF\uBC93\u2DE0\uAEA9\u429A\u3FF1\u8A76\uB9D7\u9041\uBC81\u517B\u3C7D\u72B8\u3FF1\u68E4\u7B49\u5B4C\u3C8E\uCB75\uEB6F\uA35B\u3FF1\u643C\u00A2\u016E\u3C9E\uB9AA\u3168\uD487\u3FF1\u8494\u814A\uC775\u3C8D\u8CD6\u8862\u063B\u3FF2\u0572\uB6C7\uB07E\u3C99\u6238\u6E75\u387A\u3FF2\uE9DA\u9940\uBD33\u3C82\u7CDD\u65E2\u6B45\u3FF2\u1256\uAFAD\u12E8\u3C86\uDEE1\uF51F\u9E9D\u3FF2\u41D4\u54DB\u0247\u3C90\u030B\uA6E4\uD285\u3FF2\u82E4\uD231\uF46A\u3C86\uB715\u0A31\u06FE\u3FF3\u59A6\u8436\u2721\u3C93\u16FF\uB264\u3C08\u3FF3\uEAE2\uBF42\u3AEA\uBC96\uA9CB\u373A\u71A7\u3FF3\uF5E2\uD661\uE436\uBC75\u9FF7\u34E5\uA7DB\u3FF3\u9EBC\u11F0\uDA09\u3C8A\u3422\u4C12\uDEA6\u3FF3\u9278\u1C30\uF369\uBC5E\u2E2A\u21F7\u160A\u3FF4\u80D0\u04EF\u9B7A\u3C48\u892D\u6061\u4E08\u3FF4\u62F0\uB690\uC1A3\u3C73\u3CD0\uB5C1\u86A2\u3FF4\u42E2\uAFEC\u4397\u3C7D\u2A27\uD536\uBFDA\u3FF4\u57E4\uD259\uB309\uBC94\u2CA7\u769D\uF9B2\u3FF4\u3CAC\u1DB1\u7ABE\uBC80\u4F82\u569D\u342B\u3FF5\u93AC\u011D\uBB2C\u3C99\u27DA\u36B5\u6F47\u3FF5\u47AC\u0546\u324C\u3C96\u5429\uDD48\uAB07\u3FF5\uE65E\u3080\uA6F9\u3C9B\u2148\u15AD\uE76F\u3FF5\uB496\u7E40\u83C1\uBC93\u5585\uB03A\u247E\u3FF6\u1C34\u8759\uB609\uBC9B\u2225\u8255\u6238\u3FF6\u6456\u13B2\uDD34\uBC9B\u3BCD\u667F\uA09E\u3FF6\u88AA\u683C\uBE3A\uBC6B\u1A2F\u3C65\uDFB2\u3FF6\u7A9A\u8688\u6E47\uBC81\u5F74\uE8EC\u1F75\u3FF7\u6DD4\u5731\u2459\uBC90\u67C9\u5642\u5FEB\u3FF7\u9930\uEE04\u1577\uBC84\u0187\u73EB\uA114\u3FF7\u797E\uBA15\u5D02\u3C70\u4E62\u36CF\uE2F3\u3FF7\u32D8\uD415\u4C1D\uBC9D\uCE13\u994C\u2589\u3FF8\uF6BA\u9BD4\uC6F8\uBC9F\u92ED\u9B44\u68D9\u3FF8\u4B26\u5686\uE9F1\u3C96\uA0DB\u422A\uACE5\u3FF8\u976C\uA2E3\uCC13\u3C85\u7736\u9915\uF1AE\u3FF8\u7EBC\u81B5\u5FC7\uBC67\uC5E5\uB0CD\u3737\u3FF9\u85D0\u7C1B\u185B\uBC9D\u4E50\u9FDE\u7D82\u3FF9\uF2BE\uB071\u7C46\u3C7C\uF090\u82A3\uC491\u3FF9\uD532\u5D1C\u5949\uBC93\uE565\u7B5D\u0C66\u3FFA\u41E2\uDB8D\u2F6E\uBC9D\u255D\uB23E\u5503\u3FFA\uFD32\u0EF7\uFAC9\u3C90\uFDBF\u5579\u9E6B\u3FFA\uCC82\u345D\uA1CD\u3C97\uD3AD\u995A\uE89F\u3FFA\uD708\u3084\u805E\uBC62\u15FB\uB84F\u33A2\u3FFB\uAC3A\u7E54\u584F\uBC75\u5E47\uF2FB\u7F76\u3FFB\u9E84\u7A2D\u3DD0\u3C82\uC1D2\u904B\uCC1E\u3FFB\u48DE\u8950\u1065\u3C81\u529C\uDD85\u199B\u3FFC\u3CAC\uFF48\u884D\u3C92\uD14B\u2E57\u67F1\u3FFC\u49DC\uD1E9\u03CB\u3C75\u9069\uDCEF\uB720\u3FFC\u7A9C\u4379\uBC37\uBC9C\u897C\u4A07\u072D\u3FFD\u3706\uD75B\uED02\u3C82\uA487\uDCFB\u5818\u3FFD\uB532\u696D\u2300\u3C9C\u3285\u03DB\uA9E6\u3FFD\u4B5C\u4F18\uA5CD\uBC91\u9B5F\u337B\uFC97\u3FFD\uCC90\u80A9\u9E89\u3C83\u3FF6\uE78B\u502E\u3FFE\u2894\u179C\u9C23\uBC9E\u90DA\uA2A4\uA4AF\u3FFE\uB6B0\u86A4\uC7F4\u3C9D\u5A27\uEE61\uFA1B\u3FFE\uA18A\u2DD8\uD3E1\u3C99\u4540\u5B6E\u5076\u3FFF\u931E\uF3A5\u4853\u3C87\u90D8\u819E\uA7C1\u3FFF"), 2); /* double t0[][2]: 128 values */
          DoubleRows t1 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\uC72A\u8C59\uE8E3\u3C9A\uFDC7\u75EF\u00B1\u3FF0\uA8F4\uD58E\uB5D0\uBC57\u4052\uF390\u0162\u3FF0\u6A8E\uB6B1\u115C\u3C94\u1CE6\u78E1\u0214\u3FF0\uBB2E\uF201\u7C96\uBC8D\uE8CF\u05E2\u02C6\u3FF0\u5EA0\uD4C3\u4711\u3C98\uF959\u9A95\u0377\u3FF0\u3778\u4524\u4842\uBC80\uA3D8\u36FA\u0429\u3FF0\u25FA\uDA20\uB237\uBC94\u3DA0\uDB11\u04DA\u3FF0\uB30E\u62D6\uE00E\uBC75\u1C0A\u86DA\u058C\u3FF0\u9480\uEDBB\u1D6C\u3C9A\u9473\u3A55\u063E\u3FF0\u0142\u97A0\uACF1\uBC94\uFC3D\uF583\u06EF\u3FF0\u91A6\uA423\uAF2E\uBC6E\uA8CA\uB865\u07A1\u3FF0\u5F76\u9083\uA93F\u3C7D\uEF83\u82FA\u0853\u3FF0\u093C\u84AB\uA790\uBC86\u25D4\u5544\u0905\u3FF0\uE8F8\uF8FB\u6364\u3C98\uA12B\u2F41\u09B7\u3FF0\u110E\u14E3\u2E8E\uBC88\uB6FD\u10F3\u0A69\u3FF0\u9F72\uA760\uF6B2\uBC84\uBCBF\uFA5A\u0B1A\u3FF0\uF71A\u8EA8\u1A25\uBC7E\u07EC\uEB77\u0BCC\u3FF0\u26F2\uA5BC\u362C\u3C74\uEE02\uE448\u0C7E\u3FF0\u9D02\u6C91\u95A5\u3C90\uC483\uE4D0\u0D30\u3FF0\uA646\u4E81\u06AC\uBC64\uE0F5\uED0E\u0DE2\u3FF0\u7E08\u0276\u5A69\u3C9B\u98E0\uFD03\u0E94\u3FF0\u9320\u6085\u1B20\uBC99\u41D3\u14AF\u0F47\u3FF0\u2306\u8AB2\u2706\u3C84\u315C\u3412\u0FF9\u3FF0\u4E08\u6052\u1D06\u3C9C\uBD11\u5B2C\u10AB\u3FF0\u4BE8\uB320\u7BDF\uBC9E\u3A8B\u89FF\u115D\u3FF0\uBBC6\u8B9C\u43AA\u3C88\uFF63\uC089\u120F\u3FF0\uDAE8\uEE7E\u4104\uBC73\u613B\uFECD\u12C1\u3FF0\u6892\uB617\uB6AE\uBC72\uB5B5\u44C9\u1374\u3FF0\u1BB2\u3B8A\u8CD3\u3C7A\u5278\u927F\u1426\u3FF0\uA99A\u8E5D\uEDC0\u3C72\u8D2F\uE7EE\u14D8\u3FF0\u0C72\uDC7E\u7BA2\u3C85\uBB88\u4517\u158B\u3FF0\uCDB8\u9AB8\u6129\u3C9B\u3335\uA9FB\u163D\u3FF0\u5F44\u902C\u0565\uBC99\u49ED\u1699\u16F0\u3FF0\u2D54\u1C5C\u0FC4\u3C87\u5567\u8AF2\u17A2\u3FF0\uD76C\uE145\uB9A6\u3C94\uAB62\u0706\u1855\u3FF0\u2BFA\uF514\u08EF\uBC70\uA19F\u8AD6\u1907\u3FF0\uC7DE\uF033\u7669\uBC97\u8DE2\u1662\u19BA\u3FF0\uAD0A\u8EEE\u9BB7\uBC90\uC5F3\uA9AA\u1A6C\u3FF0\uECE6\u1477\u7123\u3C93\u9F9E\u44AF\u1B1F\u3FF0\uEB5A\u6621\uE762\u3C75\u70B4\uE771\u1BD1\u3FF0\u28A4\u1008\uC72B\uBC9B\u8F08\u91F0\u1C84\u3FF0\u8BBE\uBBAB\uE39C\uBC6C\u5070\u442D\u1D37\u3FF0\uA2E2\u709D\u6996\u3C81\u0AC8\uFE28\u1DE9\u3FF0\uF536\u239B\u11F5\uBC8C\u13EF\uBFE1\u1E9C\u3FF0\uC6B4\uB5ED\u1D4E\u3C8E\uC1C6\u8958\u1F4F\u3FF0\uE3F0\u946E\uFB99\uBC9A\u6A35\u5A8F\u2002\u3FF0\u8A32\u8A14\uF06D\uBC98\u6324\u3385\u20B5\u3FF0\u4EB6\u0FC5\uBF31\uBC82\u0281\u143B\u2168\u3FF0\u4176\u35EB\u95A0\uBC9C\u9E3E\uFCB0\u221A\u3FF0\u834C\u3E46\u9179\uBC94\u8C4F\uECE6\u22CD\u3FF0\u9090\uD9C4\uE8D0\uBC73\u22AD\uE4DD\u2380\u3FF0\u8AA4\u1627\u14AA\uBC93\uB755\uE494\u2433\u3FF0\u9650\u888E\u8DAF\u3C84\uA046\uEC0D\u24E6\u3FF0\u21F4\u0468\u6DC8\u3C85\u3385\uFB48\u2599\u3FF0\u9D46\u356B\u5B42\u3C94\uC719\u1244\u264D\u3FF0\u1D7E\u51B6\u82EF\uBC70\uB10E\u3103\u2700\u3FF0\u0A34\uD092\u106E\u3C72\u4772\u5785\u27B3\u3FF0\u5D0E\u26EA\uD4CF\uBC9F\uE059\u85C9\u2866\u3FF0\u8084\u75E7\u9F87\uBC90\uD1D8\uBBD1\u2919\u3FF0\uCA28\uA902\u4CBB\u3C56\u720A\uF99D\u29CC\u3FF0\uD206\uF231\u383E\u3C94\u170D\u3F2D\u2A80\u3FF0\u3A46\u505B\uA47A\u3C94\u1703\u8C81\u2B33\u3FF0\u4680\u0223\u4712\u3C9E\uC811\uE199\u2BE6\u3FF0"), 2); /* double t1[][2]: 128 values */
          double ax = __builtin_fabs(x);
          b64u64_u ix = new() { f = ax};
          ulong aix = ix.u;
          /* for |x| >= 19.061547465398498, tanh(x) rounds to +1 or -1 to nearest,
             this avoid a spurious overflow in the computation of v0 below */
          if ((aix >= 0x40330fc1931f09caUL)) {
            if(aix>0x7ff0000000000000UL) return x + x; // nan
            double f = __builtin_copysign(1.0, x);
            if(aix==0x7ff0000000000000UL) return f;
            double df = __builtin_copysign(2.7755575615628914e-17, x);
            return f - df;
          }
          const double s = -11818.557774962388;
          double v0 = __builtin_fma(ax, s, 50331648.5);
          b64u64_u jt = new() { f = v0};
          b64u64_u v = new() { f = v0};
          ulong tt = ~(ulong)((1<<27)-1L);
          v.u &= tt;
          double t = v.f - 50331648.0;
          long i1 = (long)((jt.u>>27)&0x3f), i0 = (long)((jt.u>>33)&0x3f), ie = (long)(jt.u<<13)>>52;
          b64u64_u sp = new() { u = (ulong)(1023 + ie)<<52};
          DoubleTable ch = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u4000\u0000\u0000\u0000\u4000\u54FF\u557E\u5555\u3FF5\u12F4\u553A\u5555\u3FE5")); /* double ch[]: 4 values */
          double t0h = t0[i0][1], t1h = t1[i1][1], th = t0h*t1h, tl;
          if(aix<0x400d76c8b4395810UL){ // |x| ~< 3.683
            if((aix<0x3fd0000000000000UL)){ // |x| < 0.25
              if((aix<=0x3e4d12ed0af1a27fUL)){ // |x| <= 1.3538603431225864e-08
        	  if((aix == 0)) return x;
                  /* We have underflow when 0 < |x| < 2^-1022 or when |x| = 2^-1022
                     and rounding towards zero. */
                  double res = __builtin_fma (x, -2.7755575615628914e-17, x);
                  return res;
              } // endif |x| <= 1.3538603431225864e-08
              DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFD5\u0F33\u1111\u1111\u3FC1\u8EA6\u1B9B\uA1BA\uBFAB\u0A43\u838E\u64F4\u3F96\uC09B\u7D1B\u26E1\uBF82\u2565\uDFBA\u6C64\u3F6D\u27AF\u94D3\uBDD0\uBF57\u1D0E\uD0C3\u535A\u3F41")); /* double c[]: 8 values */
              double x2 = x*x, x3 = x2*x, x4 = x2*x2, x8 = x4*x4;
              double p1 = (c[4] + x2*c[5]) + x4*(c[6] + x2*c[7]);
              double p0 = (c[0] + x2*c[1]) + x4*(c[2] + x2*c[3]);
              p0 += x8*p1;
              p0 *= x3;
              double rl0, rh0 = fasttwosum(x,p0,out rl0); // the C's rl, rh, e, lb and ub: C# forbids the names of the enclosing block's
              /* The branch 1.3538603431225864e-08 <= x < 1.4901161193847656e-08 was checked
                 exhaustively (with and without fma contraction) with revision 1820535,
                 with the error bound e0 = x3*2.888314587501384e-16.0
                 It fails with 2.8796409701215e-16 and x=0.07217493636557384 (rndz, no fma
                 contraction).
                 The interval [0.125, 0.1253662109375] was
                 checked exhaustively with rndz and without fma contraction,
                 with error bound e0 = x3*3.3306690738754696e-16: no failure.
                 The interval [0.12565721414045306, 0.12577928445295306] was
                 checked exhaustively with rndz and without fma contraction,
                 with error bound e0 = x3*3.3306690738754696e-16: no failure. */
              double e0 = x3*3.885780586188048e-16, lb0 = rh0 + (rl0 - e0), ub0 = rh0 + (rl0 + e0);
              if(lb0 == ub0) return lb0;
              return as_tanh_zero(x);
            } // endif |x| < 0.25

            double t0l = t0[i0][0], t1l = t1[i1][0];
            tl = t0h*t1l + t1h*t0l + __builtin_fma(t0h, t1h,-th);
            th *= sp.f;
            tl *= sp.f;
            const double l2h = -8.461269294457452e-05, l2l = -5.128070157081402e-15;
            double dx = (l2h*t - ax) - l2l*t, dx2 = dx*dx;
            double p = dx*((ch[0] + dx*ch[1]) + dx2*(ch[2] + dx*ch[3]));
            double rh = th, rl = tl + rh*p;
            rh = fasttwosum(rh, rl, out rl);

            double ph = rh, pl = rl;
            double qh = rh, ql = rl, qd;
            qh = fasttwosum(1, qh, out qd); ql += qd;

            double rqh = 1/qh, rql = (ql*rqh + __builtin_fma(rqh,qh,-1))*-rqh;
            ph = muldd_acc(ph,pl, rqh,rql, out pl);

            /* This branch was tested exhaustively with/without fma contraction.
               During this search, a failure was found with the original error
               bound (e = rh*2.168404344971009e-19) and x=+/-3.2505238162870107 (rndu, no fma
               contraction). Another failure was found with x=+/-3.2557698112409716
               and e = rh*2.270048298641525e-19 (rndu, no fma contraction). */
            double e = rh*2.278518628114068e-19;
            rh = fasttwosub(0.5, ph, out rl); rl -= pl;
            rh *= __builtin_copysign(2, x);
            rl *= __builtin_copysign(2, x);
            double lb = rh + (rl - e), ub = rh + (rl + e);
            if(lb == ub) return lb;
          } // endif |x| ~< 3.683
          else { // 3.683 ~< x < 19.061547465398498
            const double l2 = -8.461269293944645e-05;
            double dx = __builtin_fma(l2, t, -ax), dx2 = dx*dx;
            double p = dx*((ch[0] + dx*ch[1]) + dx2*(ch[2] + dx*ch[3]));
            double rh = th*sp.f;
            rh += (p + ((2*3.2959746043559335e-17)*ax))*rh;
            /* This branch was tested exhaustively with/without fma contraction.
               During this search, the largest 9-bit value of e for which it fails was
               found to be e = rh*1.7555401576885288e-15 with x=4.153087115491768
               (rndu, with/without fma contraction). Thus the bound below can be
               reduced to rh*1.7590096046404824e-15.0 */
            double e = rh*1.887379141862766e-15;
            rh = (2*rh)/(1 + rh);
            double one = __builtin_copysign(1,x);
            rh = __builtin_copysign(rh, x);
            double lb = one - (rh + e), ub = one - (rh - e);
            if(lb == ub) return lb;

            double t0l = t0[i0][0], t1l = t1[i1][0];
            tl = t0h*t1l + t1h*t0l + __builtin_fma(t0h, t1h,-th);
            th *= sp.f;
            tl *= sp.f;
          }
          double rl2, rh2 = as_exp_accurate(-2*ax, t, th, tl, out rl2); // the C's rl, rh, qd, qh, ql, rqh, rql, pl, ph and res: C# forbids their names in the blocks above
          double qd2, qh2 = fasttwosum(1, rh2, out qd2), ql2 = rl2 + qd2;
          qh2 = fasttwosum(qh2, ql2, out ql2);
          double rqh2 = 1/qh2, rql2 = (ql2*rqh2 + __builtin_fma(rqh2,qh2,-1))*-rqh2;
          double pl2, ph2 = muldd_acc(rh2,rl2, rqh2,rql2, out pl2);
          rh2 = fasttwosub(0.5, ph2, out rl2); rl2 -= pl2;
          rh2 = fasttwosum(rh2, rl2, out rl2);
          double res2 = __builtin_copysign(2,x)*rh2 + __builtin_copysign(2,x)*rl2;
          b64u64_u lu = new() { f = rl2};
          if((((lu.u+32)&(~0UL>>12))<65)) return as_tanh_database(x, res2);
          return res2;
        }
    }
}
