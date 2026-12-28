// Ported from CORE-MATH (https://core-math.gitlabpages.inria.fr/), src/binary32/exp/expf.c at f361059, for the core's functions of
// Math and MathF (TO-DO "Native C#: Math's Transcendental Functions"; runtime\CoreMath\README.md). Its notice:
//
// Correctly-rounded natural exponential function for binary32 value.
//
// Copyright (c) 2023-2025 Alexei Sibidanov.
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

    public static unsafe class CoreMathExpf
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        public static float cr_expf(float x){
          DoubleTable c = new DoubleTable(Intrinsics.ConstantData("\u39EF\uFEFA\u2E42\u3FE6\uC58F\uFF82\uBFBD\u3FCE\uE0ED\uD702\u6B08\u3FAC\u2E5E\u6FB9\uB2AB\u3F83\u4203\uE6D5\uD886\u3F55\uE6EF\u6B8C\u3097\u3F24")); /* double c[]: 6 values */
          DoubleTable b = new DoubleTable(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\uC4E7\uFEF4\u2E42\u3FE6\uF475\uB232\uBFD1\u3FCE\uCD93\u384E\u6B19\u3FAC")); /* double b[]: 4 values */
          UInt64Table tb = new UInt64Table(Intrinsics.ConstantData("\u0000\u0000\u0000\u3FF0\u8061\u3E77\u2C9A\u3FF0\u8574\uD315\u59B0\u3FF0\u9BC8\u1875\u8745\u3FF0\u890F\u6CF9\uB558\u3FF0\uD1A2\u32D3\uE3EC\u3FF0\u5B51\uD012\u1301\u3FF1\u2DE0\uAEA9\u429A\u3FF1\u517B\u3C7D\u72B8\u3FF1\uCB75\uEB6F\uA35B\u3FF1\uB9AA\u3168\uD487\u3FF1\u8CD6\u8862\u063B\u3FF2\u6238\u6E75\u387A\u3FF2\u7CDD\u65E2\u6B45\u3FF2\uDEE1\uF51F\u9E9D\u3FF2\u030B\uA6E4\uD285\u3FF2\uB715\u0A31\u06FE\u3FF3\u16FF\uB264\u3C08\u3FF3\uA9CB\u373A\u71A7\u3FF3\u9FF7\u34E5\uA7DB\u3FF3\u3422\u4C12\uDEA6\u3FF3\u2E2A\u21F7\u160A\u3FF4\u892D\u6061\u4E08\u3FF4\u3CD0\uB5C1\u86A2\u3FF4\u2A27\uD536\uBFDA\u3FF4\u2CA7\u769D\uF9B2\u3FF4\u4F82\u569D\u342B\u3FF5\u27DA\u36B5\u6F47\u3FF5\u5429\uDD48\uAB07\u3FF5\u2148\u15AD\uE76F\u3FF5\u5585\uB03A\u247E\u3FF6\u2225\u8255\u6238\u3FF6\u3BCD\u667F\uA09E\u3FF6\u1A2F\u3C65\uDFB2\u3FF6\u5F74\uE8EC\u1F75\u3FF7\u67C9\u5642\u5FEB\u3FF7\u0187\u73EB\uA114\u3FF7\u4E62\u36CF\uE2F3\u3FF7\uCE13\u994C\u2589\u3FF8\u92ED\u9B44\u68D9\u3FF8\uA0DB\u422A\uACE5\u3FF8\u7736\u9915\uF1AE\u3FF8\uC5E5\uB0CD\u3737\u3FF9\u4E50\u9FDE\u7D82\u3FF9\uF090\u82A3\uC491\u3FF9\uE565\u7B5D\u0C66\u3FFA\u255D\uB23E\u5503\u3FFA\uFDBF\u5579\u9E6B\u3FFA\uD3AD\u995A\uE89F\u3FFA\u15FB\uB84F\u33A2\u3FFB\u5E47\uF2FB\u7F76\u3FFB\uC1D2\u904B\uCC1E\u3FFB\u529C\uDD85\u199B\u3FFC\uD14B\u2E57\u67F1\u3FFC\u9069\uDCEF\uB720\u3FFC\u897C\u4A07\u072D\u3FFD\uA487\uDCFB\u5818\u3FFD\u3285\u03DB\uA9E6\u3FFD\u9B5F\u337B\uFC97\u3FFD\u3FF6\uE78B\u502E\u3FFE\u90DA\uA2A4\uA4AF\u3FFE\u5A27\uEE61\uFA1B\u3FFE\u4540\u5B6E\u5076\u3FFF\u90D8\u819E\uA7C1\u3FFF")); /* ulong tb[]: 64 values */
          const double iln2 = 1.4426950408889634, big = 105553116266496.0;
          b32u32_u t = new() { f = x};
          double z = x, a = iln2*z;
          b64u64_u u = new() { f = a + big};
          uint ux = t.u<<1;
          if ((ux>0x8562e42eu || ux<0x6f93813eu)){
            // |x| > 88.72283172607422 or x=nan or |x| < 2.405076338618528e-05
            if((ux<0x6f93813eu)) // |x| < 2.405076338618528e-05
              return (float)(1.0 + z*(1 + z*0.5));
            if(ux >= 0xffu<<24) { // x is inf or nan
              if(ux > 0xffu<<24) return x + x; // x = nan
              FloatTable ir = new FloatTable(Intrinsics.ConstantData("\u0000\u7F80\u0000\u0000")); /* float ir[]: 2 values */
              return ir[t.u>>31]; // x = +-inf
            }
            if(t.u>0xc2ce8ec0u){ // x < -103.27880859375
              double y = 1.401298464324817e-45 + (z + 103.27892990343184)*1.0108231726433641e-45;
              y = __builtin_fmax(y, 3.503246160812043e-46);
              float r0 = (float)y; // the C's r, in its own block
              return r0;
            }
            if((t.u>>31) == 0 && t.u>0x42b17217u){ // x > 88.72283172607422
              float r1 = 1.7014118346046923e+38f * 1.7014118346046923e+38f; // the C's r, in its own block
              return r1;
            }
          }
          double ia = big - u.f, h = a + ia;
          b64u64_u sv = new() { u = tb[u.u&0x3f] + ((u.u>>6)<<52)};
          double h2 = h*h, r = ((b[0] + h*b[1]) + h2*(b[2] + h*(b[3])))*sv.f;
          float ub = (float)r, lb = (float)(r - r*1.45e-10);
          if((ub != lb)){
            const double iln2h = 1.442695040255785, iln2l = 6.331784189566044e-10;
            h = (iln2h*z + ia) + iln2l*z;
            double s = sv.f;
            h2 = h*h;
            double w = s*h;
            r = s + w*((c[0] + h*c[1]) + h2*((c[2] + h*c[3]) + h2*(c[4] + h*c[5])));
            ub = (float)r;
          }
          return ub;
        }
    }
}
