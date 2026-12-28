// Cultures as .NET's (TO-DO "Native C#: Cultures"): .NET's CultureInfo and TextInfo natively, the core's NativeCultureInfo
// and NativeTextInfo, which stand in for them (NativeCore.StandInName in the frontend); each culture's data from Windows'
// icu.dll as .NET reads it (CultureData.cs), the invariant culture's .NET's own; the cultures GetCultureInfo gives kept,
// read-only, as .NET keeps them; and the current culture and UI culture the user's, as .NET's on Windows, by default
// (Cultures.CurrentIsUsers, the one switch), per thread when set, the default threads' culture when one is set.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// .NET's CultureInfo natively: the invariant culture (no data) or one of ICU's, with its formats and text info made
    /// when first asked for, read-only where .NET's is.
    /// </summary>
    sealed class NativeCultureInfo : IFormatProvider, ICloneable
    {
        /// <summary>The culture's data, null for the invariant culture.</summary>
        internal readonly CultureData? Data;
        internal readonly string Name;
        internal readonly bool UseUserOverride;
        internal bool ReadOnly;
        internal NativeNumberFormatInfo? NumberFormat;
        internal NativeDateTimeFormatInfo? DateTimeFormat;
        internal NativeTextInfo? TextInfo;
        internal NativeCompareInfo? CompareInfo;
        internal NativeCultureInfo? Parent;
        internal NativeCalendar? Calendar;

        internal NativeCultureInfo(CultureData? data, bool useUserOverride)
        {
            Data = data;
            Name = data == null ? "" : data.Name;
            UseUserOverride = useUserOverride;
        }

        internal static CultureInfo Of(NativeCultureInfo culture) => (CultureInfo)(object)culture;

        internal static NativeCultureInfo Of(CultureInfo culture) => (NativeCultureInfo)(object)culture;

        internal bool IsInvariant => Data == null;

        extern object? IFormatProvider.GetFormat(Type? formatType);

        /// <summary>ICloneable's Clone, .NET's CultureInfo's: a writable copy (CultureInfoMembers.Clone; TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => CultureInfoMembers.Clone(Of(this));

        public override string ToString() => Name;

        /// <summary>.NET's: the same name and the same compare info's name.</summary>
        public override bool Equals(object? value)
        {
            if (ReferenceEquals(this, value)) return true;
            return value is NativeCultureInfo other && Name == other.Name && SortName == other.SortName;
        }

        public override int GetHashCode() => Name.GetHashCode() + SortName.GetHashCode();

        /// <summary>The name of the culture's collation (CompareInfo.Name): its own, or the other culture's that GetCultureInfo(name, altName) gave it.</summary>
        internal string SortName => CompareInfo != null ? CompareInfo.Name : Name;

        /// <summary>The culture's number format, made when first asked for, read-only with the culture.</summary>
        internal NativeNumberFormatInfo Numbers
        {
            get
            {
                if (NumberFormat == null)
                {
                    long outside = Lasting.Begin();
                    var info = Data == null ? NativeNumberFormatInfo.NewInvariant() : NativeNumberFormatInfo.FromData(Data);
                    info.IsReadOnly = ReadOnly;
                    NumberFormat = info;
                    Lasting.End(outside);
                }
                return NumberFormat;
            }
        }

        /// <summary>The culture's date and time format, made when first asked for, of the culture's calendar (the same object), as .NET's.</summary>
        internal NativeDateTimeFormatInfo Dates
        {
            get
            {
                if (DateTimeFormat == null)
                {
                    var calendar = Cultures.CalendarOf(this);
                    long outside = Lasting.Begin();
                    var info = Data == null ? NativeDateTimeFormatInfo.NewInvariant(calendar) : NativeDateTimeFormatInfo.FromData(Data, calendar);
                    info.Locale = Data == null ? null : Data.WindowsName;
                    info.CultureName = Name;
                    info.IsReadOnly = ReadOnly;
                    DateTimeFormat = info;
                    Lasting.End(outside);
                }
                return DateTimeFormat;
            }
        }

        internal NativeTextInfo Text
        {
            get
            {
                if (TextInfo == null)
                {
                    long outside = Lasting.Begin();
                    TextInfo = new NativeTextInfo(this);
                    TextInfo.IsReadOnly = ReadOnly;
                    Lasting.End(outside);
                }
                return TextInfo;
            }
        }

        internal NativeCompareInfo Compare
        {
            get
            {
                if (CompareInfo == null)
                {
                    long outside = Lasting.Begin();
                    CompareInfo = new NativeCompareInfo(SortName, Data == null ? 127 : Data.Lcid, Data == null ? null : Data.WindowsName);
                    Lasting.End(outside);
                }
                return CompareInfo;
            }
        }

        /// <summary>
        /// A copy (.NET's MemberwiseClone), not read-only unless asked, its formats and text info copied where it has them;
        /// its calendar a read-only one (ReadOnly), else a copy (Clone): its date and time format's copy's where the two were
        /// the same, as .NET's.
        /// </summary>
        internal NativeCultureInfo Copy(bool readOnly)
        {
            var copy = new NativeCultureInfo(Data, UseUserOverride);
            copy.ReadOnly = readOnly;
            copy.Parent = Parent;
            copy.CompareInfo = CompareInfo;
            if (NumberFormat != null) copy.NumberFormat = readOnly ? NumberFormat.ReadOnlyCopy() : NumberFormat.Copy();
            if (DateTimeFormat != null) copy.DateTimeFormat = readOnly ? DateTimeFormat.ReadOnlyCopy() : DateTimeFormat.Copy();
            if (TextInfo != null)
            {
                copy.TextInfo = TextInfo.Copy(copy);
                copy.TextInfo.IsReadOnly = readOnly;
            }
            if (readOnly)
            {
                if (Calendar != null) copy.Calendar = NativeCalendar.ReadOnly(Calendar);
            }
            else if (DateTimeFormat != null && DateTimeFormat.Calendar == Calendar) copy.Calendar = copy.DateTimeFormat!.Calendar;
            else if (Calendar != null) copy.Calendar = (NativeCalendar)Calendar.Clone();
            return copy;
        }
    }

    /// <summary>The cultures the core keeps, the current ones, and how cultures are found by name.</summary>
    static class Cultures
    {
        /// <summary>
        /// The one switch of the current culture's default (TO-DO "Native C#: Cultures", the user's answer (a)): true, the
        /// current culture and UI culture are the user's, as .NET's on Windows (GetUserDefaultLocaleName,
        /// GetUserPreferredUILanguages); false, the invariant culture, as Native C# had them before.
        /// </summary>
        internal const bool CurrentIsUsers = true;

        [ThreadStatic] static NativeCultureInfo? t_current;
        [ThreadStatic] static NativeCultureInfo? t_currentUI;
        static NativeCultureInfo? s_defaultThread, s_defaultThreadUI, s_user, s_userUI, s_invariant;
        static NamedTable<NativeCultureInfo>? s_cache;
        static NamedTable<CultureData>? s_data;
        /// <summary>The user's culture's casing (NativeTextInfo.Casing) plus one, 0 while not yet known.</summary>
        static int s_userCasing;

        /// <summary>
        /// The current culture's casing (NativeTextInfo.Casing): the text info's of a culture set for the thread or the default
        /// threads, else the user's locale's, a culture's or Turkish and Azeri's by its language, read without making the user's
        /// culture, so that ToUpper and ToLower make no data; the invariant culture's where the switch makes that the current one.
        /// </summary>
        internal static int CurrentCasing
        {
            get
            {
                var set = t_current ?? s_defaultThread;
                if (set != null) return set.Text.Casing;
                int casing = s_userCasing;
                if (casing == 0)
                {
                    int user = !CurrentIsUsers ? NativeTextInfo.InvariantCasing : CultureData.UserLocaleIsTurkish() ? NativeTextInfo.TurkishCasing : NativeTextInfo.CultureCasing;
                    s_userCasing = casing = user + 1;
                }
                return casing - 1;
            }
        }

        internal static NativeCultureInfo Invariant
        {
            get
            {
                if (s_invariant == null)
                {
                    long outside = Lasting.Begin();
                    var invariant = new NativeCultureInfo(null, false);
                    invariant.ReadOnly = true;
                    s_invariant = invariant;
                    Lasting.End(outside);
                }
                return s_invariant;
            }
        }

        internal static NativeCultureInfo Current => t_current ?? s_defaultThread ?? User;

        static NativeNumberFormatInfo? s_userNumbers;

        /// <summary>
        /// The user's culture's number format, read-only: the user's culture's own where it has been made, else made of its data
        /// read for it and then dropped, its common symbols literals and its default arrays none (NativeNumberFormatInfo.Share),
        /// so that writing a number by the current culture leaves nothing alive that a leak check counts.
        /// </summary>
        internal static NativeNumberFormatInfo UserNumbers
        {
            get
            {
                var user = s_user;
                if (user != null) return user.Numbers;
                var made = s_userNumbers;
                if (made != null) return made;
                string? name = CurrentIsUsers ? CultureData.ReadUserDefaultLocaleName() : null;
                long outside = Lasting.Begin();
                var data = name == null ? null : CultureData.Create(name, true);
                var info = data == null ? NativeNumberFormatInfo.NewInvariant() : NativeNumberFormatInfo.FromData(data);
                info.IsReadOnly = true;
                Lasting.End(outside);
                if (data != null) Object.Free(data);
                s_userNumbers = info;
                return info;
            }
        }

        /// <summary>The culture set as the current one for the thread or the default threads; null where the current culture is the user's.</summary>
        internal static NativeCultureInfo? CurrentSet => t_current ?? s_defaultThread;

        /// <summary>
        /// The locale of the current culture's collation, as Collation takes it: a culture set for the thread or the default
        /// threads, its own (null for the invariant culture's root); else the user's (Collation.UserLocale), without making the
        /// user's culture; the invariant culture's where the switch makes that the current one.
        /// </summary>
        internal static string? CurrentSortLocale
        {
            get
            {
                var set = CurrentSet;
                if (set != null) return set.Compare.Locale;
                return CurrentIsUsers ? Collation.UserLocale : null;
            }
        }

        /// <summary>
        /// The locale of the current culture's collation as CurrentSortLocale gives it, and whether .NET's ASCII fast paths apply
        /// to its searches (CollationSearch): the invariant culture's root, null, has them.
        /// </summary>
        internal static string? CurrentSearchLocale(out bool ascii)
        {
            var set = CurrentSet;
            if (set != null)
            {
                var compare = set.Compare;
                ascii = compare.AsciiOrdinal;
                return compare.Locale;
            }
            if (CurrentIsUsers)
            {
                ascii = Collation.UserAsciiOrdinal;
                return Collation.UserLocale;
            }
            ascii = true;
            return null;
        }

        internal static NativeCultureInfo CurrentUI => t_currentUI ?? s_defaultThreadUI ?? UserUI;

        internal static void SetCurrent(NativeCultureInfo culture) => t_current = culture;

        internal static void SetCurrentUI(NativeCultureInfo culture) => t_currentUI = culture;

        internal static NativeCultureInfo? DefaultThread { get => s_defaultThread; set => s_defaultThread = value; }

        internal static NativeCultureInfo? DefaultThreadUI { get => s_defaultThreadUI; set => s_defaultThreadUI = value; }

        /// <summary>The user's default culture, as .NET's GetUserDefaultCulture: new CultureInfo of the user's locale, read-only.</summary>
        internal static NativeCultureInfo User
        {
            get
            {
                if (s_user == null)
                {
                    var user = CurrentIsUsers ? ByUserName(CultureData.UserDefaultLocaleName()) : Invariant;
                    // The number format made before the culture is its own, as .NET's CurrentInfo is the culture's.
                    if (s_userNumbers != null && user.NumberFormat == null && !user.IsInvariant) user.NumberFormat = s_userNumbers;
                    s_user = user;
                }
                return s_user;
            }
        }

        /// <summary>The user's UI culture, as .NET's GetUserDefaultUICulture: the first of the user's preferred UI languages.</summary>
        internal static NativeCultureInfo UserUI
        {
            get
            {
                if (s_userUI == null) s_userUI = CurrentIsUsers ? ByUserName(PreferredUILanguage()) ?? User : Invariant;
                return s_userUI;
            }
        }

        /// <summary>.NET's GetCultureByName: a read-only new culture of the name, the invariant one where there is none.</summary>
        static NativeCultureInfo ByUserName(string? name)
        {
            if (name == null) return Invariant;
            var data = KeptData(name, true);
            long outside = Lasting.Begin();
            NativeCultureInfo culture;
            if (data == null) culture = Invariant;
            else
            {
                culture = new NativeCultureInfo(data, true);
                culture.ReadOnly = true;
            }
            Lasting.End(outside);
            return culture;
        }

        /// <summary>The user's first preferred UI language (GetUserPreferredUILanguages with MUI_LANGUAGE_NAME), or null.</summary>
        static unsafe string? PreferredUILanguage()
        {
#if UNIX
            return CultureData.UserDefaultLocaleName();
#else
            uint count = 0, length = 0;
            if (Kernel32.GetUserPreferredUILanguages(8, &count, null, &length) == 0 || length == 0) return null;
            var buffer = new char[length];
            fixed (char* start = buffer)
                if (Kernel32.GetUserPreferredUILanguages(8, &count, start, &length) == 0) return null;
            int end = 0;
            while (end < buffer.Length && buffer[end] != (char)0) end++;
            return end == 0 ? null : new string(buffer, 0, end);
#endif
        }

        internal static void ClearCachedData()
        {
            s_user = null;
            s_userUI = null;
            s_userCasing = 0;
            s_userNumbers = null;
            var data = DataCache;
            data.Enter();
            data.Clear();
            data.Exit();
            CultureData.ClearUserDefault();
            var cache = Cache;
            cache.Enter();
            cache.Clear();
            cache.Exit();
            TimeZones.ClearCachedData();
        }

        /// <summary>The cultures' data by name in lower case, a * after it with the user's overrides, as .NET's CultureData keeps it.</summary>
        static NamedTable<CultureData> DataCache
        {
            get
            {
                if (s_data == null)
                {
                    long outside = Lasting.Begin();
                    s_data = new NamedTable<CultureData>();
                    Lasting.End(outside);
                }
                return s_data;
            }
        }

        /// <summary>
        /// A culture's data, made once for each name and kept, as .NET's GetCultureData keeps it: new cultures of a name share
        /// it, so that each makes no strings of its own. The table's lock is held while the data is made, which asks nothing
        /// of the cultures the core keeps.
        /// </summary>
        static CultureData? KeptData(string name, bool useUserOverride)
        {
            string key = useUserOverride ? CultureData.Lower(name) + "*" : CultureData.Lower(name);
            var cache = DataCache;
            cache.Enter();
            try
            {
                var found = cache.Find(key);
                if (found != null) return found;
                long outside = Lasting.Begin();
                try
                {
                    var data = CultureData.Create(name, useUserOverride);
                    if (data != null) cache.Set(key, data);
                    return data;
                }
                finally
                {
                    Lasting.End(outside);
                }
            }
            finally
            {
                cache.Exit();
            }
        }

        static NamedTable<NativeCultureInfo> Cache
        {
            get
            {
                if (s_cache == null)
                {
                    long outside = Lasting.Begin();
                    s_cache = new NamedTable<NativeCultureInfo>();
                    Lasting.End(outside);
                }
                return s_cache;
            }
        }

        /// <summary>
        /// The culture GetCultureInfo gives: kept by its name in lower case, read-only, without user overrides. The table's lock
        /// is held while the culture is made, which takes only the data's (KeptData).
        /// </summary>
        internal static NativeCultureInfo Get(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (name.Length == 0) return Invariant;
            string key = CultureData.Lower(name);
            var cache = Cache;
            cache.Enter();
            try
            {
                var found = cache.Find(key);
                if (found != null) return found;
                long outside = Lasting.Begin();
                try
                {
                    var culture = New(name, false);
                    culture.ReadOnly = true;
                    cache.Set(key, culture);
                    return culture;
                }
                finally
                {
                    Lasting.End(outside);
                }
            }
            finally
            {
                cache.Exit();
            }
        }

        /// <summary>
        /// The culture GetCultureInfo(name, altName) gives, as .NET's: the name's culture without user overrides, with the
        /// collation and the casing (CompareInfo, TextInfo) of altName's kept culture, read-only, kept by both names in lower
        /// case; a name of no culture is .NET's CultureNotFoundException naming both.
        /// </summary>
        internal static NativeCultureInfo Get(string name, string altName)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (altName == null) throw new ArgumentNullException(nameof(altName));
            string key = CultureData.Lower(name) + (char)0xFFFD + CultureData.Lower(altName);
            var cache = Cache;
            cache.Enter();
            var found = cache.Find(key);
            cache.Exit();
            if (found != null) return found;
            NativeCultureInfo? culture = null;
            long outside = Lasting.Begin();
            try
            {
                var made = New(name, false);
                var alt = Get(altName);
                made.CompareInfo = alt.Compare;
                made.TextInfo = alt.Text;
                made.ReadOnly = true;
                cache.Enter();
                cache.Set(key, made);
                cache.Exit();
                culture = made;
            }
            catch (ArgumentException)
            {
            }
            finally
            {
                Lasting.End(outside);
            }
            if (culture == null) throw new CultureNotFoundException("name/altName", "Culture name " + CultureData.Lower(name) + " or " + CultureData.Lower(altName) + " is not supported.");
            return culture;
        }

        /// <summary>A new culture of the name, as new CultureInfo(name, useUserOverride) makes it, with .NET's exceptions.</summary>
        internal static NativeCultureInfo New(string name, bool useUserOverride)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (name.Length == 0) return new NativeCultureInfo(null, useUserOverride);
            var data = Data(name, useUserOverride);
            if (data == null) throw new CultureNotFoundException(nameof(name), name, "Culture is not supported.");
            return new NativeCultureInfo(data, useUserOverride);
        }

        /// <summary>A culture's data by name, refusing the forms of names the core does not take.</summary>
        internal static CultureData? Data(string name, bool useUserOverride)
        {
            for (int i = 0; i < name.Length; i++)
                if (name[i] == '_')
                    throw new NotSupportedException("The culture name '" + name + "' names an alternate sort order, which the native core does not have.");
            if (name.IndexOf("-u-", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("-t-", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("-x-", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf('@') >= 0)
                throw new NotSupportedException("The culture name '" + name + "' has extensions or keywords, which the native core's cultures do not take.");
            return KeptData(name, useUserOverride);
        }

        /// <summary>The culture of an LCID, as .NET's table maps LCIDs to names (IcuLocaleData.LCIDToLocaleName).</summary>
        internal static NativeCultureInfo New(int culture, bool useUserOverride)
        {
            if (culture < 0) throw new ArgumentOutOfRangeException(nameof(culture), culture, "culture ('" + culture.ToString() + "') must be a non-negative value.");
            if (culture == 127) return new NativeCultureInfo(null, useUserOverride);
            string? name = culture == CultureData.CustomUnspecified || culture == 0 ? null : CultureTables.NameOfLcid(culture);
            var data = name == null ? null : KeptData(name, useUserOverride);
            if (data == null) throw new CultureNotFoundException(nameof(culture), culture, "Culture is not supported.");
            return new NativeCultureInfo(data, useUserOverride);
        }

        /// <summary>The kept culture of an LCID (GetCultureInfo(int)).</summary>
        internal static NativeCultureInfo Get(int culture)
        {
            if (culture <= 0) throw new ArgumentOutOfRangeException(nameof(culture), "Positive number required.");
            if (culture == 127) return Invariant;
            string? name = culture == CultureData.CustomUnspecified ? null : CultureTables.NameOfLcid(culture);
            if (name == null) throw new CultureNotFoundException(nameof(culture), culture, "Culture is not supported.");
            return Get(name);
        }

        /// <summary>
        /// The culture's calendar (.NET's CultureInfo.Calendar), made when first asked for: a new one of its default calendar
        /// (CalendarIds' first; the Gregorian one for the invariant culture), read-only with the culture.
        /// </summary>
        internal static NativeCalendar CalendarOf(NativeCultureInfo culture)
        {
            if (culture.Calendar == null)
            {
                long outside = Lasting.Begin();
                var calendar = Calendars.Instance(culture.Data == null ? CalendarIds.Gregorian : culture.Data.CalendarIds[0]);
                calendar.SetReadOnlyState(culture.ReadOnly);
                culture.Calendar = calendar;
                Lasting.End(outside);
            }
            return culture.Calendar;
        }

        /// <summary>The cultures of the types, as .NET's IcuEnumCultures: the invariant one with the neutral ones, then ICU's available ones of the types.</summary>
        internal static CultureInfo[] Enumerate(CultureTypes types)
        {
            const CultureTypes all = CultureTypes.AllCultures | CultureTypes.UserCustomCulture | CultureTypes.ReplacementCultures
                | CultureTypes.WindowsOnlyCultures | CultureTypes.FrameworkCultures;
            if (types <= 0 || (types & ~all) != 0)
                throw new ArgumentOutOfRangeException(nameof(types), "Valid values are between NeutralCultures and FrameworkCultures, inclusive.");
            bool neutrals = (types & CultureTypes.NeutralCultures) != 0, specifics = (types & CultureTypes.SpecificCultures) != 0;
            var list = new List<CultureInfo>();
            if (neutrals || specifics)
            {
                if (neutrals) list.Add(NativeCultureInfo.Of(Invariant));
                var names = CultureData.AvailableNames();
                for (int i = 0; i < names.Length; i++)
                {
                    var culture = Get(names[i]);
                    bool neutral = culture.Data != null && culture.Data.Neutral;
                    if (neutrals && neutral || specifics && !neutral) list.Add(NativeCultureInfo.Of(culture));
                }
            }
            var result = list.ToArray();
            Object.Free(list);
            return result;
        }

        /// <summary>
        /// .NET's CultureInfo.Parent: the parent ICU names (the zh cultures' chains kept as .NET keeps them), a new culture of
        /// it with the culture's user overrides, the invariant culture where there is none or it cannot be made.
        /// </summary>
        internal static NativeCultureInfo ParentOf(NativeCultureInfo culture)
        {
            if (culture.Parent != null) return culture.Parent;
            if (culture.Data == null) return culture.Parent = Invariant;
            string parentName = culture.Data.ParentName;
            string name = culture.Name;
            if (parentName == "zh")
            {
                if (name.Length == 5 && name[2] == '-')
                {
                    if (name[3] == 'C' && name[4] == 'N' || name[3] == 'S' && name[4] == 'G') parentName = "zh-Hans";
                    else if (name[3] == 'H' && name[4] == 'K' || name[3] == 'M' && name[4] == 'O' || name[3] == 'T' && name[4] == 'W') parentName = "zh-Hant";
                }
                else if (name.Length > 8 && name.Substring(2, 4) == "-Han" && name[7] == '-')
                {
                    if (name[6] == 't') parentName = "zh-Hant";
                    else if (name[6] == 's') parentName = "zh-Hans";
                }
            }
            NativeCultureInfo parent;
            long outside = Lasting.Begin();
            if (parentName.Length == 0) parent = Invariant;
            else
            {
                var data = CultureData.Create(parentName, culture.UseUserOverride);
                parent = data == null ? Invariant : new NativeCultureInfo(data, culture.UseUserOverride);
            }
            Lasting.End(outside);
            culture.Parent = parent;
            return parent;
        }
    }

    /// <summary>
    /// Values kept by name in the order first kept, the names compared ordinally, or ignoring case as
    /// StringComparer.OrdinalIgnoreCase compares and hashes them, under a system lock (a slim reader/writer lock taken
    /// exclusively, not recursive), the table's own or its owner's: the core's caches of cultures, their data and their
    /// collators, and TimeZoneInfo's of the system's zones. Not the core's Dictionary nor C#'s lock (whose monitors a
    /// Dictionary keeps): every program reaches the current culture (a value type's ToString, from the handler of unhandled
    /// exceptions too), a program that asks for the time the local zone, and their default equality (Equality.Same, a call
    /// of object.Equals on a type parameter) would make every struct's Equals and GetHashCode reachable in those programs'
    /// pruning, where LLVM's optimizer took most of an hour over those of a struct of 4,096 fields (NativeExecution's
    /// large-structs).
    /// </summary>
    sealed unsafe class NamedTable<T> where T : class
    {
        readonly bool _ignoreCase;
#if UNIX
        int _lock;
#else
        nint _lock;
#endif
        // The names and values in the order kept; a slot holds its entry's index plus one, 0 where it is empty.
        string?[] _names = new string?[8];
        T?[] _values = new T?[8];
        int[] _slots = new int[16];
        int _count;

        public NamedTable() { }

        /// <summary>A table whose names are compared ignoring case, as StringComparer.OrdinalIgnoreCase compares them.</summary>
        public NamedTable(bool ignoreCase) { _ignoreCase = ignoreCase; }

        public void Enter()
        {
#if UNIX
            fixed (int* l = &_lock) LibSystem.AcquireLock(l);
#else
            fixed (nint* l = &_lock) Kernel32.AcquireSRWLockExclusive(l);
#endif
        }

        public void Exit()
        {
#if UNIX
            fixed (int* l = &_lock) LibSystem.ReleaseLock(l);
#else
            fixed (nint* l = &_lock) Kernel32.ReleaseSRWLockExclusive(l);
#endif
        }

        /// <summary>How many names are kept; the lock held.</summary>
        public int Count => _count;

        /// <summary>The value kept at an index of the order kept, 0 to Count - 1; the lock held.</summary>
        public T ValueAt(int index) => _values[index]!;

        /// <summary>The value kept by the name, or null; the lock held.</summary>
        public T? Find(string name)
        {
            int entry = _slots[Slot(name)];
            return entry == 0 ? null : _values[entry - 1];
        }

        /// <summary>Keeps the value by the name, in place of one kept by it before (whose name and place stay); the lock held.</summary>
        public void Set(string name, T value)
        {
            int slot = Slot(name);
            int entry = _slots[slot];
            if (entry != 0)
            {
                _values[entry - 1] = value;
                return;
            }
            if (_count == _names.Length)
            {
                Grow();
                slot = Slot(name);
            }
            _names[_count] = name;
            _values[_count] = value;
            _count++;
            _slots[slot] = _count;
        }

        /// <summary>Forgets every name and value; the lock held.</summary>
        public void Clear()
        {
            for (int i = 0; i < _count; i++)
            {
                _names[i] = null;
                _values[i] = null;
            }
            for (int i = 0; i < _slots.Length; i++) _slots[i] = 0;
            _count = 0;
        }

        /// <summary>
        /// The name's slot, or the empty one where it goes: open addressing from the name's FNV-1a hash (that of its code
        /// points' ordinal upper cases when ignoring case, as StringComparer.OrdinalIgnoreCase's), probed linearly.
        /// </summary>
        int Slot(string name)
        {
            uint hash;
            if (_ignoreCase) hash = (uint)Unicode.HashIgnoreCase(name);
            else
            {
                hash = 2166136261;
                for (int i = 0; i < name.Length; i++) hash = (hash ^ (uint)name[i]) * 16777619u;
            }
            int mask = _slots.Length - 1;
            int slot = (int)(hash & (uint)mask);
            int entry = _slots[slot];
            while (entry != 0 && !Same(_names[entry - 1]!, name))
            {
                slot = (slot + 1) & mask;
                entry = _slots[slot];
            }
            return slot;
        }

        bool Same(string kept, string name) =>
            _ignoreCase ? kept.Length == name.Length && Unicode.CompareIgnoreCase(kept, 0, name, 0, name.Length) == 0 : kept == name;

        /// <summary>Twice the room, the names and values copied in their order and their slots made again; the arrays the process's, outside any region.</summary>
        void Grow()
        {
            var names = _names;
            var values = _values;
            long outside = Lasting.Begin();
            _names = new string?[names.Length * 2];
            _values = new T?[names.Length * 2];
            _slots = new int[names.Length * 4];
            Lasting.End(outside);
            for (int i = 0; i < _count; i++)
            {
                _names[i] = names[i];
                _values[i] = values[i];
                _slots[Slot(names[i]!)] = i + 1;
            }
        }
    }

    static class StaticCultureInfoMembers
    {
        public static CultureInfo get_InvariantCulture() => NativeCultureInfo.Of(Cultures.Invariant);
        public static CultureInfo get_CurrentCulture() => NativeCultureInfo.Of(Cultures.Current);
        public static CultureInfo get_CurrentUICulture() => NativeCultureInfo.Of(Cultures.CurrentUI);
        public static CultureInfo get_InstalledUICulture() => NativeCultureInfo.Of(Cultures.UserUI);

        public static void set_CurrentCulture(CultureInfo value)
        {
            ArgumentNullException.ThrowIfNull(value);
            Cultures.SetCurrent(NativeCultureInfo.Of(value));
        }

        public static void set_CurrentUICulture(CultureInfo value)
        {
            ArgumentNullException.ThrowIfNull(value);
            Cultures.SetCurrentUI(NativeCultureInfo.Of(value));
        }

        public static CultureInfo? get_DefaultThreadCurrentCulture() => Cultures.DefaultThread == null ? null : NativeCultureInfo.Of(Cultures.DefaultThread);
        public static void set_DefaultThreadCurrentCulture(CultureInfo? value) => Cultures.DefaultThread = value == null ? null : NativeCultureInfo.Of(value);
        public static CultureInfo? get_DefaultThreadCurrentUICulture() => Cultures.DefaultThreadUI == null ? null : NativeCultureInfo.Of(Cultures.DefaultThreadUI);
        public static void set_DefaultThreadCurrentUICulture(CultureInfo? value) => Cultures.DefaultThreadUI = value == null ? null : NativeCultureInfo.Of(value);

        /// <summary>new CultureInfo(name): ICU's culture of the name, with user overrides, writable.</summary>
        public static CultureInfo New(string name) => NativeCultureInfo.Of(Cultures.New(name, true));
        public static CultureInfo New(string name, bool useUserOverride) => NativeCultureInfo.Of(Cultures.New(name, useUserOverride));
        public static CultureInfo New(int culture) => NativeCultureInfo.Of(Cultures.New(culture, true));
        public static CultureInfo New(int culture, bool useUserOverride) => NativeCultureInfo.Of(Cultures.New(culture, useUserOverride));

        public static CultureInfo GetCultureInfo(string name) => NativeCultureInfo.Of(Cultures.Get(name));
        public static CultureInfo GetCultureInfo(int culture) => NativeCultureInfo.Of(Cultures.Get(culture));

        /// <summary>GetCultureInfo(name, predefinedOnly): with predefinedOnly, a name among ICU's available locales only.</summary>
        public static CultureInfo GetCultureInfo(string name, bool predefinedOnly)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (predefinedOnly && name.Length > 0)
            {
                var data = Cultures.Data(name, false);
                bool found = false;
                if (data != null)
                {
                    var names = CultureData.AvailableNames();
                    for (int i = 0; i < names.Length && !found; i++) found = string.Equals(names[i], data.WindowsName, StringComparison.OrdinalIgnoreCase);
                }
                if (!found) throw new CultureNotFoundException(nameof(name), name, "Culture name '" + name + "' is not a predefined culture.");
            }
            return GetCultureInfo(name);
        }

        /// <summary>.NET's GetCultureInfoByIetfLanguageTag: the kept culture of the name, but the deprecated ids and alternate sorts.</summary>
        public static CultureInfo GetCultureInfoByIetfLanguageTag(string name)
        {
            if (name == "zh-CHT" || name == "zh-CHS")
                throw new CultureNotFoundException(nameof(name), "Culture IETF Name " + name + " is not a recognized IETF name.");
            var culture = GetCultureInfo(name);
            int lcid = CultureInfoMembers.get_LCID(culture);
            if (lcid > 0xFFFF || lcid == 0x040A)
                throw new CultureNotFoundException(nameof(name), "Culture IETF Name " + name + " is not a recognized IETF name.");
            return culture;
        }

        /// <summary>GetCultureInfo(name, altName): the name's culture with altName's collation and casing.</summary>
        public static CultureInfo GetCultureInfo(string name, string altName) => NativeCultureInfo.Of(Cultures.Get(name, altName));

        /// <summary>
        /// .NET's CreateSpecificCulture: the culture of the name, or of its first part where the name is none, and a neutral
        /// culture's specific one (.NET's table's), the invariant culture where it has none.
        /// </summary>
        public static CultureInfo CreateSpecificCulture(string name)
        {
            NativeCultureInfo culture;
            try
            {
                culture = Cultures.New(name, true);
            }
            catch (CultureNotFoundException)
            {
                int dash = name.IndexOf('-');
                if (dash < 0) throw;
                culture = Cultures.New(name.Substring(0, dash), true);
            }
            if (culture.Data == null || !culture.Data.Neutral) return NativeCultureInfo.Of(culture);
            string specific = culture.Data.SpecificName;
            Object.Free(culture);
            return NativeCultureInfo.Of(Cultures.New(specific, true));
        }

        public static CultureInfo[] GetCultures(CultureTypes types) => Cultures.Enumerate(types);

        public static CultureInfo ReadOnly(CultureInfo ci)
        {
            ArgumentNullException.ThrowIfNull(ci);
            var culture = NativeCultureInfo.Of(ci);
            return culture.ReadOnly ? ci : NativeCultureInfo.Of(culture.Copy(true));
        }
    }

    static class CultureInfoMembers
    {
        static NativeCultureInfo Of(CultureInfo culture) => NativeCultureInfo.Of(culture);

        public static string get_Name(this CultureInfo culture) => Of(culture).Name;

        public static int get_LCID(this CultureInfo culture) => Of(culture).Data?.Lcid ?? 127;

        public static int get_KeyboardLayoutId(this CultureInfo culture)
        {
            var data = Of(culture).Data;
            if (data == null) return 127;
            return data.Lcid == CultureData.CustomUnspecified ? 1033 : data.Lcid;
        }

        public static bool get_IsNeutralCulture(this CultureInfo culture) => Of(culture).Data?.Neutral ?? false;

        public static bool get_IsReadOnly(this CultureInfo culture) => Of(culture).ReadOnly;

        public static bool get_UseUserOverride(this CultureInfo culture) => Of(culture).UseUserOverride;

        /// <summary>.NET's: neutral or specific, installed, and a custom culture's where its LCID is a custom one.</summary>
        public static CultureTypes get_CultureTypes(this CultureInfo culture)
        {
            var types = (get_IsNeutralCulture(culture) ? CultureTypes.NeutralCultures : CultureTypes.SpecificCultures) | CultureTypes.InstalledWin32Cultures;
            int lcid = get_LCID(culture);
            if (lcid == CultureData.CustomUnspecified || lcid == 0x0C00) types |= CultureTypes.UserCustomCulture;
            return types;
        }

        const string InvariantDisplayName = "Invariant Language (Invariant Country)";

        public static string get_DisplayName(this CultureInfo culture)
        {
            var data = Of(culture).Data;
            if (data == null) return InvariantDisplayName;
            return data.DisplayName(Cultures.CurrentUI.Name);
        }

        public static string get_EnglishName(this CultureInfo culture) => Of(culture).Data?.EnglishName ?? InvariantDisplayName;

        public static string get_NativeName(this CultureInfo culture) => Of(culture).Data?.NativeName ?? InvariantDisplayName;

        public static string get_TwoLetterISOLanguageName(this CultureInfo culture) => Of(culture).Data?.TwoLetterIsoLanguageName ?? "iv";

        public static string get_ThreeLetterISOLanguageName(this CultureInfo culture) => Of(culture).Data?.ThreeLetterIsoLanguageName ?? "ivl";

        public static string get_ThreeLetterWindowsLanguageName(this CultureInfo culture)
        {
            var data = Of(culture).Data;
            if (data == null) return "IVL";
            return CultureTables.ThreeLetterWindowsLanguageName(data.RealName) ?? "ZZZ";
        }

        public static string get_IetfLanguageTag(this CultureInfo culture)
        {
            string name = Of(culture).Name;
            return name == "zh-CHT" ? "zh-Hant" : name == "zh-CHS" ? "zh-Hans" : name;
        }

        public static CultureInfo get_Parent(this CultureInfo culture) => NativeCultureInfo.Of(Cultures.ParentOf(Of(culture)));

        public static NumberFormatInfo get_NumberFormat(this CultureInfo culture) => NativeNumberFormatInfo.Of(Of(culture).Numbers);

        public static void set_NumberFormat(this CultureInfo culture, NumberFormatInfo value)
        {
            ArgumentNullException.ThrowIfNull(value);
            var native = Of(culture);
            if (native.ReadOnly) throw new InvalidOperationException("Instance is read-only.");
            native.NumberFormat = NativeNumberFormatInfo.Of(value);
        }

        public static DateTimeFormatInfo get_DateTimeFormat(this CultureInfo culture) => NativeDateTimeFormatInfo.Of(Of(culture).Dates);

        public static void set_DateTimeFormat(this CultureInfo culture, DateTimeFormatInfo value)
        {
            ArgumentNullException.ThrowIfNull(value);
            var native = Of(culture);
            if (native.ReadOnly) throw new InvalidOperationException("Instance is read-only.");
            native.DateTimeFormat = NativeDateTimeFormatInfo.Of(value);
        }

        public static TextInfo get_TextInfo(this CultureInfo culture) => NativeTextInfo.Of(Of(culture).Text);

        public static CompareInfo get_CompareInfo(this CultureInfo culture) => NativeCompareInfo.Of(Of(culture).Compare);

        public static Calendar get_Calendar(this CultureInfo culture) => (Calendar)(object)Cultures.CalendarOf(Of(culture));

        /// <summary>.NET's: a new calendar of each of the culture's calendars (CalendarIds, as ICU gives them), its default first.</summary>
        public static Calendar[] get_OptionalCalendars(this CultureInfo culture)
        {
            var native = Of(culture);
            if (native.Data == null) return new Calendar[] { (Calendar)(object)new NativeGregorianCalendar() };
            int[] ids = native.Data.CalendarIds;
            var calendars = new Calendar[ids.Length];
            for (int i = 0; i < ids.Length; i++) calendars[i] = (Calendar)(object)Calendars.Instance(ids[i]);
            return calendars;
        }

        public static object Clone(this CultureInfo culture) => NativeCultureInfo.Of(Of(culture).Copy(false));

        /// <summary>
        /// .NET's ClearCachedData (of any culture): the user's cultures and the local time zone read again when next asked for,
        /// and the cultures kept forgotten, so that GetCultureInfo makes new ones.
        /// </summary>
        public static void ClearCachedData(this CultureInfo culture) => Cultures.ClearCachedData();

        /// <summary>A culture's format of a type: its number format or its date and time format, else null.</summary>
        public static object? GetFormat(this CultureInfo culture, Type? formatType)
        {
            if (formatType == typeof(NumberFormatInfo)) return get_NumberFormat(culture);
            if (formatType == typeof(DateTimeFormatInfo)) return get_DateTimeFormat(culture);
            return null;
        }

        /// <summary>The culture the console shows instead where it cannot show this one's script (.NET's table's).</summary>
        public static CultureInfo GetConsoleFallbackUICulture(this CultureInfo culture)
        {
            var native = Of(culture);
            if (native.Data == null) return culture;
            string? name = CultureTables.ConsoleFallbackName(native.Data.RealName);
            return name == null ? NativeCultureInfo.Of(Cultures.Invariant) : StaticCultureInfoMembers.GetCultureInfo(name);
        }
    }

    /// <summary>
    /// .NET's TextInfo natively: a culture's casing, list separator, writing direction and code pages. Casing is the
    /// invariant culture's simple case mappings for every culture but Turkish and Azeri, whose i and I are dotted and dotless
    /// as .NET's ICU casing makes them (GlobalizationNative_ChangeCaseTurkish).
    /// </summary>
    sealed class NativeTextInfo : ICloneable
    {
        internal readonly string CultureName;
        internal readonly int Lcid;
        /// <summary>The culture's name, which ToString writes (the deprecated ids' own, where CultureName is their real culture's).</summary>
        readonly string _name;
        readonly string _realName;
        readonly bool _rightToLeft;
        /// <summary>
        /// How it cases (.NET's TextInfo with ICU): the invariant culture's simple mappings (InvariantCasing), every other
        /// culture's, which are those but for ı up to I and İ down to i (CultureCasing, as ICU's u_toupper and u_tolower), or
        /// Turkish and Azeri's, which also take i up to İ and I down to ı (TurkishCasing).
        /// </summary>
        internal readonly int Casing;
        internal const int InvariantCasing = 0, CultureCasing = 1, TurkishCasing = 2;
        const char DottedI = (char)0x0130, DotlessI = (char)0x0131;
        internal string ListSeparator;
        internal bool IsReadOnly;

        internal NativeTextInfo(NativeCultureInfo culture)
        {
            var data = culture.Data;
            // The deprecated ids' text info is their culture's (.NET's TextInfo takes the real name).
            CultureName = data == null ? "" : data.RealName;
            _name = culture.Name;
            _realName = CultureName;
            Lcid = data == null ? 127 : data.Lcid;
            _rightToLeft = data != null && data.IsRightToLeft;
            ListSeparator = data == null ? "," : data.ListSeparator;
            string language = data == null ? "" : data.TwoLetterIsoLanguageName;
            Casing = data == null ? InvariantCasing : language == "tr" || language == "az" ? TurkishCasing : CultureCasing;
        }

        NativeTextInfo(NativeTextInfo other)
        {
            CultureName = other.CultureName;
            _name = other._name;
            _realName = other._realName;
            Lcid = other.Lcid;
            _rightToLeft = other._rightToLeft;
            Casing = other.Casing;
            ListSeparator = other.ListSeparator;
        }

        internal NativeTextInfo Copy(NativeCultureInfo culture) => new NativeTextInfo(this);

        /// <summary>ICloneable's Clone, .NET's TextInfo's: a writable copy (TextInfoMembers.Clone; TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => TextInfoMembers.Clone(Of(this));

        internal static TextInfo Of(NativeTextInfo info) => (TextInfo)(object)info;

        internal static NativeTextInfo Of(TextInfo info) => (NativeTextInfo)(object)info;

        internal bool IsRightToLeft => _rightToLeft;

        internal int CodePage(int which) => _realName.Length == 0 ? (which == 0 ? 1252 : which == 1 ? 437 : which == 2 ? 10000 : 37) : CultureTables.CodePage(_realName, which);

        public override string ToString() => "TextInfo - " + _name;

        public override bool Equals(object? obj) => obj is NativeTextInfo other && CultureName == other.CultureName;

        public override int GetHashCode() => CultureName.GetHashCode();

        internal char ToLower(char c) => ToLower(c, Casing);

        internal char ToUpper(char c) => ToUpper(c, Casing);

        internal string ChangeCase(string s, bool toUpper) => ChangeCase(s, toUpper, Casing);

        /// <summary>
        /// .NET's ToTitleCase: each word's first letter in title case (the four digraphs' title forms, else the culture's upper
        /// case; IJ for a specific Dutch culture's ij), the rest of the word in lower case unless it has no lower-case letter (an acronym),
        /// an apostrophe ending a part of it; word separators (spaces, punctuation, symbols, controls) and other chars as they are.
        /// </summary>
        internal string ToTitleCase(string str)
        {
            if (str.Length == 0) return str;
            var result = new System.Text.StringBuilder();
            string? lower = null;
            // A specific Dutch culture's, as .NET's (its name begins with nl-, ignoring case), not the neutral one's.
            bool dutch = CultureName.StartsWith("nl-", StringComparison.OrdinalIgnoreCase);
            for (int i = 0; i < str.Length; i++)
            {
                var category = Category(str, i, out int length);
                if (IsLetter(category))
                {
                    if (dutch && i < str.Length - 1 && (str[i] == 'i' || str[i] == 'I') && (str[i + 1] == 'j' || str[i + 1] == 'J'))
                    {
                        result.Append("IJ");
                        i += 2;
                    }
                    else i = AddTitleLetter(result, str, i, length) + 1;
                    int start = i;
                    bool hasLower = category == UnicodeCategory.LowercaseLetter;
                    while (i < str.Length)
                    {
                        category = Category(str, i, out length);
                        if (IsLetter(category))
                        {
                            if (category == UnicodeCategory.LowercaseLetter) hasLower = true;
                            i += length;
                        }
                        else if (str[i] == '\'')
                        {
                            i++;
                            if (hasLower)
                            {
                                lower ??= ChangeCase(str, false);
                                result.Append(lower, start, i - start);
                            }
                            else result.Append(str, start, i - start);
                            start = i;
                            hasLower = true;
                        }
                        else if (!IsWordSeparator(category)) i += length;
                        else break;
                    }
                    int count = i - start;
                    if (count > 0)
                    {
                        if (hasLower)
                        {
                            lower ??= ChangeCase(str, false);
                            result.Append(lower, start, count);
                        }
                        else result.Append(str, start, count);
                    }
                    if (i < str.Length) i = AddNonLetter(result, str, i, length);
                }
                else i = AddNonLetter(result, str, i, length);
            }
            var text = result.ToString();
            Object.Free(result);
            return text;
        }

        /// <summary>The category of the char at an index, or of the pair it begins, with its length (.NET's GetUnicodeCategoryInternal).</summary>
        static UnicodeCategory Category(string s, int index, out int length)
        {
            if (char.IsHighSurrogate(s[index]) && index + 1 < s.Length && char.IsLowSurrogate(s[index + 1]))
            {
                length = 2;
                return CharUnicodeInfo.GetUnicodeCategory(char.ConvertToUtf32(s[index], s[index + 1]));
            }
            length = 1;
            return CharUnicodeInfo.GetUnicodeCategory(s[index]);
        }

        static bool IsLetter(UnicodeCategory category) => category <= UnicodeCategory.OtherLetter;

        /// <summary>Whether a category ends a word (.NET's c_wordSeparatorMask): separators, controls, formats, punctuation and symbols.</summary>
        static bool IsWordSeparator(UnicodeCategory category) => (0x1FFCF800 & (1 << (int)category)) != 0;

        /// <summary>A char, or the pair it begins, as it is; the index of its last char.</summary>
        static int AddNonLetter(System.Text.StringBuilder result, string s, int index, int length)
        {
            if (length == 2) result.Append(s[index++]);
            result.Append(s[index]);
            return index;
        }

        /// <summary>A word's first letter in title case (.NET's AddTitlecaseLetter): a pair by the culture's upper case; the index of its last char.</summary>
        int AddTitleLetter(System.Text.StringBuilder result, string s, int index, int length)
        {
            if (length == 2)
            {
                result.Append(ChangeCase(s.Substring(index, 2), true));
                return index + 1;
            }
            char c = s[index];
            switch (c)
            {
                case (char)0x01C4: case (char)0x01C5: case (char)0x01C6: result.Append((char)0x01C5); break;
                case (char)0x01C7: case (char)0x01C8: case (char)0x01C9: result.Append((char)0x01C8); break;
                case (char)0x01CA: case (char)0x01CB: case (char)0x01CC: result.Append((char)0x01CB); break;
                case (char)0x01F1: case (char)0x01F2: case (char)0x01F3: result.Append((char)0x01F2); break;
                default: result.Append(ToUpper(c)); break;
            }
            return index;
        }

        /// <summary>A char in lower case by a casing: the invariant culture's simple mapping, but İ to i for a culture's, and I to ı too for Turkish and Azeri.</summary>
        internal static char ToLower(char c, int casing)
        {
            if (casing != InvariantCasing)
            {
                if (c == DottedI) return 'i';
                if (c == 'I' && casing == TurkishCasing) return DotlessI;
            }
            return Unicode.ToLower(c);
        }

        /// <summary>A char in upper case by a casing: the invariant culture's simple mapping, but ı to I for a culture's, and i to İ too for Turkish and Azeri.</summary>
        internal static char ToUpper(char c, int casing)
        {
            if (casing != InvariantCasing)
            {
                if (c == DotlessI) return 'I';
                if (c == 'i' && casing == TurkishCasing) return DottedI;
            }
            return Unicode.ToUpper(c);
        }

        /// <summary>
        /// A string in another case by a casing: the invariant culture's simple mappings char by char and pair by pair, but for
        /// the chars a culture's or Turkish and Azeri's casing maps otherwise (ToLower, ToUpper), looked for first.
        /// </summary>
        internal static string ChangeCase(string s, bool toUpper, int casing)
        {
            if (casing == InvariantCasing || !CasedOtherwise(s, toUpper, casing)) return Unicode.ChangeCase(s, toUpper);
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                // A pair's case is the invariant one's, as for every culture, mapped below.
                chars[i] = char.IsSurrogate(c) ? c : toUpper ? ToUpper(c, casing) : ToLower(c, casing);
            }
            var text = new string(chars);
            return HasSurrogates(s) ? Unicode.ChangeCase(text, toUpper) : text;
        }

        /// <summary>Whether a string has a char the casing maps otherwise than the invariant culture: ı up and İ down, and Turkish and Azeri's i up and I down.</summary>
        static bool CasedOtherwise(string s, bool toUpper, int casing)
        {
            bool turkish = casing == TurkishCasing;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (toUpper ? c == DotlessI || turkish && c == 'i' : c == DottedI || turkish && c == 'I') return true;
            }
            return false;
        }

        static bool HasSurrogates(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (char.IsSurrogate(s[i])) return true;
            return false;
        }
    }

    static class StaticTextInfoMembers
    {
        public static TextInfo ReadOnly(TextInfo textInfo)
        {
            ArgumentNullException.ThrowIfNull(textInfo);
            var info = NativeTextInfo.Of(textInfo);
            if (info.IsReadOnly) return textInfo;
            var copy = info.Copy(Cultures.Invariant);
            copy.IsReadOnly = true;
            return NativeTextInfo.Of(copy);
        }
    }

    static class TextInfoMembers
    {
        public static char ToLower(this TextInfo textInfo, char c) => NativeTextInfo.Of(textInfo).ToLower(c);
        public static char ToUpper(this TextInfo textInfo, char c) => NativeTextInfo.Of(textInfo).ToUpper(c);
        public static string ToLower(this TextInfo textInfo, string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return NativeTextInfo.Of(textInfo).ChangeCase(str, false);
        }
        public static string ToUpper(this TextInfo textInfo, string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return NativeTextInfo.Of(textInfo).ChangeCase(str, true);
        }
        public static string ToTitleCase(this TextInfo textInfo, string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return NativeTextInfo.Of(textInfo).ToTitleCase(str);
        }
        public static string get_CultureName(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).CultureName;
        public static int get_LCID(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).Lcid;
        public static bool get_IsReadOnly(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).IsReadOnly;
        public static bool get_IsRightToLeft(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).IsRightToLeft;
        public static int get_ANSICodePage(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).CodePage(0);
        public static int get_OEMCodePage(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).CodePage(1);
        public static int get_MacCodePage(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).CodePage(2);
        public static int get_EBCDICCodePage(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).CodePage(3);
        public static string get_ListSeparator(this TextInfo textInfo) => NativeTextInfo.Of(textInfo).ListSeparator;
        public static void set_ListSeparator(this TextInfo textInfo, string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            var info = NativeTextInfo.Of(textInfo);
            if (info.IsReadOnly) throw new InvalidOperationException("Instance is read-only.");
            info.ListSeparator = value;
        }
        public static object Clone(this TextInfo textInfo) => NativeTextInfo.Of(NativeTextInfo.Of(textInfo).Copy(Cultures.Invariant));
    }

    /// <summary>
    /// .NET's CompareInfo natively: a culture's collation, ICU's collator of its locale with .NET's options (Collation.cs),
    /// the invariant culture's ICU's root collation.
    /// </summary>
    sealed class NativeCompareInfo
    {
        internal readonly string Name;
        internal readonly int Lcid;
        /// <summary>The ICU locale whose collator orders, null for the invariant culture's root collation.</summary>
        internal readonly string? Locale;
        /// <summary>The culture's comparers of no options and of IgnoreCase (StringComparer.CurrentCulture's where it is the current one), kept with it.</summary>
        internal CultureComparer? Comparer, ComparerIgnoreCase;
        /// <summary>Whether .NET's searches match ASCII ordinally first (_isAsciiEqualityOrdinal: the root's and English's collations).</summary>
        internal readonly bool AsciiOrdinal;
        /// <summary>The collation's version, made when first asked for (.NET's m_SortVersion).</summary>
        NativeSortVersion? _version;

        internal NativeCompareInfo(string name, int lcid, string? locale)
        {
            Name = name;
            Lcid = lcid;
            Locale = locale;
            AsciiOrdinal = CollationSearch.AsciiOrdinal(name);
        }

        /// <summary>.NET's IcuGetSortVersion: the collator's ICU version, and the LCID in the sort id's last bytes.</summary>
        internal NativeSortVersion Version
        {
            get
            {
                if (_version == null)
                {
                    int version = Collation.Version(Locale);
                    long outside = Lasting.Begin();
                    _version = new NativeSortVersion(version, Lcid, new Guid(version, 0, 0, 0, 0, 0, 0, (byte)(Lcid >> 24), (byte)((Lcid & 0xFF0000) >> 16), (byte)((Lcid & 0xFF00) >> 8), (byte)(Lcid & 0xFF)));
                    Lasting.End(outside);
                }
                return _version;
            }
        }

        internal static CompareInfo Of(NativeCompareInfo info) => (CompareInfo)(object)info;

        internal static NativeCompareInfo Of(CompareInfo info) => (NativeCompareInfo)(object)info;

        public override string ToString() => "CompareInfo - " + Name;

        public override bool Equals(object? value) => value is NativeCompareInfo other && Name == other.Name;

        public override int GetHashCode() => Name.GetHashCode();

        /// <summary>Two ranges compared as .NET's CompareInfo.Compare: null first, then the collation with the options.</summary>
        internal int Compare(string? a, int aStart, int aLength, string? b, int bStart, int bLength, CompareOptions options)
        {
            if (a == null || b == null)
            {
                Collation.Check(options);
                if ((object?)a == b) return 0;
                return a == null ? -1 : 1;
            }
            return Collation.Compare(a, aStart, aLength, b, bStart, bLength, options, Locale);
        }
    }

    /// <summary>.NET's GlobalizationExtensions: CompareInfo's comparers.</summary>
    static class StaticGlobalizationExtensionsMembers
    {
        /// <summary>.NET's GetStringComparer: the ordinal comparers for the ordinal options, else a new comparer of the collation with the options.</summary>
        public static StringComparer GetStringComparer(CompareInfo compareInfo, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(compareInfo);
            if (options == CompareOptions.Ordinal) return StringComparer.Ordinal;
            if (options == CompareOptions.OrdinalIgnoreCase) return StringComparer.OrdinalIgnoreCase;
            return CultureComparer.New(options, NativeCompareInfo.Of(compareInfo));
        }
    }

    static class StaticCompareInfoMembers
    {
        public static CompareInfo GetCompareInfo(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            return CultureInfoMembers.get_CompareInfo(StaticCultureInfoMembers.GetCultureInfo(name));
        }

        /// <summary>The culture's compare info, the LCIDs of custom cultures (LOCALE_CUSTOM_DEFAULT and LOCALE_CUSTOM_UNSPECIFIED) refused first, as .NET's.</summary>
        public static CompareInfo GetCompareInfo(int culture)
        {
            if (culture == 0x0C00 || culture == 0x1000) throw new ArgumentException("Customized cultures cannot be passed by LCID, only by name.", nameof(culture));
            return CultureInfoMembers.get_CompareInfo(StaticCultureInfoMembers.GetCultureInfo(culture));
        }

        /// <summary>
        /// .NET's, which takes only its core library's assembly: natively every Assembly is the program's one (Type.Assembly,
        /// RuntimeAssembly.Program), which is the core's too, so only null is refused (the language reference says so).
        /// </summary>
        public static CompareInfo GetCompareInfo(int culture, System.Reflection.Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));
            return GetCompareInfo(culture);
        }

        public static CompareInfo GetCompareInfo(string name, System.Reflection.Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(name, nameof(name));
            ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));
            return GetCompareInfo(name);
        }

        public static bool IsSortable(char ch) => IsSortable(new string(ch, 1));

        public static bool IsSortable(string text)
        {
            ArgumentNullException.ThrowIfNull(text, nameof(text));
            return Sortable(text);
        }

        public static bool IsSortable(ReadOnlySpan<char> text) => Sortable(new string(text));

        public static bool IsSortable(NativeRune value) => Sortable(value.ToString());

        /// <summary>
        /// .NET's IcuIsSortable: not empty, without a lone surrogate, private use or unassigned code point (by .NET's own
        /// categories, Rune.GetUnicodeCategory, which the core's Unicode tables are).
        /// </summary>
        static bool Sortable(string text)
        {
            if (text.Length == 0) return false;
            for (int i = 0; i < text.Length; i++)
            {
                int c = text[i];
                if (c >= 0xD800 && c <= 0xDFFF)
                {
                    if (c > 0xDBFF || i + 1 == text.Length || text[i + 1] < 0xDC00 || text[i + 1] > 0xDFFF) return false;
                    c = 0x10000 + (c - 0xD800 << 10) + (text[i + 1] - 0xDC00);
                    i++;
                }
                var category = Unicode.Category(c);
                if (category == UnicodeCategory.PrivateUse || category == UnicodeCategory.OtherNotAssigned) return false;
            }
            return true;
        }
    }

    static class CompareInfoMembers
    {
        static NativeCompareInfo Of(CompareInfo info) => NativeCompareInfo.Of(info);

        public static string get_Name(this CompareInfo info) => Of(info).Name;
        public static int get_LCID(this CompareInfo info) => Of(info).Lcid;

        public static int Compare(this CompareInfo info, string? string1, string? string2) => Compare(info, string1, string2, CompareOptions.None);

        public static int Compare(this CompareInfo info, string? string1, string? string2, CompareOptions options) =>
            Of(info).Compare(string1, 0, string1?.Length ?? 0, string2, 0, string2?.Length ?? 0, options);

        public static int Compare(this CompareInfo info, string? string1, int offset1, string? string2, int offset2) =>
            Compare(info, string1, offset1, string2, offset2, CompareOptions.None);

        public static int Compare(this CompareInfo info, string? string1, int offset1, string? string2, int offset2, CompareOptions options) =>
            Compare(info, string1, offset1, string1 == null ? 0 : string1.Length - offset1, string2, offset2, string2 == null ? 0 : string2.Length - offset2, options);

        public static int Compare(this CompareInfo info, string? string1, int offset1, int length1, string? string2, int offset2, int length2) =>
            Compare(info, string1, offset1, length1, string2, offset2, length2, CompareOptions.None);

        /// <summary>.NET's CompareInfo.Compare of ranges, with its checks: a range outside its string fails.</summary>
        public static int Compare(this CompareInfo info, string? string1, int offset1, int length1, string? string2, int offset2, int length2, CompareOptions options)
        {
            if (string1 == null || string2 == null)
            {
                if (offset1 != 0 || length1 != 0 || offset2 != 0 || length2 != 0)
                {
                    if (string1 == null && (offset1 != 0 || length1 != 0) || string2 == null && (offset2 != 0 || length2 != 0))
                        throw new ArgumentOutOfRangeException(string1 == null ? "string1" : "string2", "Offset and length must refer to a position in the string.");
                }
            }
            else
            {
                ArgumentOutOfRangeException.ThrowIfNegative(length1, "length1");
                ArgumentOutOfRangeException.ThrowIfNegative(length2, "length2");
                ArgumentOutOfRangeException.ThrowIfNegative(offset1, "offset1");
                ArgumentOutOfRangeException.ThrowIfNegative(offset2, "offset2");
                if (offset1 > string1.Length - length1) throw new ArgumentOutOfRangeException("string1", "Offset and length must refer to a position in the string.");
                if (offset2 > string2.Length - length2) throw new ArgumentOutOfRangeException("string2", "Offset and length must refer to a position in the string.");
            }
            return Of(info).Compare(string1, offset1, length1, string2, offset2, length2, options);
        }

        /// <summary>A string's hash by the collation, of its sort key, so that strings it finds equal hash alike.</summary>
        public static int GetHashCode(this CompareInfo info, string source, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (options == CompareOptions.Ordinal) return source.GetHashCode();
            if (options == CompareOptions.OrdinalIgnoreCase) return source.GetHashCode(StringComparison.OrdinalIgnoreCase);
            return Collation.Hash(source, options, Of(info).Locale);
        }

        /// <summary>Two spans compared as the strings they spell (an empty span an empty string, never null).</summary>
        public static int Compare(this CompareInfo info, ReadOnlySpan<char> string1, ReadOnlySpan<char> string2, CompareOptions options) =>
            Of(info).Compare(new string(string1), 0, string1.Length, new string(string2), 0, string2.Length, options);

        /// <summary>A span's hash as the string it spells.</summary>
        public static int GetHashCode(this CompareInfo info, ReadOnlySpan<char> source, CompareOptions options) => GetHashCode(info, new string(source), options);

        // ----- Searches (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"): .NET 10's, by the collation's search
        // (CollationSearch), with .NET's checks in its order; a span searched as the string it spells. -----

        const string IndexLessOrEqual = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
        const string IndexLess = "Index was out of range. Must be non-negative and less than the size of the collection.";
        const string CountInRange = "Count must be positive and count must refer to a location within the string/array/collection.";

        /// <summary>.NET's String.TryGetSpan: whether count chars from start are within s.</summary>
        static bool InRange(string s, int start, int count) => (ulong)(uint)start + (ulong)(uint)count <= (ulong)(uint)s.Length;

        /// <summary>value searched in a range of source by the compare info's collation, from the start or from the end, the matched length where asked.</summary>
        static unsafe int Find(CompareInfo info, string source, int start, int length, string value, CompareOptions options, int* matchLength, bool fromBeginning)
        {
            var self = Of(info);
            return CollationSearch.Search(source, start, length, value, options, self.Locale, self.AsciiOrdinal, matchLength, fromBeginning);
        }

        static unsafe bool Affix(CompareInfo info, string source, string affix, CompareOptions options, int* matchLength, bool prefix)
        {
            var self = Of(info);
            return CollationSearch.Affix(source, 0, source.Length, affix, options, self.Locale, self.AsciiOrdinal, matchLength, prefix);
        }

        public static int IndexOf(this CompareInfo info, string source, char value) => IndexOf(info, source, value, CompareOptions.None);

        public static int IndexOf(this CompareInfo info, string source, string value) => IndexOf(info, source, value, CompareOptions.None);

        public static unsafe int IndexOf(this CompareInfo info, string source, char value, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            return Find(info, source, 0, source.Length, new string(value, 1), options, null, true);
        }

        public static unsafe int IndexOf(this CompareInfo info, string source, string value, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            return Find(info, source, 0, source.Length, value, options, null, true);
        }

        public static int IndexOf(this CompareInfo info, string source, char value, int startIndex) => IndexOf(info, source, value, startIndex, CompareOptions.None);

        public static int IndexOf(this CompareInfo info, string source, string value, int startIndex) => IndexOf(info, source, value, startIndex, CompareOptions.None);

        public static int IndexOf(this CompareInfo info, string source, char value, int startIndex, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            return IndexOf(info, source, value, startIndex, source.Length - startIndex, options);
        }

        public static int IndexOf(this CompareInfo info, string source, string value, int startIndex, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            return IndexOf(info, source, value, startIndex, source.Length - startIndex, options);
        }

        public static int IndexOf(this CompareInfo info, string source, char value, int startIndex, int count) => IndexOf(info, source, value, startIndex, count, CompareOptions.None);

        public static int IndexOf(this CompareInfo info, string source, string value, int startIndex, int count) => IndexOf(info, source, value, startIndex, count, CompareOptions.None);

        public static int IndexOf(this CompareInfo info, string source, char value, int startIndex, int count, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            var self = Of(info);
            return IndexOfRange(source, new string(value, 1), startIndex, count, options, self.Locale, self.AsciiOrdinal);
        }

        public static int IndexOf(this CompareInfo info, string source, string value, int startIndex, int count, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            var self = Of(info);
            return IndexOfRange(source, value, startIndex, count, options, self.Locale, self.AsciiOrdinal);
        }

        /// <summary>
        /// .NET's IndexOf of a range by the collation of a locale (CollationSearch's): startIndex checked first, then count;
        /// the index in source. String's searches by culture share it.
        /// </summary>
        internal static unsafe int IndexOfRange(string source, string value, int startIndex, int count, CompareOptions options, string? locale, bool ascii)
        {
            if (!InRange(source, startIndex, count))
                throw (uint)startIndex > (uint)source.Length ? new ArgumentOutOfRangeException(nameof(startIndex), IndexLessOrEqual) : new ArgumentOutOfRangeException(nameof(count), CountInRange);
            int found = CollationSearch.Search(source, startIndex, count, value, options, locale, ascii, null, true);
            return found >= 0 ? found + startIndex : found;
        }

        public static unsafe int IndexOf(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> value, CompareOptions options)
        {
            var text = new string(source);
            return Find(info, text, 0, text.Length, new string(value), options, null, true);
        }

        public static unsafe int IndexOf(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> value, CompareOptions options, out int matchLength)
        {
            var text = new string(source);
            int length;
            int found = Find(info, text, 0, text.Length, new string(value), options, &length, true);
            matchLength = length;
            return found;
        }

        public static unsafe int IndexOf(this CompareInfo info, ReadOnlySpan<char> source, NativeRune value, CompareOptions options)
        {
            var text = new string(source);
            return Find(info, text, 0, text.Length, value.ToString(), options, null, true);
        }

        public static int LastIndexOf(this CompareInfo info, string source, char value) => LastIndexOf(info, source, value, CompareOptions.None);

        public static int LastIndexOf(this CompareInfo info, string source, string value) => LastIndexOf(info, source, value, CompareOptions.None);

        public static unsafe int LastIndexOf(this CompareInfo info, string source, char value, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            return Find(info, source, 0, source.Length, new string(value, 1), options, null, false);
        }

        public static unsafe int LastIndexOf(this CompareInfo info, string source, string value, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            return Find(info, source, 0, source.Length, value, options, null, false);
        }

        public static int LastIndexOf(this CompareInfo info, string source, char value, int startIndex) => LastIndexOf(info, source, value, startIndex, startIndex + 1, CompareOptions.None);

        public static int LastIndexOf(this CompareInfo info, string source, string value, int startIndex) => LastIndexOf(info, source, value, startIndex, startIndex + 1, CompareOptions.None);

        public static int LastIndexOf(this CompareInfo info, string source, char value, int startIndex, CompareOptions options) => LastIndexOf(info, source, value, startIndex, startIndex + 1, options);

        public static int LastIndexOf(this CompareInfo info, string source, string value, int startIndex, CompareOptions options) => LastIndexOf(info, source, value, startIndex, startIndex + 1, options);

        public static int LastIndexOf(this CompareInfo info, string source, char value, int startIndex, int count) => LastIndexOf(info, source, value, startIndex, count, CompareOptions.None);

        public static int LastIndexOf(this CompareInfo info, string source, string value, int startIndex, int count) => LastIndexOf(info, source, value, startIndex, count, CompareOptions.None);

        public static int LastIndexOf(this CompareInfo info, string source, char value, int startIndex, int count, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            var self = Of(info);
            return LastIndexOfRange(source, new string(value, 1), startIndex, count, options, self.Locale, self.AsciiOrdinal);
        }

        public static int LastIndexOf(this CompareInfo info, string source, string value, int startIndex, int count, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            var self = Of(info);
            return LastIndexOfRange(source, value, startIndex, count, options, self.Locale, self.AsciiOrdinal);
        }

        /// <summary>
        /// .NET's LastIndexOf of the count chars ending at startIndex by the collation of a locale (CollationSearch's):
        /// startIndex at the string's end allowed, as the last char with count one less, and on an empty string -1 with any
        /// count; startIndex checked first, then count. String's LastIndexOf shares it, ordinally too, as .NET's.
        /// </summary>
        internal static unsafe int LastIndexOfRange(string source, string value, int startIndex, int count, CompareOptions options, string? locale, bool ascii)
        {
            while ((uint)startIndex >= (uint)source.Length)
            {
                if (startIndex == -1 && source.Length == 0)
                {
                    count = 0;
                    break;
                }
                if (startIndex != source.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexLess);
                startIndex--;
                if (count > 0) count--;
            }
            startIndex = startIndex - count + 1;
            if (!InRange(source, startIndex, count)) throw new ArgumentOutOfRangeException(nameof(count), CountInRange);
            int found = CollationSearch.Search(source, startIndex, count, value, options, locale, ascii, null, false);
            return found >= 0 ? found + startIndex : found;
        }

        public static unsafe int LastIndexOf(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> value, CompareOptions options)
        {
            var text = new string(source);
            return Find(info, text, 0, text.Length, new string(value), options, null, false);
        }

        public static unsafe int LastIndexOf(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> value, CompareOptions options, out int matchLength)
        {
            var text = new string(source);
            int length;
            int found = Find(info, text, 0, text.Length, new string(value), options, &length, false);
            matchLength = length;
            return found;
        }

        public static unsafe int LastIndexOf(this CompareInfo info, ReadOnlySpan<char> source, NativeRune value, CompareOptions options)
        {
            var text = new string(source);
            return Find(info, text, 0, text.Length, value.ToString(), options, null, false);
        }

        public static bool IsPrefix(this CompareInfo info, string source, string prefix) => IsPrefix(info, source, prefix, CompareOptions.None);

        public static unsafe bool IsPrefix(this CompareInfo info, string source, string prefix, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(prefix, nameof(prefix));
            return Affix(info, source, prefix, options, null, true);
        }

        public static unsafe bool IsPrefix(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> prefix, CompareOptions options) =>
            Affix(info, new string(source), new string(prefix), options, null, true);

        public static unsafe bool IsPrefix(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> prefix, CompareOptions options, out int matchLength)
        {
            int length;
            bool matched = Affix(info, new string(source), new string(prefix), options, &length, true);
            matchLength = length;
            return matched;
        }

        public static bool IsSuffix(this CompareInfo info, string source, string suffix) => IsSuffix(info, source, suffix, CompareOptions.None);

        public static unsafe bool IsSuffix(this CompareInfo info, string source, string suffix, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            ArgumentNullException.ThrowIfNull(suffix, nameof(suffix));
            return Affix(info, source, suffix, options, null, false);
        }

        public static unsafe bool IsSuffix(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> suffix, CompareOptions options) =>
            Affix(info, new string(source), new string(suffix), options, null, false);

        public static unsafe bool IsSuffix(this CompareInfo info, ReadOnlySpan<char> source, ReadOnlySpan<char> suffix, CompareOptions options, out int matchLength)
        {
            int length;
            bool matched = Affix(info, new string(source), new string(suffix), options, &length, false);
            matchLength = length;
            return matched;
        }

        // ----- Sort keys and the version (the same TO-DO): ICU's sort keys of the collators .NET makes, as .NET's. -----

        /// <summary>The options a sort key takes (.NET's ValidCompareMaskOffFlags' complement): the linguistic ones, NumericOrdering and StringSort.</summary>
        const int SortKeyOptions = 0x3F | 0x20000000;

        public static SortKey GetSortKey(this CompareInfo info, string source) => GetSortKey(info, source, CompareOptions.None);

        public static unsafe SortKey GetSortKey(this CompareInfo info, string source, CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(source, nameof(source));
            if (((int)options & ~SortKeyOptions) != 0) throw new ArgumentException("Value of flags is invalid.", nameof(options));
            var self = Of(info);
            int length = Collation.SortKey(source, 0, source.Length, options, self.Locale, (byte*)0, 0);
            var key = new byte[length];
            int written;
            fixed (byte* start = key) written = Collation.SortKey(source, 0, source.Length, options, self.Locale, start, length);
            if (written != length) throw new ArgumentException("External component has thrown an exception.");
            return NativeSortKey.Of(new NativeSortKey(self, source, options, key));
        }

        public static unsafe int GetSortKey(this CompareInfo info, ReadOnlySpan<char> source, Span<byte> destination, CompareOptions options)
        {
            if (((int)options & ~SortKeyOptions) != 0) throw new ArgumentException("Value of flags is invalid.", nameof(options));
            var text = new string(source);
            int length;
            fixed (byte* start = destination) length = Collation.SortKey(text, 0, text.Length, options, Of(info).Locale, start, destination.Length);
            if ((uint)length > (uint)destination.Length)
            {
                if (length > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
                throw new ArgumentException("External component has thrown an exception.");
            }
            return length;
        }

        public static unsafe int GetSortKeyLength(this CompareInfo info, ReadOnlySpan<char> source, CompareOptions options)
        {
            if (((int)options & ~SortKeyOptions) != 0) throw new ArgumentException("Value of flags is invalid.", nameof(options));
            var text = new string(source);
            return Collation.SortKey(text, 0, text.Length, options, Of(info).Locale, (byte*)0, 0);
        }

        public static SortVersion get_Version(this CompareInfo info) => NativeSortVersion.Of(Of(info).Version);
    }
}

namespace System.Globalization
{
    /// <summary>.NET's CultureNotFoundException: an argument exception naming the culture that was not found.</summary>
    public class CultureNotFoundException : ArgumentException
    {
        readonly string? _invalidCultureName;
        readonly int? _invalidCultureId;

        public CultureNotFoundException() : base("Culture is not supported.") { }
        public CultureNotFoundException(string? message) : base(message) { }
        public CultureNotFoundException(string? paramName, string? message) : base(message, paramName) { }
        public CultureNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
        public CultureNotFoundException(string? paramName, string? invalidCultureName, string? message) : base(message, paramName) { _invalidCultureName = invalidCultureName; }
        public CultureNotFoundException(string? message, string? invalidCultureName, Exception? innerException) : base(message, innerException) { _invalidCultureName = invalidCultureName; }
        public CultureNotFoundException(string? paramName, int invalidCultureId, string? message) : base(message, paramName) { _invalidCultureId = invalidCultureId; }
        public CultureNotFoundException(string? message, int invalidCultureId, Exception? innerException) : base(message, innerException) { _invalidCultureId = invalidCultureId; }

        public virtual int? InvalidCultureId => _invalidCultureId;
        public virtual string? InvalidCultureName => _invalidCultureName;

        public override string Message
        {
            get
            {
                string message = base.Message;
                if (_invalidCultureId != null)
                {
                    int id = _invalidCultureId.Value;
                    return message + "\r\n" + id.ToString() + " (0x" + id.ToString("x4") + ") is an invalid culture identifier.";
                }
                if (_invalidCultureName != null) return message + "\r\n" + _invalidCultureName + " is an invalid culture identifier.";
                return message;
            }
        }
    }
}
