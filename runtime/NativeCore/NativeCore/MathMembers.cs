// The members of System.Math that the core implements (NativeCore.Implementation): Min, Max and Abs of the integer
// types, as .NET computes them; those of doubles and floats with .NET's NaN and signed-zero rules, by their bits, and
// Sqrt, the processor's (HNIR SquareRoot), and BigMul (TO-DO "M6: Binder: .NET Members III"). And object's static ReferenceEquals.
#nullable enable

namespace NativeCore
{
    using System;
    static class StaticObjectMembers
    {
        /// <summary>Whether two references are one object, or both null; strings and arrays compare as references too.</summary>
        public static bool ReferenceEquals(object? objA, object? objB) => objA == objB;

        /// <summary>object.Equals(a, b): the same reference, or both not null and a's Equals of b.</summary>
        public static new bool Equals(object? objA, object? objB)
        {
            if (objA == objB) return true;
            if (objA == null || objB == null) return false;
            return objA.Equals(objB);
        }
    }

    static partial class StaticMathMembers
    {
        public static int Min(int val1, int val2) => val1 <= val2 ? val1 : val2;
        public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;
        public static uint Min(uint val1, uint val2) => val1 <= val2 ? val1 : val2;
        public static ulong Min(ulong val1, ulong val2) => val1 <= val2 ? val1 : val2;
        public static short Min(short val1, short val2) => val1 <= val2 ? val1 : val2;
        public static ushort Min(ushort val1, ushort val2) => val1 <= val2 ? val1 : val2;
        public static byte Min(byte val1, byte val2) => val1 <= val2 ? val1 : val2;
        public static sbyte Min(sbyte val1, sbyte val2) => val1 <= val2 ? val1 : val2;

        public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;
        public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;
        public static uint Max(uint val1, uint val2) => val1 >= val2 ? val1 : val2;
        public static ulong Max(ulong val1, ulong val2) => val1 >= val2 ? val1 : val2;
        public static short Max(short val1, short val2) => val1 >= val2 ? val1 : val2;
        public static ushort Max(ushort val1, ushort val2) => val1 >= val2 ? val1 : val2;
        public static byte Max(byte val1, byte val2) => val1 >= val2 ? val1 : val2;
        public static sbyte Max(sbyte val1, sbyte val2) => val1 >= val2 ? val1 : val2;

        /// <summary>
        /// The value within min and max, as .NET's: ArgumentException where min is greater than max; a NaN value stays one
        /// (TO-DO "Self-Hosting: .NET Members II").
        /// </summary>
        public static int Clamp(int value, int min, int max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static long Clamp(long value, long min, long max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static uint Clamp(uint value, uint min, uint max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static ulong Clamp(ulong value, ulong min, ulong max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static short Clamp(short value, short min, short max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static ushort Clamp(ushort value, ushort min, ushort max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static byte Clamp(byte value, byte min, byte max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static sbyte Clamp(sbyte value, sbyte min, sbyte max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static double Clamp(double value, double min, double max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;
        public static float Clamp(float value, float min, float max) => min > max ? throw MinMax(min.ToString(), max.ToString()) : value < min ? min : value > max ? max : value;

        static ArgumentException MinMax(string min, string max) => new ArgumentException("'" + min + "' cannot be greater than " + max + ".");

        /// <summary>The absolute value; MinValue has none, and throws OverflowException, as .NET's does.</summary>
        public static int Abs(int value)
        {
            if (value == int.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return value < 0 ? -value : value;
        }

        public static long Abs(long value)
        {
            if (value == long.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return value < 0 ? -value : value;
        }

        public static short Abs(short value)
        {
            if (value == short.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return value < 0 ? (short)-value : value;
        }

        public static sbyte Abs(sbyte value)
        {
            if (value == sbyte.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return value < 0 ? (sbyte)-value : value;
        }

        /// <summary>The magnitude: the sign bit cleared, so -0 is 0 and a NaN stays one.</summary>
        public static double Abs(double value) => Intrinsics.DoubleOf(Intrinsics.BitsOf(value) & long.MaxValue);
        public static float Abs(float value) => Intrinsics.SingleOf(Intrinsics.BitsOf(value) & int.MaxValue);

        /// <summary>IEEE 754:2019's maximum, as .NET's: NaN when either is NaN, and 0 greater than -0.</summary>
        public static double Max(double val1, double val2)
        {
            if (val1 != val2) return val1 != val1 ? val1 : val2 < val1 ? val1 : val2;
            return StaticDoubleMembers.IsNegative(val2) ? val1 : val2;
        }

        public static float Max(float val1, float val2)
        {
            if (val1 != val2) return val1 != val1 ? val1 : val2 < val1 ? val1 : val2;
            return StaticSingleMembers.IsNegative(val2) ? val1 : val2;
        }

        /// <summary>IEEE 754:2019's minimum, as .NET's: NaN when either is NaN, and -0 less than 0.</summary>
        public static double Min(double val1, double val2)
        {
            if (val1 != val2) return val1 != val1 ? val1 : val1 < val2 ? val1 : val2;
            return StaticDoubleMembers.IsNegative(val1) ? val1 : val2;
        }

        public static float Min(float val1, float val2)
        {
            if (val1 != val2) return val1 != val1 ? val1 : val1 < val2 ? val1 : val2;
            return StaticSingleMembers.IsNegative(val1) ? val1 : val2;
        }

        /// <summary>The square root, correctly rounded (HNIR SquareRoot): NaN below zero, -0 for -0, as .NET's.</summary>
        public static double Sqrt(double d) => Intrinsics.SquareRoot(d);

        public static long BigMul(int a, int b) => (long)a * b;
        public static ulong BigMul(uint a, uint b) => (ulong)a * b;

        /// <summary>The high 64 bits of the 128-bit product and its low ones (HNIR MultiplyHigh: one instruction), as .NET's.</summary>
        public static ulong BigMul(ulong a, ulong b, out ulong low)
        {
            low = unchecked(a * b);
            return Intrinsics.MultiplyHigh(a, b);
        }

        /// <summary>The signed product's high and low halves: the unsigned one's, its high half corrected for each negative factor.</summary>
        public static long BigMul(long a, long b, out long low)
        {
            ulong high = BigMul((ulong)a, (ulong)b, out ulong unsignedLow);
            low = (long)unsignedLow;
            return (long)high - ((a >> 63) & b) - ((b >> 63) & a);
        }
    }

    /// <summary>The members of System.MathF that the core implements, as Math's of doubles.</summary>
    static partial class StaticMathFMembers
    {
        public static float Abs(float x) => StaticMathMembers.Abs(x);
        public static float Max(float x, float y) => StaticMathMembers.Max(x, y);
        public static float Min(float x, float y) => StaticMathMembers.Min(x, y);
        public static float Sqrt(float x) => Intrinsics.SquareRoot(x);
    }
}
