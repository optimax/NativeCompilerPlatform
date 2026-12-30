/* Threads (C17 7.26), over Windows' own.
   Defines: thrd_create thrd_current thrd_detach thrd_equal thrd_exit thrd_join thrd_sleep thrd_yield mtx_init mtx_destroy mtx_lock
   mtx_timedlock mtx_trylock mtx_unlock cnd_init cnd_destroy cnd_signal cnd_broadcast cnd_wait cnd_timedwait call_once tss_create
   tss_delete tss_get tss_set. */
#include <threads.h>
#include <stdlib.h>

[[nc::import("kernel32")]] void *CreateThread(void *security, size_t stack, unsigned int (*start)(void *), void *argument, unsigned int flags, unsigned int *id);
[[nc::import("kernel32")]] void ExitThread(unsigned int code);
[[nc::import("kernel32")]] unsigned int GetCurrentThreadId(void);
[[nc::import("kernel32")]] unsigned int WaitForSingleObject(void *handle, unsigned int milliseconds);
[[nc::import("kernel32")]] int GetExitCodeThread(void *thread, unsigned int *code);
[[nc::import("kernel32")]] int CloseHandle(void *handle);
[[nc::import("kernel32")]] void Sleep(unsigned int milliseconds);
[[nc::import("kernel32")]] int SwitchToThread(void);
[[nc::import("kernel32")]] void AcquireSRWLockExclusive(void **lock);
[[nc::import("kernel32")]] unsigned char TryAcquireSRWLockExclusive(void **lock);
[[nc::import("kernel32")]] void ReleaseSRWLockExclusive(void **lock);
[[nc::import("kernel32")]] int SleepConditionVariableSRW(void **condition, void **lock, unsigned int milliseconds, unsigned int flags);
[[nc::import("kernel32")]] void WakeConditionVariable(void **condition);
[[nc::import("kernel32")]] void WakeAllConditionVariable(void **condition);
[[nc::import("kernel32")]] int InitOnceExecuteOnce(void **once, int (*function)(void **, void *, void **), void *argument, void **context);

/* The values threads keep by key: a thread's own table, and the keys' destructors, which run as a thread of thrd_create ends. */
#define KEYS 128
static tss_dtor_t destructors[KEYS];
static unsigned char used[KEYS];
static void *keys_lock;
static _Thread_local void *values[KEYS];

int tss_create(tss_t *key, tss_dtor_t destructor)
{
    int result = thrd_error;
    AcquireSRWLockExclusive(&keys_lock);
    for (tss_t k = 0; k < KEYS && result; k++)
        if (!used[k]) { used[k] = 1; destructors[k] = destructor; *key = k; result = thrd_success; }
    ReleaseSRWLockExclusive(&keys_lock);
    return result;
}

void tss_delete(tss_t key)
{
    AcquireSRWLockExclusive(&keys_lock);
    if (key < KEYS) { used[key] = 0; destructors[key] = NULL; }
    ReleaseSRWLockExclusive(&keys_lock);
}

void *tss_get(tss_t key) { return key < KEYS ? values[key] : NULL; }
int tss_set(tss_t key, void *value) { if (key >= KEYS || !used[key]) return thrd_error; values[key] = value; return thrd_success; }

static void ending(void)
{
    for (int round = 0, again = 1; again && round < TSS_DTOR_ITERATIONS; round++)
    {
        again = 0;
        for (int k = 0; k < KEYS; k++)
        {
            void *value = values[k];
            tss_dtor_t destructor = destructors[k];
            values[k] = NULL;
            if (value && destructor) { destructor(value); again = 1; }
        }
    }
}

struct start { thrd_start_t function; void *argument; };

static unsigned int started(void *from)
{
    struct start start = *(struct start *)from;
    free(from);
    int result = start.function(start.argument);
    ending();
    return (unsigned int)result;
}

int thrd_create(thrd_t *thread, thrd_start_t function, void *argument)
{
    struct start *start = malloc(sizeof *start);
    if (!start) return thrd_nomem;
    *start = (struct start){ function, argument };
    thread->handle = CreateThread(NULL, 0, started, start, 0, &thread->id);
    if (thread->handle) return thrd_success;
    free(start);
    return thrd_error;
}

_Noreturn void thrd_exit(int result) { ending(); for (;;) ExitThread((unsigned int)result); }
thrd_t thrd_current(void) { return (thrd_t){ NULL, GetCurrentThreadId() }; }
int thrd_equal(thrd_t a, thrd_t b) { return a.id == b.id; }
int thrd_detach(thrd_t thread) { return CloseHandle(thread.handle) ? thrd_success : thrd_error; }
void thrd_yield(void) { SwitchToThread(); }

int thrd_join(thrd_t thread, int *result)
{
    unsigned int code = 0;
    if (WaitForSingleObject(thread.handle, 0xFFFFFFFF) || !GetExitCodeThread(thread.handle, &code)) return thrd_error;
    CloseHandle(thread.handle);
    if (result) *result = (int)code;
    return thrd_success;
}

int thrd_sleep(const struct timespec *time, struct timespec *rest)
{
    long long left = time->tv_sec * 1000 + (time->tv_nsec + 999999) / 1000000;
    for (; left > 0; left -= 1000000000) Sleep(left > 1000000000 ? 1000000000 : (unsigned int)left);
    if (rest) *rest = (struct timespec){ 0, 0 };
    return 0;
}

/* The milliseconds until a moment, none where it has passed. */
static long long until(const struct timespec *moment)
{
    struct timespec now;
    timespec_get(&now, TIME_UTC);
    long long left = (moment->tv_sec - now.tv_sec) * 1000 + (moment->tv_nsec - now.tv_nsec + 999999) / 1000000;
    return left > 0 ? left : 0;
}

/* A lock of Windows', which its thread may not take twice, and beside it who has it and how often, for recursive ones. Only the
   owner's own number can be equal to a thread's, so it is read without the lock. */
int mtx_init(mtx_t *mutex, int type) { *mutex = (mtx_t){ .type = type }; return thrd_success; }
void mtx_destroy(mtx_t *mutex) { (void)mutex; }

static int again(mtx_t *mutex)
{
    if (!(mutex->type & mtx_recursive) || mutex->owner != GetCurrentThreadId()) return 0;
    mutex->depth++;
    return 1;
}

static int taken(mtx_t *mutex) { mutex->owner = GetCurrentThreadId(); mutex->depth = 1; return thrd_success; }

int mtx_lock(mtx_t *mutex)
{
    if (again(mutex)) return thrd_success;
    AcquireSRWLockExclusive(&mutex->lock);
    return taken(mutex);
}

int mtx_trylock(mtx_t *mutex)
{
    if (again(mutex)) return thrd_success;
    return TryAcquireSRWLockExclusive(&mutex->lock) ? taken(mutex) : thrd_busy;
}

int mtx_timedlock(mtx_t *restrict mutex, const struct timespec *restrict moment)
{
    while (mtx_trylock(mutex) == thrd_busy)
    {
        if (!until(moment)) return thrd_timedout;
        Sleep(1);
    }
    return thrd_success;
}

int mtx_unlock(mtx_t *mutex)
{
    if (--mutex->depth > 0) return thrd_success;
    mutex->owner = 0;
    ReleaseSRWLockExclusive(&mutex->lock);
    return thrd_success;
}

int cnd_init(cnd_t *condition) { condition->waiting = NULL; return thrd_success; }
void cnd_destroy(cnd_t *condition) { (void)condition; }
int cnd_signal(cnd_t *condition) { WakeConditionVariable(&condition->waiting); return thrd_success; }
int cnd_broadcast(cnd_t *condition) { WakeAllConditionVariable(&condition->waiting); return thrd_success; }

static int waited(cnd_t *condition, mtx_t *mutex, unsigned int milliseconds)
{
    int depth = mutex->depth;
    mutex->owner = 0;
    int woken = SleepConditionVariableSRW(&condition->waiting, &mutex->lock, milliseconds, 0);
    taken(mutex);
    mutex->depth = depth;
    return woken;
}

int cnd_wait(cnd_t *condition, mtx_t *mutex) { return waited(condition, mutex, 0xFFFFFFFF) ? thrd_success : thrd_error; }

int cnd_timedwait(cnd_t *restrict condition, mtx_t *restrict mutex, const struct timespec *restrict moment)
{
    for (;;)
    {
        long long left = until(moment);
        if (waited(condition, mutex, left > 1000000000 ? 1000000000 : (unsigned int)left)) return thrd_success;
        if (!until(moment)) return thrd_timedout;
    }
}

static int first(void **once, void *function, void **context)
{
    (void)once;
    (void)context;
    (*(void (**)(void))function)();
    return 1;
}

void call_once(once_flag *flag, void (*function)(void)) { InitOnceExecuteOnce(&flag->state, first, &function, NULL); }
