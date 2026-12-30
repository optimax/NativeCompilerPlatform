/* Statements: loops, switch, goto, short circuits. */
#include "check.h"

static int calls;
static int called(int value) { calls++; return value; }

static int classify(int n)
{
    switch (n)
    {
    case 1: return 10;
    case 2:
    case 3: return 20;
    case -5: n = 7; /* falls through */
    case 7: return n * 10;
    case 100: case 200: case 300: case 400: case 500: return n / 100;
    default: return -1;
    }
}

/* Duff's device: a case inside a loop inside the switch. */
static int copied(char *to, const char *from, int count)
{
    int n = (count + 3) / 4, done = 0;
    switch (count % 4)
    {
    case 0: do { *to++ = *from++; done++;
    case 3:      *to++ = *from++; done++;
    case 2:      *to++ = *from++; done++;
    case 1:      *to++ = *from++; done++;
            } while (--n > 0);
    }
    return done;
}

static int fibonacci(int n) { return n < 2 ? n : fibonacci(n - 1) + fibonacci(n - 2); }

int main(void)
{
    int sum = 0;
    for (int i = 0; i < 10; i++) { if (i == 3) continue; if (i == 8) break; sum += i; }
    CHECK(sum == 25);
    int n = 0;
    while (n < 5) n++;
    do n += 10; while (n < 30);
    CHECK(n == 35);
    CHECK(classify(1) == 10 && classify(3) == 20 && classify(-5) == 70 && classify(7) == 70 && classify(400) == 4 && classify(500) == 5 && classify(6) == -1);
    switch (3) { int unused; default: unused = 1; n = unused; }
    CHECK(n == 1);
    switch (n) { }
    char from[] = "0123456789", to[12] = { 0 };
    CHECK(copied(to, from, 10) == 10 && to[0] == '0' && to[9] == '9' && to[10] == 0);
    calls = 0;
    CHECK(!(called(0) && called(1)) && calls == 1);
    CHECK((called(1) || called(1)) && calls == 2);
    CHECK((called(1) && called(0)) == 0 && calls == 4);
    int which = called(1) ? called(5) : called(6);
    CHECK(which == 5 && calls == 6);
    int again = 0;
retry:
    if (again++ < 3) goto retry;
    CHECK(again == 4);
    goto inside;
    {
        int skipped = 5;
        again = 100;
inside:
        skipped = 1;
        again += skipped;
    }
    CHECK(again == 5);
    for (int i = 0; i < 3; i++)
        for (int k = 0; ; k++) { if (k == i) goto next; sum++; if (k > 10) return __LINE__; next: if (k == i) break; }
    CHECK(sum == 28);
    int x = 0, y = 0;
    if (x) if (y) x = 1; else x = 2; else x = 3;
    CHECK(x == 3);
    CHECK(fibonacci(20) == 6765);
    switch (1ull << 40) { case 1ull << 40: y = 1; break; case 0: y = 2; }
    CHECK(y == 1);
    return 0;
}
