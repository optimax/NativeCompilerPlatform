// The cultures' searches (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"): .NET 10's CompareInfo.IndexOf,
// LastIndexOf, IsPrefix and IsSuffix of a culture's collation (Collation.cs), as .NET 10 on Windows searches: first the
// managed fast paths of CompareInfo.Icu.cs, which match ASCII ordinally for the root and English collations
// (_isAsciiEqualityOrdinal) and leave the rest, and any special character met on the way, to ICU; then ICU as .NET's
// System.Globalization.Native calls it (pal_collation.c): usearch of the collator for the searches and the prefixes and
// suffixes of options beyond IgnoreCase, the collators' collation elements compared for the others. A program that
// searches by no culture imports nothing more from icu.dll.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;

#if !LINUX
    /// <summary>icu.dll's string search and collation elements, which the searches take, by their names (NativeCore.SystemLibraryOf in the frontend).</summary>
    static unsafe partial class Icu
    {
        [NeverCallsBack] public static extern nint usearch_openFromCollator(char* pattern, int patternLength, char* text, int textLength, nint collator, nint breakIterator, int* status);
        [NeverCallsBack] public static extern void usearch_setText(nint search, char* text, int textLength, int* status);
        [NeverCallsBack] public static extern void usearch_setPattern(nint search, char* pattern, int patternLength, int* status);
        [NeverCallsBack] public static extern int usearch_first(nint search, int* status);
        [NeverCallsBack] public static extern int usearch_last(nint search, int* status);
        [NeverCallsBack] public static extern int usearch_getMatchedLength(nint search);
        [NeverCallsBack] public static extern void usearch_close(nint search);
        [NeverCallsBack] public static extern nint ucol_openElements(nint collator, char* text, int textLength, int* status);
        [NeverCallsBack] public static extern int ucol_next(nint elements, int* status);
        [NeverCallsBack] public static extern int ucol_previous(nint elements, int* status);
        [NeverCallsBack] public static extern int ucol_getOffset(nint elements);
        [NeverCallsBack] public static extern void ucol_closeElements(nint elements);
        [NeverCallsBack] public static extern void ucol_getVersion(nint collator, byte* info);
    }
#endif

    static unsafe class CollationSearch
    {
        // .NET's CompareOptions as the searches take them: the linguistic ones (ValidIndexMaskOffFlags' complement), and the two ordinal ones alone.
        const int IgnoreCase = 0x1, IgnoreSymbols = 0x4, Linguistic = 0x1F, Ordinal = 0x40000000, OrdinalIgnoreCase = 0x10000000;

        // ICU's: no match (USEARCH_DONE), the end of the collation elements (UCOL_NULLORDER), an ignorable one, the parts of
        // an element (UCOL_PRIMARYORDERMASK and its kin), and the strengths.
        const int Done = -1, NullOrder = -1, Ignorable = 0, Primary = 0, Secondary = 1;
        const uint PrimaryMask = 0xFFFF0000, SecondaryMask = 0x0000FF00, TertiaryMask = 0x000000FF;

        /// <summary>.NET's _isAsciiEqualityOrdinal of a collation's name: the root's, English's (en) and its cultures' (en-*).</summary>
        internal static bool AsciiOrdinal(string sortName) =>
            sortName.Length == 0 || sortName.Length >= 2 && sortName[0] == 'e' && sortName[1] == 'n' && (sortName.Length == 2 || sortName[2] == '-');

        /// <summary>
        /// .NET's CompareInfo.IndexOf (fromBeginning) or LastIndexOf of a value in a range of source, as its private IndexOf
        /// with a matched length gives them (the length set to 0 first where asked): the linguistic options by the collation
        /// of the locale (null, the root's; ascii, whether its fast paths apply), an empty value at the range's start or
        /// end; Ordinal and OrdinalIgnoreCase by the chars; others refused with .NET's message.
        /// </summary>
        internal static int Search(string source, int start, int length, string value, CompareOptions options, string? locale, bool ascii, int* matchLength, bool fromBeginning)
        {
            if (matchLength != null) *matchLength = 0;
            int flags = (int)options;
            if ((flags & ~Linguistic) == 0)
            {
                if (value.Length == 0) return fromBeginning ? 0 : length;
                return Linguistically(source, start, length, value, flags, locale, ascii, matchLength, fromBeginning);
            }
            int result;
            if (flags == Ordinal || flags == OrdinalIgnoreCase)
                result = fromBeginning ? OrdinalIndexOf(source, start, length, value, flags == OrdinalIgnoreCase) : OrdinalLastIndexOf(source, start, length, value, flags == OrdinalIgnoreCase);
            else throw new ArgumentException("Value of flags is invalid.", "options");
            if (result >= 0 && matchLength != null) *matchLength = value.Length;
            return result;
        }

        /// <summary>
        /// .NET's CompareInfo.IsPrefix (prefix) or IsSuffix of an affix in a range of source, as their forms with a matched
        /// length give them: an empty affix always, without checking the options; the linguistic options by the collation,
        /// the matched length its; Ordinal and OrdinalIgnoreCase by the chars, the matched length the affix's; others
        /// refused with .NET's message (ThrowCompareOptionsCheckFailed).
        /// </summary>
        internal static bool Affix(string source, int start, int length, string affix, CompareOptions options, string? locale, bool ascii, int* matchLength, bool prefix)
        {
            if (matchLength != null) *matchLength = 0;
            int flags = (int)options;
            if (affix.Length != 0 && (flags & ~Linguistic) == 0) return AffixLinguistically(source, start, length, affix, flags, locale, ascii, matchLength, prefix);
            bool matched;
            if (affix.Length == 0) matched = true;
            else if (flags == Ordinal || flags == OrdinalIgnoreCase)
                matched = affix.Length <= length && Same(source, start + (prefix ? 0 : length - affix.Length), affix, flags == OrdinalIgnoreCase);
            else throw new ArgumentException((flags & Ordinal) != 0 ? "CompareOption.Ordinal cannot be used with other options." : "Value of flags is invalid.", "options");
            if (matched && matchLength != null) *matchLength = affix.Length;
            return matched;
        }

        // ---- Ordinal ----

        /// <summary>Whether value is at index in s, by its chars or ignoring case as OrdinalIgnoreCase does.</summary>
        static bool Same(string s, int index, string value, bool ignoreCase)
        {
            if (ignoreCase) return Unicode.CompareIgnoreCase(s, index, value, 0, value.Length) == 0;
            for (int i = 0; i < value.Length; i++)
                if (s[index + i] != value[i]) return false;
            return true;
        }

        static int OrdinalIndexOf(string source, int start, int length, string value, bool ignoreCase)
        {
            for (int i = 0; i <= length - value.Length; i++)
                if (Same(source, start + i, value, ignoreCase)) return i;
            return -1;
        }

        /// <summary>The last index of value in the range, its length for an empty value, as .NET's spans give it.</summary>
        static int OrdinalLastIndexOf(string source, int start, int length, string value, bool ignoreCase)
        {
            for (int i = length - value.Length; i >= 0; i--)
                if (Same(source, start + i, value, ignoreCase)) return i;
            return -1;
        }

        // ---- .NET's fast paths (CompareInfo.Icu.cs) ----

        /// <summary>
        /// A char .NET's fast paths leave to ICU: not ASCII, or one of the ASCII controls but tab, vertical tab and form feed
        /// (CompareInfo.HighCharTable; s_nonSpecialAsciiChars is the others).
        /// </summary>
        static bool Special(int c) => c >= 0x7F || c < 0x20 && c != 0x09 && c != 0x0B && c != 0x0C;

        static bool AnySpecial(string s, int start, int length)
        {
            for (int i = 0; i < length; i++)
                if (Special(s[start + i])) return true;
            return false;
        }

        /// <summary>An ASCII letter in upper case, as the fast paths fold them.</summary>
        static int Upper(int c) => c >= 'a' && c <= 'z' ? c - 0x20 : c;

        /// <summary>IcuIndexOfCore: the fast path where it applies (not IgnoreSymbols), else ICU's search.</summary>
        static int Linguistically(string source, int start, int length, string value, int flags, string? locale, bool ascii, int* matchLength, bool fromBeginning)
        {
            if (ascii && (flags & IgnoreSymbols) == 0)
            {
                int found = AsciiIndexOf(source, start, length, value, (flags & IgnoreCase) != 0, matchLength, fromBeginning);
                if (found != -2) return found;
            }
            return Searched(source, start, length, value, flags, locale, matchLength, fromBeginning);
        }

        /// <summary>
        /// .NET's IndexOfOrdinalHelper and IndexOfOrdinalIgnoreCaseHelper: value matched ordinally (ASCII letters' cases
        /// equal where case is ignored) at each index from the first or the last; -2 where a special char decides, whose
        /// search ICU's then is: in value, in the range where value is longer, at a compared position, after a mismatch or
        /// a match, and, ignoring case, in the positions no match could start at.
        /// </summary>
        static int AsciiIndexOf(string source, int start, int length, string value, bool ignoreCase, int* matchLength, bool fromBeginning)
        {
            if (AnySpecial(value, 0, value.Length)) return -2;
            if (value.Length > length) return AnySpecial(source, start, length) ? -2 : -1;
            int first, end, step;
            if (fromBeginning)
            {
                first = 0;
                end = length - value.Length + 1;
                step = 1;
            }
            else
            {
                first = length - value.Length;
                end = -1;
                step = -1;
            }
            for (int i = first; i != end; i += step)
            {
                int at = i;
                bool matched = true;
                for (int k = 0; k < value.Length; k++, at++)
                {
                    int c = source[start + at], t = value[k];
                    if (Special(c)) return -2;
                    if (c == t || ignoreCase && Upper(c) == Upper(t)) continue;
                    if (at < length - 1 && source[start + at + 1] >= 0x80) return -2;
                    matched = false;
                    break;
                }
                if (!matched) continue;
                if (at < length && source[start + at] >= 0x80) return -2;
                if (matchLength != null) *matchLength = value.Length;
                return i;
            }
            // Only the helper that ignores case looks at the positions left.
            if (ignoreCase && (fromBeginning ? AnySpecial(source, start + end, length - end) : AnySpecial(source, start, first))) return -2;
            return -1;
        }

        /// <summary>IcuStartsWith and IcuEndsWith: the fast path where it applies (not IgnoreSymbols), else ICU's.</summary>
        static bool AffixLinguistically(string source, int start, int length, string affix, int flags, string? locale, bool ascii, int* matchLength, bool prefix)
        {
            if (ascii && (flags & IgnoreSymbols) == 0)
            {
                int matched = prefix ? AsciiStartsWith(source, start, length, affix, (flags & IgnoreCase) != 0, matchLength)
                    : AsciiEndsWith(source, start, length, affix, (flags & IgnoreCase) != 0, matchLength);
                if (matched != -2) return matched == 1;
            }
            return AffixSearched(source, start, length, affix, flags, locale, matchLength, prefix);
        }

        /// <summary>.NET's StartsWithOrdinalHelper and StartsWithOrdinalIgnoreCaseHelper: 1 or 0, or -2 where a special char decides.</summary>
        static int AsciiStartsWith(string source, int start, int length, string prefix, bool ignoreCase, int* matchLength)
        {
            int common = length < prefix.Length ? length : prefix.Length;
            int a = 0, b = 0;
            for (; common != 0; a++, b++, common--)
            {
                int c = source[start + a], p = prefix[b];
                if (Special(c) || Special(p)) return -2;
                if (c == p || ignoreCase && Upper(c) == Upper(p)) continue;
                if (a < length - 1 && source[start + a + 1] >= 0x80) return -2;
                if (b < prefix.Length - 1 && prefix[b + 1] >= 0x80) return -2;
                return 0;
            }
            if (length < prefix.Length) return Special(prefix[b]) ? -2 : 0;
            if (length > prefix.Length && Special(source[start + a])) return -2;
            if (matchLength != null) *matchLength = prefix.Length;
            return 1;
        }

        /// <summary>.NET's EndsWithOrdinalHelper and EndsWithOrdinalIgnoreCaseHelper: 1 or 0, or -2 where a special char decides.</summary>
        static int AsciiEndsWith(string source, int start, int length, string suffix, bool ignoreCase, int* matchLength)
        {
            int common = length < suffix.Length ? length : suffix.Length;
            int a = length - 1, b = suffix.Length - 1;
            for (; common != 0; a--, b--, common--)
            {
                int c = source[start + a], s = suffix[b];
                if (Special(c) || Special(s)) return -2;
                if (c == s || ignoreCase && Upper(c) == Upper(s)) continue;
                if (a > 0 && source[start + a - 1] >= 0x80) return -2;
                if (b > 0 && suffix[b - 1] >= 0x80) return -2;
                return 0;
            }
            if (length < suffix.Length) return Special(suffix[b]) ? -2 : 0;
            if (length > suffix.Length && Special(source[start + a])) return -2;
            if (matchLength != null) *matchLength = suffix.Length;
            return 1;
        }

        // ---- ICU, as System.Globalization.Native calls it (pal_collation.c) ----

        static char* Chars(string s, int start, int length, char* empty) => length == 0 ? empty : (char*)Intrinsics.PointerOfChar(s, start);

        /// <summary>
        /// GlobalizationNative_IndexOf and LastIndexOf: the first or last match of ICU's search with the collator of the
        /// options (-1 where there is none or ICU fails), its length where asked; a last match of value's ignorable chars
        /// only at the range's last char (a pair's) is at the range's end, as Ordinal finds an empty value.
        /// </summary>
        static int Searched(string source, int start, int length, string value, int flags, string? locale, int* matchLength, bool fromBeginning)
        {
            nint collator = Collation.Collator(flags, locale);
            char empty = (char)0;
            char* text = Chars(source, start, length, &empty);
            char* pattern = (char*)Intrinsics.PointerOfChar(value, 0);
            // An empty range, which ICU's search refuses, holds value where the collation finds it equal to the empty string.
            if (length == 0) return Icu.ucol_strcoll(collator, pattern, value.Length, &empty, 0) == 0 ? 0 : Done;
            var slots = Collation.Slots(locale);
            nint search = TakeSearch(slots, flags, collator, pattern, value.Length, text, length);
            if (search == 0) return Done;
            int status = 0;
            int result = fromBeginning ? Icu.usearch_first(search, &status) : Icu.usearch_last(search, &status);
            if (result != Done)
            {
                int matched = -1;
                if (matchLength != null)
                {
                    matched = Icu.usearch_getMatchedLength(search);
                    *matchLength = matched;
                }
                if (!fromBeginning && (result == length - 1 || result == length - 2 && char.IsHighSurrogate(text[result]) && char.IsLowSurrogate(text[result + 1])))
                {
                    if (matched == -1) matched = Icu.usearch_getMatchedLength(search);
                    if (matched == 0) result = length;
                }
            }
            RestoreSearch(slots, flags, search);
            return result;
        }

        /// <summary>
        /// GetSearchIteratorUsingCollator: the search of value in text by the collator of the options, the one kept for them
        /// set to them (usearch_setText, usearch_setPattern) where there is one, as .NET reuses its searches, whose state ICU
        /// carries from one search to the next, else a new one; 0 where ICU fails, the kept one kept again.
        /// </summary>
        static nint TakeSearch(nint[] slots, int flags, nint collator, char* pattern, int patternLength, char* text, int length)
        {
            int status = 0;
            nint search = System.Threading.Interlocked.Exchange(ref slots[Collation.SearchSlots + flags], 0);
            if (search == 0)
            {
                search = Icu.usearch_openFromCollator(pattern, patternLength, text, length, collator, 0, &status);
                return status > 0 ? 0 : search;
            }
            Icu.usearch_setText(search, text, length, &status);
            if (status <= 0) Icu.usearch_setPattern(search, pattern, patternLength, &status);
            if (status <= 0) return search;
            RestoreSearch(slots, flags, search);
            return 0;
        }

        /// <summary>RestoreSearchHandle: the search kept for the options again, or closed where another thread kept one meanwhile.</summary>
        static void RestoreSearch(nint[] slots, int flags, nint search)
        {
            if (System.Threading.Interlocked.CompareExchange(ref slots[Collation.SearchSlots + flags], search, 0) != 0) Icu.usearch_close(search);
        }

        /// <summary>
        /// GlobalizationNative_StartsWith and EndsWith: options beyond IgnoreCase by ICU's search (ComplexStartsWith,
        /// ComplexEndsWith), the others by the collation elements of the affix and the range (SimpleAffix).
        /// </summary>
        static bool AffixSearched(string source, int start, int length, string affix, int flags, string? locale, int* matchLength, bool prefix)
        {
            nint collator = Collation.Collator(flags, locale);
            char empty = (char)0;
            char* text = Chars(source, start, length, &empty);
            char* pattern = (char*)Intrinsics.PointerOfChar(affix, 0);
            if (flags > IgnoreCase) return prefix ? ComplexStartsWith(locale, flags, collator, pattern, affix.Length, text, length, matchLength) : ComplexEndsWith(locale, flags, collator, pattern, affix.Length, text, length, matchLength);
            return SimpleAffix(collator, pattern, affix.Length, text, length, prefix, matchLength);
        }

        /// <summary>The first match of the search, a prefix where only ignorable chars come before it, its length counting them.</summary>
        static bool ComplexStartsWith(string? locale, int flags, nint collator, char* pattern, int patternLength, char* text, int length, int* matchLength)
        {
            var slots = Collation.Slots(locale);
            nint search = TakeSearch(slots, flags, collator, pattern, patternLength, text, length);
            if (search == 0) return false;
            int status = 0;
            bool result = false;
            int index = Icu.usearch_first(search, &status);
            if (index != Done)
            {
                result = index == 0 || IgnoresAll(collator, text, index);
                if (result && matchLength != null) *matchLength = index + Icu.usearch_getMatchedLength(search);
            }
            RestoreSearch(slots, flags, search);
            return result;
        }

        /// <summary>The last match of the search, a suffix where only ignorable chars come after it, its length counting them.</summary>
        static bool ComplexEndsWith(string? locale, int flags, nint collator, char* pattern, int patternLength, char* text, int length, int* matchLength)
        {
            var slots = Collation.Slots(locale);
            nint search = TakeSearch(slots, flags, collator, pattern, patternLength, text, length);
            if (search == 0) return false;
            int status = 0;
            bool result = false;
            int index = Icu.usearch_last(search, &status);
            if (index != Done)
            {
                int end = index + Icu.usearch_getMatchedLength(search);
                result = end == length || IgnoresAll(collator, text + end, length - end);
                if (result && matchLength != null) *matchLength = length - index;
            }
            RestoreSearch(slots, flags, search);
            return result;
        }

        /// <summary>CanIgnoreAllCollationElements: whether every collation element of the chars is ignorable (false where ICU fails).</summary>
        static bool IgnoresAll(nint collator, char* chars, int length)
        {
            int status = 0;
            bool result = true;
            nint elements = Icu.ucol_openElements(collator, chars, length, &status);
            if (status <= 0)
            {
                int element;
                while ((element = Icu.ucol_next(elements, &status)) != NullOrder)
                {
                    if (element != Ignorable)
                    {
                        result = false;
                        break;
                    }
                }
                Icu.ucol_closeElements(elements);
            }
            return status <= 0 && result;
        }

        /// <summary>
        /// SimpleAffix: the affix's collation elements and the range's compared from the start (or the end), ignorable ones
        /// skipped, at the collator's strength; the matched length is to the range's offset where the affix's elements end.
        /// </summary>
        static bool SimpleAffix(nint collator, char* pattern, int patternLength, char* text, int length, bool forward, int* matchLength)
        {
            int status = 0;
            bool result = false;
            nint patternElements = Icu.ucol_openElements(collator, pattern, patternLength, &status);
            if (status <= 0)
            {
                nint sourceElements = Icu.ucol_openElements(collator, text, length, &status);
                if (status <= 0)
                {
                    int strength = Icu.ucol_getStrength(collator);
                    int captured = 0;
                    result = SimpleAffixElements(patternElements, sourceElements, strength, forward, matchLength != null ? &captured : (int*)0);
                    if (result && matchLength != null) *matchLength = forward ? captured : length - captured;
                    Icu.ucol_closeElements(sourceElements);
                }
                Icu.ucol_closeElements(patternElements);
            }
            return result;
        }

        /// <summary>SimpleAffix_Iterators: whether the pattern's elements run out with the source's matching them.</summary>
        static bool SimpleAffixElements(nint patternElements, nint sourceElements, int strength, bool forward, int* capturedOffset)
        {
            int status = 0;
            bool movePattern = true, moveSource = true;
            int patternElement = Ignorable, sourceElement = Ignorable, captured = 0;
            uint mask = strength == Primary ? PrimaryMask : strength == Secondary ? PrimaryMask | SecondaryMask : PrimaryMask | SecondaryMask | TertiaryMask;
            while (true)
            {
                if (movePattern) patternElement = forward ? Icu.ucol_next(patternElements, &status) : Icu.ucol_previous(patternElements, &status);
                if (moveSource)
                {
                    // The offset before the iterator moves.
                    if (capturedOffset != null) captured = Icu.ucol_getOffset(sourceElements);
                    sourceElement = forward ? Icu.ucol_next(sourceElements, &status) : Icu.ucol_previous(sourceElements, &status);
                }
                movePattern = true;
                moveSource = true;
                if (patternElement == NullOrder)
                {
                    // A combining char after the prefix (an o and a combining diaeresis do not start with o) is no match.
                    if (forward && sourceElement != NullOrder && sourceElement != Ignorable && ((uint)sourceElement & PrimaryMask) == 0 && ((uint)sourceElement & SecondaryMask) != 0) return false;
                    break;
                }
                if (patternElement == Ignorable) moveSource = false;
                else if (sourceElement == Ignorable) movePattern = false;
                else if (((uint)patternElement & mask) != ((uint)sourceElement & mask)) return false;
            }
            if (capturedOffset != null) *capturedOffset = captured;
            return true;
        }
    }
}
