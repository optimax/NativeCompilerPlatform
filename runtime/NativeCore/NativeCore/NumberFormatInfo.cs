// .NET's NumberFormatInfo natively (TO-DO "Native C#: Cultures"): the core's NativeNumberFormatInfo, which stands in for
// it (NativeCore.StandInName in the frontend): a culture's symbols, separators, group sizes, digits and patterns, from
// its data (CultureData.FillNumberFormat) or the invariant culture's own, with .NET's members, their checks and messages,
// read-only where .NET's is. Formatting and parsing take one by its provider (NativeNumberFormatInfo.Of).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;

    sealed class NativeNumberFormatInfo : IFormatProvider, ICloneable
    {
        internal string PositiveSign = "+", NegativeSign = "-", NumberDecimalSeparator = ".", NumberGroupSeparator = ",", CurrencySymbol = "¤",
            CurrencyDecimalSeparator = ".", CurrencyGroupSeparator = ",", PercentSymbol = "%", PerMilleSymbol = "‰", PercentDecimalSeparator = ".",
            PercentGroupSeparator = ",", NaNSymbol = "NaN", PositiveInfinitySymbol = "Infinity", NegativeInfinitySymbol = "-Infinity";
        internal int NumberDecimalDigits = 2, NumberNegativePattern = 1, CurrencyDecimalDigits = 2, CurrencyPositivePattern, CurrencyNegativePattern,
            PercentDecimalDigits = 2, PercentPositivePattern, PercentNegativePattern, DigitSubstitution = 1;
        // The group sizes, null for .NET's default, groups of three; the native digits, null for 0 to 9: so that a format holds
        // no arrays of its own unless they differ, and a culture's made when a number is first written leaves nothing alive.
        internal int[]? NumberGroupSizes, CurrencyGroupSizes, PercentGroupSizes;
        internal string[]? NativeDigits;
        internal bool IsReadOnly;

        /// <summary>A format's group sizes as .NET's arrays: a copy of its own, or groups of three.</summary>
        internal static int[] SizesOf(int[]? sizes) => sizes == null ? new int[] { 3 } : (int[])sizes.Clone();

        /// <summary>The size of the group at index (the last for any after it); 0 for none, as an empty array has.</summary>
        internal static int GroupSize(int[]? sizes, int index)
        {
            if (sizes == null) return 3;
            if (sizes.Length == 0) return 0;
            return sizes[index < sizes.Length ? index : sizes.Length - 1];
        }

        /// <summary>How many group sizes there are: one for the default.</summary>
        internal static int GroupCount(int[]? sizes) => sizes == null ? 1 : sizes.Length;

        /// <summary>
        /// A symbol as a literal where it is a common one, so that a culture's format holds no strings of its own for it
        /// (literals are not among the live objects a leak check counts): the user's culture's is made when a program
        /// first writes a number.
        /// </summary>
        static string Literal(string s) => s switch
        {
            "+" => "+", "-" => "-", "\x2212" => "\x2212", "." => ".", "," => ",", "\x00A0" => "\x00A0", "\x202F" => "\x202F", "'" => "'", "\x2019" => "\x2019",
            " " => " ", "NaN" => "NaN", "\x221E" => "\x221E", "-\x221E" => "-\x221E", "\x2212\x221E" => "\x2212\x221E", "%" => "%", "\x2030" => "\x2030",
            "\x00A4" => "\x00A4", "$" => "$", "\x20AC" => "\x20AC", "\x00A3" => "\x00A3", "\x00A5" => "\x00A5", "\x20B9" => "\x20B9", "kr" => "kr", "\x20A9" => "\x20A9",
            "\x20BD" => "\x20BD", "R$" => "R$", "CHF" => "CHF", "\x200E-" => "\x200E-", "\x200F-" => "\x200F-", "\x061C-" => "\x061C-", "\x200E+" => "\x200E+",
            "\x200F+" => "\x200F+", "\x061C+" => "\x061C+", "\x066B" => "\x066B", "\x066C" => "\x066C", "\x066A\x061C" => "\x066A\x061C", "\x0609" => "\x0609",
            _ => s,
        };

        /// <summary>A culture's format as FillNumberFormat leaves it, with its common symbols as literals and its default arrays none.</summary>
        void Share()
        {
            PositiveSign = Literal(PositiveSign);
            NegativeSign = Literal(NegativeSign);
            NumberDecimalSeparator = Literal(NumberDecimalSeparator);
            NumberGroupSeparator = Literal(NumberGroupSeparator);
            CurrencySymbol = Literal(CurrencySymbol);
            CurrencyDecimalSeparator = Literal(CurrencyDecimalSeparator);
            CurrencyGroupSeparator = Literal(CurrencyGroupSeparator);
            PercentSymbol = Literal(PercentSymbol);
            PerMilleSymbol = Literal(PerMilleSymbol);
            PercentDecimalSeparator = Literal(PercentDecimalSeparator);
            PercentGroupSeparator = Literal(PercentGroupSeparator);
            NaNSymbol = Literal(NaNSymbol);
            PositiveInfinitySymbol = Literal(PositiveInfinitySymbol);
            NegativeInfinitySymbol = Literal(NegativeInfinitySymbol);
            if (IsThree(NumberGroupSizes)) NumberGroupSizes = null;
            if (IsThree(CurrencyGroupSizes)) CurrencyGroupSizes = null;
            if (IsThree(PercentGroupSizes)) PercentGroupSizes = null;
            var digits = NativeDigits;
            if (digits != null && digits.Length == 10)
            {
                bool plain = true;
                for (int i = 0; i < 10; i++) plain &= digits[i] != null && digits[i].Length == 1 && digits[i][0] == (char)('0' + i);
                if (plain) NativeDigits = null;
            }
        }

        static bool IsThree(int[]? sizes) => sizes != null && sizes.Length == 1 && sizes[0] == 3;

        static NativeNumberFormatInfo? s_invariant;

        /// <summary>The read-only invariant number format (InvariantInfo), made when first asked for.</summary>
        internal static NativeNumberFormatInfo Invariant
        {
            get
            {
                if (s_invariant == null)
                {
                    long outside = Lasting.Begin();
                    var info = new NativeNumberFormatInfo();
                    info.IsReadOnly = true;
                    s_invariant = info;
                    Lasting.End(outside);
                }
                return s_invariant;
            }
        }

        internal static NativeNumberFormatInfo NewInvariant() => new NativeNumberFormatInfo();

        internal static NativeNumberFormatInfo FromData(CultureData data)
        {
            var info = new NativeNumberFormatInfo();
            data.FillNumberFormat(info);
            info.Share();
            return info;
        }

        internal static NumberFormatInfo Of(NativeNumberFormatInfo info) => (NumberFormatInfo)(object)info;

        internal static NativeNumberFormatInfo Of(NumberFormatInfo info) => (NativeNumberFormatInfo)(object)info;

        /// <summary>
        /// The number format of a provider, as .NET's NumberFormatInfo.GetInstance finds it: a culture's, a number format
        /// itself, the current culture's for none and for a date and time format (whose GetFormat gives no number format); a
        /// provider of the program's own is refused (ProgramsProvider), since its GetFormat cannot be called natively.
        /// </summary>
        internal static NativeNumberFormatInfo Of(IFormatProvider? provider)
        {
            if (provider == null) return Current;
            if (provider is NativeCultureInfo culture) return culture.Numbers;
            if (provider is NativeNumberFormatInfo info) return info;
            if (provider is NativeDateTimeFormatInfo) return Current;
            throw ProgramsProvider();
        }

        /// <summary>The refusal of a provider of the program's own, which .NET would ask for its format (IFormatProvider.GetFormat).</summary>
        internal static NotSupportedException ProgramsProvider() =>
            new NotSupportedException("A format provider of the program's own is not asked for its format natively, since its GetFormat cannot be called: pass a CultureInfo, a NumberFormatInfo or a DateTimeFormatInfo.");

        /// <summary>The current culture's number format: a culture's set as the current one, else the user's culture's (Cultures.UserNumbers).</summary>
        internal static NativeNumberFormatInfo Current
        {
            get
            {
                var set = Cultures.CurrentSet;
                return set != null ? set.Numbers : Cultures.UserNumbers;
            }
        }

        /// <summary>Whether it writes as the invariant culture's does, so that formatting can take its faster ways.</summary>
        internal bool IsInvariantLike => ReferenceEquals(this, s_invariant) || ReferenceEquals(this, Cultures.Invariant.NumberFormat);

        extern object? IFormatProvider.GetFormat(Type? formatType);

        /// <summary>ICloneable's Clone, .NET's NumberFormatInfo's: a writable copy (NumberFormatInfoMembers.Clone; TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => NumberFormatInfoMembers.Clone(Of(this));

        internal NativeNumberFormatInfo Copy()
        {
            var copy = new NativeNumberFormatInfo();
            copy.PositiveSign = PositiveSign;
            copy.NegativeSign = NegativeSign;
            copy.NumberDecimalSeparator = NumberDecimalSeparator;
            copy.NumberGroupSeparator = NumberGroupSeparator;
            copy.CurrencySymbol = CurrencySymbol;
            copy.CurrencyDecimalSeparator = CurrencyDecimalSeparator;
            copy.CurrencyGroupSeparator = CurrencyGroupSeparator;
            copy.PercentSymbol = PercentSymbol;
            copy.PerMilleSymbol = PerMilleSymbol;
            copy.PercentDecimalSeparator = PercentDecimalSeparator;
            copy.PercentGroupSeparator = PercentGroupSeparator;
            copy.NaNSymbol = NaNSymbol;
            copy.PositiveInfinitySymbol = PositiveInfinitySymbol;
            copy.NegativeInfinitySymbol = NegativeInfinitySymbol;
            copy.NumberDecimalDigits = NumberDecimalDigits;
            copy.NumberNegativePattern = NumberNegativePattern;
            copy.CurrencyDecimalDigits = CurrencyDecimalDigits;
            copy.CurrencyPositivePattern = CurrencyPositivePattern;
            copy.CurrencyNegativePattern = CurrencyNegativePattern;
            copy.PercentDecimalDigits = PercentDecimalDigits;
            copy.PercentPositivePattern = PercentPositivePattern;
            copy.PercentNegativePattern = PercentNegativePattern;
            copy.DigitSubstitution = DigitSubstitution;
            copy.NumberGroupSizes = NumberGroupSizes;
            copy.CurrencyGroupSizes = CurrencyGroupSizes;
            copy.PercentGroupSizes = PercentGroupSizes;
            copy.NativeDigits = NativeDigits;
            return copy;
        }

        internal NativeNumberFormatInfo ReadOnlyCopy()
        {
            var copy = Copy();
            copy.IsReadOnly = true;
            return copy;
        }

        internal void VerifyWritable()
        {
            if (IsReadOnly) throw new InvalidOperationException("Instance is read-only.");
        }
    }

    static class StaticNumberFormatInfoMembers
    {
        public static NumberFormatInfo New() => NativeNumberFormatInfo.Of(new NativeNumberFormatInfo());
        public static NumberFormatInfo get_InvariantInfo() => NativeNumberFormatInfo.Of(NativeNumberFormatInfo.Invariant);
        public static NumberFormatInfo get_CurrentInfo() => NativeNumberFormatInfo.Of(NativeNumberFormatInfo.Current);
        public static NumberFormatInfo GetInstance(IFormatProvider? formatProvider) => NativeNumberFormatInfo.Of(NativeNumberFormatInfo.Of(formatProvider));

        public static NumberFormatInfo ReadOnly(NumberFormatInfo nfi)
        {
            ArgumentNullException.ThrowIfNull(nfi);
            var info = NativeNumberFormatInfo.Of(nfi);
            return info.IsReadOnly ? nfi : NativeNumberFormatInfo.Of(info.ReadOnlyCopy());
        }
    }

    static class NumberFormatInfoMembers
    {
        static NativeNumberFormatInfo Of(NumberFormatInfo info) => NativeNumberFormatInfo.Of(info);

        static NativeNumberFormatInfo Writable(NumberFormatInfo info)
        {
            var native = Of(info);
            native.VerifyWritable();
            return native;
        }

        static void Range(int value, int min, int max)
        {
            if (value < min || value > max)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Valid values are between " + min.ToString() + " and " + max.ToString() + ", inclusive.");
        }

        /// <summary>.NET's ArgumentException.ThrowIfNullOrEmpty: null is an ArgumentNullException, empty an ArgumentException.</summary>
        static void DecimalSeparator(string value)
        {
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(value));
        }

        /// <summary>.NET's CheckGroupSize: each size one to nine, the last one zero too.</summary>
        static int[] GroupSizes(int[] value)
        {
            ArgumentNullException.ThrowIfNull(value);
            var sizes = (int[])value.Clone();
            for (int i = 0; i < sizes.Length; i++)
            {
                if (sizes[i] < 1)
                {
                    if (i == sizes.Length - 1 && sizes[i] == 0) break;
                    throw new ArgumentException("Every element in the value array should be between one and nine, except for the last element, which can be zero.", nameof(value));
                }
                if (sizes[i] > 9) throw new ArgumentException("Every element in the value array should be between one and nine, except for the last element, which can be zero.", nameof(value));
            }
            return sizes;
        }

        static string Symbol(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value;
        }

        public static bool get_IsReadOnly(this NumberFormatInfo info) => Of(info).IsReadOnly;
        public static object Clone(this NumberFormatInfo info) => NativeNumberFormatInfo.Of(Of(info).Copy());
        public static object? GetFormat(this NumberFormatInfo info, Type? formatType) => formatType == typeof(NumberFormatInfo) ? info : null;

        public static string get_PositiveSign(this NumberFormatInfo info) => Of(info).PositiveSign;
        public static void set_PositiveSign(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).PositiveSign = value; }
        public static string get_NegativeSign(this NumberFormatInfo info) => Of(info).NegativeSign;
        public static void set_NegativeSign(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).NegativeSign = value; }
        public static string get_NumberDecimalSeparator(this NumberFormatInfo info) => Of(info).NumberDecimalSeparator;
        public static void set_NumberDecimalSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); DecimalSeparator(value); n.NumberDecimalSeparator = value; }
        public static string get_NumberGroupSeparator(this NumberFormatInfo info) => Of(info).NumberGroupSeparator;
        public static void set_NumberGroupSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); ArgumentNullException.ThrowIfNull(value, nameof(value)); n.NumberGroupSeparator = value; }
        public static int[] get_NumberGroupSizes(this NumberFormatInfo info) => NativeNumberFormatInfo.SizesOf(Of(info).NumberGroupSizes);
        public static void set_NumberGroupSizes(this NumberFormatInfo info, int[] value) { ArgumentNullException.ThrowIfNull(value); var n = Writable(info); n.NumberGroupSizes = GroupSizes(value); }
        public static int get_NumberDecimalDigits(this NumberFormatInfo info) => Of(info).NumberDecimalDigits;
        public static void set_NumberDecimalDigits(this NumberFormatInfo info, int value) { Range(value, 0, 99); Writable(info).NumberDecimalDigits = value; }
        public static int get_NumberNegativePattern(this NumberFormatInfo info) => Of(info).NumberNegativePattern;
        public static void set_NumberNegativePattern(this NumberFormatInfo info, int value) { Range(value, 0, 4); Writable(info).NumberNegativePattern = value; }

        public static string get_CurrencySymbol(this NumberFormatInfo info) => Of(info).CurrencySymbol;
        public static void set_CurrencySymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).CurrencySymbol = value; }
        public static string get_CurrencyDecimalSeparator(this NumberFormatInfo info) => Of(info).CurrencyDecimalSeparator;
        public static void set_CurrencyDecimalSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); DecimalSeparator(value); n.CurrencyDecimalSeparator = value; }
        public static string get_CurrencyGroupSeparator(this NumberFormatInfo info) => Of(info).CurrencyGroupSeparator;
        public static void set_CurrencyGroupSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); ArgumentNullException.ThrowIfNull(value, nameof(value)); n.CurrencyGroupSeparator = value; }
        public static int[] get_CurrencyGroupSizes(this NumberFormatInfo info) => NativeNumberFormatInfo.SizesOf(Of(info).CurrencyGroupSizes);
        public static void set_CurrencyGroupSizes(this NumberFormatInfo info, int[] value) { ArgumentNullException.ThrowIfNull(value); var n = Writable(info); n.CurrencyGroupSizes = GroupSizes(value); }
        public static int get_CurrencyDecimalDigits(this NumberFormatInfo info) => Of(info).CurrencyDecimalDigits;
        public static void set_CurrencyDecimalDigits(this NumberFormatInfo info, int value) { Range(value, 0, 99); Writable(info).CurrencyDecimalDigits = value; }
        public static int get_CurrencyPositivePattern(this NumberFormatInfo info) => Of(info).CurrencyPositivePattern;
        public static void set_CurrencyPositivePattern(this NumberFormatInfo info, int value) { Range(value, 0, 3); Writable(info).CurrencyPositivePattern = value; }
        public static int get_CurrencyNegativePattern(this NumberFormatInfo info) => Of(info).CurrencyNegativePattern;
        public static void set_CurrencyNegativePattern(this NumberFormatInfo info, int value) { Range(value, 0, 16); Writable(info).CurrencyNegativePattern = value; }

        public static string get_PercentSymbol(this NumberFormatInfo info) => Of(info).PercentSymbol;
        public static void set_PercentSymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).PercentSymbol = value; }
        public static string get_PerMilleSymbol(this NumberFormatInfo info) => Of(info).PerMilleSymbol;
        public static void set_PerMilleSymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).PerMilleSymbol = value; }
        public static string get_PercentDecimalSeparator(this NumberFormatInfo info) => Of(info).PercentDecimalSeparator;
        public static void set_PercentDecimalSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); DecimalSeparator(value); n.PercentDecimalSeparator = value; }
        public static string get_PercentGroupSeparator(this NumberFormatInfo info) => Of(info).PercentGroupSeparator;
        public static void set_PercentGroupSeparator(this NumberFormatInfo info, string value) { var n = Writable(info); ArgumentNullException.ThrowIfNull(value, nameof(value)); n.PercentGroupSeparator = value; }
        public static int[] get_PercentGroupSizes(this NumberFormatInfo info) => NativeNumberFormatInfo.SizesOf(Of(info).PercentGroupSizes);
        public static void set_PercentGroupSizes(this NumberFormatInfo info, int[] value) { ArgumentNullException.ThrowIfNull(value); var n = Writable(info); n.PercentGroupSizes = GroupSizes(value); }
        public static int get_PercentDecimalDigits(this NumberFormatInfo info) => Of(info).PercentDecimalDigits;
        public static void set_PercentDecimalDigits(this NumberFormatInfo info, int value) { Range(value, 0, 99); Writable(info).PercentDecimalDigits = value; }
        public static int get_PercentPositivePattern(this NumberFormatInfo info) => Of(info).PercentPositivePattern;
        public static void set_PercentPositivePattern(this NumberFormatInfo info, int value) { Range(value, 0, 3); Writable(info).PercentPositivePattern = value; }
        public static int get_PercentNegativePattern(this NumberFormatInfo info) => Of(info).PercentNegativePattern;
        public static void set_PercentNegativePattern(this NumberFormatInfo info, int value) { Range(value, 0, 11); Writable(info).PercentNegativePattern = value; }

        public static string get_NaNSymbol(this NumberFormatInfo info) => Of(info).NaNSymbol;
        public static void set_NaNSymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).NaNSymbol = value; }
        public static string get_PositiveInfinitySymbol(this NumberFormatInfo info) => Of(info).PositiveInfinitySymbol;
        public static void set_PositiveInfinitySymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).PositiveInfinitySymbol = value; }
        public static string get_NegativeInfinitySymbol(this NumberFormatInfo info) => Of(info).NegativeInfinitySymbol;
        public static void set_NegativeInfinitySymbol(this NumberFormatInfo info, string value) { Symbol(value); Writable(info).NegativeInfinitySymbol = value; }

        public static string[] get_NativeDigits(this NumberFormatInfo info) =>
            Of(info).NativeDigits is { } digits ? (string[])digits.Clone() : new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        /// <summary>.NET's VerifyNativeDigits: ten digits, each one char or a surrogate pair, each the Unicode digit of its value (0 to 9 themselves too).</summary>
        public static void set_NativeDigits(this NumberFormatInfo info, string[] value)
        {
            var n = Writable(info);
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            if (value.Length != 10) throw new ArgumentException("The NativeDigits array must contain exactly ten members.", nameof(value));
            for (int i = 0; i < value.Length; i++)
            {
                string? digit = value[i];
                if (digit == null) throw new ArgumentNullException(nameof(value), "Found a null value within an array.");
                bool valid;
                if (digit.Length == 1) valid = digit[0] == (char)('0' + i) || CharUnicodeInfo.GetDecimalDigitValue(digit[0]) == i;
                else if (digit.Length == 2 && char.IsSurrogatePair(digit[0], digit[1])) valid = CharUnicodeInfo.GetDecimalDigitValue(digit, 0) == i;
                else valid = false;
                if (!valid) throw new ArgumentException("Each member of the NativeDigits array must be a single text element (one or more UTF16 code points) with a Unicode Nd (Number, Decimal Digit) property indicating it is a digit.", nameof(value));
            }
            n.NativeDigits = (string[])value.Clone();
        }

        public static DigitShapes get_DigitSubstitution(this NumberFormatInfo info) => (DigitShapes)Of(info).DigitSubstitution;

        public static void set_DigitSubstitution(this NumberFormatInfo info, DigitShapes value)
        {
            var n = Writable(info);
            if (value != DigitShapes.Context && value != DigitShapes.None && value != DigitShapes.NativeNational)
                throw new ArgumentException("The DigitSubstitution property must be of a valid member of the DigitShapes enumeration. Valid entries include Context, NativeNational or None.", nameof(value));
            n.DigitSubstitution = (int)value;
        }
    }
}
