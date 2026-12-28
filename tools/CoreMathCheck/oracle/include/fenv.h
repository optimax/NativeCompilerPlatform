/* fenv.h - a stand-in for the freestanding reference build of CORE-MATH: rounding to nearest, flags not kept. */
#pragma once
typedef unsigned int fexcept_t;
#define FE_INVALID 1
#define FE_DIVBYZERO 4
#define FE_OVERFLOW 8
#define FE_UNDERFLOW 16
#define FE_INEXACT 32
#define FE_ALL_EXCEPT 63
#define FE_TONEAREST 0
#define FE_DOWNWARD 0x400
#define FE_UPWARD 0x800
#define FE_TOWARDZERO 0xc00
static inline int feraiseexcept(int e) { (void)e; return 0; }
static inline int feclearexcept(int e) { (void)e; return 0; }
static inline int fetestexcept(int e) { (void)e; return 0; }
static inline int fegetexceptflag(fexcept_t *f, int e) { (void)e; *f = 0; return 0; }
static inline int fesetexceptflag(const fexcept_t *f, int e) { (void)f; (void)e; return 0; }
static inline int fegetround(void) { return FE_TONEAREST; }
typedef unsigned int fenv_t;
static inline int feholdexcept(fenv_t *e) { *e = 0; return 0; }
static inline int feupdateenv(const fenv_t *e) { (void)e; return 0; }
static inline int fesetenv(const fenv_t *e) { (void)e; return 0; }
static inline int fegetenv(fenv_t *e) { *e = 0; return 0; }
