// C#'s checked arithmetic (TO-DO "M6: Expressions II"): what the frontend calls for +, - and * of int, uint, long and
// ulong, and unary - of int and long, in a checked context: the result, or .NET's OverflowException where it does not
// fit; and C#'s checked conversions to the integral types (TO-DO "Native C#: Checked Conversions"). And lock's one
// check, natively, where there is one thread: Monitor.Enter's of a null object.
#nullable enable

namespace NativeCore
{
    using System;
    static class Checked
    {
        public static int AddInt32(int a, int b) => Fits((long)a + b);
        public static int SubtractInt32(int a, int b) => Fits((long)a - b);
        public static int MultiplyInt32(int a, int b) => Fits((long)a * b);
        public static int NegateInt32(int a) => a == int.MinValue ? throw new OverflowException() : -a;

        static int Fits(long value) => value < int.MinValue || value > int.MaxValue ? throw new OverflowException() : (int)value;

        public static uint AddUInt32(uint a, uint b) => FitsUnsigned((ulong)a + b);
        public static uint SubtractUInt32(uint a, uint b) => a < b ? throw new OverflowException() : a - b;
        public static uint MultiplyUInt32(uint a, uint b) => FitsUnsigned((ulong)a * b);

        static uint FitsUnsigned(ulong value) => value > uint.MaxValue ? throw new OverflowException() : (uint)value;

        public static long AddInt64(long a, long b)
        {
            long result = unchecked(a + b);
            // Both operands of one sign, and the result of the other.
            if (((a ^ result) & (b ^ result)) < 0) throw new OverflowException();
            return result;
        }

        public static long SubtractInt64(long a, long b)
        {
            long result = unchecked(a - b);
            if (((a ^ b) & (a ^ result)) < 0) throw new OverflowException();
            return result;
        }

        public static long MultiplyInt64(long a, long b)
        {
            if (a == 0 || b == 0) return 0;
            if (a == -1 && b == long.MinValue || b == -1 && a == long.MinValue) throw new OverflowException();
            long result = unchecked(a * b);
            if (result / b != a) throw new OverflowException();
            return result;
        }

        public static long NegateInt64(long a) => a == long.MinValue ? throw new OverflowException() : -a;

        public static ulong AddUInt64(ulong a, ulong b)
        {
            ulong result = unchecked(a + b);
            if (result < a) throw new OverflowException();
            return result;
        }

        public static ulong SubtractUInt64(ulong a, ulong b) => a < b ? throw new OverflowException() : a - b;

        public static ulong MultiplyUInt64(ulong a, ulong b)
        {
            if (a != 0 && b > ulong.MaxValue / a) throw new OverflowException();
            return unchecked(a * b);
        }

        // Checked conversions to the integral types (TO-DO "Native C#: Checked Conversions"): what the frontend calls for an
        // explicit numeric conversion in a checked context, from a signed integer widened to long, an unsigned one (or a char)
        // widened to ulong, or a float or double as a double. The value, or .NET's OverflowException where it does not fit; a
        // double's fraction is dropped, as C#'s conversion drops it, and NaN and the infinities do not fit.

        public static sbyte ToSByteFromInt64(long value) => value < sbyte.MinValue || value > sbyte.MaxValue ? throw new OverflowException() : (sbyte)value;
        public static sbyte ToSByteFromUInt64(ulong value) => value > (ulong)sbyte.MaxValue ? throw new OverflowException() : (sbyte)value;
        public static sbyte ToSByteFromDouble(double value) => value > -129.0 && value < 128.0 ? (sbyte)value : throw new OverflowException();

        public static byte ToByteFromInt64(long value) => value < 0 || value > byte.MaxValue ? throw new OverflowException() : (byte)value;
        public static byte ToByteFromUInt64(ulong value) => value > (ulong)byte.MaxValue ? throw new OverflowException() : (byte)value;
        public static byte ToByteFromDouble(double value) => value > -1.0 && value < 256.0 ? (byte)value : throw new OverflowException();

        public static short ToInt16FromInt64(long value) => value < short.MinValue || value > short.MaxValue ? throw new OverflowException() : (short)value;
        public static short ToInt16FromUInt64(ulong value) => value > (ulong)short.MaxValue ? throw new OverflowException() : (short)value;
        public static short ToInt16FromDouble(double value) => value > -32769.0 && value < 32768.0 ? (short)value : throw new OverflowException();

        public static ushort ToUInt16FromInt64(long value) => value < 0 || value > ushort.MaxValue ? throw new OverflowException() : (ushort)value;
        public static ushort ToUInt16FromUInt64(ulong value) => value > (ulong)ushort.MaxValue ? throw new OverflowException() : (ushort)value;
        public static ushort ToUInt16FromDouble(double value) => value > -1.0 && value < 65536.0 ? (ushort)value : throw new OverflowException();

        public static char ToCharFromInt64(long value) => value < 0 || value > char.MaxValue ? throw new OverflowException() : (char)value;
        public static char ToCharFromUInt64(ulong value) => value > (ulong)char.MaxValue ? throw new OverflowException() : (char)value;
        public static char ToCharFromDouble(double value) => value > -1.0 && value < 65536.0 ? (char)value : throw new OverflowException();

        public static int ToInt32FromInt64(long value) => value < int.MinValue || value > int.MaxValue ? throw new OverflowException() : (int)value;
        public static int ToInt32FromUInt64(ulong value) => value > (ulong)int.MaxValue ? throw new OverflowException() : (int)value;
        public static int ToInt32FromDouble(double value) => value > -2147483649.0 && value < 2147483648.0 ? (int)value : throw new OverflowException();

        public static uint ToUInt32FromInt64(long value) => value < 0 || value > uint.MaxValue ? throw new OverflowException() : (uint)value;
        public static uint ToUInt32FromUInt64(ulong value) => value > (ulong)uint.MaxValue ? throw new OverflowException() : (uint)value;
        public static uint ToUInt32FromDouble(double value) => value > -1.0 && value < 4294967296.0 ? (uint)value : throw new OverflowException();

        public static long ToInt64FromInt64(long value) => value;
        public static long ToInt64FromUInt64(ulong value) => value > (ulong)long.MaxValue ? throw new OverflowException() : (long)value;
        public static long ToInt64FromDouble(double value) => value >= -9223372036854775808.0 && value < 9223372036854775808.0 ? (long)value : throw new OverflowException();

        public static ulong ToUInt64FromInt64(long value) => value < 0 ? throw new OverflowException() : (ulong)value;
        public static ulong ToUInt64FromUInt64(ulong value) => value;
        public static ulong ToUInt64FromDouble(double value) => value > -1.0 && value < 18446744073709551616.0 ? (ulong)value : throw new OverflowException();
    }
}
