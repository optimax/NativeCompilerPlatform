/* functions.c's other unit. */
typedef struct { int first, second; } Untagged;
Untagged untagged(int n) { Untagged u = { n, n + 1 }; return u; }
int shared = 42;
int table[] = { 10, 20, 30 };
const char *names[3] = { "a", "b" };
int twice(int n) { return n * 2; }
int counter(void) { static int count; return ++count; }
struct Large { long long v[5]; };
struct Large made(int seed) { struct Large l; for (int i = 0; i < 5; i++) l.v[i] = seed + i; return l; }
static int unit(void) { return 2; }
int other_unit(void) { return unit(); }
