/* How a program starts and ends (C17 5.1.2.2, 7.22.4).
   Defines: __nc_start __nc_errno exit _Exit atexit getenv quick_exit at_quick_exit. */
#include <stdlib.h>
#include <errno.h>

#ifndef _WIN32
#error "the C library is for Windows only so far"
#endif

[[nc::import("kernel32")]] wchar_t *GetCommandLineW(void);
[[nc::import("kernel32")]] void ExitProcess(unsigned int code);
[[nc::import("kernel32")]] int WideCharToMultiByte(unsigned int page, unsigned int flags, const wchar_t *wide, int count, char *narrow, int size, const char *fallback, int *used);
[[nc::import("kernel32")]] int MultiByteToWideChar(unsigned int page, unsigned int flags, const char *narrow, int count, wchar_t *wide, int size);
[[nc::import("kernel32")]] unsigned int GetEnvironmentVariableW(const wchar_t *name, wchar_t *value, unsigned int size);

#define UTF8 65001

extern int __nc_main(int argc, char **argv);
extern void (*__nc_flush)(void);

_Thread_local int __nc_errno;

static void (*exits[32])(void), (**more)(void);
static int exit_count, more_size;

int atexit(void (*function)(void))
{
    if (exit_count < 32) { exits[exit_count++] = function; return 0; }
    if (exit_count - 32 == more_size)
    {
        int size = more_size ? more_size * 2 : 32;
        void (**larger)(void) = realloc(more, (size_t)size * sizeof *more);
        if (!larger) return -1;
        more = larger;
        more_size = size;
    }
    more[exit_count++ - 32] = function;
    return 0;
}

_Noreturn void _Exit(int status) { for (;;) ExitProcess((unsigned int)status); }

_Noreturn void exit(int status)
{
    /* The last registered first; one of them may register another. */
    while (exit_count > 0)
    {
        exit_count--;
        (exit_count < 32 ? exits[exit_count] : more[exit_count - 32])();
    }
    if (__nc_flush) __nc_flush();
    _Exit(status);
}

static void (*quick_exits[32])(void);
static int quick_count;

int at_quick_exit(void (*function)(void))
{
    if (quick_count == 32) return -1;
    quick_exits[quick_count++] = function;
    return 0;
}

_Noreturn void quick_exit(int status)
{
    while (quick_count > 0) quick_exits[--quick_count]();
    _Exit(status);
}

/* The command line in UTF-8 cut into arguments as Microsoft's C library cuts it: spaces and tabs end one outside quotes;
   2n backslashes before a quote are n, and one more is a quote itself; "" in quotes is a quote. */
static int cut(const char *line, char *text, char **argv)
{
    int argc = 0, quoted = 0;
    if (argv) argv[0] = text;
    argc++;
    for (; *line && (quoted || *line != ' ' && *line != '\t'); line++)
        if (*line == '"') quoted = !quoted;
        else *text++ = *line;
    *text++ = 0;
    for (;;)
    {
        while (*line == ' ' || *line == '\t') line++;
        if (!*line) return argc;
        if (argv) argv[argc] = text;
        argc++;
        quoted = 0;
        for (; *line && (quoted || *line != ' ' && *line != '\t'); )
        {
            int slashes = 0;
            while (*line == '\\') { slashes++; line++; }
            if (*line == '"')
            {
                for (int i = 0; i < slashes / 2; i++) *text++ = '\\';
                if (slashes % 2) *text++ = '"';
                else if (quoted && line[1] == '"') { *text++ = '"'; line++; }
                else quoted = !quoted;
                line++;
                continue;
            }
            while (slashes--) *text++ = '\\';
            if (*line && (quoted || *line != ' ' && *line != '\t')) *text++ = *line++;
        }
        *text++ = 0;
    }
}

int __nc_start(void)
{
    const wchar_t *wide = GetCommandLineW();
    int size = WideCharToMultiByte(UTF8, 0, wide, -1, NULL, 0, NULL, NULL);
    /* The arguments take no more than the line, and a zero for the first. */
    char *line = malloc((size_t)size), *text = malloc((size_t)size + 1);
    if (!line || !text) _Exit(3);
    WideCharToMultiByte(UTF8, 0, wide, -1, line, size, NULL, NULL);
    int argc = cut(line, text, NULL);
    char **argv = malloc(((size_t)argc + 1) * sizeof *argv);
    if (!argv) _Exit(3);
    cut(line, text, argv);
    argv[argc] = NULL;
    free(line);
    exit(__nc_main(argc, argv));
}

/* The value lives until the next call for the same thread. */
char *getenv(const char *name)
{
    static _Thread_local char *kept;
    int size = MultiByteToWideChar(UTF8, 0, name, -1, NULL, 0);
    wchar_t *wide = malloc((size_t)size * sizeof *wide), *value = NULL;
    char *found = NULL;
    if (wide)
    {
        MultiByteToWideChar(UTF8, 0, name, -1, wide, size);
        unsigned int length = GetEnvironmentVariableW(wide, NULL, 0);
        if (length && (value = malloc(length * sizeof *value)) != NULL)
        {
            GetEnvironmentVariableW(wide, value, length);
            int bytes = WideCharToMultiByte(UTF8, 0, value, -1, NULL, 0, NULL, NULL);
            if ((found = malloc((size_t)bytes)) != NULL) WideCharToMultiByte(UTF8, 0, value, -1, found, bytes, NULL, NULL);
        }
    }
    free(wide);
    free(value);
    if (!found) return NULL;
    free(kept);
    return kept = found;
}
