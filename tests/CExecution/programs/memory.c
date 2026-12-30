/* Pointers, arrays, structs, unions, bit-fields and their layout. */
#include <stddef.h>
#include "check.h"

struct Point { int x, y; };
struct Mixed { char c; double d; short s; };
union Word { unsigned whole; unsigned char bytes[4]; struct { unsigned short low, high; }; };
struct Bits { unsigned a : 3, b : 5; signed c : 4; unsigned : 0; unsigned d : 31; };
struct Node { int value; struct Node *next; };
struct Outer { struct Point p[2]; struct { int inner; }; union { int i; float f; }; };
#pragma pack(push, 1)
struct Packed { char c; int i; };
#pragma pack(pop)
struct Flexible { int count; short items[]; };

static struct Point moved(struct Point p, int by) { p.x += by; p.y += by; return p; }
static int total(int values[], int count) { int sum = 0; while (count-- > 0) sum += values[count]; return sum; }
static void swap(int *a, int *b) { int t = *a; *a = *b; *b = t; }

int main(void)
{
    int a[5] = { 1, 2, 3 }, *p = a;
    CHECK(sizeof a == 20 && a[4] == 0 && total(a, 5) == 6 && *(p + 2) == 3 && 1[a] == 2);
    p += 4;
    CHECK(p - a == 4 && p > a && &a[4] == p && *--p == 0 && p[-1] == 3);
    *p++ = 9;
    CHECK(a[3] == 9 && p == a + 4);
    swap(&a[0], a + 1);
    CHECK(a[0] == 2 && a[1] == 1);
    int grid[3][4] = { { 1, 2 }, { [2] = 7 }, 8, 9 };
    CHECK(sizeof grid == 48 && grid[0][1] == 2 && grid[1][2] == 7 && grid[2][0] == 8 && grid[2][1] == 9 && grid[2][3] == 0);
    int (*row)[4] = grid + 1;
    CHECK((*row)[2] == 7 && row[1][1] == 9 && (char *)(row + 1) - (char *)row == 16);
    struct Point q = { .y = 2, .x = 1 }, r = moved(q, 10);
    CHECK(q.x == 1 && r.x == 11 && r.y == 12 && moved(r, 1).y == 13);
    struct Point *at = &r;
    at->x = 5;
    q = *at;
    CHECK(q.x == 5 && (*at).y == 12);
    CHECK(sizeof(struct Mixed) == 24 && offsetof(struct Mixed, d) == 8 && offsetof(struct Mixed, s) == 16 && _Alignof(struct Mixed) == 8);
    CHECK(sizeof(struct Packed) == 5 && offsetof(struct Packed, i) == 1);
    struct Packed packed = { 1, 0x01020304 };
    CHECK(packed.i == 0x01020304);
    CHECK(sizeof(struct Flexible) == 4);
    union Word w = { 0x11223344 };
    CHECK(w.bytes[0] == 0x44 && w.high == 0x1122 && sizeof w == 4);
    w.low = 0xffff;
    CHECK(w.whole == 0x1122ffff);
    struct Bits b = { 5, 17, -3, 0x7fffffff };
    CHECK(b.a == 5 && b.b == 17 && b.c == -3 && b.d == 0x7fffffff && sizeof b == 8);
    b.a = 9;
    b.c = 7;
    CHECK(b.a == 1 && b.b == 17 && b.c == 7 && (b.c = 9) == -7 && ++b.a == 2 && (b.b += 20) == 5);
    struct Node third = { 3, 0 }, second = { 2, &third }, first = { 1, &second };
    int sum = 0;
    for (struct Node *n = &first; n; n = n->next) sum = sum * 10 + n->value;
    CHECK(sum == 123);
    struct Outer o = { { { 1, 2 }, 3, 4 }, 5, { .f = 1.0f } };
    CHECK(o.p[1].y == 4 && o.inner == 5 && o.i == 0x3f800000);
    struct Outer copy = o;
    copy.p[0].x = 100;
    CHECK(o.p[0].x == 1 && copy.inner == 5);
    struct Outer nested = { .p[1].x = 7, 8, .inner = 9 };
    CHECK(nested.p[1].x == 7 && nested.p[1].y == 8 && nested.inner == 9 && nested.p[0].x == 0);
    CHECK((struct Point){ 3, 4 }.y == 4 && total((int[]){ 1, 2, 3, 4 }, 4) == 10);
    char text[] = "ab" "cd", exact[2] = "xy", padded[6] = "z";
    CHECK(sizeof text == 5 && text[3] == 'd' && text[4] == 0 && exact[1] == 'y' && padded[0] == 'z' && padded[5] == 0);
    const char *s = "hello";
    CHECK(s[1] == 'e' && *(s + 5) == 0 && sizeof "hello" == 6 && "abc"[2] == 'c');
    CHECK(L"\u20ac"[0] == 0x20ac && sizeof(L'a') == sizeof(wchar_t) && u"x"[0] == 'x' && U'\U0001F600' == 0x1F600);
    void *v = &a[1];
    CHECK(*(int *)v == 1 && (v != 0) && !(v == NULL));
    size_t address = (size_t)v;
    CHECK((int *)address == a + 1);
    unsigned char bytes[8];
    *(long long *)bytes = 0x0102030405060708;
    CHECK(bytes[0] == 8 && bytes[7] == 1);
    return 0;
}
