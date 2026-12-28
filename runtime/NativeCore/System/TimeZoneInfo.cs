// .NET's TimeZoneInfo in the native core (TO-DO "Native C#: TimeZoneInfo"): a zone's id, names, base offset and
// adjustment rules, and .NET 10's algorithms over them, ported: the rule of a time (a binary search by the rules' dates),
// its daylight saving time of the year, invalid and ambiguous times, the offsets from a UTC time and from a clock time,
// and the conversions between zones, with .NET's checks, exceptions and messages (measured on the CLR). The system's
// zones are Windows' (TimeZoneInfo.Windows.cs), cached as .NET caches them: by id ignoring case, the zones found by an
// IANA id apart, Local a copy of its system zone, ClearCachedData starting a new cache (the old one's zones stay valid,
// as .NET's do). DateTime's and DateTimeOffset's local times are Local's (NativeCore.TimeZones). The zones the cache
// keeps, and Utc, are the process's (NativeCore.Lasting); a zone a program makes it frees or leaks, and a zone does not
// free its rules, which zones share as .NET's do.
#nullable enable

namespace System
{
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Runtime.CompilerServices;
    using System.Threading;

    public sealed partial class TimeZoneInfo : IEquatable<TimeZoneInfo>
    {
        enum TimeZoneInfoResult { Success = 0, TimeZoneNotFoundException = 1, InvalidTimeZoneException = 2, SecurityException = 3 }

        readonly string _id;
        readonly string? _displayName;
        readonly string? _standardDisplayName;
        readonly string? _daylightDisplayName;
        readonly TimeSpan _baseUtcOffset;
        readonly bool _supportsDaylightSavingTime;
        readonly AdjustmentRule[]? _adjustmentRules;
        // The zones of other ids (IANA ones) found as this one, each kept once (.NET's _equivalentZones).
        List<TimeZoneInfo>? _equivalentZones;

        const string UtcId = "UTC";
        const string LocalId = "Local";
        const long MaxOffsetTicks = 14 * TimeSpan.TicksPerHour;
        // GetUtcOffsetFromUtc's whole-day bounds, .NET's s_maxDateOnly (9999-12-31) and s_minDateOnly (0001-01-02).
        const long MaxDateOnlyTicks = 3155378112000000000, MinDateOnlyTicks = TimeSpan.TicksPerDay;
        const ulong KindLocalFlag = 0x8000000000000000, KindLocalAmbiguousDstFlags = 0xC000000000000000;

        // Made when first asked for (a static initializer would run at every program's start) and kept for the process.
        static TimeZoneInfo? s_utcTimeZone;
        static CachedData? s_cachedData;

        TimeZoneInfo(string id, TimeSpan baseUtcOffset, string? displayName, string? standardDisplayName, string? daylightDisplayName,
            AdjustmentRule[]? adjustmentRules, bool disableDaylightSavingTime, bool hasIanaId = false)
        {
            ValidateTimeZoneInfo(id, baseUtcOffset, adjustmentRules, out bool adjustmentRulesSupportDst);
            _id = id;
            _baseUtcOffset = baseUtcOffset;
            _displayName = displayName;
            _standardDisplayName = standardDisplayName;
            _daylightDisplayName = disableDaylightSavingTime ? null : daylightDisplayName;
            _supportsDaylightSavingTime = adjustmentRulesSupportDst && !disableDaylightSavingTime;
            _adjustmentRules = adjustmentRules;
            HasIanaId = string.Equals(_id, UtcId, StringComparison.OrdinalIgnoreCase) ? true : hasIanaId;
        }

        public string Id => _id;

        public bool HasIanaId { get; }

        public string DisplayName => _displayName ?? string.Empty;

        public string StandardName => _standardDisplayName ?? string.Empty;

        public string DaylightName => _daylightDisplayName ?? string.Empty;

        public TimeSpan BaseUtcOffset => _baseUtcOffset;

        public bool SupportsDaylightSavingTime => _supportsDaylightSavingTime;

        /// <summary>The UTC zone, one for the process, as .NET's.</summary>
        public static TimeZoneInfo Utc
        {
            get
            {
                var utc = Volatile.Read(ref s_utcTimeZone);
                if (utc != null) return utc;
                long outside = NativeCore.Lasting.Begin();
                var made = CreateUtcTimeZone();
                NativeCore.Lasting.End(outside);
                utc = Interlocked.CompareExchange(ref s_utcTimeZone, made, null);
                if (utc == null) return made;
                Object.Free(made);
                return utc;
            }
        }

        /// <summary>The cache, made when first asked for; ClearCachedData replaces it, its zones left to those who hold them.</summary>
        static CachedData Cached
        {
            get
            {
                var cached = Volatile.Read(ref s_cachedData);
                if (cached != null) return cached;
                long outside = NativeCore.Lasting.Begin();
                var made = new CachedData();
                NativeCore.Lasting.End(outside);
                cached = Interlocked.CompareExchange(ref s_cachedData, made, null);
                if (cached == null) return made;
                Object.Free(made._lock);
                Object.Free(made);
                return cached;
            }
        }

        public static TimeZoneInfo Local => Cached.Local;

        public static void ClearCachedData()
        {
            long outside = NativeCore.Lasting.Begin();
            var made = new CachedData();
            NativeCore.Lasting.End(outside);
            Volatile.Write(ref s_cachedData, made);
        }

        /// <summary>
        /// The cache of .NET's CachedData: Local, the system's zones by id and those found by an alternative (IANA) id, in
        /// NamedTables ignoring case under the cache's system lock (not recursive, which nothing done under it asks for), as
        /// .NET's Dictionaries under its lock: DateTime.Now reaches Local, and a Dictionary's or C#'s lock's equality would make
        /// every struct's Equals and GetHashCode reachable in every program that asks for the time (NativeCore.NamedTable).
        /// </summary>
        sealed partial class CachedData
        {
            public readonly NativeCore.SystemLock _lock = new NativeCore.SystemLock();
            volatile TimeZoneInfo? _localTimeZone;
            public NativeCore.NamedTable<TimeZoneInfo>? _systemTimeZones;
            public NativeCore.NamedTable<TimeZoneInfo>? _timeZonesUsingAlternativeIds;
            public ReadOnlyCollection<TimeZoneInfo>? _readOnlySystemTimeZones;
            public bool _readOnlySystemTimeZonesSorted;
            public bool _allSystemTimeZonesRead;

            public TimeZoneInfo Local => _localTimeZone ?? CreateLocal();

            /// <summary>The system's zone, copied so that Local is not the same object as the zone found by its id.</summary>
            TimeZoneInfo CreateLocal()
            {
                _lock.Enter();
                try
                {
                    var timeZone = _localTimeZone;
                    if (timeZone == null)
                    {
                        long outside = NativeCore.Lasting.Begin();
                        try
                        {
                            timeZone = GetLocalTimeZone(this);
                            timeZone = new TimeZoneInfo(timeZone._id, timeZone._baseUtcOffset, timeZone._displayName, timeZone._standardDisplayName,
                                timeZone._daylightDisplayName, timeZone._adjustmentRules, false, timeZone.HasIanaId);
                        }
                        finally
                        {
                            NativeCore.Lasting.End(outside);
                        }
                        _localTimeZone = timeZone;
                    }
                    return timeZone;
                }
                finally
                {
                    _lock.Exit();
                }
            }

            /// <summary>Utc for the UTC zone, Local for Local, else Unspecified: by reference, as .NET's.</summary>
            public DateTimeKind GetCorrespondingKind(TimeZoneInfo? timeZone) =>
                ReferenceEquals(timeZone, Volatile.Read(ref s_utcTimeZone)) ? DateTimeKind.Utc :
                ReferenceEquals(timeZone, _localTimeZone) ? DateTimeKind.Local : DateTimeKind.Unspecified;
        }

        // ----- The system's zones -----

        public static TimeZoneInfo FindSystemTimeZoneById(string id)
        {
            TimeZoneInfoResult result = TryFindSystemTimeZoneById(id, out TimeZoneInfo? value, out Exception? e);
            if (result == TimeZoneInfoResult.Success) return value!;
            // .NET throws the invalid zone's exception itself: a registry key without its data has none, which is null there.
            if (result == TimeZoneInfoResult.InvalidTimeZoneException) throw e ?? new NullReferenceException();
            if (result == TimeZoneInfoResult.SecurityException)
                throw new System.Security.SecurityException("The time zone ID '" + id + "' was found on the local computer, but the application does not have permission to read the file.", e);
            throw new TimeZoneNotFoundException("The time zone ID '" + id + "' was not found on the local computer.", e);
        }

        public static bool TryFindSystemTimeZoneById(string id, out TimeZoneInfo? timeZoneInfo)
        {
            TimeZoneInfoResult result = TryFindSystemTimeZoneById(id, out timeZoneInfo, out Exception? e);
            if (e != null) Object.Free(e);
            return result == TimeZoneInfoResult.Success;
        }

        /// <summary>
        /// .NET's lookup of a system zone: UTC itself; then an id of 1 to 255 characters without NUL from the cache, the registry
        /// (until every zone has been read) or as an IANA id's Windows one, under the cache's lock; the exception kept where it failed.
        /// </summary>
        static TimeZoneInfoResult TryFindSystemTimeZoneById(string id, out TimeZoneInfo? value, out Exception? e)
        {
            if (string.Equals(id, UtcId, StringComparison.OrdinalIgnoreCase))
            {
                value = Utc;
                e = null;
                return TimeZoneInfoResult.Success;
            }
            ArgumentNullException.ThrowIfNull(id);
            if (id.Length == 0 || id.Length > 255 || id.Contains('\0'))
            {
                value = null;
                e = null;
                return TimeZoneInfoResult.TimeZoneNotFoundException;
            }
            CachedData cachedData = Cached;
            cachedData._lock.Enter();
            long outside = NativeCore.Lasting.Begin();
            try
            {
                return TryGetTimeZone(id, false, out value, out e, cachedData, false);
            }
            finally
            {
                NativeCore.Lasting.End(outside);
                cachedData._lock.Exit();
            }
        }

        public static ReadOnlyCollection<TimeZoneInfo> GetSystemTimeZones() => GetSystemTimeZones(false);

        /// <summary>
        /// Every zone of the registry and UTC, once read kept until the cache is cleared: sorted by base offset and then display
        /// name, or else in the cache's order (UTC, the zones found before, then the registry's); a sorted collection is given for both once made.
        /// </summary>
        public static ReadOnlyCollection<TimeZoneInfo> GetSystemTimeZones(bool skipSorting)
        {
            CachedData cachedData = Cached;
            cachedData._lock.Enter();
            try
            {
                if (cachedData._readOnlySystemTimeZones == null || (!skipSorting && !cachedData._readOnlySystemTimeZonesSorted))
                {
                    long outside = NativeCore.Lasting.Begin();
                    try
                    {
                        PopulateAllSystemTimeZones(cachedData);
                        cachedData._allSystemTimeZonesRead = true;
                        var list = new List<TimeZoneInfo>();
                        var zones = cachedData._systemTimeZones;
                        if (zones != null)
                            for (int i = 0; i < zones.Count; i++) list.Add(zones.ValueAt(i));
                        if (!skipSorting)
                        {
                            list.Sort((x, y) =>
                            {
                                int comparison = x.BaseUtcOffset.CompareTo(y.BaseUtcOffset);
                                return comparison == 0 ? string.CompareOrdinal(x.DisplayName, y.DisplayName) : comparison;
                            });
                        }
                        cachedData._readOnlySystemTimeZones = new ReadOnlyCollection<TimeZoneInfo>(list);
                        cachedData._readOnlySystemTimeZonesSorted = !skipSorting;
                    }
                    finally
                    {
                        NativeCore.Lasting.End(outside);
                    }
                }
                return cachedData._readOnlySystemTimeZones;
            }
            finally
            {
                cachedData._lock.Exit();
            }
        }

        /// <summary>
        /// A zone by its id, and else by its alternative id (an IANA id's Windows one), as .NET's TryGetTimeZone: the zone found
        /// by the alternative id keeps one zone of the id as given for each id (its equivalent zones, compared ordinally), which
        /// the cache also keeps by the id ignoring case.
        /// </summary>
        static TimeZoneInfoResult TryGetTimeZone(string id, bool dstDisabled, out TimeZoneInfo? value, out Exception? e, CachedData cachedData, bool alwaysFallbackToLocalMachine = false)
        {
            TimeZoneInfoResult result = TryGetTimeZoneUsingId(id, dstDisabled, out value, out e, cachedData, alwaysFallbackToLocalMachine);
            if (result == TimeZoneInfoResult.Success) return result;
            string? alternativeId = GetAlternativeId(id, out bool idIsIana);
            if (alternativeId == null) return result;
            if (e != null) Object.Free(e);
            result = TryGetTimeZoneUsingId(alternativeId, dstDisabled, out value, out e, cachedData, alwaysFallbackToLocalMachine);
            if (result == TimeZoneInfoResult.Success)
            {
                TimeZoneInfo found = value!;
                TimeZoneInfo? zone = null;
                if (found._equivalentZones == null) found._equivalentZones = new List<TimeZoneInfo>();
                else
                {
                    foreach (var equivalent in found._equivalentZones)
                    {
                        if (equivalent.Id == id)
                        {
                            zone = equivalent;
                            break;
                        }
                    }
                }
                if (zone == null)
                {
                    zone = new TimeZoneInfo(id, found._baseUtcOffset, found._displayName, found._standardDisplayName, found._daylightDisplayName,
                        found._adjustmentRules, dstDisabled && found._supportsDaylightSavingTime, idIsIana);
                    found._equivalentZones.Add(zone);
                }
                cachedData._timeZonesUsingAlternativeIds ??= new NativeCore.NamedTable<TimeZoneInfo>(true);
                cachedData._timeZonesUsingAlternativeIds.Set(id, zone);
                value = zone;
            }
            return result;
        }

        /// <summary>A zone by its id: the system's zones read, then those found by an alternative id, then the registry until every zone has been read.</summary>
        static TimeZoneInfoResult TryGetTimeZoneUsingId(string id, bool dstDisabled, out TimeZoneInfo? value, out Exception? e, CachedData cachedData, bool alwaysFallbackToLocalMachine)
        {
            e = null;
            value = cachedData._systemTimeZones?.Find(id);
            if (value != null)
            {
                // A zone without daylight saving time asked for (the system's setting): one made of the cached zone, not kept.
                if (dstDisabled && value._supportsDaylightSavingTime) value = CreateCustomTimeZone(value._id, value._baseUtcOffset, value._displayName, value._standardDisplayName);
                return TimeZoneInfoResult.Success;
            }
            value = cachedData._timeZonesUsingAlternativeIds?.Find(id);
            if (value != null)
            {
                if (dstDisabled && value._supportsDaylightSavingTime) value = CreateCustomTimeZone(value._id, value._baseUtcOffset, value._displayName, value._standardDisplayName);
                return TimeZoneInfoResult.Success;
            }
            if (!cachedData._allSystemTimeZonesRead || alwaysFallbackToLocalMachine) return TryGetTimeZoneFromLocalMachine(id, dstDisabled, out value, out e, cachedData);
            value = null;
            return TimeZoneInfoResult.TimeZoneNotFoundException;
        }

        static TimeZoneInfoResult TryGetTimeZoneFromLocalMachine(string id, bool dstDisabled, out TimeZoneInfo? value, out Exception? e, CachedData cachedData)
        {
            TimeZoneInfoResult result = TryGetTimeZoneFromLocalMachine(id, out TimeZoneInfo? match, out e);
            if (result != TimeZoneInfoResult.Success)
            {
                value = null;
                return result;
            }
            // Added as .NET's Dictionary.Add adds it: the id is not kept yet, as the lookups before reading the registry missed it.
            if (cachedData._systemTimeZones == null)
            {
                cachedData._systemTimeZones = new NativeCore.NamedTable<TimeZoneInfo>(true);
                cachedData._systemTimeZones.Set(UtcId, Utc);
            }
            if (!id.Equals(UtcId, StringComparison.OrdinalIgnoreCase)) cachedData._systemTimeZones.Set(id, match!);
            value = dstDisabled && match!._supportsDaylightSavingTime ? CreateCustomTimeZone(match._id, match._baseUtcOffset, match._displayName, match._standardDisplayName) : match;
            return result;
        }

        // ----- Custom zones -----

        public static TimeZoneInfo CreateCustomTimeZone(string id, TimeSpan baseUtcOffset, string? displayName, string? standardDisplayName)
        {
            bool hasIanaId = TryConvertIanaIdToWindowsId(id, false, out _);
            return new TimeZoneInfo(id, baseUtcOffset, displayName, standardDisplayName, standardDisplayName, null, false, hasIanaId);
        }

        public static TimeZoneInfo CreateCustomTimeZone(string id, TimeSpan baseUtcOffset, string? displayName, string? standardDisplayName, string? daylightDisplayName,
            AdjustmentRule[]? adjustmentRules) =>
            CreateCustomTimeZone(id, baseUtcOffset, displayName, standardDisplayName, daylightDisplayName, adjustmentRules, false);

        /// <summary>A zone of its own: the rules copied where daylight saving time is not disabled, as .NET's.</summary>
        public static TimeZoneInfo CreateCustomTimeZone(string id, TimeSpan baseUtcOffset, string? displayName, string? standardDisplayName, string? daylightDisplayName,
            AdjustmentRule[]? adjustmentRules, bool disableDaylightSavingTime)
        {
            if (!disableDaylightSavingTime && adjustmentRules != null && adjustmentRules.Length > 0)
            {
                var copy = new AdjustmentRule[adjustmentRules.Length];
                for (int i = 0; i < copy.Length; i++) copy[i] = adjustmentRules[i];
                adjustmentRules = copy;
            }
            bool hasIanaId = TryConvertIanaIdToWindowsId(id, false, out _);
            return new TimeZoneInfo(id, baseUtcOffset, displayName, standardDisplayName, daylightDisplayName, adjustmentRules, disableDaylightSavingTime, hasIanaId);
        }

        static TimeZoneInfo CreateUtcTimeZone()
        {
            string standardDisplayName = GetUtcStandardDisplayName();
            return CreateCustomTimeZone(UtcId, TimeSpan.Zero, "(UTC) " + standardDisplayName, standardDisplayName);
        }

        /// <summary>.NET's checks of a zone: an id, a base offset of whole minutes within 14 hours, and rules without nulls, in order, each offset within 14 hours.</summary>
        static void ValidateTimeZoneInfo(string id, TimeSpan baseUtcOffset, AdjustmentRule[]? adjustmentRules, out bool adjustmentRulesSupportDst)
        {
            ArgumentNullException.ThrowIfNull(id);
            if (id.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(id));
            if (UtcOffsetOutOfRange(baseUtcOffset)) throw new ArgumentOutOfRangeException(nameof(baseUtcOffset), "The TimeSpan parameter must be within plus or minus 14.0 hours.");
            if (baseUtcOffset.Ticks % TimeSpan.TicksPerMinute != 0) throw new ArgumentException("The TimeSpan parameter cannot be specified more precisely than whole minutes.", nameof(baseUtcOffset));
            adjustmentRulesSupportDst = false;
            if (adjustmentRules == null || adjustmentRules.Length == 0) return;
            adjustmentRulesSupportDst = true;
            AdjustmentRule? previous = null;
            for (int i = 0; i < adjustmentRules.Length; i++)
            {
                var current = adjustmentRules[i];
                if (current == null) throw new InvalidTimeZoneException("The AdjustmentRule array cannot contain null elements.");
                if (UtcOffsetOutOfRange(baseUtcOffset + current.BaseUtcOffsetDelta + (current.HasDaylightSaving ? current.DaylightDelta : TimeSpan.Zero)))
                    throw new InvalidTimeZoneException("The sum of the BaseUtcOffset and DaylightDelta properties must within plus or minus 14.0 hours.");
                if (previous != null && current.DateStart <= previous.DateEnd)
                    throw new InvalidTimeZoneException("The elements of the AdjustmentRule array must be in chronological order and must not overlap.");
                previous = current;
            }
        }

        static bool UtcOffsetOutOfRange(TimeSpan offset) => offset.Ticks < -MaxOffsetTicks || offset.Ticks > MaxOffsetTicks;

        // ----- Equality and text -----

        public AdjustmentRule[] GetAdjustmentRules()
        {
            if (_adjustmentRules == null) return Array.Empty<AdjustmentRule>();
            var copy = new AdjustmentRule[_adjustmentRules.Length];
            for (int i = 0; i < copy.Length; i++) copy[i] = _adjustmentRules[i];
            return copy;
        }

        public bool Equals(TimeZoneInfo? other) => other != null && string.Equals(_id, other._id, StringComparison.OrdinalIgnoreCase) && HasSameRules(other);

        public override bool Equals(object? obj) => Equals(obj as TimeZoneInfo);

        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(_id);

        public bool HasSameRules(TimeZoneInfo other)
        {
            ArgumentNullException.ThrowIfNull(other);
            if (_baseUtcOffset != other._baseUtcOffset || _supportsDaylightSavingTime != other._supportsDaylightSavingTime) return false;
            AdjustmentRule[]? currentRules = _adjustmentRules, otherRules = other._adjustmentRules;
            if (currentRules == null || otherRules == null) return currentRules == null && otherRules == null;
            if (currentRules.Length != otherRules.Length) return false;
            for (int i = 0; i < currentRules.Length; i++)
                if (!currentRules[i].Equals(otherRules[i])) return false;
            return true;
        }

        public override string ToString() => DisplayName;

        public string ToSerializedString() => StringSerializer.GetSerializedString(this);

        public static TimeZoneInfo FromSerializedString(string source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (source.Length == 0) throw new ArgumentException("The specified serialized string '" + source + "' is not supported.", nameof(source));
            return StringSerializer.GetDeserializedTimeZoneInfo(source);
        }

        // ----- Conversions -----

        public static DateTimeOffset ConvertTimeBySystemTimeZoneId(DateTimeOffset dateTimeOffset, string destinationTimeZoneId) =>
            ConvertTime(dateTimeOffset, FindSystemTimeZoneById(destinationTimeZoneId));

        public static DateTime ConvertTimeBySystemTimeZoneId(DateTime dateTime, string destinationTimeZoneId) =>
            ConvertTime(dateTime, FindSystemTimeZoneById(destinationTimeZoneId));

        public static DateTime ConvertTimeBySystemTimeZoneId(DateTime dateTime, string sourceTimeZoneId, string destinationTimeZoneId)
        {
            if (dateTime.Kind == DateTimeKind.Local && string.Equals(sourceTimeZoneId, Local.Id, StringComparison.OrdinalIgnoreCase))
            {
                CachedData cachedData = Cached;
                return ConvertTime(dateTime, cachedData.Local, FindSystemTimeZoneById(destinationTimeZoneId), false, cachedData);
            }
            if (dateTime.Kind == DateTimeKind.Utc && string.Equals(sourceTimeZoneId, Utc.Id, StringComparison.OrdinalIgnoreCase))
                return ConvertTime(dateTime, Utc, FindSystemTimeZoneById(destinationTimeZoneId), false, Cached);
            return ConvertTime(dateTime, FindSystemTimeZoneById(sourceTimeZoneId), FindSystemTimeZoneById(destinationTimeZoneId));
        }

        public static DateTimeOffset ConvertTime(DateTimeOffset dateTimeOffset, TimeZoneInfo destinationTimeZone)
        {
            ArgumentNullException.ThrowIfNull(destinationTimeZone);
            DateTime utcDateTime = dateTimeOffset.UtcDateTime;
            TimeSpan destinationOffset = GetUtcOffsetFromUtc(utcDateTime, destinationTimeZone);
            long ticks = utcDateTime.Ticks + destinationOffset.Ticks;
            return ticks > DateTimeOffset.MaxValue.Ticks ? DateTimeOffset.MaxValue : ticks < DateTimeOffset.MinValue.Ticks ? DateTimeOffset.MinValue : new DateTimeOffset(ticks, destinationOffset);
        }

        /// <summary>A time of Local or UTC (by its kind) in the zone; a time of tick 0 clears the cache first, as .NET's.</summary>
        public static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo destinationTimeZone)
        {
            ArgumentNullException.ThrowIfNull(destinationTimeZone);
            if (dateTime.Ticks == 0) ClearCachedData();
            CachedData cachedData = Cached;
            TimeZoneInfo sourceTimeZone = dateTime.Kind == DateTimeKind.Utc ? Utc : cachedData.Local;
            return ConvertTime(dateTime, sourceTimeZone, destinationTimeZone, false, cachedData);
        }

        public static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo sourceTimeZone, TimeZoneInfo destinationTimeZone) =>
            ConvertTime(dateTime, sourceTimeZone, destinationTimeZone, false, Cached);

        /// <summary>
        /// .NET's ConvertTime: the kind checked against the source zone and an invalid time refused (unless noThrow), the source
        /// offset of the time's rule and daylight saving time, Local to Local and UTC to UTC as they are, else through UTC.
        /// </summary>
        static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo sourceTimeZone, TimeZoneInfo destinationTimeZone, bool noThrow, CachedData cachedData)
        {
            ArgumentNullException.ThrowIfNull(sourceTimeZone);
            ArgumentNullException.ThrowIfNull(destinationTimeZone);
            DateTimeKind sourceKind = cachedData.GetCorrespondingKind(sourceTimeZone);
            if (!noThrow && dateTime.Kind != DateTimeKind.Unspecified && dateTime.Kind != sourceKind)
                throw new ArgumentException("The conversion could not be completed because the supplied DateTime did not have the Kind property set correctly.  For example, when the Kind property is DateTimeKind.Local, the source time zone must be TimeZoneInfo.Local.", nameof(sourceTimeZone));
            AdjustmentRule? sourceRule = sourceTimeZone.GetAdjustmentRuleForTime(dateTime, out int sourceRuleIndex);
            TimeSpan sourceOffset = sourceTimeZone.BaseUtcOffset;
            if (sourceRule != null)
            {
                sourceOffset += sourceRule.BaseUtcOffsetDelta;
                if (sourceRule.HasDaylightSaving)
                {
                    DaylightTimeStruct sourceDaylightTime = sourceTimeZone.GetDaylightTime(dateTime.Year, sourceRule, sourceRuleIndex);
                    if (!noThrow && GetIsInvalidTime(dateTime, sourceRule, sourceDaylightTime))
                        throw new ArgumentException("The supplied DateTime represents an invalid time.  For example, when the clock is adjusted forward, any time in the period that is skipped is invalid.", nameof(dateTime));
                    if (GetIsDaylightSavings(dateTime, sourceRule, sourceDaylightTime)) sourceOffset += sourceRule.DaylightDelta;
                }
            }
            DateTimeKind targetKind = cachedData.GetCorrespondingKind(destinationTimeZone);
            if (dateTime.Kind != DateTimeKind.Unspecified && sourceKind != DateTimeKind.Unspecified && sourceKind == targetKind) return dateTime;
            long utcTicks = dateTime.Ticks - sourceOffset.Ticks;
            DateTime targetConverted = ConvertUtcToTimeZone(utcTicks, destinationTimeZone, out bool isAmbiguousLocalDst);
            if (targetKind == DateTimeKind.Local) return LocalOf(targetConverted.Ticks, isAmbiguousLocalDst);
            return new DateTime(targetConverted.Ticks, targetKind);
        }

        public static DateTime ConvertTimeFromUtc(DateTime dateTime, TimeZoneInfo destinationTimeZone) => ConvertTime(dateTime, Utc, destinationTimeZone, false, Cached);

        public static DateTime ConvertTimeToUtc(DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Utc) return dateTime;
            CachedData cachedData = Cached;
            return ConvertTime(dateTime, cachedData.Local, Utc, false, cachedData);
        }

        public static DateTime ConvertTimeToUtc(DateTime dateTime, TimeZoneInfo sourceTimeZone) => ConvertTime(dateTime, sourceTimeZone, Utc, false, Cached);

        /// <summary>A time of Local in UTC, an invalid one not refused (TimeZoneInfoOptions.NoThrowOnInvalidTime): DateTime.ToUniversalTime's.</summary>
        internal static DateTime ConvertTimeToUtcNoThrow(DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Utc) return dateTime;
            CachedData cachedData = Cached;
            return ConvertTime(dateTime, cachedData.Local, Utc, true, cachedData);
        }

        /// <summary>UTC ticks, clamped to the range, in the zone, clamped again, and whether the local time is the repeated hour's daylight one.</summary>
        static DateTime ConvertUtcToTimeZone(long ticks, TimeZoneInfo destinationTimeZone, out bool isAmbiguousLocalDst)
        {
            DateTime utcConverted = ticks > DateTime.MaxValue.Ticks ? DateTime.MaxValue : ticks < DateTime.MinValue.Ticks ? DateTime.MinValue : new DateTime(ticks);
            TimeSpan offset = GetUtcOffsetFromUtc(utcConverted, destinationTimeZone, out _, out isAmbiguousLocalDst);
            ticks += offset.Ticks;
            return ticks > DateTime.MaxValue.Ticks ? DateTime.MaxValue : ticks < DateTime.MinValue.Ticks ? DateTime.MinValue : new DateTime(ticks);
        }

        // ----- Queries -----

        public TimeSpan[] GetAmbiguousTimeOffsets(DateTimeOffset dateTimeOffset)
        {
            const string NotAmbiguous = "The supplied DateTimeOffset is not in an ambiguous time range.";
            if (!SupportsDaylightSavingTime) throw new ArgumentException(NotAmbiguous, nameof(dateTimeOffset));
            DateTime adjustedTime = ConvertTime(dateTimeOffset, this).DateTime;
            bool isAmbiguous = false;
            AdjustmentRule? rule = GetAdjustmentRuleForAmbiguousOffsets(adjustedTime, out int ruleIndex);
            if (rule != null && rule.HasDaylightSaving)
            {
                DaylightTimeStruct daylightTime = GetDaylightTime(adjustedTime.Year, rule, ruleIndex);
                isAmbiguous = GetIsAmbiguousTime(adjustedTime, rule, daylightTime);
            }
            if (!isAmbiguous) throw new ArgumentException(NotAmbiguous, nameof(dateTimeOffset));
            return AmbiguousOffsets(rule!);
        }

        public TimeSpan[] GetAmbiguousTimeOffsets(DateTime dateTime)
        {
            const string NotAmbiguous = "The supplied DateTime is not in an ambiguous time range.";
            if (!SupportsDaylightSavingTime) throw new ArgumentException(NotAmbiguous, nameof(dateTime));
            DateTime adjustedTime;
            if (dateTime.Kind == DateTimeKind.Local)
            {
                CachedData cachedData = Cached;
                adjustedTime = ConvertTime(dateTime, cachedData.Local, this, false, cachedData);
            }
            else if (dateTime.Kind == DateTimeKind.Utc) adjustedTime = ConvertTime(dateTime, Utc, this, false, Cached);
            else adjustedTime = dateTime;
            bool isAmbiguous = false;
            AdjustmentRule? rule = GetAdjustmentRuleForAmbiguousOffsets(adjustedTime, out int ruleIndex);
            if (rule != null && rule.HasDaylightSaving)
            {
                DaylightTimeStruct daylightTime = GetDaylightTime(adjustedTime.Year, rule, ruleIndex);
                isAmbiguous = GetIsAmbiguousTime(adjustedTime, rule, daylightTime);
            }
            if (!isAmbiguous) throw new ArgumentException(NotAmbiguous, nameof(dateTime));
            return AmbiguousOffsets(rule!);
        }

        /// <summary>The two offsets of an ambiguous time of a rule, the smaller first.</summary>
        TimeSpan[] AmbiguousOffsets(AdjustmentRule rule)
        {
            var timeSpans = new TimeSpan[2];
            TimeSpan actualUtcOffset = _baseUtcOffset + rule.BaseUtcOffsetDelta;
            if (rule.DaylightDelta > TimeSpan.Zero)
            {
                timeSpans[0] = actualUtcOffset;
                timeSpans[1] = actualUtcOffset + rule.DaylightDelta;
            }
            else
            {
                timeSpans[0] = actualUtcOffset + rule.DaylightDelta;
                timeSpans[1] = actualUtcOffset;
            }
            return timeSpans;
        }

        /// <summary>The rule of a time, or for a rule without transitions and without daylight saving time, the one before it.</summary>
        AdjustmentRule? GetAdjustmentRuleForAmbiguousOffsets(DateTime adjustedTime, out int ruleIndex)
        {
            AdjustmentRule? rule = GetAdjustmentRuleForTime(adjustedTime, out ruleIndex);
            if (rule != null && rule.NoDaylightTransitions && !rule.HasDaylightSaving) return GetPreviousAdjustmentRule(rule, ruleIndex);
            return rule;
        }

        /// <summary>The rule before a rule, by its index where it is known, else by reference; the rule itself where it is the first.</summary>
        AdjustmentRule GetPreviousAdjustmentRule(AdjustmentRule rule, int ruleIndex)
        {
            var rules = _adjustmentRules!;
            if (0 < ruleIndex && ruleIndex < rules.Length) return rules[ruleIndex - 1];
            AdjustmentRule result = rule;
            for (int i = 1; i < rules.Length; i++)
            {
                if (ReferenceEquals(rule, rules[i]))
                {
                    result = rules[i - 1];
                    break;
                }
            }
            return result;
        }

        public TimeSpan GetUtcOffset(DateTimeOffset dateTimeOffset) => GetUtcOffsetFromUtc(dateTimeOffset.UtcDateTime, this);

        public TimeSpan GetUtcOffset(DateTime dateTime) => GetUtcOffset(dateTime, true, Cached);

        /// <summary>Local's offset at a time, which DateTime's local times take (TimeZoneInfoOptions.NoThrowOnInvalidTime).</summary>
        internal static TimeSpan GetLocalUtcOffset(DateTime dateTime)
        {
            CachedData cachedData = Cached;
            return cachedData.Local.GetUtcOffset(dateTime, true, cachedData);
        }

        TimeSpan GetUtcOffset(DateTime dateTime, bool noThrow, CachedData cachedData)
        {
            if (dateTime.Kind == DateTimeKind.Local)
            {
                // Local's own offset of a local time, an invalid one's included, is the time's; another zone's is through UTC.
                if (cachedData.GetCorrespondingKind(this) != DateTimeKind.Local)
                    return GetUtcOffsetFromUtc(ConvertTime(dateTime, cachedData.Local, Utc, noThrow, cachedData), this);
            }
            else if (dateTime.Kind == DateTimeKind.Utc)
            {
                if (cachedData.GetCorrespondingKind(this) == DateTimeKind.Utc) return _baseUtcOffset;
                return GetUtcOffsetFromUtc(dateTime, this);
            }
            return GetUtcOffset(dateTime, this);
        }

        public bool IsAmbiguousTime(DateTimeOffset dateTimeOffset)
        {
            if (!_supportsDaylightSavingTime) return false;
            DateTimeOffset adjustedTime = ConvertTime(dateTimeOffset, this);
            return IsAmbiguousTime(adjustedTime.DateTime);
        }

        public bool IsAmbiguousTime(DateTime dateTime)
        {
            if (!_supportsDaylightSavingTime) return false;
            CachedData cachedData = Cached;
            DateTime adjustedTime = dateTime.Kind == DateTimeKind.Local ? ConvertTime(dateTime, cachedData.Local, this, true, cachedData)
                : dateTime.Kind == DateTimeKind.Utc ? ConvertTime(dateTime, Utc, this, true, cachedData) : dateTime;
            AdjustmentRule? rule = GetAdjustmentRuleForTime(adjustedTime, out int ruleIndex);
            if (rule != null && rule.HasDaylightSaving)
            {
                DaylightTimeStruct daylightTime = GetDaylightTime(adjustedTime.Year, rule, ruleIndex);
                return GetIsAmbiguousTime(adjustedTime, rule, daylightTime);
            }
            return false;
        }

        public bool IsDaylightSavingTime(DateTimeOffset dateTimeOffset)
        {
            GetUtcOffsetFromUtc(dateTimeOffset.UtcDateTime, this, out bool isDaylightSavingTime, out _);
            return isDaylightSavingTime;
        }

        public bool IsDaylightSavingTime(DateTime dateTime) => IsDaylightSavingTime(dateTime, Cached);

        /// <summary>Whether a time is in daylight saving time, an invalid one not refused (TimeZoneInfoOptions.NoThrowOnInvalidTime), as .NET's.</summary>
        bool IsDaylightSavingTime(DateTime dateTime, CachedData cachedData)
        {
            if (!_supportsDaylightSavingTime || _adjustmentRules == null) return false;
            DateTime adjustedTime;
            if (dateTime.Kind == DateTimeKind.Local) adjustedTime = ConvertTime(dateTime, cachedData.Local, this, true, cachedData);
            else if (dateTime.Kind == DateTimeKind.Utc)
            {
                if (cachedData.GetCorrespondingKind(this) == DateTimeKind.Utc) return false;
                GetUtcOffsetFromUtc(dateTime, this, out bool isDaylightSavings, out _);
                return isDaylightSavings;
            }
            else adjustedTime = dateTime;
            AdjustmentRule? rule = GetAdjustmentRuleForTime(adjustedTime, out int ruleIndex);
            if (rule != null && rule.HasDaylightSaving)
            {
                DaylightTimeStruct daylightTime = GetDaylightTime(adjustedTime.Year, rule, ruleIndex);
                return GetIsDaylightSavings(adjustedTime, rule, daylightTime);
            }
            return false;
        }

        /// <summary>Whether Local's clock time is in daylight saving time, which DateTime.IsDaylightSavingTime asks.</summary>
        internal static bool IsLocalDaylightSavingTime(DateTime dateTime)
        {
            CachedData cachedData = Cached;
            return cachedData.Local.IsDaylightSavingTime(dateTime, cachedData);
        }

        /// <summary>Whether a clock time of the zone is skipped: only of Unspecified times, and of Local ones in Local.</summary>
        public bool IsInvalidTime(DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Unspecified || (dateTime.Kind == DateTimeKind.Local && Cached.GetCorrespondingKind(this) == DateTimeKind.Local))
            {
                AdjustmentRule? rule = GetAdjustmentRuleForTime(dateTime, out int ruleIndex);
                if (rule != null && rule.HasDaylightSaving)
                {
                    DaylightTimeStruct daylightTime = GetDaylightTime(dateTime.Year, rule, ruleIndex);
                    return GetIsInvalidTime(dateTime, rule, daylightTime);
                }
            }
            return false;
        }

        // ----- The rules' algorithms, as .NET's -----

        /// <summary>The start and end of daylight saving time in a year of a rule, and its delta.</summary>
        readonly struct DaylightTimeStruct
        {
            public readonly DateTime Start;
            public readonly DateTime End;
            public readonly TimeSpan Delta;

            public DaylightTimeStruct(DateTime start, DateTime end, TimeSpan delta)
            {
                Start = start;
                End = end;
                Delta = delta;
            }
        }

        AdjustmentRule? GetAdjustmentRuleForTime(DateTime dateTime, out int ruleIndex) => GetAdjustmentRuleForTime(dateTime, false, out ruleIndex);

        /// <summary>
        /// The rule whose dates hold a time (its date for rules of Unspecified dates, the time itself in UTC for UTC ones),
        /// by a binary search; the index -1 where there is none.
        /// </summary>
        AdjustmentRule? GetAdjustmentRuleForTime(DateTime dateTime, bool dateTimeIsUtc, out int ruleIndex)
        {
            var rules = _adjustmentRules;
            if (rules == null || rules.Length == 0)
            {
                ruleIndex = -1;
                return null;
            }
            DateTime date = dateTimeIsUtc ? (dateTime + BaseUtcOffset).Date : dateTime.Date;
            int low = 0, high = rules.Length - 1;
            while (low <= high)
            {
                int median = low + ((high - low) >> 1);
                AdjustmentRule rule = rules[median];
                AdjustmentRule previousRule = median > 0 ? rules[median - 1] : rule;
                int compareResult = CompareAdjustmentRuleToDateTime(rule, previousRule, dateTime, date, dateTimeIsUtc);
                if (compareResult == 0)
                {
                    ruleIndex = median;
                    return rule;
                }
                if (compareResult < 0) low = median + 1;
                else high = median - 1;
            }
            ruleIndex = -1;
            return null;
        }

        /// <summary>Less than zero where the rule is before the time, zero where it holds it, more than zero where it is after.</summary>
        int CompareAdjustmentRuleToDateTime(AdjustmentRule rule, AdjustmentRule previousRule, DateTime dateTime, DateTime dateOnly, bool dateTimeIsUtc)
        {
            bool isAfterStart;
            if (rule.DateStart.Kind == DateTimeKind.Utc)
            {
                // The time the rule begins at is by the previous rule's offset.
                DateTime dateTimeToCompare = dateTimeIsUtc ? dateTime : ConvertToFromUtc(dateTime, previousRule.DaylightDelta, previousRule.BaseUtcOffsetDelta, true);
                isAfterStart = dateTimeToCompare >= rule.DateStart;
            }
            else isAfterStart = dateOnly >= rule.DateStart;
            if (!isAfterStart) return 1;
            bool isBeforeEnd;
            if (rule.DateEnd.Kind == DateTimeKind.Utc)
            {
                DateTime dateTimeToCompare = dateTimeIsUtc ? dateTime : ConvertToFromUtc(dateTime, rule.DaylightDelta, rule.BaseUtcOffsetDelta, true);
                isBeforeEnd = dateTimeToCompare <= rule.DateEnd;
            }
            else isBeforeEnd = dateOnly <= rule.DateEnd;
            return isBeforeEnd ? 0 : -1;
        }

        /// <summary>A time to or from UTC by the zone's base offset and the deltas, clamped to the range.</summary>
        DateTime ConvertToFromUtc(DateTime dateTime, TimeSpan daylightDelta, TimeSpan baseUtcOffsetDelta, bool convertToUtc)
        {
            TimeSpan offset = BaseUtcOffset + daylightDelta + baseUtcOffsetDelta;
            if (convertToUtc) offset = offset.Negate();
            long ticks = dateTime.Ticks + offset.Ticks;
            return ticks > DateTime.MaxValue.Ticks ? DateTime.MaxValue : ticks < DateTime.MinValue.Ticks ? DateTime.MinValue : new DateTime(ticks);
        }

        /// <summary>A rule's daylight saving time in a year: its transitions' times, or for a rule without transitions its UTC dates in the zone.</summary>
        DaylightTimeStruct GetDaylightTime(int year, AdjustmentRule rule, int ruleIndex)
        {
            TimeSpan delta = rule.DaylightDelta;
            DateTime startTime, endTime;
            if (rule.NoDaylightTransitions)
            {
                AdjustmentRule previousRule = GetPreviousAdjustmentRule(rule, ruleIndex);
                startTime = ConvertToFromUtc(rule.DateStart, previousRule.DaylightDelta, previousRule.BaseUtcOffsetDelta, false);
                endTime = ConvertToFromUtc(rule.DateEnd, rule.DaylightDelta, rule.BaseUtcOffsetDelta, false);
            }
            else
            {
                startTime = TransitionTimeToDateTime(year, rule.DaylightTransitionStart);
                endTime = TransitionTimeToDateTime(year, rule.DaylightTransitionEnd);
            }
            return new DaylightTimeStruct(startTime, endTime, delta);
        }

        /// <summary>
        /// Whether a clock time is in daylight saving time: a Local one from the start plus the delta to the end, the ambiguous
        /// hour by its kind; another from the start to the end without the skipped or the repeated hour.
        /// </summary>
        static bool GetIsDaylightSavings(DateTime time, AdjustmentRule rule, DaylightTimeStruct daylightTime)
        {
            DateTime startTime, endTime;
            if (time.Kind == DateTimeKind.Local)
            {
                startTime = rule.IsStartDateMarkerForBeginningOfYear() ? new DateTime(daylightTime.Start.Year, 1, 1, 0, 0, 0) : daylightTime.Start + daylightTime.Delta;
                endTime = rule.IsEndDateMarkerForEndOfYear() ? new DateTime(daylightTime.End.Year + 1, 1, 1, 0, 0, 0).AddTicks(-1) : daylightTime.End;
            }
            else
            {
                bool invalidAtStart = rule.DaylightDelta > TimeSpan.Zero;
                startTime = rule.IsStartDateMarkerForBeginningOfYear() ? new DateTime(daylightTime.Start.Year, 1, 1, 0, 0, 0)
                    : daylightTime.Start + (invalidAtStart ? rule.DaylightDelta : TimeSpan.Zero);
                endTime = rule.IsEndDateMarkerForEndOfYear() ? new DateTime(daylightTime.End.Year + 1, 1, 1, 0, 0, 0).AddTicks(-1)
                    : daylightTime.End + (invalidAtStart ? -rule.DaylightDelta : TimeSpan.Zero);
            }
            bool isDst = CheckIsDst(startTime, time, endTime, false, rule);
            if (isDst && time.Kind == DateTimeKind.Local && GetIsAmbiguousTime(time, rule, daylightTime)) isDst = IsAmbiguousDst(time);
            return isDst;
        }

        /// <summary>
        /// Whether a UTC time is in daylight saving time in a year of a rule, where the year ending or beginning in it continues
        /// into the next or from the previous year's rule, and whether its local time is the repeated hour.
        /// </summary>
        static bool GetIsDaylightSavingsFromUtc(DateTime time, int year, TimeSpan utc, AdjustmentRule rule, int ruleIndex, out bool isAmbiguousLocalDst, TimeZoneInfo zone)
        {
            isAmbiguousLocalDst = false;
            DaylightTimeStruct daylightTime = zone.GetDaylightTime(year, rule, ruleIndex);
            bool ignoreYearAdjustment = false;
            TimeSpan dstStartOffset = zone.GetDaylightSavingsStartOffsetFromUtc(utc, rule, ruleIndex);
            DateTime startTime;
            if (rule.IsStartDateMarkerForBeginningOfYear() && daylightTime.Start.Year > DateTime.MinValue.Year)
            {
                if (TryGetStartOfDstIfYearEndWithDst(daylightTime.Start.Year - 1, utc, zone, out startTime)) ignoreYearAdjustment = true;
                else startTime = new DateTime(daylightTime.Start.Year, 1, 1, 0, 0, 0) - dstStartOffset;
            }
            else startTime = daylightTime.Start - dstStartOffset;
            TimeSpan dstEndOffset = GetDaylightSavingsEndOffsetFromUtc(utc, rule);
            DateTime endTime;
            if (rule.IsEndDateMarkerForEndOfYear() && daylightTime.End.Year < DateTime.MaxValue.Year)
            {
                if (TryGetEndOfDstIfYearStartWithDst(daylightTime.End.Year + 1, utc, zone, out endTime)) ignoreYearAdjustment = true;
                else endTime = new DateTime(daylightTime.End.Year + 1, 1, 1, 0, 0, 0).AddTicks(-1) - dstEndOffset;
            }
            else endTime = daylightTime.End - dstEndOffset;
            DateTime ambiguousStart, ambiguousEnd;
            if (daylightTime.Delta.Ticks > 0)
            {
                ambiguousStart = endTime - daylightTime.Delta;
                ambiguousEnd = endTime;
            }
            else
            {
                ambiguousStart = startTime;
                ambiguousEnd = startTime - daylightTime.Delta;
            }
            bool isDst = CheckIsDst(startTime, time, endTime, ignoreYearAdjustment, rule);
            if (isDst)
            {
                isAmbiguousLocalDst = time >= ambiguousStart && time < ambiguousEnd;
                if (!isAmbiguousLocalDst && ambiguousStart.Year != ambiguousEnd.Year)
                {
                    // On a year's boundary the comparison may have been made a year early or late.
                    if (TryAddYears(ambiguousStart, 1, out DateTime startModified) && TryAddYears(ambiguousEnd, 1, out DateTime endModified))
                        isAmbiguousLocalDst = time >= startModified && time < endModified;
                    if (!isAmbiguousLocalDst && TryAddYears(ambiguousStart, -1, out startModified) && TryAddYears(ambiguousEnd, -1, out endModified))
                        isAmbiguousLocalDst = time >= startModified && time < endModified;
                }
            }
            return isDst;
        }

        /// <summary>A date some years on, as AddYears gives it, or false where AddYears throws (its result out of range).</summary>
        static bool TryAddYears(DateTime time, int years, out DateTime result)
        {
            int year = time.Year + years;
            if (year < 1 || year > 9999)
            {
                result = default;
                return false;
            }
            result = time.AddYears(years);
            return true;
        }

        /// <summary>
        /// Where the year before ends in daylight saving time (its rule's end the year's end, or its start after its end, as
        /// the southern hemisphere's), its start in UTC, from which this year's continues.
        /// </summary>
        static bool TryGetStartOfDstIfYearEndWithDst(int year, TimeSpan utcOffset, TimeZoneInfo zone, out DateTime startTime)
        {
            AdjustmentRule? rule = zone.GetAdjustmentRuleForTime(new DateTime(year, 12, 31), out int ruleIndex);
            if (rule == null)
            {
                startTime = default;
                return false;
            }
            DaylightTimeStruct dst = zone.GetDaylightTime(year, rule, ruleIndex);
            if (rule.IsEndDateMarkerForEndOfYear() || dst.Start > dst.End)
            {
                startTime = dst.Start - utcOffset - rule.BaseUtcOffsetDelta;
                return true;
            }
            startTime = default;
            return false;
        }

        /// <summary>
        /// Where the year after begins in daylight saving time, its end in UTC, to which this year's continues: the year's
        /// end where it also ends in it, else its rule's end; or, for a rule whose end is before its start, that end.
        /// </summary>
        static bool TryGetEndOfDstIfYearStartWithDst(int year, TimeSpan utcOffset, TimeZoneInfo zone, out DateTime endTime)
        {
            AdjustmentRule? rule = zone.GetAdjustmentRuleForTime(new DateTime(year, 1, 1), out int ruleIndex);
            if (rule == null)
            {
                endTime = default;
                return false;
            }
            if (rule.IsStartDateMarkerForBeginningOfYear())
            {
                if (rule.IsEndDateMarkerForEndOfYear()) endTime = new DateTime(year, 12, 31) - utcOffset - rule.BaseUtcOffsetDelta - rule.DaylightDelta;
                else endTime = zone.GetDaylightTime(year, rule, ruleIndex).End - utcOffset - rule.BaseUtcOffsetDelta - rule.DaylightDelta;
                return true;
            }
            DaylightTimeStruct dst = zone.GetDaylightTime(year, rule, ruleIndex);
            if (dst.End < dst.Start && !rule.IsEndDateMarkerForEndOfYear())
            {
                endTime = dst.End - utcOffset - rule.BaseUtcOffsetDelta - rule.DaylightDelta;
                return true;
            }
            endTime = default;
            return false;
        }

        /// <summary>Whether a time lies from the start to the end, taken into the start's year; the southern hemisphere's outside the end to the start.</summary>
        static bool CheckIsDst(DateTime startTime, DateTime time, DateTime endTime, bool ignoreYearAdjustment, AdjustmentRule rule)
        {
            if (!ignoreYearAdjustment && !rule.NoDaylightTransitions)
            {
                int startTimeYear = startTime.Year;
                int endTimeYear = endTime.Year;
                if (startTimeYear != endTimeYear) endTime = endTime.AddYears(startTimeYear - endTimeYear);
                int timeYear = time.Year;
                if (startTimeYear != timeYear) time = time.AddYears(startTimeYear - timeYear);
            }
            if (startTime > endTime) return time < endTime || time >= startTime;
            if (rule.NoDaylightTransitions) return time >= startTime && time <= endTime;
            return time >= startTime && time < endTime;
        }

        /// <summary>Whether a clock time is in the repeated hour of a year's daylight saving time.</summary>
        static bool GetIsAmbiguousTime(DateTime time, AdjustmentRule rule, DaylightTimeStruct daylightTime)
        {
            if (rule.DaylightDelta == TimeSpan.Zero) return false;
            DateTime startAmbiguousTime, endAmbiguousTime;
            if (rule.DaylightDelta > TimeSpan.Zero)
            {
                if (rule.IsEndDateMarkerForEndOfYear()) return false;
                startAmbiguousTime = daylightTime.End;
                endAmbiguousTime = daylightTime.End - rule.DaylightDelta;
            }
            else
            {
                if (rule.IsStartDateMarkerForBeginningOfYear()) return false;
                startAmbiguousTime = daylightTime.Start;
                endAmbiguousTime = daylightTime.Start + rule.DaylightDelta;
            }
            bool isAmbiguous = time >= endAmbiguousTime && time < startAmbiguousTime;
            if (!isAmbiguous && startAmbiguousTime.Year != endAmbiguousTime.Year)
            {
                if (TryAddYears(startAmbiguousTime, 1, out DateTime startModified) && TryAddYears(endAmbiguousTime, 1, out DateTime endModified))
                    isAmbiguous = time >= endModified && time < startModified;
                if (!isAmbiguous && TryAddYears(startAmbiguousTime, -1, out startModified) && TryAddYears(endAmbiguousTime, -1, out endModified))
                    isAmbiguous = time >= endModified && time < startModified;
            }
            return isAmbiguous;
        }

        /// <summary>Whether a clock time is in the skipped hour of a year's daylight saving time.</summary>
        static bool GetIsInvalidTime(DateTime time, AdjustmentRule rule, DaylightTimeStruct daylightTime)
        {
            if (rule.DaylightDelta == TimeSpan.Zero) return false;
            DateTime startInvalidTime, endInvalidTime;
            if (rule.DaylightDelta < TimeSpan.Zero)
            {
                if (rule.IsEndDateMarkerForEndOfYear()) return false;
                startInvalidTime = daylightTime.End;
                endInvalidTime = daylightTime.End - rule.DaylightDelta;
            }
            else
            {
                if (rule.IsStartDateMarkerForBeginningOfYear()) return false;
                startInvalidTime = daylightTime.Start;
                endInvalidTime = daylightTime.Start + rule.DaylightDelta;
            }
            bool isInvalid = time >= startInvalidTime && time < endInvalidTime;
            if (!isInvalid && startInvalidTime.Year != endInvalidTime.Year)
            {
                if (TryAddYears(startInvalidTime, 1, out DateTime startModified) && TryAddYears(endInvalidTime, 1, out DateTime endModified))
                    isInvalid = time >= startModified && time < endModified;
                if (!isInvalid && TryAddYears(startInvalidTime, -1, out startModified) && TryAddYears(endInvalidTime, -1, out endModified))
                    isInvalid = time >= startModified && time < endModified;
            }
            return isInvalid;
        }

        TimeSpan GetDaylightSavingsStartOffsetFromUtc(TimeSpan baseUtcOffset, AdjustmentRule rule, int ruleIndex)
        {
            if (rule.NoDaylightTransitions)
            {
                AdjustmentRule previousRule = GetPreviousAdjustmentRule(rule, ruleIndex);
                return baseUtcOffset + previousRule.BaseUtcOffsetDelta + previousRule.DaylightDelta;
            }
            return baseUtcOffset + rule.BaseUtcOffsetDelta;
        }

        static TimeSpan GetDaylightSavingsEndOffsetFromUtc(TimeSpan baseUtcOffset, AdjustmentRule rule) => baseUtcOffset + rule.BaseUtcOffsetDelta + rule.DaylightDelta;

        /// <summary>The offset of a clock time (Unspecified or Local) in a zone.</summary>
        static TimeSpan GetUtcOffset(DateTime time, TimeZoneInfo zone)
        {
            TimeSpan baseOffset = zone.BaseUtcOffset;
            AdjustmentRule? rule = zone.GetAdjustmentRuleForTime(time, out int ruleIndex);
            if (rule != null)
            {
                baseOffset += rule.BaseUtcOffsetDelta;
                if (rule.HasDaylightSaving)
                {
                    DaylightTimeStruct daylightTime = zone.GetDaylightTime(time.Year, rule, ruleIndex);
                    if (GetIsDaylightSavings(time, rule, daylightTime)) baseOffset += rule.DaylightDelta;
                }
            }
            return baseOffset;
        }

        static TimeSpan GetUtcOffsetFromUtc(DateTime time, TimeZoneInfo zone) => GetUtcOffsetFromUtc(time, zone, out _, out _);

        /// <summary>
        /// The offset of a UTC time in a zone (any kind taken as UTC), whether it is daylight saving time and whether its local
        /// time is the repeated hour's daylight one; beyond the whole days of the range, the first's or the last's rule.
        /// </summary>
        internal static TimeSpan GetUtcOffsetFromUtc(DateTime time, TimeZoneInfo zone, out bool isDaylightSavings, out bool isAmbiguousLocalDst)
        {
            isDaylightSavings = false;
            isAmbiguousLocalDst = false;
            TimeSpan baseOffset = zone.BaseUtcOffset;
            int year;
            int ruleIndex;
            AdjustmentRule? rule;
            if (time.Ticks > MaxDateOnlyTicks)
            {
                rule = zone.GetAdjustmentRuleForTime(DateTime.MaxValue, out ruleIndex);
                year = 9999;
            }
            else if (time.Ticks < MinDateOnlyTicks)
            {
                rule = zone.GetAdjustmentRuleForTime(DateTime.MinValue, out ruleIndex);
                year = 1;
            }
            else
            {
                rule = zone.GetAdjustmentRuleForTime(time, true, out ruleIndex);
                // The year of the time at the base offset, which may be another than the UTC time's near a year's end.
                year = (time + baseOffset).Year;
            }
            if (rule != null)
            {
                baseOffset += rule.BaseUtcOffsetDelta;
                if (rule.HasDaylightSaving)
                {
                    isDaylightSavings = GetIsDaylightSavingsFromUtc(time, year, zone._baseUtcOffset, rule, ruleIndex, out isAmbiguousLocalDst, zone);
                    if (isDaylightSavings) baseOffset += rule.DaylightDelta;
                }
            }
            return baseOffset;
        }

        /// <summary>Local's offset of a UTC time and whether its local time is the repeated hour's daylight one, which DateTime's local times take.</summary>
        internal static TimeSpan GetLocalUtcOffsetFromUtc(DateTime time, out bool isDaylightSavings, out bool isAmbiguousLocalDst) =>
            GetUtcOffsetFromUtc(time, Local, out isDaylightSavings, out isAmbiguousLocalDst);

        /// <summary>The date and time of a transition in a year: a fixed day (the month's last where it has fewer), or the week'th weekday (5: the last).</summary>
        static DateTime TransitionTimeToDateTime(int year, TransitionTime transitionTime)
        {
            DateTime value;
            TimeSpan timeOfDay = transitionTime.TimeOfDay.TimeOfDay;
            if (transitionTime.IsFixedDateRule)
            {
                int day = transitionTime.Day;
                if (day > 28)
                {
                    int daysInMonth = DateTime.DaysInMonth(year, transitionTime.Month);
                    if (day > daysInMonth) day = daysInMonth;
                }
                value = new DateTime(year, transitionTime.Month, day) + timeOfDay;
            }
            else if (transitionTime.Week <= 4)
            {
                value = new DateTime(year, transitionTime.Month, 1) + timeOfDay;
                int delta = (int)transitionTime.DayOfWeek - (int)value.DayOfWeek;
                if (delta < 0) delta += 7;
                delta += 7 * (transitionTime.Week - 1);
                if (delta > 0) value = value.AddDays(delta);
            }
            else
            {
                int daysInMonth = DateTime.DaysInMonth(year, transitionTime.Month);
                value = new DateTime(year, transitionTime.Month, daysInMonth) + timeOfDay;
                int delta = (int)value.DayOfWeek - (int)transitionTime.DayOfWeek;
                if (delta < 0) delta += 7;
                if (delta > 0) value = value.AddDays(-delta);
            }
            return value;
        }

        // DateTime's Local kind with the repeated hour's mark, which .NET's internal constructor makes and IsAmbiguousDaylightSavingTime reads:
        // the top two bits of its one ulong, natively as on the CLR.
        static bool IsAmbiguousDst(DateTime time) => (Unsafe.As<DateTime, ulong>(ref time) & KindLocalAmbiguousDstFlags) == KindLocalAmbiguousDstFlags;

        static DateTime LocalOf(long ticks, bool isAmbiguousDst)
        {
            ulong data = (ulong)ticks | (isAmbiguousDst ? KindLocalAmbiguousDstFlags : KindLocalFlag);
            return Unsafe.As<ulong, DateTime>(ref data);
        }
    }
}
