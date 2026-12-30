/* Mathematics (C17 7.12) but for the functions of the platform's math library, which math.h names.
   Defines:
   acosl acoshl asinl asinhl atanl atanhl cbrtl cosl coshl expl logl log10l log2l sinl sinhl tanl tanhl atan2l powl
   fmal ceil ceilf ceill erf erff erfl erfc erfcf erfcl exp2 exp2f exp2l expm1 expm1f expm1l fabs fabsf fabsl floor
   floorf floorl lgamma lgammaf lgammal log1p log1pf log1pl logb logbf logbl nearbyint nearbyintf nearbyintl rint
   rintf rintl round roundf roundl sqrt sqrtf sqrtl tgamma tgammaf tgammal trunc truncf truncl copysign copysignf
   copysignl fdim fdimf fdiml fmax fmaxf fmaxl fmin fminf fminl fmod fmodf fmodl hypot hypotf hypotl nextafter
   nextafterf nextafterl remainder remainderf remainderl frexp frexpf frexpl ilogb ilogbf ilogbl ldexp ldexpf ldexpl
   scalbn scalbnf scalbnl scalbln scalblnf scalblnl modf modff modfl lrint lrintf lrintl llrint llrintf llrintl
   lround lroundf lroundl llround llroundf llroundl remquo remquof remquol nan nanf nanl nexttoward nexttowardf
   nexttowardl __nc_nan __nc_classify __nc_classifyf __nc_signbit. */

#include <math.h>
#include <float.h>
#include <limits.h>

/* A number and its bits. */
static unsigned long long bits(double x) { union { double x; unsigned long long bits; } u = { x }; return u.bits; }
static double number(unsigned long long bits) { union { unsigned long long bits; double x; } u = { bits }; return u.x; }
static unsigned int bitsf(float x) { union { float x; unsigned int bits; } u = { x }; return u.bits; }
static float numberf(unsigned int bits) { union { unsigned int bits; float x; } u = { bits }; return u.x; }

#define SIGN 0x8000000000000000
#define MANTISSA 0xFFFFFFFFFFFFF

float __nc_nan(void) { return numberf(0x7FC00000); }
int __nc_signbit(double x) { return (int)(bits(x) >> 63); }

int __nc_classify(double x)
{
    unsigned long long b = bits(x) & ~SIGN;
    return b > 0x7FF0000000000000 ? FP_NAN : b == 0x7FF0000000000000 ? FP_INFINITE : !b ? FP_ZERO : b <= MANTISSA ? FP_SUBNORMAL : FP_NORMAL;
}

int __nc_classifyf(float x)
{
    unsigned int b = bitsf(x) & 0x7FFFFFFF;
    return b > 0x7F800000 ? FP_NAN : b == 0x7F800000 ? FP_INFINITE : !b ? FP_ZERO : b < 0x800000 ? FP_SUBNORMAL : FP_NORMAL;
}

double fabs(double x) { return number(bits(x) & ~SIGN); }
double copysign(double x, double y) { return number(bits(x) & ~SIGN | bits(y) & SIGN); }
double sqrt(double x) { return __builtin_sqrt(x); }
float sqrtf(float x) { return __builtin_sqrt(x); }
double nan(const char *tag) { (void)tag; return NAN; }

/* Whole numbers. Beyond 2^52 every number is whole. */
double trunc(double x)
{
    int exponent = (int)(bits(x) >> 52 & 0x7FF) - 1023;
    return exponent >= 52 ? x : exponent < 0 ? copysign(0, x) : number(bits(x) & ~(MANTISSA >> exponent));
}

double floor(double x) { double whole = trunc(x); return whole > x ? whole - 1 : whole; }
double ceil(double x) { double whole = trunc(x); return whole < x ? copysign(whole + 1, x) : whole; }

double round(double x)
{
    double whole = trunc(x);
    return fabs(x - whole) >= 0.5 ? whole + copysign(1, x) : whole;
}

/* To the nearest, halves to even: the rounding direction, which cannot be changed. */
double rint(double x)
{
    double whole = trunc(x), rest = fabs(x - whole);
    if (rest < 0.5 || rest == 0.5 && !__builtin_fmod(whole, 2.0)) return whole;
    return rest >= 0.5 ? whole + copysign(1, x) : x;
}

double nearbyint(double x) { return rint(x); }
long lrint(double x) { return (long)rint(x); }
long long llrint(double x) { return (long long)rint(x); }
long lround(double x) { return (long)round(x); }
long long llround(double x) { return (long long)round(x); }

double modf(double x, double *whole)
{
    *whole = trunc(x);
    return copysign(isinf(x) ? 0 : x - *whole, x);
}

/* Exponents. */
int ilogb(double x)
{
    unsigned long long b = bits(x) & ~SIGN;
    if (!b) return FP_ILOGB0;
    if (b >= 0x7FF0000000000000) return b > 0x7FF0000000000000 ? FP_ILOGBNAN : INT_MAX;
    int exponent = (int)(b >> 52) - 1023;
    if (exponent == -1023) for (exponent = -1022; b <= MANTISSA; b <<= 1) exponent--;
    return exponent;
}

double logb(double x) { return !x ? -INFINITY : !isfinite(x) ? x * x : ilogb(x); }

double scalbn(double x, int exponent)
{
    /* Rounded once: where the result is subnormal, only by the last step. */
    if (exponent > 1023)
    {
        x *= 0x1p1023;
        exponent -= 1023;
        if (exponent > 1023) { x *= 0x1p1023; exponent = exponent - 1023 > 1023 ? 1023 : exponent - 1023; }
    }
    else if (exponent < -1022)
    {
        x *= 0x1p-1022 * 0x1p53;
        exponent += 1022 - 53;
        if (exponent < -1022) { x *= 0x1p-1022 * 0x1p53; exponent = exponent + 1022 - 53 < -1022 ? -1022 : exponent + 1022 - 53; }
    }
    return x * number((unsigned long long)(exponent + 1023) << 52);
}

double ldexp(double x, int exponent) { return scalbn(x, exponent); }
double scalbln(double x, long exponent) { return scalbn(x, exponent > 5000 ? 5000 : exponent < -5000 ? -5000 : (int)exponent); }

double frexp(double x, int *exponent)
{
    if (!x || !isfinite(x)) { *exponent = 0; return x; }
    *exponent = ilogb(x) + 1;
    return scalbn(x, -*exponent);
}

double nextafter(double x, double y)
{
    if (isnan(x) || isnan(y)) return x + y;
    if (x == y) return y;
    if (!x) return copysign(0x1p-1074, y);
    return number(bits(x) + (x < y == x > 0 ? 1 : -1));
}

double nexttoward(double x, long double y) { return nextafter(x, y); }

/* Remainders, which are exact. */
double fmod(double x, double y) { return __builtin_fmod(x, y); }

double remquo(double x, double y, int *quotient)
{
    *quotient = 0;
    if (isnan(x) || isnan(y) || isinf(x) || !y) return (x * y) / (x * y);
    if (isinf(y)) return x;
    int negative = signbit(x) != signbit(y), low = 0;
    double a = fabs(x), b = fabs(y);
    /* The quotient's low bits, by remainders of 8, 4, 2 and 1 times y. */
    if (b < 0x1p1020) a = __builtin_fmod(a, 8 * b);
    for (int part = 4; part; part /= 2) if (b < 0x1p1021 && a >= part * b) { a -= part * b; low += part; }
    if (b >= 0x1p1021 && a >= b) { a -= b; low++; }
    if (b < 0x1p-1021 ? a + a > b || a + a == b && low & 1 : a > 0.5 * b || a == 0.5 * b && low & 1) { a -= b; low++; }
    *quotient = negative ? -(low & 7) : low & 7;
    return signbit(x) ? -a : a;
}

double remainder(double x, double y) { int quotient; return remquo(x, y, &quotient); }

double fdim(double x, double y) { return isunordered(x, y) ? x + y : x > y ? x - y : 0; }
double fmax(double x, double y) { return isnan(x) ? y : isnan(y) ? x : x > y || x == y && !signbit(x) ? x : y; }
double fmin(double x, double y) { return isnan(x) ? y : isnan(y) ? x : x < y || x == y && signbit(x) ? x : y; }

/* The square root of a sum of squares, neither lost below nor beyond a double's range: both are scaled, and the root is
   corrected by what its square misses the sum by. */
double hypot(double x, double y)
{
    if (isinf(x) || isinf(y)) return INFINITY;
    x = fabs(x);
    y = fabs(y);
    if (x < y) { double t = x; x = y; y = t; }
    if (!(y > 0)) return x + y;
    if (x > y * 0x1p60) return x + y;
    int scale = -ilogb(x);
    x = scalbn(x, scale);
    y = scalbn(y, scale);
    double xx = x * x, yy = y * y, sum = xx + yy, root = sqrt(sum);
    double missed = yy - (sum - xx) + fma(x, x, -xx) + fma(y, y, -yy) - fma(root, root, -sum);
    return scalbn(root + missed / (2 * root), -scale);
}

/* 2 to the x is a power, which is rounded correctly. */
double exp2(double x) { return pow(2, x); }

/* e to the x less 1, and the logarithm of 1 + x, near 0 too (W. Kahan's): the error of the exponential or of the sum is in the
   factor beside it as well, and goes out of the quotient. */
double expm1(double x)
{
    double e = exp(x);
    if (e == 1) return x;
    if (e - 1 == -1 || e > 0x1p60 || isnan(e)) return e - 1;
    return (e - 1) * (x / log(e));
}

double log1p(double x)
{
    double sum = 1 + x;
    return sum == 1 ? x : sum == x || !(sum > 0) || isinf(x) ? log(sum) : log(sum) * (x / (sum - 1));
}

/* e to the -x squared: x squared is not a double, and what it misses is a factor of its own. */
static double bell(double x)
{
    double square = x * x;
    return exp(-square) * (1 - fma(x, x, -square));
}

#define TWO_OVER_ROOT_PI 1.1283791670955126

/* The error function by its series, whose terms are all positive (Abramowitz and Stegun, 7.1.6), and what it lacks to 1, from 1
   on, by its continued fraction (7.1.14), from its far end. */
static double series(double x)
{
    double term = x, sum = x;
    for (int n = 1; term > sum * 0x1p-55; n++) sum += term *= 2 * x * x / (2 * n + 1);
    return TWO_OVER_ROOT_PI * bell(x) * sum;
}

static double fraction(double x)
{
    double below = x;
    for (int n = x < 1.5 ? 220 : x < 3 ? 100 : 40; n > 0; n--) below = x + n * 0.5 / below;
    return bell(x) / below * (0.5 * TWO_OVER_ROOT_PI);
}

double erf(double x)
{
    double a = fabs(x);
    if (isnan(x) || a < 0x1p-1000) return isnan(x) ? x : x * TWO_OVER_ROOT_PI;
    return copysign(a > 6 ? 1 : a < 1.5 ? series(a) : 1 - fraction(a), x);
}

double erfc(double x)
{
    if (isnan(x)) return x;
    return x > 27.3 ? 0 : x >= 0.9 ? fraction(x) : 1 - erf(x);
}

/* The sine of pi x for x between 0 and 1, by its nearest whole or half. */
static double sine(double x)
{
    if (x > 0.5) x = 1 - x;
    return x <= 0.25 ? sin(3.141592653589793 * x) : cos(3.141592653589793 * (0.5 - x));
}

/* What Stirling's formula lacks of the gamma function's logarithm (Abramowitz and Stegun, 6.1.41), from 13 on. */
static double stirling(double x)
{
    double w = 1 / (x * x);
    return (1.0 / 12 - w * (1.0 / 360 - w * (1.0 / 1260 - w * (1.0 / 1680 - w * (1.0 / 1188 - w * (691.0 / 360360 - w / 156)))))) / x;
}

#define ROOT_TWO_PI 2.5066282746310002

double tgamma(double x)
{
    if (isnan(x) || x == INFINITY) return x;
    if (!x) return copysign(INFINITY, x);
    if (x < 0 && x == trunc(x)) return NAN;
    if (x > 171.7) return INFINITY;
    if (x < 0.5)
    {
        if (fabs(x) < 0x1p-54) return 1 / x;
        /* 1 - x and its like are rounded, which the function multiplies: gamma(x) is gamma(x + 1) / x where x + 1 is near 1,
           and else the reflection, pi / (sin(pi x) gamma(1 - x)), with -x gamma(-x) for its last factor. */
        if (x > 0) return tgamma(x + 1) / x;
        double whole = floor(x), s = sine(x - whole);
        if (__builtin_fmod(whole, 2.0)) s = -s;
        if (x < -185) return copysign(0, s);
        return 3.141592653589793 / s / tgamma(-x) / -x;
    }
    /* Whole numbers are products, exact to 22!; others are brought to 13 or more. */
    if (x == trunc(x) && x <= 23) { double product = 1; for (double n = 2; n < x; n++) product *= n; return product; }
    double product = 1;
    for (; x < 13; x++) product *= x;
    /* The power in two halves, since it passes a double's range before the function does. */
    double half = pow(x, 0.5 * (x - 0.5));
    return half * exp(-x) * half * (ROOT_TWO_PI * exp(stirling(x))) / product;
}

/* The logarithm of gamma(1 + t) for t between -0.5 and 0.5, small near its zero at 0 and exact there: a series whose terms are
   the zeta function's values at whole numbers less 1 (6.1.33). */
static double log_near_1(double t)
{
    static const double zeta[] = { 0.6449340668482264, 0.2020569031595943, 0.08232323371113819, 0.03692775514336993, 0.01734306198444914,
        0.008349277381922827, 0.004077356197944339, 0.0020083928260822143, 0.0009945751278180853, 0.0004941886041194646, 0.0002460865533080483,
        0.00012271334757848915, 6.124813505870483e-05, 3.058823630702049e-05, 1.5282259408651871e-05, 7.637197637899762e-06, 3.81729326499984e-06,
        1.908212716553939e-06, 9.539620338727962e-07, 4.769329867878065e-07, 2.38450502727733e-07, 1.1921992596531108e-07, 5.960818905125948e-08 };
    double sum = 0;
    for (int n = 22; n >= 0; n--) sum = (n % 2 ? -zeta[n] : zeta[n]) / (n + 2) + t * sum;
    /* lgamma(1 + t) = -log(1 + t) + t (1 - Euler's constant) + the sum. */
    return -log1p(t) + t * (0.42278433509846713 + t * sum);
}

double lgamma(double x)
{
    if (isinf(x)) return INFINITY;
    if (isnan(x)) return x;
    if (x <= 0 && x == trunc(x)) return INFINITY;
    if (x < 0.5)
    {
        if (fabs(x) < 0x1p-60) return -log(fabs(x));
        return log(3.141592653589793 / (sine(x - floor(x)) * fabs(x))) - lgamma(-x);
    }
    /* Near its zeros at 1 and 2 the function is small: below 3.5 it is the series', brought to 1. */
    if (x < 1.5) return log_near_1(x - 1);
    if (x < 2.5) return log1p(x - 2) + log_near_1(x - 2);
    if (x < 3.5) return log((x - 1) * (x - 2)) + log_near_1(x - 3);
    if (x < 20) return log(tgamma(x));
    return (x - 0.5) * (log(x) - 1) + (0.9189385332046728 - 0.5 + stirling(x));
}

/* A float's function by the double's, whose digits are more than twice as many; a long double's is the double's. */
float ceilf(float x) { return (float)ceil(x); }
long double ceill(long double x) { return ceil(x); }
float erff(float x) { return (float)erf(x); }
long double erfl(long double x) { return erf(x); }
float erfcf(float x) { return (float)erfc(x); }
long double erfcl(long double x) { return erfc(x); }
float exp2f(float x) { return (float)exp2(x); }
long double exp2l(long double x) { return exp2(x); }
float expm1f(float x) { return (float)expm1(x); }
long double expm1l(long double x) { return expm1(x); }
float fabsf(float x) { return (float)fabs(x); }
long double fabsl(long double x) { return fabs(x); }
float floorf(float x) { return (float)floor(x); }
long double floorl(long double x) { return floor(x); }
float lgammaf(float x) { return (float)lgamma(x); }
long double lgammal(long double x) { return lgamma(x); }
float log1pf(float x) { return (float)log1p(x); }
long double log1pl(long double x) { return log1p(x); }
float logbf(float x) { return (float)logb(x); }
long double logbl(long double x) { return logb(x); }
float nearbyintf(float x) { return (float)nearbyint(x); }
long double nearbyintl(long double x) { return nearbyint(x); }
float rintf(float x) { return (float)rint(x); }
long double rintl(long double x) { return rint(x); }
float roundf(float x) { return (float)round(x); }
long double roundl(long double x) { return round(x); }
long double sqrtl(long double x) { return sqrt(x); }
float tgammaf(float x) { return (float)tgamma(x); }
long double tgammal(long double x) { return tgamma(x); }
float truncf(float x) { return (float)trunc(x); }
long double truncl(long double x) { return trunc(x); }
float copysignf(float x, float y) { return (float)copysign(x, y); }
long double copysignl(long double x, long double y) { return copysign(x, y); }
float fdimf(float x, float y) { return (float)fdim(x, y); }
long double fdiml(long double x, long double y) { return fdim(x, y); }
float fmaxf(float x, float y) { return (float)fmax(x, y); }
long double fmaxl(long double x, long double y) { return fmax(x, y); }
float fminf(float x, float y) { return (float)fmin(x, y); }
long double fminl(long double x, long double y) { return fmin(x, y); }
float fmodf(float x, float y) { return (float)fmod(x, y); }
long double fmodl(long double x, long double y) { return fmod(x, y); }
float hypotf(float x, float y) { return (float)hypot(x, y); }
long double hypotl(long double x, long double y) { return hypot(x, y); }
long double nextafterl(long double x, long double y) { return nextafter(x, y); }
float remainderf(float x, float y) { return (float)remainder(x, y); }
long double remainderl(long double x, long double y) { return remainder(x, y); }
long double acosl(long double x) { return acos(x); }
long double acoshl(long double x) { return acosh(x); }
long double asinl(long double x) { return asin(x); }
long double asinhl(long double x) { return asinh(x); }
long double atanl(long double x) { return atan(x); }
long double atanhl(long double x) { return atanh(x); }
long double cbrtl(long double x) { return cbrt(x); }
long double cosl(long double x) { return cos(x); }
long double coshl(long double x) { return cosh(x); }
long double expl(long double x) { return exp(x); }
long double logl(long double x) { return log(x); }
long double log10l(long double x) { return log10(x); }
long double log2l(long double x) { return log2(x); }
long double sinl(long double x) { return sin(x); }
long double sinhl(long double x) { return sinh(x); }
long double tanl(long double x) { return tan(x); }
long double tanhl(long double x) { return tanh(x); }
long double atan2l(long double y, long double x) { return atan2(y, x); }
long double powl(long double x, long double y) { return pow(x, y); }
long double fmal(long double x, long double y, long double z) { return fma(x, y, z); }
float frexpf(float x, int *exponent) { return (float)frexp(x, exponent); }
int ilogbf(float x) { return ilogb(x); }
float ldexpf(float x, int exponent) { return (float)scalbn(x, exponent); }
float scalbnf(float x, int exponent) { return (float)scalbn(x, exponent); }
float scalblnf(float x, long exponent) { return (float)scalbln(x, exponent); }
float modff(float x, float *whole) { double w, rest = modf(x, &w); *whole = (float)w; return (float)rest; }
long lrintf(float x) { return lrint(x); }
long long llrintf(float x) { return llrint(x); }
long lroundf(float x) { return lround(x); }
long long llroundf(float x) { return llround(x); }
float remquof(float x, float y, int *quotient) { return (float)remquo(x, y, quotient); }
float nanf(const char *tag) { return (float)nan(tag); }
long double frexpl(long double x, int *exponent) { return frexp(x, exponent); }
int ilogbl(long double x) { return ilogb(x); }
long double ldexpl(long double x, int exponent) { return scalbn(x, exponent); }
long double scalbnl(long double x, int exponent) { return scalbn(x, exponent); }
long double scalblnl(long double x, long exponent) { return scalbln(x, exponent); }
long double modfl(long double x, long double *whole) { double w, rest = modf(x, &w); *whole = w; return rest; }
long lrintl(long double x) { return lrint(x); }
long long llrintl(long double x) { return llrint(x); }
long lroundl(long double x) { return lround(x); }
long long llroundl(long double x) { return llround(x); }
long double remquol(long double x, long double y, int *quotient) { return remquo(x, y, quotient); }
long double nanl(const char *tag) { return nan(tag); }

float nexttowardf(float x, long double y)
{
    if (isnan(x) || isnan(y)) return (float)(x + y);
    if (x == y) return (float)y;
    if (!x) return copysignf(0x1p-149f, (float)copysign(1, y));
    return numberf(bitsf(x) + (x < y == x > 0 ? 1 : -1));
}

float nextafterf(float x, float y) { return nexttowardf(x, y); }
long double nexttowardl(long double x, long double y) { return nextafter(x, y); }
