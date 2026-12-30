/* Integer and floating arithmetic, conversions and promotions. */
#include <limits.h>
#include <stdint.h>
#include <stddef.h>
#include "check.h"

static int seven(void) { return 7; }

int main(void)
{
    int a = seven(), b = -3;
    CHECK(a + b == 4 && a - b == 10 && a * b == -21 && a / b == -2 && a % b == 1);
    CHECK(-7 / 2 == -3 && -7 % 2 == -1 && b / 2 == -1);
    CHECK((a & 3) == 3 && (a | 8) == 15 && (a ^ 1) == 6 && ~a == -8);
    CHECK(a << 3 == 56 && b >> 1 == -2 && (unsigned)b >> 28 == 15);
    unsigned u = 1;
    CHECK(u - 2 > 0 && -1 > u);
    CHECK((unsigned char)300 == 44 && (signed char)200 == -56 && (short)70000 == 4464);
    unsigned char c = 255;
    c++;
    CHECK(c == 0);
    c = 200;
    CHECK(c + c == 400 && (c << 1) == 400);
    signed char s = -1;
    CHECK(s == -1 && (unsigned char)s == 255 && (unsigned)s == UINT_MAX);
    long long big = INT_MAX;
    big += 1;
    CHECK(big == 2147483648LL && (int)big == INT_MIN);
    unsigned long long m = ULLONG_MAX;
    CHECK(m / 10 == 1844674407370955161ULL && m % 10 == 5 && m * 2 == m - 1);
    CHECK(sizeof(1) == 4 && sizeof(1L) == sizeof(long) && sizeof(1LL) == 8 && sizeof 2147483648 == 8 && sizeof 0x80000000 == 4);
    CHECK(sizeof(char) == 1 && sizeof(short) == 2 && sizeof 'a' == 4 && sizeof(c + c) == 4 && sizeof(void *) == sizeof(size_t));
    double d = 7.5;
    float f = 0.1f;
    CHECK((int)d == 7 && (int)-d == -7 && d / 2 == 3.75 && (d > 7) == 1);
    CHECK(f != 0.1 && f == 0.1f && f + f == 0.2f);
    CHECK((float)16777217 == 16777216.0f && (double)ULLONG_MAX == 18446744073709551616.0);
    double huge = 1e300;
    huge *= 1e300;
    CHECK(huge > 1e308 && huge == huge);
    double nan = huge - huge;
    CHECK(nan != nan && !(nan == nan) && !(nan < 1) && !(nan >= 1));
    _Bool t = 0.5, z = 0;
    CHECK(t == 1 && z == 0 && !z && (_Bool)&t == 1 && sizeof t == 1);
    t += 5;
    CHECK(t == 1);
    a += 3.9;
    CHECK(a == 10);
    a <<= 2; a |= 1; a ^= 3; a %= 9;
    CHECK(a == 6);
    int i = 5;
    CHECK(i++ == 5 && i == 6 && ++i == 7 && i-- == 7 && --i == 5);
    CHECK((i = 3, i + 1) == 4 && (i == 3 ? 10 : 20) == 10);
    CHECK(INT64_C(1) << 40 == 1099511627776);
    int64_t shifted = 1;
    int by = 40;
    CHECK(shifted << by == 1099511627776 && UINT64_MAX >> (by + 23) == 1);
    return 0;
}
