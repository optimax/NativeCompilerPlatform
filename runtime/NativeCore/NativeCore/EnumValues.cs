// Enums through a type parameter constrained to System.Enum (TO-DO "Native C#: The Enum Constraint"): natively that
// constraint is one to IEnumValue<TSelf> too, whose static members each enum implements by functions the C# frontend makes
// (its members, as an EnumInfo, and its value as long bits and back). .NET's Enum members are the core's here, generic in
// the enum: the static ones by the convention (StaticEnumMembers: GetValues, GetNames, GetName, IsDefined, Parse and
// TryParse), and HasFlag, CompareTo and ToString with a format on a value, which the frontend calls (EnumValues).
#nullable enable

namespace NativeCore
{
    using System;

    /// <summary>
    /// An enum natively (TO-DO "Native C#: The Enum Constraint"): a type parameter constrained to System.Enum is constrained to
    /// this too, and each enum implements it by functions the C# frontend makes, which take the value as its underlying type.
    /// </summary>
    public interface IEnumValue<TSelf>
    {
        /// <summary>The enum's members, a new EnumInfo.</summary>
        static abstract EnumInfo Info();

        /// <summary>A value's bits: its underlying type's value as a long, sign-extended for a signed type.</summary>
        static abstract long Bits(TSelf value);

        /// <summary>The value of bits: as many of their low bits as the underlying type has.</summary>
        static abstract TSelf OfBits(long bits);
    }

    /// <summary>
    /// An enum's members, as its IEnumValue.Info() gives them (TO-DO "Native C#: The Enum Constraint"): their names and values
    /// (as long bits) in the order of their values read as unsigned, as .NET's Enum.GetNames and GetValues give them; its
    /// runtime name, whether it is [Flags], whether its underlying type is signed, and that type's size.
    /// </summary>
    public sealed class EnumInfo
    {
        readonly string _name;
        readonly string[] _names;
        readonly long[] _values;
        readonly bool _flags;
        readonly bool _signed;
        readonly int _size;

        EnumInfo(string name, string[] names, long[] values, bool flags, bool signed, int size)
        {
            _name = name;
            _names = names;
            _values = values;
            _flags = flags;
            _signed = signed;
            _size = size;
        }

        /// <summary>An enum's members, which the function the C# frontend makes for its IEnumValue.Info() passes.</summary>
        public static EnumInfo Of(string name, string[] names, long[] values, bool flags, bool signed, int size) => new EnumInfo(name, names, values, flags, signed, size);

        /// <summary>The number of members.</summary>
        public int Count => _names.Length;

        /// <summary>The underlying type's size in bytes.</summary>
        public int Size => _size;

        /// <summary>Whether the underlying type is signed.</summary>
        public bool Signed => _signed;

        /// <summary>The underlying type's .NET name (System.Int32), as .NET's messages give it.</summary>
        public string UnderlyingName => _size switch
        {
            1 => _signed ? "System.SByte" : "System.Byte",
            2 => _signed ? "System.Int16" : "System.UInt16",
            4 => _signed ? "System.Int32" : "System.UInt32",
            _ => _signed ? "System.Int64" : "System.UInt64",
        };

        /// <summary>The bits of a boxed integer of the underlying type itself; false for any other object.</summary>
        public bool UnderlyingBits(object value, out long bits)
        {
            bits = 0;
            switch (_size)
            {
                case 1 when _signed && value is sbyte s: bits = s; return true;
                case 1 when !_signed && value is byte b: bits = b; return true;
                case 2 when _signed && value is short s: bits = s; return true;
                case 2 when !_signed && value is ushort u: bits = u; return true;
                case 4 when _signed && value is int n: bits = n; return true;
                case 4 when !_signed && value is uint u: bits = u; return true;
                case 8 when _signed && value is long l: bits = l; return true;
                case 8 when !_signed && value is ulong u: bits = unchecked((long)u); return true;
                default: return false;
            }
        }

        /// <summary>.NET's ArgumentException for a value of another type than the enum and its underlying type (Enum.IsDefined, Enum.Format).</summary>
        public Exception NotUnderlying(object value) =>
            new ArgumentException("Enum underlying type and the object must be same type or object. Type passed in was '" + value.GetType() + "'; the enum underlying type was '" + UnderlyingName + "'.");

        /// <summary>The index of the member of a name, compared ordinally; -1 when none has it.</summary>
        public int IndexOfName(string name)
        {
            for (int i = 0; i < _names.Length; i++)
                if (string.Equals(_names[i], name)) return i;
            return -1;
        }

        /// <summary>The value of the member at an index, as bits.</summary>
        public long ValueAt(int index) => _values[index];

        /// <summary>The name of the member at an index.</summary>
        public string NameAt(int index) => _names[index];

        /// <summary>The members' names, a new array.</summary>
        public string[] Names()
        {
            var names = new string[_names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = _names[i];
            return names;
        }

        /// <summary>The index of the first member with these bits, or -1.</summary>
        public int IndexOf(long bits)
        {
            for (int i = 0; i < _values.Length; i++)
                if (_values[i] == bits) return i;
            return -1;
        }

        /// <summary>A value as .NET's Enum.ToString(format) writes it (EnumFormat.Format).</summary>
        public string Format(long bits, string? format) => EnumFormat.Format(bits, _signed, _names, _values, _flags, format, _size);

        /// <summary>Two values compared as .NET's Enum.CompareTo compares them (EnumFormat.Compare).</summary>
        public int Compare(long bits, long other) => EnumFormat.Compare(bits, other, _signed, _size);

        /// <summary>Throws .NET's ArgumentException for an object of another type than the enum (EnumFormat.NotSameType).</summary>
        public void NotSameType(object other) => EnumFormat.NotSameType(other, _name);

        /// <summary>
        /// A string as .NET's Enum.Parse and TryParse read it: after leading white space, a number of the underlying type
        /// (with a sign and trailing white space; one too large is .NET's OverflowException) or names separated by commas,
        /// each trimmed, whose values are or'ed, compared ordinally or ignoring case. Throws .NET's exceptions when
        /// throwOnFailure is set, otherwise returns false.
        /// </summary>
        public bool TryParse(string value, bool ignoreCase, bool throwOnFailure, out long bits)
        {
            bits = 0;
            int start = 0;
            while (start < value.Length && char.IsWhiteSpace(value[start])) start++;
            if (start == value.Length)
            {
                if (throwOnFailure) throw new ArgumentException("Must specify valid information for parsing in the string.", nameof(value));
                return false;
            }
            var text = start == 0 ? value : value.Substring(start);
            char first = text[0];
            if (first >= '0' && first <= '9' || first == '-' || first == '+')
            {
                switch (ParseNumber(text, out bits))
                {
                    case 0: return true;
                    case 2:
                        if (throwOnFailure) throw new OverflowException(OverflowMessage());
                        bits = 0;
                        return false;
                }
            }
            return TryParseNames(text, ignoreCase, throwOnFailure, out bits);
        }

        /// <summary>Names separated by commas, each trimmed, their values or'ed; a comma at the end fails, as in .NET.</summary>
        bool TryParseNames(string text, bool ignoreCase, bool throwOnFailure, out long bits)
        {
            bits = 0;
            int at = 0;
            bool parsed = true;
            while (at < text.Length)
            {
                int comma = text.IndexOf(',', at);
                string part;
                if (comma < 0)
                {
                    part = text.Substring(at).Trim();
                    at = text.Length;
                }
                else if (comma != text.Length - 1)
                {
                    part = text.Substring(at, comma - at).Trim();
                    at = comma + 1;
                }
                else
                {
                    parsed = false;
                    break;
                }
                int found = -1;
                for (int i = 0; i < _names.Length && found < 0; i++)
                    if (ignoreCase ? string.Equals(part, _names[i], StringComparison.OrdinalIgnoreCase) : part == _names[i]) found = i;
                if (found < 0)
                {
                    parsed = false;
                    break;
                }
                bits |= _values[found];
            }
            if (parsed) return true;
            bits = 0;
            if (throwOnFailure) throw new ArgumentException("Requested value '" + text + "' was not found.");
            return false;
        }

        /// <summary>
        /// A number of the underlying type, as .NET reads it with a leading sign and trailing white space allowed: 0 when read,
        /// 1 when it is no number, 2 when it is one the type cannot hold.
        /// </summary>
        int ParseNumber(string text, out long bits)
        {
            bits = 0;
            int i = 0;
            bool negative = false;
            if (text[0] == '-' || text[0] == '+')
            {
                negative = text[0] == '-';
                i = 1;
            }
            int digitsStart = i;
            ulong magnitude = 0;
            bool overflow = false;
            while (i < text.Length && text[i] >= '0' && text[i] <= '9')
            {
                ulong digit = (ulong)(text[i] - '0');
                if (magnitude > (ulong.MaxValue - digit) / 10) overflow = true;
                else magnitude = magnitude * 10 + digit;
                i++;
            }
            if (i == digitsStart) return 1;
            while (i < text.Length && (text[i] == ' ' || text[i] >= '\t' && text[i] <= '\r')) i++;
            if (i != text.Length) return 1;
            if (overflow) return 2;
            int bitsOfType = _size * 8;
            if (_signed)
            {
                ulong limit = bitsOfType == 64 ? (ulong)long.MaxValue : (1UL << (bitsOfType - 1)) - 1;
                if (negative ? magnitude > limit + 1 : magnitude > limit) return 2;
                bits = negative ? (long)(0 - magnitude) : (long)magnitude;
                return 0;
            }
            if (negative)
            {
                if (magnitude != 0) return 2;
                return 0;
            }
            if (bitsOfType < 64 && magnitude > (1UL << bitsOfType) - 1) return 2;
            bits = (long)magnitude;
            return 0;
        }

        /// <summary>.NET's message for a number too large for the underlying type.</summary>
        string OverflowMessage() => "Value was either too large or too small for " + (_size switch
        {
            1 => _signed ? "a signed byte" : "an unsigned byte",
            2 => _signed ? "an Int16" : "a UInt16",
            4 => _signed ? "an Int32" : "a UInt32",
            _ => _signed ? "an Int64" : "a UInt64",
        }) + ".";
    }

    /// <summary>
    /// .NET's static members of Enum that are generic in the enum (TO-DO "Native C#: The Enum Constraint"), by its
    /// IEnumValue: an enum's values and names in the order of their values read as unsigned, a value's name, whether a
    /// value is a member's, and Parse and TryParse as .NET's.
    /// </summary>
    static partial class StaticEnumMembers
    {
        public static TEnum[] GetValues<TEnum>() where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            var info = TEnum.Info();
            var values = new TEnum[info.Count];
            for (int i = 0; i < values.Length; i++) values[i] = TEnum.OfBits(info.ValueAt(i));
            return values;
        }

        public static string[] GetNames<TEnum>() where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.Info().Names();

        public static string? GetName<TEnum>(TEnum value) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            var info = TEnum.Info();
            int index = info.IndexOf(TEnum.Bits(value));
            return index < 0 ? null : info.NameAt(index);
        }

        public static bool IsDefined<TEnum>(TEnum value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.Info().IndexOf(TEnum.Bits(value)) >= 0;

        public static TEnum Parse<TEnum>(string value) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value, false);

        public static TEnum Parse<TEnum>(string value, bool ignoreCase) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            TEnum.Info().TryParse(value, ignoreCase, true, out var bits);
            return TEnum.OfBits(bits);
        }

        public static bool TryParse<TEnum>(string? value, out TEnum result) where TEnum : struct, Enum, IEnumValue<TEnum> => TryParse(value, false, out result);

        public static bool TryParse<TEnum>(string? value, bool ignoreCase, out TEnum result) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            long bits = 0;
            bool parsed = value != null && TEnum.Info().TryParse(value, ignoreCase, false, out bits);
            result = parsed ? TEnum.OfBits(bits) : default;
            return parsed;
        }

        // Parse and TryParse of chars (TO-DO "Native C#: Enum's Members by Type and Format"), as of the string they make.
        public static TEnum Parse<TEnum>(ReadOnlySpan<char> value) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value.ToString(), false);

        public static TEnum Parse<TEnum>(ReadOnlySpan<char> value, bool ignoreCase) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value.ToString(), ignoreCase);

        public static bool TryParse<TEnum>(ReadOnlySpan<char> value, out TEnum result) where TEnum : struct, Enum, IEnumValue<TEnum> => TryParse(value.ToString(), false, out result);

        public static bool TryParse<TEnum>(ReadOnlySpan<char> value, bool ignoreCase, out TEnum result) where TEnum : struct, Enum, IEnumValue<TEnum> =>
            TryParse(value.ToString(), ignoreCase, out result);

        /// <summary>A value as ToString(format) writes it, into chars: false, nothing written, where they cannot hold it all.</summary>
        public static bool TryFormat<TEnum>(TEnum value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            var text = TEnum.Info().Format(TEnum.Bits(value), format.Length == 0 ? null : format.ToString());
            if (text.Length > destination.Length)
            {
                charsWritten = 0;
                return false;
            }
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        /// <summary>The members' values as their underlying type's, in an array of that type, in the order GetValues gives them.</summary>
        public static Array GetValuesAsUnderlyingType<TEnum>() where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            var info = TEnum.Info();
            int count = info.Count;
            switch (info.Size)
            {
                case 1 when info.Signed: { var values = new sbyte[count]; for (int i = 0; i < count; i++) values[i] = (sbyte)info.ValueAt(i); return values; }
                case 1: { var values = new byte[count]; for (int i = 0; i < count; i++) values[i] = (byte)info.ValueAt(i); return values; }
                case 2 when info.Signed: { var values = new short[count]; for (int i = 0; i < count; i++) values[i] = (short)info.ValueAt(i); return values; }
                case 2: { var values = new ushort[count]; for (int i = 0; i < count; i++) values[i] = (ushort)info.ValueAt(i); return values; }
                case 4 when info.Signed: { var values = new int[count]; for (int i = 0; i < count; i++) values[i] = (int)info.ValueAt(i); return values; }
                case 4: { var values = new uint[count]; for (int i = 0; i < count; i++) values[i] = (uint)info.ValueAt(i); return values; }
                case 8 when info.Signed: { var values = new long[count]; for (int i = 0; i < count; i++) values[i] = info.ValueAt(i); return values; }
                default: { var values = new ulong[count]; for (int i = 0; i < count; i++) values[i] = unchecked((ulong)info.ValueAt(i)); return values; }
            }
        }

        // .NET's members of a Type (TO-DO "Native C#: Enum's Members by Type and Format"): natively there are no run-time types,
        // so the C# frontend calls these only with typeof(E) of an enum E, or of a type parameter constrained to System.Enum,
        // E their type argument (NativeCore.Constructed in the frontend), and refuses a Type known only at run time. The Type
        // itself, typeof(E), is not read.
        public static Array GetValues<TEnum>(Type enumType) where TEnum : struct, Enum, IEnumValue<TEnum> => GetValues<TEnum>();

        public static string[] GetNames<TEnum>(Type enumType) where TEnum : struct, Enum, IEnumValue<TEnum> => GetNames<TEnum>();

        public static Array GetValuesAsUnderlyingType<TEnum>(Type enumType) where TEnum : struct, Enum, IEnumValue<TEnum> => GetValuesAsUnderlyingType<TEnum>();

        /// <summary>The name of a value of the enum, or of an integer of any type read as .NET reads it; null for one no member has.</summary>
        public static string? GetName<TEnum>(Type enumType, object value) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            long bits;
            if (value is TEnum member) bits = TEnum.Bits(member);
            else if (!EnumFormat.IntegerBits(value, out bits))
                throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32. (Parameter 'value')");
            var info = TEnum.Info();
            int index = info.IndexOf(bits);
            return index < 0 ? null : info.NameAt(index);
        }

        /// <summary>Whether a value of the enum, an integer of its underlying type, or a name is a member's.</summary>
        public static bool IsDefined<TEnum>(Type enumType, object value) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            var info = TEnum.Info();
            if (value is string name) return info.IndexOfName(name) >= 0;
            long bits;
            if (value is TEnum member) bits = TEnum.Bits(member);
            // An integer of another type, a char or a bool is .NET's ArgumentException; anything else its InvalidOperationException.
            else if (!info.UnderlyingBits(value, out bits))
                throw EnumFormat.IntegerBits(value, out _) ? new ArgumentException("Enum underlying type and the object must be same type or object must be a String. Type passed in was '"
                    + value.GetType() + "'; the enum underlying type was '" + info.UnderlyingName + "'.") : new InvalidOperationException("Unknown enum type.");
            return info.IndexOf(bits) >= 0;
        }

        public static object Parse<TEnum>(Type enumType, string value) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value, false);

        public static object Parse<TEnum>(Type enumType, string value, bool ignoreCase) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value, ignoreCase);

        public static object Parse<TEnum>(Type enumType, ReadOnlySpan<char> value) where TEnum : struct, Enum, IEnumValue<TEnum> => Parse<TEnum>(value.ToString(), false);

        public static object Parse<TEnum>(Type enumType, ReadOnlySpan<char> value, bool ignoreCase) where TEnum : struct, Enum, IEnumValue<TEnum> =>
            Parse<TEnum>(value.ToString(), ignoreCase);

        public static bool TryParse<TEnum>(Type enumType, string? value, out object? result) where TEnum : struct, Enum, IEnumValue<TEnum> =>
            TryParse<TEnum>(enumType, value, false, out result);

        public static bool TryParse<TEnum>(Type enumType, string? value, bool ignoreCase, out object? result) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            bool parsed = TryParse(value, ignoreCase, out TEnum member);
            result = parsed ? member : null;
            return parsed;
        }

        public static bool TryParse<TEnum>(Type enumType, ReadOnlySpan<char> value, out object? result) where TEnum : struct, Enum, IEnumValue<TEnum> =>
            TryParse<TEnum>(enumType, value.ToString(), false, out result);

        public static bool TryParse<TEnum>(Type enumType, ReadOnlySpan<char> value, bool ignoreCase, out object? result) where TEnum : struct, Enum, IEnumValue<TEnum> =>
            TryParse<TEnum>(enumType, value.ToString(), ignoreCase, out result);

        /// <summary>The enum's value of an integer of any type, a char or a bool, or a value of the enum, boxed.</summary>
        public static object ToObject<TEnum>(Type enumType, object value) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value is TEnum member) return member;
            if (!EnumFormat.IntegerBits(value, out long bits))
                throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32. (Parameter 'value')");
            return TEnum.OfBits(bits);
        }

        public static object ToObject<TEnum>(Type enumType, sbyte value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, byte value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, short value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, ushort value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, int value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, uint value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, long value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(value);

        public static object ToObject<TEnum>(Type enumType, ulong value) where TEnum : struct, Enum, IEnumValue<TEnum> => TEnum.OfBits(unchecked((long)value));

        /// <summary>A value of the enum, or an integer of its underlying type, as ToString(format) writes it.</summary>
        public static string Format<TEnum>(Type enumType, object value, string format) where TEnum : struct, Enum, IEnumValue<TEnum>
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (format == null) throw new ArgumentNullException(nameof(format));
            var info = TEnum.Info();
            long bits;
            if (value is TEnum member) bits = TEnum.Bits(member);
            else if (!info.UnderlyingBits(value, out bits)) throw info.NotUnderlying(value);
            return info.Format(bits, format);
        }
    }

    /// <summary>
    /// Enum's HasFlag, CompareTo and ToString(format) on a value of an enum or of a type parameter constrained to System.Enum,
    /// and CompareTo and ToString(format) on an Enum, a box, by its IComparable and IFormattable, which the C# frontend calls
    /// in their place (TO-DO "Native C#: The Enum Constraint"), as .NET's give them.
    /// </summary>
    static class EnumValues
    {
        public static bool HasFlag<T>(T value, T flag) where T : Enum, IEnumValue<T>
        {
            long mask = T.Bits(flag);
            return (T.Bits(value) & mask) == mask;
        }

        public static int CompareTo<T>(T value, object? target) where T : Enum, IEnumValue<T>
        {
            if (target == null) return 1;
            var info = T.Info();
            if (target is not T other)
            {
                info.NotSameType(target);
                return 0;
            }
            return info.Compare(T.Bits(value), T.Bits(other));
        }

        public static string ToString<T>(T value, string? format) where T : Enum, IEnumValue<T> => T.Info().Format(T.Bits(value), format);

        /// <summary>Enum.Equals on an enum's value: whether an object is a value of the same enum with the same bits.</summary>
        public static bool Equals<T>(T value, object? obj) where T : Enum, IEnumValue<T> => obj is T other && T.Bits(other) == T.Bits(value);

        /// <summary>Enum.GetTypeCode on an enum's value: its underlying type's TypeCode.</summary>
        public static TypeCode GetTypeCode<T>(T value) where T : Enum, IEnumValue<T>
        {
            var info = T.Info();
            return info.Size switch
            {
                1 => info.Signed ? TypeCode.SByte : TypeCode.Byte,
                2 => info.Signed ? TypeCode.Int16 : TypeCode.UInt16,
                4 => info.Signed ? TypeCode.Int32 : TypeCode.UInt32,
                _ => info.Signed ? TypeCode.Int64 : TypeCode.UInt64,
            };
        }

        /// <summary>Enum.GetHashCode on an enum's value: its underlying type's hash code of its value, as .NET's.</summary>
        public static int GetHashCode<T>(T value) where T : Enum, IEnumValue<T>
        {
            long bits = T.Bits(value);
            return T.Info().Size == 8 ? unchecked((int)bits ^ (int)(bits >> 32)) : unchecked((int)bits);
        }

        public static int CompareTo(Enum value, object? target) => ((IComparable)(object)value).CompareTo(target);

        public static string ToString(Enum value, string? format) => ((IFormattable)(object)value).ToString(format, null);
    }
}
