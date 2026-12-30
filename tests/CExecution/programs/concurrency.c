/* threads.h, signal.h, fenv.h, tgmath.h, and the ways a program ends. */
#include <threads.h>
#include <signal.h>
#include <fenv.h>
#include <tgmath.h>
#include <stdio.h>
#include <stdlib.h>
#include <errno.h>
#include "check.h"

static mtx_t lock;
static cnd_t ready;
static once_flag once = ONCE_FLAG_INIT;
static tss_t key;
static int total, made, destroyed, turn;
static thread_local int own = 0;

static void make(void) { made++; }
static void destroy(void *value) { mtx_lock(&lock); destroyed += *(int *)value; mtx_unlock(&lock); }

static int add(void *argument)
{
    static int values[8];
    int which = *(int *)argument;
    call_once(&once, make);
    values[which] = 1;
    if (tss_set(key, &values[which])) return -1;
    for (int i = 0; i < 20000; i++)
    {
        mtx_lock(&lock);
        mtx_lock(&lock);
        total++;
        mtx_unlock(&lock);
        mtx_unlock(&lock);
        own++;
    }
    errno = which;
    thrd_yield();
    if (errno != which || own != 20000 || tss_get(key) != &values[which]) return -2;
    if (which == 7) thrd_exit(70);
    return which * 10;
}

static mtx_t plain;

/* Two threads take turns, each waiting for the other. */
static int play(void *argument)
{
    int mine = *(int *)argument;
    mtx_lock(&plain);
    for (int i = 0; i < 500; i++)
    {
        while (turn % 2 != mine) if (cnd_wait(&ready, &plain)) return 1;
        turn++;
        cnd_broadcast(&ready);
    }
    mtx_unlock(&plain);
    return 0;
}

static int seen;
static void handler(int number) { seen += number; }
static void last(int number) { printf("aborting by %d\n", number); fflush(stdout); quick_exit(0); }
static void quick(void) { puts("quick exit"); fflush(stdout); }

int main(void)
{
    thrd_t threads[8];
    int numbers[8], result;
    CHECK(!mtx_init(&lock, mtx_plain | mtx_recursive) && !mtx_init(&plain, mtx_timed) && !cnd_init(&ready) && !tss_create(&key, destroy));
    for (int i = 0; i < 8; i++) { numbers[i] = i; CHECK(thrd_create(&threads[i], add, &numbers[i]) == thrd_success); }
    for (int i = 0; i < 8; i++) CHECK(thrd_join(threads[i], &result) == thrd_success && result == i * 10);
    CHECK(total == 160000 && made == 1 && destroyed == 8 && own == 0);
    for (int i = 0; i < 2; i++) CHECK(!thrd_create(&threads[i], play, &numbers[i]));
    for (int i = 0; i < 2; i++) CHECK(!thrd_join(threads[i], &result) && !result);
    CHECK(turn == 1000 && thrd_equal(thrd_current(), thrd_current()));
    struct timespec moment, before;
    timespec_get(&before, TIME_UTC);
    moment = before;
    moment.tv_nsec += 50000000;
    CHECK(!mtx_trylock(&plain) && cnd_timedwait(&ready, &plain, &moment) == thrd_timedout && mtx_timedlock(&plain, &moment) == thrd_timedout && !mtx_unlock(&plain));
    CHECK(!thrd_sleep(&(struct timespec){ 0, 1000000 }, NULL) && !timespec_get(&moment, 99));

    CHECK(signal(SIGTERM, handler) == SIG_DFL && !raise(SIGTERM) && seen == SIGTERM && signal(SIGTERM, SIG_IGN) == SIG_DFL && !raise(SIGTERM) && signal(99, handler) == SIG_ERR && errno == EINVAL);
    CHECK(fegetround() == FE_TONEAREST && !fesetround(FE_TONEAREST) && fesetround(12345) && !fetestexcept(FE_ALL_EXCEPT) && !feclearexcept(FE_ALL_EXCEPT));
    CHECK(sizeof(sin(1.0f)) == 4 && sizeof(sin(1)) == 8 && sizeof(pow(2.0f, 2)) == 8 && sizeof(pow(2.0f, 2.0f)) == 4 && sqrt(16) == 4 && fabs(-2.5f) == 2.5f && fma(2.0f, 3.0f, 1) == 7 && lround(2.5f) == 3);
    CHECK(!at_quick_exit(quick) && signal(SIGABRT, last) == SIG_DFL);
    abort();
}
