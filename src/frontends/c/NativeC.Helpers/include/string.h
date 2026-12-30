#ifndef _NC_STRING_H
#define _NC_STRING_H

/* C17 7.24, strings and memory. */
#include <stddef.h>

void *memcpy(void *restrict to, const void *restrict from, size_t count);
void *memmove(void *to, const void *from, size_t count);
char *strcpy(char *restrict to, const char *restrict from);
char *strncpy(char *restrict to, const char *restrict from, size_t count);
char *strcat(char *restrict to, const char *restrict from);
char *strncat(char *restrict to, const char *restrict from, size_t count);
int memcmp(const void *a, const void *b, size_t count);
int strcmp(const char *a, const char *b);
int strcoll(const char *a, const char *b);
int strncmp(const char *a, const char *b, size_t count);
size_t strxfrm(char *restrict to, const char *restrict from, size_t count);
void *memchr(const void *in, int value, size_t count);
char *strchr(const char *in, int value);
size_t strcspn(const char *in, const char *reject);
char *strpbrk(const char *in, const char *accept);
char *strrchr(const char *in, int value);
size_t strspn(const char *in, const char *accept);
char *strstr(const char *in, const char *what);
char *strtok(char *restrict in, const char *restrict separators);
void *memset(void *to, int value, size_t count);
char *strerror(int number);
size_t strlen(const char *text);

#endif
