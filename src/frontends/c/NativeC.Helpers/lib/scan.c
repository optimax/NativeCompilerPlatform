/* scanf's formats (C17 7.21.6.2).
   Defines: scanf fscanf sscanf vscanf vfscanf vsscanf. */
#include <stdio.h>
#include <stdarg.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>
#include <stdint.h>
#include <wchar.h>

/* Where characters come from: a stream, or a string. One is looked at before it is taken. */
struct source { FILE *stream; const char *text; int next, known; long long taken; };

static int look(struct source *s)
{
    if (!s->known)
    {
        s->next = s->stream ? fgetc(s->stream) : *s->text ? (unsigned char)*s->text++ : EOF;
        s->known = 1;
    }
    return s->next;
}

static void take(struct source *s)
{
    if (s->next != EOF) s->taken++;
    s->known = 0;
}

static int blank(struct source *s)
{
    while (isspace(look(s))) take(s);
    return look(s);
}

/* A number's characters as they come, as long as they may still be the start of one; the longest there can be is cut. */
struct item { char text[1024]; int count; };

static int kept(struct source *s, struct item *i, int *width)
{
    if (*width == 0) return 0;
    if (i->count < (int)sizeof i->text - 1) i->text[i->count++] = (char)look(s);
    take(s);
    if (*width > 0) --*width;
    return 1;
}

static int is(struct source *s, const char *set) { int c = look(s); return c > 0 && strchr(set, c) != NULL; }

static int integer(struct source *s, int base, int width, unsigned long long *value)
{
    struct item i = { .count = 0 };
    int digits = 0;
    if (is(s, "+-")) kept(s, &i, &width);
    if ((base == 0 || base == 16) && width && look(s) == '0')
    {
        kept(s, &i, &width);
        digits = 1;
        if (width && is(s, "xX")) { kept(s, &i, &width); digits = 0; base = 16; }
        else if (base == 0) base = 8;
    }
    else if (base == 0) base = 10;
    for (int c; width && (c = look(s)) != EOF; digits = 1)
    {
        int digit = isdigit(c) ? c - '0' : isalpha(c) ? tolower(c) - 'a' + 10 : 99;
        if (digit >= base) break;
        kept(s, &i, &width);
    }
    i.text[i.count] = 0;
    *value = i.text[0] == '-' ? (unsigned long long)strtoll(i.text, NULL, base) : strtoull(i.text, NULL, base);
    return digits;
}

static int word(struct source *s, struct item *i, int *width, const char *rest)
{
    for (; *rest; rest++) if (!*width || tolower(look(s)) != *rest || !kept(s, i, width)) return 0;
    return 1;
}

static int real(struct source *s, int width, double *value)
{
    struct item i = { .count = 0 };
    if (is(s, "+-")) kept(s, &i, &width);
    if (is(s, "nN")) { if (!word(s, &i, &width, "nan")) return 0; }
    else if (is(s, "iI"))
    {
        if (!word(s, &i, &width, "inf")) return 0;
        if (width && is(s, "iI") && !word(s, &i, &width, "inity")) return 0;
    }
    else
    {
        int digits = 0, hex = 0, dot = 0;
        if (width && look(s) == '0')
        {
            kept(s, &i, &width);
            digits = 1;
            if (width && is(s, "xX")) { kept(s, &i, &width); digits = 0; hex = 1; }
        }
        for (;; )
        {
            int c = look(s);
            if (c == '.' && !dot) dot = 1;
            else if (c != EOF && (hex ? isxdigit(c) : isdigit(c))) digits = 1;
            else break;
            if (!kept(s, &i, &width)) break;
        }
        if (!digits) return 0;
        if (width && is(s, hex ? "pP" : "eE"))
        {
            kept(s, &i, &width);
            if (width && is(s, "+-")) kept(s, &i, &width);
            for (digits = 0; width && isdigit(look(s)); digits = 1) kept(s, &i, &width);
            if (!digits) return 0;
        }
    }
    i.text[i.count] = 0;
    *value = strtod(i.text, NULL);
    return 1;
}

/* A character of a wide destination: from UTF-8, as its bytes come. */
static wchar_t *widened(wchar_t *to, mbstate_t *state, char c)
{
    if (sizeof(wchar_t) == 2)
    {
        static _Thread_local char bytes[5];
        static _Thread_local int count;
        if (mbsinit(state)) count = 0;
        bytes[count++] = c;
        wchar_t one;
        size_t length = mbrtowc(&one, &c, 1, state);
        if (length == (size_t)-2) return to;
        if (length != (size_t)-1) { *to++ = one; return to; }
        /* Beyond 16 bits: two units, by a string's conversion, which makes both. */
        *state = (mbstate_t){ 0 };
        bytes[count] = 0;
        wchar_t pair[3];
        size_t units = mbstowcs(pair, bytes, 3);
        if (units != (size_t)-1) for (size_t i = 0; i < units; i++) *to++ = pair[i];
        return to;
    }
    size_t length = mbrtowc(to, &c, 1, state);
    return length < (size_t)-2 ? to + 1 : to;
}

static int scan(struct source *s, const char *format, va_list arguments)
{
    int given = 0;
    for (; *format; format++)
    {
        if (isspace((unsigned char)*format)) { blank(s); continue; }
        if (*format != '%')
        {
            if (look(s) != (unsigned char)*format) return look(s) == EOF && !given ? EOF : given;
            take(s);
            continue;
        }
        int dropped = 0, width = -1, size = sizeof(int), is_long = 0;
        if (*++format == '*') { dropped = 1; format++; }
        if (isdigit((unsigned char)*format)) for (width = 0; isdigit((unsigned char)*format); format++) if (width < 100000000) width = width * 10 + (*format - '0');
        switch (*format)
        {
        case 'h': size = 2; if (*++format == 'h') { size = 1; format++; } break;
        case 'l': size = sizeof(long); is_long = 1; if (*++format == 'l') { size = 8; is_long = 0; format++; } break;
        case 'j': size = 8; format++; break;
        case 'z': size = sizeof(size_t); format++; break;
        case 't': size = sizeof(ptrdiff_t); format++; break;
        case 'L': size = 8; format++; break;
        }
        char kind = *format;
        if (!kind) break;
        if (kind == 'n')
        {
            if (dropped) continue;
            void *to = va_arg(arguments, void *);
            if (size == 1) *(signed char *)to = (signed char)s->taken;
            else if (size == 2) *(short *)to = (short)s->taken;
            else if (size == 4) *(int *)to = (int)s->taken;
            else *(long long *)to = s->taken;
            continue;
        }
        if (kind != 'c' && kind != '[') blank(s);
        if (kind == '%')
        {
            if (look(s) != '%') return look(s) == EOF && !given ? EOF : given;
            take(s);
            continue;
        }
        if (look(s) == EOF) return given ? given : EOF;
        switch (kind)
        {
        case 'd': case 'i': case 'u': case 'o': case 'x': case 'X': case 'p':
        {
            unsigned long long value;
            if (!integer(s, kind == 'i' ? 0 : kind == 'o' ? 8 : kind == 'x' || kind == 'X' || kind == 'p' ? 16 : 10, width, &value)) return given;
            if (dropped) continue;
            void *to = va_arg(arguments, void *);
            if (kind == 'p') *(void **)to = (void *)(uintptr_t)value;
            else if (size == 1) *(unsigned char *)to = (unsigned char)value;
            else if (size == 2) *(unsigned short *)to = (unsigned short)value;
            else if (size == 4) *(unsigned int *)to = (unsigned int)value;
            else *(unsigned long long *)to = value;
            break;
        }
        case 'a': case 'A': case 'e': case 'E': case 'f': case 'F': case 'g': case 'G':
        {
            double value;
            if (!real(s, width, &value)) return given;
            if (dropped) continue;
            if (is_long || size == 8) *va_arg(arguments, double *) = value;
            else *va_arg(arguments, float *) = (float)value;
            break;
        }
        case 'c': case 's': case '[':
        {
            /* The set of [...]: a ] first in it is in it, and a - between two is a range, as other libraries have it. */
            unsigned char set[256];
            memset(set, kind == 'c', sizeof set);
            if (kind == 's') for (int c = 0; c < 256; c++) set[c] = !isspace(c);
            if (kind == '[')
            {
                int without = *++format == '^';
                if (without) format++;
                const char *first = format;
                for (; *format && (*format != ']' || format == first); format++)
                    if (*format == '-' && format > first && format[1] && format[1] != ']')
                    {
                        for (int c = (unsigned char)format[-1]; c <= (unsigned char)format[1]; c++) set[c] = 1;
                        format++;
                    }
                    else set[(unsigned char)*format] = 1;
                if (without) for (int c = 0; c < 256; c++) set[c] = !set[c];
                if (!*format) return given;
            }
            if (kind == 'c' && width < 0) width = 1;
            char *to = dropped || is_long ? NULL : va_arg(arguments, char *);
            wchar_t *wide = !dropped && is_long ? va_arg(arguments, wchar_t *) : NULL;
            mbstate_t state = { 0 };
            int count = 0;
            for (; width && look(s) != EOF && set[look(s)]; count++)
            {
                if (to) *to++ = (char)look(s);
                else if (wide) wide = widened(wide, &state, (char)look(s));
                take(s);
                if (width > 0) width--;
            }
            if (!count || kind == 'c' && width > 0) return given ? given : look(s) == EOF ? EOF : 0;
            if (dropped) continue;
            if (kind != 'c') { if (to) *to = 0; else *wide = 0; }
            break;
        }
        default: return given;
        }
        given++;
    }
    return given;
}

int vsscanf(const char *restrict text, const char *restrict format, va_list arguments)
{
    struct source s = { .text = text };
    return scan(&s, format, arguments);
}

int vfscanf(FILE *restrict stream, const char *restrict format, va_list arguments)
{
    struct source s = { .stream = stream };
    int given = scan(&s, format, arguments);
    if (s.known && s.next != EOF) ungetc(s.next, stream);
    return given;
}

int vscanf(const char *restrict format, va_list arguments) { return vfscanf(stdin, format, arguments); }

int sscanf(const char *restrict text, const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int given = vsscanf(text, format, arguments);
    va_end(arguments);
    return given;
}

int fscanf(FILE *restrict stream, const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int given = vfscanf(stream, format, arguments);
    va_end(arguments);
    return given;
}

int scanf(const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int given = vfscanf(stdin, format, arguments);
    va_end(arguments);
    return given;
}
