/* The floating-point environment (C17 7.6), which cannot be changed.
   Defines: __nc_fenv feclearexcept fegetexceptflag feraiseexcept fesetexceptflag fetestexcept fegetround fesetround fegetenv
   feholdexcept fesetenv feupdateenv. */
#include <fenv.h>

const fenv_t __nc_fenv = { 0 };

/* Each gives 0 where it did what was asked: for no exceptions that is always. */
int feclearexcept(int exceptions) { return exceptions != 0; }
int fegetexceptflag(fexcept_t *flags, int exceptions) { *flags = 0; return exceptions != 0; }
int feraiseexcept(int exceptions) { return exceptions != 0; }
int fesetexceptflag(const fexcept_t *flags, int exceptions) { (void)flags; return exceptions != 0; }
int fetestexcept(int exceptions) { (void)exceptions; return 0; }
int fegetround(void) { return FE_TONEAREST; }
int fesetround(int direction) { return direction != FE_TONEAREST; }
int fegetenv(fenv_t *environment) { *environment = __nc_fenv; return 0; }
/* Traps are never on, so there are none to turn off. */
int feholdexcept(fenv_t *environment) { return fegetenv(environment); }
int fesetenv(const fenv_t *environment) { (void)environment; return 0; }
int feupdateenv(const fenv_t *environment) { (void)environment; return 0; }
