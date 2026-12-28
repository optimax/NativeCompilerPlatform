using System;
using System.Runtime.CompilerServices;

namespace CoreMath
{
    // The CoreMath library's intrinsics (runtime\CoreMath\Intrinsics.cs), as the CLR has them, for checking the ports on the CLR.
    static unsafe class Intrinsics
    {
        public static long BitsOf(double v) => BitConverter.DoubleToInt64Bits(v);
        public static int BitsOf(float v) => BitConverter.SingleToInt32Bits(v);
        public static double DoubleOf(long b) => BitConverter.Int64BitsToDouble(b);
        public static float SingleOf(int b) => BitConverter.Int32BitsToSingle(b);
        public static double SquareRoot(double v) => Math.Sqrt(v);
        public static float SquareRoot(float v) => MathF.Sqrt(v);

        // The ports' tables are read-only data of a string literal's units, read through a pointer (CoreMathSupport.cs). The CLR
        // keeps a literal in its frozen heap, where it never moves, so the pointer to its first char stays good after the fixed
        // statement, as the library's table does.
        public static byte* ConstantData(string units)
        {
            fixed (char* chars = units) return (byte*)chars;
        }

        public static T ReadElement<T>(void* pointer, int index) => Unsafe.ReadUnaligned<T>((byte*)pointer + (long)index * Unsafe.SizeOf<T>());

        public static int LeadingZeroCount(ulong value) => System.Numerics.BitOperations.LeadingZeroCount(value);

        public static ulong MultiplyHigh(ulong a, ulong b) => Math.BigMul(a, b, out _);

        // The processor's FMA, which the library's Fused.Fma takes where ProcessorFeatures has FmaFeature. Features is 0, the
        // software FMA, unless the check is run with --fma (README.md).
        public const long FmaFeature = 1;
        public static long Features;
        public static long ProcessorFeatures() => Features;
        public static double FusedMultiplyAdd(double x, double y, double z) => Math.FusedMultiplyAdd(x, y, z);
        public static float FusedMultiplyAdd(float x, float y, float z) => MathF.FusedMultiplyAdd(x, y, z);
    }
}

namespace NativeCore
{
    // The core's intrinsics, as the CLR has them, for the core's members that the generic mode checks (Fused.Estimate among them).
    static unsafe class Intrinsics
    {
        public static long BitsOf(double v) => BitConverter.DoubleToInt64Bits(v);
        public static int BitsOf(float v) => BitConverter.SingleToInt32Bits(v);
        public static double DoubleOf(long b) => BitConverter.Int64BitsToDouble(b);
        public static float SingleOf(int b) => BitConverter.Int32BitsToSingle(b);
        public static double SquareRoot(double v) => Math.Sqrt(v);
        public static float SquareRoot(float v) => MathF.Sqrt(v);

        // The ports' tables are read-only data of a string literal's units, read through a pointer (CoreMathSupport.cs). The CLR
        // keeps a literal in its frozen heap, where it never moves, so the pointer to its first char stays good after the fixed
        // statement, as the core's table does.
        public static byte* ConstantData(string units)
        {
            fixed (char* chars = units) return (byte*)chars;
        }

        public static T ReadElement<T>(void* pointer, int index) => Unsafe.ReadUnaligned<T>((byte*)pointer + (long)index * Unsafe.SizeOf<T>());

        public static int LeadingZeroCount(ulong value) => System.Numerics.BitOperations.LeadingZeroCount(value);

        // The processor's FMA, which the core's Fused.Estimate takes where ProcessorFeatures has FmaFeature. Features is 0
        // unless the check is run with --fma (README.md).
        public const long FmaFeature = 1;
        public static long Features;
        public static long ProcessorFeatures() => Features;
        public static double FusedMultiplyAdd(double x, double y, double z) => Math.FusedMultiplyAdd(x, y, z);
        public static float FusedMultiplyAdd(float x, float y, float z) => MathF.FusedMultiplyAdd(x, y, z);
    }

    static partial class StaticMathMembers
    {
        public static double Abs(double v) => Math.Abs(v);
        public static float Abs(float v) => Math.Abs(v);
    }

    static partial class StaticMathFMembers
    {
        public static float Abs(float v) => Math.Abs(v);
        public static float Sqrt(float v) => MathF.Sqrt(v);
    }

    static partial class StaticMathMembers
    {
        public static double Sqrt(double v) => Math.Sqrt(v);
    }

    // The core's double and float members that GenericMathTranscendental.cs calls.
    static partial class StaticDoubleMembers
    {
        public static bool IsFinite(double d) => double.IsFinite(d);
        public static bool IsNaN(double d) => double.IsNaN(d);
        public static bool IsInfinity(double d) => double.IsInfinity(d);
        public static double Abs(double d) => Math.Abs(d);
        public static double CopySign(double x, double y) => Math.CopySign(x, y);
        public static double Sqrt(double d) => Math.Sqrt(d);
    }

    static partial class StaticSingleMembers
    {
        public static bool IsFinite(float d) => float.IsFinite(d);
        public static bool IsNaN(float d) => float.IsNaN(d);
        public static bool IsInfinity(float d) => float.IsInfinity(d);
        public static float Abs(float d) => MathF.Abs(d);
        public static float CopySign(float x, float y) => MathF.CopySign(x, y);
        public static float Sqrt(float d) => MathF.Sqrt(d);
    }
}
