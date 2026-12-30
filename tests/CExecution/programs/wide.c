/* Wide characters, UTF-8 and UTF-16, the locale. */
#include <wchar.h>
#include <wctype.h>
#include <uchar.h>
#include <locale.h>
#include <stdlib.h>
#include <string.h>
#include <errno.h>
#include <time.h>
#include "check.h"

int main(void)
{
    wchar_t text[40] = L"abc", *next;
    CHECK(wcslen(wcscat(text, L"def")) == 6 && !wcscmp(wcsncat(text, L"ghi", 1), L"abcdefg") && wcscmp(L"a", L"\u20ac") < 0 && wcsncmp(L"abx", L"aby", 2) == 0);
    CHECK(wcschr(text, L'c') == text + 2 && wcsrchr(L"abab", L'a')[1] == L'b' && wcsstr(text, L"de") == text + 3 && !wcsstr(text, L"x") && wcsspn(L"aab", L"a") == 2 && *wcspbrk(L"x=1", L"=") == L'=' && !wcschr(text, L'z'));
    wchar_t list[] = L"a,b,,c";
    CHECK(!wcscmp(wcstok(list, L",", &next), L"a") && !wcscmp(wcstok(NULL, L",", &next), L"b") && !wcscmp(wcstok(NULL, L",", &next), L"c") && !wcstok(NULL, L",", &next));
    CHECK(wcstol(L" -42x", &next, 10) == -42 && *next == L'x' && wcstod(L"1.5e2\u20ac", &next) == 150 && *next == 0x20ac && wcstoull(L"ff", NULL, 16) == 255);
    CHECK(iswalpha(L'q') && !iswalpha(0x20ac) && towupper(L'q') == L'Q' && iswctype(L'5', wctype("digit")) && !wctype("none") && towctrans(L'Q', wctrans("tolower")) == L'q');

    const char *utf8 = "a\xc3\xa9\xe2\x82\xac\xf0\x9f\x98\x80";
    CHECK(mbstowcs(text, utf8, 40) == wcslen(L"a\u00e9\u20ac\U0001F600") && !wcscmp(text, L"a\u00e9\u20ac\U0001F600"));
    char back[40];
    CHECK(wcstombs(back, text, sizeof back) == 10 && !strcmp(back, utf8) && wcstombs(NULL, text, 0) == 10 && wcstombs(back, text, 5) == 3);
    /* No longer form than needed, no surrogate, nothing beyond the last character, nothing cut. */
    const char *bad[] = { "\xc0\x80", "\xe0\x80\x80", "\xed\xa0\x80", "\xf4\x90\x80\x80", "\xff", "\x80", "\xc3(", "\xe2\x82" };
    for (int i = 0; i < 8; i++) { errno = 0; CHECK(mbstowcs(NULL, bad[i], 0) == (size_t)-1 && errno == EILSEQ); }
    CHECK(mbstowcs(NULL, "\xed\x9f\xbf\xee\x80\x80\xf4\x8f\xbf\xbf", 0) == 2 + mbstowcs(NULL, "\xf0\x90\x80\x80", 0));
    wchar_t one;
    mbstate_t state = { 0 };
    CHECK(mbtowc(&one, "\xe2\x82\xac", 3) == 3 && one == 0x20ac && mblen("\xc3\xa9", 1) == -1 && mbtowc(&one, "", 1) == 0);
    CHECK(mbrtowc(&one, "\xe2", 1, &state) == (size_t)-2 && !mbsinit(&state) && mbrtowc(&one, "\x82\xac", 2, &state) == 2 && one == 0x20ac && mbsinit(&state));
    char16_t unit;
    CHECK(mbrtoc16(&unit, "\xf0\x9f\x98\x80", 4, &state) == 4 && unit == 0xd83d && mbrtoc16(&unit, "x", 1, &state) == (size_t)-3 && unit == 0xde00 && mbrtoc16(&unit, "x", 1, &state) == 1 && unit == 'x');
    CHECK(c16rtomb(back, 0xd83d, &state) == 0 && c16rtomb(back, 0xde00, &state) == 4 && !memcmp(back, "\xf0\x9f\x98\x80", 4) && c32rtomb(back, 0xd800, NULL) == (size_t)-1);

    CHECK(swprintf(text, 40, L"[%5d|%ls|%s|%.2f]", 42, L"\u20ac", "\xc3\xa9", 1.5) == 16 && !wcscmp(text, L"[   42|\u20ac|\u00e9|1.50]") && swprintf(text, 3, L"%d", 1234) < 0);
    int number;
    wchar_t word[10];
    CHECK(swscanf(L"7 \u20acx", L"%d %ls", &number, word) == 2 && number == 7 && !wcscmp(word, L"\u20acx"));
    FILE *file = tmpfile();
    CHECK(file && fwprintf(file, L"%ls\n", L"\u00e9\U0001F600") > 0 && fputwc(0x20ac, file) == 0x20ac && fputws(L"z\n", file) >= 0);
    rewind(file);
    CHECK(fgetws(text, 40, file) && !wcscmp(text, L"\u00e9\U0001F600\n") && fgetwc(file) == 0x20ac && ungetwc(L'y', file) == L'y' && fgetwc(file) == L'y' && fgetwc(file) == L'z' && fgetwc(file) == L'\n' && fgetwc(file) == WEOF && !fclose(file));
    struct tm t = { .tm_year = 126, .tm_mon = 11, .tm_mday = 29 };
    CHECK(wcsftime(text, 40, L"%Y-%m-%d \u20ac", &t) == 12 && !wcscmp(text, L"2026-12-29 \u20ac") && !wcsftime(text, 5, L"%Y-%m", &t));
    CHECK(!strcmp(setlocale(LC_ALL, ""), "C") && !setlocale(LC_ALL, "de_DE") && !strcmp(localeconv()->decimal_point, "."));
    return 0;
}
