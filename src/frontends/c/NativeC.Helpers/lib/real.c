/* Real numbers and their decimal digits, exact both ways, by integers as long as they need.
   Defines: __nc_digits strtod strtof strtold atof. */
#include <stdlib.h>
#include <string.h>
#include <ctype.h>
#include <errno.h>

/* An unsigned integer of 32-bit words, the lowest first. The longest needed is a dividend of 800 digits moved up beside a
   divisor of 10 to the 1,200th, below 8,000 bits. */
#define WORDS 280
typedef struct { int count; unsigned int word[WORDS]; } Big;

static void times(Big *n, unsigned int factor, unsigned int plus)
{
    unsigned long long carry = plus;
    for (int i = 0; i < n->count; i++) { carry += (unsigned long long)n->word[i] * factor; n->word[i] = (unsigned int)carry; carry >>= 32; }
    if (carry) n->word[n->count++] = (unsigned int)carry;
}

static void times_power(Big *n, unsigned int base, int power)
{
    /* 5 to the 13th and 10 to the 9th are the greatest powers in 32 bits. */
    unsigned int most = base == 5 ? 1220703125u : 1000000000u, rest = 1;
    int step = base == 5 ? 13 : 9;
    for (; power >= step; power -= step) times(n, most, 0);
    while (power--) rest *= base;
    times(n, rest, 0);
}

static void up(Big *n, int bits)
{
    int words = bits / 32, shift = bits % 32;
    if (!n->count || !bits) return;
    n->word[n->count] = 0;
    for (int i = n->count; i >= 0; i--) n->word[i + words] = n->word[i] << shift | (shift && i ? n->word[i - 1] >> (32 - shift) : 0);
    for (int i = 0; i < words; i++) n->word[i] = 0;
    n->count += words + 1;
    while (n->count && !n->word[n->count - 1]) n->count--;
}

static int bit_length(const Big *n)
{
    int bits = n->count * 32;
    if (!bits) return 0;
    for (unsigned int top = n->word[n->count - 1]; !(top >> 31); top <<= 1) bits--;
    return bits;
}

static int order(const Big *a, const Big *b)
{
    if (a->count != b->count) return a->count < b->count ? -1 : 1;
    for (int i = a->count - 1; i >= 0; i--) if (a->word[i] != b->word[i]) return a->word[i] < b->word[i] ? -1 : 1;
    return 0;
}

static void subtract(Big *a, const Big *b)
{
    long long borrow = 0;
    for (int i = 0; i < a->count; i++)
    {
        borrow += (long long)a->word[i] - (i < b->count ? b->word[i] : 0);
        a->word[i] = (unsigned int)borrow;
        borrow >>= 32;
    }
    while (a->count && !a->word[a->count - 1]) a->count--;
}

static unsigned long long bits_of(double value) { union { double real; unsigned long long bits; } u = { value }; return u.bits; }

/* All the decimal digits of a finite number that is not 0, without zeros at either end, and where its point is: the number is
   0.DIGITS times 10 to the power given back. The longest has 767. */
int __nc_digits(double value, char digits[800], int *count)
{
    unsigned long long bits = bits_of(value) & 0x7FFFFFFFFFFFFFFF;
    int exponent = (int)(bits >> 52);
    unsigned long long mantissa = bits & 0xFFFFFFFFFFFFF;
    if (exponent) mantissa |= 1ull << 52;
    else exponent = 1;
    exponent -= 1075;
    while (!(mantissa & 1)) { mantissa >>= 1; exponent++; }
    Big n;
    n.count = mantissa >> 32 ? 2 : 1;
    n.word[0] = (unsigned int)mantissa;
    n.word[1] = (unsigned int)(mantissa >> 32);
    /* m / 2^k is m * 5^k / 10^k. */
    if (exponent > 0) up(&n, exponent);
    else times_power(&n, 5, -exponent);
    int at = 800;
    while (n.count)
    {
        unsigned long long rest = 0;
        for (int i = n.count - 1; i >= 0; i--) { rest = rest << 32 | n.word[i]; n.word[i] = (unsigned int)(rest / 1000000000); rest %= 1000000000; }
        while (n.count && !n.word[n.count - 1]) n.count--;
        for (int i = 0; i < 9 && (n.count || rest); i++) { digits[--at] = (char)('0' + rest % 10); rest /= 10; }
    }
    int length = 800 - at, point = length + (exponent < 0 ? exponent : 0);
    memmove(digits, digits + at, (size_t)length);
    while (length > 1 && digits[length - 1] == '0') length--;
    *count = length;
    return point;
}

/* numerator / denominator, rounded once, half to even, to a number of the bits given, whose least exponent is least. */
static double ratio(Big *numerator, Big *denominator, int bits, int least, int most, int *range)
{
    /* The quotient is brought between 2^62 and 2^64 and its 64 bits taken one by one; what is left over only breaks ties. */
    int shift = 63 - (bit_length(numerator) - bit_length(denominator));
    if (shift > 0) up(numerator, shift);
    else up(denominator, -shift);
    unsigned long long quotient = 0;
    int exponent = -shift;
    up(denominator, 63);
    for (int i = 0; i < 64; i++)
    {
        quotient <<= 1;
        if (order(numerator, denominator) >= 0) { subtract(numerator, denominator); quotient |= 1; }
        times(numerator, 2, 0);
    }
    int lost = numerator->count != 0;
    while (!(quotient >> 63)) { quotient <<= 1; exponent--; }
    int drop = 64 - bits;
    if (exponent + drop < least) drop = least - exponent;
    if (drop > 64) { *range = 1; return 0; }
    unsigned long long kept = drop == 64 ? 0 : quotient >> drop, half = 1ull << (drop - 1), rest = drop == 64 ? quotient : quotient & ((half << 1) - 1);
    if (rest > half || rest == half && (lost || kept & 1)) kept++;
    exponent += drop;
    if (kept >> bits) { kept >>= 1; exponent++; }
    if (exponent + bits > most) { *range = 1; union { unsigned long long bits; double real; } infinity = { 0x7FF0000000000000 }; return infinity.real; }
    if (!(kept >> (bits - 1)) && (rest || lost)) *range = 1;
    if (!kept) return 0;
    /* kept has 53 bits at most: a double's own, put together. */
    while (kept < 1ull << 52 && exponent > -1074) { kept <<= 1; exponent--; }
    union { unsigned long long bits; double real; } made = { kept < 1ull << 52 ? kept : (unsigned long long)(exponent + 1075) << 52 | kept & 0xFFFFFFFFFFFFF };
    return made.real;
}

static int starts(const char *text, const char *word)
{
    int i = 0;
    for (; word[i]; i++) if (tolower((unsigned char)text[i]) != word[i]) return 0;
    return i;
}

static double real(const char *text, char **end, int bits, int least, int most)
{
    const char *at = text;
    int negative = 0, any = 0, range = 0, point = 0, seen = 0, taken = 0, length;
    double value = 0;
    while (isspace((unsigned char)*at)) at++;
    if (*at == '+' || *at == '-') negative = *at++ == '-';
    if ((length = starts(at, "infinity")) || (length = starts(at, "inf")) || (length = starts(at, "nan")))
    {
        union { unsigned long long bits; double real; } special = { length == 3 && tolower((unsigned char)*at) == 'n' ? 0x7FF8000000000000 : 0x7FF0000000000000 };
        if (end) *end = (char *)at + length;
        return negative ? -special.real : special.real;
    }
    int hex = *at == '0' && (at[1] == 'x' || at[1] == 'X') && (isxdigit((unsigned char)at[2]) || at[2] == '.' && isxdigit((unsigned char)at[3]));
    if (hex) at += 2;
    static _Thread_local Big n, d;
    n.count = 0;
    d.count = 1;
    d.word[0] = 1;
    /* 800 digits decide; of those after them only whether one is not 0. */
    for (;; at++)
    {
        int c = (unsigned char)*at;
        if (c == '.' && !seen) { seen = 1; continue; }
        if (!(hex ? isxdigit(c) : isdigit(c))) break;
        any = 1;
        int digit = isdigit(c) ? c - '0' : tolower(c) - 'a' + 10;
        if (taken < 800)
        {
            if (n.count || digit) { if (n.count) times(&n, hex ? 16 : 10, (unsigned)digit); else { n.count = 1; n.word[0] = (unsigned)digit; } taken++; }
            if (seen) point--;
        }
        else
        {
            if (digit) n.word[0] |= 1;
            if (!seen) point++;
        }
    }
    if (!any) { if (end) *end = (char *)text; return 0; }
    int power = 0;
    if (hex ? *at == 'p' || *at == 'P' : *at == 'e' || *at == 'E')
    {
        const char *e = at + 1;
        int minus = 0;
        if (*e == '+' || *e == '-') minus = *e++ == '-';
        if (isdigit((unsigned char)*e))
        {
            for (; isdigit((unsigned char)*e); e++) if (power < 100000) power = power * 10 + (*e - '0');
            if (minus) power = -power;
            at = e;
        }
    }
    if (end) *end = (char *)at;
    if (n.count)
    {
        /* The number is n times 2 or 10 to the power, between 10 to size - 1 and to size where it is decimal. */
        long long scale = hex ? 4ll * point + power : (long long)point + power, size = scale + taken;
        if (hex ? scale + bit_length(&n) > 1100 : size > 400) { range = 1; union { unsigned long long bits; double real; } infinity = { 0x7FF0000000000000 }; value = infinity.real; }
        else if (hex ? scale + bit_length(&n) < -1200 : size < -400) range = 1;
        else
        {
            if (hex) up(scale > 0 ? &n : &d, (int)(scale > 0 ? scale : -scale));
            else times_power(scale > 0 ? &n : &d, 10, (int)(scale > 0 ? scale : -scale));
            value = ratio(&n, &d, bits, least, most, &range);
        }
    }
    if (range) errno = ERANGE;
    return negative ? -value : value;
}

double strtod(const char *restrict text, char **restrict end) { return real(text, end, 53, -1074, 1024); }
float strtof(const char *restrict text, char **restrict end) { return (float)real(text, end, 24, -149, 128); }
long double strtold(const char *restrict text, char **restrict end) { return strtod(text, end); }
double atof(const char *text) { return strtod(text, NULL); }
