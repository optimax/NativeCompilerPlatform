/* A failed assertion (C17 7.2).
   Defines: __nc_assert. */
#include <assert.h>
#include <stdio.h>
#include <stdlib.h>

_Noreturn void __nc_assert(const char *condition, const char *file, int line, const char *function)
{
    fflush(stdout);
    fprintf(stderr, "%s:%d: %s: assertion '%s' failed\n", file, line, function, condition);
    abort();
}
