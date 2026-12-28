// The benchmark of Math's and MathF's functions that tools\MathSpeed runs on the CLR, in its own process, and natively,
// compiled by ncs with NativeMain.cs (TO-DO "Native C#: The Core's Math at Speed"). Each function is called on 4,096
// inputs of its usual domain, as many times as fill about 20 ms, five times over: its time is the least of the five, in
// nanoseconds a call. A row's sum goes into Sink, so that no call is left out as unused.
//
// A pass gets its inputs as parameters, never as captured locals or static fields: natively, an array read through a
// closure's field or a static field costs as much as a fast function, which would hide the functions' own times.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

static class MathBench
{
    const int Count = 4096;
    public static double Sink;

    static double[] Doubles(double low, double high, ulong seed)
    {
        var values = new double[Count];
        ulong s = seed;
        for (int i = 0; i < Count; i++)
        {
            s ^= s << 13; s ^= s >> 7; s ^= s << 17;
            values[i] = low + (high - low) * ((s >> 11) * (1.0 / 9007199254740992.0));
        }
        return values;
    }

    static float[] Singles(double[] values)
    {
        var singles = new float[values.Length];
        for (int i = 0; i < values.Length; i++) singles[i] = (float)values[i];
        return singles;
    }

    /// <summary>The least time of five, in nanoseconds a call, of a pass over the inputs repeated to about 20 ms.</summary>
    static double Measure<T>(T[] x, T[] y, Func<T[], T[], double> pass)
    {
        Sink += pass(x, y);
        var watch = Stopwatch.StartNew();
        int passes = 1;
        while (true)
        {
            watch.Restart();
            for (int i = 0; i < passes; i++) Sink += pass(x, y);
            if (watch.ElapsedTicks * 50 >= Stopwatch.Frequency || passes >= 1 << 20) break;
            passes *= 2;
        }
        double best = double.MaxValue;
        for (int repetition = 0; repetition < 5; repetition++)
        {
            watch.Restart();
            for (int i = 0; i < passes; i++) Sink += pass(x, y);
            double ns = watch.ElapsedTicks * (1e9 / Stopwatch.Frequency) / ((double)passes * x.Length);
            if (ns < best) best = ns;
        }
        return best;
    }

    public static List<string> Run()
    {
        var any = Doubles(-10, 10, 0x9E3779B97F4A7C15);
        var other = Doubles(-10, 10, 0xD1B54A32D192ED03);
        var wide = Doubles(-1000, 1000, 0x8CB92BA72F3D8DD7);
        var positive = Doubles(1e-3, 1000, 0x2545F4914F6CDD1D);
        var unit = Doubles(-1, 1, 0x94D049BB133111EB);
        var near1 = Doubles(0.5, 2, 0xBF58476D1CE4E5B9);
        var above1 = Doubles(1, 100, 0x369DEA0F31A53F85);
        var anyF = Singles(any);
        var otherF = Singles(other);
        var positiveF = Singles(positive);
        var unitF = Singles(unit);
        var near1F = Singles(near1);
        var above1F = Singles(above1);
        var rows = new List<string>();
        void Row(string name, double[] x, double[] y, Func<double[], double[], double> pass) => rows.Add(name + " " + Measure(x, y, pass).ToString("F3", CultureInfo.InvariantCulture));
        void RowF(string name, float[] x, float[] y, Func<float[], float[], double> pass) => rows.Add(name + " " + Measure(x, y, pass).ToString("F3", CultureInfo.InvariantCulture));

        Row("Loop", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += a[i]; return t; });
        Row("Sqrt", positive, positive, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Sqrt(a[i]); return t; });
        Row("Cbrt", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Cbrt(a[i]); return t; });
        Row("Exp", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Exp(a[i]); return t; });
        Row("Log", positive, positive, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Log(a[i]); return t; });
        Row("Log2", positive, positive, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Log2(a[i]); return t; });
        Row("Log10", positive, positive, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Log10(a[i]); return t; });
        Row("Pow", near1, other, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Pow(a[i], b[i]); return t; });
        Row("Sin", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Sin(a[i]); return t; });
        Row("Sin wide", wide, wide, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Sin(a[i]); return t; });
        Row("Cos", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Cos(a[i]); return t; });
        Row("Tan", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Tan(a[i]); return t; });
        Row("Asin", unit, unit, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Asin(a[i]); return t; });
        Row("Acos", unit, unit, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Acos(a[i]); return t; });
        Row("Atan", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Atan(a[i]); return t; });
        Row("Atan2", any, other, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Atan2(a[i], b[i]); return t; });
        Row("Sinh", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Sinh(a[i]); return t; });
        Row("Cosh", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Cosh(a[i]); return t; });
        Row("Tanh", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Tanh(a[i]); return t; });
        Row("Asinh", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Asinh(a[i]); return t; });
        Row("Acosh", above1, above1, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Acosh(a[i]); return t; });
        Row("Atanh", unit, unit, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Atanh(a[i]); return t; });
        Row("FusedMultiplyAdd", any, other, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.FusedMultiplyAdd(a[i], b[i], 0.75); return t; });
        Row("double.MultiplyAddEstimate", any, other, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += double.MultiplyAddEstimate(a[i], b[i], 0.75); return t; });
        Row("double.Lerp", any, other, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += double.Lerp(a[i], b[i], 0.25); return t; });
        Row("Floor", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Floor(a[i]); return t; });
        Row("Ceiling", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Ceiling(a[i]); return t; });
        Row("Round", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Round(a[i]); return t; });
        Row("Truncate", any, any, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += Math.Truncate(a[i]); return t; });
        RowF("MathF.Sqrt", positiveF, positiveF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Sqrt(a[i]); return t; });
        RowF("MathF.Cbrt", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Cbrt(a[i]); return t; });
        RowF("MathF.Exp", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Exp(a[i]); return t; });
        RowF("MathF.Log", positiveF, positiveF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Log(a[i]); return t; });
        RowF("MathF.Log2", positiveF, positiveF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Log2(a[i]); return t; });
        RowF("MathF.Log10", positiveF, positiveF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Log10(a[i]); return t; });
        RowF("MathF.Pow", near1F, otherF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Pow(a[i], b[i]); return t; });
        RowF("MathF.Sin", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Sin(a[i]); return t; });
        RowF("MathF.Cos", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Cos(a[i]); return t; });
        RowF("MathF.Tan", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Tan(a[i]); return t; });
        RowF("MathF.Asin", unitF, unitF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Asin(a[i]); return t; });
        RowF("MathF.Acos", unitF, unitF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Acos(a[i]); return t; });
        RowF("MathF.Atan", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Atan(a[i]); return t; });
        RowF("MathF.Atan2", anyF, otherF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Atan2(a[i], b[i]); return t; });
        RowF("MathF.Sinh", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Sinh(a[i]); return t; });
        RowF("MathF.Cosh", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Cosh(a[i]); return t; });
        RowF("MathF.Tanh", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Tanh(a[i]); return t; });
        RowF("MathF.Asinh", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Asinh(a[i]); return t; });
        RowF("MathF.Acosh", above1F, above1F, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Acosh(a[i]); return t; });
        RowF("MathF.Atanh", unitF, unitF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Atanh(a[i]); return t; });
        RowF("MathF.FusedMultiplyAdd", anyF, otherF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.FusedMultiplyAdd(a[i], b[i], 0.75f); return t; });
        RowF("float.MultiplyAddEstimate", anyF, otherF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += float.MultiplyAddEstimate(a[i], b[i], 0.75f); return t; });
        RowF("float.Lerp", anyF, otherF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += float.Lerp(a[i], b[i], 0.25f); return t; });
        RowF("MathF.Floor", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Floor(a[i]); return t; });
        RowF("MathF.Round", anyF, anyF, (a, b) => { double t = 0; for (int i = 0; i < a.Length; i++) t += MathF.Round(a[i]); return t; });
        // A date of the Persian calendar: its year, a few hundred sines (TO-DO "Native C#: Calendars"). Its dates are days
        // as doubles, 17 apart from 1 January 1900.
        var days = new double[Count];
        for (int i = 0; i < Count; i++) days[i] = i * 17;
        Row("PersianCalendar.GetYear", days, days, (a, b) =>
        {
            var persian = new PersianCalendar();
            var start = new DateTime(1900, 1, 1);
            double t = 0;
            for (int i = 0; i < a.Length; i++) t += persian.GetYear(start.AddDays(a[i]));
            return t;
        });
        return rows;
    }
}
