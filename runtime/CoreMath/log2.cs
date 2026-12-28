// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/log2/log2.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly rounded base-2 logarithm of binary64 values.
//
// Copyright (c) 2023-2026 Alexei Sibidanov <sibid@uvic.ca>.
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

    public static unsafe class CoreMathLog2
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
          return fasttwosum (ahhh, ahhl, out l);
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

        static double  as_log2_exact(int e){return e;}

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_log2(double x){
          UShortShortRows B = new UShortShortRows(Intrinsics.ConstantData("\u012D\u6BAD\u1C15\u60D2\u3447\u5697\u49EB\u4CF0\u5D25\u43D1\u6E18\u3B2E\u7CE1\u32FE\u899F\u2B38\u946C\u23D5\u9D60\u1CCC\uA491\u1619\uAA16\u0FB4\uAE02\u0999\uB068\u03C2\uB157\uFE2C\uB0E1\uF8D2\uAF15\uF3B1\uAC00\uEEC4\uA7B1\uEA0A\uA232\uE57E\u9B91\uE11F\u93D8\uDCEA\u8B12\uD8DC\u8149\uD4F4\u7685\uD12F\u6AD1\uCD8C\u5E33\uCA08\u50B5\uC6A3\u425D\uC35A\u3333\uC02D\u233E\uBD1A\u1284\uBA1F")); /* struct {ushort c0; short c1;} B[]: 32 rows */
          DoubleTable r1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u1548\u3FF7\u0000\u4920\u96AF\u3FF6\u0000\uFB68\u1AB3\u3FF6\u0000\u4168\uA184\u3FF5\u0000\uDB48\u2ADA\u3FF5\u0000\uC908\uB6B7\u3FF4\u0000\u0AA8\u451B\u3FF4\u0000\u8AE0\uD5ED\u3FF3\u0000\u3468\u6918\u3FF3\u0000\u0740\uFE9B\u3FF2\u0000\u0368\u9676\u3FF2\u0000\uFE50\u307A\u3FF2\u0000\uF7F8\uCCA9\u3FF1\u0000\uF060\u6B02\u3FF1\u0000\uE788\u0B85\u3FF1\u0000\uB2E0\uAE04\u3FF0\u0000\u5268\u527F\u3FF0\u0000\u8C40\uF1EB\u3FEF\u0000\uF180\u42A1\u3FEF\u0000\uD490\u9721\u3FEE\u0000\u3570\uEF6B\u3FED\u0000\uBF00\u4B21\u3FED\u0000\u9BD0\uAA73\u3FEC\u0000\uA150\u0D32\u3FEC\u0000\uCF80\u735E\u3FEB\u0000\uFBD0\uDCC9\u3FEA\u0000\u2640\u4974\u3FEA\u0000\u2440\uB92F\u3FE9\u0000\u2060\u2C29\u3FE9\u0000\uC580\uA205\u3FE8\u0000\u3E30\u1AF3\u3FE8\u0000\u5FE0\u96C3\u3FE7\u0000\u0000\u1548\u3FE7")); /* double r1[]: 33 values */
          DoubleTable r2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u0000\uFA70\u3FEF\u0000\u0000\uF4F0\u3FEF\u0000\u0000\uEF60\u3FEF\u0000\u0000\uE9E0\u3FEF\u0000\u0000\uE450\u3FEF\u0000\u0000\uDED0\u3FEF\u0000\u0000\uD940\u3FEF\u0000\u0000\uD3C0\u3FEF\u0000\u0000\uCE40\u3FEF\u0000\u0000\uC8C0\u3FEF\u0000\u0000\uC340\u3FEF\u0000\u0000\uBDC0\u3FEF\u0000\u0000\uB840\u3FEF\u0000\u0000\uB2C0\u3FEF\u0000\u0000\uAD40\u3FEF\u0000\u0000\uA7C0\u3FEF\u0000\u0000\uA240\u3FEF\u0000\u0000\u9CD0\u3FEF\u0000\u0000\u9750\u3FEF\u0000\u0000\u91E0\u3FEF\u0000\u0000\u8C60\u3FEF\u0000\u0000\u86F0\u3FEF\u0000\u0000\u8170\u3FEF\u0000\u0000\u7C00\u3FEF\u0000\u0000\u7690\u3FEF\u0000\u0000\u7110\u3FEF\u0000\u0000\u6BA0\u3FEF\u0000\u0000\u6630\u3FEF\u0000\u0000\u60C0\u3FEF\u0000\u0000\u5B50\u3FEF\u0000\u0000\u55E0\u3FEF\u0000\u0000\u5070\u3FEF")); /* double r2[]: 33 values */
          DoubleRows l1 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u5B51\uDC77\u435E\u3E51\u0000\u0000\uFE38\u3F9F\u4073\uBF9E\u8F1C\u3E5C\u0000\u0000\u00BC\u3FB0\u957B\uFA53\uBF30\uBE57\u0000\u0000\uFF94\u3FB7\u76ED\u0B62\u74D3\u3E46\u0000\u0000\uFFA6\u3FBF\u6ACE\u0D79\u9FCF\u3E39\u0000\u8000\u0005\u3FC4\u06D2\uB927\uFFD8\uBE55\u0000\u0000\uFFE5\u3FC7\u116D\uBC5A\uEF90\u3E5B\u0000\u0000\uFFC3\u3FCB\u3F0D\uB3D5\uCA73\u3E5F\u0000\u0000\uFFFD\u3FCF\uE04E\uE560\u1024\uBE44\u0000\u0000\u000D\u3FD2\u8461\u4FAD\u8402\u3E54\u0000\u0000\uFFCC\u3FD3\u7694\u90BA\uD9AB\u3E52\u0000\u8000\uFFE1\u3FD5\uBA7B\uEA30\uC998\uBE52\u0000\uC000\u0013\u3FD8\u918E\u682F\u5FC8\uBE47\u0000\uC000\u0024\u3FDA\u5FB8\u68A8\u02F2\uBE5F\u0000\u0000\uFFD3\u3FDB\uAE4B\uEA7F\u0030\uBE45\u0000\uC000\uFFD7\u3FDD\u849D\uDA5B\uFFB8\uBE3B\u0000\u8000\uFFF9\u3FDF\u5475\u3FF9\u7199\u3E3F\u0000\u4000\uFFFD\u3FE0\u78FA\uE67F\u8028\u3E28\u0000\uC000\u0010\u3FE2\u4E89\u5A0B\u915F\u3E5F\u0000\uA000\u0018\u3FE3\u68F8\u88F9\u2FE2\u3E1C\u0000\u8000\uFFF4\u3FE3\u0837\u75AE\u375A\u3E57\u0000\u0000\u0013\u3FE5\u0323\uBE92\u1E48\u3E29\u0000\uA000\u000E\u3FE6\uA3DB\u0D39\uE7BC\u3E2E\u0000\u2000\u0011\u3FE7\u778C\uAC5F\u99E2\uBE28\u0000\u4000\uFFFB\u3FE7\u30A7\u1761\u1F20\u3E5F\u0000\uE000\uFFFA\u3FE8\uA4F3\u9D34\u3FC5\u3E40\u0000\uE000\uFFF1\u3FE9\u4653\u010E\u8722\uBDF6\u0000\uA000\u0012\u3FEB\uA6EC\uD505\u8783\uBE55\u0000\u8000\uFFEB\u3FEB\uD51D\uB9F8\u212A\u3E4B\u0000\uE000\u0004\u3FED\uE776\u767B\u3ECD\uBE5B\u0000\u2000\uFFEB\u3FED\uFC10\u1F07\u1AD4\u3E4B\u0000\u2000\uFFD5\u3FEE\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u3FF0"), 2); /* double l1[][2]: 66 values */
         DoubleRows l2 = new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\uB840\uF9C7\u2B19\uBE4E\u0000\u0000\u0E40\u3F50\u31FE\u1376\u1D68\uBE4B\u0000\u0000\uF100\u3F5F\u3FC3\u2751\uA922\uBE4A\u0000\u0000\u0260\u3F68\u6F5E\uE3AB\u2918\uBE45\u0000\u0000\uF680\u3F6F\u0A9C\uB901\uA0B9\u3E41\u0000\u0000\u0190\u3F74\u67EC\uF578\u9B87\u3E50\u0000\u0000\uFD00\u3F77\u3BE6\u0C67\uD6B7\uBE33\u0000\u0000\u04C0\u3F7C\u80AB\u0A67\u6D34\u3E47\u0000\u0000\u00C8\u3F80\u9E05\uE37D\u4181\u3E5E\u0000\u0000\uFF88\u3F81\uB901\uF042\uC181\uBE48\u0000\u0000\uFEA8\u3F83\u1D66\uE776\u890A\u3E49\u0000\u0000\uFE18\u3F85\u3D5F\uAE61\u5977\uBE55\u0000\u0000\uFDE8\u3F87\u5E56\u9ACF\u75F4\u3E4C\u0000\u0000\uFE08\u3F89\u42BC\u4D0D\u1FC8\uBE3E\u0000\u0000\uFE88\u3F8B\uD279\u182E\uAB8A\uBE55\u0000\u0000\uFF60\u3F8D\u21D9\u7D8A\u389A\uBE5B\u0000\u0000\u0048\u3F90\u1FA5\u1A89\u376F\uBE57\u0000\u0000\u010C\u3F91\u7A8A\u81B8\u9155\uBE30\u0000\u0000\uFF10\u3F91\u4FCA\uAA89\u7F2E\u3E4B\u0000\u0000\u002C\u3F93\u8C23\uBDD3\u8C41\uBE5F\u0000\u0000\uFE8C\u3F93\u8215\u1F3C\u4FFB\u3E30\u0000\u0000\u0000\u3F95\u137D\uCF2B\u398C\u3E5A\u0000\u0000\uFEB4\u3F95\u7F39\uBCE0\u73B5\u3E53\u0000\u0000\u0084\u3F97\uD454\u0FD9\u4204\uBE4E\u0000\u0000\uFF94\u3F97\u0526\uB577\uA00E\u3E4E\u0000\u0000\uFECC\u3F98\u4BB8\u2BB5\uE200\uBE53\u0000\u0000\u0124\u3F9A\uB8D3\u835D\u97EC\u3E57\u0000\u0000\u00B4\u3F9B\uD285\u5FED\uDCD4\u3E3B\u0000\u0000\u0074\u3F9C\uA210\u09D1\u3B8F\uBE33\u0000\u0000\u0060\u3F9D\uA36F\uA8EE\u8937\uBE45\u0000\u0000\u0078\u3F9E\u54CD\u03FF\uE762\uBE43\u0000\u0000\u00BC\u3F9F\u3F41\u19FC\u560F\uBE16\u0000\u0000\u0096\u3FA0"), 2); /* double l2[][2]: 66 values */
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u6400\uD56C\u2E41\uBFD6\u2D32\u632D\u7FD2\u3FC4\u1BA7\u9783\u5044\uBFB5\uEF3C\u4C5B\uA331\u3FA7")); /* double c[]: 4 values */
          b64u64_u t = new() { f = x};
          int ex = (int)(t.u>>52), e = ex - 0x3ff;
          if ((ex == 0)){ // 0 or subnormal
            if(t.u == 0) { // +0
              return -1.0 / 0.0;
            }
            int k = __builtin_clzll(t.u);
            e -= k-12;
            t.u <<= k-11;
          }
          if ((ex >= 0x7ff)){
            if((t.u<<1) == 0) { // -0
              return -1.0 / 0.0;
            }
            if((t.u<<1)>((ulong)0x7ff<<53)) return x + x; // nan
            if((t.u>>63) != 0) { // < 0
              return 0.0 / 0.0;
            }
            return x; // inf
          }
          t.u &= ~(ulong)0>>12;
          if((t.u==0)) return as_log2_exact(e);
          double ed = e;
          ulong i = t.u>>(52-5);
          long d = (long)(t.u & (~(ulong)0>>17));
          ulong j = (t.u + ((ulong)B[i].c0<<33) + (ulong)((long)B[i].c1*(d>>16)))>>(52-10);
          t.u |= (long)0x3ff<<52;
          int i1 = (int)(j>>5), i2 = (int)(j&0x1f);
          const double l2h = 1.4426956176757812, l2l = -3.9979799673326663e-07;
          double r = r1[i1]*r2[i2];
          double o = r*t.f, dxl = __builtin_fma(r,t.f,-o), dxh = o - l2h, dx = dxh + dxl, dx2 = dx*dx;
          double f = dx2*((c[0] + dx*c[1]) + dx2*(c[2] + dx*c[3]));
          double lt = (l1[i1][1] + l2[i2][1]) + ed;
          double lh = lt + dxh, ll = (lt - lh) + dxh;
          ll += ((l1[i1][0] + l2[i2][0]) + dxl) + dxh*l2l;
          ll += f;
          const double eps = 2.64e-22;
          double lb = lh + (ll - eps), ub = lh + (ll + eps);
          if((lb==ub)) return lb;
          return as_log2_refine(x, ub);
        }

        static double  as_log2_refine(double x, double a){
          DoubleTable t1 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uA000\uA4AF\u3FEE\u0000\uE000\u5818\u3FED\u0000\uE000\u199B\u3FEC\u0000\u9800\uE89F\u3FEA\u0000\u8000\uC491\u3FE9\u0000\u4000\uACE5\u3FE8\u0000\u7000\uA114\u3FE7\u0000\u6800\uA09E\u3FE6\u0000\uE000\uAB07\u3FE5\u0000\uD800\uBFDA\u3FE4\u0000\u5000\uDEA6\u3FE3\u0000\u0800\u06FE\u3FE3\u0000\u7000\u387A\u3FE2\u0000\u4000\u72B8\u3FE1\u0000\u7000\uB558\u3FE0\u0000\u0000\u0000\u3FE0")); /* double t1[]: 17 values */
          DoubleTable t2 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u6800\uE9D9\u3FEF\u0000\u2800\uD3C2\u3FEF\u0000\u3800\uBDBA\u3FEF\u0000\u8000\uA7C1\u3FEF\u0000\u0000\u91D8\u3FEF\u0000\uB000\u7BFD\u3FEF\u0000\u7800\u6632\u3FEF\u0000\u5800\u5076\u3FEF\u0000\u4800\u3AC9\u3FEF\u0000\u3800\u252B\u3FEF\u0000\u2000\u0F9C\u3FEF\u0000\uF000\uFA1B\u3FEE\u0000\uA000\uE4AA\u3FEE\u0000\u3000\uCF48\u3FEE\u0000\u8800\uB9F4\u3FEE")); /* double t2[]: 16 values */
          DoubleTable t3 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\u2000\uFE9D\u3FEF\u0000\u5800\uFD3A\u3FEF\u0000\u9800\uFBD7\u3FEF\u0000\uE800\uFA74\u3FEF\u0000\u4800\uF912\u3FEF\u0000\uB800\uF7AF\u3FEF\u0000\u3800\uF64D\u3FEF\u0000\uC800\uF4EA\u3FEF\u0000\u6800\uF388\u3FEF\u0000\u1800\uF226\u3FEF\u0000\uD000\uF0C3\u3FEF\u0000\uA000\uEF61\u3FEF\u0000\u7800\uEDFF\u3FEF\u0000\u6800\uEC9D\u3FEF\u0000\u6000\uEB3B\u3FEF")); /* double t3[]: 16 values */
          DoubleTable t4 = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u0000\uD000\uFFE9\u3FEF\u0000\uA000\uFFD3\u3FEF\u0000\u7800\uFFBD\u3FEF\u0000\u4800\uFFA7\u3FEF\u0000\u1800\uFF91\u3FEF\u0000\uE800\uFF7A\u3FEF\u0000\uC000\uFF64\u3FEF\u0000\u9000\uFF4E\u3FEF\u0000\u6000\uFF38\u3FEF\u0000\u3800\uFF22\u3FEF\u0000\u0800\uFF0C\u3FEF\u0000\uD800\uFEF5\u3FEF\u0000\uA800\uFEDF\u3FEF\u0000\u8000\uFEC9\u3FEF\u0000\u5000\uFEB3\u3FEF")); /* double t4[]: 16 values */
          DoubleCube LL = new DoubleCube(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u1FDA\u0000\u3FB0\u2C40\uA7FF\uED58\u3D55\u9717\uBB21\u12AC\u39F5\u0000\uDA07\uFFFF\u3FBF\u5400\u1C2D\u38AE\uBD0B\u5C8D\u908C\u0F11\uBA21\u0000\uEFB5\uFFFF\u3FC7\u8320\u1BB0\u85D9\u3D47\u48C0\u30CA\u5DED\u3A2F\u0000\u04A6\u0000\u3FD0\u7EB0\uF8FE\u80AB\u3D53\uF886\u567D\uBD3F\uBA2E\u0000\u0976\u0000\u3FD4\u0A10\u85BF\u3213\u3D4D\u6C33\uD59B\u95A3\uBA1C\u4000\u081B\u0000\u3FD8\u2610\u25FF\u6E8F\u3D5B\u4270\u39D4\u072D\uBA24\u4000\u0F4F\u0000\u3FDC\u80A0\u3345\u5FED\u3D4A\uD77A\uABAD\uF8FD\uB9F6\u0000\uF9DE\uFFFF\u3FDF\uA600\u4FB4\u85A5\uBD4F\uE638\u897E\u0083\uB9F5\uC000\uFA35\uFFFF\u3FE1\u5140\u9D18\u95DB\u3D57\u693F\u7D4D\u94F0\uBA15\uC000\uF9CB\uFFFF\u3FE3\u77A0\uA994\uFB09\u3D32\u2152\u4838\u2C62\u3A1B\u2000\uF6DF\uFFFF\u3FE5\uC3A0\u4077\uECF2\uBD53\uDAA6\uB4E2\u82C6\uBA23\uE000\u0552\u0000\u3FE8\u2380\u06F7\u0448\u3D47\uC999\uB126\uDA3E\uBA26\u2000\uFC18\uFFFF\u3FE9\u4CF0\u1D5D\uCF03\u3D45\u9F4B\u4DA7\u02C4\u3A23\u2000\uF6B6\uFFFF\u3FEB\u72A8\uD133\u8D11\u3D54\u3C0D\u3254\u0450\u3A2F\u2000\uF7A4\uFFFF\u3FED\uA860\uE62F\uCBF3\uBD40\u7211\u8422\uCFAF\u3A21\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u4A00\u0002\u3F70\u0650\u5D03\u9993\uBD57\uC964\u0B61\uACAD\uBA0C\u0000\u4A88\u0001\u3F80\u5EE8\u26D3\u6DD9\uBD58\u0E64\u54C0\u77AB\uBA22\u0000\u7B38\uFFFF\u3F87\uE600\uFF00\uFFC7\u3D15\u225D\u83C1\u8703\u3A25\u0000\u4B94\u0000\u3F90\u0120\uA7EA\uAA9D\uBD44\u1022\uFE98\u7DEC\uBA24\u0000\u6438\u0000\u3F94\u4C70\u9FD2\u15D7\uBD50\uDB4C\u231D\uC26C\u3A2E\u0000\u8FF8\uFFFF\u3F97\uF048\uB755\u62A2\uBD5A\uA3F9\u36E9\uEBE9\uBA2E\u0000\u4818\u0000\u3F9C\uF580\uBCE5\u1A1B\u3D1D\uAD16\uE141\uDD25\uBA24\u0000\u50EE\u0000\u3FA0\uD5E0\u0688\u3245\uBD5B\u65B0\uC80A\u77A1\u3A25\u0000\u1476\u0000\u3FA2\u3D40\u6C10\uAC8F\uBD3B\u9532\u472C\u57A2\uBA11\u0000\uF244\uFFFF\u3FA3\u5AA0\uC9D0\uBAB0\uBD4F\u1A5B\uFABF\u680F\uBA13\u0000\uB1CE\uFFFF\u3FA5\u9140\u2BA4\uF9EC\u3D4E\u73AB\u720B\u4850\uBA22\u0000\uD960\uFFFF\u3FA7\uEFF0\u91AB\u4E3A\u3D51\u14DD\u65C1\u0E35\uBA14\u0000\u321C\u0000\u3FAA\u2340\uA073\u33C6\u3D3E\u81D8\u37A9\uE8C9\uBA27\u0000\uC56A\uFFFF\u3FAB\u0460\u81FF\u0767\uBD52\uF31E\u4EC8\u6E05\uBA29\u0000\uDBA4\uFFFF\u3FAD\uDDE0\u476E\uA8B4\uBD4E\u770F\u9FDE\u7BFB\uB9E0\u0000\u1FDA\u0000\u3FB0\u2C40\uA7FF\uED58\u3D55\u9717\uBB21\u12AC\u39F5\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u6600\u0028\u3F30\uB688\u1412\u29E3\uBD53\u5863\uC358\u79DD\u3A22\u0000\u3100\uFFED\u3F3F\u0518\uB40B\u46DC\u3D55\uEBEC\uF41D\uD048\uBA26\u0000\u8800\u0003\u3F48\u8C88\u8967\uCE67\u3D5F\uA030\uC2FE\u959D\u3A24\u0000\u6840\u0006\u3F50\u6620\uC0AA\u5CAE\u3D5C\uD287\uA2E0\u9D58\uBA28\u0000\u3700\u0009\u3F54\u20F8\uF5DB\uF91B\uBD5D\u498A\u5005\u4FC3\u3A2D\u0000\u2D80\u000A\u3F58\uA700\uF400\u7464\u3D3E\uE4A8\u147C\u365A\uBA26\u0000\u4A40\u0009\u3F5C\u5A68\u26E6\u55C5\uBD5C\uD2CE\uCF16\u7EA2\uBA2A\u0000\u4540\u0003\u3F60\u36D0\u1211\uE815\u3D48\u4FD6\u7A92\u8F8F\uBA16\u0000\uF640\u0000\u3F62\uA298\uA44D\uFB19\u3D57\u124D\u6ED4\u05FC\uBA2A\u0000\uB700\uFFFD\u3F63\uE2E8\uB1AB\uFAC3\u3D5B\uEFB1\u45A1\uAB1F\uBA09\u0000\u16A0\u0005\u3F66\uF830\uD9FA\u2544\uBD40\uFA8C\u9ADF\u86C3\u3A22\u0000\uF420\uFFFF\u3F67\uA790\u893D\u878B\uBD52\u22B1\uE090\u55C5\u3A2B\u0000\u6F40\u0005\u3F6A\u9608\uF401\uD7CC\uBD59\uE340\u553F\u4B05\u3A2F\u0000\u6520\uFFFE\u3F6B\uB5A0\u47C2\uE85F\uBD5E\uE9A6\u13D4\u3FA9\u3A25\u0000\uF760\u0001\u3F6E\uF5E0\uFB2A\uE594\u3D42\u8D86\u77CA\uFAEC\uB9CA\u0000\u4A00\u0002\u3F70\u0650\u5D03\u9993\uBD57\uC964\u0B61\uACAD\uBA0C\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u9000\u0146\u3EF0\uA4D0\uEA40\u43D8\uBD47\u12AB\uA21C\u5086\uB9E7\u0000\u1800\u014C\u3F00\u9080\u3CF5\uE7FA\u3D48\uACE3\uCDB1\u11BD\u3A2A\u0000\uC800\uFF17\u3F07\u8470\uBCCE\u18DB\u3D51\u9760\uECD1\u9806\u3A00\u0000\uB800\uFFCB\u3F0F\u1E38\uB205\uAA70\uBD5E\u12B4\uC5AA\uD287\u39E0\u0000\u9400\u0042\u3F14\uB0C8\u4D79\u02B0\u3D56\u1648\uDDF3\uD2C8\u39F8\u0000\u1800\u00A2\u3F18\u8630\u1217\uA231\uBD50\u18F1\u4351\u4652\uBA2C\u0000\u0400\uFF93\u3F1B\u16B0\u475C\u85DC\uBD43\uBBDA\uF74B\u7288\uB9FE\u0000\u1000\uFFF8\u3F1F\uE190\uCFF4\u55ED\u3D43\uDB11\uE6C1\u8DAA\u3A0F\u0000\uF200\u002F\u3F22\u6140\uCD36\uFBB7\u3D23\uCA92\u5B4D\u3C0E\u3A29\u0000\u9000\uFFAC\u3F23\u25C0\u16DE\uBDE4\uBD39\u76B3\uD747\u4DF1\uBA2F\u0000\u4000\uFFE3\u3F25\u5DC0\uD095\u1735\uBD52\u842F\u0765\uB0E1\uBA21\u0000\u5200\u001B\u3F28\u8810\u9E96\uC094\u3D40\u20F3\uC0B2\u3771\uBA1D\u0000\uC800\u0054\u3F2A\u1050\u197B\u6936\u3D42\u554A\uA334\u59CA\u3A2E\u0000\uF000\uFFD6\u3F2B\u7D40\uB0B2\u7097\u3D42\u0D1F\u896A\u8A37\u3A27\u0000\u2C00\u0013\u3F2E\u0280\u8412\uF1E0\u3D3D\uB5D5\u49A4\u61F4\u3A1C\u0000\u6600\u0028\u3F30\uB688\u1412\u29E3\uBD53\u5863\uC358\u79DD\u3A22"), 17, 3); /* double LL[4][17][3]: 204 values */
          DoubleRows cy = new DoubleRows(Intrinsics.ConstantData("\u82FE\u652B\u1547\u3FF7\u0D24\uFFDA\u77D0\u3C77\u82FE\u652B\u1547\uBFE7\u0D24\uFFDA\u77D0\uBC67\u03FD\uDC3A\uC709\u3FDE\u41E5\u6BE5\u27E9\u3C7D"), 2); /* double cy[][2]: 6 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\u82FE\u652B\u1547\uBFD7\uFF14\u50F1\u776C\u3FD2\uCA5D\uDC3E\uC709\uBFCE")); /* double cl[3]: 3 values */
          b64u64_u t = new() { f = x};
          int ex = (int)(t.u>>52), e = ex-0x3ff;
          if ((ex == 0)){ // 0 or subnormal
            int k = __builtin_clzll(t.u);
            e -= k-12;
            t.u <<= k-11;
          }
          t.u &= ~(ulong)0>>12;
          t.u |= (ulong)0x3ff<<52;
          double ed = e;
          b64u64_u v = new() { f = a - ed + 1.0000076293945312};
          ulong i = (v.u - ((ulong)0x3ff<<52))>>(52-16);  
          int i1 = (int)(i>>12), i2 = (int)((i>>8)&0xf), i3 = (int)((i>>4)&0xf), i4 = (int)(i&0xf);
          double* L = stackalloc double[3]; // the C's double L[3]
          L[0] = LL[0][i1][0] + LL[1][i2][0] + (LL[2][i3][0] + LL[3][i4][0]) + ed;
          L[1] = LL[0][i1][1] + LL[1][i2][1] + (LL[2][i3][1] + LL[3][i4][1]);
          L[2] = LL[0][i1][2] + LL[1][i2][2] + (LL[2][i3][2] + LL[3][i4][2]);
          double t12 = t1[i1]*t2[i2], t34 = t3[i3]*t4[i4];
          double th = t12*t34, tl = __builtin_fma(t12,t34,-th);
          double dh = th*t.f, dl = __builtin_fma(th,t.f,-dh);
          double sh = tl*t.f, sl = __builtin_fma(tl,t.f,-sh);
          double xl, xh = fasttwosum(dh-1, dl, out xl);
          xh = adddd(xh, xl, sh, sl, out xl);
          sl = xh*(cl[0] + xh*(cl[1] + xh*cl[2]));
          sh = polydd(xh, xl, 3, cy, ref sl);
          sh = muldd_acc(xh, xl, sh, sl, out sl);
          sh = adddd(sh, sl, L[1], L[2], out sl);
          double v2, v0 = fasttwosum(L[0], sh, out v2), v1 = fasttwosum(v2, sl, out v2);
          t.f = v1;
          if(((t.u&(~(ulong)0>>12)) == 0)){
            // even if t and v2 are always of the same sign here, leave it aligned with other functions
            b64u64_u w = new() { f = v2};
            long d = 2*((long)(t.u^w.u)>>63) + 1;
            // d=1 if t and v2 are of the same sign, d=-1 otherwise
            t.u += (ulong)d;
            v1 = t.f;
          }
          return v1 + v0;
        }
    }
}
