#ifndef _NC_STDDEF_H
#define _NC_STDDEF_H

/* C17 7.19, common definitions. */
#ifdef _WIN64
typedef unsigned long long size_t;
typedef long long ptrdiff_t;
#elif defined(_WIN32)
typedef unsigned int size_t;
typedef int ptrdiff_t;
#else
typedef unsigned long size_t;
typedef long ptrdiff_t;
#endif

#ifdef _WIN32
typedef unsigned short wchar_t;
#elif defined(__linux__) && defined(__aarch64__)
typedef unsigned int wchar_t;
#else
typedef int wchar_t;
#endif

typedef double max_align_t;

#define NULL ((void *)0)
#define offsetof(type, member) __builtin_offsetof(type, member)

#endif
