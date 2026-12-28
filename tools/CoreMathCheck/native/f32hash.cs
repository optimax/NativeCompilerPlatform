// MathF's transcendental functions natively: a hash of each one's result bits over 4M inputs spread over all floats,
// which CoreMathCheck's "hash32" mode computes from CORE-MATH's C. Two arguments' NaN results hash as one NaN (their payload is the
// compiler's choice).
using System;

static class Program
{
    static readonly string[] Names = ["acosf", "acoshf", "asinf", "asinhf", "atanf", "atanhf", "cbrtf", "cosf", "coshf", "expf",
        "logf", "log10f", "log2f", "sinf", "sinhf", "tanf", "tanhf", "atan2f", "powf"];

    static float F(int k, float x, float y) => k switch
    {
        0 => MathF.Acos(x), 1 => MathF.Acosh(x), 2 => MathF.Asin(x), 3 => MathF.Asinh(x), 4 => MathF.Atan(x), 5 => MathF.Atanh(x),
        6 => MathF.Cbrt(x), 7 => MathF.Cos(x), 8 => MathF.Cosh(x), 9 => MathF.Exp(x), 10 => MathF.Log(x), 11 => MathF.Log10(x),
        12 => MathF.Log2(x), 13 => MathF.Sin(x), 14 => MathF.Sinh(x), 15 => MathF.Tan(x), 16 => MathF.Tanh(x),
        17 => MathF.Atan2(x, y), _ => MathF.Pow(x, y),
    };

    static void Main()
    {
        for (int k = 0; k < Names.Length; k++)
        {
            ulong h = 14695981039346656037UL;
            for (uint i = 0; i < (1u << 22); i++)
            {
                float x = BitConverter.UInt32BitsToSingle(i * 0x9E3779B1u), y = BitConverter.UInt32BitsToSingle(i * 0x85EBCA6Bu);
                if (k == 18 && (i & 3) == 0) y = (float)((int)(i % 81) - 40) / 4;
                float r = F(k, x, y);
                uint bits = BitConverter.SingleToUInt32Bits(r);
                if (k >= 17 && float.IsNaN(r)) bits = 0x7FC00000u;
                h = (h ^ bits) * 1099511628211UL;
            }
            Console.WriteLine(Names[k] + " " + h.ToString("X16"));
        }
    }
}
