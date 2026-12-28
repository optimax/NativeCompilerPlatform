// The instance members of .NET's Int128 and UInt128 (TO-DO "Native C#: Int128 and UInt128"), by the usual convention: the
// receiver first, the stand-in where .NET takes its struct.
#nullable enable

namespace NativeCore
{
    using System;
    static partial class UInt128Members
    {
        public static string ToString(this NativeUInt128 value) => Int128Text.Format(value, false, null, null);
        public static string ToString(this NativeUInt128 value, string? format) => Int128Text.Format(value, false, format, null);
        public static string ToString(this NativeUInt128 value, IFormatProvider? provider) => Int128Text.Format(value, false, null, provider);
        public static string ToString(this NativeUInt128 value, string? format, IFormatProvider? provider) => Int128Text.Format(value, false, format, provider);
        public static int CompareTo(this NativeUInt128 value, NativeUInt128 other) => value.CompareTo(other);
        public static int CompareTo(this NativeUInt128 value, object? obj) =>
            obj is NativeUInt128 other ? value.CompareTo(other) : obj == null ? 1 : throw new ArgumentException("Object must be of type UInt128.");
        public static bool Equals(this NativeUInt128 value, NativeUInt128 other) => value.Equals(other);
        public static bool Equals(this NativeUInt128 value, object? obj) => value.Equals(obj);
        public static int GetHashCode(this NativeUInt128 value) => value.GetHashCode();
    }

    static partial class Int128Members
    {
        public static string ToString(this NativeInt128 value) => Int128Text.Format(value.Bits, value.IsNegative, null, null);
        public static string ToString(this NativeInt128 value, string? format) => Format(value, format, null);
        public static string ToString(this NativeInt128 value, IFormatProvider? provider) => Format(value, null, provider);
        public static string ToString(this NativeInt128 value, string? format, IFormatProvider? provider) => Format(value, format, provider);
        public static int CompareTo(this NativeInt128 value, NativeInt128 other) => value.CompareTo(other);
        public static int CompareTo(this NativeInt128 value, object? obj) =>
            obj is NativeInt128 other ? value.CompareTo(other) : obj == null ? 1 : throw new ArgumentException("Object must be of type Int128.");
        public static bool Equals(this NativeInt128 value, NativeInt128 other) => value.Equals(other);
        public static bool Equals(this NativeInt128 value, object? obj) => value.Equals(obj);
        public static int GetHashCode(this NativeInt128 value) => value.GetHashCode();

        /// <summary>Hexadecimal of the two's complement, decimal of the sign and magnitude.</summary>
        static string Format(NativeInt128 value, string? format, IFormatProvider? provider) =>
            format != null && format.Length > 0 && (format[0] == 'X' || format[0] == 'x') ? Int128Text.Format(value.Bits, false, format, provider) : Int128Text.Format(value.Bits, value.IsNegative, format, provider);
    }
}
