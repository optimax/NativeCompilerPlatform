// TimeZoneInfo on Windows (TO-DO "Native C#: TimeZoneInfo"), as .NET 10's TimeZoneInfo.Win32.cs: the system's zones from
// the registry's HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Time Zones, each key's TZI (its base offset and
// standard rule) and Dynamic DST (a rule for each year from FirstEntry to LastEntry, the first and last extended to
// the range's ends), its names the MUI strings of tzres.dll's resources in the UI language (the first of Windows'
// preferred UI languages, .NET's default CurrentUICulture, then its parents), else the key's plain values; Local the
// zone GetDynamicTimeZoneInformation names, or one of its data; DateTime.Now's offset by the current year's rule
// (GetTimeZoneInformation), as .NET's fast path; IANA ids through ICU (icu.dll's ucal_getWindowsTimeZoneID and
// ucal_getTimeZoneIDForWindowsID), as .NET uses it.
#nullable enable

namespace System
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using NativeCore;

    public sealed partial class TimeZoneInfo
    {
        const string TimeZonesRegistryHive = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Time Zones";
        const string DisplayValue = "Display", DaylightValue = "Dlt", StandardValue = "Std";
        const string MuiDisplayValue = "MUI_Display", MuiDaylightValue = "MUI_Dlt", MuiStandardValue = "MUI_Std";
        const string TimeZoneInfoValue = "TZI", FirstEntryValue = "FirstEntry", LastEntryValue = "LastEntry";
        const string InvariantUtcStandardDisplayName = "Coordinated Universal Time";

        /// <summary>A SYSTEMTIME as the registry's and the system's zone data have it.</summary>
        struct SystemTime
        {
            public int Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;

            public static SystemTime Read(byte[] bytes, int at) => new SystemTime
            {
                Year = Short(bytes, at), Month = Short(bytes, at + 2), DayOfWeek = Short(bytes, at + 4), Day = Short(bytes, at + 6),
                Hour = Short(bytes, at + 8), Minute = Short(bytes, at + 10), Second = Short(bytes, at + 12), Milliseconds = Short(bytes, at + 14),
            };

            public bool Equals(SystemTime other) =>
                Year == other.Year && Month == other.Month && DayOfWeek == other.DayOfWeek && Day == other.Day && Hour == other.Hour
                && Minute == other.Minute && Second == other.Second && Milliseconds == other.Milliseconds;
        }

        /// <summary>REG_TZI_FORMAT: the biases and the transitions of a zone's rule (the registry's TZI and Dynamic DST values, 44 bytes).</summary>
        struct RegTzi
        {
            public int Bias, StandardBias, DaylightBias;
            public SystemTime StandardDate, DaylightDate;
        }

        static int Short(byte[] bytes, int at) => bytes[at] | bytes[at + 1] << 8;

        static int Int(byte[] bytes, int at) => bytes[at] | bytes[at + 1] << 8 | bytes[at + 2] << 16 | bytes[at + 3] << 24;

        /// <summary>A zone's rule as the registry stores it.</summary>
        static RegTzi TziOfRegistry(byte[] bytes) => new RegTzi
        {
            Bias = Int(bytes, 0), StandardBias = Int(bytes, 4), DaylightBias = Int(bytes, 8), StandardDate = SystemTime.Read(bytes, 12), DaylightDate = SystemTime.Read(bytes, 28),
        };

        /// <summary>A TIME_ZONE_INFORMATION's (the start of a TIME_DYNAMIC_ZONE_INFORMATION's) rule.</summary>
        static RegTzi TziOfSystem(byte[] bytes) => new RegTzi
        {
            Bias = Int(bytes, 0), StandardDate = SystemTime.Read(bytes, 68), StandardBias = Int(bytes, 84), DaylightDate = SystemTime.Read(bytes, 152), DaylightBias = Int(bytes, 168),
        };

        /// <summary>A TIME_ZONE_INFORMATION's name of 32 chars at an offset, up to its zero.</summary>
        static string NameOfSystem(byte[] bytes, int at, int most)
        {
            int length = 0;
            while (length < most && Short(bytes, at + 2 * length) != 0) length++;
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = (char)Short(bytes, at + 2 * i);
            return new string(chars);
        }

        // ----- Local -----

        /// <summary>The current year's offset and rule, which DateTime.Now's offset takes: .NET's fast path, kept for the year.</summary>
        sealed class OffsetAndRule
        {
            public readonly int Year;
            public readonly TimeSpan Offset;
            public readonly AdjustmentRule? Rule;

            public OffsetAndRule(int year, TimeSpan offset, AdjustmentRule? rule)
            {
                Year = year;
                Offset = offset;
                Rule = rule;
            }
        }

#if !UNIX
        /// <summary>The zone GetDynamicTimeZoneInformation names, else the registry's of the same data, else one of the data itself.</summary>
        static unsafe TimeZoneInfo GetLocalTimeZone(CachedData cachedData)
        {
            var dynamic = new byte[432];
            uint result;
            fixed (byte* information = dynamic) result = Kernel32.GetDynamicTimeZoneInformation(information);
            if (result == 0xFFFFFFFF) return CreateCustomTimeZone(LocalId, TimeSpan.Zero, LocalId, LocalId);
            string keyName = NameOfSystem(dynamic, 172, 128);
            bool dstDisabled = dynamic[428] != 0;
            if (keyName.Length != 0)
            {
                TimeZoneInfoResult found = TryGetTimeZone(keyName, dstDisabled, out TimeZoneInfo? zone, out Exception? e, cachedData);
                if (e != null) Object.Free(e);
                if (found == TimeZoneInfoResult.Success) return zone!;
            }
            string? id = FindIdFromTimeZoneInformation(dynamic, out dstDisabled);
            if (id != null)
            {
                TimeZoneInfoResult found = TryGetTimeZone(id, dstDisabled, out TimeZoneInfo? zone, out Exception? e, cachedData);
                if (e != null) Object.Free(e);
                if (found == TimeZoneInfoResult.Success) return zone!;
            }
            return GetLocalTimeZoneFromWin32Data(dynamic, dstDisabled);
        }

        /// <summary>The registry's zone whose TZI and standard name are the system's data, as .NET's FindIdFromTimeZoneInformation.</summary>
        static string? FindIdFromTimeZoneInformation(byte[] information, out bool dstDisabled)
        {
            dstDisabled = false;
            nint key = OpenKey(TimeZonesRegistryHive);
            if (key == 0) return null;
            try
            {
                var names = SubKeyNames(key);
                try
                {
                    foreach (var name in names)
                        if (TryCompareTimeZoneInformationToRegistry(information, name)) return name;
                    return null;
                }
                finally
                {
                    Object.Free(names);
                }
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        static bool TryCompareTimeZoneInformationToRegistry(byte[] information, string id)
        {
            nint key = OpenKey(TimeZonesRegistryHive + "\\" + id);
            if (key == 0) return false;
            try
            {
                if (!TryGetTimeZoneEntryFromRegistry(key, TimeZoneInfoValue, out RegTzi registry)) return false;
                RegTzi zone = TziOfSystem(information);
                if (zone.Bias != registry.Bias || zone.StandardBias != registry.StandardBias || !zone.StandardDate.Equals(registry.StandardDate)) return false;
                bool dstNotSupported = zone.DaylightDate.Equals(zone.StandardDate);
                if (!dstNotSupported && (zone.DaylightBias != registry.DaylightBias || !zone.DaylightDate.Equals(registry.DaylightDate))) return false;
                return string.Equals(EnvironmentRegistry.Value(key, StandardValue, false) ?? string.Empty, NameOfSystem(information, 4, 32), StringComparison.Ordinal);
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        /// <summary>A zone of the system's data itself, as .NET's: named by its standard name (or "Local"), its one rule unless daylight saving time is disabled.</summary>
        static TimeZoneInfo GetLocalTimeZoneFromWin32Data(byte[] information, bool dstDisabled)
        {
            try
            {
                return FromWin32Data(information, dstDisabled);
            }
            catch (ArgumentException) { }
            catch (InvalidTimeZoneException) { }
            if (!dstDisabled)
            {
                try
                {
                    return FromWin32Data(information, true);
                }
                catch (ArgumentException) { }
                catch (InvalidTimeZoneException) { }
            }
            return CreateCustomTimeZone(LocalId, TimeSpan.Zero, LocalId, LocalId);
        }

        static TimeZoneInfo FromWin32Data(byte[] information, bool dstDisabled)
        {
            string standardName = NameOfSystem(information, 4, 32);
            RegTzi zone = TziOfSystem(information);
            AdjustmentRule[]? rules = null;
            if (!dstDisabled)
            {
                AdjustmentRule? rule = CreateAdjustmentRuleFromTimeZoneInformation(zone, DateTime.MinValue.Date, DateTime.MaxValue.Date, zone.Bias);
                if (rule != null) rules = new[] { rule };
            }
            return new TimeZoneInfo(standardName.Length == 0 ? LocalId : standardName, new TimeSpan(0, -zone.Bias, 0), standardName, standardName,
                NameOfSystem(information, 88, 32), rules, false);
        }

        sealed partial class CachedData
        {
            volatile OffsetAndRule? _oneYearLocalFromUtc;

            /// <summary>The system's zone now (GetTimeZoneInformation) for a year, made again when the year changes (the old one left, as a reader may hold it).</summary>
            public unsafe OffsetAndRule GetOneYearLocalFromUtc(int year)
            {
                var oneYear = _oneYearLocalFromUtc;
                if (oneYear == null || oneYear.Year != year)
                {
                    long outside = Lasting.Begin();
                    var information = new byte[172];
                    uint result;
                    fixed (byte* zone = information) result = Kernel32.GetTimeZoneInformation(zone);
                    var currentYear = result == 0xFFFFFFFF ? CreateCustomTimeZone(LocalId, TimeSpan.Zero, LocalId, LocalId) : GetLocalTimeZoneFromWin32Data(information, false);
                    oneYear = new OffsetAndRule(year, currentYear.BaseUtcOffset, currentYear._adjustmentRules?[0]);
                    Object.Free(currentYear);
                    Lasting.End(outside);
                    _oneYearLocalFromUtc = oneYear;
                }
                return oneYear;
            }
        }

        /// <summary>The local offset of a UTC time now, and whether its local time is the repeated hour's daylight one: DateTime.Now's.</summary>
        internal static TimeSpan GetDateTimeNowUtcOffsetFromUtc(DateTime time, out bool isAmbiguousLocalDst)
        {
            isAmbiguousLocalDst = false;
            int timeYear = time.Year;
            OffsetAndRule match = Cached.GetOneYearLocalFromUtc(timeYear);
            TimeSpan baseOffset = match.Offset;
            var rule = match.Rule;
            if (rule != null)
            {
                baseOffset += rule.BaseUtcOffsetDelta;
                if (rule.HasDaylightSaving && GetIsDaylightSavingsFromUtc(time, timeYear, match.Offset, rule, -1, out isAmbiguousLocalDst, Local)) baseOffset += rule.DaylightDelta;
            }
            return baseOffset;
        }

        // ----- The registry's zones -----

        static void PopulateAllSystemTimeZones(CachedData cachedData)
        {
            nint key = OpenKey(TimeZonesRegistryHive);
            if (key == 0) return;
            try
            {
                var names = SubKeyNames(key);
                foreach (var name in names)
                {
                    TryGetTimeZone(name, false, out _, out Exception? e, cachedData);
                    if (e != null) Object.Free(e);
                }
                Object.Free(names);
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        /// <summary>A zone of the registry by its key's name, as .NET's: its TZI, its rules, its names; the exception of an invalid one, which the caller owns.</summary>
        static TimeZoneInfoResult TryGetTimeZoneFromLocalMachine(string id, out TimeZoneInfo? value, out Exception? e)
        {
            e = null;
            value = null;
            nint key = OpenKey(TimeZonesRegistryHive + "\\" + id);
            if (key == 0) return TimeZoneInfoResult.TimeZoneNotFoundException;
            try
            {
                if (!TryGetTimeZoneEntryFromRegistry(key, TimeZoneInfoValue, out RegTzi defaultTimeZoneInformation)) return TimeZoneInfoResult.InvalidTimeZoneException;
                if (!TryCreateAdjustmentRules(id, defaultTimeZoneInformation, out AdjustmentRule[]? adjustmentRules, out e, defaultTimeZoneInformation.Bias))
                    return TimeZoneInfoResult.InvalidTimeZoneException;
                GetLocalizedNamesByRegistryKey(key, out string displayName, out string standardName, out string daylightName);
                try
                {
                    value = new TimeZoneInfo(id, new TimeSpan(0, -defaultTimeZoneInformation.Bias, 0), displayName, standardName, daylightName, adjustmentRules, false);
                    return TimeZoneInfoResult.Success;
                }
                catch (ArgumentException ex)
                {
                    e = Object.AcquireException(ex);
                    return TimeZoneInfoResult.InvalidTimeZoneException;
                }
                catch (InvalidTimeZoneException ex)
                {
                    e = Object.AcquireException(ex);
                    return TimeZoneInfoResult.InvalidTimeZoneException;
                }
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// A zone's rules: without a Dynamic DST key, its TZI's for all time; with one, the first year's rule from the range's
        /// start, a rule for each year between, and the last year's to the range's end (a year's rule without daylight saving
        /// time and of the zone's bias left out). False where the data is invalid, with the exception that said so, if any.
        /// </summary>
        static bool TryCreateAdjustmentRules(string id, RegTzi defaultTimeZoneInformation, out AdjustmentRule[]? rules, out Exception? e, int defaultBaseUtcOffset)
        {
            rules = null;
            e = null;
            try
            {
                nint dynamicKey = OpenKey(TimeZonesRegistryHive + "\\" + id + "\\Dynamic DST");
                if (dynamicKey == 0)
                {
                    AdjustmentRule? rule = CreateAdjustmentRuleFromTimeZoneInformation(defaultTimeZoneInformation, DateTime.MinValue.Date, DateTime.MaxValue.Date, defaultBaseUtcOffset);
                    if (rule != null) rules = new[] { rule };
                    return true;
                }
                try
                {
                    // A value of another kind is .NET's InvalidCastException, which it takes for invalid data.
                    if (!TryGetDwordValue(dynamicKey, FirstEntryValue, out int first) || !TryGetDwordValue(dynamicKey, LastEntryValue, out int last)) return false;
                    if (first == -1 || last == -1 || first > last) return false;
                    if (!TryGetTimeZoneEntryFromRegistry(dynamicKey, first.ToString(CultureInfo.InvariantCulture), out RegTzi dtzi)) return false;
                    if (first == last)
                    {
                        AdjustmentRule? rule = CreateAdjustmentRuleFromTimeZoneInformation(dtzi, DateTime.MinValue.Date, DateTime.MaxValue.Date, defaultBaseUtcOffset);
                        if (rule != null) rules = new[] { rule };
                        return true;
                    }
                    var rulesList = new List<AdjustmentRule>();
                    try
                    {
                        AdjustmentRule? firstRule = CreateAdjustmentRuleFromTimeZoneInformation(dtzi, DateTime.MinValue.Date, new DateTime(first, 12, 31), defaultBaseUtcOffset);
                        if (firstRule != null) rulesList.Add(firstRule);
                        for (int i = first + 1; i < last; i++)
                        {
                            if (!TryGetTimeZoneEntryFromRegistry(dynamicKey, i.ToString(CultureInfo.InvariantCulture), out dtzi)) return false;
                            AdjustmentRule? middleRule = CreateAdjustmentRuleFromTimeZoneInformation(dtzi, new DateTime(i, 1, 1), new DateTime(i, 12, 31), defaultBaseUtcOffset);
                            if (middleRule != null) rulesList.Add(middleRule);
                        }
                        if (!TryGetTimeZoneEntryFromRegistry(dynamicKey, last.ToString(CultureInfo.InvariantCulture), out dtzi)) return false;
                        AdjustmentRule? lastRule = CreateAdjustmentRuleFromTimeZoneInformation(dtzi, new DateTime(last, 1, 1), DateTime.MaxValue.Date, defaultBaseUtcOffset);
                        if (lastRule != null) rulesList.Add(lastRule);
                        if (rulesList.Count != 0) rules = rulesList.ToArray();
                    }
                    finally
                    {
                        Object.Free(rulesList);
                    }
                }
                finally
                {
                    Advapi32.RegCloseKey(dynamicKey);
                }
            }
            catch (ArgumentException ex)
            {
                e = Object.AcquireException(ex);
                return false;
            }
            return true;
        }

        /// <summary>
        /// A rule of a REG_TZI_FORMAT, as .NET's: without daylight saving time (no standard month), none where the bias is the
        /// zone's, else a rule of the bias's delta alone; with it, its transitions, none where they are the same (disabled).
        /// </summary>
        static AdjustmentRule? CreateAdjustmentRuleFromTimeZoneInformation(RegTzi timeZoneInformation, DateTime startDate, DateTime endDate, int defaultBaseUtcOffset)
        {
            bool supportsDst = timeZoneInformation.StandardDate.Month != 0;
            if (!supportsDst)
            {
                if (timeZoneInformation.Bias == defaultBaseUtcOffset) return null;
                return AdjustmentRule.CreateAdjustmentRule(startDate, endDate, TimeSpan.Zero, TransitionTime.CreateFixedDateRule(DateTime.MinValue, 1, 1),
                    TransitionTime.CreateFixedDateRule(DateTime.MinValue.AddMilliseconds(1), 1, 1), new TimeSpan(0, defaultBaseUtcOffset - timeZoneInformation.Bias, 0), false);
            }
            TransitionTime daylightTransitionStart = TransitionTimeFromTimeZoneInformation(timeZoneInformation.DaylightDate);
            TransitionTime daylightTransitionEnd = TransitionTimeFromTimeZoneInformation(timeZoneInformation.StandardDate);
            if (daylightTransitionStart.Equals(daylightTransitionEnd)) return null;
            return AdjustmentRule.CreateAdjustmentRule(startDate, endDate, new TimeSpan(0, -timeZoneInformation.DaylightBias, 0), daylightTransitionStart, daylightTransitionEnd,
                new TimeSpan(0, defaultBaseUtcOffset - timeZoneInformation.Bias, 0), false);
        }

        /// <summary>A SYSTEMTIME's transition: a fixed date where it has a year, else the week'th weekday of its month.</summary>
        static TransitionTime TransitionTimeFromTimeZoneInformation(SystemTime date)
        {
            var timeOfDay = new DateTime(1, 1, 1, date.Hour, date.Minute, date.Second, date.Milliseconds);
            if (date.Year == 0) return TransitionTime.CreateFloatingDateRule(timeOfDay, date.Month, date.Day, (DayOfWeek)date.DayOfWeek);
            return TransitionTime.CreateFixedDateRule(timeOfDay, date.Month, date.Day);
        }

        // ----- Names -----

        /// <summary>A key's names: its MUI strings, each else its plain value, as .NET's.</summary>
        static void GetLocalizedNamesByRegistryKey(nint key, out string displayName, out string standardName, out string daylightName)
        {
            string uiLanguage = UiLanguage();
            displayName = LocalizedName(key, MuiDisplayValue, uiLanguage);
            standardName = LocalizedName(key, MuiStandardValue, uiLanguage);
            daylightName = LocalizedName(key, MuiDaylightValue, uiLanguage);
            if (displayName.Length == 0) displayName = EnvironmentRegistry.Value(key, DisplayValue, false) ?? string.Empty;
            if (standardName.Length == 0) standardName = EnvironmentRegistry.Value(key, StandardValue, false) ?? string.Empty;
            if (daylightName.Length == 0) daylightName = EnvironmentRegistry.Value(key, DaylightValue, false) ?? string.Empty;
        }

        static string LocalizedName(nint key, string muiValue, string uiLanguage)
        {
            string? resource = EnvironmentRegistry.Value(key, muiValue, false);
            return string.IsNullOrEmpty(resource) ? string.Empty : GetLocalizedNameByMuiNativeResource(resource, uiLanguage);
        }

        /// <summary>
        /// A string of a resource "@tzres.dll,-123": resource 123 of System32's &lt;language&gt;\tzres.dll.mui, for the UI
        /// language and then its parents (en-US, en), as .NET's; empty where none has it.
        /// </summary>
        static string GetLocalizedNameByMuiNativeResource(string resource, string uiLanguage)
        {
            int comma = resource.IndexOf(',');
            if (comma < 0 || resource.IndexOf(',', comma + 1) >= 0) return string.Empty;
            if (!int.TryParse(resource.Substring(comma + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int resourceId)) return string.Empty;
            resourceId = -resourceId;
            string system32 = Environment.SystemDirectory;
            string tzresDll = resource.Substring(0, comma).TrimStart('@') + ".mui";
            string culture = uiLanguage;
            while (culture.Length != 0)
            {
                string filePath = Path.Join(system32, culture, tzresDll);
                if (File.Exists(filePath)) return GetLocalizedNameByNativeResource(filePath, resourceId);
                int dash = culture.LastIndexOf('-');
                culture = dash < 0 ? string.Empty : culture.Substring(0, dash);
            }
            return string.Empty;
        }

        /// <summary>A string resource of a file loaded as data (LoadStringW, at most 500 chars).</summary>
        static unsafe string GetLocalizedNameByNativeResource(string filePath, int resource)
        {
            var path = Kernel32.Text(filePath);
            nint handle;
            fixed (char* name = path) handle = Kernel32.LoadLibraryExW(name, 0, 2);
            if (handle == 0) return string.Empty;
            try
            {
                char* localizedResource = stackalloc char[500];
                int charsWritten = User32.LoadStringW(handle, (uint)resource, localizedResource, 500);
                return charsWritten != 0 ? new string(localizedResource, 0, charsWritten) : string.Empty;
            }
            finally
            {
                Kernel32.FreeLibrary(handle);
            }
        }

        /// <summary>The UI language, .NET's default CurrentUICulture: the first of Windows' preferred UI languages, or none.</summary>
        static unsafe string UiLanguage()
        {
            uint count = 0, length = 0;
            if (Kernel32.GetUserPreferredUILanguages(8, &count, null, &length) == 0 || length == 0) return string.Empty;
            char* languages = stackalloc char[(int)length];
            if (Kernel32.GetUserPreferredUILanguages(8, &count, languages, &length) == 0) return string.Empty;
            return Kernel32.FromZeroTerminated(languages);
        }

        /// <summary>UTC's standard name: "Coordinated Universal Time" in English or without a UI language, else the UTC key's localized one, as .NET's.</summary>
        static string GetUtcStandardDisplayName()
        {
            string uiLanguage = UiLanguage();
            int dash = uiLanguage.IndexOf('-');
            if (uiLanguage.Length == 0 || (dash < 0 ? uiLanguage : uiLanguage.Substring(0, dash)) == "en") return InvariantUtcStandardDisplayName;
            string? standardDisplayName = null;
            nint key = OpenKey(TimeZonesRegistryHive + "\\" + UtcId);
            if (key != 0)
            {
                try
                {
                    standardDisplayName = LocalizedName(key, MuiStandardValue, uiLanguage);
                    if (string.IsNullOrEmpty(standardDisplayName)) standardDisplayName = EnvironmentRegistry.Value(key, StandardValue, false);
                }
                finally
                {
                    Advapi32.RegCloseKey(key);
                }
            }
            if (standardDisplayName == null || standardDisplayName == "GMT" || standardDisplayName == "UTC") standardDisplayName = InvariantUtcStandardDisplayName;
            return standardDisplayName;
        }

        // ----- The registry -----

        /// <summary>A key of HKEY_LOCAL_MACHINE opened to read, as .NET's OpenSubKey: 0 where it is not there, .NET's SecurityException where access is denied.</summary>
        static unsafe nint OpenKey(string subKey)
        {
            var path = Kernel32.Text(subKey);
            nint key = 0;
            int result;
            fixed (char* name = path) result = Advapi32.RegOpenKeyExW(unchecked((int)0x80000002), name, 0, 0x20019u, &key);
            if (result == 0 && key != 0 && key != -1) return key;
            if (result == 5 || result == 1346) throw new System.Security.SecurityException("Requested registry access is not allowed.");
            return 0;
        }

        /// <summary>The names of a key's subkeys, RegEnumKeyExW's from index 0, as .NET's GetSubKeyNames.</summary>
        static unsafe List<string> SubKeyNames(nint key)
        {
            var names = new List<string>();
            char* name = stackalloc char[256];
            while (true)
            {
                uint length = 256;
                int result = Advapi32.RegEnumKeyExW(key, (uint)names.Count, name, &length, null, null, null, null);
                // ERROR_NO_MORE_ITEMS.
                if (result == 259) return names;
                if (result != 0)
                {
                    Object.Free(names);
                    throw EnvironmentRegistry.Error(result);
                }
                names.Add(new string(name, 0, (int)length));
            }
        }

        /// <summary>A REG_TZI_FORMAT value: one .NET's GetValue gives as bytes (REG_NONE, REG_BINARY, REG_DWORD_BIG_ENDIAN) of its 44.</summary>
        static unsafe bool TryGetTimeZoneEntryFromRegistry(nint key, string name, out RegTzi dtzi)
        {
            dtzi = default;
            var valueName = Kernel32.Text(name);
            uint type = 0, size = 0;
            int result;
            fixed (char* n = valueName) result = Advapi32.RegQueryValueExW(key, n, null, &type, null, &size);
            if ((result != 0 && result != 234) || (type != 0 && type != 3 && type != 5) || size != 44) return false;
            var bytes = new byte[44];
            fixed (char* n = valueName)
            fixed (byte* data = bytes)
                result = Advapi32.RegQueryValueExW(key, n, null, &type, data, &size);
            if (result != 0 || size != 44) return false;
            dtzi = TziOfRegistry(bytes);
            return true;
        }

        /// <summary>A REG_DWORD value as .NET's (int)GetValue(name, -1): -1 where it is not there, false for a value of another kind.</summary>
        static unsafe bool TryGetDwordValue(nint key, string name, out int value)
        {
            value = -1;
            var valueName = Kernel32.Text(name);
            uint type = 0, size = 0;
            int result;
            fixed (char* n = valueName) result = Advapi32.RegQueryValueExW(key, n, null, &type, null, &size);
            if (result != 0 && result != 234) return true;
            if (type != 4 || size > 4) return false;
            int number = 0;
            fixed (char* n = valueName) Advapi32.RegQueryValueExW(key, n, null, &type, (byte*)&number, &size);
            value = number;
            return true;
        }

        static char[] ZeroTerminated(string text) => Kernel32.Text(text);

        // ----- IANA ids, ICU's -----

        /// <summary>An IANA id's Windows id, the alternative id of a zone the registry does not have.</summary>
        static string? GetAlternativeId(string id, out bool idIsIana)
        {
            idIsIana = true;
            return TryConvertIanaIdToWindowsId(id, true, out string? windowsId) ? windowsId : null;
        }
#endif

        public static bool TryConvertIanaIdToWindowsId(string ianaId, out string? windowsId) => TryConvertIanaIdToWindowsId(ianaId, true, out windowsId);

        public static bool TryConvertWindowsIdToIanaId(string windowsId, out string? ianaId) => TryConvertWindowsIdToIanaId(windowsId, null, true, out ianaId);

        public static bool TryConvertWindowsIdToIanaId(string windowsId, string? region, out string? ianaId) => TryConvertWindowsIdToIanaId(windowsId, region, true, out ianaId);

        /// <summary>ICU's Windows id of an IANA id (ucal_getWindowsTimeZoneID), as .NET's; an id with \, \n or \r has none, since ICU would cut it there.</summary>
        static unsafe bool TryConvertIanaIdToWindowsId(string? ianaId, bool allocate, out string? windowsId)
        {
            windowsId = null;
            if (ianaId == null) return false;
            foreach (char c in ianaId)
                if (c == '\\' || c == '\n' || c == '\r') return false;
            var text = ZeroTerminated(ianaId);
            char* buffer = stackalloc char[100];
            int status = 0, length;
            fixed (char* id = text) length = Icu.ucal_getWindowsTimeZoneID(id, -1, buffer, 100, &status);
            if (status > 0 || length <= 0) return false;
            if (allocate) windowsId = new string(buffer, 0, length);
            return true;
        }

        /// <summary>
        /// ICU's IANA id of a Windows id for a region of two letters or fewer (ucal_getTimeZoneIDForWindowsID), as .NET's: UTC is
        /// "Etc/UTC"; a longer region is none, a region of another char than ASCII no id.
        /// </summary>
        static unsafe bool TryConvertWindowsIdToIanaId(string? windowsId, string? region, bool allocate, out string? ianaId)
        {
            ianaId = null;
            if (windowsId == null) return false;
            if (windowsId.Equals("utc", StringComparison.OrdinalIgnoreCase))
            {
                ianaId = "Etc/UTC";
                return true;
            }
            foreach (char c in windowsId)
                if (c == '\\' || c == '\n' || c == '\r') return false;
            byte* regionBytes = stackalloc byte[3];
            byte* pRegion = null;
            if (region != null && region.Length < 3)
            {
                int i = 0;
                for (; i < region.Length && region[i] <= 0x7F; i++) regionBytes[i] = char.IsAsciiLetterLower(region[i]) ? (byte)(region[i] - 'a' + 'A') : (byte)region[i];
                if (i < region.Length) return false;
                regionBytes[i] = 0;
                pRegion = regionBytes;
            }
            var text = ZeroTerminated(windowsId);
            char* buffer = stackalloc char[100];
            int status = 0, length;
            fixed (char* id = text) length = Icu.ucal_getTimeZoneIDForWindowsID(id, -1, pRegion, buffer, 100, &status);
            if (status > 0 || length <= 0) return false;
            if (allocate) ianaId = new string(buffer, 0, length);
            return true;
        }
    }
}
