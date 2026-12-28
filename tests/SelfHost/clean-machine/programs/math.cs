// The clean-machine check's program of the correctly rounded math library (Documents\architecture\core-math-library-v1-draft.md,
// section 11.4): the bits of Math's Sin, Cos, Tan, Exp, Log, Pow and Atan2, and of MathF's, which the core takes from the
// layout's bin\CoreMath.nlib, at arguments where the CLR's (Windows' UCRT's) results are correctly rounded too, so that the
// CLR's run of it is the expected output (NativeExecution's math-transcendental agrees with the CLR at these).
using System;
static class Program
{
    static string B(double v) => BitConverter.DoubleToInt64Bits(v).ToString("X16");
    static string B(float v) => BitConverter.SingleToInt32Bits(v).ToString("X8");

    static int Main()
    {
        double[] xs = [0.5, -0.5, 0.25, 0.75, 0.1];
        double[] logs = [0.5, 0.25, 0.75, 0.1, 0.9];
        (double Y, double X)[] pairs = [(1, 2), (-3, 4), (0.5, -0.25), (10, 0.1)];
        for (int i = 0; i < xs.Length; i++)
            Console.WriteLine("double " + i + ": " + B(Math.Sin(xs[i])) + " " + B(Math.Cos(xs[i])) + " " + B(Math.Tan(xs[i])) + " " + B(Math.Exp(xs[i])) + " " + B(Math.Log(logs[i])));
        for (int i = 0; i < pairs.Length; i++)
            Console.WriteLine("double pair " + i + ": " + B(Math.Pow(pairs[i].Y, pairs[i].X)) + " " + B(Math.Atan2(pairs[i].Y, pairs[i].X)));
        Console.WriteLine("double Atan2(-1, -1): " + B(Math.Atan2(-1, -1)));
        for (int i = 0; i < xs.Length; i++)
        {
            float x = (float)xs[i], l = (float)logs[i];
            Console.WriteLine("float " + i + ": " + B(MathF.Sin(x)) + " " + B(MathF.Cos(x)) + " " + B(MathF.Tan(x)) + " " + B(MathF.Exp(x)) + " " + B(MathF.Log(l)));
        }
        for (int i = 0; i < pairs.Length; i++)
        {
            float y = (float)pairs[i].Y, x = (float)pairs[i].X;
            Console.WriteLine("float pair " + i + ": " + B(MathF.Pow(y, x)) + " " + B(MathF.Atan2(y, x)));
        }
        Console.WriteLine("float Atan2(-1, -1): " + B(MathF.Atan2(-1f, -1f)));
        return 7;
    }
}
