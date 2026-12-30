#ifndef _NC_STDARG_H
#define _NC_STDARG_H

/* C17 7.16, variable arguments: a va_list points into the memory the caller put the unnamed arguments in. */
typedef __builtin_va_list va_list;

#define va_start(list, last) ((void)((list) = __builtin_va_area()))
#define va_arg(list, type) __builtin_va_arg(list, type)
#define va_copy(to, from) ((void)((to) = (from)))
#define va_end(list) ((void)0)

#endif
