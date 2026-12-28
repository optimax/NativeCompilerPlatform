// The cultures' collation (TO-DO "M6: Binder: String Members", the assumption of its question on collation; TO-DO
// "Native C#: Cultures"): ICU's root collation for the invariant culture, and a culture's locale's, from Windows' own
// icu.dll, the library .NET loads on Windows for every comparison by culture, with the collators .NET's System.Globalization.Native makes of it (pal_collation.c): the root
// collator for no options, and for others one with .NET's custom rules for kana and widths and its attributes, so that
// the order is .NET's. Each is made when first needed and kept for the program's life, as .NET keeps them. A program
// that orders no strings by culture imports nothing from icu.dll.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    /// <summary>icu.dll's functions the core calls, by their names (NativeCore.SystemLibraryOf in the frontend).</summary>
#if !LINUX
    static unsafe partial class Icu
    {
        [NeverCallsBack] public static extern nint ucol_open(byte* locale, int* status);
        [NeverCallsBack] public static extern nint ucol_openRules(char* rules, int rulesLength, int normalizationMode, int strength, nint parseError, int* status);
        [NeverCallsBack] public static extern int ucol_strcoll(nint collator, char* source, int sourceLength, char* target, int targetLength);
        [NeverCallsBack] public static extern void ucol_setAttribute(nint collator, int attribute, int value, int* status);
        [NeverCallsBack] public static extern void ucol_setMaxVariable(nint collator, int group, int* status);
        [NeverCallsBack] public static extern int ucol_getSortKey(nint collator, char* source, int sourceLength, byte* result, int resultLength);
        [NeverCallsBack] public static extern char* ucol_getRules(nint collator, int* length);
        [NeverCallsBack] public static extern int ucol_getStrength(nint collator);

        // UTS 46 IDNA, which Uri's IdnHost and Host take IDN names through (System.Uri, UriHosts.cs).
        [NeverCallsBack] public static extern nint uidna_openUTS46(uint options, int* status);
        [NeverCallsBack] public static extern void uidna_close(nint idna);
        [NeverCallsBack] public static extern int uidna_nameToASCII(nint idna, char* name, int length, char* dest, int capacity, byte* info, int* status);
        [NeverCallsBack] public static extern int uidna_nameToUnicode(nint idna, char* name, int length, char* dest, int capacity, byte* info, int* status);

        // Time zones' IANA and Windows ids, which TimeZoneInfo converts between as .NET does (TO-DO "Native C#: TimeZoneInfo").
        [NeverCallsBack] public static extern int ucal_getWindowsTimeZoneID(char* id, int length, char* windowsId, int capacity, int* status);
        [NeverCallsBack] public static extern int ucal_getTimeZoneIDForWindowsID(char* windowsId, int length, byte* region, char* id, int capacity, int* status);
    }
#endif

    static unsafe class Collation
    {
        // .NET's CompareOptions as its native side takes them.
        const int IgnoreCase = 0x1, IgnoreNonSpace = 0x2, IgnoreSymbols = 0x4, IgnoreKanaType = 0x8, IgnoreWidth = 0x10, NumericOrdering = 0x20, Mask = 0x3F;

        // ICU's strengths, attributes and their values, and the currency group (ucol.h).
        const int Primary = 0, Secondary = 1, Tertiary = 2, Default = -1;
        const int AlternateHandling = 1, CaseLevel = 3, Strength = 5, NumericCollation = 7;
        const int On = 17, Shifted = 20, CurrencyGroup = 0x1003;

        // The options .NET's comparisons take, beyond which only Ordinal and OrdinalIgnoreCase, alone, are allowed.
        const CompareOptions Linguistic = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols
            | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth | CompareOptions.NumericOrdering | CompareOptions.StringSort;

        static nint[]? _collators;

        /// <summary>
        /// The order of two ranges of strings, as .NET's CompareInfo.Compare of spans gives it: by the collation for
        /// linguistic options, by their chars for Ordinal and OrdinalIgnoreCase; the same range of one string is equal.
        /// </summary>
        internal static int Compare(string a, int aStart, int aLength, string b, int bStart, int bLength, CompareOptions options) =>
            Compare(a, aStart, aLength, b, bStart, bLength, options, null);

        /// <summary>The order of two ranges by a culture's collation, its ICU locale's (TO-DO "Native C#: Cultures"); null, the invariant culture's.</summary>
        internal static int Compare(string a, int aStart, int aLength, string b, int bStart, int bLength, CompareOptions options, string? locale)
        {
            if ((object)a == b && aStart == bStart && aLength == bLength)
            {
                Check(options);
                return 0;
            }
            if ((options & ~Linguistic) != 0)
            {
                if (options == CompareOptions.Ordinal)
                {
                    int common = aLength < bLength ? aLength : bLength;
                    for (int i = 0; i < common; i++)
                        if (a[aStart + i] != b[bStart + i]) return a[aStart + i] - b[bStart + i];
                    return aLength - bLength;
                }
                if (options == CompareOptions.OrdinalIgnoreCase) return OrdinalIgnoringCase(a, aStart, aLength, b, bStart, bLength);
                Check(options);
            }
            var collator = Collator((int)options & Mask, locale);
            char unused = (char)0;
            char* first = aLength == 0 ? &unused : (char*)Intrinsics.PointerOfChar(a, aStart);
            char* second = bLength == 0 ? &unused : (char*)Intrinsics.PointerOfChar(b, bStart);
            return Icu.ucol_strcoll(collator, first, aLength, second, bLength);
        }

        /// <summary>
        /// A string's hash by a collation's options (TO-DO "Native C#: StringComparer's Culture Comparers"), of its sort key, as
        /// .NET's CompareInfo.GetHashCode hashes one, so that strings the collation finds equal hash alike: FNV-1a over the key's
        /// bytes but its terminating zero, as the core hashes strings, where .NET's Marvin hash is randomized per process.
        /// </summary>
        internal static int Hash(string s, CompareOptions options) => Hash(s, options, null);

        internal static int Hash(string s, CompareOptions options, string? locale)
        {
            Check(options);
            var collator = Collator((int)options & Mask, locale);
            char unused = (char)0;
            char* source = s.Length == 0 ? &unused : (char*)Intrinsics.PointerOfChar(s, 0);
            int length = Icu.ucol_getSortKey(collator, source, s.Length, (byte*)0, 0);
            var key = new byte[length];
            fixed (byte* start = key) Icu.ucol_getSortKey(collator, source, s.Length, start, length);
            uint hash = 2166136261;
            for (int i = 0; i < length - 1; i++) hash = (hash ^ key[i]) * 16777619;
            return (int)hash;
        }

        /// <summary>Ordinal order ignoring case, as .NET's: upper-case chars compared, then the lengths.</summary>
        internal static int OrdinalIgnoringCase(string a, int aStart, int aLength, string b, int bStart, int bLength)
        {
            int compared = Unicode.CompareIgnoreCase(a, aStart, b, bStart, aLength < bLength ? aLength : bLength);
            return compared != 0 ? compared : aLength - bLength;
        }

        /// <summary>.NET's check of a comparison's options: Ordinal and OrdinalIgnoreCase alone, else only the linguistic ones.</summary>
        internal static void Check(CompareOptions options)
        {
            if ((options & ~Linguistic) == 0 || options == CompareOptions.Ordinal || options == CompareOptions.OrdinalIgnoreCase) return;
            throw new ArgumentException((options & (CompareOptions.Ordinal | CompareOptions.OrdinalIgnoreCase)) != 0
                ? "CompareOption.Ordinal cannot be used with other options." : "Value of flags is invalid.", nameof(options));
        }

        /// <summary>The locales' collators by locale, in the cultures' table (NamedTable: not a Dictionary, whose equality every program would reach).</summary>
        static NamedTable<nint[]>? s_localeCollators;

        /// <summary>
        /// The locale that stands for the user's culture's collation where the current culture is the user's
        /// (Cultures.CurrentSortLocale): its collators are opened by the user's locale's name, read without making the user's
        /// culture or a string kept for it, and kept apart from the other locales'.
        /// </summary>
        internal const string UserLocale = "<user>";

        static nint[]? s_userCollators;

        /// <summary>Whether .NET's ASCII fast paths apply to the user's locale's searches: 0 not read yet, 1 they do, 2 not.</summary>
        static int s_userAsciiOrdinal;

        /// <summary>Whether .NET's ASCII fast paths apply to the user's locale's searches (CollationSearch.AsciiOrdinal), read once.</summary>
        internal static bool UserAsciiOrdinal
        {
            get
            {
                int known = s_userAsciiOrdinal;
                if (known == 0) s_userAsciiOrdinal = known = CultureData.UserLocaleIsEnglish() ? 1 : 2;
                return known == 1;
            }
        }

        /// <summary>
        /// The length of a range's sort key by the collation with options, its terminating zero counted, written to
        /// destination where it fits there (ucol_getSortKey, as .NET's GetSortKey asks for it); options are checked by the caller.
        /// </summary>
        internal static int SortKey(string s, int start, int length, CompareOptions options, string? locale, byte* destination, int capacity)
        {
            var collator = Collator((int)options & Mask, locale);
            char unused = (char)0;
            char* source = length == 0 ? &unused : (char*)Intrinsics.PointerOfChar(s, start);
            return Icu.ucol_getSortKey(collator, source, length, destination, capacity);
        }

        /// <summary>
        /// The version of a locale's collation as .NET's GetSortVersion reads it: ucol_getVersion's four bytes of the collator
        /// without options, the first the lowest.
        /// </summary>
        internal static int Version(string? locale)
        {
            var collator = Collator(0, locale);
            byte* info = stackalloc byte[4];
            Icu.ucol_getVersion(collator, info);
            return info[0] | info[1] << 8 | info[2] << 16 | info[3] << 24;
        }

        /// <summary>The first of a locale's slots that keep a search of its collator of each options for reuse (CollationSearch), after the collators.</summary>
        internal const int SearchSlots = Mask + 1;

        /// <summary>The collator of options, of the root collation or of a culture's locale, made when first asked for.</summary>
        internal static nint Collator(int options, string? locale)
        {
            var collators = Slots(locale);
            if (collators[options] == 0) collators[options] = options == 0 ? Open(locale) : WithOptions(options, locale);
            return collators[options];
        }

        /// <summary>
        /// A locale's slots: its collators of each options, made when first asked for, then its searches kept (SearchSlots).
        /// The user's locale's, by its name too, are the user's (UserLocale's): .NET keeps one sort handle per sort name, so
        /// the current culture's searches and those of a culture of the same name reuse the same searches (CollationSearch).
        /// </summary>
        internal static nint[] Slots(string? locale)
        {
            nint[] collators;
            if (locale == null)
            {
                _collators ??= new nint[2 * (Mask + 1)];
                collators = _collators;
            }
            else if (locale == UserLocale)
            {
                s_userCollators ??= new nint[2 * (Mask + 1)];
                collators = s_userCollators;
            }
            else
            {
                if (s_localeCollators == null)
                {
                    long outside = Lasting.Begin();
                    s_localeCollators = new NamedTable<nint[]>();
                    Lasting.End(outside);
                }
                var table = s_localeCollators;
                table.Enter();
                try
                {
                    var kept = table.Find(locale);
                    if (kept == null)
                    {
                        kept = CultureData.NamesUserLocale(locale) ? (s_userCollators ??= new nint[2 * (Mask + 1)]) : new nint[2 * (Mask + 1)];
                        table.Set(locale, kept);
                    }
                    collators = kept;
                }
                finally
                {
                    table.Exit();
                }
            }
            return collators;
        }

        /// <summary>ICU's collator of a locale, the root one for none (.NET opens the culture's sort name, the invariant culture's empty).</summary>
        static nint Open(string? locale)
        {
            int status = 0;
            var name = locale == null ? new byte[1] : locale == UserLocale ? CultureData.UserLocaleAscii() : CultureData.Ascii(locale);
            nint collator;
            fixed (byte* start = name) collator = Icu.ucol_open(start, &status);
            if (status > 0) throw new InvalidOperationException("ICU's collation could not be opened (error " + status.ToString() + ").");
            return collator;
        }

        /// <summary>
        /// The collator of options as .NET makes it (CloneCollatorWithOptions): ignoring case is the secondary strength,
        /// ignoring non-spacing marks the primary; below the tertiary strength, rules keep kana and widths apart as the
        /// tertiary strength does, unless they are ignored, and at it, rules make them equal where they are.
        /// </summary>
        static nint WithOptions(int options, string? locale)
        {
            nint baseCollator = locale == null ? 0 : Collator(0, locale);
            bool ignoreCase = (options & IgnoreCase) != 0, ignoreSymbols = (options & IgnoreSymbols) != 0;
            bool ignoreKanaType = (options & IgnoreKanaType) != 0, ignoreWidth = (options & IgnoreWidth) != 0;
            int strength = (options & IgnoreNonSpace) != 0 ? Primary : ignoreCase ? Secondary : baseCollator == 0 ? Tertiary : Icu.ucol_getStrength(baseCollator);
            bool kanaRules = ignoreKanaType ^ strength < Tertiary;
            bool widthRules = ignoreWidth ^ strength < Tertiary;
            int status = 0;
            nint collator;
            if (!kanaRules && !widthRules) collator = Open(locale);
            else
            {
                var rules = new System.Text.StringBuilder();
                // A culture's own rules first, .NET's after them (CloneCollatorWithOptions).
                if (baseCollator != 0)
                {
                    int length = 0;
                    char* own = Icu.ucol_getRules(baseCollator, &length);
                    for (int i = 0; i < length; i++) rules.Append(own[i]);
                }
                if (kanaRules) KanaRules(rules, ignoreKanaType);
                if (widthRules) WidthRules(rules, ignoreWidth, ignoreCase, ignoreSymbols);
                // .NET's terminating rule, without which ICU ignores the last one.
                rules.Append("&a=a");
                var text = rules.ToString();
                Object.Free(rules);
                var chars = text.ToCharArray();
                fixed (char* start = chars) collator = Icu.ucol_openRules(start, chars.Length, Default, strength, 0, &status);
                if (status > 0) throw new InvalidOperationException("ICU's collation could not be made of .NET's rules (error " + status.ToString() + ").");
            }
            if (ignoreSymbols)
            {
                Icu.ucol_setAttribute(collator, AlternateHandling, Shifted, &status);
                // Shifted handling ignores punctuation; .NET's IgnoreSymbols ignores symbols and currency too.
                Icu.ucol_setMaxVariable(collator, CurrencyGroup, &status);
            }
            Icu.ucol_setAttribute(collator, Strength, strength, &status);
            // Below the tertiary strength case differs only at a case level of its own, which .NET keeps unless it ignores case.
            if (strength < Tertiary && !ignoreCase) Icu.ucol_setAttribute(collator, CaseLevel, On, &status);
            if ((options & NumericOrdering) != 0) Icu.ucol_setAttribute(collator, NumericCollation, On, &status);
            return collator;
        }

        /// <summary>Each hiragana and its katakana: equal where kana type is ignored, else the katakana after it.</summary>
        static void KanaRules(System.Text.StringBuilder rules, bool ignoreKanaType)
        {
            const int katakana = 0x30A1 - 0x3041;
            if (ignoreKanaType)
            {
                for (int hiragana = 0x3041; hiragana <= 0x309E; hiragana++)
                    if (hiragana <= 0x3096 || hiragana >= 0x309D) Rule(rules, false, hiragana, '=', hiragana + katakana);
                return;
            }
            // Without the [semi-]voiced sound marks, whose rules would conflict with ICU's own.
            var plain = new int[]
            {
                0x3041, 0x3042, 0x3043, 0x3044, 0x3045, 0x3046, 0x3047, 0x3048, 0x3049, 0x304A, 0x304B, 0x304D, 0x304F, 0x3051, 0x3053,
                0x3055, 0x3057, 0x3059, 0x305B, 0x305D, 0x305F, 0x3061, 0x3063, 0x3064, 0x3066, 0x3068, 0x306A, 0x306B, 0x306C, 0x306D,
                0x306E, 0x306F, 0x3072, 0x3075, 0x3078, 0x307B, 0x307E, 0x307F, 0x3080, 0x3081, 0x3082, 0x3083, 0x3084, 0x3085, 0x3086,
                0x3087, 0x3088, 0x3089, 0x308A, 0x308B, 0x308C, 0x308D, 0x308E, 0x308F, 0x3090, 0x3091, 0x3092, 0x3093, 0x3095, 0x3096, 0x309D,
            };
            for (int i = 0; i < plain.Length; i++) Rule(rules, false, plain[i], '<', plain[i] + katakana);
        }

        /// <summary>
        /// Each halfwidth character and its fullwidth one, and each fullwidth character and its halfwidth one: equal where
        /// width is ignored, else the second after the first (symbols left out where they are ignored); ignoring case, the
        /// fullwidth Latin letters' cases equal again.
        /// </summary>
        static void WidthRules(System.Text.StringBuilder rules, bool ignoreWidth, bool ignoreCase, bool ignoreSymbols)
        {
            var lower = new int[]
            {
                0x0021, 0x0022, 0x0023, 0x0024, 0x0025, 0x0026, 0x0027, 0x0028, 0x0029, 0x002a, 0x002b, 0x002c, 0x002d, 0x002e, 0x002f,
                0x0030, 0x0031, 0x0032, 0x0033, 0x0034, 0x0035, 0x0036, 0x0037, 0x0038, 0x0039, 0x003a, 0x003b, 0x003c, 0x003d, 0x003e,
                0x003f, 0x0040, 0x0041, 0x0042, 0x0043, 0x0044, 0x0045, 0x0046, 0x0047, 0x0048, 0x0049, 0x004a, 0x004b, 0x004c, 0x004d,
                0x004e, 0x004f, 0x0050, 0x0051, 0x0052, 0x0053, 0x0054, 0x0055, 0x0056, 0x0057, 0x0058, 0x0059, 0x005a, 0x005b, 0x005d,
                0x005e, 0x005f, 0x0060, 0x0061, 0x0062, 0x0063, 0x0064, 0x0065, 0x0066, 0x0067, 0x0068, 0x0069, 0x006a, 0x006b, 0x006c,
                0x006d, 0x006e, 0x006f, 0x0070, 0x0071, 0x0072, 0x0073, 0x0074, 0x0075, 0x0076, 0x0077, 0x0078, 0x0079, 0x007a, 0x007b,
                0x007c, 0x007d, 0x007e, 0x00a2, 0x00a3, 0x00ac, 0x00af, 0x00a6, 0x00a5, 0x20a9,
                0x3002, 0x300c, 0x300d, 0x3001, 0x30fb, 0x30f2, 0x30a1, 0x30a3, 0x30a5, 0x30a7, 0x30a9, 0x30e3, 0x30e5, 0x30e7, 0x30c3,
                0x30a2, 0x30a4, 0x30a6, 0x30a8, 0x30aa, 0x30ab, 0x30ad, 0x30af, 0x30b1, 0x30b3, 0x30b5, 0x30b7, 0x30b9, 0x30bb, 0x30bd,
                0x30bf, 0x30c1, 0x30c4, 0x30c6, 0x30c8, 0x30ca, 0x30cb, 0x30cc, 0x30cd, 0x30ce, 0x30cf, 0x30d2, 0x30d5, 0x30d8, 0x30db,
                0x30de, 0x30df, 0x30e0, 0x30e1, 0x30e2, 0x30e4, 0x30e6, 0x30e8, 0x30e9, 0x30ea, 0x30eb, 0x30ec, 0x30ed, 0x30ef, 0x30f3,
                0x3164, 0x3131, 0x3132, 0x3133, 0x3134, 0x3135, 0x3136, 0x3137, 0x3138, 0x3139, 0x313a, 0x313b, 0x313c, 0x313d, 0x313e,
                0x313f, 0x3140, 0x3141, 0x3142, 0x3143, 0x3144, 0x3145, 0x3146, 0x3147, 0x3148, 0x3149, 0x314a, 0x314b, 0x314c, 0x314d,
                0x314e, 0x314f, 0x3150, 0x3151, 0x3152, 0x3153, 0x3154, 0x3155, 0x3156, 0x3157, 0x3158, 0x3159, 0x315a, 0x315b, 0x315c,
                0x315d, 0x315e, 0x315f, 0x3160, 0x3161, 0x3162, 0x3163,
            };
            var higher = new int[]
            {
                0xff01, 0xff02, 0xff03, 0xff04, 0xff05, 0xff06, 0xff07, 0xff08, 0xff09, 0xff0a, 0xff0b, 0xff0c, 0xff0d, 0xff0e, 0xff0f,
                0xff10, 0xff11, 0xff12, 0xff13, 0xff14, 0xff15, 0xff16, 0xff17, 0xff18, 0xff19, 0xff1a, 0xff1b, 0xff1c, 0xff1d, 0xff1e,
                0xff1f, 0xff20, 0xff21, 0xff22, 0xff23, 0xff24, 0xff25, 0xff26, 0xff27, 0xff28, 0xff29, 0xff2a, 0xff2b, 0xff2c, 0xff2d,
                0xff2e, 0xff2f, 0xff30, 0xff31, 0xff32, 0xff33, 0xff34, 0xff35, 0xff36, 0xff37, 0xff38, 0xff39, 0xff3a, 0xff3b, 0xff3d,
                0xff3e, 0xff3f, 0xff40, 0xff41, 0xff42, 0xff43, 0xff44, 0xff45, 0xff46, 0xff47, 0xff48, 0xff49, 0xff4a, 0xff4b, 0xff4c,
                0xff4d, 0xff4e, 0xff4f, 0xff50, 0xff51, 0xff52, 0xff53, 0xff54, 0xff55, 0xff56, 0xff57, 0xff58, 0xff59, 0xff5a, 0xff5b,
                0xff5c, 0xff5d, 0xff5e, 0xffe0, 0xffe1, 0xffe2, 0xffe3, 0xffe4, 0xffe5, 0xffe6,
                0xff61, 0xff62, 0xff63, 0xff64, 0xff65, 0xff66, 0xff67, 0xff68, 0xff69, 0xff6a, 0xff6b, 0xff6c, 0xff6d, 0xff6e, 0xff6f,
                0xff71, 0xff72, 0xff73, 0xff74, 0xff75, 0xff76, 0xff77, 0xff78, 0xff79, 0xff7a, 0xff7b, 0xff7c, 0xff7d, 0xff7e, 0xff7f,
                0xff80, 0xff81, 0xff82, 0xff83, 0xff84, 0xff85, 0xff86, 0xff87, 0xff88, 0xff89, 0xff8a, 0xff8b, 0xff8c, 0xff8d, 0xff8e,
                0xff8f, 0xff90, 0xff91, 0xff92, 0xff93, 0xff94, 0xff95, 0xff96, 0xff97, 0xff98, 0xff99, 0xff9a, 0xff9b, 0xff9c, 0xff9d,
                0xffa0, 0xffa1, 0xffa2, 0xffa3, 0xffa4, 0xffa5, 0xffa6, 0xffa7, 0xffa8, 0xffa9, 0xffaa, 0xffab, 0xffac, 0xffad, 0xffae,
                0xffaf, 0xffb0, 0xffb1, 0xffb2, 0xffb3, 0xffb4, 0xffb5, 0xffb6, 0xffb7, 0xffb8, 0xffb9, 0xffba, 0xffbb, 0xffbc, 0xffbd,
                0xffbe, 0xffc2, 0xffc3, 0xffc4, 0xffc5, 0xffc6, 0xffc7, 0xffca, 0xffcb, 0xffcc, 0xffcd, 0xffce, 0xffcf, 0xffd2, 0xffd3,
                0xffd4, 0xffd5, 0xffd6, 0xffd7, 0xffda, 0xffdb, 0xffdc,
            };
            char relation = ignoreWidth ? '=' : '<';
            for (int i = 0; i < lower.Length; i++)
            {
                // ICU's rules reserve ASCII punctuation, which is escaped.
                int c = lower[i];
                bool escaped = c >= 0x21 && c <= 0x2F || c >= 0x3A && c <= 0x40 || c >= 0x5B && c <= 0x60 || c >= 0x7B && c <= 0x7E;
                bool symbol = escaped || higher[i] >= 0xFFE0 && higher[i] <= 0xFFE6 || higher[i] >= 0xFF61 && higher[i] <= 0xFF65;
                if (!(ignoreSymbols && !ignoreWidth && symbol)) Rule(rules, escaped, c, relation, higher[i]);
            }
            if (ignoreCase && !ignoreWidth)
                for (int upper = 0xFF21; upper <= 0xFF3A; upper++) Rule(rules, false, upper + 0xFF41 - 0xFF21, '=', upper);
        }

        /// <summary>One rule: &amp;first relation second, the first escaped with a backslash where asked.</summary>
        static void Rule(System.Text.StringBuilder rules, bool escaped, int first, char relation, int second)
        {
            rules.Append('&');
            if (escaped) rules.Append((char)0x5C);
            rules.Append((char)first);
            rules.Append(relation);
            rules.Append((char)second);
        }
    }
}
