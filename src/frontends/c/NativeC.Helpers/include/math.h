#ifndef _NC_MATH_H
#define _NC_MATH_H

/* C17 7.12, mathematics; long double is double. The functions of [[nc::math]] are CORE-MATH's, the platform's math library:
   the exact value rounded once, on every system, as C#'s and Pascal's are. No function sets errno or an exception flag. */

typedef float float_t;
typedef double double_t;

float __nc_nan(void);
#define HUGE_VAL ((double)INFINITY)
#define HUGE_VALF INFINITY
#define HUGE_VALL ((long double)INFINITY)
#define INFINITY (1e39f)
#define NAN (__nc_nan())

#define FP_NAN 0
#define FP_INFINITE 1
#define FP_ZERO 2
#define FP_SUBNORMAL 3
#define FP_NORMAL 4
#define FP_ILOGB0 (-2147483647 - 1)
#define FP_ILOGBNAN 2147483647
#define MATH_ERRNO 1
#define MATH_ERREXCEPT 2
#define math_errhandling 0

int __nc_classify(double x);
int __nc_classifyf(float x);
int __nc_signbit(double x);
#define fpclassify(x) (sizeof(x) == sizeof(float) ? __nc_classifyf((float)(x)) : __nc_classify(x))
#define isfinite(x) (fpclassify(x) > FP_INFINITE)
#define isinf(x) (fpclassify(x) == FP_INFINITE)
#define isnan(x) (fpclassify(x) == FP_NAN)
#define isnormal(x) (fpclassify(x) == FP_NORMAL)
#define signbit(x) __nc_signbit(x)
#define isgreater(x, y) ((x) > (y))
#define isgreaterequal(x, y) ((x) >= (y))
#define isless(x, y) ((x) < (y))
#define islessequal(x, y) ((x) <= (y))
#define islessgreater(x, y) ((x) < (y) || (x) > (y))
#define isunordered(x, y) (isnan(x) || isnan(y))

[[nc::math("cr_acos")]] double acos(double x);
[[nc::math("cr_acosf")]] float acosf(float x);
long double acosl(long double x);
[[nc::math("cr_acosh")]] double acosh(double x);
[[nc::math("cr_acoshf")]] float acoshf(float x);
long double acoshl(long double x);
[[nc::math("cr_asin")]] double asin(double x);
[[nc::math("cr_asinf")]] float asinf(float x);
long double asinl(long double x);
[[nc::math("cr_asinh")]] double asinh(double x);
[[nc::math("cr_asinhf")]] float asinhf(float x);
long double asinhl(long double x);
[[nc::math("cr_atan")]] double atan(double x);
[[nc::math("cr_atanf")]] float atanf(float x);
long double atanl(long double x);
[[nc::math("cr_atanh")]] double atanh(double x);
[[nc::math("cr_atanhf")]] float atanhf(float x);
long double atanhl(long double x);
[[nc::math("cr_cbrt")]] double cbrt(double x);
[[nc::math("cr_cbrtf")]] float cbrtf(float x);
long double cbrtl(long double x);
[[nc::math("cr_cos")]] double cos(double x);
[[nc::math("cr_cosf")]] float cosf(float x);
long double cosl(long double x);
[[nc::math("cr_cosh")]] double cosh(double x);
[[nc::math("cr_coshf")]] float coshf(float x);
long double coshl(long double x);
[[nc::math("cr_exp")]] double exp(double x);
[[nc::math("cr_expf")]] float expf(float x);
long double expl(long double x);
[[nc::math("cr_log")]] double log(double x);
[[nc::math("cr_logf")]] float logf(float x);
long double logl(long double x);
[[nc::math("cr_log10")]] double log10(double x);
[[nc::math("cr_log10f")]] float log10f(float x);
long double log10l(long double x);
[[nc::math("cr_log2")]] double log2(double x);
[[nc::math("cr_log2f")]] float log2f(float x);
long double log2l(long double x);
[[nc::math("cr_sin")]] double sin(double x);
[[nc::math("cr_sinf")]] float sinf(float x);
long double sinl(long double x);
[[nc::math("cr_sinh")]] double sinh(double x);
[[nc::math("cr_sinhf")]] float sinhf(float x);
long double sinhl(long double x);
[[nc::math("cr_tan")]] double tan(double x);
[[nc::math("cr_tanf")]] float tanf(float x);
long double tanl(long double x);
[[nc::math("cr_tanh")]] double tanh(double x);
[[nc::math("cr_tanhf")]] float tanhf(float x);
long double tanhl(long double x);
[[nc::math("cr_atan2")]] double atan2(double y, double x);
[[nc::math("cr_atan2f")]] float atan2f(float y, float x);
long double atan2l(long double y, long double x);
[[nc::math("cr_pow")]] double pow(double x, double y);
[[nc::math("cr_powf")]] float powf(float x, float y);
long double powl(long double x, long double y);
[[nc::math("Fma")]] double fma(double x, double y, double z);
[[nc::math("Fma")]] float fmaf(float x, float y, float z);
long double fmal(long double x, long double y, long double z);

double ceil(double x);
float ceilf(float x);
long double ceill(long double x);
double erf(double x);
float erff(float x);
long double erfl(long double x);
double erfc(double x);
float erfcf(float x);
long double erfcl(long double x);
double exp2(double x);
float exp2f(float x);
long double exp2l(long double x);
double expm1(double x);
float expm1f(float x);
long double expm1l(long double x);
double fabs(double x);
float fabsf(float x);
long double fabsl(long double x);
double floor(double x);
float floorf(float x);
long double floorl(long double x);
double lgamma(double x);
float lgammaf(float x);
long double lgammal(long double x);
double log1p(double x);
float log1pf(float x);
long double log1pl(long double x);
double logb(double x);
float logbf(float x);
long double logbl(long double x);
double nearbyint(double x);
float nearbyintf(float x);
long double nearbyintl(long double x);
double rint(double x);
float rintf(float x);
long double rintl(long double x);
double round(double x);
float roundf(float x);
long double roundl(long double x);
double sqrt(double x);
float sqrtf(float x);
long double sqrtl(long double x);
double tgamma(double x);
float tgammaf(float x);
long double tgammal(long double x);
double trunc(double x);
float truncf(float x);
long double truncl(long double x);
double copysign(double x, double y);
float copysignf(float x, float y);
long double copysignl(long double x, long double y);
double fdim(double x, double y);
float fdimf(float x, float y);
long double fdiml(long double x, long double y);
double fmax(double x, double y);
float fmaxf(float x, float y);
long double fmaxl(long double x, long double y);
double fmin(double x, double y);
float fminf(float x, float y);
long double fminl(long double x, long double y);
double fmod(double x, double y);
float fmodf(float x, float y);
long double fmodl(long double x, long double y);
double hypot(double x, double y);
float hypotf(float x, float y);
long double hypotl(long double x, long double y);
double nextafter(double x, double y);
float nextafterf(float x, float y);
long double nextafterl(long double x, long double y);
double remainder(double x, double y);
float remainderf(float x, float y);
long double remainderl(long double x, long double y);
double frexp(double x, int *exponent);
int ilogb(double x);
double ldexp(double x, int exponent);
double scalbn(double x, int exponent);
double scalbln(double x, long exponent);
double modf(double x, double *whole);
long lrint(double x);
long long llrint(double x);
long lround(double x);
long long llround(double x);
double remquo(double x, double y, int *quotient);
double nan(const char *tag);
double nexttoward(double x, long double y);
float frexpf(float x, int *exponent);
int ilogbf(float x);
float ldexpf(float x, int exponent);
float scalbnf(float x, int exponent);
float scalblnf(float x, long exponent);
float modff(float x, float *whole);
long lrintf(float x);
long long llrintf(float x);
long lroundf(float x);
long long llroundf(float x);
float remquof(float x, float y, int *quotient);
float nanf(const char *tag);
float nexttowardf(float x, long double y);
long double frexpl(long double x, int *exponent);
int ilogbl(long double x);
long double ldexpl(long double x, int exponent);
long double scalbnl(long double x, int exponent);
long double scalblnl(long double x, long exponent);
long double modfl(long double x, long double *whole);
long lrintl(long double x);
long long llrintl(long double x);
long lroundl(long double x);
long long llroundl(long double x);
long double remquol(long double x, long double y, int *quotient);
long double nanl(const char *tag);
long double nexttowardl(long double x, long double y);

#endif
