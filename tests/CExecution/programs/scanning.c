/* scanf's family, and the streams' other functions. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <inttypes.h>
#include <wchar.h>
#include <errno.h>
#include "check.h"

int main(void)
{
    int a = 0, b = 0, c = 0;
    char word[20], other[20];
    double real;
    float small;
    CHECK(sscanf(" 12 -34,0x1F", "%d%d , %i", &a, &b, &c) == 3 && a == 12 && b == -34 && c == 31);
    CHECK(sscanf("017 z", "%i%d", &a, &b) == 1 && a == 15 && sscanf("", "%d", &a) == EOF && sscanf("x", "%d", &a) == 0 && sscanf("  ", "%s", word) == EOF);
    CHECK(sscanf("hello world", "%4s%s %*s", word, other) == 2 && !strcmp(word, "hell") && !strcmp(other, "o"));
    CHECK(sscanf("abc123;rest", "%[a-z]%[^;];%s", word, other, word + 10) == 3 && !strcmp(word, "abc") && !strcmp(other, "123") && !strcmp(word + 10, "rest"));
    CHECK(sscanf("]-x", "%[]-]%n", word, &a) == 1 && !strcmp(word, "]-") && a == 2);
    CHECK(sscanf("1.5e3 -.25 0x1.8p1 inf", "%lf %f %lf %lf", &real, &small, &real, &real) == 4 && small == -0.25f && real > 1e308);
    CHECK(sscanf("1e+", "%lf", &real) == 0 && sscanf("12345", "%2lf%d", &real, &a) == 2 && real == 12 && a == 345 && sscanf(".", "%lf", &real) == 0);
    unsigned char tiny;
    short brief;
    long long wide;
    void *pointer;
    CHECK(sscanf("300 70000 9223372036854775807 0xff", "%hhu %hd %lld %p", &tiny, &brief, &wide, &pointer) == 4 && tiny == 44 && brief == 4464 && wide == INT64_MAX && pointer == (void *)255);
    CHECK(sscanf("a b", "%c%c%c", word, word + 1, word + 2) == 3 && word[1] == ' ' && sscanf("ab", "%3c", word) <= 0 && sscanf("5%", "%d%%%n", &a, &b) == 1 && b == 2);
    wchar_t text[10];
    CHECK(sscanf("\xe2\x82\xac\xf0\x9f\x98\x80 x", "%ls %n", text, &a) == 1 && text[0] == 0x20ac && !wcscmp(text + 1, L"\U0001F600") && a == 8);
    uint64_t large;
    char printed[40];
    CHECK(sscanf("deadbeefcafe", "%" SCNx64, &large) == 1 && large == 0xdeadbeefcafe && snprintf(printed, sizeof printed, "%" PRId8 " %" PRIu64 " %" PRIXMAX, (int8_t)-5, UINT64_MAX, (uintmax_t)255) == 26 && !strcmp(printed, "-5 18446744073709551615 FF"));

    FILE *file = tmpfile();
    CHECK(file && fputs("10 20x30", file) >= 0);
    rewind(file);
    fpos_t start;
    CHECK(!fgetpos(file, &start) && fscanf(file, "%d%d", &a, &b) == 2 && b == 20 && fgetc(file) == 'x' && !fsetpos(file, &start) && fscanf(file, "%d", &a) == 1 && a == 10 && !fclose(file));
    char name[L_tmpnam], renamed[L_tmpnam + 8];
    CHECK(tmpnam(name) && (file = fopen(name, "wx")) && !setvbuf(file, NULL, _IONBF, 0) && fputs("one", file) >= 0);
    FILE *same = fopen(name, "r");
    CHECK(same && fgets(word, sizeof word, same) && !strcmp(word, "one") && !fclose(same) && (file = freopen(name, "r", file)) && fgetc(file) == 'o' && !fclose(file));
    snprintf(renamed, sizeof renamed, "%s.new", name);
    CHECK(!rename(name, renamed) && !fopen(name, "r") && errno == ENOENT && !remove(renamed));
    CHECK(!aligned_alloc(3, 8) && (pointer = aligned_alloc(16, 32)) && (uintptr_t)pointer % 16 == 0);
    free(pointer);
    CHECK(system(NULL) && system("exit 7") == 7);
    CHECK(imaxdiv(-7, 2).rem == -1 && strtoimax("-9", NULL, 10) == -9);
    return 0;
}
