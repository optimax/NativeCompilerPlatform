/* The C library's strings and memory (C17 7.24).
   Defines: memcpy memmove strcpy strncpy strcat strncat memcmp strcmp strcoll strncmp strxfrm memchr strchr strcspn strpbrk
   strrchr strspn strstr strtok memset strlen strerror. */
#include <string.h>
#include <errno.h>

void *memcpy(void *restrict to, const void *restrict from, size_t count)
{
    char *t = to;
    const char *f = from;
    while (count--) *t++ = *f++;
    return to;
}

void *memmove(void *to, const void *from, size_t count)
{
    char *t = to;
    const char *f = from;
    if (t < f) while (count--) *t++ = *f++;
    else while (count--) t[count] = f[count];
    return to;
}

void *memset(void *to, int value, size_t count)
{
    unsigned char *t = to;
    while (count--) *t++ = (unsigned char)value;
    return to;
}

int memcmp(const void *a, const void *b, size_t count)
{
    const unsigned char *x = a, *y = b;
    for (; count--; x++, y++) if (*x != *y) return *x - *y;
    return 0;
}

void *memchr(const void *in, int value, size_t count)
{
    const unsigned char *at = in;
    for (; count--; at++) if (*at == (unsigned char)value) return (void *)at;
    return NULL;
}

size_t strlen(const char *text)
{
    const char *end = text;
    while (*end) end++;
    return (size_t)(end - text);
}

char *strcpy(char *restrict to, const char *restrict from)
{
    char *t = to;
    while ((*t++ = *from++) != 0) ;
    return to;
}

char *strncpy(char *restrict to, const char *restrict from, size_t count)
{
    size_t i = 0;
    for (; i < count && from[i]; i++) to[i] = from[i];
    for (; i < count; i++) to[i] = 0;
    return to;
}

char *strcat(char *restrict to, const char *restrict from)
{
    strcpy(to + strlen(to), from);
    return to;
}

char *strncat(char *restrict to, const char *restrict from, size_t count)
{
    char *t = to + strlen(to);
    while (count-- && *from) *t++ = *from++;
    *t = 0;
    return to;
}

int strcmp(const char *a, const char *b)
{
    while (*a && *a == *b) { a++; b++; }
    return (unsigned char)*a - (unsigned char)*b;
}

int strncmp(const char *a, const char *b, size_t count)
{
    for (; count--; a++, b++)
    {
        if (*a != *b) return (unsigned char)*a - (unsigned char)*b;
        if (!*a) break;
    }
    return 0;
}

/* In the "C" locale strings are ordered by their bytes. */
int strcoll(const char *a, const char *b) { return strcmp(a, b); }

size_t strxfrm(char *restrict to, const char *restrict from, size_t count)
{
    size_t length = strlen(from);
    if (count > length) strcpy(to, from);
    return length;
}

char *strchr(const char *in, int value)
{
    for (;; in++)
    {
        if (*in == (char)value) return (char *)in;
        if (!*in) return NULL;
    }
}

char *strrchr(const char *in, int value)
{
    const char *found = NULL;
    for (;; in++)
    {
        if (*in == (char)value) found = in;
        if (!*in) return (char *)found;
    }
}

size_t strspn(const char *in, const char *accept)
{
    size_t length = 0;
    while (in[length] && strchr(accept, in[length])) length++;
    return length;
}

size_t strcspn(const char *in, const char *reject)
{
    size_t length = 0;
    while (in[length] && !strchr(reject, in[length])) length++;
    return length;
}

char *strpbrk(const char *in, const char *accept)
{
    in += strcspn(in, accept);
    return *in ? (char *)in : NULL;
}

char *strstr(const char *in, const char *what)
{
    size_t length = strlen(what);
    for (;; in++)
    {
        if (strncmp(in, what, length) == 0) return (char *)in;
        if (!*in) return NULL;
    }
}

char *strtok(char *restrict in, const char *restrict separators)
{
    static _Thread_local char *next;
    if (in) next = in;
    if (!next) return NULL;
    next += strspn(next, separators);
    if (!*next) return next = NULL;
    char *token = next;
    next += strcspn(next, separators);
    if (*next) *next++ = 0;
    else next = NULL;
    return token;
}

char *strerror(int number)
{
    switch (number)
    {
    case 0: return "No error";
    case ENOENT: return "No such file or directory";
    case EIO: return "Input/output error";
    case EBADF: return "Bad file descriptor";
    case ENOMEM: return "Not enough memory";
    case EACCES: return "Permission denied";
    case EEXIST: return "File exists";
    case EINVAL: return "Invalid argument";
    case EDOM: return "Argument out of a function's domain";
    case ERANGE: return "Result out of range";
    case EILSEQ: return "Invalid byte sequence";
    default: return "Unknown error";
    }
}
