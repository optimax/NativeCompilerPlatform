/* UTF-8 and wide characters (C17 7.22.7, 7.22.8, 7.28, 7.29.6).
   Defines: btowc wctob mbsinit mbrlen mbrtowc wcrtomb mbsrtowcs wcsrtombs mblen mbtowc wctomb mbstowcs wcstombs
   mbrtoc16 c16rtomb mbrtoc32 c32rtomb __nc_narrow __nc_wide. */
#include <wchar.h>
#include <uchar.h>
#include <stdlib.h>
#include <errno.h>

/* The next character of UTF-8, by its bytes as they come: how many of those given it took, 0 for a zero, or that it is wrong
   (-1) or not whole yet (-2). Only the shortest forms, no surrogates, nothing beyond U+10FFFF. */
static size_t decoded(unsigned int *to, const char *text, size_t count, mbstate_t *state)
{
    size_t taken = 0;
    for (; taken < count; )
    {
        unsigned char c = (unsigned char)text[taken++];
        if (!state->needs)
        {
            if (c < 0x80) { *to = c; return c ? taken : 0; }
            state->needs = c >= 0xC2 && c < 0xE0 ? 1 : c >= 0xE0 && c < 0xF0 ? 2 : c >= 0xF0 && c < 0xF5 ? 3 : 0;
            if (!state->needs) goto wrong;
            state->length = state->needs;
            state->bits = c & 0x3F >> state->needs;
            continue;
        }
        unsigned int bits = state->bits << 6 | c & 0x3F;
        if ((c & 0xC0) != 0x80) goto wrong;
        /* The second byte shows a longer form than needed, a surrogate, and what is beyond the last character. */
        if (state->needs == state->length && (state->length == 2 && (bits < 0x20 || bits >= 0x360 && bits < 0x380) || state->length == 3 && (bits < 0x10 || bits >= 0x110))) goto wrong;
        state->bits = bits;
        if (!--state->needs) { *to = bits; *state = (mbstate_t){ 0 }; return taken; }
    }
    return (size_t)-2;
wrong:
    *state = (mbstate_t){ 0 };
    errno = EILSEQ;
    return (size_t)-1;
}

static size_t encoded(char *to, unsigned int code)
{
    if (code >= 0xD800 && code < 0xE000 || code > 0x10FFFF) { errno = EILSEQ; return (size_t)-1; }
    size_t count = code < 0x80 ? 1 : code < 0x800 ? 2 : code < 0x10000 ? 3 : 4;
    for (size_t i = count - 1; i > 0; i--) { to[i] = (char)(0x80 | code & 0x3F); code >>= 6; }
    to[0] = (char)(count == 1 ? code : 0xF00 >> count & 0xFF | code);
    return count;
}

int mbsinit(const mbstate_t *state) { return !state || !state->needs && !state->bits; }

size_t mbrtoc32(char32_t *restrict to, const char *restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    unsigned int code;
    if (!state) state = &own;
    if (!text) { text = ""; count = 1; to = NULL; }
    size_t taken = decoded(&code, text, count, state);
    if (taken < (size_t)-2 && to) *to = code;
    return taken;
}

size_t c32rtomb(char *restrict to, char32_t c, mbstate_t *restrict state)
{
    if (state) *state = (mbstate_t){ 0 };
    return to ? encoded(to, c) : 1;
}

/* A character beyond 16 bits is two units, the second given without a byte taken (-3). */
size_t mbrtoc16(char16_t *restrict to, const char *restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    unsigned int code;
    if (!state) state = &own;
    if (!text) { text = ""; count = 1; to = NULL; }
    if (state->bits && !state->needs)
    {
        if (to) *to = (char16_t)state->bits;
        *state = (mbstate_t){ 0 };
        return (size_t)-3;
    }
    size_t taken = decoded(&code, text, count, state);
    if (taken >= (size_t)-2) return taken;
    if (code >= 0x10000)
    {
        state->bits = 0xDC00 + (code - 0x10000 & 0x3FF);
        code = 0xD800 + (code - 0x10000 >> 10);
    }
    if (to) *to = (char16_t)code;
    return taken;
}

/* The first of two units gives no bytes, the second all of them. */
size_t c16rtomb(char *restrict to, char16_t c, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    if (!state) state = &own;
    if (!to) { *state = (mbstate_t){ 0 }; return 1; }
    unsigned int high = state->bits;
    *state = (mbstate_t){ 0 };
    if (high) return c >= 0xDC00 && c < 0xE000 ? encoded(to, 0x10000 + (high - 0xD800 << 10) + (c - 0xDC00)) : encoded(to, 0xD800);
    if (c >= 0xD800 && c < 0xDC00) { state->bits = c; return 0; }
    return encoded(to, c);
}

/* A wide character of two bytes has no place for a character beyond them: strings have, as two. */
size_t mbrtowc(wchar_t *restrict to, const char *restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    char32_t code = 0;
    size_t taken = mbrtoc32(&code, text, count, state ? state : &own);
    if (taken >= (size_t)-2) return taken;
    if (sizeof(wchar_t) == 2 && code >= 0x10000) { errno = EILSEQ; return (size_t)-1; }
    if (to && text) *to = (wchar_t)code;
    return taken;
}

size_t wcrtomb(char *restrict to, wchar_t c, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    if (!state) state = &own;
    return sizeof(wchar_t) == 2 ? c16rtomb(to, (char16_t)c, state) : c32rtomb(to, (char32_t)c, state);
}

size_t mbrlen(const char *restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    return mbrtoc32(NULL, text, count, state ? state : &own);
}

size_t mbsrtowcs(wchar_t *restrict to, const char **restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    const char *at = *text;
    if (!state) state = &own;
    for (size_t made = 0; ; )
    {
        char32_t code;
        const char *start = at;
        if (to && made == count) { *text = at; return made; }
        size_t taken = mbrtoc32(&code, at, 1, state);
        while (taken == (size_t)-2) taken = mbrtoc32(&code, ++at, 1, state);
        if (taken == (size_t)-1) { if (to) *text = start; return taken; }
        if (!taken) { if (to) { to[made] = 0; *text = NULL; } return made; }
        at++;
        int two = sizeof(wchar_t) == 2 && code >= 0x10000;
        if (to && two && made + 2 > count) { *text = start; return made; }
        if (to)
        {
            to[made] = two ? (wchar_t)(0xD800 + (code - 0x10000 >> 10)) : (wchar_t)code;
            if (two) to[made + 1] = (wchar_t)(0xDC00 + (code - 0x10000 & 0x3FF));
        }
        made += 1 + two;
    }
}

size_t wcsrtombs(char *restrict to, const wchar_t **restrict text, size_t count, mbstate_t *restrict state)
{
    static _Thread_local mbstate_t own;
    const wchar_t *at = *text, *start = at;
    if (!state) state = &own;
    for (size_t made = 0; ; at++)
    {
        char bytes[4];
        size_t length = wcrtomb(bytes, *at, state);
        if (length == (size_t)-1) { if (to) *text = start; return length; }
        if (!length) continue;
        if (to && length > count - made) { *text = start; *state = (mbstate_t){ 0 }; return made; }
        if (to) for (size_t i = 0; i < length; i++) to[made + i] = bytes[i];
        if (!*at) { if (to) *text = NULL; return made; }
        made += length;
        start = at + 1;
    }
}

wint_t btowc(int c) { return c >= 0 && c < 128 ? (wint_t)c : WEOF; }
int wctob(wint_t c) { return c < 128 ? (int)c : EOF; }

/* Those without a state of their own to give (7.22.7): UTF-8 has none between characters. */
int mbtowc(wchar_t *restrict to, const char *restrict text, size_t count)
{
    mbstate_t state = { 0 };
    if (!text) return 0;
    size_t taken = mbrtowc(to, text, count, &state);
    return taken >= (size_t)-2 ? -1 : (int)taken;
}

int mblen(const char *text, size_t count)
{
    mbstate_t state = { 0 };
    if (!text) return 0;
    size_t taken = mbrlen(text, count, &state);
    return taken >= (size_t)-2 ? -1 : (int)taken;
}

int wctomb(char *to, wchar_t c)
{
    static _Thread_local mbstate_t state;
    size_t made = wcrtomb(to, c, &state);
    return !to ? 0 : (int)made;
}

size_t mbstowcs(wchar_t *restrict to, const char *restrict text, size_t count)
{
    mbstate_t state = { 0 };
    const char *at = text;
    return mbsrtowcs(to, &at, count, &state);
}

size_t wcstombs(char *restrict to, const wchar_t *restrict text, size_t count)
{
    mbstate_t state = { 0 };
    const wchar_t *at = text;
    return wcsrtombs(to, &at, count, &state);
}

/* Copies in the other form, which the caller frees; NULL where one is not text or there is no memory. */
char *__nc_narrow(const wchar_t *text)
{
    size_t length = wcstombs(NULL, text, 0);
    char *copy = length == (size_t)-1 ? NULL : malloc(length + 1);
    if (copy) wcstombs(copy, text, length + 1);
    return copy;
}

wchar_t *__nc_wide(const char *text, size_t *length)
{
    *length = mbstowcs(NULL, text, 0);
    wchar_t *copy = *length == (size_t)-1 ? NULL : malloc((*length + 1) * sizeof *copy);
    if (copy) mbstowcs(copy, text, *length + 1);
    return copy;
}
