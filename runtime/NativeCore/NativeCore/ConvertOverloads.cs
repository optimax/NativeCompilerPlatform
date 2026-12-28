// Convert's overloads of each type (TO-DO "Native C#: Convert's Members"), as .NET 10's Convert has them (upstream\runtime's
// System.Private.CoreLib, Convert.cs, Convert.Base64.cs and ParseNumbers.cs): each conversion of a pair of types by the rules of
// the conversions of an object (ConvertMembers.cs), which .NET's IConvertible implementations follow; a string in a base by
// .NET's ParseNumbers; Base64 with its line breaks, and hexadecimal text; ChangeType and GetTypeCode by a TypeCode;
// ChangeType to a Type (TO-DO "Native C#: The Surface Report's Rest"), the type's runtime name giving its TypeCode, and
// typeof(X) written in the call giving X as a type argument (NativeCore.Constructed), so that a null value converted to
// a value type throws, as .NET's does; DBNull (DBNullMembers.cs).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Buffers;

    static partial class StaticConvertMembers
    {
        // ToSByte: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static sbyte ToSByte(bool value) => value ? (sbyte)1 : (sbyte)0;
        public static sbyte ToSByte(char value) => value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(sbyte value) => value;
        public static sbyte ToSByte(byte value) => value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(short value) => value < sbyte.MinValue || value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(ushort value) => value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(int value) => value < sbyte.MinValue || value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(uint value) => value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(long value) => value < sbyte.MinValue || value > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(ulong value) => value > (ulong)sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)value;
        public static sbyte ToSByte(float value) => (sbyte)Narrow(Int32Of(value), sbyte.MinValue, sbyte.MaxValue, "a signed byte");
        public static sbyte ToSByte(double value) => (sbyte)Narrow(Int32Of(value), sbyte.MinValue, sbyte.MaxValue, "a signed byte");
        public static sbyte ToSByte(decimal value) => DecimalValue.ToSByte(Rounded(value));
        public static sbyte ToSByte(DateTime value) => throw InvalidCast("DateTime", "SByte");
        public static sbyte ToSByte(string? value) => value == null ? (sbyte)0 : sbyte.Parse(value);
        public static sbyte ToSByte(string value, IFormatProvider? provider) => sbyte.Parse(value, provider);
        public static sbyte ToSByte(object? value, IFormatProvider? provider) => value is string s ? ToSByte(s, provider) : ToSByte(value);

        // ToByte: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static byte ToByte(bool value) => value ? (byte)1 : (byte)0;
        public static byte ToByte(char value) => value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(sbyte value) => value < 0 ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(byte value) => value;
        public static byte ToByte(short value) => value < 0 || value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(ushort value) => value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(int value) => value < 0 || value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(uint value) => value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(long value) => value < 0 || value > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(ulong value) => value > (ulong)byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)value;
        public static byte ToByte(float value) => (byte)Narrow(Int32Of(value), byte.MinValue, byte.MaxValue, "an unsigned byte");
        public static byte ToByte(double value) => (byte)Narrow(Int32Of(value), byte.MinValue, byte.MaxValue, "an unsigned byte");
        public static byte ToByte(decimal value) => DecimalValue.ToByte(Rounded(value));
        public static byte ToByte(DateTime value) => throw InvalidCast("DateTime", "Byte");
        public static byte ToByte(string? value) => value == null ? (byte)0 : byte.Parse(value);
        public static byte ToByte(string? value, IFormatProvider? provider) => value == null ? (byte)0 : byte.Parse(value, provider);
        public static byte ToByte(object? value, IFormatProvider? provider) => value is string s ? ToByte(s, provider) : ToByte(value);

        // ToInt16: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static short ToInt16(bool value) => value ? (short)1 : (short)0;
        public static short ToInt16(char value) => value > short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(sbyte value) => (short)value;
        public static short ToInt16(byte value) => (short)value;
        public static short ToInt16(short value) => value;
        public static short ToInt16(ushort value) => value > short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(int value) => value < short.MinValue || value > short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(uint value) => value > short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(long value) => value < short.MinValue || value > short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(ulong value) => value > (ulong)short.MaxValue ? throw Overflow("an Int16") : (short)value;
        public static short ToInt16(float value) => (short)Narrow(Int32Of(value), short.MinValue, short.MaxValue, "an Int16");
        public static short ToInt16(double value) => (short)Narrow(Int32Of(value), short.MinValue, short.MaxValue, "an Int16");
        public static short ToInt16(decimal value) => DecimalValue.ToInt16(Rounded(value));
        public static short ToInt16(DateTime value) => throw InvalidCast("DateTime", "Int16");
        public static short ToInt16(string? value) => value == null ? (short)0 : short.Parse(value);
        public static short ToInt16(string? value, IFormatProvider? provider) => value == null ? (short)0 : short.Parse(value, provider);
        public static short ToInt16(object? value, IFormatProvider? provider) => value is string s ? ToInt16(s, provider) : ToInt16(value);

        // ToUInt16: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static ushort ToUInt16(bool value) => value ? (ushort)1 : (ushort)0;
        public static ushort ToUInt16(char value) => (ushort)value;
        public static ushort ToUInt16(sbyte value) => value < 0 ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(byte value) => (ushort)value;
        public static ushort ToUInt16(short value) => value < 0 ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(ushort value) => value;
        public static ushort ToUInt16(int value) => value < 0 || value > ushort.MaxValue ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(uint value) => value > ushort.MaxValue ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(long value) => value < 0 || value > ushort.MaxValue ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(ulong value) => value > (ulong)ushort.MaxValue ? throw Overflow("a UInt16") : (ushort)value;
        public static ushort ToUInt16(float value) => (ushort)Narrow(Int32Of(value), ushort.MinValue, ushort.MaxValue, "a UInt16");
        public static ushort ToUInt16(double value) => (ushort)Narrow(Int32Of(value), ushort.MinValue, ushort.MaxValue, "a UInt16");
        public static ushort ToUInt16(decimal value) => DecimalValue.ToUInt16(Rounded(value));
        public static ushort ToUInt16(DateTime value) => throw InvalidCast("DateTime", "UInt16");
        public static ushort ToUInt16(string? value) => value == null ? (ushort)0 : ushort.Parse(value);
        public static ushort ToUInt16(string? value, IFormatProvider? provider) => value == null ? (ushort)0 : ushort.Parse(value, provider);
        public static ushort ToUInt16(object? value, IFormatProvider? provider) => value is string s ? ToUInt16(s, provider) : ToUInt16(value);

        // ToInt32: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static int ToInt32(bool value) => value ? (int)1 : (int)0;
        public static int ToInt32(char value) => (int)value;
        public static int ToInt32(sbyte value) => (int)value;
        public static int ToInt32(byte value) => (int)value;
        public static int ToInt32(short value) => (int)value;
        public static int ToInt32(ushort value) => (int)value;
        public static int ToInt32(int value) => value;
        public static int ToInt32(uint value) => value > int.MaxValue ? throw Overflow("an Int32") : (int)value;
        public static int ToInt32(long value) => value < int.MinValue || value > int.MaxValue ? throw Overflow("an Int32") : (int)value;
        public static int ToInt32(ulong value) => value > (ulong)int.MaxValue ? throw Overflow("an Int32") : (int)value;
        public static int ToInt32(float value) => Int32Of(value);
        public static int ToInt32(double value) => Int32Of(value);
        public static int ToInt32(decimal value) => DecimalValue.ToInt32(Rounded(value));
        public static int ToInt32(DateTime value) => throw InvalidCast("DateTime", "Int32");
        public static int ToInt32(string? value) => value == null ? (int)0 : int.Parse(value);
        public static int ToInt32(string? value, IFormatProvider? provider) => value == null ? (int)0 : int.Parse(value, provider);
        public static int ToInt32(object? value, IFormatProvider? provider) => value is string s ? ToInt32(s, provider) : ToInt32(value);

        // ToUInt32: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static uint ToUInt32(bool value) => value ? (uint)1 : (uint)0;
        public static uint ToUInt32(char value) => (uint)value;
        public static uint ToUInt32(sbyte value) => value < 0 ? throw Overflow("a UInt32") : (uint)value;
        public static uint ToUInt32(byte value) => (uint)value;
        public static uint ToUInt32(short value) => value < 0 ? throw Overflow("a UInt32") : (uint)value;
        public static uint ToUInt32(ushort value) => (uint)value;
        public static uint ToUInt32(int value) => value < 0 ? throw Overflow("a UInt32") : (uint)value;
        public static uint ToUInt32(uint value) => value;
        public static uint ToUInt32(long value) => value < 0 || value > uint.MaxValue ? throw Overflow("a UInt32") : (uint)value;
        public static uint ToUInt32(ulong value) => value > (ulong)uint.MaxValue ? throw Overflow("a UInt32") : (uint)value;
        public static uint ToUInt32(float value) => UInt32Of(value);
        public static uint ToUInt32(double value) => UInt32Of(value);
        public static uint ToUInt32(decimal value) => DecimalValue.ToUInt32(Rounded(value));
        public static uint ToUInt32(DateTime value) => throw InvalidCast("DateTime", "UInt32");
        public static uint ToUInt32(string? value) => value == null ? (uint)0 : uint.Parse(value);
        public static uint ToUInt32(string? value, IFormatProvider? provider) => value == null ? (uint)0 : uint.Parse(value, provider);
        public static uint ToUInt32(object? value, IFormatProvider? provider) => value is string s ? ToUInt32(s, provider) : ToUInt32(value);

        // ToInt64: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static long ToInt64(bool value) => value ? (long)1 : (long)0;
        public static long ToInt64(char value) => (long)value;
        public static long ToInt64(sbyte value) => (long)value;
        public static long ToInt64(byte value) => (long)value;
        public static long ToInt64(short value) => (long)value;
        public static long ToInt64(ushort value) => (long)value;
        public static long ToInt64(int value) => (long)value;
        public static long ToInt64(uint value) => (long)value;
        public static long ToInt64(long value) => value;
        public static long ToInt64(ulong value) => value > (ulong)long.MaxValue ? throw Overflow("an Int64") : (long)value;
        public static long ToInt64(float value) => Int64Of(value);
        public static long ToInt64(double value) => Int64Of(value);
        public static long ToInt64(decimal value) => DecimalValue.ToInt64(Rounded(value));
        public static long ToInt64(DateTime value) => throw InvalidCast("DateTime", "Int64");
        public static long ToInt64(string? value) => value == null ? (long)0 : long.Parse(value);
        public static long ToInt64(string? value, IFormatProvider? provider) => value == null ? (long)0 : long.Parse(value, provider);
        public static long ToInt64(object? value, IFormatProvider? provider) => value is string s ? ToInt64(s, provider) : ToInt64(value);

        // ToUInt64: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static ulong ToUInt64(bool value) => value ? (ulong)1 : (ulong)0;
        public static ulong ToUInt64(char value) => (ulong)value;
        public static ulong ToUInt64(sbyte value) => value < 0 ? throw Overflow("a UInt64") : (ulong)value;
        public static ulong ToUInt64(byte value) => (ulong)value;
        public static ulong ToUInt64(short value) => value < 0 ? throw Overflow("a UInt64") : (ulong)value;
        public static ulong ToUInt64(ushort value) => (ulong)value;
        public static ulong ToUInt64(int value) => value < 0 ? throw Overflow("a UInt64") : (ulong)value;
        public static ulong ToUInt64(uint value) => (ulong)value;
        public static ulong ToUInt64(long value) => value < 0 ? throw Overflow("a UInt64") : (ulong)value;
        public static ulong ToUInt64(ulong value) => value;
        public static ulong ToUInt64(float value) => UInt64Of(value);
        public static ulong ToUInt64(double value) => UInt64Of(value);
        public static ulong ToUInt64(decimal value) => DecimalValue.ToUInt64(Rounded(value));
        public static ulong ToUInt64(DateTime value) => throw InvalidCast("DateTime", "UInt64");
        public static ulong ToUInt64(string? value) => value == null ? (ulong)0 : ulong.Parse(value);
        public static ulong ToUInt64(string? value, IFormatProvider? provider) => value == null ? (ulong)0 : ulong.Parse(value, provider);
        public static ulong ToUInt64(object? value, IFormatProvider? provider) => value is string s ? ToUInt64(s, provider) : ToUInt64(value);

        // ToChar: an integer in range as it is, a bool 1 or 0, a floating-point value rounded to the nearest, ties to even, then checked.
        public static char ToChar(bool value) => throw InvalidCast("Boolean", "Char");
        public static char ToChar(char value) => value;
        public static char ToChar(sbyte value) => value < 0 ? throw Overflow("a character") : (char)value;
        public static char ToChar(byte value) => (char)value;
        public static char ToChar(short value) => value < 0 ? throw Overflow("a character") : (char)value;
        public static char ToChar(ushort value) => (char)value;
        public static char ToChar(int value) => value < 0 || value > char.MaxValue ? throw Overflow("a character") : (char)value;
        public static char ToChar(uint value) => value > char.MaxValue ? throw Overflow("a character") : (char)value;
        public static char ToChar(long value) => value < 0 || value > char.MaxValue ? throw Overflow("a character") : (char)value;
        public static char ToChar(ulong value) => value > (ulong)char.MaxValue ? throw Overflow("a character") : (char)value;
        public static char ToChar(float value) => throw InvalidCast("Single", "Char");
        public static char ToChar(double value) => throw InvalidCast("Double", "Char");
        public static char ToChar(decimal value) => throw InvalidCast("Decimal", "Char");
        public static char ToChar(DateTime value) => throw InvalidCast("DateTime", "Char");
        public static char ToChar(string value) => ToChar(value, null);

        /// <summary>A string of one char, that char; .NET's exceptions otherwise.</summary>
        public static char ToChar(string value, IFormatProvider? provider)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value.Length != 1) throw new FormatException("String must be exactly one character long.");
            return value[0];
        }
        public static char ToChar(object? value, IFormatProvider? provider) => value is string s ? ToChar(s, provider) : ToChar(value);

        // ToBoolean: a number not zero (a NaN too), a string as bool.Parse reads it; a char or a DateTime is an InvalidCastException.
        public static bool ToBoolean(bool value) => value;
        public static bool ToBoolean(char value) => throw InvalidCast("Char", "Boolean");
        public static bool ToBoolean(sbyte value) => value != 0;
        public static bool ToBoolean(byte value) => value != 0;
        public static bool ToBoolean(short value) => value != 0;
        public static bool ToBoolean(ushort value) => value != 0;
        public static bool ToBoolean(int value) => value != 0;
        public static bool ToBoolean(uint value) => value != 0;
        public static bool ToBoolean(long value) => value != 0;
        public static bool ToBoolean(ulong value) => value != 0;
        public static bool ToBoolean(float value) => value != 0;
        public static bool ToBoolean(double value) => value != 0;
        public static bool ToBoolean(decimal value) => value != 0;
        public static bool ToBoolean(DateTime value) => throw InvalidCast("DateTime", "Boolean");
        public static bool ToBoolean(string? value) => value != null && bool.Parse(value);
        public static bool ToBoolean(string? value, IFormatProvider? provider) => value != null && bool.Parse(value);

        public static bool ToBoolean(object? value) => value switch
        {
            null => false,
            bool b => b,
            string s => bool.Parse(s),
            char => throw InvalidCast("Char", "Boolean"),
            sbyte v => v != 0,
            byte v => v != 0,
            short v => v != 0,
            ushort v => v != 0,
            int v => v != 0,
            uint v => v != 0,
            long v => v != 0,
            ulong v => v != 0,
            float v => v != 0,
            double v => v != 0,
            decimal v => v != 0,
            _ => EnumValue(value) is { } underlying ? ToBoolean(underlying) : throw NotConvertible(value, "Boolean"),
        };
        public static bool ToBoolean(object? value, IFormatProvider? provider) => ToBoolean(value);

        // ToSingle: a number as C# converts it, a bool 1 or 0, a string as float.Parse reads it; a char or a DateTime is an InvalidCastException.
        public static float ToSingle(bool value) => value ? (float)1 : (float)0;
        public static float ToSingle(char value) => throw InvalidCast("Char", "Single");
        public static float ToSingle(sbyte value) => (float)value;
        public static float ToSingle(byte value) => (float)value;
        public static float ToSingle(short value) => (float)value;
        public static float ToSingle(ushort value) => (float)value;
        public static float ToSingle(int value) => (float)value;
        public static float ToSingle(uint value) => (float)value;
        public static float ToSingle(long value) => (float)value;
        public static float ToSingle(ulong value) => (float)value;
        public static float ToSingle(float value) => value;
        public static float ToSingle(double value) => (float)value;
        public static float ToSingle(decimal value) => DecimalValue.ToSingle(Intrinsics.Decimal(value));
        public static float ToSingle(DateTime value) => throw InvalidCast("DateTime", "Single");
        public static float ToSingle(string? value) => value == null ? (float)0 : float.Parse(value);
        public static float ToSingle(string? value, IFormatProvider? provider) => value == null ? (float)0 : float.Parse(value, provider);
        public static float ToSingle(object? value, IFormatProvider? provider) => value is string s ? ToSingle(s, provider) : ToSingle(value);

        // ToDouble: a number as C# converts it, a bool 1 or 0, a string as double.Parse reads it; a char or a DateTime is an InvalidCastException.
        public static double ToDouble(bool value) => value ? (double)1 : (double)0;
        public static double ToDouble(char value) => throw InvalidCast("Char", "Double");
        public static double ToDouble(sbyte value) => (double)value;
        public static double ToDouble(byte value) => (double)value;
        public static double ToDouble(short value) => (double)value;
        public static double ToDouble(ushort value) => (double)value;
        public static double ToDouble(int value) => (double)value;
        public static double ToDouble(uint value) => (double)value;
        public static double ToDouble(long value) => (double)value;
        public static double ToDouble(ulong value) => (double)value;
        public static double ToDouble(float value) => (double)value;
        public static double ToDouble(double value) => value;
        public static double ToDouble(decimal value) => DecimalValue.ToDouble(Intrinsics.Decimal(value));
        public static double ToDouble(DateTime value) => throw InvalidCast("DateTime", "Double");
        public static double ToDouble(string? value) => value == null ? (double)0 : double.Parse(value);
        public static double ToDouble(string? value, IFormatProvider? provider) => value == null ? (double)0 : double.Parse(value, provider);
        public static double ToDouble(object? value, IFormatProvider? provider) => value is string s ? ToDouble(s, provider) : ToDouble(value);

        // ToDecimal: a number as C# converts it, a bool 1 or 0, a string as decimal.Parse reads it; a char or a DateTime is an InvalidCastException.
        public static decimal ToDecimal(bool value) => value ? (decimal)1 : (decimal)0;
        public static decimal ToDecimal(char value) => throw InvalidCast("Char", "Decimal");
        public static decimal ToDecimal(sbyte value) => (decimal)value;
        public static decimal ToDecimal(byte value) => (decimal)value;
        public static decimal ToDecimal(short value) => (decimal)value;
        public static decimal ToDecimal(ushort value) => (decimal)value;
        public static decimal ToDecimal(int value) => (decimal)value;
        public static decimal ToDecimal(uint value) => (decimal)value;
        public static decimal ToDecimal(long value) => (decimal)value;
        public static decimal ToDecimal(ulong value) => (decimal)value;
        public static decimal ToDecimal(float value) => Intrinsics.Decimal(DecimalValue.FromSingle(value));
        public static decimal ToDecimal(double value) => Intrinsics.Decimal(DecimalValue.FromDouble(value));
        public static decimal ToDecimal(decimal value) => value;
        public static decimal ToDecimal(DateTime value) => throw InvalidCast("DateTime", "Decimal");
        public static decimal ToDecimal(string? value) => value == null ? (decimal)0 : decimal.Parse(value);
        public static decimal ToDecimal(string? value, IFormatProvider? provider) => value == null ? (decimal)0 : decimal.Parse(value, provider);
        public static decimal ToDecimal(object? value, IFormatProvider? provider) => value is string s ? ToDecimal(s, provider) : ToDecimal(value);

        // ToDateTime: a DateTime as it is, a string as DateTime.Parse reads it, null DateTime.MinValue; anything else is an InvalidCastException.
        public static DateTime ToDateTime(bool value) => throw InvalidCast("Boolean", "DateTime");
        public static DateTime ToDateTime(char value) => throw InvalidCast("Char", "DateTime");
        public static DateTime ToDateTime(sbyte value) => throw InvalidCast("SByte", "DateTime");
        public static DateTime ToDateTime(byte value) => throw InvalidCast("Byte", "DateTime");
        public static DateTime ToDateTime(short value) => throw InvalidCast("Int16", "DateTime");
        public static DateTime ToDateTime(ushort value) => throw InvalidCast("UInt16", "DateTime");
        public static DateTime ToDateTime(int value) => throw InvalidCast("Int32", "DateTime");
        public static DateTime ToDateTime(uint value) => throw InvalidCast("UInt32", "DateTime");
        public static DateTime ToDateTime(long value) => throw InvalidCast("Int64", "DateTime");
        public static DateTime ToDateTime(ulong value) => throw InvalidCast("UInt64", "DateTime");
        public static DateTime ToDateTime(float value) => throw InvalidCast("Single", "DateTime");
        public static DateTime ToDateTime(double value) => throw InvalidCast("Double", "DateTime");
        public static DateTime ToDateTime(decimal value) => throw InvalidCast("Decimal", "DateTime");
        public static DateTime ToDateTime(DateTime value) => value;
        public static DateTime ToDateTime(string? value) => value == null ? DateTime.MinValue : DateTime.Parse(value);
        public static DateTime ToDateTime(string? value, IFormatProvider? provider) => value == null ? DateTime.MinValue : DateTime.Parse(value, provider);

        public static DateTime ToDateTime(object? value) => value switch
        {
            null => DateTime.MinValue,
            DateTime d => d,
            string s => DateTime.Parse(s),
            bool => throw InvalidCast("Boolean", "DateTime"),
            char => throw InvalidCast("Char", "DateTime"),
            sbyte => throw InvalidCast("SByte", "DateTime"),
            byte => throw InvalidCast("Byte", "DateTime"),
            short => throw InvalidCast("Int16", "DateTime"),
            ushort => throw InvalidCast("UInt16", "DateTime"),
            int => throw InvalidCast("Int32", "DateTime"),
            uint => throw InvalidCast("UInt32", "DateTime"),
            long => throw InvalidCast("Int64", "DateTime"),
            ulong => throw InvalidCast("UInt64", "DateTime"),
            float => throw InvalidCast("Single", "DateTime"),
            double => throw InvalidCast("Double", "DateTime"),
            decimal => throw InvalidCast("Decimal", "DateTime"),
            _ => throw NotConvertible(value, "DateTime"),
        };
        public static DateTime ToDateTime(object? value, IFormatProvider? provider) => value is string s ? ToDateTime(s, provider) : ToDateTime(value);

        // ToString: a value's ToString, with the provider where it takes one; a string itself.
        public static string ToString(bool value) => value.ToString();
        public static string ToString(bool value, IFormatProvider? provider) => value.ToString();
        public static string ToString(char value) => value.ToString();
        public static string ToString(char value, IFormatProvider? provider) => value.ToString();
        public static string ToString(sbyte value) => value.ToString();
        public static string ToString(sbyte value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(byte value) => value.ToString();
        public static string ToString(byte value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(short value) => value.ToString();
        public static string ToString(short value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(ushort value) => value.ToString();
        public static string ToString(ushort value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(int value) => value.ToString();
        public static string ToString(int value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(uint value) => value.ToString();
        public static string ToString(uint value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(long value) => value.ToString();
        public static string ToString(long value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(ulong value) => value.ToString();
        public static string ToString(ulong value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(float value) => value.ToString();
        public static string ToString(float value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(double value) => value.ToString();
        public static string ToString(double value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(decimal value) => value.ToString();
        public static string ToString(decimal value, IFormatProvider? provider) => value.ToString(provider);
        public static string ToString(DateTime value) => value.ToString();
        public static string ToString(DateTime value, IFormatProvider? provider) => value.ToString(provider);
        public static string? ToString(string? value) => value;
        public static string? ToString(string? value, IFormatProvider? provider) => value;

        // ToString in a base: base 10 as ToString writes it; 2, 8 and 16 the bits of the type's width, lower case.
        public static string ToString(byte value, int toBase) => ToString((int)value, toBase);
        public static string ToString(short value, int toBase) => InBase((ushort)value, value, toBase);
        public static string ToString(int value, int toBase) => InBase((uint)value, value, toBase);
        public static string ToString(long value, int toBase) => InBase((ulong)value, value, toBase);

        // From a string in base 2, 8, 10 or 16 (ParseNumbers): the ranges of the small types checked as .NET's are.

        public static byte ToByte(string? value, int fromBase)
        {
            CheckBase(fromBase);
            if (value == null) return 0;
            int r = ParseNumbers.StringToInt(value, fromBase, ParseNumbers.IsTight | ParseNumbers.TreatAsUnsigned);
            return (uint)r > byte.MaxValue ? throw Overflow("an unsigned byte") : (byte)r;
        }

        public static sbyte ToSByte(string? value, int fromBase)
        {
            CheckBase(fromBase);
            if (value == null) return 0;
            int r = ParseNumbers.StringToInt(value, fromBase, ParseNumbers.IsTight | ParseNumbers.TreatAsI1);
            return fromBase != 10 && r <= byte.MaxValue ? (sbyte)r : r < sbyte.MinValue || r > sbyte.MaxValue ? throw Overflow("a signed byte") : (sbyte)r;
        }

        public static short ToInt16(string? value, int fromBase)
        {
            CheckBase(fromBase);
            if (value == null) return 0;
            int r = ParseNumbers.StringToInt(value, fromBase, ParseNumbers.IsTight | ParseNumbers.TreatAsI2);
            return fromBase != 10 && r <= ushort.MaxValue ? (short)r : r < short.MinValue || r > short.MaxValue ? throw Overflow("an Int16") : (short)r;
        }

        public static ushort ToUInt16(string? value, int fromBase)
        {
            CheckBase(fromBase);
            if (value == null) return 0;
            int r = ParseNumbers.StringToInt(value, fromBase, ParseNumbers.IsTight | ParseNumbers.TreatAsUnsigned);
            return (uint)r > ushort.MaxValue ? throw Overflow("a UInt16") : (ushort)r;
        }

        public static uint ToUInt32(string? value, int fromBase)
        {
            CheckBase(fromBase);
            return value != null ? (uint)ParseNumbers.StringToInt(value, fromBase, ParseNumbers.TreatAsUnsigned | ParseNumbers.IsTight) : 0;
        }

        public static ulong ToUInt64(string? value, int fromBase)
        {
            CheckBase(fromBase);
            return value != null ? (ulong)ParseNumbers.StringToLong(value, fromBase, ParseNumbers.TreatAsUnsigned | ParseNumbers.IsTight) : 0;
        }

        // A value in a base: its bits, of the type's width, in base 2, 8 or 16, lower case; in base 10, its text.
        static string InBase(ulong bits, long value, int toBase)
        {
            int shift = toBase switch { 2 => 1, 8 => 3, 16 => 4, 10 => 0, _ => throw new ArgumentException("Invalid Base.") };
            if (shift == 0) return value.ToString();
            var digits = new char[64];
            int i = digits.Length;
            ulong mask = (1UL << shift) - 1;
            do
            {
                digits[--i] = "0123456789abcdef"[(int)(bits & mask)];
                bits >>= shift;
            }
            while (bits != 0);
            return new string(digits, i, digits.Length - i);
        }

        // Base64.

        static Exception IllegalOptions(Base64FormattingOptions options) => new ArgumentException("Illegal enum value: " + (int)options + ".", "options");

        /// <summary>How many chars the Base64 digits of length bytes take: four to three bytes, and CR LF after each 76 where asked for.</summary>
        static int Base64Length(int length, bool lineBreaks)
        {
            long digits = ((long)length + 2) / 3 * 4;
            if (lineBreaks && digits > 0) digits += (digits - 1) / 76 * 2;
            if (digits > int.MaxValue) throw new OutOfMemoryException();
            return (int)digits;
        }

        /// <summary>The Base64 digits of the bytes into text, padded with =, a line break (CR LF) after each 76 digits where asked for, as .NET writes them.</summary>
        static void WriteBase64(ReadOnlySpan<byte> bytes, Span<char> text, bool lineBreaks)
        {
            int n = 0, line = 0;
            for (int i = 0; i < bytes.Length; i += 3)
            {
                if (lineBreaks && line == 76)
                {
                    text[n++] = (char)13;
                    text[n++] = (char)10;
                    line = 0;
                }
                int left = bytes.Length - i;
                int bits = bytes[i] << 16 | (left > 1 ? bytes[i + 1] << 8 : 0) | (left > 2 ? bytes[i + 2] : 0);
                text[n++] = Base64Digits[bits >> 18 & 63];
                text[n++] = Base64Digits[bits >> 12 & 63];
                text[n++] = left > 1 ? Base64Digits[bits >> 6 & 63] : '=';
                text[n++] = left > 2 ? Base64Digits[bits & 63] : '=';
                line += 4;
            }
        }

        public static string ToBase64String(byte[] inArray, Base64FormattingOptions options)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            return ToBase64String(new ReadOnlySpan<byte>(inArray), options);
        }

        public static string ToBase64String(byte[] inArray, int offset, int length) => ToBase64String(inArray, offset, length, Base64FormattingOptions.None);

        public static string ToBase64String(byte[] inArray, int offset, int length, Base64FormattingOptions options)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(offset, nameof(offset));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, inArray.Length - length, nameof(offset));
            return ToBase64String(new ReadOnlySpan<byte>(inArray, offset, length), options);
        }

        public static string ToBase64String(ReadOnlySpan<byte> bytes, Base64FormattingOptions options)
        {
            if ((uint)options > (uint)Base64FormattingOptions.InsertLineBreaks) throw IllegalOptions(options);
            if (bytes.Length == 0) return "";
            bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
            var text = new char[Base64Length(bytes.Length, lineBreaks)];
            WriteBase64(bytes, text, lineBreaks);
            return new string(text);
        }

        public static int ToBase64CharArray(byte[] inArray, int offsetIn, int length, char[] outArray, int offsetOut) =>
            ToBase64CharArray(inArray, offsetIn, length, outArray, offsetOut, Base64FormattingOptions.None);

        /// <summary>The Base64 digits of length bytes from offsetIn written to outArray at offsetOut; how many, with .NET's checks in its order.</summary>
        public static int ToBase64CharArray(byte[] inArray, int offsetIn, int length, char[] outArray, int offsetOut, Base64FormattingOptions options)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            if (outArray == null) throw new ArgumentNullException(nameof(outArray));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(offsetIn, nameof(offsetIn));
            ArgumentOutOfRangeException.ThrowIfNegative(offsetOut, nameof(offsetOut));
            if (options < Base64FormattingOptions.None || options > Base64FormattingOptions.InsertLineBreaks) throw IllegalOptions(options);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offsetIn, inArray.Length - length, nameof(offsetIn));
            if (length == 0) return 0;
            bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
            int required = Base64Length(length, lineBreaks);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offsetOut, outArray.Length - required, nameof(offsetOut));
            WriteBase64(new ReadOnlySpan<byte>(inArray, offsetIn, length), new Span<char>(outArray, offsetOut, required), lineBreaks);
            return required;
        }

        public static bool TryToBase64Chars(ReadOnlySpan<byte> bytes, Span<char> chars, out int charsWritten, Base64FormattingOptions options)
        {
            if ((uint)options > (uint)Base64FormattingOptions.InsertLineBreaks) throw IllegalOptions(options);
            charsWritten = 0;
            if (bytes.Length == 0) return true;
            bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
            int required = Base64Length(bytes.Length, lineBreaks);
            if (required > chars.Length) return false;
            WriteBase64(bytes, chars, lineBreaks);
            charsWritten = required;
            return true;
        }

        public static byte[] FromBase64CharArray(char[] inArray, int offset, int length)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(offset, nameof(offset));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, inArray.Length - length, nameof(offset));
            return length == 0 ? new byte[0] : FromBase64String(new string(inArray, offset, length));
        }

        public static bool TryFromBase64String(string s, Span<byte> bytes, out int bytesWritten)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return TryFromBase64Chars((ReadOnlySpan<char>)s, bytes, out bytesWritten);
        }

        /// <summary>The bytes of Base64 digits, as FromBase64String reads them, into a span; false and none counted where the digits are not valid or the bytes do not fit.</summary>
        public static bool TryFromBase64Chars(ReadOnlySpan<char> chars, Span<byte> bytes, out int bytesWritten)
        {
            bytesWritten = 0;
            var decoded = Base64Bytes(chars.ToString());
            if (decoded == null || decoded.Length > bytes.Length) return false;
            for (int i = 0; i < decoded.Length; i++) bytes[i] = decoded[i];
            bytesWritten = decoded.Length;
            return true;
        }

        // Hexadecimal text.

        const string UpperHex = "0123456789ABCDEF";
        const string LowerHex = "0123456789abcdef";

        static string Hex(ReadOnlySpan<byte> bytes, string digits)
        {
            if (bytes.Length == 0) return "";
            ArgumentOutOfRangeException.ThrowIfGreaterThan(bytes.Length, int.MaxValue / 2, "bytes");
            var text = new char[bytes.Length * 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                text[2 * i] = digits[bytes[i] >> 4];
                text[2 * i + 1] = digits[bytes[i] & 15];
            }
            return new string(text);
        }

        static string Hex(byte[] inArray, int offset, int length, string digits)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(offset, nameof(offset));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, inArray.Length - length, nameof(offset));
            return Hex(new ReadOnlySpan<byte>(inArray, offset, length), digits);
        }

        public static string ToHexString(byte[] inArray, int offset, int length) => Hex(inArray, offset, length, UpperHex);

        public static string ToHexString(ReadOnlySpan<byte> bytes) => Hex(bytes, UpperHex);

        public static string ToHexStringLower(byte[] inArray)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            return Hex(new ReadOnlySpan<byte>(inArray), LowerHex);
        }

        public static string ToHexStringLower(byte[] inArray, int offset, int length) => Hex(inArray, offset, length, LowerHex);

        public static string ToHexStringLower(ReadOnlySpan<byte> bytes) => Hex(bytes, LowerHex);

        static bool TryHex(ReadOnlySpan<byte> source, Span<char> destination, string digits, out int charsWritten)
        {
            charsWritten = 0;
            if (source.Length == 0) return true;
            if (source.Length > int.MaxValue / 2 || destination.Length < source.Length * 2) return false;
            for (int i = 0; i < source.Length; i++)
            {
                destination[2 * i] = digits[source[i] >> 4];
                destination[2 * i + 1] = digits[source[i] & 15];
            }
            charsWritten = source.Length * 2;
            return true;
        }

        static bool TryHex(ReadOnlySpan<byte> source, Span<byte> utf8Destination, string digits, out int bytesWritten)
        {
            bytesWritten = 0;
            if (source.Length == 0) return true;
            if (source.Length > int.MaxValue / 2 || utf8Destination.Length < source.Length * 2) return false;
            for (int i = 0; i < source.Length; i++)
            {
                utf8Destination[2 * i] = (byte)digits[source[i] >> 4];
                utf8Destination[2 * i + 1] = (byte)digits[source[i] & 15];
            }
            bytesWritten = source.Length * 2;
            return true;
        }

        public static bool TryToHexString(ReadOnlySpan<byte> source, Span<char> destination, out int charsWritten) => TryHex(source, destination, UpperHex, out charsWritten);

        public static bool TryToHexString(ReadOnlySpan<byte> source, Span<byte> utf8Destination, out int bytesWritten) => TryHex(source, utf8Destination, UpperHex, out bytesWritten);

        public static bool TryToHexStringLower(ReadOnlySpan<byte> source, Span<char> destination, out int charsWritten) => TryHex(source, destination, LowerHex, out charsWritten);

        public static bool TryToHexStringLower(ReadOnlySpan<byte> source, Span<byte> utf8Destination, out int bytesWritten) => TryHex(source, utf8Destination, LowerHex, out bytesWritten);

        // A hexadecimal digit's value, or 0xFF.
        static int HexValue(int c) => c >= '0' && c <= '9' ? c - '0' : c >= 'A' && c <= 'F' ? c - 'A' + 10 : c >= 'a' && c <= 'f' ? c - 'a' + 10 : 0xFF;

        /// <summary>
        /// .NET's HexConverter.TryDecodeFromUtf16: pairs of digits into the bytes until they are full; false at a pair that is not
        /// two digits, the chars processed then counting its first digit where only its second is not one.
        /// </summary>
        static bool DecodeHex(ReadOnlySpan<char> chars, Span<byte> bytes, out int charsProcessed)
        {
            int i = 0, j = 0, lo = 0, hi = 0;
            while (j < bytes.Length)
            {
                lo = HexValue(chars[i + 1]);
                hi = HexValue(chars[i]);
                if ((lo | hi) == 0xFF) break;
                bytes[j++] = (byte)(hi << 4 | lo);
                i += 2;
            }
            if (lo == 0xFF) i++;
            charsProcessed = i;
            return (lo | hi) != 0xFF;
        }

        // UTF-8 text as chars, each byte one, as hexadecimal digits are all ASCII.
        static char[] Widened(ReadOnlySpan<byte> utf8)
        {
            var chars = new char[utf8.Length];
            for (int i = 0; i < utf8.Length; i++) chars[i] = (char)utf8[i];
            return chars;
        }

        public static byte[] FromHexString(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return FromHexString((ReadOnlySpan<char>)s);
        }

        public static byte[] FromHexString(ReadOnlySpan<char> chars)
        {
            if (chars.Length == 0) return new byte[0];
            if (chars.Length % 2 != 0) throw new FormatException("The input is not a valid hex string as its length is not a multiple of 2.");
            var result = new byte[chars.Length / 2];
            if (!DecodeHex(chars, result, out _)) throw new FormatException("The input is not a valid hex string as it contains a non-hex character.");
            return result;
        }

        public static byte[] FromHexString(ReadOnlySpan<byte> utf8Source) => FromHexString(new ReadOnlySpan<char>(Widened(utf8Source)));

        public static OperationStatus FromHexString(string source, Span<byte> destination, out int charsConsumed, out int bytesWritten)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return FromHexString((ReadOnlySpan<char>)source, destination, out charsConsumed, out bytesWritten);
        }

        /// <summary>.NET's: as many whole bytes as fit, NeedMoreData for an odd digit left, InvalidData at a char that is not a digit.</summary>
        public static OperationStatus FromHexString(ReadOnlySpan<char> source, Span<byte> destination, out int charsConsumed, out int bytesWritten)
        {
            int quotient = source.Length / 2, remainder = source.Length % 2;
            if (quotient == 0)
            {
                charsConsumed = 0;
                bytesWritten = 0;
                return remainder == 1 ? OperationStatus.NeedMoreData : OperationStatus.Done;
            }
            OperationStatus result;
            if (destination.Length < quotient)
            {
                source = source.Slice(0, destination.Length * 2);
                quotient = destination.Length;
                result = OperationStatus.DestinationTooSmall;
            }
            else
            {
                if (remainder == 1)
                {
                    source = source.Slice(0, source.Length - 1);
                    result = OperationStatus.NeedMoreData;
                }
                else result = OperationStatus.Done;
                destination = destination.Slice(0, quotient);
            }
            if (!DecodeHex(source, destination, out charsConsumed))
            {
                bytesWritten = charsConsumed / 2;
                return OperationStatus.InvalidData;
            }
            bytesWritten = quotient;
            charsConsumed = source.Length;
            return result;
        }

        public static OperationStatus FromHexString(ReadOnlySpan<byte> utf8Source, Span<byte> destination, out int bytesConsumed, out int bytesWritten) =>
            FromHexString(new ReadOnlySpan<char>(Widened(utf8Source)), destination, out bytesConsumed, out bytesWritten);

        // TypeCode.

        /// <summary>Whether a value is one .NET's IConvertible converts: a primitive's box, a decimal's, a DateTime's, an enum's, a string or DBNull.</summary>
        static bool Convertible(object? value) =>
            value is bool or char or sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal or DateTime or string or NativeDBNull
            || value != null && Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(value)) != null;

        public static object? ChangeType(object? value, TypeCode typeCode) => ChangeType(value, typeCode, null);

        /// <summary>The value converted to the type of a TypeCode by Convert's conversion to it, with .NET's exceptions.</summary>
        public static object? ChangeType(object? value, TypeCode typeCode, IFormatProvider? provider)
        {
            if (value == null && (typeCode == TypeCode.Empty || typeCode == TypeCode.String || typeCode == TypeCode.Object)) return null;
            if (!Convertible(value)) throw new InvalidCastException("Object must implement IConvertible.");
            switch (typeCode)
            {
                case TypeCode.Boolean: return ToBoolean(value, provider);
                case TypeCode.Char: return ToChar(value, provider);
                case TypeCode.SByte: return ToSByte(value, provider);
                case TypeCode.Byte: return ToByte(value, provider);
                case TypeCode.Int16: return ToInt16(value, provider);
                case TypeCode.UInt16: return ToUInt16(value, provider);
                case TypeCode.Int32: return ToInt32(value, provider);
                case TypeCode.UInt32: return ToUInt32(value, provider);
                case TypeCode.Int64: return ToInt64(value, provider);
                case TypeCode.UInt64: return ToUInt64(value, provider);
                case TypeCode.Single: return ToSingle(value, provider);
                case TypeCode.Double: return ToDouble(value, provider);
                case TypeCode.Decimal: return ToDecimal(value, provider);
                case TypeCode.DateTime: return ToDateTime(value, provider);
                case TypeCode.String: return ToString(value, provider);
                case TypeCode.Object: return value;
                case TypeCode.DBNull: throw new InvalidCastException("Object cannot be cast to DBNull.");
                case TypeCode.Empty: throw new InvalidCastException("Object cannot be cast to Empty.");
                default: throw new ArgumentException("Unknown TypeCode value.");
            }
        }

        // Type.

        public static object? ChangeType<TConversion>(object? value, Type conversionType) => ChangeType<TConversion>(value, conversionType, null);

        /// <summary>
        /// ChangeType to typeof(TConversion) written in the call (NativeCore.Constructed): as to a Type known at run time, but
        /// a null value to a value type throws, which typeof(TConversion) tells, as .NET's does.
        /// </summary>
        public static object? ChangeType<TConversion>(object? value, Type conversionType, IFormatProvider? provider)
        {
            ArgumentNullException.ThrowIfNull(conversionType);
            if (value == null && typeof(TConversion).IsValueType) throw new InvalidCastException("Null object cannot be converted to a value type.");
            return ChangeType(value, conversionType, provider);
        }

        public static object? ChangeType(object? value, Type conversionType) => ChangeType(value, conversionType, null);

        /// <summary>
        /// The value converted to a Type, as .NET's: a value of that type itself; to a primitive, decimal, DateTime, string,
        /// object or DBNull by its TypeCode's conversion; to another type InvalidCastException. A null value is null, but to
        /// a value type, which the type's name tells for the core's structs, Nullable and the module's enums,
        /// InvalidCastException (to a program's struct, a Type known only at run time gives null; typeof written in the call
        /// throws, ChangeType<TConversion>). To typeof(Enum) an enum's box is itself, another value InvalidCastException, as
        /// .NET's cast to Enum.
        /// </summary>
        public static object? ChangeType(object? value, Type conversionType, IFormatProvider? provider)
        {
            ArgumentNullException.ThrowIfNull(conversionType);
            var name = ((RuntimeType)(object)conversionType).RuntimeName;
            if (value == null)
            {
                if (ValueTypeName(name)) throw new InvalidCastException("Null object cannot be converted to a value type.");
                return null;
            }
            // A value of the type itself is itself, DBNull's too, as .NET's IConvertible.ToType gives it.
            if ((object)value.GetType() == (object)conversionType) return value;
            if (!Convertible(value)) throw new InvalidCastException("Object must implement IConvertible.");
            if (name == "System.Enum")
            {
                if (Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(value)) != null) return value;
                throw new InvalidCastException("Unable to cast object of type '" + value.GetType() + "' to type 'System.Enum'.");
            }
            var code = TypeCodeOfName(name);
            if (code != TypeCode.Empty) return ChangeType(value, code, provider);
            throw new InvalidCastException("Invalid cast from '" + value.GetType().FullName + "' to '" + conversionType.FullName + "'.");
        }

        /// <summary>The TypeCode of a type's runtime name: a convertible type's, Object's and DBNull's; Empty for another.</summary>
        static TypeCode TypeCodeOfName(string name) => name switch
        {
            "System.Boolean" => TypeCode.Boolean,
            "System.Char" => TypeCode.Char,
            "System.SByte" => TypeCode.SByte,
            "System.Byte" => TypeCode.Byte,
            "System.Int16" => TypeCode.Int16,
            "System.UInt16" => TypeCode.UInt16,
            "System.Int32" => TypeCode.Int32,
            "System.UInt32" => TypeCode.UInt32,
            "System.Int64" => TypeCode.Int64,
            "System.UInt64" => TypeCode.UInt64,
            "System.Single" => TypeCode.Single,
            "System.Double" => TypeCode.Double,
            "System.Decimal" => TypeCode.Decimal,
            "System.DateTime" => TypeCode.DateTime,
            "System.String" => TypeCode.String,
            "System.Object" => TypeCode.Object,
            "System.DBNull" => TypeCode.DBNull,
            _ => TypeCode.Empty,
        };

        /// <summary>Whether a runtime name is a value type's that the core knows: a primitive's, one of the core's structs', Nullable's, a tuple's, or an enum's of the module.</summary>
        static bool ValueTypeName(string name)
        {
            if (TypeCodeOfName(name) is not (TypeCode.Empty or TypeCode.String or TypeCode.Object or TypeCode.DBNull)) return true;
            if (Intrinsics.EnumUnderlying(name) != null) return true;
            // An array (X[], X[,]) and a pointer (X*) are no value types; an instantiation is its definition's kind.
            if (name.EndsWith("[]", StringComparison.Ordinal) || name.EndsWith(",]", StringComparison.Ordinal) || name.EndsWith("*", StringComparison.Ordinal)) return false;
            int bracket = name.IndexOf('[');
            var plain = bracket < 0 ? name : name.Substring(0, bracket);
            return plain switch
            {
                "System.IntPtr" or "System.UIntPtr" or "System.Half" or "System.Int128" or "System.UInt128" or "System.TimeSpan" or "System.DateTimeOffset"
                    or "System.DateOnly" or "System.TimeOnly" or "System.Guid" or "System.Nullable`1" or "System.Index" or "System.Range" or "System.Text.Rune"
                    or "System.Collections.Generic.KeyValuePair`2" or "System.Collections.DictionaryEntry" or "System.ArraySegment`1" or "System.Threading.CancellationToken"
                    or "System.ValueTuple" or "System.ValueTuple`1" or "System.ValueTuple`2" or "System.ValueTuple`3" or "System.ValueTuple`4" or "System.ValueTuple`5"
                    or "System.ValueTuple`6" or "System.ValueTuple`7" or "System.ValueTuple`8" => true,
                _ => false,
            };
        }

        /// <summary>The TypeCode of a value: Empty for null, a convertible value's own (an enum's of its underlying type), else Object.</summary>
        public static TypeCode GetTypeCode(object? value) => value switch
        {
            null => TypeCode.Empty,
            bool => TypeCode.Boolean,
            char => TypeCode.Char,
            sbyte => TypeCode.SByte,
            byte => TypeCode.Byte,
            short => TypeCode.Int16,
            ushort => TypeCode.UInt16,
            int => TypeCode.Int32,
            uint => TypeCode.UInt32,
            long => TypeCode.Int64,
            ulong => TypeCode.UInt64,
            float => TypeCode.Single,
            double => TypeCode.Double,
            decimal => TypeCode.Decimal,
            DateTime => TypeCode.DateTime,
            string => TypeCode.String,
            NativeDBNull => TypeCode.DBNull,
            _ => Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(value)) switch
            {
                "System.Boolean" => TypeCode.Boolean,
                "System.Char" => TypeCode.Char,
                "System.SByte" => TypeCode.SByte,
                "System.Byte" => TypeCode.Byte,
                "System.Int16" => TypeCode.Int16,
                "System.UInt16" => TypeCode.UInt16,
                "System.Int32" => TypeCode.Int32,
                "System.UInt32" => TypeCode.UInt32,
                "System.Int64" => TypeCode.Int64,
                "System.UInt64" => TypeCode.UInt64,
                _ => TypeCode.Object,
            },
        };

        /// <summary>Whether a value is DBNull.Value (DBNullMembers.cs).</summary>
        public static bool IsDBNull(object? value) => value is NativeDBNull;

        /// <summary>Convert.DBNull: DBNull.Value.</summary>
        public static DBNull get_DBNull() => NativeDBNull.Value;
    }

    /// <summary>
    /// .NET's ParseNumbers (System.Private.CoreLib): an integer of digits in base 2, 8, 10 or 16, as Convert's conversions from a
    /// string in a base read one: a sign (a minus in base 10 only), 0x before hexadecimal digits, the digits, and with IsTight
    /// nothing around them; digits in another base than 10 are the bits, which must fit; TreatAsI1 and TreatAsI2 check a byte's
    /// and a short's bits.
    /// </summary>
    static class ParseNumbers
    {
        internal const int TreatAsUnsigned = 0x0200;
        internal const int TreatAsI1 = 0x0400;
        internal const int TreatAsI2 = 0x0800;
        internal const int IsTight = 0x1000;

        static Exception Overflow(string type) => new OverflowException("Value was either too large or too small for " + type + ".");

        // A sign and a 0x of the text from i, i moved past them: the sign, and the radix, 16 after 0x.
        static int Start(string s, int radix, int flags, ref int i, out int r)
        {
            r = radix == -1 ? 10 : radix;
            if (r != 2 && r != 10 && r != 8 && r != 16) throw new ArgumentException("Invalid Base.", nameof(radix));
            int length = s.Length;
            // .NET's: the message as the parameter's name.
            if (i < 0 || i >= length) throw new ArgumentOutOfRangeException("Index was out of range. Must be non-negative and less than the size of the collection.");
            if ((flags & IsTight) == 0)
            {
                while (i < length && char.IsWhiteSpace(s[i])) i++;
                if (i == length) throw new FormatException("Input string was either empty or contained only whitespace.");
            }
            int sign = 1;
            if (s[i] == '-')
            {
                if (r != 10) throw new ArgumentException("String cannot contain a minus sign if the base is not 10.");
                if ((flags & TreatAsUnsigned) != 0) throw new OverflowException("The string was being parsed as an unsigned number and could not have a negative sign.");
                sign = -1;
                i++;
            }
            else if (s[i] == '+') i++;
            if ((radix == -1 || radix == 16) && i + 1 < length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X'))
            {
                r = 16;
                i += 2;
            }
            return sign;
        }

        // After the digits: some there, and with IsTight nothing after them.
        static void End(string s, int start, int i, int flags)
        {
            if (i == start) throw new FormatException("Could not find any recognizable digits.");
            if ((flags & IsTight) != 0 && i < s.Length) throw new FormatException("Additional non-parsable characters are at the end of the string.");
        }

        public static long StringToLong(string s, int radix, int flags)
        {
            int i = 0;
            int sign = Start(s, radix, flags, ref i, out int r);
            int start = i;
            long result = GrabLongs(r, s, ref i, (flags & TreatAsUnsigned) != 0);
            End(s, start, i, flags);
            if ((ulong)result == 0x8000000000000000 && sign == 1 && r == 10 && (flags & TreatAsUnsigned) == 0) throw Overflow("an Int64");
            if (r == 10) result *= sign;
            return result;
        }

        public static int StringToInt(string s, int radix, int flags)
        {
            int i = 0;
            int sign = Start(s, radix, flags, ref i, out int r);
            int start = i;
            int result = GrabInts(r, s, ref i, (flags & TreatAsUnsigned) != 0);
            End(s, start, i, flags);
            if ((flags & TreatAsI1) != 0)
            {
                if ((uint)result > 0xFF) throw Overflow("a signed byte");
            }
            else if ((flags & TreatAsI2) != 0)
            {
                if ((uint)result > 0xFFFF) throw Overflow("an Int16");
            }
            else if ((uint)result == 0x80000000 && sign == 1 && r == 10 && (flags & TreatAsUnsigned) == 0) throw Overflow("an Int32");
            if (r == 10) result *= sign;
            return result;
        }

        static long GrabLongs(int radix, string s, ref int i, bool isUnsigned)
        {
            ulong result = 0;
            if (radix == 10 && !isUnsigned)
            {
                ulong most = 0x7FFFFFFFFFFFFFFF / 10;
                while (i < s.Length && IsDigit(s[i], radix, out int value))
                {
                    if (result > most || (long)result < 0) throw Overflow("an Int64");
                    result = result * (ulong)radix + (ulong)value;
                    i++;
                }
                if ((long)result < 0 && result != 0x8000000000000000) throw Overflow("an Int64");
            }
            else
            {
                ulong most = radix == 10 ? 0xffffffffffffffff / 10 : radix == 16 ? 0xffffffffffffffff / 16 : radix == 8 ? 0xffffffffffffffff / 8 : 0xffffffffffffffff / 2;
                while (i < s.Length && IsDigit(s[i], radix, out int value))
                {
                    if (result > most) throw Overflow("a UInt64");
                    ulong next = result * (ulong)radix + (ulong)value;
                    if (next < result) throw Overflow("a UInt64");
                    result = next;
                    i++;
                }
            }
            return (long)result;
        }

        static int GrabInts(int radix, string s, ref int i, bool isUnsigned)
        {
            uint result = 0;
            if (radix == 10 && !isUnsigned)
            {
                uint most = 0x7FFFFFFF / 10;
                while (i < s.Length && IsDigit(s[i], radix, out int value))
                {
                    if (result > most || (int)result < 0) throw Overflow("an Int32");
                    result = result * (uint)radix + (uint)value;
                    i++;
                }
                if ((int)result < 0 && result != 0x80000000) throw Overflow("an Int32");
            }
            else
            {
                uint most = radix == 10 ? 0xffffffff / 10 : radix == 16 ? 0xffffffff / 16 : radix == 8 ? 0xffffffff / 8 : 0xffffffff / 2;
                while (i < s.Length && IsDigit(s[i], radix, out int value))
                {
                    if (result > most) throw Overflow("a UInt32");
                    uint next = result * (uint)radix + (uint)value;
                    if (next < result) throw Overflow("a UInt32");
                    result = next;
                    i++;
                }
            }
            return (int)result;
        }

        static bool IsDigit(char c, int radix, out int result)
        {
            if (c >= '0' && c <= '9') result = c - '0';
            else if (c >= 'A' && c <= 'Z') result = c - 'A' + 10;
            else if (c >= 'a' && c <= 'z') result = c - 'a' + 10;
            else
            {
                result = -1;
                return false;
            }
            return result < radix;
        }
    }
}
