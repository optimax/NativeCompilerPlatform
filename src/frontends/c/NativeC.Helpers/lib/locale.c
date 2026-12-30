/* The "C" locale (C17 7.11).
   Defines: setlocale localeconv. */
#include <locale.h>
#include <limits.h>
#include <string.h>

char *setlocale(int category, const char *locale)
{
    if (category < LC_ALL || category > LC_TIME) return NULL;
    return !locale || !*locale || !strcmp(locale, "C") || !strcmp(locale, "POSIX") ? "C" : NULL;
}

struct lconv *localeconv(void)
{
    static struct lconv c = { ".", "", "", "", "", "", "", "", "", CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, "",
        CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX, CHAR_MAX };
    return &c;
}
