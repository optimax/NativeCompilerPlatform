// CoreMathCheck's "show": inputs for NativeExecution's tests. For each function, the candidate inputs at which the CLR's (UCRT's)
// result is the core's (so that a test agreeing with the CLR may print them), and the first random input at which they
// differ, with the core's bits (for the native test that checks the correctly rounded result).
using System;
using System.Collections.Generic;
using System.Linq;

static class Show
{
    static readonly double[] Candidates = [0.5, -0.5, 0.25, 0.75, 0.1, 0.9, 1.5, 2, 3, 10, 100, 0.001, 7.25, 1e6, 0.3, -2.5, 42];
    static readonly (double, double)[] Pairs = [(1, 2), (-3, 4), (0.5, -0.25), (10, 0.1), (-1, -1), (2, 0.5), (1.5, 2.5), (0.9, 100), (3, -1.5), (7, 1 / 3.0), (2.5, 3)];

    static bool InDomain(string f, double x) => f switch
    {
        "Acos" or "Asin" => Math.Abs(x) <= 1,
        "Atanh" => Math.Abs(x) < 1,
        "Acosh" => x >= 1,
        "Log" or "Log10" or "Log2" => x > 0,
        "Cosh" or "Sinh" or "Exp" => Math.Abs(x) < 700,
        _ => true,
    };

    static readonly string[] Unary = ["Acos", "Acosh", "Asin", "Asinh", "Atan", "Atanh", "Cbrt", "Cos", "Cosh", "Exp", "Log", "Log10", "Log2", "Sin", "Sinh", "Tan", "Tanh"];

    static double CoreD(string f, double x, double y) => f switch
    {
        "Acos" => NativeCore.StaticMathMembers.Acos(x), "Acosh" => NativeCore.StaticMathMembers.Acosh(x), "Asin" => NativeCore.StaticMathMembers.Asin(x),
        "Asinh" => NativeCore.StaticMathMembers.Asinh(x), "Atan" => NativeCore.StaticMathMembers.Atan(x), "Atanh" => NativeCore.StaticMathMembers.Atanh(x),
        "Cbrt" => NativeCore.StaticMathMembers.Cbrt(x), "Cos" => NativeCore.StaticMathMembers.Cos(x), "Cosh" => NativeCore.StaticMathMembers.Cosh(x),
        "Exp" => NativeCore.StaticMathMembers.Exp(x), "Log" => NativeCore.StaticMathMembers.Log(x), "Log10" => NativeCore.StaticMathMembers.Log10(x),
        "Log2" => NativeCore.StaticMathMembers.Log2(x), "Sin" => NativeCore.StaticMathMembers.Sin(x), "Sinh" => NativeCore.StaticMathMembers.Sinh(x),
        "Tan" => NativeCore.StaticMathMembers.Tan(x), "Tanh" => NativeCore.StaticMathMembers.Tanh(x), "Atan2" => NativeCore.StaticMathMembers.Atan2(x, y),
        _ => NativeCore.StaticMathMembers.Pow(x, y),
    };

    static double ClrD(string f, double x, double y) => f switch
    {
        "Acos" => Math.Acos(x), "Acosh" => Math.Acosh(x), "Asin" => Math.Asin(x), "Asinh" => Math.Asinh(x), "Atan" => Math.Atan(x),
        "Atanh" => Math.Atanh(x), "Cbrt" => Math.Cbrt(x), "Cos" => Math.Cos(x), "Cosh" => Math.Cosh(x), "Exp" => Math.Exp(x),
        "Log" => Math.Log(x), "Log10" => Math.Log10(x), "Log2" => Math.Log2(x), "Sin" => Math.Sin(x), "Sinh" => Math.Sinh(x),
        "Tan" => Math.Tan(x), "Tanh" => Math.Tanh(x), "Atan2" => Math.Atan2(x, y), _ => Math.Pow(x, y),
    };

    static float CoreF(string f, float x, float y) => f switch
    {
        "Acos" => NativeCore.StaticMathFMembers.Acos(x), "Acosh" => NativeCore.StaticMathFMembers.Acosh(x), "Asin" => NativeCore.StaticMathFMembers.Asin(x),
        "Asinh" => NativeCore.StaticMathFMembers.Asinh(x), "Atan" => NativeCore.StaticMathFMembers.Atan(x), "Atanh" => NativeCore.StaticMathFMembers.Atanh(x),
        "Cbrt" => NativeCore.StaticMathFMembers.Cbrt(x), "Cos" => NativeCore.StaticMathFMembers.Cos(x), "Cosh" => NativeCore.StaticMathFMembers.Cosh(x),
        "Exp" => NativeCore.StaticMathFMembers.Exp(x), "Log" => NativeCore.StaticMathFMembers.Log(x), "Log10" => NativeCore.StaticMathFMembers.Log10(x),
        "Log2" => NativeCore.StaticMathFMembers.Log2(x), "Sin" => NativeCore.StaticMathFMembers.Sin(x), "Sinh" => NativeCore.StaticMathFMembers.Sinh(x),
        "Tan" => NativeCore.StaticMathFMembers.Tan(x), "Tanh" => NativeCore.StaticMathFMembers.Tanh(x), "Atan2" => NativeCore.StaticMathFMembers.Atan2(x, y),
        _ => NativeCore.StaticMathFMembers.Pow(x, y),
    };

    static float ClrF(string f, float x, float y) => f switch
    {
        "Acos" => MathF.Acos(x), "Acosh" => MathF.Acosh(x), "Asin" => MathF.Asin(x), "Asinh" => MathF.Asinh(x), "Atan" => MathF.Atan(x),
        "Atanh" => MathF.Atanh(x), "Cbrt" => MathF.Cbrt(x), "Cos" => MathF.Cos(x), "Cosh" => MathF.Cosh(x), "Exp" => MathF.Exp(x),
        "Log" => MathF.Log(x), "Log10" => MathF.Log10(x), "Log2" => MathF.Log2(x), "Sin" => MathF.Sin(x), "Sinh" => MathF.Sinh(x),
        "Tan" => MathF.Tan(x), "Tanh" => MathF.Tanh(x), "Atan2" => MathF.Atan2(x, y), _ => MathF.Pow(x, y),
    };

    static string D(double v) => v.ToString("R");
    static string F(float v) => v.ToString("R") + "f";

    public static void Run()
    {
        var functions = Unary.Concat(["Atan2", "Pow"]).ToArray();
        Console.WriteLine("// agreeing inputs (double)");
        foreach (var f in functions)
        {
            var args = new List<string>();
            if (f is "Atan2" or "Pow")
            {
                foreach (var (x, y) in Pairs)
                    if (BitConverter.DoubleToInt64Bits(CoreD(f, x, y)) == BitConverter.DoubleToInt64Bits(ClrD(f, x, y)) && args.Count < 5) args.Add($"({D(x)}, {D(y)})");
            }
            else
                foreach (var x in Candidates)
                    if (InDomain(f, x) && BitConverter.DoubleToInt64Bits(CoreD(f, x, 0)) == BitConverter.DoubleToInt64Bits(ClrD(f, x, 0)) && args.Count < 5) args.Add(D(x));
            Console.WriteLine($"{f}: {string.Join(", ", args)}");
        }
        Console.WriteLine("// agreeing inputs (float)");
        foreach (var f in functions)
        {
            var args = new List<string>();
            if (f is "Atan2" or "Pow")
            {
                foreach (var (x, y) in Pairs)
                    if (BitConverter.SingleToInt32Bits(CoreF(f, (float)x, (float)y)) == BitConverter.SingleToInt32Bits(ClrF(f, (float)x, (float)y)) && args.Count < 5) args.Add($"({F((float)x)}, {F((float)y)})");
            }
            else
                foreach (var x in Candidates)
                    if (InDomain(f, x) && BitConverter.SingleToInt32Bits(CoreF(f, (float)x, 0)) == BitConverter.SingleToInt32Bits(ClrF(f, (float)x, 0)) && args.Count < 5) args.Add(F((float)x));
            Console.WriteLine($"{f}: {string.Join(", ", args)}");
        }
        Console.WriteLine("// differing inputs: name, x, y, the core's bits, the CLR's bits");
        var random = new Random(12345);
        foreach (var f in functions)
        {
            for (int tries = 0; tries < 10_000_000; tries++)
            {
                double x = random.NextDouble() * 4 - 2, y = random.NextDouble() * 6 - 3;
                if (f is "Acosh") x = 1 + random.NextDouble() * 3;
                if (f is "Log" or "Log10" or "Log2" or "Pow") x = random.NextDouble() * 10;
                if (f is "Acos" or "Asin" or "Atanh") x = random.NextDouble() * 2 - 1;
                double c = CoreD(f, x, y), r = ClrD(f, x, y);
                if (BitConverter.DoubleToInt64Bits(c) != BitConverter.DoubleToInt64Bits(r))
                {
                    Console.WriteLine($"double {f} {D(x)} {D(y)} 0x{BitConverter.DoubleToInt64Bits(c):X16} 0x{BitConverter.DoubleToInt64Bits(r):X16}");
                    break;
                }
            }
        }
        foreach (var f in functions)
        {
            for (int tries = 0; tries < 10_000_000; tries++)
            {
                float x = (float)(random.NextDouble() * 4 - 2), y = (float)(random.NextDouble() * 6 - 3);
                if (f is "Acosh") x = (float)(1 + random.NextDouble() * 3);
                if (f is "Log" or "Log10" or "Log2" or "Pow") x = (float)(random.NextDouble() * 10);
                if (f is "Acos" or "Asin" or "Atanh") x = (float)(random.NextDouble() * 2 - 1);
                float c = CoreF(f, x, y), r = ClrF(f, x, y);
                if (BitConverter.SingleToInt32Bits(c) != BitConverter.SingleToInt32Bits(r))
                {
                    Console.WriteLine($"float {f} {F(x)} {F(y)} 0x{BitConverter.SingleToInt32Bits(c):X8} 0x{BitConverter.SingleToInt32Bits(r):X8}");
                    break;
                }
            }
        }
    }
}
