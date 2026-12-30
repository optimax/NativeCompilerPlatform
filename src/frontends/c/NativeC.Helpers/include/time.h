#ifndef _NC_TIME_H
#define _NC_TIME_H

/* C17 7.27, dates and times. time_t counts seconds from 1970, UTC, in 64 bits. */
#include <stddef.h>

typedef long long time_t;
typedef long long clock_t;
struct timespec { time_t tv_sec; long tv_nsec; };
struct tm { int tm_sec, tm_min, tm_hour, tm_mday, tm_mon, tm_year, tm_wday, tm_yday, tm_isdst; };

#define CLOCKS_PER_SEC ((clock_t)1000000)
#define TIME_UTC 1

clock_t clock(void);
double difftime(time_t end, time_t start);
time_t mktime(struct tm *t);
time_t time(time_t *kept);
int timespec_get(struct timespec *to, int base);
char *asctime(const struct tm *t);
char *ctime(const time_t *time);
struct tm *gmtime(const time_t *time);
struct tm *localtime(const time_t *time);
size_t strftime(char *restrict to, size_t size, const char *restrict format, const struct tm *restrict t);

#endif
