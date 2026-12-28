// Integer formatting, as .NET's ToString() writes integers with the invariant culture: a '-' and the decimal digits,
// .NET's standard formats (G, D, N, F, E, P and C by IntegerFormat; X and B of the bits; TO-DO "Native C#: The Integers'
// Standard Formats"), and the custom formats (IntegerFormat.Custom; TO-DO "Native C#: Custom Numeric Formats"). The members of the
// integer types that the core implements (NativeCore.Implementation) use it, with the number format of the provider they
// take, the current culture's for none (Text and TextUnsigned; TO-DO "Native C#: Cultures"). A standard format's form whose
// letter is not an integer's throws .NET's FormatException.
// CompareTo gives what .NET's does: -1, 0 or 1, and for the types narrower than int the difference.
#nullable enable
namespace NativeCore
{
    static class Number
    {
        /// <summary>The decimal digits of value, after a '-' when it is negative; long.MinValue included.</summary>
        public static string Format(long value)
        {
            if (value >= 0) return FormatUnsigned((ulong)value, false);
            // -long.MinValue does not fit a long, so the magnitude is taken as an unsigned value.
            return FormatUnsigned(unchecked((ulong)(-(value + 1)) + 1), true);
        }

        /// <summary>The decimal digits of value, after a '-' when negative is set.</summary>
        public static string FormatUnsigned(ulong value, bool negative)
        {
            var digits = new char[21];
            int at = digits.Length;
            do
            {
                at--;
                digits[at] = (char)('0' + (int)(value % 10));
                value /= 10;
            }
            while (value != 0);
            if (negative)
            {
                at--;
                digits[at] = '-';
            }
            return Intrinsics.StringOf(digits, at, digits.Length - at);
        }

        /// <summary>How many decimal digits value has, 1 to 20: what WriteDigits writes.</summary>
        public static int DigitCount(ulong value)
        {
            int count = 1;
            ulong bound = 10;
            while (value >= bound)
            {
                count++;
                // 10^19 is the greatest power of ten a ulong holds: a value of at least it has 20 digits.
                if (count == 20) break;
                bound *= 10;
            }
            return count;
        }

        /// <summary>
        /// The decimal digits of value written into chars as FormatUnsigned writes them, the last at end - 1 (DigitCount of them),
        /// so that a StringBuilder takes a number's text into its own array without a string (TO-DO "Native C#: StringBuilder.Append
        /// of a Number Without a String Per Number").
        /// </summary>
        public static void WriteDigits(ulong value, char[] chars, int end)
        {
            do
            {
                end--;
                chars[end] = (char)('0' + (int)(value % 10));
                value /= 10;
            }
            while (value != 0);
        }

        /// <summary>A signed integer of the bits given in a format; X and x write a negative in its type's two's complement.</summary>
        public static string Format(long value, string? format, int bits)
        {
            if (format == null || format.Length == 0) return Format(value);
            char kind = format[0];
            bool standard = IntegerFormat.IsStandard(format);
            if (standard && (kind == 'X' || kind == 'x'))
            {
                ulong mask = bits == 64 ? ulong.MaxValue : (1UL << bits) - 1;
                return Hexadecimal(unchecked((ulong)value) & mask, kind == 'X', Precision(format));
            }
            if (standard && (kind == 'B' || kind == 'b')) return IntegerFormat.Binary(0, unchecked((ulong)value) & (bits == 64 ? ulong.MaxValue : (1UL << bits) - 1), Precision(format));
            bool negative = value < 0;
            ulong magnitude = negative ? unchecked((ulong)(-(value + 1)) + 1) : (ulong)value;
            return Decimal(magnitude, negative, format);
        }

        /// <summary>An unsigned integer in a format.</summary>
        public static string FormatUnsigned(ulong value, string? format)
        {
            if (format == null || format.Length == 0) return FormatUnsigned(value, false);
            char kind = format[0];
            bool standard = IntegerFormat.IsStandard(format);
            if (standard && (kind == 'X' || kind == 'x')) return Hexadecimal(value, kind == 'X', Precision(format));
            if (standard && (kind == 'B' || kind == 'b')) return IntegerFormat.Binary(0, value, Precision(format));
            return Decimal(value, false, format);
        }

        /// <summary>A standard format (IntegerFormat), or a custom one (TO-DO "Native C#: Custom Numeric Formats").</summary>
        static string Decimal(ulong magnitude, bool negative, string format)
        {
            var digits = FormatUnsigned(magnitude, false);
            return IntegerFormat.Standard(digits, negative, format) ?? IntegerFormat.Custom(digits, negative, format);
        }

        // ----- With a provider (TO-DO "Native C#: Cultures"): its number format's, the current culture's for none, as .NET's
        // ToString writes an integer; X and B, and a value that is not negative without a format, need none. -----

        /// <summary>A signed integer as ToString() and ToString(provider) write it: the digits, after the negative sign of the provider's culture.</summary>
        public static string Text(long value, System.IFormatProvider? provider)
        {
            if (value >= 0) return FormatUnsigned((ulong)value, false);
            var sign = NativeNumberFormatInfo.Of(provider).NegativeSign;
            if (sign == "-") return Format(value);
            return sign + FormatUnsigned(unchecked((ulong)(-(value + 1)) + 1), false);
        }

        /// <summary>A signed integer of the bits given in a format with the provider's number format.</summary>
        public static string Text(long value, string? format, int bits, System.IFormatProvider? provider)
        {
            if (format == null || format.Length == 0) return Text(value, provider);
            char kind = format[0];
            bool standard = IntegerFormat.IsStandard(format);
            if (standard && (kind == 'X' || kind == 'x' || kind == 'B' || kind == 'b')) return Format(value, format, bits);
            bool negative = value < 0;
            ulong magnitude = negative ? unchecked((ulong)(-(value + 1)) + 1) : (ulong)value;
            return Decimal(magnitude, negative, format, NativeNumberFormatInfo.Of(provider));
        }

        /// <summary>An unsigned integer in a format with the provider's number format.</summary>
        public static string TextUnsigned(ulong value, string? format, System.IFormatProvider? provider)
        {
            if (format == null || format.Length == 0) return FormatUnsigned(value, false);
            char kind = format[0];
            bool standard = IntegerFormat.IsStandard(format);
            if (standard && (kind == 'X' || kind == 'x' || kind == 'B' || kind == 'b')) return FormatUnsigned(value, format);
            return Decimal(value, false, format, NativeNumberFormatInfo.Of(provider));
        }

        static string Decimal(ulong magnitude, bool negative, string format, NativeNumberFormatInfo nfi)
        {
            var digits = FormatUnsigned(magnitude, false);
            return IntegerFormat.Standard(digits, negative, format, nfi) ?? IntegerFormat.Custom(digits, negative, format, nfi);
        }

        /// <summary>The minimum of digits after a standard format's letter; 1 without one.</summary>
        static int Precision(string format)
        {
            int value = 0;
            for (int i = 1; i < format.Length; i++)
            {
                char c = format[i];
                // Not reached: such a format is a custom one (IntegerFormat.IsStandard).
                if (c < '0' || c > '9') throw new System.NotSupportedException("The format '" + format + "' is not supported natively.");
                value = value * 10 + (c - '0');
            }
            return format.Length == 1 ? 1 : value;
        }

        static string Hexadecimal(ulong value, bool upper, int minimum)
        {
            var digits = new char[16];
            int at = digits.Length;
            do
            {
                int nibble = (int)(value & 15);
                at--;
                digits[at] = (char)(nibble < 10 ? '0' + nibble : (upper ? 'A' : 'a') + nibble - 10);
                value >>= 4;
            }
            while (value != 0);
            var text = Intrinsics.StringOf(digits, at, digits.Length - at);
            return text.Length < minimum ? new string('0', minimum - text.Length) + text : text;
        }
    }

    /// <summary>The instance members of int that the core implements.</summary>
    static partial class Int32Members
    {
        public static int CompareTo(this int value, int other) => value < other ? -1 : value > other ? 1 : 0;
        // IComparable's CompareTo, as .NET's (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
        public static int CompareTo(this int value, object? obj) => obj == null ? 1 : obj is int o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Int32.");
        public static bool Equals(this int value, int other) => value == other;
        public static string ToString(this int value) => Number.Text(value, null);
        public static string ToString(this int value, string? format) => Number.Text(value, format, 32, null);
        public static string ToString(this int value, System.IFormatProvider? provider) => Number.Text(value, provider);
        public static string ToString(this int value, string? format, System.IFormatProvider? provider) => Number.Text(value, format, 32, provider);
    }

    /// <summary>The instance members of long that the core implements.</summary>
    static partial class Int64Members
    {
        public static int CompareTo(this long value, long other) => value < other ? -1 : value > other ? 1 : 0;
        public static int CompareTo(this long value, object? obj) => obj == null ? 1 : obj is long o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Int64.");
        public static bool Equals(this long value, long other) => value == other;
        public static string ToString(this long value) => Number.Text(value, null);
        public static string ToString(this long value, string? format) => Number.Text(value, format, 64, null);
        public static string ToString(this long value, System.IFormatProvider? provider) => Number.Text(value, provider);
        public static string ToString(this long value, string? format, System.IFormatProvider? provider) => Number.Text(value, format, 64, provider);
    }

    /// <summary>The instance members of uint that the core implements.</summary>
    static partial class UInt32Members
    {
        public static int CompareTo(this uint value, uint other) => value < other ? -1 : value > other ? 1 : 0;
        public static int CompareTo(this uint value, object? obj) => obj == null ? 1 : obj is uint o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type UInt32.");
        public static bool Equals(this uint value, uint other) => value == other;
        public static string ToString(this uint value) => Number.FormatUnsigned(value, false);
        public static string ToString(this uint value, string? format) => Number.TextUnsigned(value, format, null);
        public static string ToString(this uint value, System.IFormatProvider? provider) => Number.FormatUnsigned(value, false);
        public static string ToString(this uint value, string? format, System.IFormatProvider? provider) => Number.TextUnsigned(value, format, provider);
    }

    /// <summary>The instance members of ulong that the core implements.</summary>
    /// <summary>The instance members of nint and nuint that the core implements: their text, as a long's and a ulong's (TO-DO "Self-Hosting: The Gaps").</summary>
    static partial class IntPtrMembers
    {
#if X86
        const int Bits = 32;
#else
        const int Bits = 64;
#endif
        public static string ToString(this nint value) => Number.Text((long)value, null);
        public static string ToString(this nint value, string? format) => Number.Text((long)value, format, Bits, null);
        public static string ToString(this nint value, System.IFormatProvider? provider) => Number.Text((long)value, provider);
        public static string ToString(this nint value, string? format, System.IFormatProvider? provider) => Number.Text((long)value, format, Bits, provider);
        public static int CompareTo(this nint value, nint other) => value < other ? -1 : value > other ? 1 : 0;
        public static int CompareTo(this nint value, object? obj) => obj == null ? 1 : obj is nint o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type IntPtr.");
        public static bool Equals(this nint value, nint other) => value == other;
    }

    static partial class UIntPtrMembers
    {
        public static string ToString(this nuint value) => Number.FormatUnsigned((ulong)value, false);
        public static string ToString(this nuint value, string? format) => Number.TextUnsigned((ulong)value, format, null);
        public static string ToString(this nuint value, System.IFormatProvider? provider) => Number.FormatUnsigned((ulong)value, false);
        public static string ToString(this nuint value, string? format, System.IFormatProvider? provider) => Number.TextUnsigned((ulong)value, format, provider);
        public static int CompareTo(this nuint value, nuint other) => value < other ? -1 : value > other ? 1 : 0;
        public static int CompareTo(this nuint value, object? obj) => obj == null ? 1 : obj is nuint o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type UIntPtr.");
        public static bool Equals(this nuint value, nuint other) => value == other;
    }

    static partial class UInt64Members
    {
        public static int CompareTo(this ulong value, ulong other) => value < other ? -1 : value > other ? 1 : 0;
        public static int CompareTo(this ulong value, object? obj) => obj == null ? 1 : obj is ulong o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type UInt64.");
        public static bool Equals(this ulong value, ulong other) => value == other;
        public static string ToString(this ulong value) => Number.FormatUnsigned(value, false);
        public static string ToString(this ulong value, string? format) => Number.TextUnsigned(value, format, null);
        public static string ToString(this ulong value, System.IFormatProvider? provider) => Number.FormatUnsigned(value, false);
        public static string ToString(this ulong value, string? format, System.IFormatProvider? provider) => Number.TextUnsigned(value, format, provider);
    }

    static partial class Int16Members
    {
        public static int CompareTo(this short value, short other) => value - other;
        public static int CompareTo(this short value, object? obj) => obj == null ? 1 : obj is short o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Int16.");
        public static bool Equals(this short value, short other) => value == other;
        public static string ToString(this short value) => Number.Text(value, null);
        public static string ToString(this short value, string? format) => Number.Text(value, format, 16, null);
        public static string ToString(this short value, System.IFormatProvider? provider) => Number.Text(value, provider);
        public static string ToString(this short value, string? format, System.IFormatProvider? provider) => Number.Text(value, format, 16, provider);
    }

    static partial class UInt16Members
    {
        public static int CompareTo(this ushort value, ushort other) => value - other;
        public static int CompareTo(this ushort value, object? obj) => obj == null ? 1 : obj is ushort o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type UInt16.");
        public static bool Equals(this ushort value, ushort other) => value == other;
        public static string ToString(this ushort value) => Number.FormatUnsigned(value, false);
        public static string ToString(this ushort value, string? format) => Number.TextUnsigned(value, format, null);
        public static string ToString(this ushort value, System.IFormatProvider? provider) => Number.FormatUnsigned(value, false);
        public static string ToString(this ushort value, string? format, System.IFormatProvider? provider) => Number.TextUnsigned(value, format, provider);
    }

    static partial class ByteMembers
    {
        public static int CompareTo(this byte value, byte other) => value - other;
        public static int CompareTo(this byte value, object? obj) => obj == null ? 1 : obj is byte o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Byte.");
        public static bool Equals(this byte value, byte other) => value == other;
        public static string ToString(this byte value) => Number.FormatUnsigned(value, false);
        public static string ToString(this byte value, string? format) => Number.TextUnsigned(value, format, null);
        public static string ToString(this byte value, System.IFormatProvider? provider) => Number.FormatUnsigned(value, false);
        public static string ToString(this byte value, string? format, System.IFormatProvider? provider) => Number.TextUnsigned(value, format, provider);
    }

    static partial class SByteMembers
    {
        public static int CompareTo(this sbyte value, sbyte other) => value - other;
        public static int CompareTo(this sbyte value, object? obj) => obj == null ? 1 : obj is sbyte o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type SByte.");
        public static bool Equals(this sbyte value, sbyte other) => value == other;
        public static string ToString(this sbyte value) => Number.Text(value, null);
        public static string ToString(this sbyte value, string? format) => Number.Text(value, format, 8, null);
        public static string ToString(this sbyte value, System.IFormatProvider? provider) => Number.Text(value, provider);
        public static string ToString(this sbyte value, string? format, System.IFormatProvider? provider) => Number.Text(value, format, 8, provider);
    }

    static class BooleanMembers
    {
        public static System.TypeCode GetTypeCode(this bool value) => System.TypeCode.Boolean;
        public static int CompareTo(this bool value, bool other) => value == other ? 0 : value ? 1 : -1;
        public static int CompareTo(this bool value, object? obj) => obj == null ? 1 : obj is bool o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Boolean.");
        public static bool Equals(this bool value, bool other) => value == other;
        public static string ToString(this bool value) => value ? "True" : "False";
        public static string ToString(this bool value, System.IFormatProvider? provider) => value ? "True" : "False";

        /// <summary>"True" or "False" into a span; false, and nothing written, when it does not fit (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest").</summary>
        public static bool TryFormat(this bool value, System.Span<char> destination, out int charsWritten)
        {
            var text = value ? "True" : "False";
            charsWritten = 0;
            if (destination.Length < text.Length) return false;
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }
    }

    /// <summary>The instance members of double that the core implements: .NET's order and equality, NaN equal to itself and before every number.</summary>
    static partial class DoubleMembers
    {
        public static int CompareTo(this double value, double other) =>
            value < other ? -1 : value > other ? 1 : value == other ? 0 : value != value ? (other != other ? 0 : -1) : 1;
        public static int CompareTo(this double value, object? obj) => obj == null ? 1 : obj is double o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Double.");
        public static bool Equals(this double value, double other) => value == other || value != value && other != other;
        public static bool Equals(this double value, object? obj) => obj is double other && Equals(value, other);

        // Formatting (TO-DO "M6: Binder: .NET Members III"): the shortest digits that read back as the value by default, with
        // the provider's number format, the current culture's for none (TO-DO "Native C#: Cultures").
        public static string ToString(this double value) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Current);
        public static string ToString(this double value, string? format) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Current);
        public static string ToString(this double value, System.IFormatProvider? provider) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Of(provider));
        public static string ToString(this double value, string? format, System.IFormatProvider? provider) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Of(provider));

        /// <summary>.NET's hash: the bits' halves xored, with every NaN and both zeros as their exponent alone, since they are equal (TO-DO "M6: Binder: .NET Members III").</summary>
        public static int GetHashCode(this double value)
        {
            long bits = Intrinsics.BitsOf(value);
            if (value == 0 || value != value) bits &= 0x7FF0000000000000;
            return unchecked((int)bits ^ (int)(bits >> 32));
        }
    }

    /// <summary>The static members of double that the core implements: what a value is, by its bits, as .NET's (TO-DO "M6: Binder: .NET Members III").</summary>
    static partial class StaticDoubleMembers
    {
        const long Magnitude = long.MaxValue;
        const long Exponent = 0x7FF0000000000000;

        public static bool IsNaN(double d) => d != d;
        public static bool IsInfinity(double d) => (Intrinsics.BitsOf(d) & Magnitude) == Exponent;
        public static bool IsPositiveInfinity(double d) => d == double.PositiveInfinity;
        public static bool IsNegativeInfinity(double d) => d == double.NegativeInfinity;
        public static bool IsFinite(double d) => (Intrinsics.BitsOf(d) & Magnitude) < Exponent;

        /// <summary>Whether the sign bit is set: true for -0 and a negative NaN too.</summary>
        public static bool IsNegative(double d) => Intrinsics.BitsOf(d) < 0;
        public static bool IsPositive(double d) => Intrinsics.BitsOf(d) >= 0;

        public static bool IsNormal(double d)
        {
            long bits = Intrinsics.BitsOf(d) & Magnitude;
            return bits < Exponent && (bits & Exponent) != 0;
        }

        public static bool IsSubnormal(double d)
        {
            long bits = Intrinsics.BitsOf(d) & Magnitude;
            return bits != 0 && (bits & Exponent) == 0;
        }
    }

    /// <summary>The instance members of float that the core implements, as double's.</summary>
    static partial class SingleMembers
    {
        public static int CompareTo(this float value, float other) =>
            value < other ? -1 : value > other ? 1 : value == other ? 0 : value != value ? (other != other ? 0 : -1) : 1;
        public static int CompareTo(this float value, object? obj) => obj == null ? 1 : obj is float o ? CompareTo(value, o) : throw new System.ArgumentException("Object must be of type Single.");
        public static bool Equals(this float value, float other) => value == other || value != value && other != other;
        public static bool Equals(this float value, object? obj) => obj is float other && Equals(value, other);
        public static string ToString(this float value) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Current);
        public static string ToString(this float value, string? format) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Current);
        public static string ToString(this float value, System.IFormatProvider? provider) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Of(provider));
        public static string ToString(this float value, string? format, System.IFormatProvider? provider) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Of(provider));

        /// <summary>.NET's hash: the bits, with every NaN and both zeros as their exponent alone.</summary>
        public static int GetHashCode(this float value)
        {
            int bits = Intrinsics.BitsOf(value);
            if (value == 0 || value != value) bits &= 0x7F800000;
            return bits;
        }
    }

    /// <summary>The static members of float that the core implements, as double's.</summary>
    static partial class StaticSingleMembers
    {
        const int Magnitude = int.MaxValue;
        const int Exponent = 0x7F800000;

        public static bool IsNaN(float f) => f != f;
        public static bool IsInfinity(float f) => (Intrinsics.BitsOf(f) & Magnitude) == Exponent;
        public static bool IsPositiveInfinity(float f) => f == float.PositiveInfinity;
        public static bool IsNegativeInfinity(float f) => f == float.NegativeInfinity;
        public static bool IsFinite(float f) => (Intrinsics.BitsOf(f) & Magnitude) < Exponent;
        public static bool IsNegative(float f) => Intrinsics.BitsOf(f) < 0;
        public static bool IsPositive(float f) => Intrinsics.BitsOf(f) >= 0;

        public static bool IsNormal(float f)
        {
            int bits = Intrinsics.BitsOf(f) & Magnitude;
            return bits < Exponent && (bits & Exponent) != 0;
        }

        public static bool IsSubnormal(float f)
        {
            int bits = Intrinsics.BitsOf(f) & Magnitude;
            return bits != 0 && (bits & Exponent) == 0;
        }
    }
}
