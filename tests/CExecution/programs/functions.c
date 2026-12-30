/* Functions: pointers to them, variadic ones, static objects, recursion through tables, several units (functions2.c). */
#include <stdarg.h>
#include <stddef.h>
#include "check.h"

extern int shared, table[];
typedef struct { int first, second; } Untagged;   /* the same type as the other unit's */
Untagged untagged(int);
extern const char *names[3];
int twice(int);
int counter(void);
struct Large { long long v[5]; };
struct Large made(int seed);
static int unit(void) { return 1; }
int other_unit(void);

typedef int (*Operation)(int, int);
static int add(int a, int b) { return a + b; }
static int subtract(int a, int b) { return a - b; }
static Operation choose(char c) { return c == '+' ? add : subtract; }
static const Operation operations[] = { add, subtract, &add };
static int apply(Operation f, int a, int b) { return f(a, b); }
static int old(a, f, c) int a; float f; char c; { return a + (int)f + c; }

static int sum(int count, ...)
{
    va_list list, copy;
    va_start(list, count);
    va_copy(copy, list);
    int total = 0;
    for (int i = 0; i < count; i++) total += va_arg(list, int);
    total += va_arg(copy, int);
    va_end(copy);
    va_end(list);
    return total;
}

struct Pair { int a; double b; short c; };

static double mixed(const char *kinds, ...)
{
    va_list list;
    double total = 0;
    va_start(list, kinds);
    for (; *kinds; kinds++)
        switch (*kinds)
        {
        case 'i': total += va_arg(list, int); break;
        case 'd': total += va_arg(list, double); break;
        case 'l': total += (double)va_arg(list, long long); break;
        case 'p': total += *va_arg(list, int *); break;
        case 's': { struct Pair p = va_arg(list, struct Pair); total += p.a + p.b + p.c; break; }
        }
    va_end(list);
    return total;
}

static int self(void) { return __func__[0] == 's' && __func__[3] == 'f' && sizeof __func__ == 5; }
static int next(void) { static int n = 5; return n++; }

static int *const pointer_to_shared = &shared;
static int *second = &table[1];
static struct { char tag; const char *text; int (*call)(int); } records[] = { { 'a', "one", twice }, { .text = "two" + 1, .tag = 'b' } };

int main(void)
{
    CHECK(shared == 42 && *pointer_to_shared == 42 && table[2] == 30 && *second == 20);
    CHECK(names[1][0] == 'b' && names[2] == NULL);
    CHECK(twice(21) == 42 && unit() == 1 && other_unit() == 2);
    CHECK(untagged(4).second == 5);
    CHECK(counter() == 1 && counter() == 2);
    CHECK(made(3).v[4] == 7);
    struct Large large = made(10);
    CHECK(large.v[0] == 10 && large.v[4] == 14);
    CHECK(choose('+')(3, 4) == 7 && (*choose('-'))(3, 4) == -1 && (***operations[1])(9, 1) == 8);
    CHECK(apply(add, 1, 2) == 3 && apply(operations[2], 5, 5) == 10);
    CHECK(choose('+') == add && choose('x') != add);
    CHECK(sum(3, 10, 20, 30) == 70);
    int five = 5;
    struct Pair pair = { 1, 0.5, 2 };
    CHECK(mixed("idlps", 1, 2.5, 1LL << 33, &five, pair) == 1 + 2.5 + 8589934592.0 + 5 + 3.5);
    CHECK(mixed("d", 1.5f) == 1.5 && mixed("") == 0);
    CHECK(old(1, 2.9, 'a') == 100);
    CHECK(self() && next() == 5 && next() == 6);
    CHECK(records[0].call(4) == 8 && records[0].text[2] == 'e' && records[1].text[0] == 'w' && records[1].call == 0);
    CHECK(_Generic(1.0f, double: 1, float: 2, default: 3) == 2 && _Generic("x", char *: 1, default: 2) == 1);
    _Static_assert(sizeof(struct Pair) == 24, "a pair's size");
    return 0;
}
