/* time.h, its calendar against Python's. */
#include <time.h>
#include <stdio.h>
#include <string.h>
#include "calendar.h"
#include "check.h"

int main(void)
{
    char text[300];
    int wrong = 0;
    for (size_t i = 0; i < sizeof moments / sizeof *moments; i++)
    {
        time_t moment = moments[i].time;
        if (!strftime(text, sizeof text, FORMAT, gmtime(&moment)) || strcmp(text, moments[i].text)) { printf("%lld: %s\n     not %s\n", moments[i].time, text, moments[i].text); wrong++; }
        /* Local time there and back, whatever the machine's zone is. */
        struct tm local = *localtime(&moment);
        if (mktime(&local) != moment) { printf("%lld comes back as %lld\n", moments[i].time, mktime(&local)); wrong++; }
    }
    CHECK(!wrong);
    /* Every hour of two years, over each change of the clock. */
    for (time_t t = 1767225600; t < 1767225600 + 2 * 366 * 86400ll; t += 3600)
    {
        struct tm local = *localtime(&t);
        CHECK(mktime(&local) == t);
    }
    /* Fields out of range are carried. */
    struct tm t = { .tm_year = 124, .tm_mon = 13, .tm_mday = 31, .tm_hour = -1, .tm_min = 125, .tm_isdst = -1 };
    CHECK(mktime(&t) != -1 && t.tm_year == 125 && t.tm_mon == 2 && t.tm_mday == 3 && t.tm_hour == 1 && t.tm_min == 5 && t.tm_wday == 1 && t.tm_yday == 61);
    time_t zero = 0;
    CHECK(!strcmp(asctime(gmtime(&zero)), "Thu Jan  1 00:00:00 1970\n") && strlen(ctime(&zero)) == 25);
    CHECK(strftime(text, 5, "%Y", gmtime(&zero)) == 4 && !strftime(text, 4, "%Y", gmtime(&zero)) && strftime(text, sizeof text, "[%%%n%t]", gmtime(&zero)) == 5 && !strcmp(text, "[%\n\t]"));
    struct timespec precise;
    CHECK(timespec_get(&precise, TIME_UTC) == TIME_UTC && precise.tv_nsec >= 0 && precise.tv_nsec < 1000000000 && time(NULL) - precise.tv_sec <= 1);
    CHECK(time(&zero) == zero && zero > 1767225600 && difftime(zero, zero - 5) == 5 && clock() >= 0);
    CHECK(strftime(text, sizeof text, "%z", localtime(&zero)) == 5 && (text[0] == '+' || text[0] == '-') && strftime(text, sizeof text, "%Z", localtime(&zero)) > 0);
    return 0;
}
