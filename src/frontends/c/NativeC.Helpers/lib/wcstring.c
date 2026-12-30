/* Wide strings and numbers (C17 7.29.4, 7.29.5).
   Defines: wcslen wcscpy wcsncpy wcscat wcsncat wcscmp wcscoll wcsncmp wcsxfrm wcschr wcsrchr wcsspn wcscspn
   wcspbrk wcsstr wcstok wmemcpy wmemmove wmemset wmemcmp wmemchr wcstod wcstof wcstold wcstol wcstoll
   wcstoul wcstoull wcsftime wcstoimax wcstoumax. */
#include <wchar.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <inttypes.h>

wchar_t *wmemcpy(wchar_t *restrict to, const wchar_t *restrict from, size_t count) { return memcpy(to, from, count * sizeof *to); }
wchar_t *wmemmove(wchar_t *to, const wchar_t *from, size_t count) { return memmove(to, from, count * sizeof *to); }
wchar_t *wmemset(wchar_t *to, wchar_t value, size_t count) { for (size_t i = 0; i < count; i++) to[i] = value; return to; }
int wmemcmp(const wchar_t *a, const wchar_t *b, size_t count) { for (; count--; a++, b++) if (*a != *b) return *a < *b ? -1 : 1; return 0; }
wchar_t *wmemchr(const wchar_t *in, wchar_t value, size_t count) { for (; count--; in++) if (*in == value) return (wchar_t *)in; return NULL; }
size_t wcslen(const wchar_t *text) { size_t length = 0; while (text[length]) length++; return length; }
wchar_t *wcscpy(wchar_t *restrict to, const wchar_t *restrict from) { return wmemcpy(to, from, wcslen(from) + 1); }

wchar_t *wcsncpy(wchar_t *restrict to, const wchar_t *restrict from, size_t count)
{
    size_t i = 0;
    for (; i < count && from[i]; i++) to[i] = from[i];
    for (; i < count; i++) to[i] = 0;
    return to;
}

wchar_t *wcscat(wchar_t *restrict to, const wchar_t *restrict from) { wcscpy(to + wcslen(to), from); return to; }

wchar_t *wcsncat(wchar_t *restrict to, const wchar_t *restrict from, size_t count)
{
    wchar_t *t = to + wcslen(to);
    while (count-- && *from) *t++ = *from++;
    *t = 0;
    return to;
}

int wcsncmp(const wchar_t *a, const wchar_t *b, size_t count)
{
    for (; count--; a++, b++)
    {
        if (*a != *b) return *a < *b ? -1 : 1;
        if (!*a) break;
    }
    return 0;
}

int wcscmp(const wchar_t *a, const wchar_t *b) { return wcsncmp(a, b, (size_t)-1); }
int wcscoll(const wchar_t *a, const wchar_t *b) { return wcscmp(a, b); }

size_t wcsxfrm(wchar_t *restrict to, const wchar_t *restrict from, size_t count)
{
    size_t length = wcslen(from);
    if (count > length) wcscpy(to, from);
    return length;
}

wchar_t *wcschr(const wchar_t *in, wchar_t value) { return wmemchr(in, value, wcslen(in) + 1); }

wchar_t *wcsrchr(const wchar_t *in, wchar_t value)
{
    for (size_t i = wcslen(in) + 1; i-- > 0; ) if (in[i] == value) return (wchar_t *)in + i;
    return NULL;
}

size_t wcsspn(const wchar_t *in, const wchar_t *accept) { size_t length = 0; while (in[length] && wcschr(accept, in[length])) length++; return length; }
size_t wcscspn(const wchar_t *in, const wchar_t *reject) { size_t length = 0; while (in[length] && !wcschr(reject, in[length])) length++; return length; }
wchar_t *wcspbrk(const wchar_t *in, const wchar_t *accept) { in += wcscspn(in, accept); return *in ? (wchar_t *)in : NULL; }

wchar_t *wcsstr(const wchar_t *in, const wchar_t *what)
{
    size_t length = wcslen(what);
    for (;; in++)
    {
        if (!wcsncmp(in, what, length)) return (wchar_t *)in;
        if (!*in) return NULL;
    }
}

wchar_t *wcstok(wchar_t *restrict in, const wchar_t *restrict separators, wchar_t **restrict next)
{
    if (!in) in = *next;
    if (!in) return NULL;
    in += wcsspn(in, separators);
    if (!*in) return *next = NULL;
    wchar_t *end = in + wcscspn(in, separators);
    if (*end) { *end = 0; *next = end + 1; }
    else *next = NULL;
    return in;
}

/* A number's text is ASCII: what is not ends it, and the narrow functions read the rest. */
static char *number(const wchar_t *text, char some[128])
{
    size_t length = 0;
    while (text[length] > 0 && text[length] < 128) length++;
    char *copy = length < 128 ? some : malloc(length + 1);
    if (!copy) return some[0] = 0, some;
    for (size_t i = 0; i < length; i++) copy[i] = (char)text[i];
    copy[length] = 0;
    return copy;
}

#define NUMBER(type, name, call) type name { char some[128], *copy = number(text, some), *stop; type value = call; if (end) *end = (wchar_t *)text + (stop - copy); if (copy != some) free(copy); return value; }
NUMBER(double, wcstod(const wchar_t *restrict text, wchar_t **restrict end), strtod(copy, &stop))
NUMBER(float, wcstof(const wchar_t *restrict text, wchar_t **restrict end), strtof(copy, &stop))
NUMBER(long double, wcstold(const wchar_t *restrict text, wchar_t **restrict end), strtold(copy, &stop))
NUMBER(long, wcstol(const wchar_t *restrict text, wchar_t **restrict end, int base), strtol(copy, &stop, base))
NUMBER(long long, wcstoll(const wchar_t *restrict text, wchar_t **restrict end, int base), strtoll(copy, &stop, base))
NUMBER(unsigned long, wcstoul(const wchar_t *restrict text, wchar_t **restrict end, int base), strtoul(copy, &stop, base))
NUMBER(unsigned long long, wcstoull(const wchar_t *restrict text, wchar_t **restrict end, int base), strtoull(copy, &stop, base))
intmax_t wcstoimax(const wchar_t *restrict text, wchar_t **restrict end, int base) { return wcstoll(text, end, base); }
uintmax_t wcstoumax(const wchar_t *restrict text, wchar_t **restrict end, int base) { return wcstoull(text, end, base); }

char *__nc_narrow(const wchar_t *text);
wchar_t *__nc_wide(const char *text, size_t *length);

size_t wcsftime(wchar_t *restrict to, size_t size, const wchar_t *restrict format, const struct tm *restrict t)
{
    size_t length = 0, room = size * 4 + 1;
    char *narrow = __nc_narrow(format), *made = narrow ? malloc(room) : NULL;
    wchar_t *wide = made && strftime(made, room, narrow, t) ? __nc_wide(made, &length) : NULL;
    if (!wide || length >= size) length = 0;
    else wmemcpy(to, wide, length + 1);
    free(narrow);
    free(made);
    free(wide);
    return length;
}
