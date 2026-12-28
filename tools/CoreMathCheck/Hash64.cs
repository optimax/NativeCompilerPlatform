// CoreMathCheck's hash64: f64hash.cs's hashes from the core's classes compiled by Roslyn on the CLR (genhash64.py).
using System;

static class Hash64
{
    static readonly string[] DoubleNames = ["double.Acos", "double.Acosh", "double.Asin", "double.Asinh", "double.Atan", "double.Atanh", "double.Cbrt", "double.Cos", "double.Cosh", "double.Exp", "double.Log", "double.Log10", "double.Log2", "double.Sin", "double.Sinh", "double.Tan", "double.Tanh", "double.Atan2", "double.Pow", "double.Log(a, b)", "double.SinCos.Sin", "double.SinCos.Cos", "double.ReciprocalEstimate", "double.ReciprocalSqrtEstimate", "double.SinPi", "double.CosPi", "double.TanPi", "double.AcosPi", "double.AsinPi", "double.AtanPi", "double.Exp2", "double.Exp10", "double.ExpM1", "double.Exp2M1", "double.Exp10M1", "double.LogP1", "double.Log2P1", "double.Log10P1", "double.DegreesToRadians", "double.RadiansToDegrees", "double.Exp", "double.Cbrt", "double.Acosh", "double.Hypot", "double.RootN", "double.Atan2Pi", "double.Log(x, y)", "double.Pow", "double.SinCosPi.SinPi", "double.SinCosPi.CosPi", "G<double>.SinPi", "G<double>.Exp", "G<double>.Pow", "G<double>.Hypot", "G<double>.RootN", "G<double>.Atan2"];
    static readonly bool[] DoubleCanon = [false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, true, true, true, false, false, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true];
    static readonly string[] SingleNames = ["float.Log(a, b)", "float.SinCos.Sin", "float.SinCos.Cos", "float.ReciprocalEstimate", "float.ReciprocalSqrtEstimate", "float.SinPi", "float.CosPi", "float.TanPi", "float.AcosPi", "float.AsinPi", "float.AtanPi", "float.Exp2", "float.Exp10", "float.ExpM1", "float.Exp2M1", "float.Exp10M1", "float.LogP1", "float.Log2P1", "float.Log10P1", "float.DegreesToRadians", "float.RadiansToDegrees", "float.Exp", "float.Cbrt", "float.Acosh", "float.Hypot", "float.RootN", "float.Atan2Pi", "float.Log(x, y)", "float.Pow", "float.SinCosPi.SinPi", "float.SinCosPi.CosPi", "G<float>.SinPi", "G<float>.Exp", "G<float>.Pow", "G<float>.Hypot", "G<float>.RootN", "G<float>.Atan2"];
    static readonly bool[] SingleCanon = [true, false, false, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true];

    static double FD(int k, double x, double y, int n) => k switch
    {
        0 => NativeCore.StaticMathMembers.Acos(x),
        1 => NativeCore.StaticMathMembers.Acosh(x),
        2 => NativeCore.StaticMathMembers.Asin(x),
        3 => NativeCore.StaticMathMembers.Asinh(x),
        4 => NativeCore.StaticMathMembers.Atan(x),
        5 => NativeCore.StaticMathMembers.Atanh(x),
        6 => NativeCore.StaticMathMembers.Cbrt(x),
        7 => NativeCore.StaticMathMembers.Cos(x),
        8 => NativeCore.StaticMathMembers.Cosh(x),
        9 => NativeCore.StaticMathMembers.Exp(x),
        10 => NativeCore.StaticMathMembers.Log(x),
        11 => NativeCore.StaticMathMembers.Log10(x),
        12 => NativeCore.StaticMathMembers.Log2(x),
        13 => NativeCore.StaticMathMembers.Sin(x),
        14 => NativeCore.StaticMathMembers.Sinh(x),
        15 => NativeCore.StaticMathMembers.Tan(x),
        16 => NativeCore.StaticMathMembers.Tanh(x),
        17 => NativeCore.StaticMathMembers.Atan2(x, y),
        18 => NativeCore.StaticMathMembers.Pow(x, y),
        19 => NativeCore.StaticMathMembers.Log(x, y),
        20 => NativeCore.StaticMathMembers.SinCos(x).Sin,
        21 => NativeCore.StaticMathMembers.SinCos(x).Cos,
        22 => NativeCore.StaticMathMembers.ReciprocalEstimate(x),
        23 => NativeCore.StaticMathMembers.ReciprocalSqrtEstimate(x),
        24 => NativeCore.StaticDoubleMembers.SinPi(x),
        25 => NativeCore.StaticDoubleMembers.CosPi(x),
        26 => NativeCore.StaticDoubleMembers.TanPi(x),
        27 => NativeCore.StaticDoubleMembers.AcosPi(x),
        28 => NativeCore.StaticDoubleMembers.AsinPi(x),
        29 => NativeCore.StaticDoubleMembers.AtanPi(x),
        30 => NativeCore.StaticDoubleMembers.Exp2(x),
        31 => NativeCore.StaticDoubleMembers.Exp10(x),
        32 => NativeCore.StaticDoubleMembers.ExpM1(x),
        33 => NativeCore.StaticDoubleMembers.Exp2M1(x),
        34 => NativeCore.StaticDoubleMembers.Exp10M1(x),
        35 => NativeCore.StaticDoubleMembers.LogP1(x),
        36 => NativeCore.StaticDoubleMembers.Log2P1(x),
        37 => NativeCore.StaticDoubleMembers.Log10P1(x),
        38 => NativeCore.StaticDoubleMembers.DegreesToRadians(x),
        39 => NativeCore.StaticDoubleMembers.RadiansToDegrees(x),
        40 => NativeCore.StaticDoubleMembers.Exp(x),
        41 => NativeCore.StaticDoubleMembers.Cbrt(x),
        42 => NativeCore.StaticDoubleMembers.Acosh(x),
        43 => NativeCore.StaticDoubleMembers.Hypot(x, y),
        44 => NativeCore.StaticDoubleMembers.RootN(x, n),
        45 => NativeCore.StaticDoubleMembers.Atan2Pi(x, y),
        46 => NativeCore.StaticDoubleMembers.Log(x, y),
        47 => NativeCore.StaticDoubleMembers.Pow(x, y),
        48 => NativeCore.StaticDoubleMembers.SinCosPi(x).SinPi,
        49 => NativeCore.StaticDoubleMembers.SinCosPi(x).CosPi,
        50 => NativeCore.StaticDoubleMembers.SinPi(x),
        51 => NativeCore.StaticDoubleMembers.Exp(x),
        52 => NativeCore.StaticDoubleMembers.Pow(x, y),
        53 => NativeCore.StaticDoubleMembers.Hypot(x, y),
        54 => NativeCore.StaticDoubleMembers.RootN(x, n),
        _ => NativeCore.StaticDoubleMembers.Atan2(x, y),
    };

    static float FS(int k, float x, float y, int n) => k switch
    {
        0 => NativeCore.StaticMathFMembers.Log(x, y),
        1 => NativeCore.StaticMathFMembers.SinCos(x).Sin,
        2 => NativeCore.StaticMathFMembers.SinCos(x).Cos,
        3 => NativeCore.StaticMathFMembers.ReciprocalEstimate(x),
        4 => NativeCore.StaticMathFMembers.ReciprocalSqrtEstimate(x),
        5 => NativeCore.StaticSingleMembers.SinPi(x),
        6 => NativeCore.StaticSingleMembers.CosPi(x),
        7 => NativeCore.StaticSingleMembers.TanPi(x),
        8 => NativeCore.StaticSingleMembers.AcosPi(x),
        9 => NativeCore.StaticSingleMembers.AsinPi(x),
        10 => NativeCore.StaticSingleMembers.AtanPi(x),
        11 => NativeCore.StaticSingleMembers.Exp2(x),
        12 => NativeCore.StaticSingleMembers.Exp10(x),
        13 => NativeCore.StaticSingleMembers.ExpM1(x),
        14 => NativeCore.StaticSingleMembers.Exp2M1(x),
        15 => NativeCore.StaticSingleMembers.Exp10M1(x),
        16 => NativeCore.StaticSingleMembers.LogP1(x),
        17 => NativeCore.StaticSingleMembers.Log2P1(x),
        18 => NativeCore.StaticSingleMembers.Log10P1(x),
        19 => NativeCore.StaticSingleMembers.DegreesToRadians(x),
        20 => NativeCore.StaticSingleMembers.RadiansToDegrees(x),
        21 => NativeCore.StaticSingleMembers.Exp(x),
        22 => NativeCore.StaticSingleMembers.Cbrt(x),
        23 => NativeCore.StaticSingleMembers.Acosh(x),
        24 => NativeCore.StaticSingleMembers.Hypot(x, y),
        25 => NativeCore.StaticSingleMembers.RootN(x, n),
        26 => NativeCore.StaticSingleMembers.Atan2Pi(x, y),
        27 => NativeCore.StaticSingleMembers.Log(x, y),
        28 => NativeCore.StaticSingleMembers.Pow(x, y),
        29 => NativeCore.StaticSingleMembers.SinCosPi(x).SinPi,
        30 => NativeCore.StaticSingleMembers.SinCosPi(x).CosPi,
        31 => NativeCore.StaticSingleMembers.SinPi(x),
        32 => NativeCore.StaticSingleMembers.Exp(x),
        33 => NativeCore.StaticSingleMembers.Pow(x, y),
        34 => NativeCore.StaticSingleMembers.Hypot(x, y),
        35 => NativeCore.StaticSingleMembers.RootN(x, n),
        _ => NativeCore.StaticSingleMembers.Atan2(x, y),
    };

    public static void Run()
    {
        const uint N = 1u << 20;
        for (int k = 0; k < DoubleNames.Length; k++)
        {
            ulong h = 14695981039346656037UL;
            for (uint i = 0; i < N; i++)
            {
                ulong a = i * 0x9E3779B97F4A7C15UL, b = i * 0xC2B2AE3D27D4EB4FUL;
                double x = (i & 1) == 0 ? BitConverter.Int64BitsToDouble((long)a) : (long)(a >> 11) * (1.0 / 9007199254740992.0) * 20 - 10;
                double y = (i & 2) == 0 ? BitConverter.Int64BitsToDouble((long)b) : (long)(b >> 11) * (1.0 / 9007199254740992.0) * 20 - 10;
                if ((i & 7) == 5) y = (double)((int)(i % 81) - 40) / 4;
                int n = (int)(i % 9) - 4;
                double r = FD(k, x, y, n);
                ulong bits = (ulong)BitConverter.DoubleToInt64Bits(r);
                if (DoubleCanon[k] && double.IsNaN(r)) bits = 0x7FF8000000000000UL;
                h = (h ^ bits) * 1099511628211UL;
            }
            Console.WriteLine(DoubleNames[k] + " " + h.ToString("X16"));
        }
        for (int k = 0; k < SingleNames.Length; k++)
        {
            ulong h = 14695981039346656037UL;
            for (uint i = 0; i < N; i++)
            {
                uint a = i * 0x9E3779B1u, b = i * 0x85EBCA6Bu;
                float x = (i & 1) == 0 ? BitConverter.Int32BitsToSingle((int)a) : (int)(a >> 8) * (1.0f / 16777216.0f) * 20 - 10;
                float y = (i & 2) == 0 ? BitConverter.Int32BitsToSingle((int)b) : (int)(b >> 8) * (1.0f / 16777216.0f) * 20 - 10;
                if ((i & 7) == 5) y = (float)((int)(i % 81) - 40) / 4;
                int n = (int)(i % 9) - 4;
                float r = FS(k, x, y, n);
                uint bits = (uint)BitConverter.SingleToInt32Bits(r);
                if (SingleCanon[k] && float.IsNaN(r)) bits = 0x7FC00000u;
                h = (h ^ bits) * 1099511628211UL;
            }
            Console.WriteLine(SingleNames[k] + " " + h.ToString("X16"));
        }
    }
}
