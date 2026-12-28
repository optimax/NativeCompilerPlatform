// Convert's conversions of an object (TO-DO "Self-Hosting: .NET Members II"). .NET's casts the object to IConvertible,
// whose methods convert as Convert's overloads of the object's type do; the core has no IConvertible, so these convert
// the boxes of the primitive types, decimal and string by those overloads' rules: null is 0; a bool is 1 or 0 (but not a
// char); an integer is checked against the result's range; a double or a float is rounded to the nearest integer, ties
// to even, then checked (an sbyte, a byte, a short or a ushort through an int, as .NET's); a decimal is rounded so too;
// a string is parsed as the result's Parse parses it; an enum's box is its underlying value, as .NET's Enum converts it
// (EnumValue); each with .NET's exceptions. Convert's overloads of each type are ConvertOverloads.cs.
#nullable enable

namespace NativeCore
{
    using System;
    static partial class StaticConvertMembers
    {
        public static sbyte ToSByte(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, sbyte.MinValue, (ulong)sbyte.MaxValue, "a signed byte", out var bits)) return (sbyte)bits;
            return value switch
            {
                double d => (sbyte)Narrow(Int32Of(d), sbyte.MinValue, sbyte.MaxValue, "a signed byte"),
                float f => (sbyte)Narrow(Int32Of(f), sbyte.MinValue, sbyte.MaxValue, "a signed byte"),
                decimal m => DecimalValue.ToSByte(Rounded(m)),
                string s => sbyte.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToSByte(underlying) : throw NotConvertible(value, "SByte"),
            };
        }

        public static byte ToByte(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, byte.MinValue, byte.MaxValue, "an unsigned byte", out var bits)) return (byte)bits;
            return value switch
            {
                double d => (byte)Narrow(Int32Of(d), byte.MinValue, byte.MaxValue, "an unsigned byte"),
                float f => (byte)Narrow(Int32Of(f), byte.MinValue, byte.MaxValue, "an unsigned byte"),
                decimal m => DecimalValue.ToByte(Rounded(m)),
                string s => byte.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToByte(underlying) : throw NotConvertible(value, "Byte"),
            };
        }

        public static short ToInt16(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, short.MinValue, (ulong)short.MaxValue, "an Int16", out var bits)) return (short)bits;
            return value switch
            {
                double d => (short)Narrow(Int32Of(d), short.MinValue, short.MaxValue, "an Int16"),
                float f => (short)Narrow(Int32Of(f), short.MinValue, short.MaxValue, "an Int16"),
                decimal m => DecimalValue.ToInt16(Rounded(m)),
                string s => short.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToInt16(underlying) : throw NotConvertible(value, "Int16"),
            };
        }

        public static ushort ToUInt16(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, ushort.MinValue, ushort.MaxValue, "a UInt16", out var bits)) return (ushort)bits;
            return value switch
            {
                double d => (ushort)Narrow(Int32Of(d), ushort.MinValue, ushort.MaxValue, "a UInt16"),
                float f => (ushort)Narrow(Int32Of(f), ushort.MinValue, ushort.MaxValue, "a UInt16"),
                decimal m => DecimalValue.ToUInt16(Rounded(m)),
                string s => ushort.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToUInt16(underlying) : throw NotConvertible(value, "UInt16"),
            };
        }

        public static int ToInt32(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, int.MinValue, int.MaxValue, "an Int32", out var bits)) return (int)bits;
            return value switch
            {
                double d => Int32Of(d),
                float f => Int32Of(f),
                decimal m => DecimalValue.ToInt32(Rounded(m)),
                string s => int.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToInt32(underlying) : throw NotConvertible(value, "Int32"),
            };
        }

        public static uint ToUInt32(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, uint.MinValue, uint.MaxValue, "a UInt32", out var bits)) return (uint)bits;
            return value switch
            {
                double d => UInt32Of(d),
                float f => UInt32Of(f),
                decimal m => DecimalValue.ToUInt32(Rounded(m)),
                string s => uint.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToUInt32(underlying) : throw NotConvertible(value, "UInt32"),
            };
        }

        public static long ToInt64(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, long.MinValue, long.MaxValue, "an Int64", out var bits)) return (long)bits;
            return value switch
            {
                double d => Int64Of(d),
                float f => Int64Of(f),
                decimal m => DecimalValue.ToInt64(Rounded(m)),
                string s => long.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToInt64(underlying) : throw NotConvertible(value, "Int64"),
            };
        }

        public static ulong ToUInt64(object? value)
        {
            if (value == null) return 0;
            if (Integral(value, 0, ulong.MaxValue, "a UInt64", out var bits)) return bits;
            return value switch
            {
                double d => UInt64Of(d),
                float f => UInt64Of(f),
                decimal m => DecimalValue.ToUInt64(Rounded(m)),
                string s => ulong.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToUInt64(underlying) : throw NotConvertible(value, "UInt64"),
            };
        }

        public static char ToChar(object? value)
        {
            if (value == null) return '\0';
            if (value is bool) throw InvalidCast("Boolean", "Char");
            if (Integral(value, char.MinValue, char.MaxValue, "a character", out var bits)) return (char)bits;
            return value switch
            {
                double => throw InvalidCast("Double", "Char"),
                float => throw InvalidCast("Single", "Char"),
                decimal => throw InvalidCast("Decimal", "Char"),
                string s => char.Parse(s),
                _ => EnumValue(value) is { } underlying ? ToChar(underlying) : throw NotConvertible(value, "Char"),
            };
        }

        public static double ToDouble(object? value) => value switch
        {
            null => 0,
            bool b => b ? 1 : 0,
            char => throw InvalidCast("Char", "Double"),
            sbyte v => v,
            byte v => v,
            short v => v,
            ushort v => v,
            int v => v,
            uint v => v,
            long v => v,
            ulong v => v,
            float v => v,
            double v => v,
            decimal m => DecimalValue.ToDouble(Intrinsics.Decimal(m)),
            string s => double.Parse(s),
            _ => EnumValue(value) is { } underlying ? ToDouble(underlying) : throw NotConvertible(value, "Double"),
        };

        public static float ToSingle(object? value) => value switch
        {
            null => 0,
            bool b => b ? 1 : 0,
            char => throw InvalidCast("Char", "Single"),
            sbyte v => v,
            byte v => v,
            short v => v,
            ushort v => v,
            int v => v,
            uint v => v,
            long v => v,
            ulong v => v,
            float v => v,
            double v => (float)v,
            decimal m => DecimalValue.ToSingle(Intrinsics.Decimal(m)),
            string s => float.Parse(s),
            _ => EnumValue(value) is { } underlying ? ToSingle(underlying) : throw NotConvertible(value, "Single"),
        };

        public static decimal ToDecimal(object? value) => value switch
        {
            null => Intrinsics.Decimal(DecimalValue.FromInt64(0)),
            bool b => Intrinsics.Decimal(DecimalValue.FromInt64(b ? 1 : 0)),
            char => throw InvalidCast("Char", "Decimal"),
            sbyte v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            byte v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            short v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            ushort v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            int v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            uint v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            long v => Intrinsics.Decimal(DecimalValue.FromInt64(v)),
            ulong v => Intrinsics.Decimal(DecimalValue.FromUInt64(v)),
            float v => Intrinsics.Decimal(DecimalValue.FromSingle(v)),
            double v => Intrinsics.Decimal(DecimalValue.FromDouble(v)),
            decimal m => m,
            string s => decimal.Parse(s),
            _ => EnumValue(value) is { } underlying ? ToDecimal(underlying) : throw NotConvertible(value, "Decimal"),
        };

        /// <summary>
        /// A box of an integer type, a bool or a char: its value as the result's bits, OverflowException for the result's
        /// type outside [min, max]; false for another box.
        /// </summary>
        static bool Integral(object value, long min, ulong max, string type, out ulong bits)
        {
            long signed;
            switch (value)
            {
                case bool b: bits = b ? 1UL : 0UL; return true;
                case ulong u:
                    if (u > max) throw Overflow(type);
                    bits = u;
                    return true;
                case char c: signed = c; break;
                case sbyte v: signed = v; break;
                case byte v: signed = v; break;
                case short v: signed = v; break;
                case ushort v: signed = v; break;
                case int v: signed = v; break;
                case uint v: signed = v; break;
                case long v: signed = v; break;
                default:
                    bits = 0;
                    return false;
            }
            if (signed < min || signed > 0 && (ulong)signed > max) throw Overflow(type);
            bits = (ulong)signed;
            return true;
        }

        static int Narrow(int value, int min, int max, string type) => value < min || value > max ? throw Overflow(type) : value;

        /// <summary>.NET's Convert.ToInt32(double): the nearest int, ties to even.</summary>
        static int Int32Of(double value)
        {
            if (value >= 0)
            {
                if (value < 2147483647.5)
                {
                    int result = (int)value;
                    double dif = value - result;
                    if (dif > 0.5 || dif == 0.5 && (result & 1) != 0) result++;
                    return result;
                }
            }
            else if (value >= -2147483648.5)
            {
                int result = (int)value;
                double dif = value - result;
                if (dif < -0.5 || dif == -0.5 && (result & 1) != 0) result--;
                return result;
            }
            throw Overflow("an Int32");
        }

        /// <summary>.NET's Convert.ToUInt32(double).</summary>
        static uint UInt32Of(double value)
        {
            if (value >= -0.5 && value < 4294967295.5)
            {
                uint result = (uint)value;
                double dif = value - result;
                if (dif > 0.5 || dif == 0.5 && (result & 1) != 0) result++;
                return result;
            }
            throw Overflow("a UInt32");
        }

        /// <summary>.NET's Convert.ToInt64(double): checked((long)Math.Round(value)).</summary>
        static long Int64Of(double value)
        {
            var rounded = RoundedToEven(value);
            if (!(rounded >= -9223372036854775808.0 && rounded < 9223372036854775808.0)) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            return (long)rounded;
        }

        /// <summary>.NET's Convert.ToUInt64(double): checked((ulong)Math.Round(value)).</summary>
        static ulong UInt64Of(double value)
        {
            var rounded = RoundedToEven(value);
            if (!(rounded > -1.0 && rounded < 18446744073709551616.0)) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            return (ulong)rounded;
        }

        /// <summary>The nearest integer, ties to even; one of 2^52 or more, an infinity or a NaN as it is.</summary>
        static double RoundedToEven(double value)
        {
            if (!(value < 4503599627370496.0 && value > -4503599627370496.0)) return value;
            long whole = (long)value;
            double dif = value - whole;
            if (dif > 0.5 || dif == 0.5 && (whole & 1) != 0) whole++;
            else if (dif < -0.5 || dif == -0.5 && (whole & 1) != 0) whole--;
            return whole;
        }

        static DecimalValue Rounded(decimal value) => DecimalValue.Round(Intrinsics.Decimal(value), 0, false);

        static Exception InvalidCast(string from, string to) => new InvalidCastException("Invalid cast from '" + from + "' to '" + to + "'.");

        /// <summary>A box that is not convertible, as .NET's cast to IConvertible fails, a DateTime's and an enum's as their conversions do.</summary>
        static Exception NotConvertible(object value, string to)
        {
            if (value is DateTime) return InvalidCast("DateTime", to);
            if (value is NativeDBNull) return new InvalidCastException("Object cannot be cast from DBNull to other types.");
            if (Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(value)) != null) return InvalidCast("Enum", to);
            return new InvalidCastException("Unable to cast object of type '" + value.GetType() + "' to type 'System.IConvertible'.");
        }
        /// <summary>
        /// An enum's box: its value as a box of its underlying type, as .NET's Enum gives it to IConvertible's conversions
        /// (Intrinsics.EnumBits, a signed type's sign-extended, an unsigned type's zero-extended); null for another object.
        /// </summary>
        static object? EnumValue(object value)
        {
            var underlying = Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(value));
            if (underlying == null) return null;
            long bits = Intrinsics.EnumBits(value);
            return underlying switch
            {
                "System.SByte" => (object)(sbyte)bits,
                "System.Byte" => (object)(byte)bits,
                "System.Int16" => (object)(short)bits,
                "System.UInt16" => (object)(ushort)bits,
                "System.Int32" => (object)(int)bits,
                "System.UInt32" => (object)(uint)bits,
                "System.UInt64" => (object)unchecked((ulong)bits),
                _ => (object)bits,
            };
        }
    }
}
