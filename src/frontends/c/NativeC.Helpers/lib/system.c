/* The system's command processor (C17 7.22.4.8).
   Defines: system. */
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <errno.h>

struct startup { unsigned int size; wchar_t *reserved, *desktop, *title; unsigned int x, y, width, height, columns, rows, fill, flags; unsigned short show, more; void *extra, *input, *output, *error; };
struct process { void *process, *thread; unsigned int process_id, thread_id; };

[[nc::import("kernel32")]] int CreateProcessW(const wchar_t *program, wchar_t *line, void *security, void *thread_security, int inherit, unsigned int flags, void *environment, const wchar_t *folder, struct startup *startup, struct process *process);
[[nc::import("kernel32")]] unsigned int WaitForSingleObject(void *handle, unsigned int milliseconds);
[[nc::import("kernel32")]] int GetExitCodeProcess(void *process, unsigned int *code);
[[nc::import("kernel32")]] int CloseHandle(void *handle);

wchar_t *__nc_wide(const char *text, size_t *length);

int system(const char *command)
{
    if (!command) return 1;
    const char *shell = getenv("COMSPEC");
    if (!shell) shell = "cmd.exe";
    /* /s: the first quote and the last are taken off, whatever is between them. */
    size_t size = strlen(shell) + strlen(command) + 16, length;
    char *line = malloc(size);
    if (!line) return -1;
    snprintf(line, size, "\"%s\" /s /c \"%s\"", shell, command);
    wchar_t *wide = __nc_wide(line, &length);
    free(line);
    struct startup startup = { .size = sizeof startup };
    struct process process;
    unsigned int code = (unsigned int)-1;
    fflush(NULL);
    if (wide && CreateProcessW(NULL, wide, NULL, NULL, 1, 0, NULL, NULL, &startup, &process))
    {
        WaitForSingleObject(process.process, 0xFFFFFFFF);
        GetExitCodeProcess(process.process, &code);
        CloseHandle(process.process);
        CloseHandle(process.thread);
    }
    else errno = ENOENT;
    free(wide);
    return (int)code;
}
