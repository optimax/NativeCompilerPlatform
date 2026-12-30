#ifndef _NC_FENV_H
#define _NC_FENV_H

/* C17 7.6, the floating-point environment. Rounding is to the nearest and no exception flags are kept, so only what says so is
   defined: FE_TONEAREST, and none of the exceptions. */
typedef struct { unsigned int none; } fenv_t;
typedef unsigned int fexcept_t;

#define FE_ALL_EXCEPT 0
#define FE_TONEAREST 0
extern const fenv_t __nc_fenv;
#define FE_DFL_ENV (&__nc_fenv)

int feclearexcept(int exceptions);
int fegetexceptflag(fexcept_t *flags, int exceptions);
int feraiseexcept(int exceptions);
int fesetexceptflag(const fexcept_t *flags, int exceptions);
int fetestexcept(int exceptions);
int fegetround(void);
int fesetround(int direction);
int fegetenv(fenv_t *environment);
int feholdexcept(fenv_t *environment);
int fesetenv(const fenv_t *environment);
int feupdateenv(const fenv_t *environment);

#endif
