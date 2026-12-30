/* Integers, sorting and searching, pseudo-random numbers (C17 7.22).
   Defines: atoi atol atoll strtol strtoll strtoul strtoull rand srand bsearch qsort abs labs llabs div ldiv lldiv
   imaxabs imaxdiv strtoimax strtoumax. */
#include <stdlib.h>
#include <limits.h>
#include <ctype.h>
#include <errno.h>
#include <inttypes.h>

/* A number's magnitude and sign; over says that it does not fit. */
static unsigned long long number(const char *text, char **end, int base, int *negative, int *over)
{
    const char *at = text;
    unsigned long long value = 0;
    int digits = 0;
    *negative = *over = 0;
    while (isspace((unsigned char)*at)) at++;
    if (*at == '+' || *at == '-') *negative = *at++ == '-';
    if ((base == 0 || base == 16) && *at == '0' && (at[1] == 'x' || at[1] == 'X') && isxdigit((unsigned char)at[2])) { at += 2; base = 16; }
    else if (base == 0) base = *at == '0' ? 8 : 10;
    for (;; at++, digits++)
    {
        int c = (unsigned char)*at, digit = isdigit(c) ? c - '0' : isalpha(c) ? tolower(c) - 'a' + 10 : 99;
        if (digit >= base) break;
        if (value > (ULLONG_MAX - (unsigned)digit) / (unsigned)base) *over = 1;
        else value = value * (unsigned)base + (unsigned)digit;
    }
    if (end) *end = (char *)(digits ? at : text);
    return value;
}

static long long limited(const char *text, char **end, int base, long long least, long long most)
{
    int negative, over;
    unsigned long long value = number(text, end, base, &negative, &over), limit = negative ? 0 - (unsigned long long)least : (unsigned long long)most;
    if (over || value > limit) { errno = ERANGE; return negative ? least : most; }
    return negative ? (long long)(0 - value) : (long long)value;
}

static unsigned long long limited_unsigned(const char *text, char **end, int base, unsigned long long most)
{
    int negative, over;
    unsigned long long value = number(text, end, base, &negative, &over);
    if (over || value > most) { errno = ERANGE; return most; }
    return negative ? 0 - value : value;
}

long strtol(const char *restrict text, char **restrict end, int base) { return (long)limited(text, end, base, LONG_MIN, LONG_MAX); }
long long strtoll(const char *restrict text, char **restrict end, int base) { return limited(text, end, base, LLONG_MIN, LLONG_MAX); }
unsigned long strtoul(const char *restrict text, char **restrict end, int base) { return (unsigned long)limited_unsigned(text, end, base, ULONG_MAX); }
unsigned long long strtoull(const char *restrict text, char **restrict end, int base) { return limited_unsigned(text, end, base, ULLONG_MAX); }
int atoi(const char *text) { return (int)strtol(text, NULL, 10); }
long atol(const char *text) { return strtol(text, NULL, 10); }
long long atoll(const char *text) { return strtoll(text, NULL, 10); }

int abs(int value) { return value < 0 ? -value : value; }
long labs(long value) { return value < 0 ? -value : value; }
long long llabs(long long value) { return value < 0 ? -value : value; }
div_t div(int numerator, int denominator) { return (div_t){ numerator / denominator, numerator % denominator }; }
ldiv_t ldiv(long numerator, long denominator) { return (ldiv_t){ numerator / denominator, numerator % denominator }; }
lldiv_t lldiv(long long numerator, long long denominator) { return (lldiv_t){ numerator / denominator, numerator % denominator }; }

intmax_t imaxabs(intmax_t value) { return llabs(value); }
imaxdiv_t imaxdiv(intmax_t numerator, intmax_t denominator) { return (imaxdiv_t){ numerator / denominator, numerator % denominator }; }
intmax_t strtoimax(const char *restrict text, char **restrict end, int base) { return strtoll(text, end, base); }
uintmax_t strtoumax(const char *restrict text, char **restrict end, int base) { return strtoull(text, end, base); }

/* Steele, Lea and Flood's SplitMix64: a counter and a mixing of its bits. */
static unsigned long long state = 1;

void srand(unsigned int seed) { state = seed; }

int rand(void)
{
    unsigned long long z = state += 0x9E3779B97F4A7C15;
    z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9;
    z = (z ^ z >> 27) * 0x94D049BB133111EB;
    return (int)((z ^ z >> 31) >> 33);
}

void *bsearch(const void *key, const void *base, size_t count, size_t size, int (*compare)(const void *, const void *))
{
    const char *from = base;
    while (count > 0)
    {
        const char *middle = from + count / 2 * size;
        int order = compare(key, middle);
        if (order == 0) return (void *)middle;
        if (order > 0) { from = middle + size; count -= count / 2 + 1; }
        else count /= 2;
    }
    return NULL;
}

static void swap(char *a, char *b, size_t size)
{
    while (size--) { char t = *a; *a++ = *b; *b++ = t; }
}

/* A heap sort: never worse than n log n, and without memory or recursion. */
void qsort(void *base, size_t count, size_t size, int (*compare)(const void *, const void *))
{
    char *a = base;
    size_t root = count / 2, end = count;
    while (end > 1)
    {
        if (root > 0) root--;
        else swap(a, a + --end * size, size);
        for (size_t at = root, child; (child = at * 2 + 1) < end; at = child)
        {
            if (child + 1 < end && compare(a + child * size, a + (child + 1) * size) < 0) child++;
            if (compare(a + at * size, a + child * size) >= 0) break;
            swap(a + at * size, a + child * size, size);
        }
    }
}
