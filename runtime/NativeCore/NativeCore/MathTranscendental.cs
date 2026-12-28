// The transcendental members of System.Math and System.MathF that the core implements (TO-DO "Native C#: Math's Transcendental
// Functions"): CORE-MATH's correctly rounded functions, ported into the CoreMath library (runtime\CoreMath), which the core
// calls by qualified names, with no using directive, so that none of the library's names meets one of the core's. .NET takes
// them from the C runtime (Windows' UCRT), whose results agree with these wherever they are correctly rounded and differ from
// them in the last bit where they are not (the language reference, 14.3). Log(a, newBase), SinCos and the estimates are .NET's
// own code.
#nullable enable

namespace NativeCore
{
    using System;

    static partial class StaticMathMembers
    {
        public static double Acos(double d) => CoreMath.CoreMathAcos.cr_acos(d);
        public static double Acosh(double d) => CoreMath.CoreMathAcosh.cr_acosh(d);
        public static double Asin(double d) => CoreMath.CoreMathAsin.cr_asin(d);
        public static double Asinh(double d) => CoreMath.CoreMathAsinh.cr_asinh(d);
        public static double Atan(double d) => CoreMath.CoreMathAtan.cr_atan(d);
        public static double Atan2(double y, double x) => CoreMath.CoreMathAtan2.cr_atan2(y, x);
        public static double Atanh(double d) => CoreMath.CoreMathAtanh.cr_atanh(d);
        public static double Cbrt(double d) => CoreMath.CoreMathCbrt.cr_cbrt(d);
        public static double Cos(double d) => CoreMath.CoreMathCos.cr_cos(d);
        public static double Cosh(double value) => CoreMath.CoreMathCosh.cr_cosh(value);
        public static double Exp(double d) => CoreMath.CoreMathExp.cr_exp(d);
        public static double Log(double d) => CoreMath.CoreMathLog.cr_log(d);
        public static double Log10(double d) => CoreMath.CoreMathLog10.cr_log10(d);
        public static double Log2(double x) => CoreMath.CoreMathLog2.cr_log2(x);
        public static double Pow(double x, double y) => CoreMath.CoreMathPow.cr_pow(x, y);
        public static double Sin(double a) => CoreMath.CoreMathSin.cr_sin(a);
        public static double Sinh(double value) => CoreMath.CoreMathSinh.cr_sinh(value);
        public static double Tan(double a) => CoreMath.CoreMathTan.cr_tan(a);
        public static double Tanh(double value) => CoreMath.CoreMathTanh.cr_tanh(value);

        /// <summary>The sine and the cosine, each as Sin and Cos give it.</summary>
        public static (double Sin, double Cos) SinCos(double x) => (Sin(x), Cos(x));

        /// <summary>The logarithm of a in base newBase, as .NET's: a NaN argument's payload kept, NaN for base 1, 0 and +∞ (but 1 of a = 1).</summary>
        public static double Log(double a, double newBase)
        {
            if (double.IsNaN(a)) return a;
            if (double.IsNaN(newBase)) return newBase;
            if (newBase == 1) return double.NaN;
            if (a != 1 && (newBase == 0 || double.IsPositiveInfinity(newBase))) return double.NaN;
            return Log(a) / Log(newBase);
        }

        /// <summary>1 / d: .NET's estimate on hardware without its own instruction (RCPPS's differs between processors).</summary>
        public static double ReciprocalEstimate(double d) => 1.0 / d;

        /// <summary>1 / Sqrt(d): .NET's estimate on hardware without its own instruction (RSQRTPS's differs between processors).</summary>
        public static double ReciprocalSqrtEstimate(double d) => 1.0 / Sqrt(d);
    }

    static partial class StaticMathFMembers
    {
        public static float Acos(float x) => CoreMath.CoreMathAcosf.cr_acosf(x);
        public static float Acosh(float x) => CoreMath.CoreMathAcoshf.cr_acoshf(x);
        public static float Asin(float x) => CoreMath.CoreMathAsinf.cr_asinf(x);
        public static float Asinh(float x) => CoreMath.CoreMathAsinhf.cr_asinhf(x);
        public static float Atan(float x) => CoreMath.CoreMathAtanf.cr_atanf(x);
        public static float Atan2(float y, float x) => CoreMath.CoreMathAtan2f.cr_atan2f(y, x);
        public static float Atanh(float x) => CoreMath.CoreMathAtanhf.cr_atanhf(x);
        public static float Cbrt(float x) => CoreMath.CoreMathCbrtf.cr_cbrtf(x);
        public static float Cos(float x) => CoreMath.CoreMathCosf.cr_cosf(x);
        public static float Cosh(float x) => CoreMath.CoreMathCoshf.cr_coshf(x);
        public static float Exp(float x) => CoreMath.CoreMathExpf.cr_expf(x);
        public static float Log(float x) => CoreMath.CoreMathLogf.cr_logf(x);
        public static float Log10(float x) => CoreMath.CoreMathLog10f.cr_log10f(x);
        public static float Log2(float x) => CoreMath.CoreMathLog2f.cr_log2f(x);
        public static float Pow(float x, float y) => CoreMath.CoreMathPowf.cr_powf(x, y);
        public static float Sin(float x) => CoreMath.CoreMathSinf.cr_sinf(x);
        public static float Sinh(float x) => CoreMath.CoreMathSinhf.cr_sinhf(x);
        public static float Tan(float x) => CoreMath.CoreMathTanf.cr_tanf(x);
        public static float Tanh(float x) => CoreMath.CoreMathTanhf.cr_tanhf(x);

        /// <summary>The sine and the cosine, each as Sin and Cos give it.</summary>
        public static (float Sin, float Cos) SinCos(float x) => (Sin(x), Cos(x));

        /// <summary>The logarithm of x in base y, as .NET's: a NaN argument's payload kept, NaN for base 1, 0 and +∞ (but 1 of x = 1).</summary>
        public static float Log(float x, float y)
        {
            if (float.IsNaN(x)) return x;
            if (float.IsNaN(y)) return y;
            if (y == 1) return float.NaN;
            if (x != 1 && (y == 0 || float.IsPositiveInfinity(y))) return float.NaN;
            return Log(x) / Log(y);
        }

        /// <summary>1 / x: .NET's estimate on hardware without its own instruction (RCPSS's differs between processors).</summary>
        public static float ReciprocalEstimate(float x) => 1.0f / x;

        /// <summary>1 / Sqrt(x): .NET's estimate on hardware without its own instruction (RSQRTSS's differs between processors).</summary>
        public static float ReciprocalSqrtEstimate(float x) => 1.0f / Sqrt(x);
    }
}
