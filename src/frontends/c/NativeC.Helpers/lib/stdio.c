/* Streams (C17 7.21). A stream's bytes are the file's: a line ends with \n on every system.
   Defines: __nc_stdin __nc_stdout __nc_stderr remove fclose fflush fopen fprintf printf vfprintf vprintf fgetc fgets fputc fputs
   getc getchar putc putchar puts ungetc fread fwrite fseek ftell rewind clearerr feof ferror perror rename tmpfile tmpnam freopen
   setbuf setvbuf fgetpos fsetpos. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <errno.h>

[[nc::import("kernel32")]] void *GetStdHandle(unsigned int which);
[[nc::import("kernel32")]] int WriteFile(void *handle, const void *from, unsigned int count, unsigned int *written, void *overlapped);
[[nc::import("kernel32")]] int ReadFile(void *handle, void *to, unsigned int count, unsigned int *read, void *overlapped);
[[nc::import("kernel32")]] void *CreateFileW(const wchar_t *name, unsigned int access, unsigned int share, void *security, unsigned int creation, unsigned int flags, void *template);
[[nc::import("kernel32")]] int CloseHandle(void *handle);
[[nc::import("kernel32")]] int DeleteFileW(const wchar_t *name);
[[nc::import("kernel32")]] int MoveFileExW(const wchar_t *from, const wchar_t *to, unsigned int flags);
[[nc::import("kernel32")]] unsigned int GetTempPathW(unsigned int size, wchar_t *path);
[[nc::import("kernel32")]] unsigned int GetTempFileNameW(const wchar_t *folder, const wchar_t *prefix, unsigned int unique, wchar_t *name);
[[nc::import("kernel32")]] int WideCharToMultiByte(unsigned int page, unsigned int flags, const wchar_t *wide, int count, char *narrow, int size, const char *fallback, int *used);
[[nc::import("kernel32")]] int SetFilePointerEx(void *handle, long long distance, long long *position, unsigned int from);
[[nc::import("kernel32")]] unsigned int GetLastError(void);
[[nc::import("kernel32")]] unsigned int GetFileType(void *handle);
[[nc::import("kernel32")]] int MultiByteToWideChar(unsigned int page, unsigned int flags, const char *narrow, int count, wchar_t *wide, int size);

struct sink { void (*put)(void *to, const char *text, size_t count); void *to; char *memory; size_t size; long long length; };
int __nc_format(struct sink *s, const char *format, va_list arguments);

enum { READS = 1, WRITES = 2, APPENDS = 4, AT_END = 8, FAILED = 16, LINES = 32, UNBUFFERED = 64, WRITING = 128, KNOWN = 256, OWNED = 512 };

struct __nc_file
{
    void *handle;
    int flags;
    /* The buffer holds what was read and not taken, from at to count, or what was written and not sent, up to count. */
    int at, count, pushed;
    struct __nc_file *next;
    char buffer[BUFSIZ];
};

static struct __nc_file in = { .flags = READS, .pushed = EOF }, out = { .flags = WRITES, .pushed = EOF }, err = { .flags = WRITES | UNBUFFERED, .pushed = EOF };
FILE *const __nc_stdin = &in, *const __nc_stdout = &out, *const __nc_stderr = &err;
static struct __nc_file *open_files;

static void flush_all(void)
{
    fflush(&out);
    for (struct __nc_file *f = open_files; f; f = f->next) fflush(f);
}

/* What exit calls: here, so that a program without streams has none of them. */
void (*__nc_flush)(void) = flush_all;

/* The standard streams' handles are asked for at their first use; a console's output is sent line by line. */
static void *handle_of(FILE *f)
{
    if (!(f->flags & KNOWN))
    {
        f->flags |= KNOWN;
        if (f == &in || f == &out || f == &err)
        {
            f->handle = GetStdHandle(f == &in ? -10u : f == &out ? -11u : -12u);
            if (f == &out && GetFileType(f->handle) == 2) f->flags |= LINES;
        }
    }
    return f->handle;
}

static int failed(FILE *f, int number)
{
    f->flags |= FAILED;
    errno = number;
    return EOF;
}

static int send(FILE *f, const char *from, size_t count)
{
    if (f->flags & APPENDS) SetFilePointerEx(handle_of(f), 0, NULL, 2);
    while (count)
    {
        unsigned int written = 0, some = count > 1 << 30 ? 1u << 30 : (unsigned int)count;
        if (!WriteFile(handle_of(f), from, some, &written, NULL) || !written) return failed(f, EIO);
        from += written;
        count -= written;
    }
    return 0;
}

int fflush(FILE *f)
{
    if (!f) { flush_all(); return 0; }
    if (!(f->flags & WRITING)) return 0;
    int count = f->count;
    f->count = f->at = 0;
    return count ? send(f, f->buffer, (size_t)count) : 0;
}

/* Turns a stream to writing: what was read ahead is given back to the file. */
static int writes(FILE *f)
{
    if (f->flags & WRITING) return 1;
    if (!(f->flags & WRITES)) { failed(f, EBADF); return 0; }
    if (f->count > f->at) SetFilePointerEx(handle_of(f), f->at - f->count, NULL, 1);
    f->at = f->count = 0;
    f->pushed = EOF;
    f->flags |= WRITING;
    handle_of(f);
    return 1;
}

static void put(void *stream, const char *text, size_t count)
{
    FILE *f = stream;
    if (!count || !writes(f)) return;
    if (f->flags & UNBUFFERED) { send(f, text, count); return; }
    if (count > BUFSIZ - (size_t)f->count) fflush(f);
    if (count >= BUFSIZ) { send(f, text, count); return; }
    memcpy(f->buffer + f->count, text, count);
    f->count += (int)count;
    if (f->flags & LINES && memchr(text, '\n', count)) fflush(f);
}

size_t fwrite(const void *restrict from, size_t size, size_t count, FILE *restrict f)
{
    if (!size || !count) return 0;
    int before = f->flags & FAILED;
    f->flags &= ~FAILED;
    put(f, from, size * count);
    int now = f->flags & FAILED;
    f->flags |= before;
    return now ? 0 : count;
}

int fputc(int c, FILE *f)
{
    char one = (char)c;
    return fwrite(&one, 1, 1, f) ? (unsigned char)c : EOF;
}

int putc(int c, FILE *f) { return fputc(c, f); }
int putchar(int c) { return fputc(c, stdout); }

int fputs(const char *restrict text, FILE *restrict f)
{
    size_t length = strlen(text);
    return !length || fwrite(text, 1, length, f) ? 0 : EOF;
}

int puts(const char *text) { return fputs(text, stdout) == EOF ? EOF : fputc('\n', stdout) == EOF ? EOF : 0; }

int vfprintf(FILE *restrict f, const char *restrict format, va_list arguments)
{
    /* Unbuffered output is sent once for each call, not for each part. */
    int unbuffered = f->flags & UNBUFFERED, before = f->flags & FAILED;
    f->flags &= ~(UNBUFFERED | FAILED);
    struct sink s = { .put = put, .to = f };
    int length = __nc_format(&s, format, arguments);
    if (unbuffered) { fflush(f); f->flags |= UNBUFFERED; }
    if (f->flags & FAILED) length = -1;
    f->flags |= before;
    return length;
}

int vprintf(const char *restrict format, va_list arguments) { return vfprintf(stdout, format, arguments); }

int fprintf(FILE *restrict f, const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int length = vfprintf(f, format, arguments);
    va_end(arguments);
    return length;
}

int printf(const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int length = vfprintf(stdout, format, arguments);
    va_end(arguments);
    return length;
}

/* Whether the buffer has a byte to take, read from the file where it was empty. */
static int filled(FILE *f)
{
    if (f->flags & WRITING) { fflush(f); f->flags &= ~WRITING; }
    if (f->at < f->count) return 1;
    if (!(f->flags & READS)) { failed(f, EBADF); return 0; }
    /* What was asked for on the console is seen before its answer is waited for. */
    if (f == &in) fflush(&out);
    unsigned int read = 0;
    f->at = f->count = 0;
    /* 109: the pipe's other end is closed, which is its end. */
    if (!ReadFile(handle_of(f), f->buffer, BUFSIZ, &read, NULL) && GetLastError() != 109) { failed(f, EIO); return 0; }
    f->count = (int)read;
    if (!read) f->flags |= AT_END;
    return read != 0;
}

int fgetc(FILE *f)
{
    if (f->pushed != EOF) { int c = f->pushed; f->pushed = EOF; return c; }
    return filled(f) ? (unsigned char)f->buffer[f->at++] : EOF;
}

int getc(FILE *f) { return fgetc(f); }
int getchar(void) { return fgetc(stdin); }

int ungetc(int c, FILE *f)
{
    if (c == EOF || f->pushed != EOF) return EOF;
    f->flags &= ~AT_END;
    return f->pushed = (unsigned char)c;
}

char *fgets(char *restrict to, int size, FILE *restrict f)
{
    int count = 0, c = 0;
    while (count < size - 1 && c != '\n' && (c = fgetc(f)) != EOF) to[count++] = (char)c;
    if (!count) return NULL;
    to[count] = 0;
    return to;
}

size_t fread(void *restrict to, size_t size, size_t count, FILE *restrict f)
{
    size_t wanted = size * count, got = 0;
    char *t = to;
    if (!wanted) return 0;
    if (f->pushed != EOF) t[got++] = (char)fgetc(f);
    while (got < wanted && filled(f))
    {
        size_t some = (size_t)(f->count - f->at);
        if (some > wanted - got) some = wanted - got;
        memcpy(t + got, f->buffer + f->at, some);
        f->at += (int)some;
        got += some;
    }
    return got / size;
}

/* A name in UTF-8 as Windows takes it; the caller frees it. */
static wchar_t *wide(const char *name)
{
    int size = MultiByteToWideChar(65001, 0, name, -1, NULL, 0);
    wchar_t *text = malloc((size_t)size * sizeof *text);
    if (text) MultiByteToWideChar(65001, 0, name, -1, text, size);
    return text;
}

static int error_number(void)
{
    switch (GetLastError())
    {
    case 2: case 3: case 123: return ENOENT;
    case 5: case 32: return EACCES;
    case 80: case 183: return EEXIST;
    default: return EIO;
    }
}

/* A file opened by a mode's letters: its handle, and the stream's flags. */
static void *opened(const char *name, const char *mode, int *result)
{
    int flags = mode[0] == 'r' ? READS : mode[0] == 'w' ? WRITES : mode[0] == 'a' ? WRITES | APPENDS : 0, exclusive = 0;
    if (!flags) { errno = EINVAL; return NULL; }
    for (const char *m = mode + 1; *m; m++)
        if (*m == '+') flags |= READS | WRITES;
        else if (*m == 'x') exclusive = 1;
    wchar_t *path = wide(name);
    if (!path) return NULL;
    /* Opened, created or cut as the mode's letter says; shared with other readers and writers. */
    unsigned int creation = exclusive ? 1 : mode[0] == 'r' ? 3 : mode[0] == 'w' ? 2 : 4;
    void *handle = CreateFileW(path, (flags & READS ? 0x80000000u : 0) | (flags & WRITES ? 0x40000000u : 0), 3, NULL, creation, 128, NULL);
    free(path);
    if (handle == (void *)-1) { errno = error_number(); return NULL; }
    *result = flags | KNOWN;
    return handle;
}

static FILE *streamed(void *handle, int flags)
{
    FILE *f = malloc(sizeof *f);
    if (!f) { CloseHandle(handle); return NULL; }
    f->handle = handle;
    f->flags = flags | OWNED;
    f->at = f->count = 0;
    f->pushed = EOF;
    f->next = open_files;
    return open_files = f;
}

FILE *fopen(const char *restrict name, const char *restrict mode)
{
    int flags;
    void *handle = opened(name, mode, &flags);
    return handle ? streamed(handle, flags) : NULL;
}

/* The stream on another file; one of the standard streams stays what stdin, stdout and stderr name. */
FILE *freopen(const char *restrict name, const char *restrict mode, FILE *restrict f)
{
    int flags;
    fflush(f);
    /* Another mode of the same file, which C leaves to the library, is refused. */
    if (!name) { errno = EINVAL; return NULL; }
    void *handle = opened(name, mode, &flags);
    CloseHandle(handle_of(f));
    if (!handle) { f->flags &= ~(READS | WRITES); return NULL; }
    f->handle = handle;
    f->flags = flags | f->flags & OWNED;
    f->at = f->count = 0;
    f->pushed = EOF;
    return f;
}

/* A new empty file's name in the system's folder for them. */
static int temporary(wchar_t name[260])
{
    wchar_t folder[262];
    unsigned int length = GetTempPathW(262, folder);
    if (length && length < 246 && GetTempFileNameW(folder, L"nc", 0, name)) return 1;
    errno = error_number();
    return 0;
}

FILE *tmpfile(void)
{
    wchar_t name[260];
    if (!temporary(name)) return NULL;
    /* Opened anew, to be deleted as it is closed, however the program ends. */
    void *handle = CreateFileW(name, 0xC0010000u, 0, NULL, 2, 0x04000100u, NULL);
    if (handle == (void *)-1) { errno = error_number(); return NULL; }
    return streamed(handle, READS | WRITES | KNOWN);
}

char *tmpnam(char *name)
{
    static char kept[L_tmpnam];
    wchar_t wide_name[260];
    if (!temporary(wide_name)) return NULL;
    DeleteFileW(wide_name);
    if (!name) name = kept;
    return WideCharToMultiByte(65001, 0, wide_name, -1, name, L_tmpnam, NULL, NULL) ? name : NULL;
}

/* A file of the new name is replaced, as on other systems. */
int rename(const char *from, const char *to)
{
    wchar_t *a = wide(from), *b = wide(to);
    int done = a && b && MoveFileExW(a, b, 3);
    if (a && b && !done) errno = error_number();
    free(a);
    free(b);
    return done ? 0 : -1;
}

/* The buffer is always the stream's own: a program's is not used, only when it is sent. */
int setvbuf(FILE *restrict f, char *restrict buffer, int mode, size_t size)
{
    (void)buffer;
    (void)size;
    if (mode < _IOFBF || mode > _IONBF) return -1;
    fflush(f);
    handle_of(f);
    f->flags = f->flags & ~(LINES | UNBUFFERED) | (mode == _IOLBF ? LINES : mode == _IONBF ? UNBUFFERED : 0);
    return 0;
}

void setbuf(FILE *restrict f, char *restrict buffer) { setvbuf(f, buffer, buffer ? _IOFBF : _IONBF, BUFSIZ); }

int fclose(FILE *f)
{
    int result = fflush(f);
    if (!CloseHandle(handle_of(f))) result = EOF;
    if (!(f->flags & OWNED)) return result;
    for (struct __nc_file **at = &open_files; *at; at = &(*at)->next)
        if (*at == f) { *at = f->next; break; }
    free(f);
    return result;
}

int remove(const char *name)
{
    wchar_t *path = wide(name);
    int done = path && DeleteFileW(path);
    if (path && !done) errno = error_number();
    free(path);
    return done ? 0 : -1;
}

static int moved(FILE *f, long long distance, int from)
{
    if (fflush(f)) return -1;
    /* From here is from where the program is, not from where the file was read to. */
    if (from == SEEK_CUR && !(f->flags & WRITING)) distance -= f->count - f->at + (f->pushed != EOF);
    if (from < SEEK_SET || from > SEEK_END || !SetFilePointerEx(handle_of(f), distance, NULL, (unsigned int)from)) { errno = EINVAL; return -1; }
    f->at = f->count = 0;
    f->pushed = EOF;
    f->flags &= ~(AT_END | WRITING);
    return 0;
}

int fseek(FILE *f, long offset, int from) { return moved(f, offset, from); }

int fgetpos(FILE *restrict f, fpos_t *restrict position)
{
    long long at;
    if (!SetFilePointerEx(handle_of(f), 0, &at, 1)) { errno = EINVAL; return -1; }
    *position = f->flags & WRITING ? at + f->count : at - (f->count - f->at) - (f->pushed != EOF);
    return 0;
}

int fsetpos(FILE *f, const fpos_t *position) { return moved(f, *position, SEEK_SET); }

long ftell(FILE *f)
{
    fpos_t position;
    if (fgetpos(f, &position)) return -1;
    if (position > 2147483647 && sizeof(long) == 4) { errno = ERANGE; return -1; }
    return (long)position;
}

void rewind(FILE *f) { fseek(f, 0, SEEK_SET); clearerr(f); }
void clearerr(FILE *f) { f->flags &= ~(AT_END | FAILED); }
int feof(FILE *f) { return (f->flags & AT_END) != 0; }
int ferror(FILE *f) { return (f->flags & FAILED) != 0; }

void perror(const char *text)
{
    int number = errno;
    if (text && *text) fprintf(stderr, "%s: %s\n", text, strerror(number));
    else fprintf(stderr, "%s\n", strerror(number));
}
