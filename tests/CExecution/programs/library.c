/* The C library's strings, characters, integers, memory, sorting and files. */
#include <assert.h>
#include <ctype.h>
#include <errno.h>
#include <limits.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include "check.h"

static int by_value(const void *a, const void *b) { int x = *(const int *)a, y = *(const int *)b; return (x > y) - (x < y); }
static int is(const char *expected, const char *format, ...)
{
    char text[200];
    va_list list;
    va_start(list, format);
    int length = vsnprintf(text, sizeof text, format, list);
    va_end(list);
    return length == (int)strlen(expected) && !strcmp(text, expected);
}
static void first(void) { puts("registered first, called last"); }
static void second(void) { puts("registered second, called first"); }

int main(int argc, char **argv)
{
    CHECK(argc == 1 && argv[0] && !argv[1]);
    char text[40] = "abc";
    CHECK(strlen(text) == 3 && !strcmp(strcat(text, "def"), "abcdef") && !strcmp(strncat(text, "ghi", 2), "abcdefgh"));
    CHECK(strcmp("a", "b") < 0 && strcmp("b", "a") > 0 && strcmp("\xff", "a") > 0 && !strncmp("abx", "aby", 2) && strncmp("abx", "aby", 3) < 0);
    CHECK(strchr(text, 'c') == text + 2 && strchr(text, 0) == text + 8 && !strchr(text, 'z') && strrchr("abab", 'a')[1] == 'b' && strstr(text, "def") == text + 3 && !strstr(text, "dx") && strstr(text, "") == text);
    CHECK(strspn("aabbc", "ab") == 4 && strcspn("hello, world", ", ") == 5 && *strpbrk("x=1;", ";=") == '=');
    memmove(text + 1, text, 5);
    CHECK(!strcmp(text, "aabcdegh") && !memcmp(memset(text, 'x', 2), "xxb", 3) && memchr("a\0b", 'b', 3) && !memchr("abc", 'd', 3));
    memmove(text, text + 1, 5);
    CHECK(!strcmp(text, "xbcdeegh"));
    memset(text, 'y', 9);
    strncpy(text, "ab", 5);
    CHECK(text[1] == 'b' && !text[2] && !text[4] && text[5] == 'y');
    char list[] = ",a,,b c,";
    CHECK(!strcmp(strtok(list, ", "), "a") && !strcmp(strtok(NULL, ", "), "b") && !strcmp(strtok(NULL, ", "), "c") && !strtok(NULL, ", ") && !strtok(NULL, ", "));
    CHECK(isalpha('q') && !isalpha('1') && isspace('\n') && ispunct('!') && !ispunct(' ') && isxdigit('F') && toupper('q') == 'Q' && tolower('1') == '1' && !isalpha(0xe9));
    char *end;
    CHECK(strtol(" -42x", &end, 10) == -42 && *end == 'x' && strtol("0x1F", NULL, 0) == 31 && strtol("017", NULL, 0) == 15 && strtol("zz", NULL, 36) == 1295 && atoi("12") == 12);
    CHECK(strtol("none", &end, 10) == 0 && *end == 'n' && strtol("0xg", &end, 16) == 0 && *end == 'x');
    errno = 0;
    CHECK(strtoll("9223372036854775807", NULL, 10) == LLONG_MAX && !errno && strtoll("-9223372036854775808", NULL, 10) == LLONG_MIN && !errno);
    CHECK(strtoll("9223372036854775808", NULL, 10) == LLONG_MAX && errno == ERANGE && strtoull("-1", NULL, 10) == ULLONG_MAX && strtoull("18446744073709551616", NULL, 10) == ULLONG_MAX);
    CHECK(div(-7, 2).quot == -3 && div(-7, 2).rem == -1 && llabs(-5) == 5);
    enum { COUNT = 1000 };
    int *numbers = malloc(COUNT * sizeof *numbers), key = 500;
    CHECK(numbers && (uintptr_t)numbers % 8 == 0);
    srand(7);
    for (int i = 0; i < COUNT; i++) numbers[i] = i;
    for (int i = COUNT - 1; i > 0; i--) { int k = rand() % (i + 1), t = numbers[i]; numbers[i] = numbers[k]; numbers[k] = t; }
    qsort(numbers, COUNT, sizeof *numbers, by_value);
    for (int i = 0; i < COUNT; i++) CHECK(numbers[i] == i);
    CHECK(bsearch(&key, numbers, COUNT, sizeof *numbers, by_value) == numbers + 500 && !bsearch(&(int){ 1000 }, numbers, COUNT, sizeof *numbers, by_value));
    numbers = realloc(numbers, 2 * COUNT * sizeof *numbers);
    CHECK(numbers && numbers[999] == 999);
    free(numbers);
    free(NULL);
    char *zeros = calloc(100, 3);
    CHECK(zeros && !zeros[0] && !zeros[299]);
    free(zeros);
    CHECK(!calloc(SIZE_MAX / 2, 3) && errno == ENOMEM);
    CHECK(is("[  42] [42  ] [0042] [+42] [ 42] [-1]", "[%4d] [%-4d] [%04d] [%+d] [% d] [%d]", 42, 42, 42, 42, 42, -1));
    CHECK(is("ff FF 0xff 010 0 [] [00005] [  007]", "%x %X %#x %#o %#x [%.0d] [%.5d] [%5.3d]", 255, 255, 255, 8, 0, 0, 5, 7));
    CHECK(is("-2147483648 4294967295 18446744073709551615 -1 255 -128", "%d %u %llu %hhd %hhu %hhd", INT_MIN, UINT_MAX, ULLONG_MAX, 255, 255, 128));
    CHECK(is("a[  abc][abc  ][ab][%][(null)]", "%c[%5s][%-5s][%.2s][%%][%s]", 'a', "abc", "abc", "abc", (char *)0));
    CHECK(is("[   7][7   ][1.5]", "[%*d][%*d][%.*f]", 4, 7, -4, 7, 1, 1.5));
    CHECK(is("inf -INF nan [  inf]", "%f %F %g [%05f]", 1e308 * 10, -1e308 * 10, strtod("nan", NULL), 1e308 * 10));
    CHECK(is("0x1.8p+1 0x0.0000000000001p-1022 0x1.00p+0 0X1.999999999999AP-4", "%a %a %.2a %A", 3.0, 0x1p-1074, 1.0, 0.1));
    CHECK(is("\xe2\x82\xac [\xe2\x82\xac ]", "%ls [%-4.3ls]", L"\u20ac", L"\u20ac\u20ac"));
    int so_far;
    CHECK(is("12345", "123%n45", &so_far) && so_far == 3);
    char small[4];
    CHECK(snprintf(small, sizeof small, "%d", 123456) == 6 && !strcmp(small, "123") && snprintf(NULL, 0, "%s", "four") == 4);
    const char *name = "library-\xc3\xa9.tmp";
    FILE *file = fopen(name, "w+x");
    CHECK(file && fprintf(file, "line %d\n", 1) == 7 && fputs("line 2\nrest", file) >= 0 && ftell(file) == 18);
    rewind(file);
    char line[20];
    CHECK(fgets(line, sizeof line, file) && !strcmp(line, "line 1\n") && ftell(file) == 7 && fgetc(file) == 'l' && ungetc('L', file) == 'L' && ftell(file) == 7);
    CHECK(fgets(line, 4, file) && !strcmp(line, "Lin") && !fseek(file, 2, SEEK_CUR) && fread(line, 1, 20, file) == 6 && feof(file) && !memcmp(line, "2\nrest", 6));
    CHECK(!fseek(file, -4, SEEK_END) && fputc('R', file) == 'R' && !fseek(file, 14, SEEK_SET) && fgetc(file) == 'R' && fclose(file) == 0);
    CHECK((file = fopen(name, "a")) && fwrite("!", 1, 1, file) == 1 && !fclose(file) && (file = fopen(name, "r")) && fread(line, 1, 19, file) == 19 && line[18] == '!');
    CHECK(fputc('x', file) == EOF && ferror(file) && errno == EBADF && !fclose(file));
    errno = 0;
    CHECK(!fopen(name, "wx") && errno == EEXIST && !remove(name) && !fopen(name, "r") && errno == ENOENT && remove(name) == -1);
    /* More than a stream's buffer. */
    CHECK((file = fopen("library.tmp", "w+")));
    for (int i = 0; i < 20000; i++) CHECK(fprintf(file, "%d ", i) > 0);
    rewind(file);
    static char big[200000];
    size_t length = fread(big, 1, sizeof big, file);
    CHECK(length == 108890 && !strcmp(big + length - 6, "19999 ") && !fclose(file) && !remove("library.tmp"));
    CHECK(getenv("PATH") && !getenv("NO_SUCH_VARIABLE_AT_ALL"));
    assert(1 + 1 == 2);
    CHECK(!atexit(first) && !atexit(second));
    printf("%s: %s\n", "Hello", strerror(ENOENT));
    return 0;
}
