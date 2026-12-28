// TimeZoneInfo on macOS (Documents/architecture/macos-target-v1-draft.md, section 9, Part 8): RFC 8536 TZif v1/v2/v3
// parser reading /etc/localtime and /var/db/timezone/zoneinfo (with fallback to /usr/share/zoneinfo and TZDIR),
// POSIX TZ footer rules for post-2037 transitions, and IANA<->Windows ID fallback through libicucore.
#nullable enable
#if UNIX

namespace System
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using NativeCore;

    public sealed partial class TimeZoneInfo
    {
        const string DefaultMacZoneInfoDir = "/var/db/timezone/zoneinfo";
        const string FallbackZoneInfoDir = "/usr/share/zoneinfo";
        const string LocalTimePath = "/etc/localtime";
        const long UnixEpochTicks = 621355968000000000L;

        static string GetZoneInfoDirectory()
        {
            string? tzDir = Environment.GetEnvironmentVariable("TZDIR");
            if (!string.IsNullOrEmpty(tzDir) && Directory.Exists(tzDir)) return tzDir;
            if (Directory.Exists(DefaultMacZoneInfoDir)) return DefaultMacZoneInfoDir;
            return FallbackZoneInfoDir;
        }

        static TimeZoneInfo GetLocalTimeZone(CachedData cachedData)
        {
            string? tzEnv = Environment.GetEnvironmentVariable("TZ");
            if (!string.IsNullOrEmpty(tzEnv))
            {
                string spec = tzEnv[0] == ':' ? tzEnv.Substring(1) : tzEnv;
                if (spec.Length > 0)
                {
                    if (spec[0] == '/')
                    {
                        if (TryLoadTzifFile(spec, ExtractIanaIdFromPath(spec) ?? LocalId, out TimeZoneInfo? envZone))
                            return envZone!;
                    }
                    else if (TryGetTimeZoneFromLocalMachine(spec, out TimeZoneInfo? namedZone, out Exception? e) == TimeZoneInfoResult.Success)
                    {
                        if (e != null) Object.Free(e);
                        return namedZone!;
                    }
                    else
                    {
                        if (e != null) Object.Free(e);
                        if (TryCreateFromPosixTzString(spec, spec, out TimeZoneInfo? posixZone))
                            return posixZone!;
                    }
                }
            }

            string localId = ResolveLocalTimeZoneId() ?? LocalId;
            if (TryLoadTzifFile(LocalTimePath, localId, out TimeZoneInfo? local))
                return local!;

            return CreateCustomTimeZone(LocalId, TimeSpan.Zero, LocalId, LocalId);
        }

        static unsafe string? ResolveLocalTimeZoneId()
        {
            byte[] pathBytes = LibSystem.ToUtf8(LocalTimePath);
            byte* resolved = stackalloc byte[1024];
            fixed (byte* pPath = pathBytes)
            {
                byte* rp = LibSystem.RealPath(pPath, resolved);
                if (rp != null)
                {
                    string target = LibSystem.FromUtf8(rp);
                    string? extracted = ExtractIanaIdFromPath(target);
                    if (!string.IsNullOrEmpty(extracted)) return extracted;
                }
                nint linkLen = LibSystem.ReadLink(pPath, resolved, 1023);
                if (linkLen > 0)
                {
                    string link = LibSystem.FromUtf8(resolved, (int)linkLen);
                    string? extracted = ExtractIanaIdFromPath(link);
                    if (!string.IsNullOrEmpty(extracted)) return extracted;
                }
            }
#if LINUX
            // On Debian/Ubuntu, /etc/localtime may be a regular file copy; /etc/timezone holds the IANA ID.
            try
            {
                if (File.Exists("/etc/timezone"))
                {
                    string tzName = File.ReadAllText("/etc/timezone").Trim();
                    if (tzName.Length > 0) return tzName;
                }
            }
            catch { }
#endif
            return null;
        }

        static string? ExtractIanaIdFromPath(string path)
        {
            // macOS symlink targets look like /var/db/timezone/zoneinfo/America/Chicago or
            // /var/db/timezone/tz/2024a.1.0/zoneinfo/America/Chicago or .../zoneinfo.default/UTC.
            int idx = path.IndexOf("zoneinfo/", StringComparison.Ordinal);
            if (idx >= 0)
            {
                string id = path.Substring(idx + "zoneinfo/".Length);
                if (id.Length > 0) return id;
            }
            idx = path.IndexOf("zoneinfo.default/", StringComparison.Ordinal);
            if (idx >= 0)
            {
                string id = path.Substring(idx + "zoneinfo.default/".Length);
                if (id.Length > 0) return id;
            }
            return null;
        }

        sealed partial class CachedData
        {
            public OffsetAndRule GetOneYearLocalFromUtc(int year)
            {
                var local = Local;
                return new OffsetAndRule(year, local.BaseUtcOffset, null);
            }
        }

        internal static TimeSpan GetDateTimeNowUtcOffsetFromUtc(DateTime time, out bool isAmbiguousLocalDst) =>
            GetUtcOffsetFromUtc(time, Local, out _, out isAmbiguousLocalDst);

        static void PopulateAllSystemTimeZones(CachedData cachedData)
        {
            string root = GetZoneInfoDirectory();
            if (!Directory.Exists(root)) return;
            EnumerateZoneInfoDirectory(root, string.Empty, cachedData);
        }

        static void EnumerateZoneInfoDirectory(string dir, string prefix, CachedData cachedData)
        {
            string[] entries;
            try { entries = Directory.GetFileSystemEntries(dir); }
            catch { return; }

            for (int i = 0; i < entries.Length; i++)
            {
                string full = entries[i];
                string name = Path.GetFileName(full);
                if (name.Length == 0 || name[0] == '.' || name[0] == '+') continue;
                if (prefix.Length == 0)
                {
                    if (name == "posix" || name == "right" || name == "posixrules" || name == "Factory" || name == "leapseconds" || name == "tzdata.zi")
                        continue;
                    if (name.EndsWith(".tab", StringComparison.Ordinal) || name.EndsWith(".list", StringComparison.Ordinal))
                        continue;
                }
                string id = prefix.Length == 0 ? name : prefix + "/" + name;
                if (Directory.Exists(full))
                {
                    EnumerateZoneInfoDirectory(full, id, cachedData);
                }
                else if (File.Exists(full))
                {
                    TryGetTimeZone(id, false, out _, out Exception? e, cachedData);
                    if (e != null) Object.Free(e);
                }
            }
        }

        static TimeZoneInfoResult TryGetTimeZoneFromLocalMachine(string id, out TimeZoneInfo? value, out Exception? e)
        {
            e = null;
            value = null;
            if (string.Equals(id, UtcId, StringComparison.OrdinalIgnoreCase))
            {
                value = Utc;
                return TimeZoneInfoResult.Success;
            }
            if (id.Length == 0 || id[0] == '/' || id.Contains('\\') || id.Contains(".."))
                return TimeZoneInfoResult.TimeZoneNotFoundException;

            string root = GetZoneInfoDirectory();
            string path = Path.Combine(root, id);
            if (!File.Exists(path)) return TimeZoneInfoResult.TimeZoneNotFoundException;

            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (UnauthorizedAccessException ex)
            {
                e = Object.AcquireException(ex);
                return TimeZoneInfoResult.SecurityException;
            }
            catch (IOException)
            {
                return TimeZoneInfoResult.TimeZoneNotFoundException;
            }

            try
            {
                value = ParseTzif(id, bytes, hasIanaId: true);
                return value != null ? TimeZoneInfoResult.Success : TimeZoneInfoResult.InvalidTimeZoneException;
            }
            catch (Exception ex)
            {
                e = Object.AcquireException(ex);
                return TimeZoneInfoResult.InvalidTimeZoneException;
            }
        }

        static bool TryLoadTzifFile(string path, string id, out TimeZoneInfo? zone)
        {
            zone = null;
            if (!File.Exists(path)) return false;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                bool isIana = !string.Equals(id, LocalId, StringComparison.Ordinal);
                zone = ParseTzif(id, bytes, isIana);
                return zone != null;
            }
            catch
            {
                return false;
            }
        }

        static string GetUtcStandardDisplayName() => InvariantUtcStandardDisplayName;

        /// <summary>On macOS, system IDs are IANA IDs; an unfound ID is converted from a Windows ID to an IANA ID via ICU.</summary>
        static string? GetAlternativeId(string id, out bool idIsIana)
        {
            idIsIana = false;
            return TryConvertWindowsIdToIanaId(id, null, true, out string? ianaId) ? ianaId : null;
        }

        static char[] ZeroTerminated(string text)
        {
            var chars = new char[text.Length + 1];
            for (int i = 0; i < text.Length; i++) chars[i] = text[i];
            return chars;
        }

        // ----- RFC 8536 TZif v1/v2/v3 binary parser -----

        static int ReadBeInt32(byte[] b, int o) =>
            (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];

        static long ReadBeInt64(byte[] b, int o)
        {
            uint hi = (uint)ReadBeInt32(b, o);
            uint lo = (uint)ReadBeInt32(b, o + 4);
            return ((long)hi << 32) | lo;
        }

        struct TtInfo
        {
            public int UtOff;
            public bool IsDst;
            public byte DesigIdx;
        }

        static TimeZoneInfo? ParseTzif(string id, byte[] data, bool hasIanaId)
        {
            if (data.Length < 44) return null;
            if (data[0] != (byte)'T' || data[1] != (byte)'Z' || data[2] != (byte)'i' || data[3] != (byte)'f')
                return null;

            byte version = data[4];
            bool is64 = false;
            int offset = 0;

            int v1IsUt = ReadBeInt32(data, 20);
            int v1IsStd = ReadBeInt32(data, 24);
            int v1Leap = ReadBeInt32(data, 28);
            int v1Time = ReadBeInt32(data, 32);
            int v1Type = ReadBeInt32(data, 36);
            int v1Char = ReadBeInt32(data, 40);
            if (v1IsUt < 0 || v1IsStd < 0 || v1Leap < 0 || v1Time < 0 || v1Type <= 0 || v1Char < 0)
                return null;

            if (version >= (byte)'2')
            {
                long v1Size = 44L + (long)v1Time * 5 + (long)v1Type * 6 + v1Char + (long)v1Leap * 8 + v1IsStd + v1IsUt;
                if (v1Size + 44 <= data.Length
                    && data[v1Size] == (byte)'T' && data[v1Size + 1] == (byte)'Z'
                    && data[v1Size + 2] == (byte)'i' && data[v1Size + 3] == (byte)'f')
                {
                    offset = (int)v1Size;
                    is64 = true;
                }
            }

            int isUtCnt = ReadBeInt32(data, offset + 20);
            int isStdCnt = ReadBeInt32(data, offset + 24);
            int leapCnt = ReadBeInt32(data, offset + 28);
            int timeCnt = ReadBeInt32(data, offset + 32);
            int typeCnt = ReadBeInt32(data, offset + 36);
            int charCnt = ReadBeInt32(data, offset + 40);
            if (isUtCnt < 0 || isStdCnt < 0 || leapCnt < 0 || timeCnt < 0 || typeCnt <= 0 || charCnt < 0)
                return null;

            int timeSize = is64 ? 8 : 4;
            int leapSize = is64 ? 12 : 8;
            long dataEnd = (long)offset + 44 + (long)timeCnt * (timeSize + 1) + (long)typeCnt * 6 + charCnt + (long)leapCnt * leapSize + isStdCnt + isUtCnt;
            if (dataEnd > data.Length) return null;

            int pos = offset + 44;
            var transitions = new long[timeCnt];
            for (int i = 0; i < timeCnt; i++)
            {
                transitions[i] = is64 ? ReadBeInt64(data, pos) : ReadBeInt32(data, pos);
                pos += timeSize;
            }

            var typeIndices = new byte[timeCnt];
            for (int i = 0; i < timeCnt; i++) typeIndices[i] = data[pos++];

            var types = new TtInfo[typeCnt];
            for (int i = 0; i < typeCnt; i++)
            {
                types[i] = new TtInfo
                {
                    UtOff = ReadBeInt32(data, pos),
                    IsDst = data[pos + 4] != 0,
                    DesigIdx = data[pos + 5],
                };
                pos += 6;
            }

            int abbrStart = pos;
            string ReadAbbr(byte desigIdx)
            {
                if (desigIdx >= charCnt) return string.Empty;
                int start = abbrStart + desigIdx;
                int end = start;
                int limit = abbrStart + charCnt;
                while (end < limit && data[end] != 0) end++;
                var chars = new char[end - start];
                for (int k = 0; k < chars.Length; k++) chars[k] = (char)data[start + k];
                return new string(chars);
            }

            // Read optional POSIX TZ footer (v2/v3/v4): \n<TZ>\n
            string? posixTz = null;
            if (is64 && dataEnd + 2 <= data.Length && data[dataEnd] == (byte)'\n')
            {
                int fStart = (int)dataEnd + 1;
                int fEnd = fStart;
                while (fEnd < data.Length && data[fEnd] != (byte)'\n') fEnd++;
                if (fEnd > fStart)
                {
                    var fChars = new char[fEnd - fStart];
                    for (int k = 0; k < fChars.Length; k++) fChars[k] = (char)data[fStart + k];
                    posixTz = new string(fChars);
                }
            }

            // Choose standard base offset & display/standard/daylight abbreviations.
            int baseStdIdx = 0;
            int dstIdx = -1;
            for (int i = timeCnt - 1; i >= 0; i--)
            {
                int ti = typeIndices[i];
                if (ti >= typeCnt) continue;
                if (!types[ti].IsDst)
                {
                    baseStdIdx = ti;
                    break;
                }
            }
            if (types[baseStdIdx].IsDst)
            {
                for (int i = 0; i < typeCnt; i++)
                    if (!types[i].IsDst) { baseStdIdx = i; break; }
            }
            for (int i = timeCnt - 1; i >= 0; i--)
            {
                int ti = typeIndices[i];
                if (ti < typeCnt && types[ti].IsDst) { dstIdx = ti; break; }
            }
            if (dstIdx < 0)
            {
                for (int i = 0; i < typeCnt; i++)
                    if (types[i].IsDst) { dstIdx = i; break; }
            }

            TimeSpan baseOffset = RoundToWholeMinutes(types[baseStdIdx].UtOff);
            string stdName = ReadAbbr(types[baseStdIdx].DesigIdx);
            if (stdName.Length == 0) stdName = id;
            string dltName = dstIdx >= 0 ? ReadAbbr(types[dstIdx].DesigIdx) : stdName;
            if (dltName.Length == 0) dltName = stdName;
            string displayName = FormatDisplayName(baseOffset, id);

            // Parse optional POSIX TZ footer for post-transition rules.
            PosixTzRule posixRule = default;
            bool hasPosix = !string.IsNullOrEmpty(posixTz) && TryParsePosixTz(posixTz!, out posixRule);
            if (hasPosix)
            {
                baseOffset = RoundToWholeMinutes(posixRule.StdOffsetSeconds);
                if (posixRule.StdName.Length > 0) stdName = posixRule.StdName;
                if (posixRule.HasDst && posixRule.DstName.Length > 0) dltName = posixRule.DstName;
                displayName = FormatDisplayName(baseOffset, id);
            }

            var rules = BuildAdjustmentRules(transitions, typeIndices, types, baseOffset, hasPosix, posixRule);
            return new TimeZoneInfo(id, baseOffset, displayName, stdName, dltName, rules, false, hasIanaId);
        }

        static TimeSpan RoundToWholeMinutes(int seconds)
        {
            int mins = seconds >= 0 ? (seconds + 30) / 60 : (seconds - 30) / 60;
            if (mins > 14 * 60) mins = 14 * 60;
            if (mins < -14 * 60) mins = -14 * 60;
            return new TimeSpan(0, mins, 0);
        }

        static string FormatDisplayName(TimeSpan baseOffset, string id)
        {
            if (baseOffset == TimeSpan.Zero) return "(UTC) " + id;
            char sign = baseOffset < TimeSpan.Zero ? '-' : '+';
            TimeSpan abs = baseOffset < TimeSpan.Zero ? baseOffset.Negate() : baseOffset;
            string hh = abs.Hours < 10 ? "0" + abs.Hours.ToString(CultureInfo.InvariantCulture) : abs.Hours.ToString(CultureInfo.InvariantCulture);
            string mm = abs.Minutes < 10 ? "0" + abs.Minutes.ToString(CultureInfo.InvariantCulture) : abs.Minutes.ToString(CultureInfo.InvariantCulture);
            return "(UTC" + sign + hh + ":" + mm + ") " + id;
        }

        static bool TryUnixSecondsToUtcTicks(long unixSeconds, out long ticks)
        {
            // DateTime.MinValue = 0001-01-01, DateTime.MaxValue = 9999-12-31 23:59:59.9999999
            const long MinUnix = -62135596800L;
            const long MaxUnix = 253402300799L;
            if (unixSeconds < MinUnix || unixSeconds > MaxUnix)
            {
                ticks = 0;
                return false;
            }
            ticks = UnixEpochTicks + unixSeconds * TimeSpan.TicksPerSecond;
            return true;
        }

        static AdjustmentRule[]? BuildAdjustmentRules(long[] transitions, byte[] typeIndices, TtInfo[] types,
            TimeSpan baseOffset, bool hasPosix, PosixTzRule posixRule)
        {
            var list = new List<AdjustmentRule>();
            TransitionTime dummyStart = TransitionTime.CreateFixedDateRule(DateTime.MinValue, 1, 1);
            TransitionTime dummyEnd = TransitionTime.CreateFixedDateRule(DateTime.MinValue.AddMilliseconds(1), 1, 1);

            if (transitions.Length == 0)
            {
                if (hasPosix && posixRule.HasDst && posixRule.HasTransitions)
                {
                    TimeSpan dlt = RoundToWholeMinutes(posixRule.DstOffsetSeconds - posixRule.StdOffsetSeconds);
                    if (dlt != TimeSpan.Zero && !posixRule.Start.Equals(posixRule.End))
                        list.Add(AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, DateTime.MaxValue.Date, dlt, posixRule.Start, posixRule.End, TimeSpan.Zero, false));
                }
                return list.Count == 0 ? null : list.ToArray();
            }

            // Build chronological non-overlapping UTC intervals from TZif transitions.
            long prevEndTicks = -1;
            int lastStdUtOff = (int)baseOffset.TotalSeconds;
            for (int i = 0; i < types.Length; i++)
                if (!types[i].IsDst) { lastStdUtOff = types[i].UtOff; break; }

            long lastTransitionEndTicks = DateTime.MinValue.Ticks;

            for (int i = 0; i < transitions.Length; i++)
            {
                int ti = typeIndices[i];
                if (ti >= types.Length) continue;
                TtInfo info = types[ti];

                if (!TryUnixSecondsToUtcTicks(transitions[i], out long startTicks))
                {
                    if (!info.IsDst) lastStdUtOff = info.UtOff;
                    continue;
                }

                long endTicks;
                if (i + 1 < transitions.Length && TryUnixSecondsToUtcTicks(transitions[i + 1], out long nextTicks))
                    endTicks = nextTicks - 1;
                else
                    endTicks = DateTime.MaxValue.Ticks;

                if (startTicks <= prevEndTicks) startTicks = prevEndTicks + 1;
                if (startTicks > endTicks) continue;

                // Determine standard offset and daylight delta for this interval.
                TimeSpan totalOff = RoundToWholeMinutes(info.UtOff);
                TimeSpan baseDelta;
                TimeSpan dstDelta;
                if (!info.IsDst)
                {
                    lastStdUtOff = info.UtOff;
                    baseDelta = totalOff - baseOffset;
                    dstDelta = TimeSpan.Zero;
                }
                else
                {
                    int stdSec = lastStdUtOff;
                    if (i + 1 < transitions.Length && typeIndices[i + 1] < types.Length && !types[typeIndices[i + 1]].IsDst)
                        stdSec = types[typeIndices[i + 1]].UtOff;
                    TimeSpan stdOff = RoundToWholeMinutes(stdSec);
                    dstDelta = totalOff - stdOff;
                    if (dstDelta.TotalHours < -12.0 || dstDelta.TotalHours > 12.0 || dstDelta == TimeSpan.Zero)
                    {
                        baseDelta = totalOff - baseOffset;
                        dstDelta = TimeSpan.Zero;
                    }
                    else
                    {
                        baseDelta = stdOff - baseOffset;
                    }
                }

                // If this is the final transition and a POSIX TZ DST rule applies after it, cap this UTC rule at the
                // end of the transition's year so the repeating floating-date rule can cover the future through 9999.
                if (i == transitions.Length - 1 && hasPosix && posixRule.HasDst && posixRule.HasTransitions)
                {
                    int endYear = new DateTime(startTicks, DateTimeKind.Utc).Year;
                    if (endYear < 9999)
                    {
                        long yearEndTicks = new DateTime(endYear + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks - 1;
                        if (yearEndTicks >= startTicks) endTicks = yearEndTicks;
                    }
                }

                // Skip intervals that would produce an out-of-range combined offset.
                if (UtcOffsetOutOfRange(baseOffset + baseDelta + dstDelta)) continue;

                var startDt = new DateTime(startTicks, DateTimeKind.Utc);
                var endDt = new DateTime(endTicks, DateTimeKind.Utc);
                list.Add(AdjustmentRule.CreateAdjustmentRule(startDt, endDt, dstDelta, dummyStart, dummyEnd, baseDelta, true));
                prevEndTicks = endTicks;
                lastTransitionEndTicks = endTicks;
            }

            // Append repeating POSIX TZ rule for dates after the last explicit TZif transition.
            if (hasPosix && posixRule.HasDst && posixRule.HasTransitions && lastTransitionEndTicks < DateTime.MaxValue.Ticks)
            {
                int nextYear = new DateTime(lastTransitionEndTicks, DateTimeKind.Utc).Year + 1;
                if (nextYear <= 9999)
                {
                    TimeSpan dlt = RoundToWholeMinutes(posixRule.DstOffsetSeconds - posixRule.StdOffsetSeconds);
                    if (dlt != TimeSpan.Zero && !posixRule.Start.Equals(posixRule.End) && !UtcOffsetOutOfRange(baseOffset + dlt))
                    {
                        var ruleStart = new DateTime(nextYear, 1, 1);
                        if (ruleStart.Ticks > prevEndTicks)
                        {
                            list.Add(AdjustmentRule.CreateAdjustmentRule(ruleStart, DateTime.MaxValue.Date, dlt, posixRule.Start, posixRule.End, TimeSpan.Zero, false));
                        }
                    }
                }
            }

            if (list.Count == 0) return null;
            return list.ToArray();
        }

        // ----- POSIX TZ string parser (e.g. "CST6CDT,M3.2.0,M11.1.0" or "UTC0") -----

        struct PosixTzRule
        {
            public string StdName;
            public int StdOffsetSeconds;
            public bool HasDst;
            public string DstName;
            public int DstOffsetSeconds;
            public bool HasTransitions;
            public TransitionTime Start;
            public TransitionTime End;
        }

        static bool TryCreateFromPosixTzString(string id, string spec, out TimeZoneInfo? zone)
        {
            zone = null;
            if (!TryParsePosixTz(spec, out PosixTzRule rule)) return false;
            TimeSpan baseOffset = RoundToWholeMinutes(rule.StdOffsetSeconds);
            AdjustmentRule[]? rules = null;
            if (rule.HasDst && rule.HasTransitions)
            {
                TimeSpan dlt = RoundToWholeMinutes(rule.DstOffsetSeconds - rule.StdOffsetSeconds);
                if (dlt != TimeSpan.Zero && !rule.Start.Equals(rule.End) && !UtcOffsetOutOfRange(baseOffset + dlt))
                    rules = new[] { AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, DateTime.MaxValue.Date, dlt, rule.Start, rule.End, TimeSpan.Zero, false) };
            }
            string std = rule.StdName.Length > 0 ? rule.StdName : id;
            string dltName = rule.HasDst && rule.DstName.Length > 0 ? rule.DstName : std;
            zone = new TimeZoneInfo(id, baseOffset, FormatDisplayName(baseOffset, id), std, dltName, rules, false, false);
            return true;
        }

        static bool TryParsePosixTz(string s, out PosixTzRule rule)
        {
            rule = default;
            rule.StdName = string.Empty;
            rule.DstName = string.Empty;
            int pos = 0;
            if (!ReadTzName(s, ref pos, out string stdName)) return false;
            if (!ReadTzOffset(s, ref pos, out int stdSec)) return false;
            // POSIX TZ offsets have inverted sign: "CST6" means UTC-6 (-21600s).
            rule.StdName = stdName;
            rule.StdOffsetSeconds = -stdSec;

            if (pos >= s.Length) return true;
            if (s[pos] == ',') return true;

            if (!ReadTzName(s, ref pos, out string dstName)) return false;
            rule.HasDst = true;
            rule.DstName = dstName;
            if (pos < s.Length && s[pos] != ',')
            {
                if (!ReadTzOffset(s, ref pos, out int dstSec)) return false;
                rule.DstOffsetSeconds = -dstSec;
            }
            else
            {
                rule.DstOffsetSeconds = rule.StdOffsetSeconds + 3600;
            }

            if (pos < s.Length && s[pos] == ',')
            {
                pos++;
                if (ReadTzTransition(s, ref pos, out TransitionTime start)
                    && pos < s.Length && s[pos] == ',')
                {
                    pos++;
                    if (ReadTzTransition(s, ref pos, out TransitionTime end))
                    {
                        rule.HasTransitions = true;
                        rule.Start = start;
                        rule.End = end;
                    }
                }
            }
            return true;
        }

        static bool ReadTzName(string s, ref int pos, out string name)
        {
            name = string.Empty;
            if (pos >= s.Length) return false;
            if (s[pos] == '<')
            {
                pos++;
                int start = pos;
                while (pos < s.Length && s[pos] != '>') pos++;
                if (pos >= s.Length || pos == start) return false;
                name = s.Substring(start, pos - start);
                pos++;
                return true;
            }
            int s0 = pos;
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == '+' || c == '-' || c == ',' || (c >= '0' && c <= '9')) break;
                pos++;
            }
            if (pos == s0) return false;
            name = s.Substring(s0, pos - s0);
            return true;
        }

        static bool ReadTzOffset(string s, ref int pos, out int seconds)
        {
            seconds = 0;
            if (pos >= s.Length) return false;
            int sign = 1;
            if (s[pos] == '+') pos++;
            else if (s[pos] == '-') { sign = -1; pos++; }
            if (!ReadInt(s, ref pos, out int h)) return false;
            int m = 0, sec = 0;
            if (pos < s.Length && s[pos] == ':')
            {
                pos++;
                if (!ReadInt(s, ref pos, out m)) return false;
                if (pos < s.Length && s[pos] == ':')
                {
                    pos++;
                    if (!ReadInt(s, ref pos, out sec)) return false;
                }
            }
            seconds = sign * (h * 3600 + m * 60 + sec);
            return true;
        }

        static bool ReadTzTransition(string s, ref int pos, out TransitionTime tt)
        {
            tt = default;
            if (pos >= s.Length || s[pos] != 'M') return false;
            pos++;
            if (!ReadInt(s, ref pos, out int month) || month < 1 || month > 12) return false;
            if (pos >= s.Length || s[pos] != '.') return false;
            pos++;
            if (!ReadInt(s, ref pos, out int week) || week < 1 || week > 5) return false;
            if (pos >= s.Length || s[pos] != '.') return false;
            pos++;
            if (!ReadInt(s, ref pos, out int dow) || dow < 0 || dow > 6) return false;

            int hour = 2, minute = 0, second = 0;
            if (pos < s.Length && s[pos] == '/')
            {
                pos++;
                bool neg = false;
                if (pos < s.Length && s[pos] == '-') { neg = true; pos++; }
                else if (pos < s.Length && s[pos] == '+') pos++;
                if (!ReadInt(s, ref pos, out hour)) return false;
                if (pos < s.Length && s[pos] == ':')
                {
                    pos++;
                    if (!ReadInt(s, ref pos, out minute)) return false;
                    if (pos < s.Length && s[pos] == ':')
                    {
                        pos++;
                        if (!ReadInt(s, ref pos, out second)) return false;
                    }
                }
                if (neg || hour < 0) { hour = 0; minute = 0; second = 0; }
                else if (hour >= 24) { hour = 23; minute = 59; second = 59; }
            }
            var tod = new DateTime(1, 1, 1, hour, minute, second);
            tt = TransitionTime.CreateFloatingDateRule(tod, month, week, (DayOfWeek)dow);
            return true;
        }

        static bool ReadInt(string s, ref int pos, out int value)
        {
            value = 0;
            int start = pos;
            while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9')
            {
                value = value * 10 + (s[pos] - '0');
                pos++;
            }
            return pos > start;
        }
    }
}

#endif
