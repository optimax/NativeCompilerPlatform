#ifndef _NC_STDIO_H
#define _NC_STDIO_H

/* C17 7.21, input and output. A text stream is as a binary one: lines end with \n on every system. */
#include <stddef.h>
#include <stdarg.h>

typedef struct __nc_file FILE;
typedef long long fpos_t;

#define EOF (-1)
#define BUFSIZ 4096
#define FOPEN_MAX 64
#define FILENAME_MAX 260
#define SEEK_SET 0
#define SEEK_CUR 1
#define SEEK_END 2
#define L_tmpnam 260
#define TMP_MAX 65535
#define _IOFBF 0
#define _IOLBF 1
#define _IONBF 2

extern FILE *const __nc_stdin, *const __nc_stdout, *const __nc_stderr;
#define stdin __nc_stdin
#define stdout __nc_stdout
#define stderr __nc_stderr

int remove(const char *name);
int rename(const char *from, const char *to);
FILE *tmpfile(void);
char *tmpnam(char *name);
FILE *freopen(const char *restrict name, const char *restrict mode, FILE *restrict stream);
void setbuf(FILE *restrict stream, char *restrict buffer);
int setvbuf(FILE *restrict stream, char *restrict buffer, int mode, size_t size);
int fgetpos(FILE *restrict stream, fpos_t *restrict position);
int fsetpos(FILE *stream, const fpos_t *position);
int fscanf(FILE *restrict stream, const char *restrict format, ...);
int scanf(const char *restrict format, ...);
int sscanf(const char *restrict text, const char *restrict format, ...);
int vfscanf(FILE *restrict stream, const char *restrict format, va_list arguments);
int vscanf(const char *restrict format, va_list arguments);
int vsscanf(const char *restrict text, const char *restrict format, va_list arguments);
int fclose(FILE *stream);
int fflush(FILE *stream);
FILE *fopen(const char *restrict name, const char *restrict mode);
int fprintf(FILE *restrict stream, const char *restrict format, ...);
int printf(const char *restrict format, ...);
int snprintf(char *restrict to, size_t size, const char *restrict format, ...);
int sprintf(char *restrict to, const char *restrict format, ...);
int vfprintf(FILE *restrict stream, const char *restrict format, va_list arguments);
int vprintf(const char *restrict format, va_list arguments);
int vsnprintf(char *restrict to, size_t size, const char *restrict format, va_list arguments);
int vsprintf(char *restrict to, const char *restrict format, va_list arguments);
int fgetc(FILE *stream);
char *fgets(char *restrict to, int size, FILE *restrict stream);
int fputc(int c, FILE *stream);
int fputs(const char *restrict text, FILE *restrict stream);
int getc(FILE *stream);
int getchar(void);
int putc(int c, FILE *stream);
int putchar(int c);
int puts(const char *text);
int ungetc(int c, FILE *stream);
size_t fread(void *restrict to, size_t size, size_t count, FILE *restrict stream);
size_t fwrite(const void *restrict from, size_t size, size_t count, FILE *restrict stream);
int fseek(FILE *stream, long offset, int from);
long ftell(FILE *stream);
void rewind(FILE *stream);
void clearerr(FILE *stream);
int feof(FILE *stream);
int ferror(FILE *stream);
void perror(const char *text);

#endif
