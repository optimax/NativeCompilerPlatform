/* Declarations that are wrong. */
int twice; float twice;
int f(int); int f(char);
struct S { int a; int a; };
struct Missing whole;
int none[0];
unsigned float mixed;
_Static_assert(sizeof(int) == 5, "five");
enum { BIG = 0x100000000 };
typedef int T; int T;
struct S2 { int bits : 40; };
int n = 1; int copy = n;
int many[2] = { 1, 2, 3 };
struct Point { int x; } point = { .z = 1 };
int run(void) { return 1; } int run(void) { return 2; }
struct { int a; } one, two; struct { int a; } three; int take(void) { one = two; one = three; return 0; }
_Complex double z;
_Alignas(64) char wide;
int main(void) { int length = 3; int variable[length]; return 0; }
