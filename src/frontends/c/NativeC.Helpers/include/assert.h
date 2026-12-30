#ifndef _NC_ASSERT_H
#define _NC_ASSERT_H

/* C17 7.2, diagnostics. */
_Noreturn void __nc_assert(const char *condition, const char *file, int line, const char *function);
#define static_assert _Static_assert

#endif

/* Outside the guard: each #include <assert.h> looks at NDEBUG again. */
#undef assert
#ifdef NDEBUG
#define assert(condition) ((void)0)
#else
#define assert(condition) ((condition) ? (void)0 : __nc_assert(#condition, __FILE__, __LINE__, __func__))
#endif
