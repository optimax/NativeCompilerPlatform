// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/atan2/atan2f.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arctangent function of two binary32 values.
//
// Copyright (c) 2022-2025 Alexei Sibidanov and Paul Zimmermann.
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

    public static unsafe class CoreMathAtan2f
    {
        static double muldd(double xh, double xl, double ch, double cl, out double l){
          double ahlh = ch*xl, alhh = cl*xh, ahhh = ch*xh, ahhl = __builtin_fma(ch, xh, -ahhh);
          ahhl += alhh + ahlh;
          ch = ahhh + ahhl;
          l = (ahhh - ch) + ahhl;
          return ch;
        }

        static double polydd(double xh, double xl, int n, DoubleRows c, out double l){
          int i = n-1;
          double ch = c[i][0], cl = c[i][1];
          while(--i>=0){
            ch = muldd(xh,xl,ch,cl,out cl);
            double th = ch + c[i][0], tl = (c[i][0] - th) + ch;
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        /* for y/x tiny, use Taylor approximation z - z^3/3 where z=y/x */
        static float
        cr_atan2f_tiny (float y, float x)
        {
          double dy = y, dx = x;
          double z = dy / dx;
          double e = __builtin_fma (-z, x, y);
          /* z * x + e = y thus y/x = z + e/x */
          const double c = -0.3333333333333333; /* -1/3 rounded to nearest */
          double zz = z * z;
          double cz = c * z;
          e = e / dx + cz * zz;
          b64u64_u t = new() { f = z};
          if ((t.u & 0xfffffffUL) == 0) /* boundary case */
          {
            /* If z and e are of same sign (resp. of different signs), we increase
               (resp. decrease) the significant of t by 1 to avoid a double-rounding
               issue when rounding t.f to binary32. */
            if (z * e > 0)
              t.u += 1;
            else
              t.u -= 1;
          }
          float res = (float)t.f;
          return res;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_atan2f(float y, float x){
          DoubleTable cn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u4C35\u98F9\u0E06\u4004\u7F0D\uDA34\u48C5\u4002\u2976\u8657\u8733\u3FED\uF1D0\u0B20\u6FA4\u3FC4\uED0F\u041E\u3F5E\u3F83\u67C5\uF286\u46BB\u3F15")); /* double cn[]: 7 values */
          DoubleTable cd = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\uF6DA\u43A3\uB8B1\u4006\u8ED5\u01D1\u4212\u4008\u14EB\u0869\u221D\u3FF8\u07BA\u7E3A\u7065\u3FD6\uE72D\u1FD1\uF495\u3FA0\u8286\uB879\u3874\u3F4B")); /* double cd[]: 7 values */
          DoubleTable m = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0")); /* double m[]: 2 values */
          const double pi = 3.141592653589793, pi2 = 1.5707963267948966; // the C's macros pi and pi2
          DoubleTable off = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u2D18\u5444\u21FB\u3FF9\u2D18\u5444\u21FB\u4009\u2D18\u5444\u21FB\u3FF9\u0000\u0000\u0000\u8000\u2D18\u5444\u21FB\uBFF9\u2D18\u5444\u21FB\uC009\u2D18\u5444\u21FB\uBFF9")); /* double off[]: 8 values */
          DoubleTable offl = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u5C07\u3314\uA626\u3C91\u5C07\u3314\uA626\u3CA1\u5C07\u3314\uA626\u3C91\u0000\u0000\u0000\u8000\u5C07\u3314\uA626\uBC91\u5C07\u3314\uA626\uBCA1\u5C07\u3314\uA626\uBC91")); /* double offl[]: 8 values */
          DoubleTable sgn = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\uBFF0")); /* double sgn[]: 2 values */
          b32u32_u tx = new() { f = x}, ty = new() { f = y};
          uint ux = tx.u, uy = ty.u, ax = ux&(~0u>>1), ay = uy&(~0u>>1);
          if((ay >= (0xff<<23)||ax >= (0xff<<23))){ // x or y is nan or inf
            /* we use x+y below so that the invalid exception is set
               for (x,y) = (qnan,snan) or (snan,qnan) */
            if(ay > (0xff<<23)) return x + y; // case y nan
            if(ax > (0xff<<23)) return x + y; // case x nan
            uint yinf = ay==(0xff<<23) ? 1u : 0u, xinf = ax==(0xff<<23) ? 1u : 0u;
            if((yinf&xinf) != 0){
              if((ux>>31) != 0)
        	return (float)(2.356194490192345*sgn[uy>>31]); // +/-3pi/4
              else
        	return (float)(0.7853981633974483*sgn[uy>>31]); // +/-pi/4
            }
            if(xinf != 0){
              if((ux>>31) != 0)
        	return (float)(pi*sgn[uy>>31]);
              else
        	return (float)(0.0*sgn[uy>>31]);
            }
            if(yinf != 0){
              return (float)(pi2*sgn[uy>>31]);
            }
          }
          if((ay==0)){
            if((ax == 0)){
              uint i0 = (uy>>31)*4 + (ux>>31)*2; // the C's i, in its own block
              if((ux>>31) != 0)
        	return (float)(off[i0] + offl[i0]);
              else
        	return (float)off[i0];
            }
            if((ux>>31) == 0) return (float)(0.0*sgn[uy>>31]);
          }
          uint gt = ay>ax ? 1u : 0u, i = (uy>>31)*4 + (ux>>31)*2 + gt;

          double zx = x, zy = y;
          double z = (m[gt]*zx + m[1-gt]*zy)/(m[gt]*zy + m[1-gt]*zx);
          // z = x/y if |y| > |x|, and z = y/x otherwise
          double r;
          int d = (int)ax-(int)ay;
          if ((d<(27<<23)&&d>(-(27<<23)))){
            double z2 = z*z, z4 = z2*z2, z8 = z4*z4;
            /* z2 cannot underflow, since for |y|=1.401298464324817e-45 and |x|=3.4028234663852886e+38
               we get |z| > 2^-277 thus z2 > 2^-554, but z4 and z8 might underflow,
               which might give spurious underflow exceptions. */
            double cn0 = cn[0] + z2*cn[1];
            double cn2 = cn[2] + z2*cn[3];
            double cn4 = cn[4] + z2*cn[5];
            double cn6 = cn[6];
            cn0 += z4*cn2;
            cn4 += z4*cn6;
            cn0 += z8*cn4;
            double cd0 = cd[0] + z2*cd[1];
            double cd2 = cd[2] + z2*cd[3];
            double cd4 = cd[4] + z2*cd[5];
            double cd6 = cd[6];
            cd0 += z4*cd2;
            cd4 += z4*cd6;
            cd0 += z8*cd4;
            r = cn0/cd0;
          } else {
            r = 1;
          }
          z *= sgn[gt];
          r = z*r + off[i];
          b64u64_u res = new() { f = r};
          if((((res.u + 8)&0xfffffff) <= 16)){
            /* check tiny y/x */
            if (ay < ax && ((ax - ay) >> 23 >= 25))
              return cr_atan2f_tiny (y, x);
            double zh,zl;
            if(gt == 0){
              zh = zy/zx;
              zl = __builtin_fma(zh,-zx,zy)/zx;
            } else {
              zh = zx/zy;
              zl = __builtin_fma(zh,-zy,zx)/zy;
            }
            double z2l, z2h = muldd(zh,zl,zh,zl,out z2l);
            DoubleRows c = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u2248\uC549\uC1DA\uBA88\u5555\u5555\u5555\uBFD5\u2ABE\uBF3A\u5553\uBC75\u999A\u9999\u9999\u3FC9\u9071\uD1EC\u9DEE\uBC69\u2492\u9249\u4924\uBFC2\u269A\u8D18\uD99C\uBC5F\uC717\u1C71\u71C7\u3FBC\uD9D0\uE4C4\u51EE\uBC26\u1649\u745D\u45D1\uBFB7\u44A6\u3D6C\u3268\uBC56\u1C63\u13B1\uB13B\u3FB3\uF41D\u1F8A\uF69C\u3C5B\u6338\u110E\u1111\uBFB1\uBB68\u31E8\uC3E4\u3C23\u5C4A\u1DC4\u1E1E\u3FAE\u7BBF\u05C7\uE2DB\uBC4B\u4B4F\uB816\uF286\uBFAA\u0942\u491F\u4673\u3C2A\u4846\uE9AD\u6185\u3FA8\uFCEE\u2D79\u12E3\u3C4E\u1FAE\uD516\u42C6\uBFA6\u03F0\uC1CA\uCE76\u3C43\uE5BF\uF277\u7AD6\u3FA4\uB714\u85BD\uBD8D\uBC3A\u896D\u2EE8\uF64A\uBFA2\u5323\u4B61\uF87D\u3C2E\u41B5\uB317\uA6A2\u3FA1\u47EE\u9735\u5D9D\u3C1A\uE0A6\uAD65\u7FBD\uBFA0\u35F4\u7F5D\u5AC0\uBC26\u5F8B\u2A9A\uE993\u3F9E\uF55A\u23F6\u8B96\u3C2F\u4DC6\uB958\uE8B5\uBF9C\uEA2D\u96E8\uE5AF\u3C2F\u87B7\u2880\uC9CB\u3F9A\uF5CA\uFCEA\u50CD\uBC34\uF3E6\u5351\u4B02\uBF98\u73DA\u1B0D\u7956\u3C25\uD52B\u8ECD\u2F5B\u3F95\uBA47\u2C6F\u36BD\u3C30\u09DC\uC449\u63A8\uBF91\u9F16\u5FFB\u8F73\u3C31\uEA6F\uCE3E\u400D\u3F8A\u1B5C\u9C0C\u9056\uBC2C\uDB3A\u8AE6\uCAA7\uBF81\uEA09\u8161\uC60F\uBC24\u0731\u453C\u2672\u3F75\uC338\uB598\u34EF\u3C18\u37CF\u5BE1\u850C\uBF65\uA7F5\u150C\u45FC\uBC04\uE1CA\u8D22\u3EB9\u3F52\u7830\uAF1D\u88FB\uBBF3\u0741\u74A4\uF4E9\uBF38\uDA34\u8A97\u7119\u3BD2\u76E5\uE9CF\u5CF2\u3F1A\uB665\u4A63\u87EB\uBBB8\u9E32\u7071\u20C2\uBEF4\u888B\u5B27\uFD59\u3B8E\u1677\u69B5\uBA2D\u3EC3\uDFC7\u829C\uFB06\uBB64\u6385\u6F67\u9B7E\uBE82\u18FB\u6DE7\u783B\uBB2A"), 2); /* double c[32][2]: 64 values */
            double pl, ph = polydd(z2h, z2l, 32, c, out pl);
            zh *= sgn[gt];
            zl *= sgn[gt];
            ph = muldd(zh,zl,ph,pl,out pl);
            double sh = ph + off[i], sl = ((off[i] - sh) + ph) + pl + offl[i];
            float rf0 = (float)sh; // the C's rf, in its own block
            double th = rf0, dh = sh - th, tm = dh + sl;
            b64u64_u tth = new() { f = th};
            if(th + th*8.673617379884035e-19 == th - th*8.673617379884035e-19){
              tth.u &= (ulong) 0x7ff<<52;
              tth.u -= (ulong) 24<<52;
              if(__builtin_fabs(tm)>tth.f)
        	tm *= 1.25;
              else
        	tm *= 0.75;
            }
            r = th + tm;
          }
          float rf = (float)r;
          return rf;
        }
    }
}
