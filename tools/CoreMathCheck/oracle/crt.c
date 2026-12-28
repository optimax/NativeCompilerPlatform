/* crt.c - what the reference DLL needs of a C runtime: the floating-point marker and NaN constructors. */
int _fltused = 0;
float nanf(const char *s) { (void)s; return __builtin_nanf(""); }
double nan(const char *s) { (void)s; return __builtin_nan(""); }
/* fmax and fmin as C's (a NaN only where both are), +0 the larger of the zeros, as the C# port's helpers. */
double fmax(double x, double y) { if (x != x) return y; if (y != y) return x; if (x > y) return x; if (x < y) return y; return (x == 0 && !__builtin_signbit(x)) ? x : y; }
double fmin(double x, double y) { if (x != x) return y; if (y != y) return x; if (x < y) return x; if (x > y) return y; return (x == 0 && __builtin_signbit(x)) ? x : y; }
/* round: to the nearest integer, ties away from zero. */
double round(double x) { double t = __builtin_trunc(x); if (__builtin_fabs(x - t) >= 0.5) t += __builtin_copysign(1.0, x); return t; }
float roundf(float x) { float t = __builtin_truncf(x); if (__builtin_fabsf(x - t) >= 0.5f) t += __builtin_copysignf(1.0f, x); return t; }
