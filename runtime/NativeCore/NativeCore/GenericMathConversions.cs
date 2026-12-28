// The generic static members by which the primitive numbers convert from another number (TO-DO "Native C#: Generic Math's
// Conversions"): INumberBase<TSelf>'s CreateChecked<TOther>, CreateSaturating<TOther> and CreateTruncating<TOther> of sbyte to
// ulong, float and double, from the integers, char, float, double, decimal, Int128, UInt128 and BigInteger, as .NET's do. NumberCreation.Kind sorts the value
// by its type, which specialization knows, so that natively each call is one conversion. Checked is the core's checked
// conversion (Checked.cs), which throws OverflowException where the value does not fit; saturating clamps to the type's range;
// truncating keeps an integer's low bits. A floating-point value converts to an integer as C#'s conversion does natively and on
// .NET 9 and later in every mode but the checked one: its fraction dropped, saturating, NaN giving 0, clamped first to the
// type's range for the types narrower than int (NumberCreation.Clamped), which C#'s cast saturates at int's. Another TOther throws
// NotSupportedException, as .NET's does for a type that does not convert. Written by a script (the work's scratch genconv.py).
#nullable enable
namespace NativeCore
{
    using System;

    static class NumberCreation
    {
        /// <summary>
        /// A number as a long (a signed integer: 0), a ulong (an unsigned one or a char: 1), a double (a float or a double: 2) or a
        /// decimal (3), by its type; another type throws NotSupportedException.
        /// </summary>
        public static int Kind<TOther>(TOther value, out long signed, out ulong unsigned, out double floating, out decimal exact)
        {
            signed = 0;
            unsigned = 0;
            floating = 0;
            exact = 0;
            if (value is sbyte a) { signed = a; return 0; }
            if (value is short b) { signed = b; return 0; }
            if (value is int c) { signed = c; return 0; }
            if (value is long d) { signed = d; return 0; }
            if (value is byte f) { unsigned = f; return 1; }
            if (value is ushort g) { unsigned = g; return 1; }
            if (value is uint h) { unsigned = h; return 1; }
            if (value is ulong i) { unsigned = i; return 1; }
            if (value is char k) { unsigned = k; return 1; }
            if (value is nint o) { signed = o; return 0; }
            if (value is nuint q) { unsigned = q; return 1; }
            // A 128-bit integer by the 64 bits it fits, or beyond them as the nearest double (TO-DO "Native C#: Int128 and UInt128").
            if (value is NativeInt128 w) { if (w.FitsInt64) { signed = (long)w.Lower; return 0; } if (w.Upper == 0) { unsigned = w.Lower; return 1; } floating = Int128Arithmetic.ToDouble(w); return 2; }
            if (value is NativeUInt128 x) { if (x.Upper == 0) { unsigned = x.Lower; return 1; } floating = Int128Arithmetic.ToDouble(x); return 2; }
            // A BigInteger by the 64 bits it fits, or beyond them as its double (TO-DO "Native C#: BigInteger's INumber<T> and .NET's Spans").
            if (value is System.Numerics.BigInteger big)
            {
                if (big >= long.MinValue && big <= long.MaxValue) { signed = (long)big; return 0; }
                if (big.Sign > 0 && big <= ulong.MaxValue) { unsigned = (ulong)big; return 1; }
                floating = (double)big;
                return 2;
            }
            // A Half by its exact double (TO-DO "Native C#: Half").
            if (value is NativeHalf half) { floating = half.ToDouble(); return 2; }
            if (value is float l) { floating = l; return 2; }
            if (value is double m) { floating = m; return 2; }
            if (value is decimal n) { exact = n; return 3; }
            throw new NotSupportedException("Specified method is not supported.");
        }

        /// <summary>
        /// As Kind, but a 128-bit integer by its low 64 bits as a long (0), which an integer's truncation keeps, as .NET's
        /// CreateTruncating of an Int128 or a UInt128 (TO-DO "Native C#: Int128 and UInt128").
        /// </summary>
        public static int KindTruncating<TOther>(TOther value, out long signed, out ulong unsigned, out double floating, out decimal exact)
        {
            unsigned = 0;
            floating = 0;
            exact = 0;
            if (value is NativeInt128 w) { signed = (long)w.Lower; return 0; }
            if (value is NativeUInt128 x) { signed = (long)x.Lower; return 0; }
            if (value is System.Numerics.BigInteger big) { signed = unchecked((long)(ulong)(big & ulong.MaxValue)); return 0; }
            return Kind(value, out signed, out unsigned, out floating, out exact);
        }

        /// <summary>
        /// A floating-point value clamped to a type's range, NaN 0, for the types narrower than int: .NET's CreateSaturating
        /// and CreateTruncating clamp to their own range, where C#'s cast saturates at int's and keeps the low bits (TO-DO
        /// "Platform: Conversions of Floats to the Small Integers").
        /// </summary>
        public static double Clamped(double value, double min, double max) => double.IsNaN(value) ? 0 : value < min ? min : value > max ? max : value;
    }

    static partial class StaticSByteMembers
    {
        public static sbyte CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (sbyte)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToSByteFromInt64(s), 1 => Checked.ToSByteFromUInt64(u), 2 => Checked.ToSByteFromDouble(d), _ => (sbyte)m };
        public static sbyte CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < sbyte.MinValue ? sbyte.MinValue : s > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)s, 1 => u > (ulong)sbyte.MaxValue ? sbyte.MaxValue : (sbyte)u, 2 => (sbyte)NumberCreation.Clamped(d, sbyte.MinValue, sbyte.MaxValue), _ => m < sbyte.MinValue ? sbyte.MinValue : m > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)m };
        public static sbyte CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((sbyte)s), 1 => unchecked((sbyte)u), 2 => (sbyte)NumberCreation.Clamped(d, sbyte.MinValue, sbyte.MaxValue), _ => m < sbyte.MinValue ? sbyte.MinValue : m > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)m };
    }

    static partial class StaticByteMembers
    {
        public static byte CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (byte)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToByteFromInt64(s), 1 => Checked.ToByteFromUInt64(u), 2 => Checked.ToByteFromDouble(d), _ => (byte)m };
        public static byte CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < 0 ? (byte)0 : s > byte.MaxValue ? byte.MaxValue : (byte)s, 1 => u > (ulong)byte.MaxValue ? byte.MaxValue : (byte)u, 2 => (byte)NumberCreation.Clamped(d, byte.MinValue, byte.MaxValue), _ => m < (byte)0 ? (byte)0 : m > byte.MaxValue ? byte.MaxValue : (byte)m };
        public static byte CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((byte)s), 1 => unchecked((byte)u), 2 => (byte)NumberCreation.Clamped(d, byte.MinValue, byte.MaxValue), _ => m < (byte)0 ? (byte)0 : m > byte.MaxValue ? byte.MaxValue : (byte)m };
    }

    static partial class StaticInt16Members
    {
        public static short CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (short)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToInt16FromInt64(s), 1 => Checked.ToInt16FromUInt64(u), 2 => Checked.ToInt16FromDouble(d), _ => (short)m };
        public static short CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < short.MinValue ? short.MinValue : s > short.MaxValue ? short.MaxValue : (short)s, 1 => u > (ulong)short.MaxValue ? short.MaxValue : (short)u, 2 => (short)NumberCreation.Clamped(d, short.MinValue, short.MaxValue), _ => m < short.MinValue ? short.MinValue : m > short.MaxValue ? short.MaxValue : (short)m };
        public static short CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((short)s), 1 => unchecked((short)u), 2 => (short)NumberCreation.Clamped(d, short.MinValue, short.MaxValue), _ => m < short.MinValue ? short.MinValue : m > short.MaxValue ? short.MaxValue : (short)m };
    }

    static partial class StaticUInt16Members
    {
        public static ushort CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (ushort)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToUInt16FromInt64(s), 1 => Checked.ToUInt16FromUInt64(u), 2 => Checked.ToUInt16FromDouble(d), _ => (ushort)m };
        public static ushort CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < 0 ? (ushort)0 : s > ushort.MaxValue ? ushort.MaxValue : (ushort)s, 1 => u > (ulong)ushort.MaxValue ? ushort.MaxValue : (ushort)u, 2 => (ushort)NumberCreation.Clamped(d, ushort.MinValue, ushort.MaxValue), _ => m < (ushort)0 ? (ushort)0 : m > ushort.MaxValue ? ushort.MaxValue : (ushort)m };
        public static ushort CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((ushort)s), 1 => unchecked((ushort)u), 2 => (ushort)NumberCreation.Clamped(d, ushort.MinValue, ushort.MaxValue), _ => m < (ushort)0 ? (ushort)0 : m > ushort.MaxValue ? ushort.MaxValue : (ushort)m };
    }

    static partial class StaticInt32Members
    {
        public static int CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (int)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToInt32FromInt64(s), 1 => Checked.ToInt32FromUInt64(u), 2 => Checked.ToInt32FromDouble(d), _ => (int)m };
        public static int CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < int.MinValue ? int.MinValue : s > int.MaxValue ? int.MaxValue : (int)s, 1 => u > (ulong)int.MaxValue ? int.MaxValue : (int)u, 2 => (int)d, _ => m < int.MinValue ? int.MinValue : m > int.MaxValue ? int.MaxValue : (int)m };
        public static int CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((int)s), 1 => unchecked((int)u), 2 => (int)d, _ => m < int.MinValue ? int.MinValue : m > int.MaxValue ? int.MaxValue : (int)m };
    }

    static partial class StaticUInt32Members
    {
        public static uint CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (uint)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToUInt32FromInt64(s), 1 => Checked.ToUInt32FromUInt64(u), 2 => Checked.ToUInt32FromDouble(d), _ => (uint)m };
        public static uint CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < 0 ? (uint)0 : s > uint.MaxValue ? uint.MaxValue : (uint)s, 1 => u > (ulong)uint.MaxValue ? uint.MaxValue : (uint)u, 2 => (uint)d, _ => m < (uint)0 ? (uint)0 : m > uint.MaxValue ? uint.MaxValue : (uint)m };
        public static uint CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((uint)s), 1 => unchecked((uint)u), 2 => (uint)d, _ => m < (uint)0 ? (uint)0 : m > uint.MaxValue ? uint.MaxValue : (uint)m };
    }

    static partial class StaticInt64Members
    {
        public static long CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (long)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToInt64FromInt64(s), 1 => Checked.ToInt64FromUInt64(u), 2 => Checked.ToInt64FromDouble(d), _ => (long)m };
        public static long CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s, 1 => u > (ulong)long.MaxValue ? long.MaxValue : (long)u, 2 => (long)d, _ => m < long.MinValue ? long.MinValue : m > long.MaxValue ? long.MaxValue : (long)m };
        public static long CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((long)s), 1 => unchecked((long)u), 2 => (long)d, _ => m < long.MinValue ? long.MinValue : m > long.MaxValue ? long.MaxValue : (long)m };
    }

    static partial class StaticUInt64Members
    {
        public static ulong CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (ulong)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => Checked.ToUInt64FromInt64(s), 1 => Checked.ToUInt64FromUInt64(u), 2 => Checked.ToUInt64FromDouble(d), _ => (ulong)m };
        public static ulong CreateSaturating<TOther>(TOther value) => NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s < 0 ? (ulong)0 : (ulong)s, 1 => u, 2 => (ulong)d, _ => m < (ulong)0 ? (ulong)0 : m > ulong.MaxValue ? ulong.MaxValue : (ulong)m };
        public static ulong CreateTruncating<TOther>(TOther value) => NumberCreation.KindTruncating(value, out var s, out var u, out var d, out var m) switch { 0 => unchecked((ulong)s), 1 => unchecked((ulong)u), 2 => (ulong)d, _ => m < (ulong)0 ? (ulong)0 : m > ulong.MaxValue ? ulong.MaxValue : (ulong)m };
    }

    static partial class StaticSingleMembers
    {
        public static float CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (float)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (float)s, 1 => (float)u, 2 => (float)d, _ => (float)m };
        public static float CreateSaturating<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (float)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (float)s, 1 => (float)u, 2 => (float)d, _ => (float)m };
        public static float CreateTruncating<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (float)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (float)s, 1 => (float)u, 2 => (float)d, _ => (float)m };
    }

    static partial class StaticDoubleMembers
    {
        public static double CreateChecked<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (double)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (double)s, 1 => (double)u, 2 => (double)d, _ => (double)m };
        public static double CreateSaturating<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (double)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (double)s, 1 => (double)u, 2 => (double)d, _ => (double)m };
        public static double CreateTruncating<TOther>(TOther value) => value is System.Numerics.BigInteger big ? (double)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => (double)s, 1 => (double)u, 2 => (double)d, _ => (double)m };
    }
}
