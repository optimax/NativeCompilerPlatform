// Math's double transcendental functions, double's and float's generic math members, and the generic members through a
// type parameter, natively: a hash of each one's result bits over 1M inputs (half spread over all values, half in
// [-10, 10)), which CoreMathCheck's "hash64" mode computes on the CLR (genhash64.py writes both). A NaN result of a member
// that .NET computes from others, or of two arguments, hashes as one NaN: its payload is the compiler's choice.
using System;
using System.Numerics;

static class G
{
    public static T SinPi<T>(T x) where T : ITrigonometricFunctions<T> => T.SinPi(x);
    public static T Exp<T>(T x) where T : IExponentialFunctions<T> => T.Exp(x);
    public static T Pow<T>(T x, T y) where T : IPowerFunctions<T> => T.Pow(x, y);
    public static T Hypot<T>(T x, T y) where T : IRootFunctions<T> => T.Hypot(x, y);
    public static T RootN<T>(T x, int n) where T : IRootFunctions<T> => T.RootN(x, n);
    public static T Atan2<T>(T x, T y) where T : IFloatingPointIeee754<T> => T.Atan2(x, y);
}

static class Program
{
    static readonly string[] DoubleNames = ["double.Acos", "double.Acosh", "double.Asin", "double.Asinh", "double.Atan", "double.Atanh", "double.Cbrt", "double.Cos", "double.Cosh", "double.Exp", "double.Log", "double.Log10", "double.Log2", "double.Sin", "double.Sinh", "double.Tan", "double.Tanh", "double.Atan2", "double.Pow", "double.Log(a, b)", "double.SinCos.Sin", "double.SinCos.Cos", "double.ReciprocalEstimate", "double.ReciprocalSqrtEstimate", "double.SinPi", "double.CosPi", "double.TanPi", "double.AcosPi", "double.AsinPi", "double.AtanPi", "double.Exp2", "double.Exp10", "double.ExpM1", "double.Exp2M1", "double.Exp10M1", "double.LogP1", "double.Log2P1", "double.Log10P1", "double.DegreesToRadians", "double.RadiansToDegrees", "double.Exp", "double.Cbrt", "double.Acosh", "double.Hypot", "double.RootN", "double.Atan2Pi", "double.Log(x, y)", "double.Pow", "double.SinCosPi.SinPi", "double.SinCosPi.CosPi", "G<double>.SinPi", "G<double>.Exp", "G<double>.Pow", "G<double>.Hypot", "G<double>.RootN", "G<double>.Atan2"];
    static readonly bool[] DoubleCanon = [false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, true, true, true, false, false, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true];
    static readonly string[] SingleNames = ["float.Log(a, b)", "float.SinCos.Sin", "float.SinCos.Cos", "float.ReciprocalEstimate", "float.ReciprocalSqrtEstimate", "float.SinPi", "float.CosPi", "float.TanPi", "float.AcosPi", "float.AsinPi", "float.AtanPi", "float.Exp2", "float.Exp10", "float.ExpM1", "float.Exp2M1", "float.Exp10M1", "float.LogP1", "float.Log2P1", "float.Log10P1", "float.DegreesToRadians", "float.RadiansToDegrees", "float.Exp", "float.Cbrt", "float.Acosh", "float.Hypot", "float.RootN", "float.Atan2Pi", "float.Log(x, y)", "float.Pow", "float.SinCosPi.SinPi", "float.SinCosPi.CosPi", "G<float>.SinPi", "G<float>.Exp", "G<float>.Pow", "G<float>.Hypot", "G<float>.RootN", "G<float>.Atan2"];
    static readonly bool[] SingleCanon = [true, false, false, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true, true];

    static double FD(int k, double x, double y, int n) => k switch
    {
        0 => Math.Acos(x),
        1 => Math.Acosh(x),
        2 => Math.Asin(x),
        3 => Math.Asinh(x),
        4 => Math.Atan(x),
        5 => Math.Atanh(x),
        6 => Math.Cbrt(x),
        7 => Math.Cos(x),
        8 => Math.Cosh(x),
        9 => Math.Exp(x),
        10 => Math.Log(x),
        11 => Math.Log10(x),
        12 => Math.Log2(x),
        13 => Math.Sin(x),
        14 => Math.Sinh(x),
        15 => Math.Tan(x),
        16 => Math.Tanh(x),
        17 => Math.Atan2(x, y),
        18 => Math.Pow(x, y),
        19 => Math.Log(x, y),
        20 => Math.SinCos(x).Sin,
        21 => Math.SinCos(x).Cos,
        22 => Math.ReciprocalEstimate(x),
        23 => Math.ReciprocalSqrtEstimate(x),
        24 => double.SinPi(x),
        25 => double.CosPi(x),
        26 => double.TanPi(x),
        27 => double.AcosPi(x),
        28 => double.AsinPi(x),
        29 => double.AtanPi(x),
        30 => double.Exp2(x),
        31 => double.Exp10(x),
        32 => double.ExpM1(x),
        33 => double.Exp2M1(x),
        34 => double.Exp10M1(x),
        35 => double.LogP1(x),
        36 => double.Log2P1(x),
        37 => double.Log10P1(x),
        38 => double.DegreesToRadians(x),
        39 => double.RadiansToDegrees(x),
        40 => double.Exp(x),
        41 => double.Cbrt(x),
        42 => double.Acosh(x),
        43 => double.Hypot(x, y),
        44 => double.RootN(x, n),
        45 => double.Atan2Pi(x, y),
        46 => double.Log(x, y),
        47 => double.Pow(x, y),
        48 => double.SinCosPi(x).SinPi,
        49 => double.SinCosPi(x).CosPi,
        50 => G.SinPi(x),
        51 => G.Exp(x),
        52 => G.Pow(x, y),
        53 => G.Hypot(x, y),
        54 => G.RootN(x, n),
        _ => G.Atan2(x, y),
    };

    static float FS(int k, float x, float y, int n) => k switch
    {
        0 => MathF.Log(x, y),
        1 => MathF.SinCos(x).Sin,
        2 => MathF.SinCos(x).Cos,
        3 => MathF.ReciprocalEstimate(x),
        4 => MathF.ReciprocalSqrtEstimate(x),
        5 => float.SinPi(x),
        6 => float.CosPi(x),
        7 => float.TanPi(x),
        8 => float.AcosPi(x),
        9 => float.AsinPi(x),
        10 => float.AtanPi(x),
        11 => float.Exp2(x),
        12 => float.Exp10(x),
        13 => float.ExpM1(x),
        14 => float.Exp2M1(x),
        15 => float.Exp10M1(x),
        16 => float.LogP1(x),
        17 => float.Log2P1(x),
        18 => float.Log10P1(x),
        19 => float.DegreesToRadians(x),
        20 => float.RadiansToDegrees(x),
        21 => float.Exp(x),
        22 => float.Cbrt(x),
        23 => float.Acosh(x),
        24 => float.Hypot(x, y),
        25 => float.RootN(x, n),
        26 => float.Atan2Pi(x, y),
        27 => float.Log(x, y),
        28 => float.Pow(x, y),
        29 => float.SinCosPi(x).SinPi,
        30 => float.SinCosPi(x).CosPi,
        31 => G.SinPi(x),
        32 => G.Exp(x),
        33 => G.Pow(x, y),
        34 => G.Hypot(x, y),
        35 => G.RootN(x, n),
        _ => G.Atan2(x, y),
    };

    static void Main()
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
