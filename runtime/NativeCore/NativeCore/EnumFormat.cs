// Enum formatting, as .NET's Enum.ToString() writes a value (M7): a member's name; for a [Flags] enum, the names of
// the members whose bits make the value, in ascending order, joined by ", "; otherwise the number. Each enum's
// ToString(string), which the C# frontend makes, gives its members' names and values (as long bits) here, with .NET's
// formats (G, D, X and F; TO-DO "Native C#: Interfaces of Strings and Enum Boxes"), and its boxes' CompareTo compares here.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Text;
    static class EnumFormat
    {
        /// <summary>
        /// A value as .NET's Enum.ToString(format) writes it: G (or none) its name, or for a [Flags] enum its members';
        /// F so for any enum; D its number; X its number in hexadecimal, two digits for each byte of its type.
        /// </summary>
        public static string Format(long bits, bool signed, string[] names, long[] values, bool flags, string? format, int size)
        {
            if (format == null || format.Length == 0) return Named(bits, signed, names, values, flags);
            if (format.Length == 1)
                switch (format[0])
                {
                    case 'G': case 'g': return Named(bits, signed, names, values, flags);
                    case 'F': case 'f': return Named(bits, signed, names, values, true);
                    case 'D': case 'd': return signed ? Number.Format(bits) : Number.FormatUnsigned((ulong)bits, false);
                    case 'X': case 'x': return Number.Format(bits, "X" + (size * 2), size * 8);
                }
            throw new FormatException("Format string can be only \"G\", \"g\", \"X\", \"x\", \"F\", \"f\", \"D\" or \"d\".");
        }

        /// <summary>
        /// IComparable.CompareTo of two values of an enum, as .NET's: their underlying type's CompareTo, which for a type of
        /// one or two bytes is their difference.
        /// </summary>
        public static int Compare(long bits, long other, bool signed, int size)
        {
            if (size <= 2) return (int)(bits - other);
            if (signed) return bits < other ? -1 : bits > other ? 1 : 0;
            return (ulong)bits < (ulong)other ? -1 : (ulong)bits > (ulong)other ? 1 : 0;
        }

        /// <summary>
        /// A boxed integer's bits as .NET's Enum.ToUInt64 reads them, sign-extended for a signed type, or a bool's and a char's;
        /// false for any other object (Enum.GetName and Enum.ToObject of an object).
        /// </summary>
        public static bool IntegerBits(object value, out long bits)
        {
            switch (value)
            {
                case sbyte s: bits = s; return true;
                case byte b: bits = b; return true;
                case short s: bits = s; return true;
                case ushort u: bits = u; return true;
                case int n: bits = n; return true;
                case uint u: bits = u; return true;
                case long l: bits = l; return true;
                case ulong u: bits = unchecked((long)u); return true;
                case char c: bits = c; return true;
                case bool b: bits = b ? 1 : 0; return true;
                default: bits = 0; return false;
            }
        }

        /// <summary>IComparable.CompareTo of an enum's box with an object of another type.</summary>
        public static void NotSameType(object other, string enumName) =>
            throw new ArgumentException("Object must be the same type as the enum. The type passed in was '" + other.GetType() + "'; the enum type was '" + enumName + "'.");

        static string Named(long bits, bool signed, string[] names, long[] values, bool flags)
        {
            for (int i = 0; i < values.Length; i++)
                if (values[i] == bits) return names[i];
            if (flags && bits != 0)
            {
                // The members from the highest value down, each taken whole while its bits are left.
                var remaining = (ulong)bits;
                var taken = new bool[values.Length];
                while (remaining != 0)
                {
                    int best = -1;
                    for (int i = 0; i < values.Length; i++)
                    {
                        var member = (ulong)values[i];
                        if (member != 0 && !taken[i] && (remaining & member) == member && (best < 0 || member > (ulong)values[best])) best = i;
                    }
                    if (best < 0) break;
                    taken[best] = true;
                    remaining &= ~(ulong)values[best];
                }
                if (remaining == 0)
                {
                    var text = new StringBuilder();
                    // Ascending: the smallest taken value first.
                    for (int count = 0; ; count++)
                    {
                        int next = -1;
                        for (int i = 0; i < values.Length; i++)
                            if (taken[i] && (next < 0 || (ulong)values[i] < (ulong)values[next])) next = i;
                        if (next < 0) break;
                        taken[next] = false;
                        if (count > 0) text.Append(", ");
                        text.Append(names[next]);
                    }
                    var joined = text.ToString();
                    Object.Free(text);
                    return joined;
                }
            }
            return signed ? Number.Format(bits) : Number.FormatUnsigned((ulong)bits, false);
        }
    }
}
