#ifndef _NC_SIGNAL_H
#define _NC_SIGNAL_H

/* C17 7.14, signals. Windows sends a program one of its own: SIGINT, for Ctrl+C; the others come of raise. */
typedef int sig_atomic_t;

#define SIG_DFL ((void (*)(int))0)
#define SIG_IGN ((void (*)(int))1)
#define SIG_ERR ((void (*)(int))-1)
#define SIGINT 2
#define SIGILL 4
#define SIGFPE 8
#define SIGSEGV 11
#define SIGTERM 15
#define SIGABRT 22

void (*signal(int number, void (*handler)(int)))(int);
int raise(int number);

#endif
