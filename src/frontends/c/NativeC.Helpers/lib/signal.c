/* Signals (C17 7.14), and a program's end by one.
   Defines: signal raise abort. */
#include <signal.h>
#include <stdlib.h>
#include <errno.h>

[[nc::import("kernel32")]] int SetConsoleCtrlHandler(int (*handler)(unsigned int), int add);

static void (*handlers[32])(int);

static int known(int number) { return number == SIGINT || number == SIGILL || number == SIGFPE || number == SIGSEGV || number == SIGTERM || number == SIGABRT; }

/* Windows calls this on a thread of its own. */
static int interrupted(unsigned int event)
{
    if (event > 1 || !handlers[SIGINT]) return 0;
    raise(SIGINT);
    return 1;
}

void (*signal(int number, void (*handler)(int)))(int)
{
    if (!known(number)) { errno = EINVAL; return SIG_ERR; }
    static int asked;
    if (number == SIGINT && !asked) asked = SetConsoleCtrlHandler(interrupted, 1);
    void (*before)(int) = handlers[number];
    handlers[number] = handler;
    return before;
}

int raise(int number)
{
    if (!known(number)) { errno = EINVAL; return -1; }
    void (*handler)(int) = handlers[number];
    if (handler == SIG_IGN) return 0;
    if (handler == SIG_DFL) _Exit(3);
    /* A handler is for one signal, as C has it: it sets itself again if it wants another. */
    handlers[number] = SIG_DFL;
    handler(number);
    return 0;
}

_Noreturn void abort(void)
{
    raise(SIGABRT);
    _Exit(3);
}
