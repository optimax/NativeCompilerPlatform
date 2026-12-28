// The data of cultures (TO-DO "Native C#: Cultures"), as .NET's CultureData and CalendarData read it on Windows: from
// Windows' own icu.dll, the library .NET 10 loads for every culture's data, with the calls .NET's
// System.Globalization.Native makes of it (pal_locale.c, pal_localeStringData.c, pal_localeNumberData.c,
// pal_calendarData.c) and the fixups its managed side makes of what they give (CultureData.Icu.cs, CalendarData.Icu.cs);
// and for the user's default culture made with user overrides, the values Windows lets the user change from NLS
// (GetLocaleInfoEx), as .NET reads them there (CultureData.Windows.cs). What .NET keeps in tables of its own rather than
// asking ICU (IcuLocaleData: the Windows three-letter names, the code pages, the list separators, a neutral culture's
// specific culture) is in CultureTables.cs. Each value is read when first asked for and kept.
#nullable enable

namespace NativeCore
{
    using System;

    sealed unsafe class CultureData
    {
        // ICU's capacities, error codes and enumerations (uloc.h, utypes.h, unum.h, udat.h, ucal.h, uldnames.h).
        internal const int FullNameCapacity = 157;
        const int LanguageCapacity = 12;
        const int BufferOverflowError = 15, StringNotTerminatedWarning = -124, UsingDefaultWarning = -127;
        const int NumberDecimal = 1, NumberCurrency = 2, NumberPercent = 3;
        const int DecimalSeparatorSymbol = 0, GroupingSeparatorSymbol = 1, PercentSymbolSymbol = 3, ZeroDigitSymbol = 4, MinusSignSymbol = 6,
            PlusSignSymbol = 7, CurrencySymbolSymbol = 8, MonetarySeparatorSymbol = 10, PerMillSymbol = 12, InfinitySymbol = 14, NaNSymbolSymbol = 15,
            MonetaryGroupingSeparatorSymbol = 17, OneDigitSymbol = 18, NineDigitSymbol = 26;
        const int MaxFractionDigits = 6, GroupingSize = 10, SecondaryGroupingSize = 15;
        const int DateFull = 0, DateLong = 1, DateMedium = 2, DateShort = 3, DateNone = -1;
        internal const int Eras = 0, Months = 1, ShortMonths = 2, AmPms = 5, StandaloneMonths = 10, StandaloneShortMonths = 11,
            StandaloneWeekdays = 13, StandaloneShortWeekdays = 14, StandaloneNarrowWeekdays = 15;
        const int FirstDayOfWeekAttribute = 1, MinimalDaysInFirstWeek = 2;

        // .NET's CultureInfo.LOCALE_CUSTOM_UNSPECIFIED and LocaleNameMaxLength.
        internal const int CustomUnspecified = 0x1000;
        const int NameMaxLength = 85;

        // NLS's LCTYPEs (winnls.h), which .NET's LocaleStringData and LocaleNumberData are.
        const uint LocaleSList = 0x0C, LocaleSDecimal = 0x0E, LocaleSThousand = 0x0F, LocaleSGrouping = 0x10, LocaleIDigits = 0x11,
            LocaleSNativeDigits = 0x13, LocaleSCurrency = 0x14, LocaleSMonDecimalSep = 0x16, LocaleSMonThousandSep = 0x17, LocaleSMonGrouping = 0x18,
            LocaleICurrDigits = 0x19, LocaleICurrency = 0x1B, LocaleINegCurr = 0x1C, LocaleSShortDate = 0x1F, LocaleSLongDate = 0x20,
            LocaleS1159 = 0x28, LocaleS2359 = 0x29, LocaleSPositiveSign = 0x50, LocaleSNegativeSign = 0x51, LocaleSName = 0x5C,
            LocaleSShortTime = 0x79, LocaleINegNumber = 0x1010, LocaleSTimeFormat = 0x1003, LocaleSYearMonth = 0x1006,
            LocaleIFirstDayOfWeek = 0x100C, LocaleIFirstWeekOfYear = 0x100D, LocaleIDigitSubstitution = 0x1014;
        const uint LocaleReturnNumber = 0x20000000, LocaleNoUserOverride = 0x80000000;

        /// <summary>The name the culture reports (.NET's _sName), its real name (_sRealName) and ICU's (_sWindowsName).</summary>
        internal string Name;
        internal string RealName;
        internal string WindowsName;
        /// <summary>Whether NLS gives the values the user can change: the user's default culture, made with user overrides.</summary>
        internal bool UseOverrides;
        internal bool UseUserOverride;
        internal bool Neutral;
        internal int Lcid;
        internal string SpecificName = "";
        /// <summary>The ICU locale id the queries pass, null-terminated: uloc_getName of the Windows name.</summary>
        byte[] _locale;

        string? _parentName, _iso2, _iso3, _country, _englishName, _nativeName, _englishLanguage, _nativeLanguage, _englishCountry, _nativeCountry;
        int _readingLayout = -1;
        int[]? _calendars;

        CultureData(string name, byte[] locale)
        {
            Name = name;
            RealName = name;
            WindowsName = name;
            _locale = locale;
        }

        // ---- Creation, as .NET's CultureData.CreateCultureData and InitIcuCultureDataCore ----

        /// <summary>A culture's data by its name, or null where .NET finds none.</summary>
        internal static CultureData? Create(string cultureName, bool useUserOverride)
        {
            // The deprecated ids zh-CHS and zh-CHT, the data of zh-Hans and zh-Hant under their own names (InitCompatibilityCultureData).
            string lower = Lower(cultureName);
            string? compatible = lower == "zh-chs" ? "zh-Hans" : lower == "zh-cht" ? "zh-Hant" : null;
            var culture = Init(compatible ?? cultureName);
            if (culture == null) return null;
            if (compatible != null)
            {
                culture.Name = lower == "zh-chs" ? "zh-CHS" : "zh-CHT";
                culture._parentName = compatible;
                culture.Neutral = false;
                culture.SpecificName = culture.Name;
            }
            culture.UseUserOverride = useUserOverride;
            culture.UseOverrides = useUserOverride && IsUserDefaultLocale(culture.WindowsName);
            return culture;
        }

        static CultureData? Init(string realName)
        {
            if (!IsValidName(realName, out int underscore)) return null;
            // An alternate sort order (de-DE_phoneb) is ICU's collation keyword, which the core does not take.
            if (underscore > 0) return null;
            var canonical = LocaleId(realName, true);
            if (canonical == null) return null;
            string windowsName = FixedName(canonical);
            var locale = LocaleId(windowsName, false);
            if (locale == null) return null;
            var culture = new CultureData(windowsName, locale);
            culture.RealName = windowsName;
            // .NET's LCIDs are its table's (IcuLocaleData), not ICU's.
            culture.Lcid = CultureTables.Lcid(windowsName);
            culture.Neutral = culture.TwoLetterIsoCountryName.Length == 0;
            culture.SpecificName = culture.Neutral ? CultureTables.SpecificCultureName(windowsName) ?? "" : windowsName;
            return culture;
        }

        /// <summary>.NET's IsValidCultureName: letters, digits, and single '-' or '_' between them, one '_' at most.</summary>
        static bool IsValidName(string subject, out int underscore)
        {
            underscore = -1;
            if (subject.Length == 0) return true;
            if (subject.Length == 1 || subject.Length > NameMaxLength) return false;
            bool seenUnderscore = false;
            for (int i = 0; i < subject.Length; i++)
            {
                char c = subject[i];
                bool letter = c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9';
                if (letter) continue;
                if (c != '-' && c != '_') return false;
                if (i == 0 || i == subject.Length - 1) return false;
                if (subject[i - 1] == '_' || subject[i - 1] == '-') return false;
                if (c == '_')
                {
                    if (seenUnderscore) return false;
                    seenUnderscore = true;
                    underscore = i;
                }
            }
            return true;
        }

        internal static string Lower(string s)
        {
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++) chars[i] = s[i] >= 'A' && s[i] <= 'Z' ? (char)(s[i] + 32) : s[i];
            return new string(chars);
        }

        /// <summary>
        /// .NET's GetLocale (pal_locale.c): the name's chars as ICU's, canonicalized or only normalized (uloc_canonicalize,
        /// uloc_getName), null where ICU fails or its language part does not fit.
        /// </summary>
        internal static byte[]? LocaleId(string name, bool canonicalize)
        {
            var temp = new byte[FullNameCapacity];
            for (int i = 0; i < FullNameCapacity - 1 && i < name.Length; i++)
            {
                char c = name[i];
                if (c > 0x7F) return null;
                temp[i] = (byte)c;
                if (c == 0) break;
            }
            var result = new byte[FullNameCapacity];
            int status = 0;
            fixed (byte* source = temp)
            fixed (byte* target = result)
            {
                if (canonicalize) Icu.uloc_canonicalize(source, target, FullNameCapacity, &status);
                else Icu.uloc_getName(source, target, FullNameCapacity, &status);
                if (status > 0) return null;
                var language = new byte[LanguageCapacity];
                fixed (byte* part = language) Icu.uloc_getLanguage(source, part, LanguageCapacity, &status);
                if (status == BufferOverflowError || status == StringNotTerminatedWarning || status > 0) return null;
            }
            return result;
        }

        /// <summary>.NET's FixupLocaleName: ICU's name with '-' for '_', up to its keywords.</summary>
        static string FixedName(byte[] id)
        {
            int length = 0;
            while (length < id.Length && id[length] != 0 && id[length] != (byte)'@') length++;
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = id[i] == (byte)'_' ? '-' : (char)id[i];
            return new string(chars);
        }

        /// <summary>A null-terminated ASCII copy of a string, as ICU takes names.</summary>
        internal static byte[] Ascii(string s)
        {
            var bytes = new byte[s.Length + 1];
            for (int i = 0; i < s.Length; i++) bytes[i] = (byte)s[i];
            return bytes;
        }

        /// <summary>An array's first byte's address: the arrays passed here are kept alive by their owners, and the core does not move objects.</summary>
        static byte* Pin(byte[] bytes)
        {
            fixed (byte* start = bytes) return start;
        }

        /// <summary>A C string's chars as a string.</summary>
        static string FromAscii(byte* s)
        {
            if (s == null) return "";
            int length = 0;
            while (s[length] != 0) length++;
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = (char)s[i];
            return new string(chars);
        }

        /// <summary>A UTF-16 buffer's text up to its terminating zero or its length.</summary>
        static string FromChars(char[] buffer, int length)
        {
            int end = 0;
            while (end < length && end < buffer.Length && buffer[end] != (char)0) end++;
            return new string(buffer, 0, end);
        }

#if UNIX
        static string MacLocaleFromEnv()
        {
            var raw = StaticEnvironmentMembers.GetEnvironmentVariable("LC_ALL")
                ?? StaticEnvironmentMembers.GetEnvironmentVariable("LC_CTYPE")
                ?? StaticEnvironmentMembers.GetEnvironmentVariable("LANG");
            if (string.IsNullOrEmpty(raw)) return "";
            int cut = raw.IndexOf('.');
            if (cut >= 0) raw = raw.Substring(0, cut);
            int at = raw.IndexOf('@');
            if (at >= 0) raw = raw.Substring(0, at);
            if (raw == "C" || raw == "POSIX") return "";
            return raw.Replace('_', '-');
        }

        internal static string? UserDefaultLocaleName()
        {
            if (s_userDefault == null) s_userDefault = MacLocaleFromEnv();
            return s_userDefault.Length == 0 ? null : s_userDefault;
        }

        static string? s_userDefault;

        internal static bool IsUserDefaultLocale(string name) => string.Equals(MacLocaleFromEnv(), name, StringComparison.Ordinal);

        internal static string? ReadUserDefaultLocaleName()
        {
            var name = MacLocaleFromEnv();
            return name.Length > 0 ? name : null;
        }

        internal static byte[] UserLocaleAscii()
        {
            var name = MacLocaleFromEnv();
            if (name.Length == 0) return new byte[1];
            var bytes = new byte[name.Length + 1];
            for (int i = 0; i < name.Length; i++) bytes[i] = (byte)name[i];
            return bytes;
        }

        internal static bool UserLocaleIsTurkish()
        {
            var name = MacLocaleFromEnv();
            if (name.Length < 2) return false;
            bool language = name[0] == 't' && name[1] == 'r' || name[0] == 'a' && name[1] == 'z';
            return language && (name.Length == 2 || name[2] == '-');
        }

        internal static bool UserLocaleIsEnglish()
        {
            var name = MacLocaleFromEnv();
            if (name.Length == 0) return true;
            return name.Length >= 2 && name[0] == 'e' && name[1] == 'n' && (name.Length == 2 || name[2] == '-');
        }

        internal static bool NamesUserLocale(string locale) => string.Equals(MacLocaleFromEnv(), locale, StringComparison.OrdinalIgnoreCase);
#else
        /// <summary>The user's default locale's name (GetUserDefaultLocaleName), as .NET's UserDefaultLocaleName.</summary>
        internal static string? UserDefaultLocaleName()
        {
            if (s_userDefault == null)
            {
                var buffer = new char[NameMaxLength];
                int length;
                fixed (char* start = buffer) length = Kernel32.GetUserDefaultLocaleName(start, NameMaxLength);
                s_userDefault = length > 0 ? FromChars(buffer, length) : "";
            }
            return s_userDefault.Length == 0 ? null : s_userDefault;
        }

        static string? s_userDefault;

        /// <summary>
        /// Whether a name is the user's default locale's (.NET compares it with UserDefaultLocaleName), read into the stack each
        /// time, so that a culture's data made and dropped keeps nothing of the user's.
        /// </summary>
        internal static bool IsUserDefaultLocale(string name)
        {
            char* user = stackalloc char[NameMaxLength];
            // The length counts the terminating null.
            int length = Kernel32.GetUserDefaultLocaleName(user, NameMaxLength) - 1;
            if (length != name.Length) return false;
            for (int i = 0; i < length; i++)
                if (user[i] != name[i]) return false;
            return true;
        }

        /// <summary>The user's default locale's name, read anew and not kept (UserDefaultLocaleName keeps it); null without one.</summary>
        internal static string? ReadUserDefaultLocaleName()
        {
            var buffer = new char[NameMaxLength];
            int length;
            fixed (char* start = buffer) length = Kernel32.GetUserDefaultLocaleName(start, NameMaxLength);
            return length > 1 ? FromChars(buffer, length) : null;
        }

        /// <summary>The user's default locale's name as ICU's collation takes it (.NET opens the culture's sort name), zero-terminated ASCII, read without making a string.</summary>
        internal static byte[] UserLocaleAscii()
        {
            char* name = stackalloc char[NameMaxLength];
            // The length counts the terminating null; without a name, the root's empty one.
            int length = Kernel32.GetUserDefaultLocaleName(name, NameMaxLength);
            var bytes = new byte[length > 0 ? length : 1];
            for (int i = 0; i < length - 1; i++) bytes[i] = (byte)name[i];
            return bytes;
        }

        /// <summary>
        /// Whether the user's default locale's language is Turkish or Azeri (tr or az, the cultures whose casing of i is not the
        /// invariant culture's), read into the stack without making a string.
        /// </summary>
        internal static bool UserLocaleIsTurkish()
        {
            char* name = stackalloc char[NameMaxLength];
            // The length counts the terminating null.
            int length = Kernel32.GetUserDefaultLocaleName(name, NameMaxLength);
            if (length < 3) return false;
            bool language = name[0] == 't' && name[1] == 'r' || name[0] == 'a' && name[1] == 'z';
            return language && (length == 3 || name[2] == '-');
        }

        /// <summary>
        /// Whether .NET's ASCII fast paths apply to the user's default locale's searches (CollationSearch.AsciiOrdinal: no
        /// name, or the language English), read into the stack without making a string.
        /// </summary>
        internal static bool UserLocaleIsEnglish()
        {
            char* name = stackalloc char[NameMaxLength];
            // The length counts the terminating null; without a name, the root's empty one.
            int length = Kernel32.GetUserDefaultLocaleName(name, NameMaxLength);
            if (length <= 1) return true;
            return length >= 3 && name[0] == 'e' && name[1] == 'n' && (length == 3 || name[2] == '-');
        }

        /// <summary>Whether a Windows locale name is the user's default locale's, ignoring the case of ASCII letters, read into the stack.</summary>
        internal static bool NamesUserLocale(string locale)
        {
            char* name = stackalloc char[NameMaxLength];
            // The length counts the terminating null.
            int length = Kernel32.GetUserDefaultLocaleName(name, NameMaxLength) - 1;
            if (length != locale.Length) return false;
            for (int i = 0; i < length; i++)
            {
                int a = name[i], b = locale[i];
                if (a >= 'A' && a <= 'Z') a += 0x20;
                if (b >= 'A' && b <= 'Z') b += 0x20;
                if (a != b) return false;
            }
            return true;
        }
#endif

        internal static void ClearUserDefault() => s_userDefault = null;

        // ---- ICU's strings, as GlobalizationNative_GetLocaleInfoString gives them, and NLS's ----

        /// <summary>A display name of the locale in another locale's language (uloc_getDisplay*), or empty where ICU fails.</summary>
        string Display(int kind, string? inLocale)
        {
            var buffer = new char[FullNameCapacity];
            var displayLocale = inLocale == null ? _locale : (LocaleId(inLocale, false) ?? new byte[1]);
            int status = 0;
            fixed (char* target = buffer)
            fixed (byte* locale = _locale)
            fixed (byte* display = displayLocale)
            {
                if (kind == 0) Icu.uloc_getDisplayName(locale, display, target, FullNameCapacity, &status);
                else if (kind == 1) Icu.uloc_getDisplayLanguage(locale, display, target, FullNameCapacity, &status);
                else Icu.uloc_getDisplayCountry(locale, display, target, FullNameCapacity, &status);
                if (status == UsingDefaultWarning)
                {
                    // .NET's DEFAULT_LOCALE_NAME, where the UI locale has no names.
                    status = 0;
                    var english = Ascii("en_US");
                    fixed (byte* fallback = english)
                    {
                        if (kind == 0) Icu.uloc_getDisplayName(locale, fallback, target, FullNameCapacity, &status);
                        else if (kind == 1) Icu.uloc_getDisplayLanguage(locale, fallback, target, FullNameCapacity, &status);
                        else Icu.uloc_getDisplayCountry(locale, fallback, target, FullNameCapacity, &status);
                    }
                }
            }
            return status > 0 ? "" : FromChars(buffer, FullNameCapacity);
        }

        /// <summary>A number format's symbol (unum_getSymbol of the decimal format), or empty where ICU fails.</summary>
        string Symbol(int symbol)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.unum_open(NumberDecimal, null, 0, locale, 0, &status);
            var buffer = new char[FullNameCapacity];
            fixed (char* target = buffer) Icu.unum_getSymbol(format, symbol, target, FullNameCapacity, &status);
            Icu.unum_close(format);
            return status > 0 ? "" : FromChars(buffer, FullNameCapacity);
        }

        /// <summary>An attribute of a number format of a style (unum_getAttribute), or the fallback where ICU fails.</summary>
        int NumberAttribute(int style, int attribute, int fallback)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.unum_open(style, null, 0, locale, 0, &status);
            if (status > 0) return fallback;
            int value = Icu.unum_getAttribute(format, attribute);
            Icu.unum_close(format);
            return value;
        }

        /// <summary>NLS's string of an LCTYPE for the locale (Windows only; empty on macOS).</summary>
        string Nls(uint lctype)
        {
#if UNIX
            return "";
#else
            if (!UseOverrides) lctype |= LocaleNoUserOverride;
            var name = WindowsName.ToCharArray();
            var nameZ = new char[name.Length + 1];
            for (int i = 0; i < name.Length; i++) nameZ[i] = name[i];
            var buffer = new char[256];
            int length;
            fixed (char* locale = nameZ)
            fixed (char* target = buffer) length = Kernel32.GetLocaleInfoEx(locale, lctype, target, 256);
            return length <= 0 ? "" : FromChars(buffer, length);
#endif
        }

        /// <summary>NLS's number of an LCTYPE (Windows only; 0 on macOS).</summary>
        int NlsNumber(uint lctype)
        {
#if UNIX
            return 0;
#else
            if (!UseOverrides) lctype |= LocaleNoUserOverride;
            var nameZ = new char[WindowsName.Length + 1];
            for (int i = 0; i < WindowsName.Length; i++) nameZ[i] = WindowsName[i];
            int value = 0;
            fixed (char* locale = nameZ) Kernel32.GetLocaleInfoEx(locale, lctype | LocaleReturnNumber, (char*)&value, 2);
            return value;
#endif
        }

        // ---- Names ----

        internal string TwoLetterIsoCountryName
        {
            get
            {
                if (_country == null)
                {
                    var buffer = new byte[FullNameCapacity];
                    int status = 0;
                    fixed (byte* locale = _locale)
                    fixed (byte* target = buffer) Icu.uloc_getCountry(locale, target, FullNameCapacity, &status);
                    _country = status > 0 ? "" : FromAscii(Pin(buffer));
                }
                return _country;
            }
        }

        internal string ParentName
        {
            get
            {
                if (_parentName == null)
                {
                    var buffer = new byte[FullNameCapacity];
                    int status = 0;
                    var real = LocaleId(RealName, false) ?? _locale;
                    fixed (byte* locale = real)
                    fixed (byte* target = buffer) Icu.uloc_getParent(locale, target, FullNameCapacity, &status);
                    _parentName = status > 0 ? "" : FixedName(buffer);
                }
                return _parentName;
            }
        }

        internal string TwoLetterIsoLanguageName
        {
            get
            {
                if (_iso2 == null)
                {
                    var buffer = new byte[FullNameCapacity];
                    int status = 0;
                    fixed (byte* locale = _locale)
                    fixed (byte* target = buffer) Icu.uloc_getLanguage(locale, target, FullNameCapacity, &status);
                    _iso2 = status > 0 ? "" : FromAscii(Pin(buffer));
                }
                return _iso2;
            }
        }

        internal string ThreeLetterIsoLanguageName
        {
            get
            {
                if (_iso3 == null) fixed (byte* locale = _locale) _iso3 = FromAscii(Icu.uloc_getISO3Language(locale));
                return _iso3;
            }
        }

        internal string ThreeLetterIsoCountryName
        {
            get
            {
                fixed (byte* locale = _locale) return FromAscii(Icu.uloc_getISO3Country(locale));
            }
        }

        internal string EnglishLanguageName => _englishLanguage ??= Display(1, "en");
        internal string NativeLanguageName => _nativeLanguage ??= Display(1, null);
        internal string EnglishCountryName => _englishCountry ??= Display(2, "en");
        internal string NativeCountryName => _nativeCountry ??= Display(2, null);

        /// <summary>.NET's EnglishName: a neutral culture's language name, else ICU's display name in English.</summary>
        internal string EnglishName
        {
            get
            {
                if (_englishName == null)
                {
                    string name;
                    if (Neutral) name = Display(0, "en");
                    else
                    {
                        name = Display(0, "en");
                        if (name.Length == 0)
                            name = EnglishLanguageName.EndsWith(')')
                                ? EnglishLanguageName.Substring(0, EnglishLanguageName.Length - 1) + ", " + EnglishCountryName + ")"
                                : EnglishLanguageName + " (" + EnglishCountryName + ")";
                    }
                    _englishName = name;
                }
                return _englishName;
            }
        }

        /// <summary>.NET's NativeName: a neutral culture's language name in itself, else ICU's display name in itself.</summary>
        internal string NativeName
        {
            get
            {
                if (_nativeName == null)
                {
                    string name;
                    if (Neutral) name = Display(0, null);
                    else
                    {
                        name = Display(0, null);
                        if (name.Length == 0) name = NativeLanguageName + " (" + NativeCountryName + ")";
                    }
                    _nativeName = name;
                }
                return _nativeName;
            }
        }

        /// <summary>.NET's DisplayName: ICU's display name in the UI culture's language, a neutral one's language name where there is none.</summary>
        internal string DisplayName(string uiCultureName)
        {
            string name = Display(0, uiCultureName);
            if (name.Length == 0 && Neutral) name = Display(1, uiCultureName);
            return name;
        }

        /// <summary>Whether the culture's writing runs right to left (uloc_getCharacterOrientation).</summary>
        internal bool IsRightToLeft
        {
            get
            {
                if (_readingLayout < 0)
                {
                    int status = 0;
                    int orientation;
                    fixed (byte* locale = _locale) orientation = Icu.uloc_getCharacterOrientation(locale, &status);
                    _readingLayout = status <= 0 && orientation == 1 ? 1 : 0;
                }
                return _readingLayout == 1;
            }
        }

        /// <summary>
        /// The list separator: NLS's for the user's culture with overrides, else .NET's table's (IcuLocaleData), "," for a
        /// culture it does not list.
        /// </summary>
        internal string ListSeparator => UseOverrides ? Nls(LocaleSList) : CultureTables.ListSeparator(RealName);

        // ---- Number formats ----

        /// <summary>The number format's values, as .NET's GetNFIValues gives them.</summary>
        internal void FillNumberFormat(NativeNumberFormatInfo nfi)
        {
            if (UseOverrides)
            {
                nfi.PositiveSign = Nls(LocaleSPositiveSign);
                nfi.NegativeSign = Nls(LocaleSNegativeSign);
                nfi.NumberDecimalSeparator = Nls(LocaleSDecimal);
                nfi.NumberGroupSeparator = Nls(LocaleSThousand);
                nfi.CurrencyGroupSeparator = Nls(LocaleSMonThousandSep);
                nfi.CurrencyDecimalSeparator = Nls(LocaleSMonDecimalSep);
                nfi.CurrencySymbol = Nls(LocaleSCurrency);
                nfi.NumberDecimalDigits = NlsNumber(LocaleIDigits);
                nfi.CurrencyDecimalDigits = NlsNumber(LocaleICurrDigits);
                nfi.CurrencyPositivePattern = NlsNumber(LocaleICurrency);
                nfi.CurrencyNegativePattern = NlsNumber(LocaleINegCurr);
                nfi.NumberNegativePattern = NlsNumber(LocaleINegNumber);
                nfi.NativeDigits = Digits(Nls(LocaleSNativeDigits));
                nfi.DigitSubstitution = NlsNumber(LocaleIDigitSubstitution);
                nfi.NumberGroupSizes = Win32Groups(Nls(LocaleSGrouping));
                nfi.CurrencyGroupSizes = Win32Groups(Nls(LocaleSMonGrouping));
            }
            else
            {
                nfi.PositiveSign = Symbol(PlusSignSymbol);
                nfi.NegativeSign = Symbol(MinusSignSymbol);
                nfi.NumberDecimalSeparator = Symbol(DecimalSeparatorSymbol);
                nfi.NumberGroupSeparator = Symbol(GroupingSeparatorSymbol);
                nfi.CurrencyGroupSeparator = Symbol(MonetaryGroupingSeparatorSymbol);
                nfi.CurrencyDecimalSeparator = Symbol(MonetarySeparatorSymbol);
                nfi.CurrencySymbol = Symbol(CurrencySymbolSymbol);
                nfi.NumberDecimalDigits = NumberAttribute(NumberDecimal, MaxFractionDigits, 0);
                nfi.CurrencyDecimalDigits = NumberAttribute(NumberCurrency, MaxFractionDigits, 0);
                nfi.CurrencyPositivePattern = NumericPattern(NumberCurrency, false, PositiveCurrencyPatterns(), 0);
                nfi.CurrencyNegativePattern = NumericPattern(NumberCurrency, true, NegativeCurrencyPatterns(), 0);
                nfi.NumberNegativePattern = NumericPattern(NumberDecimal, true, NegativeNumberPatterns(), 1);
                nfi.NativeDigits = DigitSymbols();
                nfi.DigitSubstitution = DigitSubstitutionOf(RealName);
                nfi.NumberGroupSizes = Groups(NumberDecimal);
                nfi.CurrencyGroupSizes = Groups(NumberCurrency);
            }
            nfi.PercentNegativePattern = NumericPattern(NumberPercent, true, NegativePercentPatterns(), 0);
            nfi.PercentPositivePattern = NumericPattern(NumberPercent, false, PositivePercentPatterns(), 0);
            nfi.PercentSymbol = Symbol(PercentSymbolSymbol);
            nfi.PerMilleSymbol = Symbol(PerMillSymbol);
            // ICU has no negative infinity: .NET writes the negative sign before the infinity.
            nfi.PositiveInfinitySymbol = Symbol(InfinitySymbol);
            nfi.NegativeInfinitySymbol = Symbol(MinusSignSymbol) + nfi.PositiveInfinitySymbol;
            nfi.NaNSymbol = Symbol(NaNSymbolSymbol);
            nfi.PercentDecimalDigits = nfi.NumberDecimalDigits;
            nfi.PercentDecimalSeparator = nfi.NumberDecimalSeparator;
            nfi.PercentGroupSizes = nfi.NumberGroupSizes;
            nfi.PercentGroupSeparator = nfi.NumberGroupSeparator;
            if (nfi.PositiveSign == null || nfi.PositiveSign.Length == 0) nfi.PositiveSign = "+";
            if (nfi.CurrencyDecimalSeparator == null || nfi.CurrencyDecimalSeparator.Length == 0) nfi.CurrencyDecimalSeparator = nfi.NumberDecimalSeparator;
        }

        static string[] Digits(string digits)
        {
            var result = new string[10];
            for (int i = 0; i < 10; i++) result[i] = i < digits.Length ? digits[i].ToString() : ((char)('0' + i)).ToString();
            return result;
        }

        /// <summary>The ten digit symbols, as .NET's LocaleString_Digits reads them (a supplementary digit as its two chars).</summary>
        string[] DigitSymbols()
        {
            var digits = new string[10];
            for (int i = 0; i < 10; i++) digits[i] = Symbol(i == 0 ? ZeroDigitSymbol : OneDigitSymbol + i - 1);
            return digits;
        }

        /// <summary>.NET's IcuGetDigitSubstitution: by the language, National for a few, Context for Arabic scripts, else None.</summary>
        static int DigitSubstitutionOf(string name) => CultureTables.DigitSubstitution(name);

        /// <summary>A style's group sizes, the primary and the secondary one if there is one (GetLocaleInfoGroupingSizes).</summary>
        int[] Groups(int style)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.unum_open(style, null, 0, locale, 0, &status);
            int primary = 0, secondary = 0;
            if (status <= 0)
            {
                primary = Icu.unum_getAttribute(format, GroupingSize);
                secondary = Icu.unum_getAttribute(format, SecondaryGroupingSize);
                Icu.unum_close(format);
            }
            return secondary == 0 ? new int[] { primary } : new int[] { primary, secondary };
        }

        /// <summary>.NET's ConvertWin32GroupString: "3;2;0" as group sizes.</summary>
        static int[] Win32Groups(string win32)
        {
            if (win32.Length == 0) return new int[] { 3 };
            if (win32[0] == '0') return new int[] { 0 };
            int[] values;
            if (win32.EndsWith(";0", StringComparison.Ordinal)) values = new int[(win32.Length - 1) / 2];
            else
            {
                values = new int[win32.Length / 2 + 2];
                values[values.Length - 1] = 0;
            }
            for (int i = 0, j = 0; i < win32.Length && j < values.Length; i += 2, j++)
            {
                if (win32[i] < '1' || win32[i] > '9') return new int[] { 3 };
                values[j] = win32[i] - '0';
            }
            return values;
        }

        static string[] PositiveCurrencyPatterns() => new string[] { "Cn", "nC", "C n", "n C" };
        static string[] NegativeCurrencyPatterns() => new string[] { "(Cn)", "-Cn", "C-n", "Cn-", "(nC)", "-nC", "n-C", "nC-", "-n C", "-C n", "n C-", "C n-", "C -n", "n- C", "(C n)", "(n C)", "C- n" };
        static string[] PositivePercentPatterns() => new string[] { "n %", "n%", "%n", "% n" };
        static string[] NegativePercentPatterns() => new string[] { "-n %", "-n%", "-%n", "%-n", "%n-", "n-%", "n%-", "-% n", "n %-", "% n-", "% -n", "n- %" };
        static string[] NegativeNumberPatterns() => new string[] { "(n)", "-n", "- n", "n-", "n -" };

        /// <summary>
        /// .NET's GetNumericPattern: ICU's pattern of a style (unum_toPattern), normalized to .NET's letters (C the currency,
        /// n the number, the minus and parentheses, '%', one space), and its index among .NET's patterns; the fallback where none matches.
        /// </summary>
        int NumericPattern(int style, bool negative, string[] patterns, int fallback)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.unum_open(style, null, 0, locale, 0, &status);
            if (status > 0) return fallback;
            var buffer = new char[FullNameCapacity];
            int length;
            fixed (char* target = buffer) length = Icu.unum_toPattern(format, 0, target, FullNameCapacity, &status);
            Icu.unum_close(format);
            if (status > 0) return fallback;
            string normalized = NormalizedPattern(FromChars(buffer, length), negative);
            if (normalized.Length == 0 || normalized.Length >= 6) return fallback;
            for (int i = 0; i < patterns.Length; i++)
                if (patterns[i] == normalized) return i;
            return fallback;
        }

        /// <summary>.NET's NormalizeNumericPattern.</summary>
        static string NormalizedPattern(string pattern, bool negative)
        {
            int start = 0, end = pattern.Length - 1;
            int negativeStart = -1;
            for (int i = 0; i < pattern.Length; i++)
                if (pattern[i] == ';') negativeStart = i;
            if (negativeStart >= 0)
            {
                if (negative) start = negativeStart + 1;
                else end = negativeStart - 1;
            }
            bool minusAdded = false;
            for (int i = start; i <= end; i++)
            {
                char ch = pattern[i];
                if (ch == '-' || ch == '(' || ch == ')') { minusAdded = true; break; }
            }
            var text = new System.Text.StringBuilder();
            if (negative && !minusAdded) text.Append('-');
            bool digitAdded = false, currencyAdded = false, spaceAdded = false;
            for (int i = start; i <= end; i++)
            {
                char ch = pattern[i];
                switch (ch)
                {
                    case '#':
                    case '0':
                        if (!digitAdded)
                        {
                            digitAdded = true;
                            text.Append('n');
                        }
                        break;
                    case '¤':
                        if (!currencyAdded)
                        {
                            currencyAdded = true;
                            text.Append('C');
                        }
                        break;
                    case ' ':
                    case ' ':
                        if (!spaceAdded)
                        {
                            spaceAdded = true;
                            text.Append(' ');
                        }
                        break;
                    case '-':
                    case '(':
                    case ')':
                        text.Append(ch);
                        break;
                    case '%':
                        text.Append('%');
                        break;
                }
            }
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        // ---- Calendars and date formats ----

        /// <summary>
        /// The culture's calendars, its default first, as .NET's CalendarIds (GlobalizationNative_GetCalendars): ICU's
        /// commonly used calendars of the locale that .NET knows.
        /// </summary>
        internal int[] CalendarIds
        {
            get
            {
                if (_calendars == null)
                {
                    var found = new int[23];
                    int count = 0;
                    int status = 0;
                    var key = Ascii("calendar");
                    nint values;
                    fixed (byte* name = key)
                    fixed (byte* locale = _locale) values = Icu.ucal_getKeywordValuesForLocale(name, locale, 1, &status);
                    if (status <= 0)
                    {
                        int total = Icu.uenum_count(values, &status);
                        for (int i = 0; i < total && count < found.Length; i++)
                        {
                            int length = 0;
                            byte* value = Icu.uenum_next(values, &length, &status);
                            if (status > 0) break;
                            int id = CalendarId(FromAscii(value));
                            if (id != 0) found[count++] = id;
                        }
                        Icu.uenum_close(values);
                    }
                    if (count == 0) found[count++] = Gregorian;
                    if (WindowsName == "zh-TW")
                    {
                        bool taiwan = false;
                        for (int i = 0; i < count; i++) taiwan |= found[i] == Taiwan;
                        if (!taiwan)
                        {
                            for (int i = count; i > 1; i--) found[i] = found[i - 1];
                            found[1] = Taiwan;
                            count++;
                        }
                    }
                    var ids = new int[count];
                    for (int i = 0; i < count; i++) ids[i] = found[i];
                    _calendars = ids;
                }
                return _calendars;
            }
        }

        // .NET's CalendarId values.
        internal const int Gregorian = 1, Japan = 3, Taiwan = 4, Korea = 5, Hijri = 6, Thai = 7, Hebrew = 8, Persian = 22, UmAlQura = 23;

        static int CalendarId(string name) => name switch
        {
            "gregorian" => Gregorian,
            "japanese" => Japan,
            "buddhist" => Thai,
            "hebrew" => Hebrew,
            "dangi" => Korea,
            "persian" => Persian,
            "islamic" => Hijri,
            "islamic-umalqura" => UmAlQura,
            "roc" => Taiwan,
            _ => 0,
        };

        /// <summary>.NET's CalendarId's ICU name.</summary>
        internal static string CalendarName(int id) => id switch
        {
            Japan => "japanese",
            Thai => "buddhist",
            Hebrew => "hebrew",
            Korea => "dangi",
            Persian => "persian",
            Hijri => "islamic",
            UmAlQura => "islamic-umalqura",
            Taiwan => "roc",
            _ => "gregorian",
        };

        /// <summary>
        /// The culture's date and time format apart from its calendar's (DateTimeFormatInfo.UseCalendar fills that), as .NET's
        /// CultureData fills a DateTimeFormatInfo (InitializeOverridableProperties): the time formats, the designators, the
        /// first day and week rule, and the separators of times and of a time span's fraction.
        /// </summary>
        internal void FillDateTimeFormat(NativeDateTimeFormatInfo dtfi)
        {
            // The number decimal separator without the user's overrides, as .NET's DateTimeFormatInfo.DecimalSeparator has it.
            dtfi.DecimalSeparator = Symbol(DecimalSeparatorSymbol);
            string longTime = TimeFormat(false), shortTime = TimeFormat(true);
            if (UseOverrides)
            {
                dtfi.AllLongTimePatterns = new string[] { longTime };
                dtfi.AllShortTimePatterns = new string[] { shortTime };
                InsertOrSwap(ref dtfi.AllLongTimePatterns, Nls(LocaleSTimeFormat));
                InsertOrSwap(ref dtfi.AllShortTimePatterns, Nls(LocaleSShortTime));
                dtfi.AMDesignator = Nls(LocaleS1159);
                dtfi.PMDesignator = Nls(LocaleS2359);
                int first = NlsNumber(LocaleIFirstDayOfWeek) + 1;
                dtfi.FirstDayOfWeek = first > 6 ? 0 : first;
                dtfi.CalendarWeekRule = NlsNumber(LocaleIFirstWeekOfYear);
            }
            else
            {
                dtfi.AllLongTimePatterns = new string[] { longTime };
                dtfi.AllShortTimePatterns = new string[] { shortTime };
                dtfi.AMDesignator = AmPm(0);
                dtfi.PMDesignator = AmPm(1);
                dtfi.FirstDayOfWeek = CalendarAttribute(FirstDayOfWeekAttribute, 1) - 1;
                int minimalDays = CalendarAttribute(MinimalDaysInFirstWeek, 1);
                dtfi.CalendarWeekRule = minimalDays == 1 ? 0 : minimalDays == 7 ? 1 : minimalDays >= 4 ? 2 : 0;
            }
            dtfi.CultureLongTimes = dtfi.AllLongTimePatterns;
            dtfi.CultureShortTimes = dtfi.AllShortTimePatterns;
            dtfi.LongTimePattern = dtfi.AllLongTimePatterns[0];
            dtfi.ShortTimePattern = dtfi.AllShortTimePatterns[0];
            // fr-CA's time format ("HH 'h' mm 'min' ss 's'") has no separator to find: .NET's is ':'.
            dtfi.TimeSeparator = Name == "fr-CA" ? ":" : Separator(UseOverrides ? Nls(LocaleSTimeFormat) : longTime, "Hhms");
        }

        CultureCalendarData?[]? _calendarData;

        /// <summary>
        /// .NET's GetCalendar: the culture's data of a calendar (its CalendarId), made when first asked for and kept with the
        /// culture for the process.
        /// </summary>
        internal CultureCalendarData CalendarData(int calendarId)
        {
            var kept = _calendarData;
            var data = kept == null ? null : kept[calendarId - 1];
            if (data == null)
            {
                long outside = Lasting.Begin();
                if (kept == null)
                {
                    System.Threading.Interlocked.CompareExchange(ref _calendarData, new CultureCalendarData?[23], null);
                    kept = _calendarData!;
                }
                data = LoadCalendarData(calendarId);
                kept[calendarId - 1] = data;
                Lasting.End(outside);
            }
            return data;
        }

        const uint LocaleICalendarType = 0x1009;

        /// <summary>
        /// .NET's CalendarData of a calendar of the culture (IcuLoadCalendarDataFromSystem and the constructor's defaults): the
        /// locale's date patterns, which ICU gives whatever the calendar; the calendar's names of its days, months and eras
        /// (Hebrew's leap Adar II apart); the user's short and long date first where the user's calendar is this one; then
        /// .NET's own era names of the calendars whose names ICU's are not.
        /// </summary>
        CultureCalendarData LoadCalendarData(int calendarId)
        {
            var c = new CultureCalendarData();
            c.NativeName = CalendarDisplayName(calendarId);
            string? monthDay = BestPattern("MMMMd");
            c.MonthDay = monthDay == null ? CultureCalendarData.Invariant.MonthDay : NormalizeDatePattern(monthDay);
            c.ShortDates = DatePatterns(new int[] { DateShort, DateMedium }, "yMd", true);
            c.LongDates = DatePatterns(new int[] { DateFull, DateLong }, null, false);
            c.YearMonths = DatePatterns(new int[0], "yMMMM", false);
            var invariant = CultureCalendarData.Invariant;
            c.DayNames = SymbolsOf(_locale, calendarId, StandaloneWeekdays, 1, false) ?? invariant.DayNames;
            c.AbbrevDayNames = SymbolsOf(_locale, calendarId, StandaloneShortWeekdays, 1, false) ?? invariant.AbbrevDayNames;
            c.SuperShortDayNames = SymbolsOf(_locale, calendarId, StandaloneNarrowWeekdays, 1, false) ?? invariant.SuperShortDayNames;
            string? leapHebrewMonthName = null;
            c.MonthNames = MonthNamesOf(calendarId, StandaloneMonths, ref leapHebrewMonthName) ?? invariant.MonthNames;
            if (leapHebrewMonthName != null)
            {
                // ICU's Hebrew months have Adar I sixth and Adar seventh, Adar II after Elul: a leap year's names have Adar II
                // seventh; the others Adar sixth (and Adar II seventh, which a year without it never shows).
                c.LeapYearMonthNames = (string[])c.MonthNames.Clone();
                c.LeapYearMonthNames[6] = leapHebrewMonthName;
                c.MonthNames[5] = c.MonthNames[6];
                c.MonthNames[6] = leapHebrewMonthName;
            }
            c.AbbrevMonthNames = MonthNamesOf(calendarId, StandaloneShortMonths, ref leapHebrewMonthName) ?? invariant.AbbrevMonthNames;
            c.MonthGenitiveNames = MonthNamesOf(calendarId, Months, ref leapHebrewMonthName);
            c.AbbrevMonthGenitiveNames = MonthNamesOf(calendarId, ShortMonths, ref leapHebrewMonthName);
            bool japanese = calendarId == Japan || calendarId == NativeCore.CalendarIds.JapaneseLunisolar;
            var eras = SymbolsOf(_locale, calendarId, Eras, 0, false);
            c.EraNames = japanese || eras == null ? eras : LatestEra(eras);
            var abbreviatedEras = AbbreviatedErasOf(_locale, calendarId);
            c.AbbrevEraNames = japanese || abbreviatedEras == null ? abbreviatedEras : LatestEra(abbreviatedEras);
            if (UseOverrides && NlsNumber(LocaleICalendarType) == calendarId)
            {
                InsertOrSwap(ref c.ShortDates, ReescapeWin32String(Nls(LocaleSShortDate)));
                InsertOrSwap(ref c.LongDates, ReescapeWin32String(Nls(LocaleSLongDate)));
            }
            if (calendarId == Taiwan) c.NativeName = "中華民國曆";
            if (c.MonthGenitiveNames == null || c.MonthGenitiveNames.Length == 0 || string.IsNullOrEmpty(c.MonthGenitiveNames[0])) c.MonthGenitiveNames = c.MonthNames;
            if (c.AbbrevMonthGenitiveNames == null || c.AbbrevMonthGenitiveNames.Length == 0 || string.IsNullOrEmpty(c.AbbrevMonthGenitiveNames[0])) c.AbbrevMonthGenitiveNames = c.AbbrevMonthNames;
            if (c.LeapYearMonthNames == null || c.LeapYearMonthNames.Length == 0 || string.IsNullOrEmpty(c.LeapYearMonthNames[0])) c.LeapYearMonthNames = c.MonthNames;
            c.EraNames = EraNamesOf(calendarId, c.EraNames ?? invariant.EraNames);
            c.AbbrevEraNames = AbbreviatedEraNamesOf(calendarId, c.AbbrevEraNames ?? invariant.AbbrevEraNames, c.EraNames);
            c.AbbrevEnglishEraNames = calendarId == Japan ? NativeJapaneseCalendar.EraNames(2) : new string[] { "" };
            c.DateSeparator = calendarId == Japan ? "/" : Separator(c.ShortDates.Length > 0 ? c.ShortDates[0] : "", "dyM");
            return c;
        }

        /// <summary>
        /// .NET's EnumMonthNames: a kind of a calendar's month names (SymbolsOf), thirteen of them; a fourteenth (Hebrew's
        /// Adar II) given back as the leap month's name; null where ICU fails.
        /// </summary>
        string[]? MonthNamesOf(int calendarId, int type, ref string? leapHebrewMonthName)
        {
            var names = SymbolsOf(_locale, calendarId, type, 0, true);
            if (names == null || names.Length <= 13) return names;
            if (calendarId == Hebrew) leapHebrewMonthName = names[13];
            var thirteen = new string[13];
            for (int i = 0; i < 13; i++) thirteen[i] = names[i];
            return thirteen;
        }

        /// <summary>.NET's InitializeEraNames: ICU's era name of the Gregorian and Persian calendars where it has one, .NET's own of the others.</summary>
        string[] EraNamesOf(int calendarId, string[] eraNames)
        {
            bool empty = eraNames.Length == 0 || string.IsNullOrEmpty(eraNames[0]);
            switch (calendarId)
            {
                case Gregorian: return empty ? new string[] { "A.D." } : eraNames;
                case NativeCore.CalendarIds.GregorianUS:
                case NativeCore.CalendarIds.Julian: return new string[] { "A.D." };
                case Hebrew: return new string[] { "C.E." };
                case Hijri:
                case UmAlQura: return new string[] { WindowsName == "dv-MV" ? "ހިޖްރީ" : "بعد الهجرة" };
                case NativeCore.CalendarIds.GregorianArabic:
                case NativeCore.CalendarIds.GregorianXlitEnglish:
                case NativeCore.CalendarIds.GregorianXlitFrench: return new string[] { "م" };
                case NativeCore.CalendarIds.GregorianMEFrench: return new string[] { "ap. J.-C." };
                case Taiwan: return new string[] { "中華民國" };
                case Korea: return new string[] { "단기" };
                case Thai: return new string[] { "พ.ศ." };
                case Japan:
                case NativeCore.CalendarIds.JapaneseLunisolar: return NativeJapaneseCalendar.EraNames(0);
                case Persian: return empty ? new string[] { "ه.ش" } : eraNames;
                default: return CultureCalendarData.Invariant.EraNames;
            }
        }

        /// <summary>.NET's InitializeAbbreviatedEraNames: ICU's abbreviations of the Gregorian and Persian calendars where it has them, .NET's own of the others.</summary>
        string[] AbbreviatedEraNamesOf(int calendarId, string[] abbreviations, string[] eraNames)
        {
            bool empty = abbreviations.Length == 0 || string.IsNullOrEmpty(abbreviations[0]);
            switch (calendarId)
            {
                case Gregorian: return empty ? new string[] { "AD" } : abbreviations;
                case NativeCore.CalendarIds.GregorianUS:
                case NativeCore.CalendarIds.Julian: return new string[] { "AD" };
                case Japan:
                case NativeCore.CalendarIds.JapaneseLunisolar: return NativeJapaneseCalendar.EraNames(1);
                case Hijri:
                case UmAlQura: return new string[] { WindowsName == "dv-MV" ? "ހ." : "هـ" };
                case Taiwan: return new string[] { eraNames[0].Length == 4 ? eraNames[0].Substring(2, 2) : eraNames[0] };
                case Persian: return empty ? eraNames : abbreviations;
                default: return eraNames;
            }
        }

        /// <summary>.NET's ReescapeWin32String: a Windows pattern's doubled quote inside quotes and its backslash escaped as .NET's patterns escape them.</summary>
        static string ReescapeWin32String(string str)
        {
            System.Text.StringBuilder? result = null;
            bool inQuote = false;
            for (int i = 0; i < str.Length; i++)
            {
                if (str[i] == '\'')
                {
                    if (inQuote)
                    {
                        if (i + 1 < str.Length && str[i + 1] == '\'')
                        {
                            if (result == null) result = new System.Text.StringBuilder(str.Substring(0, i));
                            result.Append("\\'");
                            i++;
                            continue;
                        }
                        inQuote = false;
                    }
                    else inQuote = true;
                }
                else if (str[i] == '\\')
                {
                    if (result == null) result = new System.Text.StringBuilder(str.Substring(0, i));
                    result.Append("\\\\");
                    continue;
                }
                if (result != null) result.Append(str[i]);
            }
            if (result == null) return str;
            var reescaped = result.ToString();
            Object.Free(result);
            return reescaped;
        }

        /// <summary>.NET's InsertOrSwapOverride: the user's pattern first, moved there or added.</summary>
        static void InsertOrSwap(ref string[] patterns, string value)
        {
            if (value.Length == 0) return;
            for (int i = 0; i < patterns.Length; i++)
            {
                if (patterns[i] != value) continue;
                if (i > 0)
                {
                    patterns[i] = patterns[0];
                    patterns[0] = value;
                }
                return;
            }
            var longer = new string[patterns.Length + 1];
            longer[0] = value;
            for (int i = 0; i < patterns.Length; i++) longer[i + 1] = patterns[i];
            patterns = longer;
        }

        /// <summary>A calendar's name in the culture's language (uldn_keyValueDisplayName of "calendar").</summary>
        string CalendarDisplayName(int calendar)
        {
            int status = 0;
            nint names;
            fixed (byte* locale = _locale) names = Icu.uldn_open(locale, 0, &status);
            var buffer = new char[FullNameCapacity];
            var key = Ascii("calendar");
            var value = Ascii(CalendarName(calendar));
            fixed (byte* k = key)
            fixed (byte* v = value)
            fixed (char* target = buffer) Icu.uldn_keyValueDisplayName(names, k, v, target, FullNameCapacity, &status);
            Icu.uldn_close(names);
            return status > 0 ? "" : FromChars(buffer, FullNameCapacity);
        }

        /// <summary>ICU's best pattern for a skeleton (udatpg_getBestPattern), or null where it fails.</summary>
        string? BestPattern(string skeleton)
        {
            int status = 0;
            nint generator;
            fixed (byte* locale = _locale) generator = Icu.udatpg_open(locale, &status);
            if (status > 0) return null;
            var chars = (skeleton + "\0").ToCharArray();
            var buffer = new char[FullNameCapacity];
            int length;
            fixed (char* s = chars)
            fixed (char* target = buffer) length = Icu.udatpg_getBestPattern(generator, s, -1, target, FullNameCapacity, &status);
            Icu.udatpg_close(generator);
            return status > 0 ? null : FromChars(buffer, length);
        }

        /// <summary>A date style's pattern (udat_open without a time, udat_toPattern), or null where it fails.</summary>
        string? StylePattern(int timeStyle, int dateStyle)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.udat_open(timeStyle, dateStyle, locale, null, 0, null, 0, &status);
            if (status > 0) return null;
            var buffer = new char[FullNameCapacity];
            int length;
            fixed (char* target = buffer) length = Icu.udat_toPattern(format, 0, target, FullNameCapacity, &status);
            Icu.udat_close(format);
            return status > 0 ? null : FromChars(buffer, length);
        }

        /// <summary>
        /// .NET's EnumDatePatterns: the styles' patterns and the skeleton's best one, each once, normalized to .NET's
        /// letters; the short dates' first with a four-digit year (FixDefaultShortDatePattern).
        /// </summary>
        string[] DatePatterns(int[] styles, string? skeleton, bool shortDates)
        {
            var found = new System.Collections.Generic.List<string>();
            for (int i = 0; i < styles.Length; i++)
            {
                var pattern = StylePattern(DateNone, styles[i]);
                if (pattern != null && !Holds(found, pattern)) found.Add(pattern);
            }
            if (skeleton != null)
            {
                var pattern = BestPattern(skeleton);
                if (pattern != null && !Holds(found, pattern)) found.Add(pattern);
            }
            for (int i = 0; i < found.Count; i++) found[i] = NormalizeDatePattern(found[i]);
            if (shortDates) FixDefaultShortDatePattern(found);
            var result = found.ToArray();
            Object.Free(found);
            return result;
        }

        /// <summary>
        /// Whether the list holds the string, compared ordinally, as List&lt;string&gt;.Contains compares: a loop, since Contains's
        /// equality would make every struct's Equals reachable in every program, which reaches a culture's date patterns (NamedTable).
        /// </summary>
        static bool Holds(System.Collections.Generic.List<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == value) return true;
            return false;
        }

        /// <summary>.NET's NormalizeDatePattern: ICU's date pattern letters as .NET's.</summary>
        internal static string NormalizeDatePattern(string input)
        {
            var destination = new System.Text.StringBuilder();
            int index = 0;
            while (index < input.Length)
            {
                char c = input[index];
                switch (c)
                {
                    case '\'':
                        destination.Append(input[index++]);
                        while (index < input.Length)
                        {
                            char current = input[index++];
                            destination.Append(current);
                            if (current == '\'') break;
                        }
                        break;
                    case 'E':
                    case 'e':
                    case 'c':
                        {
                            int occurrences = Occurrences(input, c, ref index);
                            if (occurrences < 3) occurrences = 3;
                            if (occurrences > 4) occurrences = 3;
                            destination.Append('d', occurrences);
                        }
                        break;
                    case 'L':
                    case 'M':
                        {
                            int occurrences = Occurrences(input, c, ref index);
                            if (occurrences > 4) occurrences = 3;
                            destination.Append('M', occurrences);
                        }
                        break;
                    case 'G':
                        Occurrences(input, 'G', ref index);
                        destination.Append('g');
                        break;
                    case 'y':
                        {
                            int occurrences = Occurrences(input, 'y', ref index);
                            if (occurrences == 1) destination.Append("yyyy");
                            else destination.Append('y', occurrences);
                        }
                        break;
                    default:
                        destination.Append(input[index++]);
                        break;
                }
            }
            var result = destination.ToString();
            Object.Free(destination);
            return result;
        }

        static int Occurrences(string input, char c, ref int index)
        {
            int start = index;
            while (index < input.Length && input[index] == c) index++;
            return index - start;
        }

        /// <summary>.NET's FixDefaultShortDatePattern: the first pattern's two-digit year as four, the original kept in the list.</summary>
        static void FixDefaultShortDatePattern(System.Collections.Generic.List<string> patterns)
        {
            if (patterns.Count == 0) return;
            string s = patterns[0];
            if (s.Length > 100) return;
            var modified = new char[s.Length + 2];
            int index = 0;
            while (index < s.Length)
            {
                if (s[index] == '\'')
                {
                    do
                    {
                        modified[index] = s[index];
                        index++;
                    } while (index < s.Length && s[index] != '\'');
                    if (index >= s.Length) return;
                }
                else if (s[index] == 'y')
                {
                    modified[index] = 'y';
                    break;
                }
                modified[index] = s[index];
                index++;
            }
            if (index >= s.Length - 1 || s[index + 1] != 'y') return;
            if (index + 2 < s.Length && s[index + 2] == 'y') return;
            modified[index + 1] = 'y';
            modified[index + 2] = 'y';
            modified[index + 3] = 'y';
            index += 2;
            while (index < s.Length)
            {
                modified[index + 2] = s[index];
                index++;
            }
            string fixedPattern = new string(modified);
            patterns[0] = fixedPattern;
            for (int i = 1; i < patterns.Count; i++)
            {
                if (patterns[i] == fixedPattern)
                {
                    patterns[i] = s;
                    return;
                }
            }
            patterns.Add(s);
        }

        /// <summary>A kind of the Gregorian calendar's symbols from index start (SymbolsOf), none where ICU fails.</summary>
        string[] Symbols(int type, int start, bool months) => SymbolsOf(_locale, Gregorian, type, start, months) ?? new string[0];

        /// <summary>
        /// .NET's EnumSymbols: a kind of a calendar's symbols from index start (udat_getSymbols of a format with the
        /// calendar); months with a thirteenth, empty, as .NET's arrays have; null where ICU fails.
        /// </summary>
        internal static string[]? SymbolsOf(byte[] locale, int calendarId, int type, int start, bool months)
        {
            int status = 0;
            nint format;
            fixed (byte* name = locale) format = Icu.udat_open(DateMedium, DateMedium, name, null, 0, null, 0, &status);
            if (status > 0) return null;
            var withCalendar = new byte[FullNameCapacity];
            for (int i = 0; i < locale.Length && i < FullNameCapacity; i++) withCalendar[i] = locale[i];
            var key = Ascii("calendar");
            var value = Ascii(CalendarName(calendarId));
            nint calendar;
            fixed (byte* k = key)
            fixed (byte* v = value)
            fixed (byte* target = withCalendar)
            {
                Icu.uloc_setKeywordValue(k, v, target, FullNameCapacity, &status);
                calendar = Icu.ucal_open(null, 0, target, 0, &status);
            }
            if (status > 0)
            {
                Icu.udat_close(format);
                return null;
            }
            Icu.udat_setCalendar(format, calendar);
            int count = Icu.udat_countSymbols(format, type);
            var found = new System.Collections.Generic.List<string>();
            var buffer = new char[FullNameCapacity];
            for (int i = start; status <= 0 && i < count; i++)
            {
                int length;
                fixed (char* target = buffer) length = Icu.udat_getSymbols(format, type, i, target, FullNameCapacity, &status);
                if (status <= 0) found.Add(FromChars(buffer, length));
            }
            Icu.udat_close(format);
            Icu.ucal_close(calendar);
            if (months && found.Count == 12) found.Add("");
            var result = found.ToArray();
            Object.Free(found);
            return result;
        }

        /// <summary>The Gregorian calendar's era abbreviations (AbbreviatedErasOf), none where ICU fails.</summary>
        string[] AbbreviatedEras() => AbbreviatedErasOf(_locale, Gregorian) ?? new string[0];

        /// <summary>
        /// A calendar's era abbreviations, as .NET's EnumAbbrevEraNames: ICU's narrow eras from the locale's resources, else
        /// its eras (SymbolsOf); null where ICU fails.
        /// </summary>
        internal static string[]? AbbreviatedErasOf(byte[] locale, int calendarId)
        {
            var name = new byte[FullNameCapacity];
            for (int i = 0; i < locale.Length && i < FullNameCapacity; i++) name[i] = locale[i];
            var calendarKey = Ascii("calendar");
            var calendarName = Ascii(CalendarName(calendarId));
            var erasKey = Ascii("eras");
            var narrowKey = Ascii("narrow");
            while (name[0] != 0)
            {
                int status = 0;
                nint root, calendars, kind, eras, narrow;
                fixed (byte* localeName = name)
                fixed (byte* k1 = calendarKey)
                fixed (byte* k2 = calendarName)
                fixed (byte* k3 = erasKey)
                fixed (byte* k4 = narrowKey)
                {
                    root = Icu.ures_open(null, localeName, &status);
                    calendars = Icu.ures_getByKey(root, k1, 0, &status);
                    kind = Icu.ures_getByKey(calendars, k2, 0, &status);
                    eras = Icu.ures_getByKey(kind, k3, 0, &status);
                    narrow = Icu.ures_getByKey(eras, k4, 0, &status);
                }
                if (status <= 0)
                {
                    int count = Icu.ures_getSize(narrow);
                    var result = new string[count];
                    for (int i = 0; i < count; i++)
                    {
                        int length = 0;
                        char* era = Icu.ures_getStringByIndex(narrow, i, &length, &status);
                        result[i] = status <= 0 ? new string(era, 0, length) : "";
                    }
                    Close(narrow, eras, kind, calendars, root);
                    return result;
                }
                Close(narrow, eras, kind, calendars, root);
                // .NET then asks for the parent's name with the failed status, which ICU gives back unchanged: it never walks up.
                break;
            }
            return SymbolsOf(locale, calendarId, Eras, 0, false);
        }

        static void Close(nint a, nint b, nint c, nint d, nint e)
        {
            if (a != 0) Icu.ures_close(a);
            if (b != 0) Icu.ures_close(b);
            if (c != 0) Icu.ures_close(c);
            if (d != 0) Icu.ures_close(d);
            if (e != 0) Icu.ures_close(e);
        }

        /// <summary>.NET's EnumEraNames: a calendar other than the Japanese ones has its latest era only.</summary>
        static string[] LatestEra(string[] eras) => eras.Length > 0 ? new string[] { eras[eras.Length - 1] } : eras;

        /// <summary>The AM or PM designator (udat_getSymbols of UDAT_AM_PMS).</summary>
        string AmPm(int index)
        {
            int status = 0;
            nint format;
            fixed (byte* locale = _locale) format = Icu.udat_open(DateMedium, DateMedium, locale, null, 0, null, 0, &status);
            var buffer = new char[FullNameCapacity];
            int length;
            fixed (char* target = buffer) length = Icu.udat_getSymbols(format, AmPms, index, target, FullNameCapacity, &status);
            Icu.udat_close(format);
            return status > 0 ? "" : FromChars(buffer, length);
        }

        /// <summary>A calendar attribute of the locale's traditional calendar (ucal_getAttribute), or the fallback.</summary>
        int CalendarAttribute(int attribute, int fallback)
        {
            int status = 0;
            nint calendar;
            fixed (byte* locale = _locale) calendar = Icu.ucal_open(null, 0, locale, 0, &status);
            if (status > 0) return fallback;
            int value = Icu.ucal_getAttribute(calendar, attribute);
            Icu.ucal_close(calendar);
            return value;
        }

        /// <summary>.NET's time format: ICU's medium or short time pattern (GetLocaleTimeFormat), as .NET's letters (ConvertIcuTimeFormatString).</summary>
        string TimeFormat(bool shortFormat)
        {
            string? pattern = StylePattern(shortFormat ? DateShort : DateMedium, DateNone);
            return pattern == null ? "" : ConvertTimeFormat(pattern);
        }

        /// <summary>.NET's ConvertIcuTimeFormatString: quoted text, the separators and the hour, minute and second letters kept, 'a' as tt once.</summary>
        static string ConvertTimeFormat(string icu)
        {
            var result = new System.Text.StringBuilder();
            bool amPmAdded = false;
            for (int i = 0; i < icu.Length; i++)
            {
                char c = icu[i];
                switch (c)
                {
                    case '\'':
                        result.Append(icu[i++]);
                        while (i < icu.Length)
                        {
                            char current = icu[i];
                            result.Append(current);
                            if (current == '\'') break;
                            i++;
                        }
                        break;
                    case ' ':
                    case ' ':
                        result.Append(' ');
                        break;
                    case 'a':
                    case 'b':
                    case 'B':
                        if (!amPmAdded)
                        {
                            amPmAdded = true;
                            result.Append("tt");
                        }
                        break;
                    default:
                        result.Append(c);
                        break;
                }
            }
            var text = result.ToString();
            Object.Free(result);
            return text;
        }

        /// <summary>.NET's GetSeparator: the text between the pattern's first part of these letters and the next.</summary>
        internal static string Separator(string format, string parts)
        {
            int index = IndexOfPart(format, 0, parts);
            if (index != -1)
            {
                char part = format[index];
                do index++; while (index < format.Length && format[index] == part);
                int separatorStart = index;
                if (separatorStart < format.Length)
                {
                    int separatorEnd = IndexOfPart(format, separatorStart, parts);
                    if (separatorEnd != -1) return Unescape(format, separatorStart, separatorEnd - 1);
                }
            }
            return "";
        }

        static int IndexOfPart(string format, int startIndex, string parts)
        {
            bool inQuote = false;
            for (int i = startIndex; i < format.Length; i++)
            {
                if (!inQuote && parts.IndexOf(format[i]) >= 0) return i;
                switch (format[i])
                {
                    case '\\':
                        if (i + 1 < format.Length)
                        {
                            i++;
                            if (format[i] != '\'' && format[i] != '\\') i--;
                        }
                        break;
                    case '\'':
                        inQuote = !inQuote;
                        break;
                }
            }
            return -1;
        }

        /// <summary>.NET's UnescapeNlsString: the text from start to end with its quotes and backslashes removed.</summary>
        static string Unescape(string str, int start, int end)
        {
            var result = new System.Text.StringBuilder();
            for (int i = start; i < str.Length && i <= end; i++)
            {
                switch (str[i])
                {
                    case '\'':
                        break;
                    case '\\':
                        i++;
                        if (i < str.Length) result.Append(str[i]);
                        break;
                    default:
                        result.Append(str[i]);
                        break;
                }
            }
            var text = result.ToString();
            Object.Free(result);
            return text;
        }

        // ---- Enumeration ----

        /// <summary>ICU's available locales' names with '-' (GlobalizationNative_GetLocales), in ICU's order.</summary>
        internal static string[] AvailableNames()
        {
            int count = Icu.uloc_countAvailable();
            if (count <= 0) return new string[0];
            var names = new string[count];
            for (int i = 0; i < count; i++)
            {
                string name = FromAscii(Icu.uloc_getAvailable(i));
                var chars = name.ToCharArray();
                for (int j = 0; j < chars.Length; j++) if (chars[j] == '_') chars[j] = '-';
                names[i] = new string(chars);
            }
            return names;
        }
    }
}
