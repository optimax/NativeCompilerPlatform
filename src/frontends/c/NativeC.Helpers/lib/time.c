/* Dates and times (C17 7.27). Days are counted by the proleptic Gregorian calendar, in 64 bits.
   Defines: time clock difftime mktime gmtime localtime asctime ctime strftime timespec_get __nc_zone. */
#include <time.h>
#include <stdio.h>
#include <string.h>
#include <errno.h>
#include <limits.h>

struct systemtime { unsigned short year, month, weekday, day, hour, minute, second, millisecond; };
struct zone { int bias; wchar_t standard[32]; struct systemtime to_standard; int standard_bias; wchar_t daylight[32]; struct systemtime to_daylight; int daylight_bias; };

[[nc::import("kernel32")]] void GetSystemTimePreciseAsFileTime(unsigned long long *time);
[[nc::import("kernel32")]] int GetProcessTimes(void *process, unsigned long long *created, unsigned long long *exited, unsigned long long *kernel, unsigned long long *user);
[[nc::import("kernel32")]] void *GetCurrentProcess(void);
[[nc::import("kernel32")]] int SystemTimeToTzSpecificLocalTimeEx(const void *zone, const struct systemtime *utc, struct systemtime *local);
[[nc::import("kernel32")]] int GetTimeZoneInformationForYear(unsigned short year, void *dynamic, struct zone *zone);
[[nc::import("kernel32")]] int WideCharToMultiByte(unsigned int page, unsigned int flags, const wchar_t *wide, int count, char *narrow, int size, const char *fallback, int *used);

/* A FILETIME counts tenths of a microsecond from 1601. */
#define FROM_1601 116444736000000000

static long long now(void) { unsigned long long time; GetSystemTimePreciseAsFileTime(&time); return (long long)time - FROM_1601; }

time_t time(time_t *kept)
{
    time_t seconds = now() / 10000000;
    if (kept) *kept = seconds;
    return seconds;
}

int timespec_get(struct timespec *to, int base)
{
    if (base != TIME_UTC) return 0;
    long long time = now();
    to->tv_sec = time / 10000000;
    to->tv_nsec = (long)(time % 10000000 * 100);
    return base;
}

/* The processor's time the program took. */
clock_t clock(void)
{
    unsigned long long created, exited, kernel, user;
    return GetProcessTimes(GetCurrentProcess(), &created, &exited, &kernel, &user) ? (clock_t)((kernel + user) / (10000000 / CLOCKS_PER_SEC)) : (clock_t)-1;
}

double difftime(time_t end, time_t start) { return (double)(end - start); }

static long long floored(long long a, long long b) { return a / b - (a % b < 0); }

/* Days from 1970 of a year and a month from January, 0, which may be any number of months away: years are counted from
   March, so that a leap day is a year's last. */
static long long days(long long year, long long month)
{
    year += floored(month, 12);
    month -= floored(month, 12) * 12;
    if (month < 2) { year--; month += 12; }
    return year * 365 + floored(year, 4) - floored(year, 100) + floored(year, 400) + (153 * (month - 2) + 2) / 5 - 719468;
}

static struct tm *split(time_t time, struct tm *to)
{
    long long day = floored(time, 86400), second = time - day * 86400;
    long long year = 1970 + floored(day * 400, 146097);
    while (days(year, 0) > day) year--;
    while (days(year + 1, 0) <= day) year++;
    if (year - 1900 > INT_MAX || year - 1900 < INT_MIN) { errno = ERANGE; return NULL; }
    int month = 11;
    while (days(year, month) > day) month--;
    *to = (struct tm){ .tm_sec = (int)(second % 60), .tm_min = (int)(second / 60 % 60), .tm_hour = (int)(second / 3600), .tm_mday = (int)(day - days(year, month)) + 1,
        .tm_mon = month, .tm_year = (int)(year - 1900), .tm_wday = (int)((day % 7 + 11) % 7), .tm_yday = (int)(day - days(year, 0)) };
    return to;
}

static time_t joined(const struct tm *t)
{
    return (days(t->tm_year + 1900ll, t->tm_mon) + t->tm_mday - 1) * 86400 + t->tm_hour * 3600ll + t->tm_min * 60ll + t->tm_sec;
}

/* The system's local time at a moment: how far it is from UTC, in seconds. Beyond the years Windows knows, those of the nearest
   it does. */
static long long offset(time_t time, int *daylight)
{
    struct tm utc, local;
    struct systemtime from, to;
    if (!split(time, &utc)) return 0;
    int year = utc.tm_year + 1900;
    if (year < 1602) year = utc.tm_year % 4 ? 1602 : 1604;
    else if (year > 30000) year = utc.tm_year % 4 ? 29998 : 29996;
    from = (struct systemtime){ (unsigned short)year, (unsigned short)(utc.tm_mon + 1), 0, (unsigned short)utc.tm_mday, (unsigned short)utc.tm_hour, (unsigned short)utc.tm_min, (unsigned short)utc.tm_sec, 0 };
    if (!SystemTimeToTzSpecificLocalTimeEx(NULL, &from, &to)) return 0;
    utc.tm_year = year - 1900;
    local = (struct tm){ .tm_year = to.year - 1900, .tm_mon = to.month - 1, .tm_mday = to.day, .tm_hour = to.hour, .tm_min = to.minute, .tm_sec = to.second };
    long long apart = joined(&local) - joined(&utc);
    struct zone zone;
    if (daylight) *daylight = GetTimeZoneInformationForYear(to.year, NULL, &zone) && apart != -60ll * (zone.bias + zone.standard_bias);
    return apart;
}

static _Thread_local struct tm kept;

struct tm *gmtime(const time_t *time) { return split(*time, &kept); }

struct tm *localtime(const time_t *time)
{
    int daylight = 0;
    long long apart = offset(*time, &daylight);
    if (!split(*time + apart, &kept)) return NULL;
    kept.tm_isdst = daylight;
    return &kept;
}

time_t mktime(struct tm *t)
{
    time_t local = joined(t), time = local - offset(local, NULL);
    /* Near a change of the clock the first answer may be on its other side. */
    time = local - offset(time, NULL);
    int daylight;
    long long apart = offset(time, &daylight);
    if (t->tm_isdst < 0 || t->tm_isdst > 0 == daylight)
    {
        /* An hour there twice is the first of the two. */
        long long before = offset(time - 7200, NULL);
        if (t->tm_isdst < 0 && before > apart && offset(local - before, NULL) == before) time = local - before;
    }
    else
    {
        /* The other of an hour there twice where it is; else the clock is taken as set by the hour asked for. */
        long long before = offset(time - 7200, NULL), after = offset(time + 7200, NULL), other = before != apart ? before : after;
        time = other != apart ? local - other : time - (t->tm_isdst > 0 ? 3600 : -3600);
    }
    time_t whole = time;
    struct tm *made = localtime(&whole);
    if (!made) return -1;
    *t = *made;
    return time;
}

static const char days_of[][10] = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
static const char months_of[][10] = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

char *asctime(const struct tm *t)
{
    static _Thread_local char text[64];
    snprintf(text, sizeof text, "%.3s %.3s%3d %.2d:%.2d:%.2d %d\n", t->tm_wday < 0 || t->tm_wday > 6 ? "???" : days_of[t->tm_wday],
        t->tm_mon < 0 || t->tm_mon > 11 ? "???" : months_of[t->tm_mon], t->tm_mday, t->tm_hour, t->tm_min, t->tm_sec, 1900 + t->tm_year);
    return text;
}

char *ctime(const time_t *time) { struct tm *t = localtime(time); return t ? asctime(t) : NULL; }

/* The local zone's name in UTF-8, and its distance from UTC in minutes. */
int __nc_zone(const struct tm *t, char name[100])
{
    struct zone zone;
    int year = t->tm_year + 1900;
    name[0] = 0;
    if (!GetTimeZoneInformationForYear((unsigned short)(year < 1602 ? 1602 : year > 30000 ? 30000 : year), NULL, &zone)) return 0;
    WideCharToMultiByte(65001, 0, t->tm_isdst > 0 ? zone.daylight : zone.standard, -1, name, 100, NULL, NULL);
    return -(zone.bias + (t->tm_isdst > 0 ? zone.daylight_bias : zone.standard_bias));
}

/* ISO 8601's week, which starts on Monday and is the year's that has its Thursday. */
static int iso_week(const struct tm *t, long long *year)
{
    int thursday = t->tm_yday - (t->tm_wday + 6) % 7 + 3;
    *year = t->tm_year + 1900ll;
    if (thursday < 0) { --*year; thursday += (int)(days(*year + 1, 0) - days(*year, 0)); }
    else if (thursday >= days(*year + 1, 0) - days(*year, 0)) { thursday -= (int)(days(*year + 1, 0) - days(*year, 0)); ++*year; }
    return thursday / 7 + 1;
}

size_t strftime(char *restrict to, size_t size, const char *restrict format, const struct tm *restrict t)
{
    size_t used = 0;
    for (; *format; format++)
    {
        char part[128] = { *format, 0 };
        if (*format == '%')
        {
            long long year = t->tm_year + 1900ll, week_year;
            int hour = t->tm_hour % 12 ? t->tm_hour % 12 : 12, offset;
            char name[100];
            const char *whole = NULL;
            if (*++format == 'E' || *format == 'O') format++;
            switch (*format)
            {
            case 'a': snprintf(part, sizeof part, "%.3s", days_of[(unsigned)t->tm_wday % 7]); break;
            case 'A': strcpy(part, days_of[(unsigned)t->tm_wday % 7]); break;
            case 'b': case 'h': snprintf(part, sizeof part, "%.3s", months_of[(unsigned)t->tm_mon % 12]); break;
            case 'B': strcpy(part, months_of[(unsigned)t->tm_mon % 12]); break;
            case 'c': whole = "%a %b %e %H:%M:%S %Y"; break;
            case 'C': snprintf(part, sizeof part, "%02lld", floored(year, 100)); break;
            case 'd': snprintf(part, sizeof part, "%02d", t->tm_mday); break;
            case 'D': case 'x': whole = "%m/%d/%y"; break;
            case 'e': snprintf(part, sizeof part, "%2d", t->tm_mday); break;
            case 'F': whole = "%Y-%m-%d"; break;
            case 'g': iso_week(t, &week_year); snprintf(part, sizeof part, "%02lld", (week_year % 100 + 100) % 100); break;
            case 'G': iso_week(t, &week_year); snprintf(part, sizeof part, "%lld", week_year); break;
            case 'H': snprintf(part, sizeof part, "%02d", t->tm_hour); break;
            case 'I': snprintf(part, sizeof part, "%02d", hour); break;
            case 'j': snprintf(part, sizeof part, "%03d", t->tm_yday + 1); break;
            case 'm': snprintf(part, sizeof part, "%02d", t->tm_mon + 1); break;
            case 'M': snprintf(part, sizeof part, "%02d", t->tm_min); break;
            case 'n': strcpy(part, "\n"); break;
            case 'p': strcpy(part, t->tm_hour < 12 ? "AM" : "PM"); break;
            case 'r': whole = "%I:%M:%S %p"; break;
            case 'R': whole = "%H:%M"; break;
            case 'S': snprintf(part, sizeof part, "%02d", t->tm_sec); break;
            case 't': strcpy(part, "\t"); break;
            case 'T': case 'X': whole = "%H:%M:%S"; break;
            case 'u': snprintf(part, sizeof part, "%d", t->tm_wday ? t->tm_wday : 7); break;
            case 'U': snprintf(part, sizeof part, "%02d", (t->tm_yday + 7 - t->tm_wday) / 7); break;
            case 'V': snprintf(part, sizeof part, "%02d", iso_week(t, &week_year)); break;
            case 'w': snprintf(part, sizeof part, "%d", t->tm_wday); break;
            case 'W': snprintf(part, sizeof part, "%02d", (t->tm_yday + 7 - (t->tm_wday + 6) % 7) / 7); break;
            case 'y': snprintf(part, sizeof part, "%02lld", (year % 100 + 100) % 100); break;
            case 'Y': snprintf(part, sizeof part, "%lld", year); break;
            case 'z': part[0] = 0; if (t->tm_isdst >= 0) { offset = __nc_zone(t, name); snprintf(part, sizeof part, "%c%02d%02d", offset < 0 ? '-' : '+', (offset < 0 ? -offset : offset) / 60, (offset < 0 ? -offset : offset) % 60); } break;
            case 'Z': part[0] = 0; if (t->tm_isdst >= 0) __nc_zone(t, part); break;
            case '%': break;
            case 0: format--; break;
            default: part[1] = *format; part[2] = 0; break;
            }
            if (whole && !strftime(part, sizeof part, whole, t)) return 0;
        }
        size_t length = strlen(part);
        if (length >= size - used || used >= size) return 0;
        memcpy(to + used, part, length);
        used += length;
    }
    if (used >= size) return 0;
    to[used] = 0;
    return used;
}
