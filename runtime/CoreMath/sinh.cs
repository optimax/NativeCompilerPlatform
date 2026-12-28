// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/sinh/sinh.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly rounded hyperbolic sine for binary64 values.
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

    public static unsafe class CoreMathSinh
    {
        /* The correctness of this code is proven in this document:
           The CORE-MATH sinh is correctly rounded,
           Guillaume Melquiond and Paul Zimmermann,
           https://core-math.gitlabpages.inria.fr/sinh.pdf, March 2026 */

        static double fasttwosum(double x, double y, out double e){
          double s = x + y, z = s - x;
          e = y - z;
          return s;
        }

        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double h = xh*ch;
          l = __builtin_fma(xh,ch, -h) + xh*cl + xl*ch;
          return h;
        }

        static double mulddd(double xh, double xl, double ch, out double l){
          double h = xh*ch;
          l = __builtin_fma(xh,ch, -h) + xl*ch;
          return h;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, ref double l){
          int i = n-1;
          double ch, cl, e;
          ch = fasttwosum (c[i][0], l, out cl);
          cl += c[i][1];
          while(--i>=0){
            ch = muldd(xh, xl, ch, cl, out cl);
            ch = fasttwosum(c[i][0], ch, out e);
            cl = (cl + c[i][1]) + e;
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
          fh = muldd(dxh,dxl,fh,fl,out fl);
          fh = muldd(th,tl,fh,fl,out fl);
          double zh = th + fh, zl = (th-zh) + fh;
          double uh = zh + tl, ul = ((zh-uh) + tl) + zl;
          double vh = uh + fl, vl = ((uh-vh) + fl) + ul;
          l = vl;
          return vh;
        }

        static double  as_sinh_zero(double x){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\u3FC5\u552F\u5555\u5555\u3C65\u1111\u1111\u1111\u3F81\uF00D\u115C\u1111\u3C01\uA01A\u1A01\u01A0\u3F2A\uB85C\uC925\u0011\u3B6A\uC734\uA556\u1DE3\u3EC7\u2BCD\u3553\u4E28\uBB6B\u4482\u67F5\uE645\u3E5A\uAB79\u17A6\uEFCF\uBAED"), 2); /* double ch[][2]: 10 values */
          double x2 = x*x , x2l = __builtin_fma(x, x,-x2);
          double y2 = x2 * (1.6059043837926057e-10 + x2 * (7.647161643548583e-13 + x2 * 2.8135131492069468e-15));
          double y1 = polydd(x2, x2l, 5, ch, ref y2);
          y1 = mulddd(y1, y2, x, out y2);
          y1 = muldd(y1, y2, x2, x2l, out y2);
          double y0 = fasttwosum(x, y1, out y1);
          y1 = fasttwosum(y1, y2, out y2);
          b64u64_u t = new() { f = y1};
          if(((t.u&(~0UL>>12)) == 0)){
            b64u64_u w = new() { f = y2};
            if(((w.u^t.u)>>63) != 0)
              t.u--;
            else
              t.u++;
            y1 = t.f;
          }
          return y0 + y1;
        }

        static double as_sinh_database(double x, double f){
          DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\uD8F6\u3E1A\u6430\u3FD3\u9DDA\u0C77\uB07E\u3FD3\u0000\u0000\uC000\uB95B\u23B9\u234F\u169F\u3FD4\u8F99\u3B35\u6B7B\u3FD4\u0000\u0000\u0000\uBC70\u9226\u75D4\u16CC\u3FD6\u1C1E\u068C\u87BD\u3FD6\u0000\u0000\u0000\u390A\uE7D2\u3250\uE377\u3FDA\uC9CC\u479F\uAFC3\u3FDB\u0000\u0000\u0000\uB960\u5C95\u9191\u7EFA\u3FDB\uB483\u9F17\u5986\u3FDC\u0000\u0000\u0000\uB970\uAB53\u9861\u6803\u3FDD\u01E1\u6ABB\u73B4\u3FDE\u0000\u0000\u0000\uB922\u8C09\u6EB8\u90F1\u3FDE\u60B7\uA377\uBDD4\u3FDF\u0000\u0000\u8000\uB93F\u47D1\uE4DD\u3FC7\u3FEA\u42F0\uEBF5\u4B21\u3FED\u0000\u0000\u0000\u394E\u6091\u49A9\uA3B6\u3FEA\uE930\u5ED1\uD32C\u3FED\u0000\u0000\uA000\u3958\uB62E\u6341\u1387\u3FEC\u170C\uF1C8\uD1D7\u3FEF\u0000\u0000\u2000\u3967\u914A\uB178\uF5D3\u3FF2\u2406\u6FFD\uB851\u3FF7\u0000\u0000\u8000\uB972\uCBC2\u2B81\uFFC1\u3FF3\u1AF3\u413A\uA0FF\u3FF9\u0000\u0000\u0000\u394C\u0782\uDFF0\u4F65\u3FF4\u7609\uC322\u38A3\u3FFA\u0000\u0000\u0000\uB980\u1A14\u3C59\u346E\u3FF7\uB855\uFA77\u1E9C\u4000\u0000\u0000\u0000\u3990\u1415\u73F4\u6E2C\u3FFB\u0B4B\u7B3F\u7E37\u4005\u0000\u0000\u0000\uB990\u507D\u9D4E\uC505\u3FFD\u5256\u60ED\u168C\u4009\u0000\u0000\u6000\u397C\u78C7\u1E83\u737F\u3FFF\u40FB\uF94F\uFFD3\u400B\u0000\u0000\u4000\u397A\u9982\u4032\u3596\u4003\u85BE\uF3F9\uE40D\u4015\u0000\u0000\u7000\u3999\uAC35\uF5AD\u8A4F\u4005\u5BDD\u2866\u6719\u401D\u0000\u0000\u0000\u3990\u5288\u6D05\uC0A2\u4008\u1918\u06A2\u056B\u4026\u0000\u0000\uE000\uB99B\u5F52\uD0C9\uC3C2\u400B\uA978\u7383\u0FEF\u4030\u0000\u0000\u1000\u39B6\u1E90\uEBB5\uA19A\u4020\uCD25\u69C4\uEE8F\u409F\u0000\u0000\u8000\u3A04\u4227\u6173\uEB8F\u4023\u4E26\uF45E\uAB1C\u40C4\u0000\u0000\u0000\u3A50\uABE7\u752E\u3A81\u4024\uECFA\u4845\u1D36\u40C8\u0000\u0000\u0000\uBA50\uBB69\uCD53\u6369\u4031\u1C90\uC02B\uFBC6\u4170\u0000\u0000\u0000\uBAE9\u51E2\uEA8B\u0E29\u4032\u8ABC\uBBA2\u8B8A\u4180\u0000\u0000\uB000\u3B09\uBE82\u27AF\u2A5C\u4039\u7253\u9A24\uC81F\u4223\u0000\u0000\u0000\u3BC0\u13D7\u11B5\u1E4F\u403A\u2185\u6C2E\uA65B\u4239\u0000\u0000\uC000\uBB9B\u6171\uCF16\u089F\u403C\u7569\uE0E3\uC452\u4265\u0000\u0000\u0000\u3BA4\u0BE5\u8B3A\u42A9\u403E\uF8AA\u8CA4\u3876\u4299\u0000\u0000\uD000\u3C16\uCBB8\u2248\u4DB5\u4040\u9523\u7234\u7940\u42D0\u0000\u0000\uE800\u3C60\uB97E\u21EE\u1BC0\u4042\u70FB\u64A1\u0650\u4323\u0000\u0000\u8800\u3CB0\u7110\uD3BB\u9FC4\u4043\uB95E\u0733\uA4E9\u4368\u0000\u0000\uE000\u3CD6\u96C9\uD86E\uC895\u4043\u2A60\u3788\uF338\u4370\u0000\u0000\u8000\uBCE2\uF06F\u1BFC\u07E7\u404E\u344F\u412C\u1EC4\u4549\u0000\u0000\u0000\u3E70\u35C9\uC4B4\u7216\u404F\uE65A\uBE23\u97E7\u458A\u0000\u0000\u0000\uBF00\uC0D7\u604C\u474C\u4056\u09BD\u5AD0\uA8F6\u47E7\u0000\u0000\u8000\uC130\u3E9D\uE15E\uA60E\u4057\uF53F\uC3BB\u2E4D\u4866\u0000\u0000\u0000\u41CB\u4198\u9335\uF0DA\u4061\uC74C\uB73F\uBD73\u4CD0\u0000\u0000\u9000\u4655\u663A\uFEA7\u4CD1\u4065\u4618\u0D35\u9081\u4F3C\u0000\u0000\u0000\u4862\uE976\u78D5\u56C6\u4065\uF9B3\uC4E7\u7E7A\u4F43\u0000\u0000\u2000\u48C0\u8A9A\u34B1\u945E\u4067\u8C9B\u936A\uB0E4\u50E1\u0000\u0000\uA000\uCA5F\uF0B0\u5E6A\uDA9E\u4072\uD6F6\uE867\u7D6F\u5B12\u0000\u0000\uA000\u5480\u31D5\uA013\u4CEB\u4075\uEF3E\u85B5\uA867\u5E99\u0000\u0000\u2000\uD812\u8A14\u4323\uE7B6\u4079\u2978\uFE65\u5DA7\u653F\u0000\u0000\u0000\u5EC0\u53E4\uC1B7\u7206\u407C\u8CAD\uE0B6\u670D\u68E8\u0000\u0000\u8000\uE237\uC971\uEBA7\u6479\u407D\u29B6\u6136\u2A88\u6A46\u0000\u0000\u0000\uE374\uC1C8\u4D4A\uB991\u407E\uDCE8\uFF65\uB67E\u6C32\u0000\u0000\u2000\uE5A0\u09F5\uAF1B\uBC04\u4080\u2985\u7C90\uB1D9\u7027\u0000\u0000\u6000\u6995\u8C8B\uA46D\u6EE1\u4082\uF4A7\u477D\uBE20\u750F\u0000\u0000\u5000\uEE85\u72AC\u881F\uA869\u4084\uD1F9\u40A3\uEA75\u7B79\u0000\u0000\uD000\uF4F2"), 3); /* double db[][3]: 153 values */
          int a = 0, b = 51 - 1, /* the C's sizeof(db)/sizeof(db[0]) */ m = (a + b)/2;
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
        public static double cr_sinh(double x){
          /*
            The function sinh(x) is approximated by a minimax polynomial for
            |x|<0.25.0 For other arguments the identity
            sinh(x)=(exp(|x|)-exp(-|x|))/2*copysign(1,x) is used. For |x|<5
            both exp(|x|) and exp(-|x|) are calculated with slightly higher precision
            than double. For 5<|x|<36.736801 the exp(-|x|) term is small and is
            calculated with double precision but exp(|x|) is calculated with
            higher than double precision. For 36.736801<|x|<710.47586
            exp(-|x|) becomes too small and only exp(|x|) is calculated,
            yielding an accuracy of 106 bits.
           */
          DoubleRows t0 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u085E\u535B\u9083\uBC71\u8061\u3E77\u2C9A\u3FF0\uB466\uA475\u73E2\u3C8D\u8574\uD315\u59B0\u3FF0\u8500\u4BB2\u86BE\u3C61\u9BC8\u1875\u8745\u3FF0\u610A\u4ADC\uA62E\u3C98\u890F\u6CF9\uB558\u3FF0\u7B52\u27C5\u3A17\u3C40\uD1A2\u32D3\uE3EC\u3FF0\u9B3A\u3944\uC510\uBC96\u5B51\uD012\u1301\u3FF1\u369E\u9AF1\u2FBF\uBC93\u2DE0\uAEA9\u429A\u3FF1\u8A76\uB9D7\u9041\uBC81\u517B\u3C7D\u72B8\u3FF1\u68E4\u7B49\u5B4C\u3C8E\uCB75\uEB6F\uA35B\u3FF1\u643C\u00A2\u016E\u3C9E\uB9AA\u3168\uD487\u3FF1\u8494\u814A\uC775\u3C8D\u8CD6\u8862\u063B\u3FF2\u0572\uB6C7\uB07E\u3C99\u6238\u6E75\u387A\u3FF2\uE9DA\u9940\uBD33\u3C82\u7CDD\u65E2\u6B45\u3FF2\u1256\uAFAD\u12E8\u3C86\uDEE1\uF51F\u9E9D\u3FF2\u41D4\u54DB\u0247\u3C90\u030B\uA6E4\uD285\u3FF2\u82E4\uD231\uF46A\u3C86\uB715\u0A31\u06FE\u3FF3\u59A6\u8436\u2721\u3C93\u16FF\uB264\u3C08\u3FF3\uEAE2\uBF42\u3AEA\uBC96\uA9CB\u373A\u71A7\u3FF3\uF5E2\uD661\uE436\uBC75\u9FF7\u34E5\uA7DB\u3FF3\u9EBC\u11F0\uDA09\u3C8A\u3422\u4C12\uDEA6\u3FF3\u9278\u1C30\uF369\uBC5E\u2E2A\u21F7\u160A\u3FF4\u80D0\u04EF\u9B7A\u3C48\u892D\u6061\u4E08\u3FF4\u62F0\uB690\uC1A3\u3C73\u3CD0\uB5C1\u86A2\u3FF4\u42E2\uAFEC\u4397\u3C7D\u2A27\uD536\uBFDA\u3FF4\u57E4\uD259\uB309\uBC94\u2CA7\u769D\uF9B2\u3FF4\u3CAC\u1DB1\u7ABE\uBC80\u4F82\u569D\u342B\u3FF5\u93AC\u011D\uBB2C\u3C99\u27DA\u36B5\u6F47\u3FF5\u47AC\u0546\u324C\u3C96\u5429\uDD48\uAB07\u3FF5\uE65E\u3080\uA6F9\u3C9B\u2148\u15AD\uE76F\u3FF5\uB496\u7E40\u83C1\uBC93\u5585\uB03A\u247E\u3FF6\u1C34\u8759\uB609\uBC9B\u2225\u8255\u6238\u3FF6\u6456\u13B2\uDD34\uBC9B\u3BCD\u667F\uA09E\u3FF6\u88AA\u683C\uBE3A\uBC6B\u1A2F\u3C65\uDFB2\u3FF6\u7A9A\u8688\u6E47\uBC81\u5F74\uE8EC\u1F75\u3FF7\u6DD4\u5731\u2459\uBC90\u67C9\u5642\u5FEB\u3FF7\u9930\uEE04\u1577\uBC84\u0187\u73EB\uA114\u3FF7\u797E\uBA15\u5D02\u3C70\u4E62\u36CF\uE2F3\u3FF7\u32D8\uD415\u4C1D\uBC9D\uCE13\u994C\u2589\u3FF8\uF6BA\u9BD4\uC6F8\uBC9F\u92ED\u9B44\u68D9\u3FF8\u4B26\u5686\uE9F1\u3C96\uA0DB\u422A\uACE5\u3FF8\u976C\uA2E3\uCC13\u3C85\u7736\u9915\uF1AE\u3FF8\u7EBC\u81B5\u5FC7\uBC67\uC5E5\uB0CD\u3737\u3FF9\u85D0\u7C1B\u185B\uBC9D\u4E50\u9FDE\u7D82\u3FF9\uF2BE\uB071\u7C46\u3C7C\uF090\u82A3\uC491\u3FF9\uD532\u5D1C\u5949\uBC93\uE565\u7B5D\u0C66\u3FFA\u41E2\uDB8D\u2F6E\uBC9D\u255D\uB23E\u5503\u3FFA\uFD32\u0EF7\uFAC9\u3C90\uFDBF\u5579\u9E6B\u3FFA\uCC82\u345D\uA1CD\u3C97\uD3AD\u995A\uE89F\u3FFA\uD708\u3084\u805E\uBC62\u15FB\uB84F\u33A2\u3FFB\uAC3A\u7E54\u584F\uBC75\u5E47\uF2FB\u7F76\u3FFB\u9E84\u7A2D\u3DD0\u3C82\uC1D2\u904B\uCC1E\u3FFB\u48DE\u8950\u1065\u3C81\u529C\uDD85\u199B\u3FFC\u3CAC\uFF48\u884D\u3C92\uD14B\u2E57\u67F1\u3FFC\u49DC\uD1E9\u03CB\u3C75\u9069\uDCEF\uB720\u3FFC\u7A9C\u4379\uBC37\uBC9C\u897C\u4A07\u072D\u3FFD\u3706\uD75B\uED02\u3C82\uA487\uDCFB\u5818\u3FFD\uB532\u696D\u2300\u3C9C\u3285\u03DB\uA9E6\u3FFD\u4B5C\u4F18\uA5CD\uBC91\u9B5F\u337B\uFC97\u3FFD\uCC90\u80A9\u9E89\u3C83\u3FF6\uE78B\u502E\u3FFE\u2894\u179C\u9C23\uBC9E\u90DA\uA2A4\uA4AF\u3FFE\uB6B0\u86A4\uC7F4\u3C9D\u5A27\uEE61\uFA1B\u3FFE\uA18A\u2DD8\uD3E1\u3C99\u4540\u5B6E\u5076\u3FFF\u931E\uF3A5\u4853\u3C87\u90D8\u819E\uA7C1\u3FFF"), 2); /* double t0[][2]: 128 values */
          DoubleRows t1 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\uC72A\u8C59\uE8E3\u3C9A\uFDC7\u75EF\u00B1\u3FF0\uA8F4\uD58E\uB5D0\uBC57\u4052\uF390\u0162\u3FF0\u6A8E\uB6B1\u115C\u3C94\u1CE6\u78E1\u0214\u3FF0\uBB2E\uF201\u7C96\uBC8D\uE8CF\u05E2\u02C6\u3FF0\u5EA0\uD4C3\u4711\u3C98\uF959\u9A95\u0377\u3FF0\u3778\u4524\u4842\uBC80\uA3D8\u36FA\u0429\u3FF0\u25FA\uDA20\uB237\uBC94\u3DA0\uDB11\u04DA\u3FF0\uB30E\u62D6\uE00E\uBC75\u1C0A\u86DA\u058C\u3FF0\u9480\uEDBB\u1D6C\u3C9A\u9473\u3A55\u063E\u3FF0\u0142\u97A0\uACF1\uBC94\uFC3D\uF583\u06EF\u3FF0\u91A6\uA423\uAF2E\uBC6E\uA8CA\uB865\u07A1\u3FF0\u5F76\u9083\uA93F\u3C7D\uEF83\u82FA\u0853\u3FF0\u093C\u84AB\uA790\uBC86\u25D4\u5544\u0905\u3FF0\uE8F8\uF8FB\u6364\u3C98\uA12B\u2F41\u09B7\u3FF0\u110E\u14E3\u2E8E\uBC88\uB6FD\u10F3\u0A69\u3FF0\u9F72\uA760\uF6B2\uBC84\uBCBF\uFA5A\u0B1A\u3FF0\uF71A\u8EA8\u1A25\uBC7E\u07EC\uEB77\u0BCC\u3FF0\u26F2\uA5BC\u362C\u3C74\uEE02\uE448\u0C7E\u3FF0\u9D02\u6C91\u95A5\u3C90\uC483\uE4D0\u0D30\u3FF0\uA646\u4E81\u06AC\uBC64\uE0F5\uED0E\u0DE2\u3FF0\u7E08\u0276\u5A69\u3C9B\u98E0\uFD03\u0E94\u3FF0\u9320\u6085\u1B20\uBC99\u41D3\u14AF\u0F47\u3FF0\u2306\u8AB2\u2706\u3C84\u315C\u3412\u0FF9\u3FF0\u4E08\u6052\u1D06\u3C9C\uBD11\u5B2C\u10AB\u3FF0\u4BE8\uB320\u7BDF\uBC9E\u3A8B\u89FF\u115D\u3FF0\uBBC6\u8B9C\u43AA\u3C88\uFF63\uC089\u120F\u3FF0\uDAE8\uEE7E\u4104\uBC73\u613B\uFECD\u12C1\u3FF0\u6892\uB617\uB6AE\uBC72\uB5B5\u44C9\u1374\u3FF0\u1BB2\u3B8A\u8CD3\u3C7A\u5278\u927F\u1426\u3FF0\uA99A\u8E5D\uEDC0\u3C72\u8D2F\uE7EE\u14D8\u3FF0\u0C72\uDC7E\u7BA2\u3C85\uBB88\u4517\u158B\u3FF0\uCDB8\u9AB8\u6129\u3C9B\u3335\uA9FB\u163D\u3FF0\u5F44\u902C\u0565\uBC99\u49ED\u1699\u16F0\u3FF0\u2D54\u1C5C\u0FC4\u3C87\u5567\u8AF2\u17A2\u3FF0\uD76C\uE145\uB9A6\u3C94\uAB62\u0706\u1855\u3FF0\u2BFA\uF514\u08EF\uBC70\uA19F\u8AD6\u1907\u3FF0\uC7DE\uF033\u7669\uBC97\u8DE2\u1662\u19BA\u3FF0\uAD0A\u8EEE\u9BB7\uBC90\uC5F3\uA9AA\u1A6C\u3FF0\uECE6\u1477\u7123\u3C93\u9F9E\u44AF\u1B1F\u3FF0\uEB5A\u6621\uE762\u3C75\u70B4\uE771\u1BD1\u3FF0\u28A4\u1008\uC72B\uBC9B\u8F08\u91F0\u1C84\u3FF0\u8BBE\uBBAB\uE39C\uBC6C\u5070\u442D\u1D37\u3FF0\uA2E2\u709D\u6996\u3C81\u0AC8\uFE28\u1DE9\u3FF0\uF536\u239B\u11F5\uBC8C\u13EF\uBFE1\u1E9C\u3FF0\uC6B4\uB5ED\u1D4E\u3C8E\uC1C6\u8958\u1F4F\u3FF0\uE3F0\u946E\uFB99\uBC9A\u6A35\u5A8F\u2002\u3FF0\u8A32\u8A14\uF06D\uBC98\u6324\u3385\u20B5\u3FF0\u4EB6\u0FC5\uBF31\uBC82\u0281\u143B\u2168\u3FF0\u4176\u35EB\u95A0\uBC9C\u9E3E\uFCB0\u221A\u3FF0\u834C\u3E46\u9179\uBC94\u8C4F\uECE6\u22CD\u3FF0\u9090\uD9C4\uE8D0\uBC73\u22AD\uE4DD\u2380\u3FF0\u8AA4\u1627\u14AA\uBC93\uB755\uE494\u2433\u3FF0\u9650\u888E\u8DAF\u3C84\uA046\uEC0D\u24E6\u3FF0\u21F4\u0468\u6DC8\u3C85\u3385\uFB48\u2599\u3FF0\u9D46\u356B\u5B42\u3C94\uC719\u1244\u264D\u3FF0\u1D7E\u51B6\u82EF\uBC70\uB10E\u3103\u2700\u3FF0\u0A34\uD092\u106E\u3C72\u4772\u5785\u27B3\u3FF0\u5D0E\u26EA\uD4CF\uBC9F\uE059\u85C9\u2866\u3FF0\u8084\u75E7\u9F87\uBC90\uD1D8\uBBD1\u2919\u3FF0\uCA28\uA902\u4CBB\u3C56\u720A\uF99D\u29CC\u3FF0\uD206\uF231\u383E\u3C94\u170D\u3F2D\u2A80\u3FF0\u3A46\u505B\uA47A\u3C94\u1703\u8C81\u2B33\u3FF0\u4680\u0223\u4712\u3C9E\uC811\uE199\u2BE6\u3FF0"), 2); /* double t1[][2]: 128 values */

          const double s = 5909.278887481194;
          // 100663296.5 = 100663296.0 + 0.5: round integer part of ax*s to nearest
          double ax = __builtin_fabs(x), v0 = __builtin_fma(ax, s, 100663296.5);
          b64u64_u jt = new() { f = v0};
          b64u64_u v = new() { f = v0};
          ulong tt = ~(ulong)((1<<26)-1L);
          v.u &= tt;
          double t = v.f - 100663296.0;
          b64u64_u ix = new() { f = ax};
          ulong aix = ix.u;
          if((aix<0x3fd0000000000000UL)){ // |x| < 0.25
            if((aix<0x3e57137449123ef7UL)) {
              // |x| < x0 = 2.1491193328908213e-08
              /* We have underflow exactly when 0 < |x| < 2^-1022:
                 for RNDU, sinh(2^-1022-2^-1074) would round to 2^-1022-2^-1075
                 with unbounded exponent range */
              return __builtin_fma(x,2.7755575615628914e-17,x);
            }
            /* With p = c[0]*x^3 + c[1]*x^5 + c[2]*x^7 + c[3]*x^9 + c[4]*x^11,
               q = x + p is a minimax approximation of sinh(x) on [x0,1/4] such that
               |q - sinh(x)|/x^3 < 2^-56.584 */
            DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\u3FC5\u151E\u1111\u1111\u3F81\uC767\u19D0\u01A0\u3F2A\u6E11\u44A9\u1DE4\u3EC7\u2420\u5375\uE846\u3E5A")); /* double c[]: 5 values */
            double x2 = x*x, x3 = x2*x, x4 = x2*x2,
              p = x3*((c[0] + x2*c[1]) + x4*((c[2] + x2*c[3]) + x4*c[4]));
            // fails with e = x3*1.457167719820518e-16 and x=0.00564227702976803 (rndz, no fma)
            double e = x3*1.942890293094024e-16, lb = x + (p - e), ub = x + (p + e);
            if(lb == ub) return lb;
            return as_sinh_zero(x);
          }
          if((aix>0x408633ce8fb9f87dUL)){ // |x| >~ 710.47586
            if(aix>=0x7ff0000000000000UL) return x + x; // nan Inf
            return __builtin_copysign(8.98846567431158e+307, x)*2.0;
          }
          // now 0.25 <= |x| < 710.47586
          // this branch was checked exhaustively with/without FMA
          long il = (long)(((ulong)jt.u<<14)>>40), jl = -il;
          long i1 = il&0x3f, i0 = (il>>6)&0x3f, ie = il>>12;
          long j1 = jl&0x3f, j0 = (jl>>6)&0x3f, je = jl>>12;
          b64u64_u sp = new() { u = (ulong)(1022 + ie)<<52},
                   sm = new() { u = (ulong)(1022 + je)<<52};
          double t0h = t0[i0][1], t0l = t0[i0][0];
          double t1h = t1[i1][1], t1l = t1[i1][0];
          double th = t0h*t1h, tl = t0h*t1l + t1h*t0l + __builtin_fma(t0h,t1h,-th);
          const double l2h = 0.00016922538588914904, l2l = 1.0256140314162804e-14;
          double dx = (ax - l2h*t) + l2l*t, dx2 = dx*dx, mx = -dx;
          DoubleTable ch = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FE0\uAAAE\u55AA\u5555\u3FC5\u98C0\u551C\u5555\u3FA5")); /* double ch[]: 4 values */
          double pp = dx*((ch[0] + dx*ch[1]) + dx2*(ch[2] + dx*ch[3]));
          double rh, rl;
          if((aix>0x4014000000000000UL)){ // |x| > 5
            if((aix>0x40425e4f7b2737faUL)){ // |x| >~ 36.736801
              sp.u = (ulong)((1021 + ie)<<52);
              rh = th;
              rl = tl + th*pp;
              rh *= __builtin_copysign(1, x);
              rl *= __builtin_copysign(1, x);
              double e0 = 1.2001398071409368e-19*th, lb0 = rh + (rl - e0), ub0 = rh + (rl + e0); // the C's e, lb and ub
              if(lb0 == ub0) return (lb0*sp.f)*2;

              th = as_exp_accurate(ax, t, th, tl, out tl);
              th = fasttwosum(th, tl, out tl);
              th *= __builtin_copysign(1, x);
              tl *= __builtin_copysign(1, x);
              // b64u64_u uh = new() { f = th};
              b64u64_u ul0 = new() { f = tl}; // the C's ul and ml
              // long eh = (uh.u>>52)&0x7ff, el = (ul.u>>52)&0x7ff;
              long ml0 = (long)((ul0.u + 8)&(~0UL>>12));
              th += tl;
              th *= 2;
              th *= sp.f;
              // if(ml<=16 || eh-el>103) return as_sinh_database(x, th);
              // when ml<=16 is false, we never have eh-el>103
              if (ml0<=16) return as_sinh_database(x, th);
              return th;
            }
            // now 5 < |x| < 36.736801
            double q0h = t0[j0][1], q1h = t1[j1][1], qh = q0h*q1h;
            th *= sp.f;
            tl *= sp.f;
            qh *= sm.f;
            double pm = mx*((ch[0] + mx*ch[1]) + dx2*(ch[2] + mx*ch[3]));
            double em = qh + qh*pm;
            rh = th;
            rl = (tl - em) + th*pp;

            rh *= __builtin_copysign(1, x);
            rl *= __builtin_copysign(1, x);
            // fails with e = 1.2099336255935646e-19*rh and x=5.1475824074735135 (rndz, no fma)
            double e = 1.2202568396382264e-19*rh, lb = rh + (rl - e), ub = rh + (rl + e);
            if(lb == ub) return lb;

            th = as_exp_accurate( ax, t, th, tl, out tl);
            if((aix>0x403f666666666666UL)){ // |x| > 31.4
              rh = th - qh; rl = ((th - rh) - qh) + tl;
            } else { // 5 < |x| <= 31.4
              qh = q0h*q1h;
              double q0l = t0[j0][0], q1l = t1[j1][0];
              double ql = q0h*q1l + q1h*q0l + __builtin_fma(q0h,q1h,-qh);
              qh *= sm.f;
              ql *= sm.f;
              qh = as_exp_accurate(-ax,-t, qh, ql, out ql);
              rh = th - qh; rl = (((th - rh) - qh) - ql) + tl;
            }
          } else { // 0.25 <= |x| <= 5
            double q0h = t0[j0][1], q0l = t0[j0][0];
            double q1h = t1[j1][1], q1l = t1[j1][0];
            double qh = q0h*q1h, ql = q0h*q1l + q1h*q0l + __builtin_fma(q0h,q1h,-qh);
            th *= sp.f;
            tl *= sp.f;
            qh *= sm.f;
            ql *= sm.f;
            double pm = mx*((ch[0] + mx*ch[1]) + dx2*(ch[2] + mx*ch[3]));
            double fph = th, fpl = tl + th*pp;
            double fmh = qh, fml = ql + qh*pm;

            rh = fph - fmh;
            rl = ((fph - rh) - fmh) - fml + fpl;
            rh *= __builtin_copysign(1, x);
            rl *= __builtin_copysign(1, x);
            double e = 3.800001559619605e-19*rh, lb = rh + (rl - e), ub = rh + (rl + e);
            if(lb == ub) return lb;
            th = as_exp_accurate( ax, t, th, tl, out tl);
            qh = as_exp_accurate(-ax,-t, qh, ql, out ql);
            rh = th - qh;
            rl = ((th-rh)-qh) - ql + tl;
          }
          rh = fasttwosum(rh, rl, out rl);
          // b64u64_u uh = new() { f = rh};
          b64u64_u ul = new() { f = rl};
          // long eh = (uh.u>>52)&0x7ff, el = (ul.u>>52)&0x7ff;
          long ml = (long)((ul.u + 8)&(~0UL>>12));
          rh *= __builtin_copysign(1, x);
          rl *= __builtin_copysign(1, x);
          rh += rl;
          // fails with ml<=14 and ul.u + 7 above with x=0.8773838938338423 and rndz
          // if((ml<=16 || eh-el>103)) return as_sinh_database(x, rh);
          // when ml<=16 is false, we never have eh-el>103
          if((ml<=16)) return as_sinh_database(x, rh);
          return rh;
        }
    }
}
