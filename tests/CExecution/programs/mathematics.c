/* math.h: the platform's math library to the last bit, the functions beside it within a few units in the last place, and the
   rounding, splitting and comparing ones at their edges. */
#include <math.h>
#include <stdio.h>
#include <string.h>
#include <float.h>
#include "mathematics.h"
#include "check.h"

static long long ulps(double a, double b)
{
    union { double x; long long bits; } u = { a }, v = { b };
    long long apart = u.bits - v.bits;
    return a == b ? 0 : apart < 0 ? -apart : apart;
}

/* The same number, the sign of a zero included. */
static int same(double a, double b) { return a == b && !signbit(a) == !signbit(b) || isnan(a) && isnan(b); }

int main(void)
{
    int wrong = 0;
    for (size_t i = 0; i < sizeof exact / sizeof *exact; i++)
        if (exact[i].function(exact[i].x) != exact[i].answer) { printf("%s(%a) is not %a\n", exact[i].name, exact[i].x, exact[i].answer); wrong++; }
    for (size_t i = 0; i < sizeof exact_float / sizeof *exact_float; i++)
        if (exact_float[i].function(exact_float[i].x) != exact_float[i].answer) { printf("%s(%a) is not %a\n", exact_float[i].name, exact_float[i].x, exact_float[i].answer); wrong++; }
    for (size_t i = 0; i < sizeof near / sizeof *near; i++)
        if (ulps(near[i].function(near[i].x), near[i].answer) > 6) { printf("%s(%a) is not near %a\n", near[i].name, near[i].x, near[i].answer); wrong++; }
    for (size_t i = 0; i < sizeof pairs / sizeof *pairs; i++)
        if (ulps(pairs[i].function(pairs[i].x, pairs[i].y), pairs[i].answer) > !strcmp(pairs[i].name, "hypot")) { printf("%s(%a, %a) is not %a\n", pairs[i].name, pairs[i].x, pairs[i].y, pairs[i].answer); wrong++; }
    CHECK(!wrong);
    CHECK(isnan(NAN) && isinf(-INFINITY) && !isfinite(HUGE_VAL) && isnormal(DBL_MIN) && fpclassify(DBL_TRUE_MIN) == FP_SUBNORMAL && fpclassify(1e-40f) == FP_SUBNORMAL && fpclassify(-0.0) == FP_ZERO);
    CHECK(signbit(-0.0) && !signbit(1.0f) && isunordered(NAN, 1) && !isless(NAN, 1) && islessgreater(1, 2));
    CHECK(floor(-0.5) == -1 && same(ceil(-0.5), -0.0) && floor(0x1p60) == 0x1p60 && ceil(1.0000001) == 2 && same(trunc(-0.9), -0.0) && trunc(-1e300) == -1e300);
    CHECK(round(0.49999999999999994) == 0 && round(-2.5) == -3 && round(0x1.fffffffffffffp51) == 0x1p52 && rint(2.5) == 2 && rint(3.5) == 4 && rint(-0.5) == 0 && signbit(rint(-0.5)) && nearbyint(1e17 + 16) == 1e17 + 16);
    CHECK(lrint(-1.5) == -2 && llround(1e15 + 0.5) == 1000000000000001 && lroundf(0.5f) == 1 && isnan(rint(NAN)) && rint(-INFINITY) == -INFINITY);
    double whole;
    float wholef;
    int n;
    CHECK(modf(-3.25, &whole) == -0.25 && whole == -3 && same(modf(-INFINITY, &whole), -0.0) && whole == -INFINITY && modff(2.5f, &wholef) == 0.5f && wholef == 2);
    CHECK(frexp(-8, &n) == -0.5 && n == 4 && frexp(DBL_TRUE_MIN, &n) == 0.5 && n == -1073 && frexp(0, &n) == 0 && n == 0);
    CHECK(ldexp(1, -1074) == DBL_TRUE_MIN && ldexp(3, -1075) == 2 * DBL_TRUE_MIN && ldexp(1, 5000) == INFINITY && scalbn(DBL_TRUE_MIN, 2097) == 0x1p1023 && scalbln(1, -5000) == 0);
    CHECK(ilogb(0x1p-1074) == -1074 && ilogb(-9) == 3 && ilogb(0) == FP_ILOGB0 && logb(0.1) == -4 && logb(0) == -INFINITY);
    CHECK(fmod(-7.5, 2) == -1.5 && fmod(1e300, 7) == 1 && fmodf(5, 3) == 2 && isnan(fmod(1, 0)) && remainder(5, 2) == 1 && remainder(7, 2) == -1 && remquo(-29, 3, &n) == 1 && n == -2);
    CHECK(fmax(NAN, 1) == 1 && same(fmax(-0.0, 0.0), 0.0) && same(fmin(0.0, -0.0), -0.0) && fdim(3, 5) == 0 && fdim(5, 3) == 2 && copysign(2, -0.0) == -2 && same(fabs(-0.0), 0.0));
    CHECK(nextafter(1, 2) == 1 + DBL_EPSILON && nextafter(0, -1) == -DBL_TRUE_MIN && nextafter(-1, 0) == -1 + DBL_EPSILON / 2 && nextafterf(1, 2) == 1 + FLT_EPSILON && nextafter(DBL_MAX, INFINITY) == INFINITY);
    CHECK(hypot(INFINITY, NAN) == INFINITY && hypot(0, -0.0) == 0 && isnan(hypot(1, NAN)) && hypot(DBL_TRUE_MIN * 3, DBL_TRUE_MIN * 4) == DBL_TRUE_MIN * 5 && hypotf(3, 4) == 5);
    CHECK(sqrt(-0.0) == 0 && isnan(sqrt(-1)) && pow(0, 0) == 1 && pow(-8, 3) == -512 && isnan(pow(-8, 0.5)) && fma(0x1p-30 + 1, 0x1p-30 + 1, -1) == 0x1p-29 + 0x1p-60 && fmaf(2, 3, 4) == 10);
    CHECK(exp(1000) == INFINITY && exp(-1000) == 0 && isinf(log(0)) && expm1(-1000) == -1 && expm1(1000) == INFINITY && log1p(-1) == -INFINITY && isnan(log1p(-2)) && same(expm1(-0.0), -0.0) && same(log1p(-0.0), -0.0));
    CHECK(erf(INFINITY) == 1 && erfc(-INFINITY) == 2 && erfc(30) == 0 && same(erf(-0.0), -0.0) && tgamma(5) == 24 && tgamma(171.7) == INFINITY && isnan(tgamma(-3)) && tgamma(-0.0) == -INFINITY && lgamma(1) == 0 && lgamma(2) == 0 && lgamma(-3) == INFINITY && lgamma(INFINITY) == INFINITY);
    CHECK(sinl(1) == sin(1) && cosf(0) == 1 && sizeof(sqrtf(2)) == sizeof(float) && sqrtf(2) == (float)sqrt(2));
    printf("%.17g %.9g\n", cbrt(2), (double)sinf(1));
    return 0;
}
