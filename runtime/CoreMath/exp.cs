// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/exp/exp.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly rounded exponential function for binary64 values.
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

    public static unsafe class CoreMathExp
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
          l = (ch*xl + cl*xh) + __builtin_fma(ch, xh, -ahhh);
          return ahhh;
        }

        /* This routine implements Algorithm 4 from
           "Extended-Precision FMA under Parameterized Double-Word Overlap:
           Tight Error Bounds and Examples by Claude-Pierre Jeannerod, Mioara Joldes,
           Nicolas Louvet, Jean-Michel Muller, published in the proceedings of
           Arith 2026, https://inria.hal.science/hal-05517451.0

           The original algorithm is however slower when there is no FMA in hardware.
           Here are some timings of perf.sh with the fast path disabled on a
           AMD EPYC 7282 with gcc 15.3.0.0

           With FMA contraction:    68.7 cycles -> 55.7 cycles
           Without FMA contraction: 129.6 cycles -> 192.2 cycles

           To mitigate this slowdown, with respect to the original Algorithm,
           we replaced g = __builtin_fma (ah, bl, f) below by g = ah * bl + f,
           and l = __builtin_fma (al, bh, g) by l = al * bh + g. If an FMA is
           available in hardware, g = ah * bl + f is compiled using an FMA;
           otherwise, it is compiled as a multiplication and an addition.
           This yields:

           With FMA contraction:    68.7 cycles -> 55.7 cycles
           Without FMA contraction: 129.6 cycles -> 130.6 cycles
        */
        static double
        FastFMA_DW (double ah, double al, double bh, double bl, double ch, double cl, out double l)
        {
          double dh = __builtin_fma (ah, bh, ch);
          double t = ch - dh;
          double e = __builtin_fma (ah, bh, t);
          double f = e + cl;
          // double g = __builtin_fma (ah, bl, f); // original algorithm
          double g = ah * bl + f;
          // l = __builtin_fma (al, bh, g); // original algorithm
          l = al * bh + g;
          // *l is dl in the paper
          return dh;
        }

        static double opolydd(double xh, double xl, int n, DoubleRows c, out double l){
          int i = n-1;
          double ch = c[i][0], cl = c[i][1];
          while(--i>=0)
            ch = FastFMA_DW (xh, xl, ch, cl, c[i][0], c[i][1], out cl);
          l = cl;
          return ch;
        }

        static double as_ldexp(double x, long i){
        // PP? #if defined(__clang__)
        // PP? #else (the #if above was taken)
            b64u64_u ix = new() { f = x};
            ix.u += (ulong)i<<52;
            return ix.f;
        }

        // sets the exponent of a binary64 number to 0 (subnormal range)
        static double as_todenormal(double x){
        // PP? #if defined(__clang__)
        // PP? #else (the #if above was taken)
            b64u64_u ix = new() { f = x};
            ix.u &= ~(ulong)0>>12;
            // (the C raises the underflow exception here, which .NET does not have)
            return ix.f;
        }

        /* list of exceptional cases for which the accurate path does not yield
           the correctly-rounded value for at least one rounding mode.
           This list is sorted by increasing first values.
           Warning: the values will be multiplied by 2^ie afterwards. */
        static DoubleRows db => new DoubleRows(Intrinsics.ConstantData("\uA04C\u06F3\uF80E\uC038\uB498\uFA92\u80AA\u3FFF\u88ED\u5B7E\u9159\uB951\u1991\uFEE5\uAF3A\uC01D\u8D70\u40F7\u9C62\u3FF3\uBF10\u3833\uB74A\uB962\u3B83\uE6E0\u7E05\uBFD0\u6F1C\u03B3\uBB0D\u3FF8\uFFFE\uFFFF\uFFFF\u3C9F\uFADA\u3D64\uAF69\uBFBD\u08EB\uAF0A\u7F14\u3FFC\u0195\u4EF7\uAA7E\uB932\u9A8F\u3D74\u8F78\uBFBA\u5C33\uD4DE\uD8AB\u3FFC\uFFFF\uFFFF\uFFFF\u3C9F\uC2C0\u0279\u0A99\uBF94\u3CDC\u44B9\u613A\u3FFF\uFFFD\uFFFF\uFFFF\u3C9F\u80DF\uEFD5\u2FEF\uBF2A\uEABF\u0BB7\uFE5D\u3FFF\u6A44\uA57D\u1905\u3908\uA409\u6B68\u6471\uBF16\u0BFB\uDE6A\uFF4C\u3FFF\uFFFF\uFFFF\uFFFF\uBC9F\u09B5\uE484\u401A\uBE30\uFCA3\uFDF7\uFFFF\u3FEF\uFFFF\uFFFF\uFFFF\u3C8F\u8BA5\u507F\uF171\uBE1F\u7475\uFF00\uFFFF\u3FEF\uFFFF\uFFFF\uFFFF\u3C8F\u3A9C\u704A\u5E60\uBE18\u0CFD\uFF3D\uFFFF\u3FEF\uFFFF\uFFFF\uFFFF\uBC8F\uE1EF\u601A\uBD46\uBE04\u0AE7\uFFAD\uFFFF\u3FEF\uFFFF\uFFFF\uFFFF\uBC8F\u0000\u0000\u0000\u3CA0\u0001\u0000\u0000\u3FF0\uFFFF\uFFFF\uFFFF\uBC9F\u0001\uFFFE\uFFF7\u3DBF\uFFFF\u0001\u0000\u3FF0\uFFFF\uFFFF\uFFFF\u3C9F\u319C\uFFFB\uCD99\u3DD8\u3367\u0006\u0000\u3FF0\uFFFF\uFFFF\uFFFF\uBC9F\uCE07\u3FE6\u13F3\u3E04\u27E7\u0028\u0000\u3FF0\uFFFF\uFFFF\uFFFF\uBC9F\u88F7\u5F83\u8E16\u3E1F\u3859\u007E\u0000\u3FF0\uFFFF\uFFFF\uFFFF\u3C9F\u9EE7\uE316\u82AA\u3EB2\uB8E7\u282A\u0001\u3FF0\uFFFF\uFFFF\uFFFF\uBC9F\uB1EF\u2AA9\u5BA9\u3EBE\uAF77\uE5BA\u0001\u3FF0\uFFFE\uFFFF\uFFFF\u3C9F\uC989\uAF9C\uA4D1\u3F76\u99D7\uDF32\u16B4\u3FF0\uFFFE\uFFFF\uFFFF\u3C9F\u5A7B\uE8DA\uCA7A\u3FFA\uE557\uACD7\u57D4\u3FF5\uFFFF\uFFFF\uFFFF\uBC9F"), 3); /* double db[][3]: 63 values */

        static double 
        as_exp_database (double x, double f)
        {
          int a = 0, b = 21; // the C's sizeof(db)/sizeof(db[0]): db's rows
          // binary search with invariant db[a][0] <= x < db[b][0]
          while (a + 1 < b) {
            int m = (a + b) / 2;
            if (x < db[m][0])
              b = m;
            else
              a = m;
          }
          // we have a+1=b thus db[a][0] <= x < db[a+1][0]
          if (x == db[a][0]) return db[a][1] + db[a][2];
          return f;
        }

        // for 0 <= i < 2^6, t0[i] is a double-double approximation of 2^(i/2^6)
        // some values are slightly modified with respect to the double-double
        // rounding to nearest of 2^(i/2^6) to minimize the number of exceptional cases
        // cf optimize() in exp.sage
        static DoubleRows t0 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\u085C\u535B\u9083\uBC71\u8061\u3E77\u2C9A\u3FF0\uB466\uA475\u73E2\u3C8D\u8574\uD315\u59B0\u3FF0\u84FD\u4BB2\u86BE\u3C61\u9BC8\u1875\u8745\u3FF0\u610B\u4ADC\uA62E\u3C98\u890F\u6CF9\uB558\u3FF0\u7B55\u27C5\u3A17\u3C40\uD1A2\u32D3\uE3EC\u3FF0\u9B3A\u3944\uC510\uBC96\u5B51\uD012\u1301\u3FF1\u369E\u9AF1\u2FBF\uBC93\u2DE0\uAEA9\u429A\u3FF1\u8A76\uB9D7\u9041\uBC81\u517B\u3C7D\u72B8\u3FF1\u68E4\u7B49\u5B4C\u3C8E\uCB75\uEB6F\uA35B\u3FF1\u643C\u00A2\u016E\u3C9E\uB9AA\u3168\uD487\u3FF1\u8496\u814A\uC775\u3C8D\u8CD6\u8862\u063B\u3FF2\u0572\uB6C7\uB07E\u3C99\u6238\u6E75\u387A\u3FF2\uE9DA\u9940\uBD33\u3C82\u7CDD\u65E2\u6B45\u3FF2\u1255\uAFAD\u12E8\u3C86\uDEE1\uF51F\u9E9D\u3FF2\u41D4\u54DB\u0247\u3C90\u030B\uA6E4\uD285\u3FF2\u82E4\uD231\uF46A\u3C86\uB715\u0A31\u06FE\u3FF3\u59A6\u8436\u2721\u3C93\u16FF\uB264\u3C08\u3FF3\uEAE0\uBF42\u3AEA\uBC96\uA9CB\u373A\u71A7\u3FF3\uF5DB\uD661\uE436\uBC75\u9FF7\u34E5\uA7DB\u3FF3\u9EBA\u11F0\uDA09\u3C8A\u3422\u4C12\uDEA6\u3FF3\u9278\u1C30\uF369\uBC5E\u2E2A\u21F7\u160A\u3FF4\u80D0\u04EF\u9B7A\u3C48\u892D\u6061\u4E08\u3FF4\u62F0\uB690\uC1A3\u3C73\u3CD0\uB5C1\u86A2\u3FF4\u42E2\uAFEC\u4397\u3C7D\u2A27\uD536\uBFDA\u3FF4\u57E3\uD259\uB309\uBC94\u2CA7\u769D\uF9B2\u3FF4\u3CAB\u1DB1\u7ABE\uBC80\u4F82\u569D\u342B\u3FF5\u93AC\u011D\uBB2C\u3C99\u27DA\u36B5\u6F47\u3FF5\u47AC\u0546\u324C\u3C96\u5429\uDD48\uAB07\u3FF5\uE65E\u3080\uA6F9\u3C9B\u2148\u15AD\uE76F\u3FF5\uB497\u7E40\u83C1\uBC93\u5585\uB03A\u247E\u3FF6\u1C34\u8759\uB609\uBC9B\u2225\u8255\u6238\u3FF6\u6456\u13B2\uDD34\uBC9B\u3BCD\u667F\uA09E\u3FF6\u88AA\u683C\uBE3A\uBC6B\u1A2F\u3C65\uDFB2\u3FF6\u7A9A\u8688\u6E47\uBC81\u5F74\uE8EC\u1F75\u3FF7\u6DD4\u5731\u2459\uBC90\u67C9\u5642\u5FEB\u3FF7\u9930\uEE04\u1577\uBC84\u0187\u73EB\uA114\u3FF7\u797E\uBA15\u5D02\u3C70\u4E62\u36CF\uE2F3\u3FF7\u32D8\uD415\u4C1D\uBC9D\uCE13\u994C\u2589\u3FF8\uF6BA\u9BD4\uC6F8\uBC9F\u92ED\u9B44\u68D9\u3FF8\u4B29\u5686\uE9F1\u3C96\uA0DB\u422A\uACE5\u3FF8\u976F\uA2E3\uCC13\u3C85\u7736\u9915\uF1AE\u3FF8\u7EBC\u81B5\u5FC7\uBC67\uC5E5\uB0CD\u3737\u3FF9\u85D0\u7C1B\u185B\uBC9D\u4E50\u9FDE\u7D82\u3FF9\uF2BE\uB071\u7C46\u3C7C\uF090\u82A3\uC491\u3FF9\uD532\u5D1C\u5949\uBC93\uE565\u7B5D\u0C66\u3FFA\u41E3\uDB8D\u2F6E\uBC9D\u255D\uB23E\u5503\u3FFA\uFD32\u0EF7\uFAC9\u3C90\uFDBF\u5579\u9E6B\u3FFA\uCC82\u345D\uA1CD\u3C97\uD3AD\u995A\uE89F\u3FFA\uD708\u3084\u805E\uBC62\u15FB\uB84F\u33A2\u3FFB\uAC3B\u7E54\u584F\uBC75\u5E47\uF2FB\u7F76\u3FFB\u9E84\u7A2D\u3DD0\u3C82\uC1D2\u904B\uCC1E\u3FFB\u48DE\u8950\u1065\u3C81\u529C\uDD85\u199B\u3FFC\u3CAD\uFF48\u884D\u3C92\uD14B\u2E57\u67F1\u3FFC\u49D9\uD1E9\u03CB\u3C75\u9069\uDCEF\uB720\u3FFC\u7A9C\u4379\uBC37\uBC9C\u897C\u4A07\u072D\u3FFD\u3706\uD75B\uED02\u3C82\uA487\uDCFB\u5818\u3FFD\uB533\u696D\u2300\u3C9C\u3285\u03DB\uA9E6\u3FFD\u4B5C\u4F18\uA5CD\uBC91\u9B5F\u337B\uFC97\u3FFD\uCC90\u80A9\u9E89\u3C83\u3FF6\uE78B\u502E\u3FFE\u2894\u179C\u9C23\uBC9E\u90DA\uA2A4\uA4AF\u3FFE\uB6B1\u86A4\uC7F4\u3C9D\u5A27\uEE61\uFA1B\u3FFE\uA18D\u2DD8\uD3E1\u3C99\u4540\u5B6E\u5076\u3FFF\u931F\uF3A5\u4853\u3C87\u90D8\u819E\uA7C1\u3FFF"), 2); /* double t0[][2]: 128 values */

        // for 0 <= i < 2^6, t1[i] is a double-double approximation of 2^(i/2^12)
        // some values are slightly modified with respect to the double-double
        // rounding to nearest of 2^(i/2^6) to minimize the number of exceptional cases
        // cf optimize() in exp.sage
        static DoubleRows t1 => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0\uC72C\u8C59\uE8E3\u3C9A\uFDC7\u75EF\u00B1\u3FF0\uA8F4\uD58E\uB5D0\uBC57\u4052\uF390\u0162\u3FF0\u6A8D\uB6B1\u115C\u3C94\u1CE6\u78E1\u0214\u3FF0\uBB2E\uF201\u7C96\uBC8D\uE8CF\u05E2\u02C6\u3FF0\u5EA0\uD4C3\u4711\u3C98\uF959\u9A95\u0377\u3FF0\u3778\u4524\u4842\uBC80\uA3D8\u36FA\u0429\u3FF0\u25FA\uDA20\uB237\uBC94\u3DA0\uDB11\u04DA\u3FF0\uB30E\u62D6\uE00E\uBC75\u1C0A\u86DA\u058C\u3FF0\u9480\uEDBB\u1D6C\u3C9A\u9473\u3A55\u063E\u3FF0\u0141\u97A0\uACF1\uBC94\uFC3D\uF583\u06EF\u3FF0\u91A6\uA423\uAF2E\uBC6E\uA8CA\uB865\u07A1\u3FF0\u5F7A\u9083\uA93F\u3C7D\uEF83\u82FA\u0853\u3FF0\u0937\u84AB\uA790\uBC86\u25D4\u5544\u0905\u3FF0\uE8F8\uF8FB\u6364\u3C98\uA12B\u2F41\u09B7\u3FF0\u110B\u14E3\u2E8E\uBC88\uB6FD\u10F3\u0A69\u3FF0\u9F72\uA760\uF6B2\uBC84\uBCBF\uFA5A\u0B1A\u3FF0\uF71A\u8EA8\u1A25\uBC7E\u07EC\uEB77\u0BCC\u3FF0\u26F2\uA5BC\u362C\u3C74\uEE02\uE448\u0C7E\u3FF0\u9D02\u6C91\u95A5\u3C90\uC483\uE4D0\u0D30\u3FF0\uA646\u4E81\u06AC\uBC64\uE0F5\uED0E\u0DE2\u3FF0\u7E08\u0276\u5A69\u3C9B\u98E0\uFD03\u0E94\u3FF0\u9320\u6085\u1B20\uBC99\u41D3\u14AF\u0F47\u3FF0\u2306\u8AB2\u2706\u3C84\u315C\u3412\u0FF9\u3FF0\u4E08\u6052\u1D06\u3C9C\uBD11\u5B2C\u10AB\u3FF0\u4BE8\uB320\u7BDF\uBC9E\u3A8B\u89FF\u115D\u3FF0\uBBC6\u8B9C\u43AA\u3C88\uFF63\uC089\u120F\u3FF0\uDAE8\uEE7E\u4104\uBC73\u613B\uFECD\u12C1\u3FF0\u6892\uB617\uB6AE\uBC72\uB5B5\u44C9\u1374\u3FF0\u1BB3\u3B8A\u8CD3\u3C7A\u5278\u927F\u1426\u3FF0\uA99A\u8E5D\uEDC0\u3C72\u8D2F\uE7EE\u14D8\u3FF0\u0C72\uDC7E\u7BA2\u3C85\uBB88\u4517\u158B\u3FF0\uCDB8\u9AB8\u6129\u3C9B\u3335\uA9FB\u163D\u3FF0\u5F43\u902C\u0565\uBC99\u49ED\u1699\u16F0\u3FF0\u2D54\u1C5C\u0FC4\u3C87\u5567\u8AF2\u17A2\u3FF0\uD76C\uE145\uB9A6\u3C94\uAB62\u0706\u1855\u3FF0\u2BFA\uF514\u08EF\uBC70\uA19F\u8AD6\u1907\u3FF0\uC7DE\uF033\u7669\uBC97\u8DE2\u1662\u19BA\u3FF0\uAD0A\u8EEE\u9BB7\uBC90\uC5F3\uA9AA\u1A6C\u3FF0\uECE4\u1477\u7123\u3C93\u9F9E\u44AF\u1B1F\u3FF0\uEB5A\u6621\uE762\u3C75\u70B4\uE771\u1BD1\u3FF0\u28A4\u1008\uC72B\uBC9B\u8F08\u91F0\u1C84\u3FF0\u8BBE\uBBAB\uE39C\uBC6C\u5070\u442D\u1D37\u3FF0\uA2E5\u709D\u6996\u3C81\u0AC8\uFE28\u1DE9\u3FF0\uF536\u239B\u11F5\uBC8C\u13EF\uBFE1\u1E9C\u3FF0\uC6B4\uB5ED\u1D4E\u3C8E\uC1C6\u8958\u1F4F\u3FF0\uE3F0\u946E\uFB99\uBC9A\u6A35\u5A8F\u2002\u3FF0\u8A32\u8A14\uF06D\uBC98\u6324\u3385\u20B5\u3FF0\u4EB8\u0FC5\uBF31\uBC82\u0281\u143B\u2168\u3FF0\u4177\u35EB\u95A0\uBC9C\u9E3E\uFCB0\u221A\u3FF0\u834C\u3E46\u9179\uBC94\u8C4F\uECE6\u22CD\u3FF0\u908F\uD9C4\uE8D0\uBC73\u22AD\uE4DD\u2380\u3FF0\u8AA4\u1627\u14AA\uBC93\uB755\uE494\u2433\u3FF0\u9650\u888E\u8DAF\u3C84\uA046\uEC0D\u24E6\u3FF0\u21F4\u0468\u6DC8\u3C85\u3385\uFB48\u2599\u3FF0\u9D46\u356B\u5B42\u3C94\uC719\u1244\u264D\u3FF0\u1D7E\u51B6\u82EF\uBC70\uB10E\u3103\u2700\u3FF0\u0A32\uD092\u106E\u3C72\u4772\u5785\u27B3\u3FF0\u5D11\u26EA\uD4CF\uBC9F\uE059\u85C9\u2866\u3FF0\u8085\u75E7\u9F87\uBC90\uD1D8\uBBD1\u2919\u3FF0\uCA25\uA902\u4CBB\u3C56\u720A\uF99D\u29CC\u3FF0\uD208\uF231\u383E\u3C94\u170D\u3F2D\u2A80\u3FF0\u3A46\u505B\uA47A\u3C94\u1703\u8C81\u2B33\u3FF0\u467F\u0223\u4712\u3C9E\uC811\uE199\u2BE6\u3FF0"), 2); /* double t1[][2]: 128 values */

        /* assume |x| > 2^-54 since the case |x| <= 5.551115123125783e-17 is treated directly
           at the beginning of cr_exp() */
        static double  as_exp_accurate(double x){
          // Q = ch[0]*x + ch[1]*x^2 + ... + ch[7]*x^7 approximates exp(x)-1 for |x| < 2^-13.528
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FE0\uC2CF\u2ECE\u12F7\u39C7\u5555\u5555\u5555\u3FC5\u4D07\u5555\u5555\u3C65\u5555\u5555\u5555\u3FA5\u75DA\uD282\u5194\u3C45\u1111\u1111\u1111\u3F81\u0F7B\u0E1C\u2FAA\u3C01\u6973\u16DA\uC16C\u3F56\uD2A3\uAB25\uBA45\uBBF4\u7F31\u19EB\u01A0\u3F2A\uCD36\u845E\u091D\uBBC9"), 2); /* double ch[][2]: 14 values */ // degree 7
          b64u64_u ix = new() { f = x};
          const double s = 5909.278887481194;
          double t = roundeven_finite(x*s);
          long jt = (long)t, i0 = (jt>>6)&0x3f, i1 = jt&0x3f, ie = jt>>12;
          double t0h = t0[i0][1], t0l = t0[i0][0];
          double t1h = t1[i1][1], t1l = t1[i1][0];
          double tl, th = muldd(t0h,t0l, t1h,t1l, out tl);

          /* Use Cody-Waite argument reduction: since |x| < 745, we have |t| < 2^23,
             thus since l2h is exactly representable on 29 bits, l2h*t is exact. */
          const double l2h = 0.00016922538588914904, l2l = 1.0256140314162804e-14,
            l2ll = 3.2042720746546034e-31;
          double dx = x - l2h*t, dxl = l2l*t, dxll = l2ll*t + __builtin_fma(l2l,t,-dxl);
          double dxh = fasttwosum (dx, dxl, out dxl);
          dxl += dxll;
          double fl, fh = opolydd(dxh,dxl, 7,ch, out fl);
          fh = muldd(dxh,dxl, fh,fl, out fl);
          fh = muldd(fh,fl, th,tl, out fl);
          fh = fastsum(th,tl, fh,fl, out fl);
          if((ix.u>0xc086232bdd7abcd2UL)){
            // x < -708.3964185322641
            ix.u = (ulong)((1-ie)<<52); // ix=2^-1022-ie with -1075 <= ie <= -1022
            double e;
            fh = fasttwosum(ix.f, fh, out e);
            fl += e;
            fh = as_todenormal(fh + fl);
          } else {
            fh = fasttwosum(fh,fl, out fl);
            ix.f = fl;
            ulong d = (ix.u + 4)&(~(ulong)0>>12); // d<=4 due to the single argument x=-0.25769183680034063
            if((d<=4)) fh = as_exp_database(x, fh);
            fh = as_ldexp(fh, ie);
          }
          return fh;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_exp(double x){
          b64u64_u ix = new() { f = x};
          ulong aix = ix.u & (~(ulong)0>>1);
          // exp(x) rounds to 1 to nearest for |x| <= 5.551115123125783e-17
          if((aix <= 0x3c90000000000000UL)) // |x| <= 5.551115123125783e-17
            return 1.0 + x;
          if((aix>=0x40862e42fefa39f0UL)){ // |x| >= 709.7827128933841
            if(aix>0x7ff0000000000000UL) return x + x; // nan
            if(aix==0x7ff0000000000000UL){ // |x| = inf
              if((ix.u>>63) != 0)
        	return 0.0; // x = -inf
              else
        	return x; // x = inf
            }
            if((ix.u>>63) == 0){ // x >= 709.7827128933841
              double z = 8.98846567431158e+307; // volatile in the C, to raise the overflow flag, which .NET does not have
              return z*z;
            }
            if (aix>=0x40874910d52d3052UL) { // x <= -745.1332191019412
              double z = 2.2250738585072014e-308; // volatile in the C, to raise the underflow flag, which .NET does not have
              return z * z;
            }
          }
          const double s = 5909.278887481194;
          double t = roundeven_finite(x*s);
          long jt = (long)t, i0 = (jt>>6)&0x3f, i1 = jt&0x3f, ie = jt>>12;
          double t0h = t0[i0][1], t0l = t0[i0][0];
          double t1h = t1[i1][1], t1l = t1[i1][0];
          double tl, th = muldd(t0h,t0l, t1h,t1l, out tl);
          const double l2h = 0.00016922538588914904, l2l = 1.0256140314162804e-14;
          /* Use Cody-Waite argument reduction: since |x| < 745, we have |t| < 2^23,
             thus since l2h is exactly representable on 29 bits, l2h*t is exact. */
          double dx = (x - l2h*t) + l2l*t, dx2 = dx*dx;
          // |dx| < log(2)/2^13 (experimentally)
          /* 1 + x*(c0 + c1*x + ... + c3*x^3) is a degree-4 approximation of exp(x)
             on [-log(2)/2^13,log(2)/2^13] with absolute error bounded by 2^-76.173
             according to Sollya */
          DoubleTable ch = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u3FE0\u54FF\u557E\u5555\u3FC5\u12F4\u553A\u5555\u3FA5")); /* double ch[]: 4 values */
          double p = (ch[0] + dx*ch[1]) + dx2*(ch[2] + dx*ch[3]);
          double fh = th, tx = th*dx, fl = tl + tx*p;
          double eps = 2.498747194400186e-19;
          if((ix.u>0xc086232bdd7abcd2UL)){
            // subnormal case: x < -708.3964185322641
            ix.u = (ulong)((1-ie)<<52);
            double e;
            fh = fasttwosum(ix.f, fh, out e);
            fl += e;
            double ub = fh + (fl + eps), lb = fh + (fl - eps);
            if ((ub != lb)) return as_exp_accurate(x);
            fh = as_todenormal(lb);
          } else {
            double ub = fh + (fl + eps), lb = fh + (fl - eps);
            if((ub != lb)) return as_exp_accurate(x);
            fh = as_ldexp(lb, ie);
          }
          return fh;
        }
    }
}
