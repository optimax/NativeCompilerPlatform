// CoreMathCheck - the C# ports of CORE-MATH's functions (the CoreMath library, runtime\CoreMath) against CORE-MATH's C (the
// reference DLL that oracle\build.sh builds), bit for bit, on the CLR: a binary32 function of one argument on all 2^32
// inputs; a binary64 one on CORE-MATH's worst cases (its .wc file), special values and random inputs; one of two arguments
// on random pairs and its worst cases. The modes (README.md): "ucrt NAME" compares the reference with .NET's Math on random
// inputs, as a check of the reference's build; "hash32" and "hash64" print what native\f32hash.cs and native\f64hash.cs must
// print natively; "generic" checks the generic math members; "show" picks the inputs of NativeExecution's math tests.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

static unsafe class Program
{
    /// <summary>The repository's root: the folder above this program's that holds DevTools.slnx.</summary>
    static readonly string Root = FindRoot();
    static readonly string Dll = Path.Combine(Root, "tools", "CoreMathCheck", "oracle", "bin", "coremath.dll");
    static readonly string Src = Path.Combine(Root, "upstream", "core-math", "src");
    static IntPtr lib;
    static long randomCount = 20_000_000;

    static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
        throw new InvalidOperationException("DevTools.slnx not found above " + AppContext.BaseDirectory);
    }

    static int Main(string[] args)
    {
        int bad = 0;
        var names = new List<string>(args);
        while (names.Count > 0 && names[0].StartsWith("--"))
        {
            if (names[0].StartsWith("--random=")) randomCount = long.Parse(names[0].Substring(9));
            else if (names[0] == "--fma") { CoreMath.Intrinsics.Features = CoreMath.Intrinsics.FmaFeature; NativeCore.Intrinsics.Features = NativeCore.Intrinsics.FmaFeature; }
            else break;
            names.RemoveAt(0);
        }
        // The modes that compare the core with the CLR need no reference.
        if (names.Count > 0 && names[0] == "hash64") { Hash64.Run(); return 0; }
        if (names.Count > 0 && names[0] == "show") { Show.Run(); return 0; }
        if (names.Count > 0 && names[0] == "generic") return Generic() == 0 ? 0 : 1;
        if (!File.Exists(Dll)) { Console.WriteLine($"no reference: {Dll} (build it with oracle\\build.sh)"); return 2; }
        lib = NativeLibrary.Load(Dll);
        if (names.Count > 0 && names[0] == "ucrt") { foreach (var n in names.Skip(1)) Ucrt(n); return 0; }
        if (names.Count > 0 && names[0] == "hash32") { Hash32(); return 0; }
        foreach (var name in names)
        {
            var started = DateTime.UtcNow;
            int failures = Check(name);
            Console.WriteLine($"{name}: {(failures == 0 ? "PASS" : "FAIL " + failures)} ({(DateTime.UtcNow - started).TotalSeconds:F0} s)");
            bad += failures;
        }
        return bad == 0 ? 0 : 1;
    }

    static bool Binary32(string name) => name.EndsWith("f");

    static bool Bivariate(string name) => name.StartsWith("atan2") || name.StartsWith("pow");

    static MethodInfo? Port(string name)
    {
        var type = typeof(CoreMath.CoreMathBuiltins).Assembly.GetType("CoreMath.CoreMath" + char.ToUpperInvariant(name[0]) + name.Substring(1));
        return type?.GetMethod("cr_" + name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    }

    static int Check(string name)
    {
        var method = Port(name);
        if (method is null) { Console.WriteLine($"{name}: no port"); return 1; }
        IntPtr export = NativeLibrary.GetExport(lib, "cr_" + name);
        if (Binary32(name))
        {
            if (Bivariate(name))
            {
                var port = method.CreateDelegate<Func<float, float, float>>();
                var reference = (delegate* unmanaged<float, float, float>)export;
                return CheckF2(name, port, reference);
            }
            else
            {
                var port = method.CreateDelegate<Func<float, float>>();
                var reference = (delegate* unmanaged<float, float>)export;
                return CheckF1(port, reference);
            }
        }
        if (Bivariate(name))
        {
            var port = method.CreateDelegate<Func<double, double, double>>();
            var reference = (delegate* unmanaged<double, double, double>)export;
            return CheckD2(name, port, reference);
        }
        else
        {
            var port = method.CreateDelegate<Func<double, double>>();
            var reference = (delegate* unmanaged<double, double>)export;
            return CheckD1(name, port, reference);
        }
    }

    static int failures;
    static readonly object gate = new();

    static void Fail(string what)
    {
        lock (gate)
        {
            if (failures++ < 12) Console.WriteLine("  " + what);
        }
    }

    static int CheckF1(Func<float, float> port, delegate* unmanaged<float, float> reference)
    {
        failures = 0;
        IntPtr r = (IntPtr)reference;
        Parallel.For(0, 65536, hi =>
        {
            var f = (delegate* unmanaged<float, float>)r;
            for (int lo = 0; lo < 65536; lo++)
            {
                uint bits = (uint)hi << 16 | (uint)lo;
                float x = BitConverter.UInt32BitsToSingle(bits);
                float want = f(x), got;
                try { got = port(x); }
                catch (Exception e) { Fail($"x={x:R} ({bits:X8}): {e.GetType().Name} {e.Message}"); continue; }
                uint a = BitConverter.SingleToUInt32Bits(want), b = BitConverter.SingleToUInt32Bits(got);
                if (a != b) Fail($"x={x:R} ({bits:X8}): want {want:R} ({a:X8}) got {got:R} ({b:X8})");
            }
        });
        return failures;
    }

    static int CheckF2(string name, Func<float, float, float> port, delegate* unmanaged<float, float, float> reference)
    {
        failures = 0;
        IntPtr r = (IntPtr)reference;
        var inputs = new List<(float, float)>();
        foreach (var (a, b) in WorstCases(name, 2)) inputs.Add(((float)a, (float)b));
        var specials = SpecialsF();
        foreach (var a in specials) foreach (var b in specials) inputs.Add((a, b));
        Console.WriteLine($"  {inputs.Count} worst cases and specials, {randomCount * 5} random pairs");
        void One(float x, float y, delegate* unmanaged<float, float, float> f)
        {
            float want = f(x, y), got;
            try { got = port(x, y); }
            catch (Exception e) { Fail($"x={x:R} y={y:R}: {e.GetType().Name} {e.Message}"); return; }
            uint a = BitConverter.SingleToUInt32Bits(want), b = BitConverter.SingleToUInt32Bits(got);
            // Both arguments NaN: x + y gives one of their payloads, which one the compiler's choice (the JIT commutes the addition).
            if (a != b && float.IsNaN(x) && float.IsNaN(y) && float.IsNaN(got)
                && (b == (BitConverter.SingleToUInt32Bits(x) | 0x400000u) || b == (BitConverter.SingleToUInt32Bits(y) | 0x400000u))) return;
            if (a != b) Fail($"x={x:R} ({BitConverter.SingleToUInt32Bits(x):X8}) y={y:R} ({BitConverter.SingleToUInt32Bits(y):X8}): want {want:R} ({a:X8}) got {got:R} ({b:X8})");
        }
        Parallel.ForEach(inputs, p => One(p.Item1, p.Item2, (delegate* unmanaged<float, float, float>)r));
        Parallel.For(0, 256, part =>
        {
            var rng = new Random(part * 7919 + 1);
            var f = (delegate* unmanaged<float, float, float>)r;
            for (long i = 0; i < randomCount * 5 / 256; i++)
            {
                float x = RandomF(rng), y = RandomF(rng);
                if (name.StartsWith("pow") && rng.Next(3) == 0) y = rng.Next(-40, 41) / (float)(1 << rng.Next(0, 4));
                One(x, y, f);
            }
        });
        return failures;
    }

    static int CheckD1(string name, Func<double, double> port, delegate* unmanaged<double, double> reference)
    {
        failures = 0;
        IntPtr r = (IntPtr)reference;
        var inputs = new List<double>();
        foreach (var (a, _) in WorstCases(name, 1)) inputs.Add(a);
        inputs.AddRange(SpecialsD());
        Console.WriteLine($"  {inputs.Count} worst cases and specials, {randomCount} random");
        void One(double x, delegate* unmanaged<double, double> f)
        {
            double want = f(x), got;
            try { got = port(x); }
            catch (Exception e) { Fail($"x={x:R} ({BitConverter.DoubleToInt64Bits(x):X16}): {e.GetType().Name} {e.Message}"); return; }
            long a = BitConverter.DoubleToInt64Bits(want), b = BitConverter.DoubleToInt64Bits(got);
            if (a != b) Fail($"x={x:R} ({BitConverter.DoubleToInt64Bits(x):X16}): want {want:R} ({a:X16}) got {got:R} ({b:X16})");
        }
        Parallel.ForEach(inputs, x => One(x, (delegate* unmanaged<double, double>)r));
        Parallel.For(0, 256, part =>
        {
            var rng = new Random(part * 104729 + 3);
            var f = (delegate* unmanaged<double, double>)r;
            for (long i = 0; i < randomCount / 256; i++) One(RandomD(rng), f);
        });
        return failures;
    }

    static int CheckD2(string name, Func<double, double, double> port, delegate* unmanaged<double, double, double> reference)
    {
        failures = 0;
        IntPtr r = (IntPtr)reference;
        var inputs = new List<(double, double)>(WorstCases(name, 2));
        var specials = SpecialsD();
        foreach (var a in specials) foreach (var b in specials) inputs.Add((a, b));
        Console.WriteLine($"  {inputs.Count} worst cases and specials, {randomCount} random pairs");
        void One(double x, double y, delegate* unmanaged<double, double, double> f)
        {
            double want = f(x, y), got;
            try { got = port(x, y); }
            catch (Exception e) { Fail($"x={x:R} y={y:R}: {e.GetType().Name} {e.Message}"); return; }
            long a = BitConverter.DoubleToInt64Bits(want), b = BitConverter.DoubleToInt64Bits(got);
            // Both arguments NaN: x + y gives one of their payloads, which one the compiler's choice (the JIT commutes the addition).
            if (a != b && double.IsNaN(x) && double.IsNaN(y) && double.IsNaN(got)
                && (b == (BitConverter.DoubleToInt64Bits(x) | 0x8000000000000L) || b == (BitConverter.DoubleToInt64Bits(y) | 0x8000000000000L))) return;
            if (a != b) Fail($"x={x:R} ({BitConverter.DoubleToInt64Bits(x):X16}) y={y:R} ({BitConverter.DoubleToInt64Bits(y):X16}): want {want:R} ({a:X16}) got {got:R} ({b:X16})");
        }
        Parallel.ForEach(inputs, p => One(p.Item1, p.Item2, (delegate* unmanaged<double, double, double>)r));
        Parallel.For(0, 256, part =>
        {
            var rng = new Random(part * 104729 + 5);
            var f = (delegate* unmanaged<double, double, double>)r;
            for (long i = 0; i < randomCount / 256; i++)
            {
                double x = RandomD(rng), y = RandomD(rng);
                if (name.StartsWith("pow"))
                {
                    int kind = rng.Next(4);
                    if (kind == 0) y = rng.Next(-60, 61) / (double)(1 << rng.Next(0, 5));
                    else if (kind == 1) x = 1 + (rng.NextDouble() - 0.5) * Math.Pow(2, -rng.Next(1, 50));
                }
                One(x, y, f);
            }
        });
        return failures;
    }

    static float RandomF(Random rng)
    {
        switch (rng.Next(4))
        {
            case 0: return BitConverter.UInt32BitsToSingle((uint)rng.NextInt64(0, 1L << 32));
            case 1: return (float)((rng.NextDouble() * 2 - 1) * Math.Pow(2, rng.Next(-10, 11)));
            case 2: return (float)((rng.NextDouble() * 2 - 1) * Math.Pow(2, rng.Next(-150, 129)));
            default: return BitConverter.UInt32BitsToSingle((uint)rng.Next(0x3F000000, 0x3FC00000));
        }
    }

    static double RandomD(Random rng)
    {
        switch (rng.Next(5))
        {
            case 0: return BitConverter.Int64BitsToDouble(rng.NextInt64(long.MinValue, long.MaxValue));
            case 1: return (rng.NextDouble() * 2 - 1) * Math.Pow(2, rng.Next(-10, 11));
            case 2: return (rng.NextDouble() * 2 - 1) * Math.Pow(2, rng.Next(-1075, 1025));
            case 3: return 1 + (rng.NextDouble() * 2 - 1) * Math.Pow(2, -rng.Next(1, 54));
            default: return (rng.NextDouble() * 2 - 1) * Math.Pow(2, rng.Next(-60, 60));
        }
    }

    static float[] SpecialsF() =>
        [0f, -0f, 1f, -1f, 0.5f, -0.5f, 2f, -2f, float.Epsilon, -float.Epsilon, float.MaxValue, -float.MaxValue, float.PositiveInfinity,
         float.NegativeInfinity, float.NaN, 1.17549435E-38f, 3f, 10f, 0.1f, 100f, 1e-30f, 1e30f, 88.7f, -103.9f, 3.1415927f, 1.5707964f];

    static double[] SpecialsD() =>
        [0d, -0d, 1d, -1d, 0.5, -0.5, 2d, -2d, double.Epsilon, -double.Epsilon, double.MaxValue, -double.MaxValue, double.PositiveInfinity,
         double.NegativeInfinity, double.NaN, 2.2250738585072014E-308, 3d, 10d, 0.1, 100d, 1e-300, 1e300, 709.78, -745.13, Math.PI, Math.PI / 2,
         1e22, 1e-20, 0.7853981633974483, 2.356194490192345, 1.0000000000000002, 0.9999999999999999];

    /// <summary>The inputs of CORE-MATH's .wc file of a function, if it has one: a hex float per line, two for two arguments.</summary>
    static IEnumerable<(double, double)> WorstCases(string name, int arity)
    {
        string folder = Binary32(name) ? "binary32" : "binary64";
        string stem = Binary32(name) ? name.Substring(0, name.Length - 1) : name;
        string path = Path.Combine(Src, folder, stem, name + ".wc");
        if (!File.Exists(path)) yield break;
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            var parts = line.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < arity) continue;
            if (!TryHex(parts[0], out double a)) continue;
            double b = 0;
            if (arity == 2 && !TryHex(parts[1], out b)) continue;
            yield return (a, b);
        }
    }

    static bool TryHex(string s, out double value)
    {
        value = 0;
        s = s.Trim();
        bool negative = false;
        if (s.StartsWith("-")) { negative = true; s = s.Substring(1); }
        else if (s.StartsWith("+")) s = s.Substring(1);
        if (s is "inf" or "INF" or "Inf") { value = negative ? double.NegativeInfinity : double.PositiveInfinity; return true; }
        if (s is "nan" or "NAN" or "NaN") { value = double.NaN; return true; }
        if (!s.StartsWith("0x") && !s.StartsWith("0X")) return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && Sign(ref value, negative);
        s = s.Substring(2);
        int p = s.IndexOfAny(new[] { 'p', 'P' });
        string mant = p < 0 ? s : s.Substring(0, p);
        int exp = p < 0 ? 0 : int.Parse(s.Substring(p + 1).TrimEnd('f', 'F'), CultureInfo.InvariantCulture); // a C float suffix
        int dot = mant.IndexOf('.');
        string digits = dot < 0 ? mant : mant.Remove(dot, 1);
        int frac = dot < 0 ? 0 : mant.Length - dot - 1;
        var m = BigInteger.Parse("0" + digits, NumberStyles.HexNumber);
        int e2 = exp - 4 * frac;
        value = ToDouble(m, e2);
        return Sign(ref value, negative);
    }

    static bool Sign(ref double v, bool negative) { if (negative) v = -v; return true; }

    /// <summary>m * 2^e exactly (the .wc inputs are doubles), by the bits.</summary>
    static double ToDouble(BigInteger m, int e)
    {
        if (m.IsZero) return 0;
        long bitLength = (long)m.GetBitLength();
        // normalize to 53 bits
        // more than 53 bits (tanh.wc's 0x11.e44c76af19d67p+1): rounded to nearest, ties to even, as C's strtod reads it
        if (bitLength > 53)
        {
            int s = (int)(bitLength - 53);
            BigInteger rest = m & ((BigInteger.One << s) - 1), half = BigInteger.One << (s - 1);
            m >>= s; e += s;
            if (rest > half || (rest == half && !m.IsEven)) m += 1;
        }
        double d = (double)m;
        return Math.ScaleB(d, e);
    }

    /// <summary>native\f32hash.cs's hashes, from the reference: what the native program must print.</summary>
    static void Hash32()
    {
        string[] names = ["acosf", "acoshf", "asinf", "asinhf", "atanf", "atanhf", "cbrtf", "cosf", "coshf", "expf",
            "logf", "log10f", "log2f", "sinf", "sinhf", "tanf", "tanhf", "atan2f", "powf"];
        for (int k = 0; k < names.Length; k++)
        {
            IntPtr export = NativeLibrary.GetExport(lib, "cr_" + names[k]);
            var f1 = (delegate* unmanaged<float, float>)export;
            var f2 = (delegate* unmanaged<float, float, float>)export;
            ulong h = 14695981039346656037UL;
            for (uint i = 0; i < (1u << 22); i++)
            {
                float x = BitConverter.UInt32BitsToSingle(i * 0x9E3779B1u), y = BitConverter.UInt32BitsToSingle(i * 0x85EBCA6Bu);
                if (k == 18 && (i & 3) == 0) y = (float)((int)(i % 81) - 40) / 4;
                float r = k >= 17 ? f2(x, y) : f1(x);
                uint bits = BitConverter.SingleToUInt32Bits(r);
                if (k >= 17 && float.IsNaN(r)) bits = 0x7FC00000u;
                h = (h ^ bits) * 1099511628211UL;
            }
            Console.WriteLine(names[k] + " " + h.ToString("X16"));
        }
    }

    static void Ucrt(string name)
    {
        IntPtr export = NativeLibrary.GetExport(lib, "cr_" + name);
        var rng = new Random(1);
        long diff = 0, n = 2_000_000, maxUlps = 0; double worst = 0;
        Func<double, double>? net = name switch
        {
            "sin" => Math.Sin, "cos" => Math.Cos, "tan" => Math.Tan, "exp" => Math.Exp, "log" => Math.Log, "log2" => Math.Log2,
            "log10" => Math.Log10, "asin" => Math.Asin, "acos" => Math.Acos, "atan" => Math.Atan, "sinh" => Math.Sinh, "cosh" => Math.Cosh,
            "tanh" => Math.Tanh, "asinh" => Math.Asinh, "acosh" => Math.Acosh, "atanh" => Math.Atanh, "cbrt" => Math.Cbrt, _ => null,
        };
        if (net is null) { Console.WriteLine($"{name}: no .NET twin"); return; }
        var f = (delegate* unmanaged<double, double>)export;
        for (long i = 0; i < n; i++)
        {
            double x = RandomD(rng);
            double a = f(x), b = net(x);
            if (BitConverter.DoubleToInt64Bits(a) != BitConverter.DoubleToInt64Bits(b) && !(double.IsNaN(a) && double.IsNaN(b)))
            {
                diff++;
                long u = Math.Abs(BitConverter.DoubleToInt64Bits(a) - BitConverter.DoubleToInt64Bits(b));
                if (u > maxUlps) { maxUlps = u; worst = x; }
            }
        }
        Console.WriteLine($"{name}: CORE-MATH and .NET's (UCRT's) differ on {diff} of {n} random inputs, by at most {maxUlps} ulp (x = {worst:R})");
    }

    // "generic": the core's generic math members of double and float (GenericMathTranscendental.cs) and Math's and MathF's
    // (MathTranscendental.cs) against the CLR's on random inputs. The ones .NET computes itself must agree bit for bit
    // ("exact"); the others take UCRT's functions on the CLR and CORE-MATH's in the core, and may differ in the last bit.
    static int Generic()
    {
        int bad = 0;
        var rng = new Random(7);
        const int n = 2_000_000;
        var xs = new double[n]; var ys = new double[n]; var ks = new int[n];
        for (int i = 0; i < n; i++)
        {
            xs[i] = RandomD(rng); ys[i] = RandomD(rng); ks[i] = rng.Next(-12, 13);
            if (i % 7 == 0) xs[i] = rng.Next(-2000, 2001) / 8.0;   // multiples of 1/8 for the Pi forms' special points
        }
        void D(string name, bool exact, Func<int, double> core, Func<int, double> clr)
        {
            long diff = 0, maxUlps = 0; int worst = -1;
            for (int i = 0; i < n; i++)
            {
                double a = core(i), b = clr(i);
                long la = BitConverter.DoubleToInt64Bits(a), lb = BitConverter.DoubleToInt64Bits(b);
                if (la == lb || (double.IsNaN(a) && double.IsNaN(b))) continue;
                diff++;
                long u = Math.Abs(la - lb);
                if (u > maxUlps) { maxUlps = u; worst = i; }
            }
            // ExpM1 and its kin (.NET's Exp(x) - 1) magnify a last-bit difference of Exp near 0, and UCRT's acosh is off by 3 ulps
            // where CORE-MATH's is correctly rounded: those are checked against the formula on the core's functions below
            bool fail = exact ? diff > 0 : maxUlps > 2 && name is not ("Acosh" or "ExpM1" or "Exp2M1" or "Exp10M1");
            if (fail) bad++;
            Console.WriteLine($"  double.{name}: {(fail ? "FAIL" : "ok")}, {diff} of {n} differ" + (diff > 0 ? $", by at most {maxUlps} ulp (x = {xs[worst]:R}, y = {ys[worst]:R}, n = {ks[worst]})" : "") + (exact ? " (exact)" : ""));
        }
        void F(string name, bool exact, Func<int, float> core, Func<int, float> clr)
        {
            long diff = 0, maxUlps = 0; int worst = -1;
            for (int i = 0; i < n; i++)
            {
                float a = core(i), b = clr(i);
                int la = BitConverter.SingleToInt32Bits(a), lb = BitConverter.SingleToInt32Bits(b);
                if (la == lb || (float.IsNaN(a) && float.IsNaN(b))) continue;
                diff++;
                long u = Math.Abs((long)la - lb);
                if (u > maxUlps) { maxUlps = u; worst = i; }
            }
            bool fail = exact ? diff > 0 : maxUlps > 2 && name is not "ExpM1";
            if (fail) bad++;
            Console.WriteLine($"  float.{name}: {(fail ? "FAIL" : "ok")}, {diff} of {n} differ" + (diff > 0 ? $", by at most {maxUlps} ulp (x = {(float)xs[worst]:R}, y = {(float)ys[worst]:R}, n = {ks[worst]})" : "") + (exact ? " (exact)" : ""));
        }
        float X(int i) => (float)xs[i];
        float Y(int i) => (float)ys[i];
        // .NET's own code: bit for bit
        D("Hypot", true, i => NativeCore.StaticDoubleMembers.Hypot(xs[i], ys[i]), i => double.Hypot(xs[i], ys[i]));
        D("SinPi", true, i => NativeCore.StaticDoubleMembers.SinPi(xs[i]), i => double.SinPi(xs[i]));
        D("CosPi", true, i => NativeCore.StaticDoubleMembers.CosPi(xs[i]), i => double.CosPi(xs[i]));
        D("TanPi", true, i => NativeCore.StaticDoubleMembers.TanPi(xs[i]), i => double.TanPi(xs[i]));
        D("SinCosPi.Sin", true, i => NativeCore.StaticDoubleMembers.SinCosPi(xs[i]).SinPi, i => double.SinCosPi(xs[i]).SinPi);
        D("SinCosPi.Cos", true, i => NativeCore.StaticDoubleMembers.SinCosPi(xs[i]).CosPi, i => double.SinCosPi(xs[i]).CosPi);
        D("DegreesToRadians", true, i => NativeCore.StaticDoubleMembers.DegreesToRadians(xs[i]), i => double.DegreesToRadians(xs[i]));
        D("RadiansToDegrees", true, i => NativeCore.StaticDoubleMembers.RadiansToDegrees(xs[i]), i => double.RadiansToDegrees(xs[i]));
        D("ReciprocalEstimate", true, i => NativeCore.StaticDoubleMembers.ReciprocalEstimate(xs[i]), i => 1.0 / xs[i]);
        D("ReciprocalSqrtEstimate", true, i => NativeCore.StaticDoubleMembers.ReciprocalSqrtEstimate(xs[i]), i => 1.0 / Math.Sqrt(xs[i]));
        F("Hypot", true, i => NativeCore.StaticSingleMembers.Hypot(X(i), Y(i)), i => float.Hypot(X(i), Y(i)));
        F("SinPi", true, i => NativeCore.StaticSingleMembers.SinPi(X(i)), i => float.SinPi(X(i)));
        F("CosPi", true, i => NativeCore.StaticSingleMembers.CosPi(X(i)), i => float.CosPi(X(i)));
        F("TanPi", true, i => NativeCore.StaticSingleMembers.TanPi(X(i)), i => float.TanPi(X(i)));
        F("SinCosPi.Sin", true, i => NativeCore.StaticSingleMembers.SinCosPi(X(i)).SinPi, i => float.SinCosPi(X(i)).SinPi);
        F("SinCosPi.Cos", true, i => NativeCore.StaticSingleMembers.SinCosPi(X(i)).CosPi, i => float.SinCosPi(X(i)).CosPi);
        F("DegreesToRadians", true, i => NativeCore.StaticSingleMembers.DegreesToRadians(X(i)), i => float.DegreesToRadians(X(i)));
        F("RadiansToDegrees", true, i => NativeCore.StaticSingleMembers.RadiansToDegrees(X(i)), i => float.RadiansToDegrees(X(i)));
        // through UCRT on the CLR, CORE-MATH in the core
        D("Acos", false, i => NativeCore.StaticDoubleMembers.Acos(xs[i]), i => double.Acos(xs[i]));
        D("AcosPi", false, i => NativeCore.StaticDoubleMembers.AcosPi(xs[i]), i => double.AcosPi(xs[i]));
        D("Asin", false, i => NativeCore.StaticDoubleMembers.Asin(xs[i]), i => double.Asin(xs[i]));
        D("AsinPi", false, i => NativeCore.StaticDoubleMembers.AsinPi(xs[i]), i => double.AsinPi(xs[i]));
        D("Atan", false, i => NativeCore.StaticDoubleMembers.Atan(xs[i]), i => double.Atan(xs[i]));
        D("AtanPi", false, i => NativeCore.StaticDoubleMembers.AtanPi(xs[i]), i => double.AtanPi(xs[i]));
        D("Atan2", false, i => NativeCore.StaticDoubleMembers.Atan2(ys[i], xs[i]), i => double.Atan2(ys[i], xs[i]));
        D("Atan2Pi", false, i => NativeCore.StaticDoubleMembers.Atan2Pi(ys[i], xs[i]), i => double.Atan2Pi(ys[i], xs[i]));
        D("Acosh", false, i => NativeCore.StaticDoubleMembers.Acosh(xs[i]), i => double.Acosh(xs[i]));
        D("Asinh", false, i => NativeCore.StaticDoubleMembers.Asinh(xs[i]), i => double.Asinh(xs[i]));
        D("Atanh", false, i => NativeCore.StaticDoubleMembers.Atanh(xs[i]), i => double.Atanh(xs[i]));
        D("Cbrt", false, i => NativeCore.StaticDoubleMembers.Cbrt(xs[i]), i => double.Cbrt(xs[i]));
        D("Cos", false, i => NativeCore.StaticDoubleMembers.Cos(xs[i]), i => double.Cos(xs[i]));
        D("Cosh", false, i => NativeCore.StaticDoubleMembers.Cosh(xs[i]), i => double.Cosh(xs[i]));
        D("Sin", false, i => NativeCore.StaticDoubleMembers.Sin(xs[i]), i => double.Sin(xs[i]));
        D("SinCos.Sin", false, i => NativeCore.StaticDoubleMembers.SinCos(xs[i]).Sin, i => double.SinCos(xs[i]).Sin);
        D("SinCos.Cos", false, i => NativeCore.StaticDoubleMembers.SinCos(xs[i]).Cos, i => double.SinCos(xs[i]).Cos);
        D("Sinh", false, i => NativeCore.StaticDoubleMembers.Sinh(xs[i]), i => double.Sinh(xs[i]));
        D("Tan", false, i => NativeCore.StaticDoubleMembers.Tan(xs[i]), i => double.Tan(xs[i]));
        D("Tanh", false, i => NativeCore.StaticDoubleMembers.Tanh(xs[i]), i => double.Tanh(xs[i]));
        D("Exp", false, i => NativeCore.StaticDoubleMembers.Exp(xs[i]), i => double.Exp(xs[i]));
        D("Exp2", false, i => NativeCore.StaticDoubleMembers.Exp2(xs[i]), i => double.Exp2(xs[i]));
        D("Exp2M1", false, i => NativeCore.StaticDoubleMembers.Exp2M1(xs[i]), i => double.Exp2M1(xs[i]));
        D("Exp10", false, i => NativeCore.StaticDoubleMembers.Exp10(xs[i]), i => double.Exp10(xs[i]));
        D("Exp10M1", false, i => NativeCore.StaticDoubleMembers.Exp10M1(xs[i]), i => double.Exp10M1(xs[i]));
        D("ExpM1", false, i => NativeCore.StaticDoubleMembers.ExpM1(xs[i]), i => double.ExpM1(xs[i]));
        D("Log", false, i => NativeCore.StaticDoubleMembers.Log(xs[i]), i => double.Log(xs[i]));
        D("Log(x, y)", false, i => NativeCore.StaticDoubleMembers.Log(xs[i], ys[i]), i => double.Log(xs[i], ys[i]));
        D("Log2", false, i => NativeCore.StaticDoubleMembers.Log2(xs[i]), i => double.Log2(xs[i]));
        D("Log10", false, i => NativeCore.StaticDoubleMembers.Log10(xs[i]), i => double.Log10(xs[i]));
        D("LogP1", false, i => NativeCore.StaticDoubleMembers.LogP1(xs[i]), i => double.LogP1(xs[i]));
        D("Log2P1", false, i => NativeCore.StaticDoubleMembers.Log2P1(xs[i]), i => double.Log2P1(xs[i]));
        D("Log10P1", false, i => NativeCore.StaticDoubleMembers.Log10P1(xs[i]), i => double.Log10P1(xs[i]));
        D("Pow", false, i => NativeCore.StaticDoubleMembers.Pow(xs[i], ys[i]), i => double.Pow(xs[i], ys[i]));
        D("RootN", false, i => NativeCore.StaticDoubleMembers.RootN(xs[i], ks[i]), i => double.RootN(xs[i], ks[i]));
        D("Math.Log(a, b)", false, i => NativeCore.StaticMathMembers.Log(xs[i], ys[i]), i => Math.Log(xs[i], ys[i]));
        F("Acos", false, i => NativeCore.StaticSingleMembers.Acos(X(i)), i => float.Acos(X(i)));
        F("AcosPi", false, i => NativeCore.StaticSingleMembers.AcosPi(X(i)), i => float.AcosPi(X(i)));
        F("AsinPi", false, i => NativeCore.StaticSingleMembers.AsinPi(X(i)), i => float.AsinPi(X(i)));
        F("AtanPi", false, i => NativeCore.StaticSingleMembers.AtanPi(X(i)), i => float.AtanPi(X(i)));
        F("Atan2Pi", false, i => NativeCore.StaticSingleMembers.Atan2Pi(Y(i), X(i)), i => float.Atan2Pi(Y(i), X(i)));
        F("Exp2", false, i => NativeCore.StaticSingleMembers.Exp2(X(i)), i => float.Exp2(X(i)));
        F("Exp10", false, i => NativeCore.StaticSingleMembers.Exp10(X(i)), i => float.Exp10(X(i)));
        F("ExpM1", false, i => NativeCore.StaticSingleMembers.ExpM1(X(i)), i => float.ExpM1(X(i)));
        F("LogP1", false, i => NativeCore.StaticSingleMembers.LogP1(X(i)), i => float.LogP1(X(i)));
        F("Log2P1", false, i => NativeCore.StaticSingleMembers.Log2P1(X(i)), i => float.Log2P1(X(i)));
        F("Log10P1", false, i => NativeCore.StaticSingleMembers.Log10P1(X(i)), i => float.Log10P1(X(i)));
        F("Log(x, y)", false, i => NativeCore.StaticSingleMembers.Log(X(i), Y(i)), i => float.Log(X(i), Y(i)));
        F("Pow", false, i => NativeCore.StaticSingleMembers.Pow(X(i), Y(i)), i => float.Pow(X(i), Y(i)));
        F("RootN", false, i => NativeCore.StaticSingleMembers.RootN(X(i), ks[i]), i => float.RootN(X(i), ks[i]));
        F("Sin", false, i => NativeCore.StaticSingleMembers.Sin(X(i)), i => float.Sin(X(i)));
        F("Tanh", false, i => NativeCore.StaticSingleMembers.Tanh(X(i)), i => float.Tanh(X(i)));
        F("Cbrt", false, i => NativeCore.StaticSingleMembers.Cbrt(X(i)), i => float.Cbrt(X(i)));
        F("ReciprocalEstimate", true, i => NativeCore.StaticSingleMembers.ReciprocalEstimate(X(i)), i => 1.0f / X(i));
        // .NET's formulas on the core's functions: bit for bit
        D("Acosh = cr_acosh", true, i => NativeCore.StaticDoubleMembers.Acosh(xs[i]), i => CoreMath.CoreMathAcosh.cr_acosh(xs[i]));
        D("ExpM1 = Exp - 1", true, i => NativeCore.StaticDoubleMembers.ExpM1(xs[i]), i => NativeCore.StaticMathMembers.Exp(xs[i]) - 1);
        D("Exp2M1 = Pow(2) - 1", true, i => NativeCore.StaticDoubleMembers.Exp2M1(xs[i]), i => NativeCore.StaticMathMembers.Pow(2, xs[i]) - 1);
        D("Exp10M1 = Pow(10) - 1", true, i => NativeCore.StaticDoubleMembers.Exp10M1(xs[i]), i => NativeCore.StaticMathMembers.Pow(10, xs[i]) - 1);
        D("AcosPi = Acos / Pi", true, i => NativeCore.StaticDoubleMembers.AcosPi(xs[i]), i => NativeCore.StaticMathMembers.Acos(xs[i]) / Math.PI);
        D("RootN = Pow", true, i => NativeCore.StaticDoubleMembers.RootN(xs[i], ks[i]),
            i => ks[i] == 2 ? (xs[i] != 0 ? Math.Sqrt(xs[i]) : 0) : ks[i] == 3 ? NativeCore.StaticMathMembers.Cbrt(xs[i])
                : ks[i] == 0 ? double.NaN : double.IsFinite(xs[i]) && xs[i] != 0 && (xs[i] > 0 || (ks[i] & 1) != 0)
                    ? Math.CopySign(NativeCore.StaticMathMembers.Pow(Math.Abs(xs[i]), 1.0 / ks[i]), xs[i]) : double.RootN(xs[i], ks[i]));
        F("ExpM1 = Exp - 1", true, i => NativeCore.StaticSingleMembers.ExpM1(X(i)), i => NativeCore.StaticMathFMembers.Exp(X(i)) - 1);
        F("Exp2 = Pow(2)", true, i => NativeCore.StaticSingleMembers.Exp2(X(i)), i => NativeCore.StaticMathFMembers.Pow(2, X(i)));
        Console.WriteLine(bad == 0 ? "generic: PASS" : $"generic: FAIL {bad}");
        return bad;
    }
}
