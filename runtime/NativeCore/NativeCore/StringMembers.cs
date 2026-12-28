// The members of System.String and System.Char that the core implements (NativeCore.Implementation in the C#
// frontend): an instance member as an extension method of NativeCore.{T}Members, the receiver first, and a static
// member or a constructor (New) as a static method of NativeCore.Static{T}Members, each with .NET's parameters and
// .NET's results and exceptions. A member declared extern is not implemented yet; a call of it is refused.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>The instance members of string.</summary>
    static class StringMembers
    {
        public static string Substring(this string s, int startIndex) => s.Substring(startIndex, s.Length - startIndex);

        public static string Substring(this string s, int startIndex, int length)
        {
            if (startIndex < 0 || startIndex > s.Length)
                throw new ArgumentOutOfRangeException(nameof(startIndex), "startIndex cannot be larger than length of string.");
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be less than zero.");
            if (startIndex > s.Length - length)
                throw new ArgumentOutOfRangeException(nameof(length), "Index and length must refer to a location within the string.");
            return Intrinsics.StringOf(s, startIndex, length);
        }

        /// <summary>Ordinal equality, as .NET's Equals(string); reading the receiver's length fails on null, as the call does.</summary>
        public static bool Equals(this string s, string? value) => s.Length == (value == null ? -1 : value.Length) && s == value;

        public static void CopyTo(this string s, int sourceIndex, char[] destination, int destinationIndex, int count)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be less than zero.");
            if (sourceIndex < 0) throw new ArgumentOutOfRangeException(nameof(sourceIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (count > s.Length - sourceIndex) throw new ArgumentOutOfRangeException(nameof(sourceIndex), "Index and count must refer to a location within the string.");
            if (destinationIndex > destination.Length - count || destinationIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(destinationIndex), "Index and count must refer to a location within the string.");
            for (int i = 0; i < count; i++) destination[destinationIndex + i] = s[sourceIndex + i];
        }

        /// <summary>
        /// Whether s starts with value as .NET's StartsWith compares: by culture, the culture's IsPrefix (CollationSearch);
        /// ordinally, or ordinally ignoring case as StringComparer.OrdinalIgnoreCase does; the string itself and an empty
        /// value always, once the comparison is checked.
        /// </summary>
        public static unsafe bool StartsWith(this string s, string value, StringComparison comparisonType)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            bool ignoreCase = StaticStringMembers.IgnoresCase(comparisonType);
            if ((object)s == (object)value || value.Length == 0) return true;
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
            {
                string? locale = SearchLocale(comparisonType, out bool ascii);
                return CollationSearch.Affix(s, 0, s.Length, value, CaseOptions(comparisonType), locale, ascii, null, true);
            }
            if (value.Length > s.Length) return false;
            if (ignoreCase) return Unicode.CompareIgnoreCase(s, 0, value, 0, value.Length) == 0;
            for (int i = 0; i < value.Length; i++)
                if (s[i] != value[i]) return false;
            return true;
        }

        /// <summary>
        /// The locale of a search by culture (CollationSearch's) and whether .NET's ASCII fast paths apply to it: the current
        /// culture's, or the invariant culture's root (null), which has them.
        /// </summary>
        static string? SearchLocale(StringComparison comparisonType, out bool ascii)
        {
            if (comparisonType == StringComparison.CurrentCulture || comparisonType == StringComparison.CurrentCultureIgnoreCase) return Cultures.CurrentSearchLocale(out ascii);
            ascii = true;
            return null;
        }

        /// <summary>The locale of a culture's searches and whether .NET's ASCII fast paths apply to them, the current culture's for none.</summary>
        static string? SearchLocale(System.Globalization.CultureInfo? culture, out bool ascii)
        {
            if (culture == null) return Cultures.CurrentSearchLocale(out ascii);
            var compare = NativeCultureInfo.Of(culture).Compare;
            ascii = compare.AsciiOrdinal;
            return compare.Locale;
        }

        /// <summary>The options of a comparison by culture, as .NET's GetCaseCompareOfComparisonCulture: IgnoreCase or None.</summary>
        static System.Globalization.CompareOptions CaseOptions(StringComparison comparisonType) =>
            ((int)comparisonType & 1) != 0 ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;

        /// <summary>
        /// Equality as comparisonType has it: by culture, the culture's comparison finding them equal (string.Compare);
        /// ordinal, or ordinal ignoring case.
        /// </summary>
        public static bool Equals(this string s, string? value, StringComparison comparisonType)
        {
            bool ignoreCase = StaticStringMembers.IgnoresCase(comparisonType);
            if (value == null) return false;
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase) return StaticStringMembers.Compare(s, value, comparisonType) == 0;
            if (s.Length != value.Length) return false;
            return ignoreCase ? Unicode.CompareIgnoreCase(s, 0, value, 0, s.Length) == 0 : s == value;
        }

        // Case: the invariant culture's, the only one there is, for every culture asked for (char by char and pair by
        // pair, the simple mappings, as .NET's).
        public static string ToLowerInvariant(this string s) => Unicode.ChangeCase(s, false);
        public static string ToUpperInvariant(this string s) => Unicode.ChangeCase(s, true);
        // By the current culture's or the culture's text info (TO-DO "Native C#: Cultures"): a culture's ı and İ, and Turkish and Azeri i and I, as theirs.
        public static string ToLower(this string s) => NativeTextInfo.ChangeCase(s, false, Cultures.CurrentCasing);
        public static string ToUpper(this string s) => NativeTextInfo.ChangeCase(s, true, Cultures.CurrentCasing);
        public static string ToLower(this string s, System.Globalization.CultureInfo? culture) =>
            NativeTextInfo.ChangeCase(s, false, culture == null ? Cultures.CurrentCasing : NativeCultureInfo.Of(culture).Text.Casing);
        public static string ToUpper(this string s, System.Globalization.CultureInfo? culture) =>
            NativeTextInfo.ChangeCase(s, true, culture == null ? Cultures.CurrentCasing : NativeCultureInfo.Of(culture).Text.Casing);

        /// <summary>The first index of value at or after 0, or -1.</summary>
        public static int IndexOf(this string s, char value)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] == value) return i;
            return -1;
        }

        public static bool Contains(this string s, char value) => s.IndexOf(value) >= 0;

        /// <summary>The string with every oldChar replaced by newChar; where there is none, the string itself, as .NET gives it.</summary>
        public static string Replace(this string s, char oldChar, char newChar)
        {
            if (s.IndexOf(oldChar) < 0) return s;
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++) chars[i] = s[i] == oldChar ? newChar : s[i];
            return new string(chars);
        }

        // ----- Search (TO-DO "M6: Binder: String Members"): ordinally by the chars; by culture, by the culture's collation
        // as CompareInfo's searches (CollationSearch; TO-DO "Native C#: CompareInfo's Searches and Sort Keys"). -----

        const string IndexLessOrEqual = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
        const string IndexLess = "Index was out of range. Must be non-negative and less than the size of the collection.";
        const string CountInRange = "Count must be positive and count must refer to a location within the string/array/collection.";

        public static bool StartsWith(this string s, string value) => StartsWith(s, value, StringComparison.CurrentCulture);

        public static bool StartsWith(this string s, char value) => s.Length != 0 && s[0] == value;

        public static bool EndsWith(this string s, string value) => EndsWith(s, value, StringComparison.CurrentCulture);

        public static bool EndsWith(this string s, char value) => s.Length != 0 && s[s.Length - 1] == value;

        /// <summary>
        /// Whether s ends with value as .NET's EndsWith compares: by culture, the culture's IsSuffix (CollationSearch);
        /// ordinally, or ordinally ignoring case; the string itself and an empty value always, once the comparison is checked.
        /// </summary>
        public static unsafe bool EndsWith(this string s, string value, StringComparison comparisonType)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            bool ignoreCase = StaticStringMembers.IgnoresCase(comparisonType);
            if ((object)s == (object)value || value.Length == 0) return true;
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
            {
                string? locale = SearchLocale(comparisonType, out bool ascii);
                return CollationSearch.Affix(s, 0, s.Length, value, CaseOptions(comparisonType), locale, ascii, null, false);
            }
            if (value.Length > s.Length) return false;
            return Matches(s, s.Length - value.Length, value, ignoreCase);
        }

        /// <summary>Whether value is at index in s, ordinally or ignoring case.</summary>
        static bool Matches(string s, int index, string value, bool ignoreCase)
        {
            if (ignoreCase) return Unicode.CompareIgnoreCase(s, index, value, 0, value.Length) == 0;
            for (int i = 0; i < value.Length; i++)
                if (s[index + i] != value[i]) return false;
            return true;
        }

        public static int IndexOf(this string s, char value, int startIndex)
        {
            if ((uint)startIndex > (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual);
            return IndexOf(s, value, startIndex, s.Length - startIndex);
        }

        public static int IndexOf(this string s, char value, int startIndex, int count)
        {
            if ((uint)startIndex > (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual);
            if ((uint)count > (uint)(s.Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            for (int i = startIndex; i < startIndex + count; i++)
                if (s[i] == value) return i;
            return -1;
        }

        /// <summary>The first index of value as comparisonType has it: by culture, the culture's IndexOf (CollationSearch); else by the chars.</summary>
        public static unsafe int IndexOf(this string s, char value, StringComparison comparisonType)
        {
            bool ignoreCase = StaticStringMembers.IgnoresCase(comparisonType);
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
            {
                string? locale = SearchLocale(comparisonType, out bool ascii);
                return CollationSearch.Search(s, 0, s.Length, new string(value, 1), CaseOptions(comparisonType), locale, ascii, null, true);
            }
            for (int i = 0; i < s.Length; i++)
                if (s[i] == value || ignoreCase && Unicode.ToUpper(s[i]) == Unicode.ToUpper(value)) return i;
            return -1;
        }

        public static int IndexOf(this string s, string value) => IndexOf(s, value, 0, s.Length, StringComparison.CurrentCulture);

        public static int IndexOf(this string s, string value, int startIndex) => IndexOf(s, value, startIndex, StringComparison.CurrentCulture);

        public static int IndexOf(this string s, string value, int startIndex, int count) => IndexOf(s, value, startIndex, count, StringComparison.CurrentCulture);

        public static int IndexOf(this string s, string value, StringComparison comparisonType) => IndexOf(s, value, 0, s.Length, comparisonType);

        public static int IndexOf(this string s, string value, int startIndex, StringComparison comparisonType) => IndexOf(s, value, startIndex, s.Length - startIndex, comparisonType);

        /// <summary>
        /// The first index of value within count chars from startIndex, or -1, as .NET's: by culture, the culture's IndexOf
        /// (CompareInfoMembers.IndexOfRange); ordinally, by the chars, an empty value found at startIndex; a comparison that
        /// is none refused before value is checked, as ArgumentNullException where it is null.
        /// </summary>
        public static int IndexOf(this string s, string value, int startIndex, int count, StringComparison comparisonType)
        {
            if (comparisonType < StringComparison.CurrentCulture || comparisonType > StringComparison.OrdinalIgnoreCase)
                throw value == null ? new ArgumentNullException(nameof(value)) : new ArgumentException("The string comparison type passed in is currently not supported.", nameof(comparisonType));
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
            {
                string? locale = SearchLocale(comparisonType, out bool ascii);
                return CompareInfoMembers.IndexOfRange(s, value, startIndex, count, CaseOptions(comparisonType), locale, ascii);
            }
            if ((uint)startIndex > (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual);
            if ((uint)count > (uint)(s.Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            bool ignoreCase = comparisonType == StringComparison.OrdinalIgnoreCase;
            for (int i = startIndex; i <= startIndex + count - value.Length; i++)
                if (Matches(s, i, value, ignoreCase)) return i;
            return -1;
        }

        public static int LastIndexOf(this string s, char value) => s.Length == 0 ? -1 : LastIndexOf(s, value, s.Length - 1, s.Length);

        public static int LastIndexOf(this string s, char value, int startIndex) => LastIndexOf(s, value, startIndex, startIndex + 1);

        /// <summary>The last index of value within count chars ending at startIndex, or -1.</summary>
        public static int LastIndexOf(this string s, char value, int startIndex, int count)
        {
            if (s.Length == 0) return -1;
            if ((uint)startIndex >= (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLess);
            if ((uint)count > (uint)startIndex + 1) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            for (int i = startIndex; i > startIndex - count; i--)
                if (s[i] == value) return i;
            return -1;
        }

        public static int LastIndexOf(this string s, string value) => LastIndexOf(s, value, s.Length - 1, s.Length, StringComparison.CurrentCulture);

        public static int LastIndexOf(this string s, string value, StringComparison comparisonType) => LastIndexOf(s, value, s.Length - 1, s.Length, comparisonType);

        /// <summary>
        /// The last index of value that ends within count chars ending at startIndex, or -1, as .NET's: through CompareInfo's
        /// LastIndexOf (CompareInfoMembers.LastIndexOfRange), the culture's by culture, the invariant one's Ordinal or
        /// OrdinalIgnoreCase otherwise; a comparison that is none refused before value is checked, as ArgumentNullException
        /// where it is null.
        /// </summary>
        public static int LastIndexOf(this string s, string value, int startIndex, int count, StringComparison comparisonType)
        {
            if (comparisonType < StringComparison.CurrentCulture || comparisonType > StringComparison.OrdinalIgnoreCase)
                throw value == null ? new ArgumentNullException(nameof(value)) : new ArgumentException("The string comparison type passed in is currently not supported.", nameof(comparisonType));
            if (value == null) throw new ArgumentNullException(nameof(value));
            bool ascii = true;
            string? locale = comparisonType <= StringComparison.InvariantCultureIgnoreCase ? SearchLocale(comparisonType, out ascii) : null;
            var options = comparisonType == StringComparison.Ordinal ? System.Globalization.CompareOptions.Ordinal
                : comparisonType == StringComparison.OrdinalIgnoreCase ? System.Globalization.CompareOptions.OrdinalIgnoreCase : CaseOptions(comparisonType);
            return CompareInfoMembers.LastIndexOfRange(s, value, startIndex, count, options, locale, ascii);
        }

        public static bool Contains(this string s, string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return IndexOf(s, value, 0, s.Length, StringComparison.Ordinal) >= 0;
        }

        public static bool Contains(this string s, string value, StringComparison comparisonType) => IndexOf(s, value, comparisonType) >= 0;

        public static bool Contains(this string s, char value, StringComparison comparisonType) => IndexOf(s, value, comparisonType) >= 0;

        public static int IndexOfAny(this string s, char[] anyOf) => IndexOfAny(s, anyOf, 0, s.Length);

        public static int IndexOfAny(this string s, char[] anyOf, int startIndex)
        {
            if ((uint)startIndex > (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual);
            return IndexOfAny(s, anyOf, startIndex, s.Length - startIndex);
        }

        public static int IndexOfAny(this string s, char[] anyOf, int startIndex, int count)
        {
            if (anyOf == null) throw new ArgumentNullException(nameof(anyOf));
            if ((uint)startIndex > (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual);
            if ((uint)count > (uint)(s.Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            for (int i = startIndex; i < startIndex + count; i++)
                for (int k = 0; k < anyOf.Length; k++)
                    if (s[i] == anyOf[k]) return i;
            return -1;
        }

        public static int LastIndexOfAny(this string s, char[] anyOf)
        {
            if (anyOf == null) throw new ArgumentNullException(nameof(anyOf));
            for (int i = s.Length - 1; i >= 0; i--)
                for (int k = 0; k < anyOf.Length; k++)
                    if (s[i] == anyOf[k]) return i;
            return -1;
        }

        /// <summary>Every oldValue replaced by newValue, ordinally, left to right; where there is none, the string itself.</summary>
        public static string Replace(this string s, string oldValue, string? newValue) => Replace(s, oldValue, newValue, StringComparison.Ordinal);

        /// <summary>
        /// Every oldValue replaced as comparisonType finds it: by culture, as .NET's ReplaceCore, by the culture's IndexOf
        /// with the matched length (ReplaceByCollation); ordinally, left to right. The comparison is checked first, as .NET's.
        /// </summary>
        public static string Replace(this string s, string oldValue, string? newValue, StringComparison comparisonType)
        {
            bool ignoreCase = StaticStringMembers.IgnoresCase(comparisonType);
            if (oldValue == null) throw new ArgumentNullException(nameof(oldValue));
            if (oldValue.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(oldValue));
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
            {
                string? locale = SearchLocale(comparisonType, out bool ascii);
                return ReplaceByCollation(s, oldValue, newValue, CaseOptions(comparisonType), locale, ascii);
            }
            int found = IndexOf(s, oldValue, 0, s.Length, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
            if (found < 0) return s;
            var builder = new System.Text.StringBuilder();
            int at = 0;
            while (found >= 0)
            {
                builder.Append(s, at, found - at);
                builder.Append(newValue);
                at = found + oldValue.Length;
                found = at > s.Length - oldValue.Length ? -1 : IndexOf(s, oldValue, at, s.Length - at, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
            }
            builder.Append(s, at, s.Length - at);
            var replaced = builder.ToString();
            Object.Free(builder);
            return replaced;
        }

        public static string Insert(this string s, int startIndex, string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)startIndex, (uint)s.Length, nameof(startIndex));
            return Substring(s, 0, startIndex) + value + Substring(s, startIndex);
        }

        public static string Remove(this string s, int startIndex)
        {
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "StartIndex cannot be less than zero.");
            ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, s.Length, nameof(startIndex));
            return Substring(s, 0, startIndex);
        }

        public static string Remove(this string s, int startIndex, int count)
        {
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "StartIndex cannot be less than zero.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be less than zero.");
            ArgumentOutOfRangeException.ThrowIfGreaterThan(count, s.Length - startIndex, nameof(count));
            if (count == 0) return s;
            return Substring(s, 0, startIndex) + Substring(s, startIndex + count);
        }

        // ----- The rest of string's instance members (TO-DO "M6: Binder: String Members": all of them) -----

        /// <summary>The order of the string and another by the culture, the invariant one's collation.</summary>
        public static int CompareTo(this string s, string? strB) => StaticStringMembers.Compare(s, strB, StringComparison.CurrentCulture);

        public static int CompareTo(this string s, object? value)
        {
            if (value == null) return 1;
            if (value is not string other) throw new ArgumentException("Object must be of type String.");
            return CompareTo(s, other);
        }

        public static object Clone(this string s) => s;

        public static string ToString(this string s, IFormatProvider? provider) => s;

        public static TypeCode GetTypeCode(this string s) => TypeCode.String;

        /// <summary>The string's Unicode scalars in order, a lone surrogate as U+FFFD: .NET's StringRuneEnumerator, the core's stand-in for it.</summary>
        public static NativeStringRuneEnumerator EnumerateRunes(this string s) => new NativeStringRuneEnumerator(s);

        /// <summary>A reference to the string's first char, or for an empty string, to where it would be: what fixed pins.</summary>
        public static unsafe ref readonly char GetPinnableReference(this string s) => ref Intrinsics.RefElement<char>(Intrinsics.PointerOfChar(s, 0), 0);

        /// <summary>.NET's CharEnumerator over the string, the core's stand-in for it.</summary>
        public static CharEnumerator GetEnumerator(this string s) => NativeCharEnumerator.Of(new NativeCharEnumerator(s, -1, (char)0));

        public static void CopyTo(this string s, Span<char> destination)
        {
            if (s.Length > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
            for (int i = 0; i < s.Length; i++) destination[i] = s[i];
        }

        public static bool TryCopyTo(this string s, Span<char> destination)
        {
            if (s.Length > destination.Length) return false;
            for (int i = 0; i < s.Length; i++) destination[i] = s[i];
            return true;
        }

        /// <summary>Whether s starts with value by the culture's IsPrefix, the current culture's for none; the string itself always.</summary>
        public static unsafe bool StartsWith(this string s, string value, bool ignoreCase, System.Globalization.CultureInfo? culture)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if ((object)s == (object)value) return true;
            string? locale = SearchLocale(culture, out bool ascii);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return CollationSearch.Affix(s, 0, s.Length, value, options, locale, ascii, null, true);
        }

        /// <summary>Whether s ends with value by the culture's IsSuffix, the current culture's for none; the string itself always.</summary>
        public static unsafe bool EndsWith(this string s, string value, bool ignoreCase, System.Globalization.CultureInfo? culture)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if ((object)s == (object)value) return true;
            string? locale = SearchLocale(culture, out bool ascii);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return CollationSearch.Affix(s, 0, s.Length, value, options, locale, ascii, null, false);
        }

        /// <summary>The hash of the string as comparisonType compares it: ordinally, the platform's string hash; ignoring case, the case-folded one.</summary>
        public static int GetHashCode(this string s, StringComparison comparisonType) => StaticStringMembers.GetHashCode(s, comparisonType);

        public static int LastIndexOf(this string s, string value, int startIndex) => LastIndexOf(s, value, startIndex, startIndex + 1, StringComparison.CurrentCulture);

        public static int LastIndexOf(this string s, string value, int startIndex, int count) => LastIndexOf(s, value, startIndex, count, StringComparison.CurrentCulture);

        public static int LastIndexOf(this string s, string value, int startIndex, StringComparison comparisonType) =>
            LastIndexOf(s, value, startIndex, startIndex + 1, comparisonType);

        public static int LastIndexOfAny(this string s, char[] anyOf, int startIndex) => LastIndexOfAny(s, anyOf, startIndex, startIndex + 1);

        public static int LastIndexOfAny(this string s, char[] anyOf, int startIndex, int count)
        {
            if (anyOf == null) throw new ArgumentNullException(nameof(anyOf));
            if (s.Length == 0) return -1;
            if ((uint)startIndex >= (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLess);
            if (count < 0 || count - 1 > startIndex) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            for (int i = startIndex; i > startIndex - count; i--)
                for (int k = 0; k < anyOf.Length; k++)
                    if (s[i] == anyOf[k]) return i;
            return -1;
        }

        public static string PadLeft(this string s, int totalWidth) => PadLeft(s, totalWidth, ' ');

        public static string PadLeft(this string s, int totalWidth, char paddingChar)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(totalWidth, nameof(totalWidth));
            if (totalWidth <= s.Length) return s;
            return StaticStringMembers.New(paddingChar, totalWidth - s.Length) + s;
        }

        public static string PadRight(this string s, int totalWidth) => PadRight(s, totalWidth, ' ');

        public static string PadRight(this string s, int totalWidth, char paddingChar)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(totalWidth, nameof(totalWidth));
            if (totalWidth <= s.Length) return s;
            return s + StaticStringMembers.New(paddingChar, totalWidth - s.Length);
        }

        /// <summary>Every oldValue replaced as the culture's collation finds it, the current culture's for none (ReplaceByCollation).</summary>
        public static string Replace(this string s, string oldValue, string? newValue, bool ignoreCase, System.Globalization.CultureInfo? culture)
        {
            if (oldValue == null) throw new ArgumentNullException(nameof(oldValue));
            if (oldValue.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(oldValue));
            string? locale = SearchLocale(culture, out bool ascii);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return ReplaceByCollation(s, oldValue, newValue, options, locale, ascii);
        }

        /// <summary>
        /// .NET's ReplaceCore: oldValue searched by the collation (CollationSearch) in what follows the last match, replaced
        /// by newValue where found with a length; a match of no length ends the search; the string itself where none is replaced.
        /// </summary>
        static unsafe string ReplaceByCollation(string s, string oldValue, string? newValue, System.Globalization.CompareOptions options, string? locale, bool ascii)
        {
            System.Text.StringBuilder? builder = null;
            int at = 0;
            while (true)
            {
                int length;
                int found = CollationSearch.Search(s, at, s.Length - at, oldValue, options, locale, ascii, &length, true);
                if (found < 0 || length == 0) break;
                builder ??= new System.Text.StringBuilder();
                builder.Append(s, at, found);
                builder.Append(newValue);
                at += found + length;
            }
            if (builder == null) return s;
            builder.Append(s, at, s.Length - at);
            var replaced = builder.ToString();
            Object.Free(builder);
            return replaced;
        }

        /// <summary>Every line ending .NET recognizes (CR, LF, CR LF, NEL, LS, FF, PS) as Windows' (CR LF).</summary>
        public static string ReplaceLineEndings(this string s) => ReplaceLineEndings(s, "\r\n");

        /// <summary>Every line ending .NET recognizes (CR, LF, CR LF, NEL, LS, FF, PS) as the replacement; the string itself where it has none.</summary>
        public static string ReplaceLineEndings(this string s, string replacementText)
        {
            if (replacementText == null) throw new ArgumentNullException(nameof(replacementText));
            int first = 0;
            while (first < s.Length && !IsLineEnding(s[first])) first++;
            if (first == s.Length) return s;
            var builder = new System.Text.StringBuilder();
            builder.Append(s, 0, first);
            for (int i = first; i < s.Length; i++)
            {
                char c = s[i];
                if (!IsLineEnding(c))
                {
                    builder.Append(c);
                    continue;
                }
                builder.Append(replacementText);
                if (c == '\r' && i + 1 < s.Length && s[i + 1] == '\n') i++;
            }
            var replaced = builder.ToString();
            Object.Free(builder);
            return replaced;
        }

        static bool IsLineEnding(char c) => c == '\r' || c == '\n' || c == 0x85 || c == 0x2028 || c == 0x2029 || c == 0x0C;

        public static char[] ToCharArray(this string s)
        {
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++) chars[i] = s[i];
            return chars;
        }

        public static char[] ToCharArray(this string s, int startIndex, int length)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)startIndex, (uint)s.Length, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, s.Length - length, nameof(startIndex));
            if (length <= 0)
            {
                if (length == 0) return new char[0];
                ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            }
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = s[startIndex + i];
            return chars;
        }

        // ----- Normalization: Windows' own, NormalizeString and IsNormalizedString (TO-DO "M6: Binder: String Members", the user's answer (a)) -----

        public static bool IsNormalized(this string s) => IsNormalized(s, System.Text.NormalizationForm.FormC);

        /// <summary>Whether the string is in the form, as the system has it; ASCII always is.</summary>
        public static bool IsNormalized(this string s, System.Text.NormalizationForm normalizationForm)
        {
            if (IsAscii(s) && IsForm(normalizationForm)) return true;
            CheckNormalization(s, normalizationForm, "source");
            for (int start = 0; start < s.Length; )
            {
                int end = RunEnd(s, start);
                if (end > start && !SystemIsNormalized(Substring(s, start, end - start), normalizationForm)) return false;
                start = end == s.Length ? end : end + NoncharacterWidth(s, end);
            }
            return true;
        }

        public static string Normalize(this string s) => Normalize(s, System.Text.NormalizationForm.FormC);

        /// <summary>The string in the form, as the system makes it; ASCII, the string itself.</summary>
        public static string Normalize(this string s, System.Text.NormalizationForm normalizationForm)
        {
            if (IsAscii(s) && IsForm(normalizationForm)) return s;
            CheckNormalization(s, normalizationForm, "strInput");
            int end = RunEnd(s, 0);
            if (end == s.Length) return SystemNormalized(s, normalizationForm);
            var builder = new System.Text.StringBuilder();
            for (int start = 0; ; )
            {
                if (end > start) builder.Append(SystemNormalized(Substring(s, start, end - start), normalizationForm));
                if (end == s.Length) break;
                int width = NoncharacterWidth(s, end);
                builder.Append(s, end, width);
                start = end + width;
                end = RunEnd(s, start);
            }
            var normalized = builder.ToString();
            Object.Free(builder);
            return normalized;
        }

        /// <summary>
        /// The end of the text from start that holds no noncharacter: Windows refuses noncharacters, which .NET keeps, and
        /// since they neither decompose nor compose, the text between them is normalized alone.
        /// </summary>
        static int RunEnd(string s, int start)
        {
            int i = start;
            while (i < s.Length && NoncharacterWidth(s, i) == 0) i++;
            return i;
        }

        /// <summary>The chars of the noncharacter at an index (U+FDD0 to U+FDEF, and the last two of each plane), or 0.</summary>
        static int NoncharacterWidth(string s, int i)
        {
            int c = s[i];
            if (c >= 0xD800 && c <= 0xDBFF && i + 1 < s.Length && s[i + 1] >= 0xDC00 && s[i + 1] <= 0xDFFF)
                return ((((c - 0xD800) << 10) + (s[i + 1] - 0xDC00) + 0x10000) & 0xFFFE) == 0xFFFE ? 2 : 0;
            return c >= 0xFDD0 && c <= 0xFDEF || (c & 0xFFFE) == 0xFFFE ? 1 : 0;
        }

#if UNIX
        static unsafe nint IcuNormalizer(System.Text.NormalizationForm form)
        {
            int status = 0;
            nint norm = (int)form switch
            {
                1 => Icu.unorm2_getNFCInstance(&status),
                2 => Icu.unorm2_getNFDInstance(&status),
                5 => Icu.unorm2_getNFKCInstance(&status),
                6 => Icu.unorm2_getNFKDInstance(&status),
                _ => throw new ArgumentException("Invalid normalization form.", nameof(form)),
            };
            if (status > 0 || norm == 0) throw new InvalidOperationException("ICU normalizer initialization failed (" + status + ").");
            return norm;
        }

        static unsafe bool SystemIsNormalized(string s, System.Text.NormalizationForm form)
        {
            nint norm = IcuNormalizer(form);
            int status = 0;
            fixed (char* chars = s)
            {
                sbyte ok = Icu.unorm2_isNormalized(norm, chars, s.Length, &status);
                if (status > 0) throw new ArgumentException("String contains invalid Unicode code points.", "strInput");
                return ok != 0;
            }
        }

        static unsafe string SystemNormalized(string s, System.Text.NormalizationForm form)
        {
            nint norm = IcuNormalizer(form);
            int capacity = s.Length + 16;
            while (true)
            {
                var result = new char[capacity];
                int status = 0;
                int length;
                fixed (char* chars = s)
                fixed (char* output = result)
                    length = Icu.unorm2_normalize(norm, chars, s.Length, output, capacity, &status);
                if (status <= 0) return Intrinsics.StringOf(result, 0, length);
                if (status == 15) // U_BUFFER_OVERFLOW_ERROR
                {
                    capacity = length > capacity ? length : capacity * 2;
                    continue;
                }
                throw new ArgumentException("String contains invalid Unicode code points.", "strInput");
            }
        }
#else
        static unsafe bool SystemIsNormalized(string s, System.Text.NormalizationForm form)
        {
            var source = Kernel32.Text(s);
            fixed (char* chars = source) return Kernel32.IsNormalizedString((int)form, chars, s.Length) != 0;
        }

        static unsafe string SystemNormalized(string s, System.Text.NormalizationForm form)
        {
            var source = Kernel32.Text(s);
            int capacity;
            fixed (char* chars = source) capacity = Kernel32.NormalizeString((int)form, chars, s.Length, null, 0);
            while (true)
            {
                var result = new char[capacity];
                int length;
                fixed (char* chars = source)
                {
                    fixed (char* output = result) length = Kernel32.NormalizeString((int)form, chars, s.Length, output, capacity);
                }
                if (length > 0) return Intrinsics.StringOf(result, 0, length);
                // A buffer too small: the system's estimate of the size, negated (ERROR_INSUFFICIENT_BUFFER).
                if (length == 0 || Kernel32.GetLastError() != 122) throw new ArgumentException("String contains invalid Unicode code points.", "strInput");
                capacity = -length > capacity ? -length : capacity * 2;
            }
        }
#endif

        static bool IsAscii(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] > 0x7F) return false;
            return true;
        }

        static bool IsForm(System.Text.NormalizationForm form) =>
            form is System.Text.NormalizationForm.FormC or System.Text.NormalizationForm.FormD or System.Text.NormalizationForm.FormKC or System.Text.NormalizationForm.FormKD;

        /// <summary>.NET's checks before normalizing: the form, then no lone surrogate and no U+FFFE.</summary>
        static void CheckNormalization(string s, System.Text.NormalizationForm form, string paramName)
        {
            if (!IsForm(form)) throw new ArgumentException("Invalid or unsupported normalization form.", "normalizationForm");
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= 0xD800 && c <= 0xDBFF && i + 1 < s.Length && s[i + 1] >= 0xDC00 && s[i + 1] <= 0xDFFF)
                {
                    i++;
                    continue;
                }
                if (c >= 0xD800 && c <= 0xDFFF || c == 0xFFFE) throw new ArgumentException("String contains invalid Unicode code points.", paramName);
            }
        }

        // ----- Trim (char.IsWhiteSpace, or the chars given) -----

        public static string Trim(this string s) => Trimmed(s, null, true, true);
        public static string Trim(this string s, char trimChar) => Trimmed(s, new[] { trimChar }, true, true);
        public static string Trim(this string s, params char[]? trimChars) => Trimmed(s, trimChars, true, true);
        public static string TrimStart(this string s) => Trimmed(s, null, true, false);
        public static string TrimStart(this string s, char trimChar) => Trimmed(s, new[] { trimChar }, true, false);
        public static string TrimStart(this string s, params char[]? trimChars) => Trimmed(s, trimChars, true, false);
        public static string TrimEnd(this string s) => Trimmed(s, null, false, true);
        public static string TrimEnd(this string s, char trimChar) => Trimmed(s, new[] { trimChar }, false, true);
        public static string TrimEnd(this string s, params char[]? trimChars) => Trimmed(s, trimChars, false, true);

        /// <summary>s without the chars (white space when none are given) at its start, its end or both; s itself when nothing goes.</summary>
        static string Trimmed(string s, char[]? chars, bool start, bool end)
        {
            int first = 0, last = s.Length;
            if (start) while (first < last && Trims(s[first], chars)) first++;
            if (end) while (last > first && Trims(s[last - 1], chars)) last--;
            return first == 0 && last == s.Length ? s : s.Substring(first, last - first);
        }

        static bool Trims(char c, char[]? chars)
        {
            if (chars == null || chars.Length == 0) return StaticCharMembers.IsWhiteSpace(c);
            foreach (var t in chars)
                if (t == c) return true;
            return false;
        }

        // ----- Split, as .NET splits (String.Manipulation.cs) -----

        public static string[] Split(this string s, char separator, StringSplitOptions options) => SplitChars(s, new[] { separator }, int.MaxValue, options);
        public static string[] Split(this string s, char separator, int count, StringSplitOptions options) => SplitChars(s, new[] { separator }, count, options);
        public static string[] Split(this string s, params char[]? separator) => SplitChars(s, separator, int.MaxValue, StringSplitOptions.None);
        public static string[] Split(this string s, params ReadOnlySpan<char> separator) => SplitChars(s, separator.ToArray(), int.MaxValue, StringSplitOptions.None);
        public static string[] Split(this string s, char[]? separator, int count) => SplitChars(s, separator, count, StringSplitOptions.None);
        public static string[] Split(this string s, char[]? separator, StringSplitOptions options) => SplitChars(s, separator, int.MaxValue, options);
        public static string[] Split(this string s, char[]? separator, int count, StringSplitOptions options) => SplitChars(s, separator, count, options);
        public static string[] Split(this string s, string? separator, StringSplitOptions options) => SplitStrings(s, separator ?? "", null, int.MaxValue, options);
        public static string[] Split(this string s, string? separator, int count, StringSplitOptions options) => SplitStrings(s, separator ?? "", null, count, options);
        public static string[] Split(this string s, string[]? separator, StringSplitOptions options) => SplitStrings(s, null, separator, int.MaxValue, options);
        public static string[] Split(this string s, string[]? separator, int count, StringSplitOptions options) => SplitStrings(s, null, separator, count, options);

        static void CheckSplit(int count, StringSplitOptions options)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be less than zero.");
            if ((options & ~(StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) != 0)
                throw new ArgumentException("Value of flags is invalid.", nameof(options));
        }

        /// <summary>Split at any of the chars; at white space when there are none.</summary>
        static string[] SplitChars(string s, char[]? separators, int count, StringSplitOptions options)
        {
            CheckSplit(count, options);
            if (count <= 1 || s.Length == 0) return Sole(s, options, count);
            // White space splitting needs no trimming when every piece is kept.
            if ((separators == null || separators.Length == 0) && count > s.Length) options &= ~StringSplitOptions.TrimEntries;
            var starts = new System.Collections.Generic.List<int>();
            for (int i = 0; i < s.Length; i++)
                if (Trims(s[i], separators)) starts.Add(i);
            string[] pieces;
            if (starts.Count == 0) pieces = Sole(s, options, 1);
            else
            {
                var lengths = new int[starts.Count];
                for (int i = 0; i < lengths.Length; i++) lengths[i] = 1;
                pieces = Pieces(s, starts, lengths, count, options);
            }
            Object.Free(starts);
            return pieces;
        }

        /// <summary>Split at one string, or at any of several (the first that matches, in their order); at white space when there are none.</summary>
        static string[] SplitStrings(string s, string? separator, string[]? separators, int count, StringSplitOptions options)
        {
            CheckSplit(count, options);
            if (separator == null && (separators == null || separators.Length == 0)) return SplitChars(s, null, count, options);
            if (count <= 1 || s.Length == 0) return Sole(s, options, count);
            if (separator != null && separator.Length == 0) return Sole(s, options, 1);
            var starts = new System.Collections.Generic.List<int>();
            var lengths = new System.Collections.Generic.List<int>();
            for (int i = 0; i < s.Length; i++)
            {
                if (separator != null)
                {
                    if (At(s, i, separator))
                    {
                        starts.Add(i);
                        lengths.Add(separator.Length);
                        i += separator.Length - 1;
                    }
                    continue;
                }
                for (int k = 0; k < separators!.Length; k++)
                {
                    var candidate = separators[k];
                    if (string.IsNullOrEmpty(candidate) || !At(s, i, candidate)) continue;
                    starts.Add(i);
                    lengths.Add(candidate.Length);
                    i += candidate.Length - 1;
                    break;
                }
            }
            var pieces = starts.Count == 0 ? Sole(s, options, count) : Pieces(s, starts, lengths.ToArray(), count, options);
            Object.Free(starts);
            Object.Free(lengths);
            return pieces;
        }

        /// <summary>Whether a separator's chars are in s at i.</summary>
        static bool At(string s, int i, string separator)
        {
            if (separator.Length > s.Length - i) return false;
            for (int k = 0; k < separator.Length; k++)
                if (s[i + k] != separator[k]) return false;
            return true;
        }

        /// <summary>The string as the one piece, trimmed and dropped as the options say; none for a count of 0.</summary>
        static string[] Sole(string s, StringSplitOptions options, int count)
        {
            if (count != 0)
            {
                var candidate = (options & StringSplitOptions.TrimEntries) != 0 ? s.Trim() : s;
                if ((options & StringSplitOptions.RemoveEmptyEntries) == 0 || candidate.Length != 0) return new[] { candidate };
            }
            return new string[0];
        }

        /// <summary>The pieces between the separators, at most count, the last holding the rest (.NET's SplitWithPostProcessing).</summary>
        static string[] Pieces(string s, System.Collections.Generic.List<int> starts, int[] lengths, int count, StringSplitOptions options)
        {
            bool trim = (options & StringSplitOptions.TrimEntries) != 0, remove = (options & StringSplitOptions.RemoveEmptyEntries) != 0;
            int found = starts.Count;
            var pieces = new string[found < count ? found + 1 : count];
            int current = 0, kept = 0;
            for (int i = 0; i < found; i++)
            {
                var piece = s.Substring(current, starts[i] - current);
                if (trim) piece = piece.Trim();
                if (piece.Length != 0 || !remove) pieces[kept++] = piece;
                current = starts[i] + lengths[i];
                if (kept == count - 1)
                {
                    // The rest is the last piece; with RemoveEmptyEntries, after the empty pieces at its start.
                    if (remove)
                        while (++i < found)
                        {
                            var next = s.Substring(current, starts[i] - current);
                            if (trim) next = next.Trim();
                            if (next.Length != 0) break;
                            current = starts[i] + lengths[i];
                        }
                    break;
                }
            }
            var last = s.Substring(current);
            if (trim) last = last.Trim();
            if (last.Length != 0 || !remove) pieces[kept++] = last;
            if (kept == pieces.Length) return pieces;
            var exact = new string[kept];
            for (int i = 0; i < kept; i++) exact[i] = pieces[i];
            return exact;
        }
    }

    /// <summary>The static members and constructors of string.</summary>
    static class StaticStringMembers
    {
        public static bool IsNullOrEmpty(string? value) => value == null || value.Length == 0;

        public static bool IsNullOrWhiteSpace(string? value)
        {
            if (value == null) return true;
            for (int i = 0; i < value.Length; i++)
                if (!StaticCharMembers.IsWhiteSpace(value[i])) return false;
            return true;
        }

        /// <summary>Ordinal equality of two strings or nulls.</summary>
        public static bool Equals(string? a, string? b) => a == b;

        /// <summary>Equality of two strings or nulls as comparisonType has it (string's Equals): by culture, Compare finding them equal.</summary>
        public static bool Equals(string? a, string? b, StringComparison comparisonType)
        {
            bool ignoreCase = IgnoresCase(comparisonType);
            if ((object?)a == b) return true;
            if (a == null || b == null) return false;
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase) return Compare(a, b, comparisonType) == 0;
            if (a.Length != b.Length) return false;
            return ignoreCase ? Unicode.CompareIgnoreCase(a, 0, b, 0, a.Length) == 0 : a == b;
        }

        /// <summary>
        /// Whether a comparison ignores case, with .NET's exception for a comparison that is none: Ordinal does not,
        /// OrdinalIgnoreCase does, and so do CurrentCultureIgnoreCase and InvariantCultureIgnoreCase, which the callers
        /// compare by the culture's collation (Collation, CollationSearch).
        /// </summary>
        internal static bool IgnoresCase(StringComparison comparisonType)
        {
            if (comparisonType < StringComparison.CurrentCulture || comparisonType > StringComparison.OrdinalIgnoreCase)
                throw new ArgumentException("The string comparison type passed in is currently not supported.", nameof(comparisonType));
            return comparisonType is StringComparison.CurrentCultureIgnoreCase or StringComparison.InvariantCultureIgnoreCase or StringComparison.OrdinalIgnoreCase;
        }

        // string.Format: composite formatting with the invariant culture, the only one there is (NativeCore.Formatting).
        public static string Format(string format, object? arg0) => Formatting.Composite(format, new object?[] { arg0 });
        public static string Format(string format, object? arg0, object? arg1) => Formatting.Composite(format, new object?[] { arg0, arg1 });
        public static string Format(string format, object? arg0, object? arg1, object? arg2) =>
            Formatting.Composite(format, new object?[] { arg0, arg1, arg2 });
        public static string Format(string format, params object?[] args) => Formatting.Composite(format, args);
        public static string Format(System.IFormatProvider? provider, string format, object? arg0) => Formatting.Composite(provider, format, new object?[] { arg0 });
        public static string Format(System.IFormatProvider? provider, string format, object? arg0, object? arg1) =>
            Formatting.Composite(provider, format, new object?[] { arg0, arg1 });
        public static string Format(System.IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) =>
            Formatting.Composite(provider, format, new object?[] { arg0, arg1, arg2 });
        public static string Format(System.IFormatProvider? provider, string format, params object?[] args) => Formatting.Composite(provider, format, args);
        public static string Format(string format, params ReadOnlySpan<object?> args) => Formatting.Composite(format, args.ToArray());
        public static string Format(System.IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => Formatting.Composite(provider, format, args.ToArray());

        // string.Create of a handler the program made itself (TO-DO "Native C#: The Surface Report's Rest"): its text, and the
        // handler cleared, as .NET's; the provider and the buffer change nothing, the handler having written its parts.
        public static string Create(System.IFormatProvider? provider, ref NativeDefaultInterpolatedStringHandler handler) => handler.Take();

        public static string Create(System.IFormatProvider? provider, Span<char> initialBuffer, ref NativeDefaultInterpolatedStringHandler handler) => handler.Take();

        /// <summary>
        /// string.Create of .NET's SpanAction, which C# binds where the program passes one it holds (a lambda of the core's
        /// spans is the core's NativeCoreSpanAction): the chars made in an array, given to the action as a span, then copied
        /// into the string, with .NET's checks.
        /// </summary>
        public static string Create<TState>(int length, TState state, System.Buffers.SpanAction<char, TState> action) where TState : allows ref struct
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (length <= 0)
            {
                if (length == 0) return "";
                throw new ArgumentOutOfRangeException(nameof(length));
            }
            var chars = new char[length];
            action(new Span<char>(chars), state);
            return Intrinsics.StringOf(chars, 0, length);
        }

        public static string New(char[]? value) => value == null ? "" : Intrinsics.StringOf(value, 0, value.Length);

        public static string New(char[] value, int startIndex, int length)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "StartIndex cannot be less than zero.");
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be less than zero.");
            if (startIndex > value.Length - length) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            return Intrinsics.StringOf(value, startIndex, length);
        }

        public static string New(char c, int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be less than zero.");
            var chars = new char[count];
            for (int i = 0; i < count; i++) chars[i] = c;
            return Intrinsics.StringOf(chars, 0, count);
        }
        // ----- Join, Concat, CompareOrdinal and a span's hash (TO-DO "M6: Binder: String Members") -----

        public static string Join(string? separator, params string?[] value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return Joined(separator, value, 0, value.Length);
        }

        public static string Join(string? separator, string?[] value, int startIndex, int count)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, value.Length - count, nameof(startIndex));
            return Joined(separator, value, startIndex, count);
        }

        public static string Join(string? separator, params ReadOnlySpan<string?> value) => Joined(separator, value.ToArray(), 0, value.Length);

        public static string Join(string? separator, params object?[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            return Joined(separator, Texts(values), 0, values.Length);
        }

        public static string Join(string? separator, params ReadOnlySpan<object?> values) => Join(separator, values.ToArray());

        /// <summary>The sequence's strings joined; the builder freed also where the sequence throws (TO-DO "Native C#: LINQ's Terminal Operators Freed When a Selector Throws").</summary>
        public static string Join(string? separator, System.Collections.Generic.IEnumerable<string?> values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            var builder = new System.Text.StringBuilder();
            try
            {
                bool first = true;
                foreach (var value in values)
                {
                    if (!first) builder.Append(separator);
                    builder.Append(value);
                    first = false;
                }
                return builder.ToString();
            }
            finally
            {
                Object.Free(builder);
            }
        }

        /// <summary>The sequence's values' texts joined; the builder freed also where the sequence or a value's ToString throws.</summary>
        public static string Join<T>(string? separator, System.Collections.Generic.IEnumerable<T> values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            var builder = new System.Text.StringBuilder();
            try
            {
                bool first = true;
                foreach (var value in values)
                {
                    if (!first) builder.Append(separator);
                    if (value != null) builder.Append(value.ToString());
                    first = false;
                }
                return builder.ToString();
            }
            finally
            {
                Object.Free(builder);
            }
        }

        public static string Join(char separator, params string?[] value) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), value);

        public static string Join(char separator, string?[] value, int startIndex, int count) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), value, startIndex, count);

        public static string Join(char separator, params ReadOnlySpan<string?> value) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), value);

        public static string Join(char separator, params object?[] values) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), values);

        public static string Join(char separator, params ReadOnlySpan<object?> values) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), values);

        public static string Join<T>(char separator, System.Collections.Generic.IEnumerable<T> values) => Join(Intrinsics.StringOf(new[] { separator }, 0, 1), values);

        /// <summary>count strings from startIndex with the separator between them; a null string is empty.</summary>
        static string Joined(string? separator, string?[] value, int startIndex, int count)
        {
            if (count == 0) return "";
            var builder = new System.Text.StringBuilder();
            for (int i = startIndex; i < startIndex + count; i++)
            {
                if (i > startIndex) builder.Append(separator);
                builder.Append(value[i]);
            }
            return Built(builder);
        }

        /// <summary>The objects' texts, a null object's empty, as Join and Concat write them.</summary>
        static string?[] Texts(object?[] values)
        {
            var texts = new string?[values.Length];
            for (int i = 0; i < values.Length; i++) texts[i] = values[i]?.ToString();
            return texts;
        }

        /// <summary>The builder's text, the builder freed.</summary>
        static string Built(System.Text.StringBuilder builder)
        {
            var text = builder.ToString();
            Object.Free(builder);
            return text;
        }

        public static string Concat(string? str0, string? str1) => (str0 ?? "") + (str1 ?? "");

        public static string Concat(string? str0, string? str1, string? str2) => (str0 ?? "") + (str1 ?? "") + (str2 ?? "");

        public static string Concat(string? str0, string? str1, string? str2, string? str3) => (str0 ?? "") + (str1 ?? "") + (str2 ?? "") + (str3 ?? "");

        public static string Concat(params string?[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            return Joined(null, values, 0, values.Length);
        }

        public static string Concat(params ReadOnlySpan<string?> values) => Joined(null, values.ToArray(), 0, values.Length);

        public static string Concat(object? arg0) => arg0?.ToString() ?? "";

        public static string Concat(object? arg0, object? arg1) => Concat(arg0?.ToString(), arg1?.ToString());

        public static string Concat(object? arg0, object? arg1, object? arg2) => Concat(arg0?.ToString(), arg1?.ToString(), arg2?.ToString());

        public static string Concat(params object?[] args)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            return Joined(null, Texts(args), 0, args.Length);
        }

        public static string Concat(System.Collections.Generic.IEnumerable<string?> values) => Join(null, values);

        public static string Concat<T>(System.Collections.Generic.IEnumerable<T> values) => Join(null, values);

        public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1) => str0.ToString() + str1.ToString();

        public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2) => str0.ToString() + str1.ToString() + str2.ToString();

        public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2, ReadOnlySpan<char> str3) =>
            str0.ToString() + str1.ToString() + str2.ToString() + str3.ToString();

        /// <summary>
        /// The ordinal order of two strings or nulls, as .NET gives it: the difference of the first chars that differ, else
        /// of the lengths; a null before any string; an empty string's first char is zero.
        /// </summary>
        public static int CompareOrdinal(string? strA, string? strB)
        {
            if ((object?)strA == strB) return 0;
            if (strA == null) return -1;
            if (strB == null) return 1;
            // .NET compares the first chars first, an empty string's being its terminating zero ("" before "a" by 97).
            int firstA = strA.Length == 0 ? 0 : strA[0], firstB = strB.Length == 0 ? 0 : strB[0];
            if (firstA != firstB) return firstA - firstB;
            int length = strA.Length < strB.Length ? strA.Length : strB.Length;
            for (int i = 0; i < length; i++)
                if (strA[i] != strB[i]) return strA[i] - strB[i];
            return strA.Length - strB.Length;
        }

        /// <summary>The ordinal order of at most length chars of each string from its index, as .NET gives it.</summary>
        public static int CompareOrdinal(string? strA, int indexA, string? strB, int indexB, int length)
        {
            if (strA == null || strB == null)
            {
                if ((object?)strA == strB) return 0;
                return strA == null ? -1 : 1;
            }
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Count cannot be less than zero.");
            if (indexA < 0 || indexB < 0) throw new ArgumentOutOfRangeException(indexA < 0 ? nameof(indexA) : nameof(indexB), "Index was out of range. Must be non-negative and less than the size of the collection.");
            int lengthA = strA.Length - indexA < length ? strA.Length - indexA : length;
            int lengthB = strB.Length - indexB < length ? strB.Length - indexB : length;
            if (lengthA < 0 || lengthB < 0) throw new ArgumentOutOfRangeException(lengthA < 0 ? nameof(indexA) : nameof(indexB), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (length == 0 || (object)strA == strB && indexA == indexB) return 0;
            int common = lengthA < lengthB ? lengthA : lengthB;
            for (int i = 0; i < common; i++)
                if (strA[indexA + i] != strB[indexB + i]) return strA[indexA + i] - strB[indexB + i];
            return lengthA - lengthB;
        }

        /// <summary>
        /// A span's chars hashed as the equal string's GetHashCode hashes them (the C# frontend's value method, NativeCore.cs's
        /// ValueMethod): four chars at a time as a 64-bit word, multiplied and rotated, the last zero to three chars in a word of
        /// their own, the length in the seed, the halves folded (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at
        /// Speed"). The seed is FNV-1a's 64-bit offset basis, the multiplier 2^64 over the golden ratio.
        /// </summary>
        public static int GetHashCode(ReadOnlySpan<char> value)
        {
            const ulong Seed = 0xCBF29CE484222325;
            const ulong Multiplier = 0x9E3779B97F4A7C15;
            int n = value.Length;
            ulong h = Seed ^ (ulong)n;
            int i = 0;
            for (; i < n - 3; i += 4)
            {
                ulong word = value[i] | (ulong)value[i + 1] << 16 | (ulong)value[i + 2] << 32 | (ulong)value[i + 3] << 48;
                h = unchecked((h ^ word) * Multiplier);
                h = h << 31 | h >> 33;
            }
            ulong last = 0;
            for (int shift = 0; i < n; i++, shift += 16) last |= (ulong)value[i] << shift;
            h = unchecked((h ^ last) * Multiplier);
            return unchecked((int)(h ^ h >> 32));
        }

        // ----- The rest of string's static members and constructors (TO-DO "M6: Binder: String Members": all of them) -----

        // ----- Ordering: by culture, the culture's collation, the current culture's where none is given (NativeCore.Collation;
        // TO-DO "Native C#: Cultures") -----

        /// <summary>The locale of a comparison by culture (Collation's): the current culture's, or the invariant culture's root (null).</summary>
        static string? SortLocale(StringComparison comparisonType) =>
            comparisonType == StringComparison.CurrentCulture || comparisonType == StringComparison.CurrentCultureIgnoreCase ? Cultures.CurrentSortLocale : null;

        /// <summary>The locale of a culture's collation, the current culture's for none, as .NET's string.Compare takes it.</summary>
        static string? SortLocale(System.Globalization.CultureInfo? culture) => culture == null ? Cultures.CurrentSortLocale : NativeCultureInfo.Of(culture).Compare.Locale;

        public static int Compare(string? strA, string? strB) => Compare(strA, strB, StringComparison.CurrentCulture);

        public static int Compare(string? strA, string? strB, bool ignoreCase) =>
            Compare(strA, strB, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);

        /// <summary>The order of two strings or nulls as comparisonType has it: by the collation for a culture, else by their chars.</summary>
        public static int Compare(string? strA, string? strB, StringComparison comparisonType)
        {
            bool ignoreCase = IgnoresCase(comparisonType);
            if ((object?)strA == strB) return 0;
            if (strA == null) return -1;
            if (strB == null) return 1;
            if (comparisonType == StringComparison.Ordinal) return CompareOrdinal(strA, strB);
            if (comparisonType == StringComparison.OrdinalIgnoreCase) return Collation.OrdinalIgnoringCase(strA, 0, strA.Length, strB, 0, strB.Length);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return Collation.Compare(strA, 0, strA.Length, strB, 0, strB.Length, options, SortLocale(comparisonType));
        }

        public static int Compare(string? strA, string? strB, bool ignoreCase, System.Globalization.CultureInfo? culture) =>
            Compare(strA, strB, culture, ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None);

        /// <summary>The order of two strings or nulls under options, by the culture's collation, the current culture's for none.</summary>
        public static int Compare(string? strA, string? strB, System.Globalization.CultureInfo? culture, System.Globalization.CompareOptions options)
        {
            if (strA == null) return strB == null ? 0 : -1;
            if (strB == null) return 1;
            return Collation.Compare(strA, 0, strA.Length, strB, 0, strB.Length, options, SortLocale(culture));
        }

        public static int Compare(string? strA, int indexA, string? strB, int indexB, int length) => Compare(strA, indexA, strB, indexB, length, false);

        public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, bool ignoreCase) =>
            Compare(strA, indexA, strB, indexB, length, null, ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None);

        public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, bool ignoreCase, System.Globalization.CultureInfo? culture) =>
            Compare(strA, indexA, strB, indexB, length, culture, ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None);

        /// <summary>
        /// The order of at most length chars of each string from its index under options, with the checks of .NET's
        /// CompareInfo.Compare of ranges: a range outside its string, or one of a null string, fails.
        /// </summary>
        public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, System.Globalization.CultureInfo? culture, System.Globalization.CompareOptions options)
        {
            int lengthA = strA != null && strA.Length - indexA < length ? strA.Length - indexA : length;
            int lengthB = strB != null && strB.Length - indexB < length ? strB.Length - indexB : length;
            if (!InString(strA, indexA, lengthA) || !InString(strB, indexB, lengthB))
            {
                ArgumentOutOfRangeException.ThrowIfNegative(lengthA, "length1");
                ArgumentOutOfRangeException.ThrowIfNegative(lengthB, "length2");
                ArgumentOutOfRangeException.ThrowIfNegative(indexA, "offset1");
                ArgumentOutOfRangeException.ThrowIfNegative(indexB, "offset2");
                throw new ArgumentOutOfRangeException(InString(strA, indexA, lengthA) ? "string2" : "string1", "Offset and length must refer to a position in the string.");
            }
            if (strA == null) return strB == null ? 0 : -1;
            if (strB == null) return 1;
            return Collation.Compare(strA, indexA, lengthA, strB, indexB, lengthB, options, SortLocale(culture));
        }

        /// <summary>Whether a range is in a string, a null string's only range the empty one at 0.</summary>
        static bool InString(string? s, int index, int length) =>
            s == null ? index == 0 && length == 0 : (uint)index <= (uint)s.Length && (uint)length <= (uint)(s.Length - index);

        /// <summary>The order of at most length chars of each string from its index as comparisonType has it, with .NET's checks.</summary>
        public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, StringComparison comparisonType)
        {
            bool ignoreCase = IgnoresCase(comparisonType);
            if (strA == null || strB == null)
            {
                if ((object?)strA == strB) return 0;
                return strA == null ? -1 : 1;
            }
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            const string outside = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
            if (indexA < 0 || indexB < 0) throw new ArgumentOutOfRangeException(indexA < 0 ? nameof(indexA) : nameof(indexB), outside);
            if (strA.Length - indexA < 0 || strB.Length - indexB < 0) throw new ArgumentOutOfRangeException(strA.Length - indexA < 0 ? nameof(indexA) : nameof(indexB), outside);
            if (length == 0 || (object)strA == strB && indexA == indexB) return 0;
            int lengthA = strA.Length - indexA < length ? strA.Length - indexA : length;
            int lengthB = strB.Length - indexB < length ? strB.Length - indexB : length;
            if (comparisonType == StringComparison.Ordinal) return Collation.Compare(strA, indexA, lengthA, strB, indexB, lengthB, System.Globalization.CompareOptions.Ordinal);
            if (comparisonType == StringComparison.OrdinalIgnoreCase) return Collation.OrdinalIgnoringCase(strA, indexA, lengthA, strB, indexB, lengthB);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return Collation.Compare(strA, indexA, lengthA, strB, indexB, lengthB, options, SortLocale(comparisonType));
        }

        public static string New(ReadOnlySpan<char> value) => value.Length == 0 ? "" : value.ToString();

        /// <summary>The string of the chars at a pointer, up to the first zero; empty for null.</summary>
        public static unsafe string New(char* value)
        {
            if (value == null) return "";
            int length = 0;
            while (value[length] != '\0') length++;
            return Chars(value, 0, length);
        }

        public static unsafe string New(char* value, int startIndex, int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            if (length == 0) return "";
            if (value == null) throw new ArgumentOutOfRangeException("ptr", "Pointer startIndex and length do not refer to a valid string.");
            return Chars(value, startIndex, length);
        }

        static unsafe string Chars(char* value, int startIndex, int length)
        {
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = value[startIndex + i];
            return Intrinsics.StringOf(chars, 0, length);
        }

        /// <summary>The string of the bytes at a pointer, up to the first zero, in the ANSI code page, as .NET reads it on Windows; empty for null.</summary>
        public static unsafe string New(sbyte* value)
        {
            if (value == null) return "";
            int length = 0;
            while (value[length] != 0) length++;
            return Ansi(value, 0, length);
        }

        public static unsafe string New(sbyte* value, int startIndex, int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            if (value == null)
            {
                if (length == 0) return "";
                throw new ArgumentNullException(nameof(value));
            }
            return Ansi(value, startIndex, length);
        }

        /// <summary>The string of the bytes in an encoding, or without one, in the ANSI code page.</summary>
        public static unsafe string New(sbyte* value, int startIndex, int length, System.Text.Encoding? enc)
        {
            if (enc == null) return New(value, startIndex, length);
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            if (value == null)
            {
                if (length == 0) return "";
                throw new ArgumentNullException(nameof(value));
            }
            return enc.GetString(Bytes(value, startIndex, length), 0, length);
        }

        static unsafe byte[] Bytes(sbyte* value, int startIndex, int length)
        {
            var bytes = new byte[length];
            for (int i = 0; i < length; i++) bytes[i] = (byte)value[startIndex + i];
            return bytes;
        }

        /// <summary>The bytes in the system's ANSI code page, precomposed, as .NET decodes them on Windows (kernel32's MultiByteToWideChar).</summary>
        static unsafe string Ansi(sbyte* value, int startIndex, int length)
        {
            if (length == 0) return "";
#if UNIX
            return System.Text.Encoding.UTF8.GetString((byte*)value + startIndex, length);
#else
            var bytes = Bytes(value, startIndex, length);
            int count;
            fixed (byte* start = bytes) count = Kernel32.MultiByteToWideChar(0, 1, start, length, null, 0);
            if (count == 0) throw new ArgumentException("The ANSI string passed in could not be converted from the default ANSI code page to Unicode.");
            var chars = new char[count];
            fixed (byte* start = bytes)
            {
                fixed (char* output = chars) count = Kernel32.MultiByteToWideChar(0, 1, start, length, output, count);
            }
            return Intrinsics.StringOf(chars, 0, count);
#endif
        }

        /// <summary>A new string of str's chars, never str itself.</summary>
        public static string Copy(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            var chars = new char[str.Length];
            for (int i = 0; i < str.Length; i++) chars[i] = str[i];
            return Intrinsics.StringOf(chars, 0, chars.Length);
        }

        public static string Concat(params ReadOnlySpan<object?> args) => Concat(args.ToArray());

        /// <summary>
        /// A span's hash as comparisonType compares it: by culture, the collation's (Collation.Hash, CompareInfo's), so that
        /// what Equals finds equal hashes alike; ordinally, the equal string's hash; ignoring case, that of its code points in
        /// upper case, as Unicode.CompareIgnoreCase compares them.
        /// </summary>
        public static int GetHashCode(ReadOnlySpan<char> value, StringComparison comparisonType)
        {
            bool ignoreCase = IgnoresCase(comparisonType);
            if (comparisonType <= StringComparison.InvariantCultureIgnoreCase)
                return Collation.Hash(new string(value), ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None, SortLocale(comparisonType));
            if (!ignoreCase) return GetHashCode(value);
            int hash = unchecked((int)2166136261);
            for (int i = 0; i < value.Length; i++)
            {
                int c = value[i];
                if (c >= 0xD800 && c <= 0xDBFF && i + 1 < value.Length && value[i + 1] >= 0xDC00 && value[i + 1] <= 0xDFFF)
                    c = ((c - 0xD800) << 10) + (value[++i] - 0xDC00) + 0x10000;
                hash = (hash ^ Unicode.ToUpperOrdinal(c)) * 16777619;
            }
            return hash;
        }

        // The strings Intern has pooled: the first of each value. A literal is not pooled until it is interned, unlike in
        // .NET, which pools every literal of an assembly. The pool is made outside any region (Lasting), so that a region's
        // end does not take it and the strings interned before it with it (TO-DO "Native C#: Array.Empty's Array Outside
        // Any Region").
        static System.Collections.Generic.Dictionary<string, string>? _interned;

        /// <summary>The pooled string of str's value, str itself if it is the first.</summary>
        public static string Intern(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            if (_interned == null)
            {
                long outside = Lasting.Begin();
                _interned = new System.Collections.Generic.Dictionary<string, string>();
                Lasting.End(outside);
            }
            if (_interned.TryGetValue(str, out var interned)) return interned;
            _interned.Add(str, str);
            return str;
        }

        /// <summary>The pooled string of str's value, or null.</summary>
        public static string? IsInterned(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return _interned != null && _interned.TryGetValue(str, out var interned) ? interned : null;
        }

        // string.Format with a CompositeFormat: its format string, formatted as string.Format formats it.
        public static string Format<TArg0>(IFormatProvider? provider, System.Text.CompositeFormat format, TArg0 arg0) => Formatted(format, new object?[] { arg0 });
        public static string Format<TArg0, TArg1>(IFormatProvider? provider, System.Text.CompositeFormat format, TArg0 arg0, TArg1 arg1) =>
            Formatted(format, new object?[] { arg0, arg1 });
        public static string Format<TArg0, TArg1, TArg2>(IFormatProvider? provider, System.Text.CompositeFormat format, TArg0 arg0, TArg1 arg1, TArg2 arg2) =>
            Formatted(format, new object?[] { arg0, arg1, arg2 });
        public static string Format(IFormatProvider? provider, System.Text.CompositeFormat format, params object?[] args)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            return Formatted(format, args);
        }
        public static string Format(IFormatProvider? provider, System.Text.CompositeFormat format, params ReadOnlySpan<object?> args) => Formatted(format, args.ToArray());

        static string Formatted(System.Text.CompositeFormat format, object?[] args)
        {
            if (format == null) throw new ArgumentNullException(nameof(format));
            if (args.Length < NativeCompositeFormat.Of(format).MinimumArgumentCount)
                throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
            return Formatting.Composite(NativeCompositeFormat.Of(format).Format, args);
        }
    }

    /// <summary>The instance members of char.</summary>
    static partial class CharMembers
    {
        public static int CompareTo(this char value, char other) => value - other;

        public static bool Equals(this char value, char other) => value == other;

        /// <summary>IFormattable's: the char itself, whatever the format, as .NET's.</summary>
        public static string ToString(this char c, string? format, System.IFormatProvider? provider) => ToString(c);

        public static string ToString(this char c)
        {
            var chars = new char[1];
            chars[0] = c;
            return Intrinsics.StringOf(chars, 0, 1);
        }

        // The rest of char's instance members (TO-DO "Char Members"), with .NET's results.
        public static string ToString(this char c, System.IFormatProvider? provider) => ToString(c);

        public static int CompareTo(this char value, object? obj)
        {
            if (obj == null) return 1;
            if (obj is not char other) throw new ArgumentException("Object must be of type Char.");
            return value - other;
        }

        public static bool Equals(this char value, object? obj) => obj is char other && value == other;

        public static int GetHashCode(this char c) => c | c << 16;

        public static System.TypeCode GetTypeCode(this char c) => System.TypeCode.Char;
    }

    /// <summary>The static members of char.</summary>
    static partial class StaticCharMembers
    {
        // The members .NET 8 added and the rest of char's (TO-DO "Char Members").
        public static bool IsAsciiDigit(char c) => (uint)(c - '0') <= 9;
        public static bool IsAsciiHexDigit(char c) => IsAsciiDigit(c) || (uint)((c | 0x20) - 'a') <= 5;
        public static bool IsAsciiHexDigitLower(char c) => IsAsciiDigit(c) || (uint)(c - 'a') <= 5;
        public static bool IsAsciiHexDigitUpper(char c) => IsAsciiDigit(c) || (uint)(c - 'A') <= 5;
        public static bool IsAsciiLetter(char c) => (uint)((c | 0x20) - 'a') <= 'z' - 'a';
        public static bool IsAsciiLetterLower(char c) => (uint)(c - 'a') <= 'z' - 'a';
        public static bool IsAsciiLetterUpper(char c) => (uint)(c - 'A') <= 'Z' - 'A';
        public static bool IsAsciiLetterOrDigit(char c) => IsAsciiLetter(c) || IsAsciiDigit(c);
        public static bool IsBetween(char c, char minInclusive, char maxInclusive) => (uint)(c - minInclusive) <= (uint)(maxInclusive - minInclusive);

        public static double GetNumericValue(char c) => System.Globalization.CharUnicodeInfo.GetNumericValue(c);
        public static double GetNumericValue(string s, int index) => System.Globalization.CharUnicodeInfo.GetNumericValue(s, index);

        public static char Parse(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.Length != 1) throw new FormatException("String must be exactly one character long.");
            return s[0];
        }

        public static bool TryParse(string? s, out char result)
        {
            if (s == null || s.Length != 1)
            {
                result = (char)0;
                return false;
            }
            result = s[0];
            return true;
        }

        public static string ToString(char c) => CharMembers.ToString(c);

        public static bool IsHighSurrogate(char c) => c >= '\uD800' && c <= '\uDBFF';

        public static bool IsLowSurrogate(char c) => c >= '\uDC00' && c <= '\uDFFF';

        public static int ConvertToUtf32(char highSurrogate, char lowSurrogate)
        {
            if (!IsHighSurrogate(highSurrogate)) throw new ArgumentOutOfRangeException(nameof(highSurrogate), "A valid high surrogate character is between 0xd800 and 0xdbff, inclusive.");
            if (!IsLowSurrogate(lowSurrogate)) throw new ArgumentOutOfRangeException(nameof(lowSurrogate), "A valid low surrogate character is between 0xdc00 and 0xdfff, inclusive.");
            return ((highSurrogate - 0xD800) << 10) + (lowSurrogate - 0xDC00) + 0x10000;
        }

        /// <summary>.NET's white space: the controls 9 to 13, 0x85, and the space, line and paragraph separators.</summary>
        public static bool IsWhiteSpace(char c) =>
            c == ' ' || (c >= 9 && c <= 13) || c == 0x85 || c == 0xA0 || c == 0x1680 || (c >= 0x2000 && c <= 0x200A)
            || c == 0x2028 || c == 0x2029 || c == 0x202F || c == 0x205F || c == 0x3000;

        /// <summary>a to z as A to Z; other chars unchanged.</summary>
        internal static char ToUpperAscii(char c) => c >= 'a' && c <= 'z' ? (char)(c - 32) : c;

        // Case: the invariant culture's simple mappings (NativeCore.Unicode), and a culture's by its text info, the current
        // culture's where none is given, as .NET's (TO-DO "Native C#: Cultures").
        public static char ToLower(char c) => NativeTextInfo.ToLower(c, Cultures.CurrentCasing);
        public static char ToUpper(char c) => NativeTextInfo.ToUpper(c, Cultures.CurrentCasing);
        public static char ToLowerInvariant(char c) => Unicode.ToLower(c);
        public static char ToUpperInvariant(char c) => Unicode.ToUpper(c);
        public static char ToLower(char c, System.Globalization.CultureInfo culture)
        {
            if (culture == null) throw new ArgumentNullException(nameof(culture));
            return NativeCultureInfo.Of(culture).Text.ToLower(c);
        }
        public static char ToUpper(char c, System.Globalization.CultureInfo culture)
        {
            if (culture == null) throw new ArgumentNullException(nameof(culture));
            return NativeCultureInfo.Of(culture).Text.ToUpper(c);
        }

        // Classification by category (NativeCore.Unicode), as .NET's: of the char, or of the code point at index of a
        // string, a surrogate pair's where one starts there.
        public static System.Globalization.UnicodeCategory GetUnicodeCategory(char c) => Unicode.Category(c);
        public static System.Globalization.UnicodeCategory GetUnicodeCategory(string s, int index) => Unicode.Category(CodePoint(s, index));
        public static bool IsLetter(char c) => IsLetter(Unicode.Category(c));
        public static bool IsLetter(string s, int index) => IsLetter(Unicode.Category(CodePoint(s, index)));
        public static bool IsDigit(char c) => Unicode.Category(c) == System.Globalization.UnicodeCategory.DecimalDigitNumber;
        public static bool IsDigit(string s, int index) => Unicode.Category(CodePoint(s, index)) == System.Globalization.UnicodeCategory.DecimalDigitNumber;
        public static bool IsLetterOrDigit(char c) => IsLetterOrDigit(Unicode.Category(c));
        public static bool IsLetterOrDigit(string s, int index) => IsLetterOrDigit(Unicode.Category(CodePoint(s, index)));
        public static bool IsUpper(char c) => Unicode.Category(c) == System.Globalization.UnicodeCategory.UppercaseLetter;
        public static bool IsUpper(string s, int index) => Unicode.Category(CodePoint(s, index)) == System.Globalization.UnicodeCategory.UppercaseLetter;
        public static bool IsLower(char c) => Unicode.Category(c) == System.Globalization.UnicodeCategory.LowercaseLetter;
        public static bool IsLower(string s, int index) => Unicode.Category(CodePoint(s, index)) == System.Globalization.UnicodeCategory.LowercaseLetter;
        public static bool IsNumber(char c) => IsNumber(Unicode.Category(c));
        public static bool IsNumber(string s, int index) => IsNumber(Unicode.Category(CodePoint(s, index)));
        public static bool IsPunctuation(char c) => IsPunctuation(Unicode.Category(c));
        public static bool IsPunctuation(string s, int index) => IsPunctuation(Unicode.Category(CodePoint(s, index)));
        public static bool IsSeparator(char c) => IsSeparator(Unicode.Category(c));
        public static bool IsSeparator(string s, int index) => IsSeparator(Unicode.Category(CodePoint(s, index)));
        public static bool IsSymbol(char c) => IsSymbol(Unicode.Category(c));
        public static bool IsSymbol(string s, int index) => IsSymbol(Unicode.Category(CodePoint(s, index)));
        public static bool IsControl(char c) => Unicode.Category(c) == System.Globalization.UnicodeCategory.Control;
        public static bool IsControl(string s, int index) => IsControl(s[Checked(s, index)]);
        public static bool IsWhiteSpace(string s, int index) => IsWhiteSpace(s[Checked(s, index)]);
        public static bool IsSurrogate(char c) => c >= '\uD800' && c <= '\uDFFF';
        public static bool IsSurrogate(string s, int index) => IsSurrogate(s[Checked(s, index)]);
        public static bool IsHighSurrogate(string s, int index) => IsHighSurrogate(s[Checked(s, index)]);
        public static bool IsLowSurrogate(string s, int index) => IsLowSurrogate(s[Checked(s, index)]);
        public static bool IsSurrogatePair(char highSurrogate, char lowSurrogate) => IsHighSurrogate(highSurrogate) && IsLowSurrogate(lowSurrogate);
        public static bool IsSurrogatePair(string s, int index) => index + 1 < s.Length && IsSurrogatePair(s[Checked(s, index)], s[index + 1]);
        public static bool IsAscii(char c) => c <= '\u007F';

        static bool IsLetter(System.Globalization.UnicodeCategory category) => category <= System.Globalization.UnicodeCategory.OtherLetter;
        static bool IsLetterOrDigit(System.Globalization.UnicodeCategory category) =>
            category <= System.Globalization.UnicodeCategory.OtherLetter || category == System.Globalization.UnicodeCategory.DecimalDigitNumber;
        static bool IsNumber(System.Globalization.UnicodeCategory category) =>
            category >= System.Globalization.UnicodeCategory.DecimalDigitNumber && category <= System.Globalization.UnicodeCategory.OtherNumber;
        static bool IsPunctuation(System.Globalization.UnicodeCategory category) =>
            category >= System.Globalization.UnicodeCategory.ConnectorPunctuation && category <= System.Globalization.UnicodeCategory.OtherPunctuation;
        static bool IsSeparator(System.Globalization.UnicodeCategory category) =>
            category >= System.Globalization.UnicodeCategory.SpaceSeparator && category <= System.Globalization.UnicodeCategory.ParagraphSeparator;
        static bool IsSymbol(System.Globalization.UnicodeCategory category) =>
            category >= System.Globalization.UnicodeCategory.MathSymbol && category <= System.Globalization.UnicodeCategory.OtherSymbol;

        /// <summary>An index in s, checked as .NET's char methods check it.</summary>
        internal static int Checked(string s, int index)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (index < 0 || index >= s.Length)
                throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
            return index;
        }

        /// <summary>The code point at a checked index of s: a surrogate pair's, or the char's.</summary>
        internal static int CodePoint(string s, int index) => Unicode.CodePointAt(s, Checked(s, index));

        /// <summary>The code point of a surrogate pair at index, or of the char there; a lone surrogate is an ArgumentException.</summary>
        public static int ConvertToUtf32(string s, int index)
        {
            char c = s[Checked(s, index)];
            if (IsHighSurrogate(c))
            {
                if (index + 1 < s.Length && IsLowSurrogate(s[index + 1])) return ConvertToUtf32(c, s[index + 1]);
                throw new ArgumentException("Found a high surrogate char without a following low surrogate at index: " + index + ". The input may not be in this encoding, or may not contain valid characters.", nameof(s));
            }
            if (IsLowSurrogate(c))
                throw new ArgumentException("Found a low surrogate char without a preceding high surrogate at index: " + index + ". The input may not be in this encoding, or may not contain valid characters.", nameof(s));
            return c;
        }

        /// <summary>The string of a code point: one char, or a surrogate pair.</summary>
        public static string ConvertFromUtf32(int utf32)
        {
            if (utf32 < 0 || utf32 > 0x10FFFF || (utf32 >= 0xD800 && utf32 <= 0xDFFF))
                throw new ArgumentOutOfRangeException(nameof(utf32), "A valid UTF32 value is between 0x000000 and 0x10ffff, inclusive, and should not include surrogate codepoint values (0x00d800 ~ 0x00dfff).");
            if (utf32 <= 0xFFFF) return CharMembers.ToString((char)utf32);
            var chars = new char[2];
            chars[0] = (char)(0xD800 + ((utf32 - 0x10000) >> 10));
            chars[1] = (char)(0xDC00 + ((utf32 - 0x10000) & 0x3FF));
            return Intrinsics.StringOf(chars, 0, 2);
        }
    }
}
