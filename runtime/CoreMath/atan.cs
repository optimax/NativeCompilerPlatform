// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary64/atan/atan.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded arctangent of binary64 value.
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

    public static unsafe class CoreMathAtan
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
          double ch = c[i][0] + l, cl = (c[i][0] - ch) + l + c[i][1];
          while(--i>=0){
            ch = muldd_acc(xh,xl,ch,cl,out cl);
            double th = ch + c[i][0], tl = (c[i][0] - th) + ch;
            ch = th;
            cl += tl + c[i][1];
          }
          l = cl;
          return ch;
        }

        // this table contains 129 entries
        // A[j][0] approximates tan(pi/256*j)
        // A[j][1] approximates atan(A[j][0]) - pi/256*j
        static DoubleRows A => new DoubleRows(Intrinsics.ConstantData("\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u368E\u047E\u224E\u3F89\uC59D\uC727\u3CA6\u3C1A\u91F0\u247A\u2346\u3F99\uA186\uEF96\u38B0\u3BF1\u5DB0\uE9A0\uDBAA\u3FA2\u5E42\u8A3F\u6E7F\u3C43\u1162\u8A3B\u2727\u3FA9\u2662\uEFB9\uC986\uBBFA\u3783\uEA3F\u7495\u3FAF\uE816\u011E\u6EC8\u3C40\u3831\uCCFF\uE239\u3FB2\u1332\u7D43\u5843\uBC58\uFDEC\u7597\u0B9F\u3FB6\uC513\u3EB7\uEBD1\uBC3C\u2DA2\u8C5B\u36BB\u3FB9\u1DB5\uC0D8\u40CA\uBC58\uC802\u377F\u63CE\u3FBC\u109E\uFDAA\u00B0\u3C54\uB9E9\u3A8D\u9318\u3FBF\u6E72\u06C8\uE04E\u3C40\u1E70\u85A9\u626D\u3FC1\u3CA7\u2916\u7AD8\u3C4F\u0640\u73A6\uFCAC\u3FC2\u2CD8\u35CE\u6807\uBC52\u4E57\u74CF\u986A\u3FC4\u42E4\u690B\u0559\uBC69\u0D36\u90CE\u35C9\u3FC6\u41AA\u110B\u1D29\u3C59\u5968\u54FB\uD4EC\u3FC7\u2780\u2718\uA90E\uBC4E\u3158\uE055\u75F5\u3FC9\u3E1C\uC14E\uC82A\uBC2D\uB762\uEFD8\u1909\u3FCB\uDAAF\uFD13\u3A10\uBC57\u4CF2\uEB4B\uBE4C\u3FCC\uDA0B\uBEAB\uA7FF\uBC63\u9F2A\uF27C\u65E3\u3FCE\uD523\u7A24\uB662\uBC6D\u26AE\u7586\u07FA\u3FD0\u99F6\uDD30\u5F97\uBC64\u3B3C\u475F\uDE53\u3FD0\u1816\u6874\u293F\uBC66\u97E9\u3D35\uB610\u3FD1\u33E9\uD406\uB240\uBC6A\uD74D\u9ECA\u8F45\u3FD2\u32E0\u14E8\uE34D\uBC2D\u63DC\u355C\u6A08\u3FD3\u4926\uD9FB\uF540\u3C6A\uAC92\u542B\u466D\u3FD4\u2AC4\uDBC8\uA60F\u3C6D\u1B17\uE170\u248A\u3FD5\u138A\u1170\u2A60\uBC79\u27DF\u5FBB\u0477\u3FD6\uD15B\uA1D5\uF1FC\uBC67\u8649\uF7D7\uE649\u3FD6\u6C7B\uEA71\uE223\uBC64\u0F84\u832D\uCA1A\u3FD7\u51FC\u24AC\u24C8\u3C7B\uD022\u96B3\uB001\u3FD8\uBA43\uD132\u314C\u3C64\u6BF0\u8E81\u9818\u3FD9\u879A\u0817\u1F1E\uBC71\uEF32\u99FC\u8279\u3FDA\uD538\u4DBA\u3DEA\uBC6C\u1E5B\uC8C6\u6F3F\u3FDB\uE3EB\u780E\u0D1B\u3C66\u67B6\u185E\u5E87\u3FDC\uA545\uB7DF\uB5ED\uBC4A\uC800\u82A2\u506C\u3FDD\uB5BD\u7048\uE143\uBC68\u3E7A\u0D27\u450E\u3FDE\u050F\uC97B\u6951\uBC70\uD9EE\uD985\u3C8A\u3FDF\uB518\u522A\u4AF9\uBC41\u7CF7\u9B5A\u1B81\u3FE0\uD1F2\u7D97\uBA0D\uBC7A\u0D4D\u59BD\u9A4C\u3FE0\u2C42\u4EBC\u95BC\u3C40\u34EC\u1908\u1AB7\u3FE1\u7774\u6FA2\u9882\u3C87\u405D\uFE8E\u9CD3\u3FE1\uC98F\u258F\u08F6\u3C80\u7825\uEF04\u20B5\u3FE2\u7DE6\u7CEB\u62AF\uBC54\uF289\u9A74\uA670\u3FE2\uB472\uFD78\u184D\uBC71\u7FFD\u8904\u2E18\u3FE3\u40C5\u76DC\u1418\u3C79\uD6F3\u289E\uB7C3\u3FE3\u726C\u0189\u81C2\u3C84\uE5DB\uDB9C\u4386\u3FE4\u5441\uBD02\uE851\u3C82\u265D\u087B\uD17B\u3FE4\uC419\u9B8B\u3ADA\u3C71\uF990\u2AB7\u61B8\u3FE5\uBEE8\u3C4C\u5B4C\uBC80\u812E\uE4F4\uF457\u3FE5\u96F1\u49BD\u6192\uBC85\u1DB6\u1475\u8975\u3FE6\uC671\uBCAF\u0A0F\uBC6B\uBE6D\uE621\u212B\u3FE7\uDA45\uDC66\u9FF2\uBC81\u90CF\uED29\uBB99\u3FE7\u2D92\u4959\u3204\u3C81\u6571\u3B71\u58DE\u3FE8\uDA8E\uD2F3\uFDDC\uBC81\u5EEB\u7BF8\uF919\u3FE8\uCC97\u2E35\u44A4\u3C6D\u4394\u0F63\u9C6E\u3FE9\uA18D\u78B4\u85A1\uBC75\u2850\u2AE4\u4300\u3FEA\uA970\u31B3\u95A5\u3C6F\u35A6\uF9BA\uECF5\u3FEA\u3392\u43CA\u6C2D\uBC39\u1AF2\uC18C\u9A77\u3FEB\u5DEF\u94B0\u5BED\uBC6A\u7983\u09E7\u4BB0\u3FEC\uF511\uD2BF\u4509\u3C45\u4D2E\uC738\u00CB\u3FED\u300C\u7CEF\u4C86\uBC6B\u3FCF\u8995\uB9FA\u3FED\u6BC6\u663D\uDFAC\uBC1D\u1706\uAFC9\u776E\u3FEE\u7CB6\u83FF\u5106\uBC7A\u3C92\u9F0E\u395D\u3FEF\u8710\u8E4E\uFDCD\u3C44\u0000\u0000\u0000\u3FF0\u0000\u0000\u0000\u0000\uF2D8\u00AA\u65C9\u3FF0\u42AD\uFC90\uEEC7\uBC8D\u3C99\uD088\uCE29\u3FF0\u657D\u45E0\u95AE\uBC83\u86EE\u7E6A\u3944\u3FF1\u97F3\u301A\u32CF\u3C83\u8C4B\u5527\uA73D\u3FF1\u213B\u4B78\uCC8C\uBC86\u73FF\u0C45\u183B\u3FF2\uA57A\u841D\u0A90\u3C87\u8F09\uFDAF\u8C66\u3FF2\u0EE0\uAD45\uA39B\uBC6B\u9E20\u6110\u03ED\u3FF3\uF93C\u46D9\u6929\uBC88\u607E\u8D87\u7EFD\u3FF3\u5B58\uBF76\uB711\u3C63\u7507\u4284\uFDCA\u3FF3\uB081\u7985\u2138\u3C7C\u42CC\uF8BF\u8089\u3FF4\u0EFC\u9D3D\uDDB1\uBC87\u7EAD\u3C53\u0777\u3FF5\u71F3\u4CF9\u5E35\uBC7F\uFA55\u1142\u92D1\u3FF5\u330D\uD675\u0F0A\uBC70\uECC2\u63C8\u22DB\u3FF6\u2C0E\u50AB\uC93F\uBC82\u5200\u8626\uB7DF\u3FF6\u37D5\u1ADC\uEC39\u3C7B\u28A8\uBDD4\u522C\u3FF7\uFCF5\uDC9F\u686D\uBC69\u7461\uE25A\uF218\u3FF7\u4246\u2951\uD165\uBC78\uC709\u106C\u9801\u3FF8\u2803\u1E9C\u92F5\uBC80\u122A\u7462\u444A\u3FF9\u04C4\u7554\u7C06\uBC80\uE871\u2FA9\uF763\u3FF9\uC92B\u43AB\u2E0D\u3C80\u74EA\u5D8A\uB1C3\u3FFA\uF6F7\uE48A\u0184\u3C5D\uF16A\u3C3E\u73EE\u3FFB\u0BC2\u5738\u3BE9\u3C77\uBC0F\u8086\u3E73\u3FFC\u4462\u26C8\u2B6E\uBC70\u0609\uDAE4\u11F0\u3FFD\u6E1F\u3FFA\u5C4F\u3C52\u1406\uB73C\uEF13\u3FFD\u823F\uB3C6\u302D\uBC5E\uA45D\u4153\uD69B\u3FFE\u6C0E\u3032\u2078\u3C73\uCF4A\uBAD6\uC95A\u3FFF\u27BF\uEE79\u308C\uBC66\uEAB3\u192C\u641E\u4000\uF4C5\uBF0D\u147E\uBC70\uFBF7\uD716\uEA21\u4000\u1D8B\u3CC4\u6853\uBC71\u6679\u711A\u7749\u4001\uE9C5\u0333\u2A0B\uBC65\uF38E\uC6A7\u0C36\u4002\u5395\uECE3\u659E\u3C68\u4F4F\u50FD\uA99F\u4002\uB36F\uD18C\u0FCA\u3C82\u9DE6\u333F\u504F\u4003\u8C74\uBD5A\u2AFD\uBC75\u6A17\uE258\u012C\u4004\u07D7\u7929\u747A\uBC79\u0650\u87FE\uBD3D\u4004\u52C8\u393B\u0C59\u3C79\u30FA\u4E15\u85AA\u4005\uA3A8\u4F13\uF693\u3C7A\u5147\uCC82\u5BC6\u4006\uAD3E\uCAB5\u534D\uBC48\uA7C8\uE4B6\u4118\u4007\uA9A1\u8BFC\u55AA\uBC75\uFDB8\u6D70\u3762\u4008\uA72B\uEE9C\u6B3F\uBC55\uC792\u30AB\u40AD\u4009\uC06C\uD4FD\uB3FD\u3C54\u00DD\uE906\u5F59\u400A\u5DDC\u67C5\u85D3\u3C62\u6D14\u283B\u9633\u400B\u7A16\u76F1\u7129\uBC48\u27E7\u6531\uE885\u400C\u49FC\uB65D\uBE8A\uBC3A\uA377\uE972\u5A3D\u400E\u764B\u81AD\uD9BE\u3C5C\uD8DC\u05EC\uF013\u400F\u56FA\u9226\u42C2\u3C47\u4C9E\u7CFF\uD7DC\u4010\uEE09\u978B\uC842\uBC77\u565F\u3E71\uD014\u4011\u3C03\uEA7C\uBC7D\u3C67\uB949\u1626\uE4FF\u4012\u04E9\u25B4\uEFBE\u3C4A\u4771\uE242\u1BFE\u4014\uCB2C\uAA95\uBCFA\uBC34\uE11B\uEAA5\u7BE4\u4015\uC679\u1E4E\uFE74\u3C50\uC1B1\u1908\u0D75\u4017\uC709\u5B0E\uE74A\u3C5F\u782B\uC117\uDC25\u4018\u10EF\u19F7\uCA1C\u3C50\u310F\u4CA3\uF73F\u401A\u77D6\u40BA\u867B\u3C52\u70DB\uD15E\u7398\u401D\u1547\u0D4B\uFD4E\u3C60\u87E2\uB36B\u372F\u4020\u621D\uECC1\u16C9\u3C5C\u55EF\uDAE0\u08DB\u4022\u5E8C\u36E7\uB81A\u3C56\uFDCC\u595A\u4E6C\u4024\u1848\u4577\uC220\uBC57\uF1AD\u57F3\u398C\u4027\u05C0\u3BE1\u7050\u3C59\u2F7F\uC03D\u1D03\u402B\uEAD2\u010A\u299D\uBC3F\uA77E\uFE60\u46E9\u4030\u33EC\uDEFF\u2B61\u3C5D\u1B55\uED20\u5AFF\u4034\u203A\u9567\uE84D\u3BF0\uFFAE\u95B1\u2671\u403B\u2653\u44B9\uD44B\uBBFA\uAAA7\u55E4\u5E24\u4044\uE21D\u77B5\u96D5\uBC32\uCE99\u6854\u5EED\u4054\u13CA\u8860\uDB53\u3C02\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"), 2); /* double A[][2]: 258 values */

        // c[] is an array with coefficients of a crude piecewise quadratic
        // approximation of atan for a range reduction purpose (to determine index j)
        static UInt16Rows c => new UInt16Rows(Intrinsics.ConstantData("\u01A3\u0051\u0000\u01F4\u0051\u0000\u0246\u00A3\u0000\u02E9\u00A3\u0000\u038C\u0146\u0000\u04D2\u0146\u0000\u0617\u028B\u0000\u08A2\u028A\u0001\u0B2C\u0513\u0003\u103C\u050D\u0004\u1544\u0A09\u0018\u1F35\u09D8\u0020\u28EC\u1335\u00A8\u3B78\u11E0\u00C8\u4C91\u2095\u0346\u69E1\u19F8\u02DB\u810C\u27E2\u07CE\uA132\u1894\u045D\uB585\u1EF6\u0800\uCC97\u0FC6\u0351\uD923\u11EF\u050B\uE61A\u087C\u01DF\uECC4\u0956\u02B0\uF375\u0453\u00F7\uF6D8\u04B7\u015D\uFA38\u022C\u007C\uFBEB\u025D\u00AF\uFD9B\u0116\u003E\uFE75\u012F\u0058\uFF4E\u008B\u001F\uFFBB\u0097\u002C"), 3); /* ushort c[31][3]: 93 values */

        // this routine might be called for 7.450580596923828e-09 <= |x|
        // a is the approximation of atan(x) from the fast path
        // thus 7.450580596923828e-09 <= |a| <= pi/2
        static double  as_atan_refine2(double x, double a){
          DoubleRows ch = new DoubleRows(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFD5\u5555\u5555\u5555\uBC75\u999A\u9999\u9999\u3FC9\uBCB8\u9999\u9999\uBC69\u2492\u9249\u4924\uBFC2\uC016\u2093\u4924\uBC62"), 2); /* double ch[][2]: 6 values */
          DoubleTable cl = new DoubleTable(Intrinsics.ConstantData("\uC71C\u1C71\u71C7\u3FBC\u1265\u745D\u45D1\uBFB7\uCBC4\u115B\uB13B\u3FB3\u3253\u41AD\u107C\uBFB1")); /* double cl[]: 4 values */
          b64u64_u phi = new() { f = __builtin_fabs(a)*81.48733086305042 + 256.5};
          // 256.5 < phi < 384.5
          long i = (long)((phi.u>>(52-8))&0xff); // 0 <= i <= 128
          double h,hl;
          if(i==128) {
            h = -1.0/x;
            hl = __builtin_fma(h,x,1)*h;
          } else {
            double ta = __builtin_copysign(A[i][0], x);
            double zta = x*ta, ztal = __builtin_fma(x, ta, -zta), zmta = x - ta;
            double v = 1 + zta, d = 1 - v, ev = (d + zta) - ((d + v) - 1) + ztal;
            double r = 1.0/v, rl = (__builtin_fma(r, -v, 1.0) - ev*r)*r;
            h = r*zmta;
            hl = __builtin_fma(r,zmta,-h) + rl*zmta;
          }
          double h2l, h2 = muldd_acc(h, hl, h, hl, out h2l), h4 = h2*h2;
          double h3l, h3 = muldd_acc(h, hl, h2, h2l, out h3l);
          double fl = h2*((cl[0] + h2*cl[1]) + h4*(cl[2] + h2*cl[3])), f = polydd(h2, h2l, 3, ch, ref fl);
          f = muldd_acc(h3,h3l,f,fl,out fl);
          double ah, al, at;
          if(i==0){
            ah = h;
            al = f;
            at = fl;    
          } else { 
            double df = 0;
            if(i<128) df = __builtin_copysign(1.0,x)*A[i][1];
            double id = __builtin_copysign(i,x);
            ah = 0.012271846303085088*id; al = 4.21117410793604e-17*id; at = -9.794523599166037e-32*id; // the C's comma expression
            al = adddd(al, at, df, 0, out at);
            al = adddd(al, at, h, hl, out at);
            al = adddd(al, at, f, fl, out at);
          }
          double v2, v0 = fasttwosum(ah, al, out v2), v1 = fasttwosum(v2, at, out v2);
          double ax = __builtin_fabs(x);
          b64u64_u t0 = new() { f = v0}, t1 = new() { f = v1};
          if((((t1.u+1)&(~(ulong)0>>12))<=2 || ((t0.u>>52)&0x7ff)-((t1.u>>52)&0x7ff)>103)){
            DoubleRows db = new DoubleRows(Intrinsics.ConstantData("\u5010\uA3B5\uDC89\u3F80\u8717\uAC22\uDC70\u3F80\u0000\u0000\u0000\u3C20\u2260\u1D2D\u3FB4\u3F7E\u52F8\u13A8\u3F90\u3F7E\u0000\u0000\u0000\u3C10\u829F\uF739\uBA49\u3FE7\u3536\u7224\u6AC3\u3FE4\u0000\u0000\u0000\u3920\uB375\uE176\u933F\u3FCA\uCEB5\u2AC5\u33F3\u3FCA\u0000\u0000\u0000\uB8F0\u0063\u7982\uB04A\u3F7B\uE956\uD5C5\uB02E\u3F7B\u0000\u0000\u0000\uB8C0\u618B\u9499\uD30A\u3F7C\u2A46\u65F9\uD2EB\u3F7C\u0000\u0000\u0000\uB8F0\uE66B\u37B8\u44AA\u3F8F\u7C87\u0418\u440B\u3F8F\u0000\u0000\u0000\uB8F0\u7EF9\u95E5\uD2AC\u3F7F\uC03A\u9FEB\uD282\u3F7F\u0000\u0000\u0000\uB8F0\uF601\u79BB\u4190\u3F96\u5427\uDE8F\u40AA\u3F96\u0000\u0000\u0000\u38D0\u829F\uF739\uBA49\u3FE7\u3536\u7224\u6AC3\u3FE4\u0000\u0000\u0000\u3910\u7B07\u0448\u7688\u3FCD\u3EC1\u6F37\uF567\u3FCC\u0000\u0000\u0000\uB910\u0063\u7982\uB04A\u3F7B\uE956\uD5C5\uB02E\u3F7B\u0000\u0000\u0000\uB8C0"), 3); /* double db[][3]: 36 values */
            for(uint j=0;j<12 /* the C's sizeof(db)/sizeof(db[0]) */;j++)
              if(ax == db[j][0]) return __builtin_copysign(db[j][1],x) + __builtin_copysign(1.0,x)*db[j][2];
            if((t1.u&(~(ulong)0>>12)) == 0){
              b64u64_u w = new() { f = v2};
              if(((w.u^t1.u)>>63) != 0)
        	t1.u--;
              else
        	t1.u++;
              v1 = t1.f;
            }
          }
          return v1 + v0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static double cr_atan(double x){
          DoubleTable ch = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u552B\u5555\u5555\uBFD5\u9C20\u9906\u9999\u3FC9\u4AC6\uC844\u48D2\uBFC2")); /* double ch[]: 4 values */
          b64u64_u t = new() { f = x};
          ulong at = t.u&(~(ulong)0>>1); // at encodes |x|
          long i = (long)(at>>51) - 2030L; // -2030 <= i <= 2065
          if ((at < 0x3f7b21c475e6362aUL)) {
            // |x| < 0.006624
            if((at == 0)) return x; // atan(+/-0) = +/-0
            DoubleTable ch2 = new DoubleTable(Intrinsics.ConstantData("\u5555\u5555\u5555\uBFD5\u98C1\u9999\u9999\u3FC9\uAEC0\u9176\u4924\uBFC2\uAE80\uD121\u711F\u3FBC")); /* double ch2[]: 4 values */
            if (at<(ulong)0x3e40000000000000UL) { // |x| < 7.450580596923828e-09
              /* We have underflow when 0 < |x| < 2^-1022 or when |x| = 2^-1022
                 and rounding towards zero. */
              double res = __builtin_fma (-5.551115123125783e-17, x, x);
              return res;
            }
            double x2 = x*x, x3 = x*x2, x4 = x2*x2;
            double f = x3*((ch2[0] + x2*ch2[1]) + x4*(ch2[2] + x2*ch2[3]));
            double epsp = f*1.2212453270876722e-15, epsm = f*6.106226635438361e-16;
            double ub = (f + epsp) + x, lb = (f - epsm) + x;
            if((ub == lb)) return ub;
            return as_atan_refine2(x, ub);
          }
          double h, ah, al;
          if((at>0x4062ded8e34a9035UL)) {
            // |x| > 150.9639755684199
            ah = __builtin_copysign(1.5707963267948966, x);
            al = __builtin_copysign(6.123233995736766e-17, x);
            if ((at >= 0x434d02967c31cdb5UL)) {
              // |x| >= 1.633123935319537e+16
              if ((at > ((ulong)0x7ff<<52))) return x + x; // NaN
              return ah + al;
            }
            h = -1.0/x;
          } else {
            // now 0.006624 <= |x| <= 150.9639755684199 thus 1<=i<=30
            ulong u = t.u & (~(ulong)0>>13);
            ulong ut = u>>(51-16), ut2 = ut*ut>>16;
            i = (long)((((ulong)c[i][0]<<16) + ut*c[i][1] - ut2*c[i][2])>>(16+9));
            double ta = __builtin_copysign(1.0, x)*A[i][0], id = __builtin_copysign(1.0, x)*(double)i;
            al = __builtin_copysign(1.0, x)*A[i][1] + 4.2111741079360304e-17*id;
            h = (x - ta)/(1 + x*ta);
            ah = 0.012271846303085088*id;
          }
          double h2 = h*h, h4 = h2*h2; // the C's f, ub and lb are f2, ub2 and lb2 here: C# forbids their names in the block above
          double f2 = (ch[0] + h2*ch[1]) + h4*(ch[2] + h2*ch[3]);
          al = __builtin_fma(h, f2, al);
          double e = h*8.743006318923108e-16;
          double ub2 = (al + e) + ah, lb2 = (al - e) + ah;
          if((ub2 == lb2)) return ub2;
          return as_atan_refine2(x, ub2);
        }
    }
}
