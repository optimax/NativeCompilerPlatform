// Local time (TO-DO "M6: Binder: DateTime Members"): DateTime's and DateTimeOffset's local times, which since TO-DO "Native
// C#: TimeZoneInfo" are TimeZoneInfo.Local's as .NET's are: a UTC time's offset by GetUtcOffsetFromUtc (the local time
// marked where it is the repeated hour's daylight one, so that it converts back), a clock time's by Local's GetUtcOffset
// and IsDaylightSavingTime (an invalid one not refused), ToUniversalTime by ConvertTimeToUtc, and DateTime.Now's offset by
// .NET's fast path, the current year's rule. The stand-in NativeDateTime is DateTime natively, one ulong of ticks and kind
// on both sides, which TimeZoneInfo takes and gives.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Runtime.CompilerServices;
    static class TimeZones
    {
        static DateTime Of(NativeDateTime d) => Unsafe.As<NativeDateTime, DateTime>(ref d);

        static NativeDateTime Of(DateTime d) => Unsafe.As<DateTime, NativeDateTime>(ref d);

        /// <summary>The local offset of a UTC time, whether it is in daylight saving time, and whether its local time is the repeated hour.</summary>
        internal static long OffsetFromUtc(long utcTicks, out bool isDaylight, out bool isAmbiguous) =>
            TimeZoneInfo.GetLocalUtcOffsetFromUtc(Of(new NativeDateTime(utcTicks, DateTimeKind.Utc)), out isDaylight, out isAmbiguous).Ticks;

        /// <summary>The UTC offset of a date as .NET's TimeZoneInfo.GetLocalUtcOffset gives it: of the UTC time for Utc, else of the local time.</summary>
        internal static long LocalOffset(NativeDateTime d) => TimeZoneInfo.GetLocalUtcOffset(Of(d)).Ticks;

        internal static bool IsDaylightSavingTime(NativeDateTime d) => TimeZoneInfo.IsLocalDaylightSavingTime(Of(d));

        /// <summary>The local zone forgotten, read again when next asked for: .NET's TimeZoneInfo.ClearCachedData, which CultureInfo.ClearCachedData calls.</summary>
        internal static void ClearCachedData() => TimeZoneInfo.ClearCachedData();

        /// <summary>A UTC or Unspecified time as a Local one, the repeated hour marked; beyond the range, the range's end.</summary>
        internal static NativeDateTime ToLocal(NativeDateTime d)
        {
            long ticks = d.Ticks + OffsetFromUtc(d.Ticks, out _, out bool ambiguous);
            return LocalOf(ticks, ambiguous);
        }

        /// <summary>DateTime.Now: the clock's UTC time at the local offset now, by the current year's rule, as .NET's.</summary>
        internal static NativeDateTime Now(NativeDateTime utc)
        {
            long ticks = utc.Ticks + TimeZoneInfo.GetDateTimeNowUtcOffsetFromUtc(Of(utc), out bool ambiguous).Ticks;
            return LocalOf(ticks, ambiguous);
        }

        static NativeDateTime LocalOf(long ticks, bool ambiguous)
        {
            if ((ulong)ticks <= NativeDateTime.MaxTicks) return new NativeDateTime((ulong)ticks | (ambiguous ? NativeDateTime.KindLocalAmbiguousDst : NativeDateTime.KindLocal));
            return new NativeDateTime(ticks < 0 ? NativeDateTime.KindLocal : (ulong)NativeDateTime.MaxTicks | NativeDateTime.KindLocal);
        }

        /// <summary>A Local or Unspecified time as a UTC one, a time beyond the range the range's end; a UTC one as it is.</summary>
        internal static NativeDateTime ToUniversal(NativeDateTime d) => d.InternalKind == NativeDateTime.KindUtc ? d : Of(TimeZoneInfo.ConvertTimeToUtcNoThrow(Of(d)));
    }
}
