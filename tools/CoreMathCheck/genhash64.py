# genhash64.py - writes native/f64hash.cs (the native program: Math's double functions, double's and float's generic math
# members, and both through a type parameter, each hashed over 1M inputs) and Hash64.cs (the same on the CLR, calling the
# core's classes compiled by Roslyn: "CoreMathCheck hash64" prints what the native program must print).
import os

SP = os.path.dirname(os.path.abspath(__file__)).replace(os.sep, "/") + "/"

UNARY_CR = ["Acos", "Acosh", "Asin", "Asinh", "Atan", "Atanh", "Cbrt", "Cos", "Cosh", "Exp", "Log", "Log10", "Log2", "Sin",
            "Sinh", "Tan", "Tanh"]
GEN_UNARY = ["SinPi", "CosPi", "TanPi", "AcosPi", "AsinPi", "AtanPi", "Exp2", "Exp10", "ExpM1", "Exp2M1", "Exp10M1", "LogP1",
             "Log2P1", "Log10P1", "DegreesToRadians", "RadiansToDegrees", "Exp", "Cbrt", "Acosh"]

# (name, expression, canonical NaN): M = Math or MathF, T = double or float, G = through a type parameter
DOUBLE = ([(n, "M." + n + "(x)", False) for n in UNARY_CR]
          + [("Atan2", "M.Atan2(x, y)", True), ("Pow", "M.Pow(x, y)", True), ("Log(a, b)", "M.Log(x, y)", True),
             ("SinCos.Sin", "M.SinCos(x).Sin", False), ("SinCos.Cos", "M.SinCos(x).Cos", False),
             ("ReciprocalEstimate", "M.ReciprocalEstimate(x)", True), ("ReciprocalSqrtEstimate", "M.ReciprocalSqrtEstimate(x)", True)])
GENERIC = ([("T." + n, "T." + n + "(x)", True) for n in GEN_UNARY]
           + [("T.Hypot", "T.Hypot(x, y)", True), ("T.RootN", "T.RootN(x, n)", True), ("T.Atan2Pi", "T.Atan2Pi(x, y)", True),
              ("T.Log(x, y)", "T.Log(x, y)", True), ("T.Pow", "T.Pow(x, y)", True),
              ("T.SinCosPi.SinPi", "T.SinCosPi(x).SinPi", True), ("T.SinCosPi.CosPi", "T.SinCosPi(x).CosPi", True),
              ("G.SinPi", "G.SinPi(x)", True), ("G.Exp", "G.Exp(x)", True), ("G.Pow", "G.Pow(x, y)", True),
              ("G.Hypot", "G.Hypot(x, y)", True), ("G.RootN", "G.RootN(x, n)", True), ("G.Atan2", "G.Atan2(x, y)", True)])
DOUBLE += GENERIC
SINGLE = ([("Log(a, b)", "M.Log(x, y)", True), ("SinCos.Sin", "M.SinCos(x).Sin", False), ("SinCos.Cos", "M.SinCos(x).Cos", False),
           ("ReciprocalEstimate", "M.ReciprocalEstimate(x)", True), ("ReciprocalSqrtEstimate", "M.ReciprocalSqrtEstimate(x)", True)]
          + GENERIC)

GENERIC_CLASS = """static class G
{
    public static T SinPi<T>(T x) where T : ITrigonometricFunctions<T> => T.SinPi(x);
    public static T Exp<T>(T x) where T : IExponentialFunctions<T> => T.Exp(x);
    public static T Pow<T>(T x, T y) where T : IPowerFunctions<T> => T.Pow(x, y);
    public static T Hypot<T>(T x, T y) where T : IRootFunctions<T> => T.Hypot(x, y);
    public static T RootN<T>(T x, int n) where T : IRootFunctions<T> => T.RootN(x, n);
    public static T Atan2<T>(T x, T y) where T : IFloatingPointIeee754<T> => T.Atan2(x, y);
}

"""


def expr(e, kind, clr):
    if clr:
        m, t = ("NativeCore.StaticMathMembers.", "NativeCore.StaticDoubleMembers.") if kind == "double" else \
            ("NativeCore.StaticMathFMembers.", "NativeCore.StaticSingleMembers.")
        return e.replace("M.", m).replace("T.", t).replace("G.", t)
    m = "Math." if kind == "double" else "MathF."
    return e.replace("M.", m).replace("T.", kind + ".")


def switch(name, kind, table, clr):
    arms = ["        %s => %s," % (k if k < len(table) - 1 else "_", expr(e, kind, clr)) for k, (_, e, _) in enumerate(table)]
    return "    static %s %s(int k, %s x, %s y, int n) => k switch\n    {\n%s\n    };\n" % (kind, name, kind, kind, "\n".join(arms))


def names(table, kind):
    return ", ".join('"%s.%s"' % (kind, n) if not n.startswith(("T.", "G.")) else '"%s"' % n.replace("T.", kind + ".").replace("G.", "G<" + kind + ">.") for n, _, _ in table)


def canon(table):
    return ", ".join("true" if c else "false" for _, _, c in table)


def program(clr):
    cls = "Hash64" if clr else "Program"
    entry = "public static void Run()" if clr else "static void Main()"
    head = ("// CoreMathCheck's hash64: f64hash.cs's hashes from the core's classes compiled by Roslyn on the CLR (genhash64.py).\n"
            if clr else
            "// Math's double transcendental functions, double's and float's generic math members, and the generic members through a\n"
            "// type parameter, natively: a hash of each one's result bits over 1M inputs (half spread over all values, half in\n"
            "// [-10, 10)), which CoreMathCheck's \"hash64\" mode computes on the CLR (genhash64.py writes both). A NaN result of a member\n"
            "// that .NET computes from others, or of two arguments, hashes as one NaN: its payload is the compiler's choice.\n")
    usings = "using System;\n" if clr else "using System;\nusing System.Numerics;\n\n" + GENERIC_CLASS
    body = """static class %s
{
    static readonly string[] DoubleNames = [%s];
    static readonly bool[] DoubleCanon = [%s];
    static readonly string[] SingleNames = [%s];
    static readonly bool[] SingleCanon = [%s];

%s
%s
    %s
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
                if ((i & 7) == 5) y = (double)((int)(i %% 81) - 40) / 4;
                int n = (int)(i %% 9) - 4;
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
                if ((i & 7) == 5) y = (float)((int)(i %% 81) - 40) / 4;
                int n = (int)(i %% 9) - 4;
                float r = FS(k, x, y, n);
                uint bits = (uint)BitConverter.SingleToInt32Bits(r);
                if (SingleCanon[k] && float.IsNaN(r)) bits = 0x7FC00000u;
                h = (h ^ bits) * 1099511628211UL;
            }
            Console.WriteLine(SingleNames[k] + " " + h.ToString("X16"));
        }
    }
}
""" % (cls, names(DOUBLE, "double"), canon(DOUBLE), names(SINGLE, "float"), canon(SINGLE),
       switch("FD", "double", DOUBLE, clr), switch("FS", "float", SINGLE, clr), entry)
    return head + usings + ("\n" if clr else "") + body


open(SP + "native/f64hash.cs", "w", encoding="utf-8", newline="\n").write(program(False))
open(SP + "Hash64.cs", "w", encoding="utf-8", newline="\n").write(program(True))
print("double", len(DOUBLE), "float", len(SINGLE))
