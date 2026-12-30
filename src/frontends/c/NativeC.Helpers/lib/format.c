/* printf's formats (C17 7.21.6.1).
   Defines: __nc_format snprintf sprintf vsnprintf vsprintf. */
#include <stdio.h>
#include <stdarg.h>
#include <string.h>
#include <stdint.h>
#include <limits.h>

/* Where text goes: to a stream by put, or into memory of a size, and how long it all is. */
struct sink { void (*put)(void *to, const char *text, size_t count); void *to; char *memory; size_t size; long long length; };

int __nc_digits(double value, char digits[800], int *count);

static void put(struct sink *s, const char *text, size_t count)
{
    if (s->put) s->put(s->to, text, count);
    else if ((unsigned long long)s->length < s->size)
    {
        size_t room = s->size - (size_t)s->length;
        memcpy(s->memory + s->length, text, count < room ? count : room);
    }
    s->length += (long long)count;
}

static void fill(struct sink *s, char c, long long count)
{
    char some[32];
    memset(some, c, sizeof some);
    for (; count > 0; count -= 32) put(s, some, count < 32 ? (size_t)count : 32);
}

struct spec { int left, plus, space, alternate, zero, width, precision; };

/* A number: its sign or prefix, zeros, and digits, in the field's width. */
static void number(struct sink *s, const struct spec *f, const char *prefix, long long zeros, const char *digits, size_t count, int pads)
{
    long long rest = f->width - (long long)strlen(prefix) - zeros - (long long)count;
    if (rest > 0 && pads && f->zero && !f->left) { zeros += rest; rest = 0; }
    if (!f->left) fill(s, ' ', rest);
    put(s, prefix, strlen(prefix));
    fill(s, '0', zeros);
    put(s, digits, count);
    if (f->left) fill(s, ' ', rest);
}

static void integer(struct sink *s, const struct spec *f, unsigned long long value, int negative, char kind)
{
    char digits[24];
    int at = 24, base = kind == 'o' ? 8 : kind == 'd' || kind == 'u' ? 10 : 16;
    const char *letters = kind == 'X' ? "0123456789ABCDEF" : "0123456789abcdef", *prefix = "";
    unsigned long long rest = value;
    for (; rest; rest /= (unsigned)base) digits[--at] = letters[rest % (unsigned)base];
    int count = 24 - at, zeros = f->precision < 0 ? !count : f->precision > count ? f->precision - count : 0;
    if (kind == 'd') prefix = negative ? "-" : f->plus ? "+" : f->space ? " " : "";
    else if (kind == 'p') { prefix = "0x"; }
    else if (f->alternate && base == 16 && value) prefix = kind == 'X' ? "0X" : "0x";
    else if (f->alternate && base == 8 && !zeros && (count || !value)) zeros = 1;
    number(s, f, prefix, zeros, digits + at, (size_t)count, f->precision < 0);
}

/* The digits cut to a length, half to even, which are exact here so that a tie is one. A length below 0 leaves none. The
   result is 1 where a carry made them one longer, 10...0. */
static int cut(char *digits, int *count, int length)
{
    if (length >= *count) return 0;
    if (length < 0) { *count = 0; return 0; }
    int c = digits[length], up = c > '5' || c == '5' && (*count > length + 1 || length > 0 && (digits[length - 1] - '0') % 2);
    *count = length;
    if (!up) return 0;
    while (length > 0 && digits[length - 1] == '9') digits[--length] = '0';
    if (length > 0) { digits[length - 1]++; return 0; }
    digits[0] = '1';
    if (!*count) *count = 1;
    return 1;
}

static void hexadecimal(struct sink *s, struct spec *f, double value, const char *sign, int upper)
{
    union { double real; unsigned long long bits; } u = { value };
    unsigned long long mantissa = u.bits & 0xFFFFFFFFFFFFF;
    int exponent = (int)(u.bits >> 52 & 0x7FF), digits = 13, precision = f->precision;
    unsigned long long whole = exponent != 0;
    if (exponent) exponent -= 1023;
    else if (mantissa) exponent = -1022;
    if (precision >= 0 && precision < 13)
    {
        int drop = (13 - precision) * 4;
        unsigned long long all = whole << 52 | mantissa, half = 1ull << (drop - 1), rest = all & ((half << 1) - 1);
        all >>= drop;
        if (rest > half || rest == half && all & 1) all++;
        whole = all >> precision * 4;
        mantissa = precision ? all & ((1ull << precision * 4) - 1) : 0;
        digits = precision;
    }
    else if (precision < 0) while (digits && !(mantissa & 15)) { mantissa >>= 4; digits--; }
    const char *letters = upper ? "0123456789ABCDEF" : "0123456789abcdef";
    char text[40], prefix[4];
    int at = 0, trailing = precision > 13 ? precision - 13 : 0;
    text[at++] = letters[whole];
    if (digits || f->alternate || trailing) text[at++] = '.';
    for (int i = digits - 1; i >= 0; i--) text[at++] = letters[mantissa >> i * 4 & 15];
    char tail[8];
    int length = 0, magnitude = exponent < 0 ? -exponent : exponent;
    tail[length++] = upper ? 'P' : 'p';
    tail[length++] = exponent < 0 ? '-' : '+';
    if (magnitude >= 1000) tail[length++] = (char)('0' + magnitude / 1000);
    if (magnitude >= 100) tail[length++] = (char)('0' + magnitude / 100 % 10);
    if (magnitude >= 10) tail[length++] = (char)('0' + magnitude / 10 % 10);
    tail[length++] = (char)('0' + magnitude % 10);
    strcpy(prefix, sign);
    strcat(prefix, upper ? "0X" : "0x");
    long long rest = f->width - (long long)strlen(prefix) - at - trailing - length;
    if (!f->left && !f->zero) fill(s, ' ', rest);
    put(s, prefix, strlen(prefix));
    if (!f->left && f->zero) fill(s, '0', rest);
    put(s, text, (size_t)at);
    fill(s, '0', trailing);
    put(s, tail, (size_t)length);
    if (f->left) fill(s, ' ', rest);
}

static void real(struct sink *s, struct spec *f, double value, char kind)
{
    union { double real; unsigned long long bits; } u = { value };
    const char *sign = u.bits >> 63 ? "-" : f->plus ? "+" : f->space ? " " : "";
    int upper = kind >= 'A' && kind <= 'Z';
    if (upper) kind += 'a' - 'A';
    if ((u.bits >> 52 & 0x7FF) == 0x7FF)
    {
        number(s, f, sign, 0, u.bits << 12 ? upper ? "NAN" : "nan" : upper ? "INF" : "inf", 3, 0);
        return;
    }
    if (kind == 'a') { hexadecimal(s, f, value, sign, upper); return; }
    char digits[800];
    int count = 0, point = 1, precision = f->precision < 0 ? 6 : f->precision, strip = 0;
    if (u.bits << 1) point = __nc_digits(value, digits, &count);
    if (kind == 'g')
    {
        if (!precision) precision = 1;
        point += cut(digits, &count, precision);
        strip = !f->alternate;
        /* The exponent decides the form, as %e would write it. */
        if (point - 1 < -4 || point - 1 >= precision) { kind = 'e'; precision--; }
        else { kind = 'f'; precision -= point; }
    }
    else point += cut(digits, &count, kind == 'e' ? precision + 1 : precision > INT_MAX - 400 ? INT_MAX : precision + point);
    if (!count && kind == 'e') point = 1;
    /* Digits before the point and after it, those there are; the rest are zeros. */
    int before = kind == 'e' ? 1 : point > 0 ? point : 1, first = kind == 'e' ? 1 : point;
    if (strip)
    {
        while (count && digits[count - 1] == '0') count--;
        int needed = count - first > 0 ? count - first : 0;
        if (precision > needed) precision = needed;
    }
    char tail[8];
    int length = 0;
    if (kind == 'e')
    {
        int exponent = point - 1, magnitude = exponent < 0 ? -exponent : exponent;
        tail[length++] = upper ? 'E' : 'e';
        tail[length++] = exponent < 0 ? '-' : '+';
        if (magnitude >= 100) tail[length++] = (char)('0' + magnitude / 100);
        tail[length++] = (char)('0' + magnitude / 10 % 10);
        tail[length++] = (char)('0' + magnitude % 10);
    }
    int dot = precision > 0 || f->alternate;
    long long rest = f->width - (long long)strlen(sign) - before - dot - precision - length;
    if (!f->left && !f->zero) fill(s, ' ', rest);
    put(s, sign, strlen(sign));
    if (!f->left && f->zero) fill(s, '0', rest);
    int whole = first > 0 ? count < first ? count : first : 0;
    put(s, digits, (size_t)whole);
    fill(s, '0', before - whole);
    if (dot) put(s, ".", 1);
    if (precision > 0)
    {
        int zeros = first < 0 ? -first < precision ? -first : precision : 0, there = count - whole;
        if (there > precision - zeros) there = precision - zeros;
        fill(s, '0', zeros);
        put(s, digits + whole, (size_t)there);
        fill(s, '0', precision - zeros - there);
    }
    put(s, tail, (size_t)length);
    if (f->left) fill(s, ' ', rest);
}

/* A wide string in UTF-8, no more bytes than the precision and no character in part. */
static void wide(struct sink *s, const struct spec *f, const wchar_t *text)
{
    for (int pass = 0; pass < 2; pass++)
    {
        static _Thread_local long long bytes;
        long long written = 0;
        if (pass && !f->left) fill(s, ' ', f->width - bytes);
        for (const wchar_t *at = text; f->precision < 0 || written < f->precision; at++)
        {
            unsigned int code = (unsigned int)*at;
            if (!code) break;
            if (sizeof(wchar_t) == 2 && code >= 0xD800 && code < 0xDC00 && at[1] >= 0xDC00 && at[1] < 0xE000) code = 0x10000 + ((code - 0xD800) << 10) + ((unsigned int)*++at - 0xDC00);
            char c[4];
            int count = code < 0x80 ? 1 : code < 0x800 ? 2 : code < 0x10000 ? 3 : 4;
            if (f->precision >= 0 && written + count > f->precision) break;
            for (int i = count - 1; i > 0; i--) { c[i] = (char)(0x80 | code & 0x3F); code >>= 6; }
            c[0] = (char)(count == 1 ? code : (0xF00 >> count & 0xFF) | code);
            if (pass) put(s, c, (size_t)count);
            written += count;
        }
        if (!pass) bytes = written;
        else if (f->left) fill(s, ' ', f->width - bytes);
    }
}

int __nc_format(struct sink *s, const char *format, va_list arguments)
{
    for (;;)
    {
        const char *start = format;
        while (*format && *format != '%') format++;
        put(s, start, (size_t)(format - start));
        if (!*format) break;
        format++;
        struct spec f = { .precision = -1 };
        for (;; format++)
            if (*format == '-') f.left = 1;
            else if (*format == '+') f.plus = 1;
            else if (*format == ' ') f.space = 1;
            else if (*format == '#') f.alternate = 1;
            else if (*format == '0') f.zero = 1;
            else break;
        if (*format == '*')
        {
            f.width = va_arg(arguments, int);
            if (f.width < 0) { f.left = 1; f.width = -f.width; }
            format++;
        }
        else while (*format >= '0' && *format <= '9') f.width = f.width * 10 + (*format++ - '0');
        if (*format == '.')
        {
            f.precision = 0;
            if (*++format == '*') { f.precision = va_arg(arguments, int); if (f.precision < 0) f.precision = -1; format++; }
            else while (*format >= '0' && *format <= '9') f.precision = f.precision * 10 + (*format++ - '0');
        }
        /* The argument's size in bytes; 1 and 2 are passed as an int. */
        int size = sizeof(int);
        switch (*format)
        {
        case 'h': size = 2; if (*++format == 'h') { size = 1; format++; } break;
        case 'l': size = sizeof(long); if (*++format == 'l') { size = 8; format++; } break;
        case 'j': size = 8; format++; break;
        case 'z': size = sizeof(size_t); format++; break;
        case 't': size = sizeof(ptrdiff_t); format++; break;
        case 'L': format++; break;
        }
        int is_long = format[-1] == 'l';
        char kind = *format++;
        switch (kind)
        {
        case 'd': case 'i':
        {
            long long value = size == 8 ? va_arg(arguments, long long) : va_arg(arguments, int);
            if (size == 2) value = (short)value;
            else if (size == 1) value = (signed char)value;
            integer(s, &f, value < 0 ? 0 - (unsigned long long)value : (unsigned long long)value, value < 0, 'd');
            break;
        }
        case 'u': case 'o': case 'x': case 'X':
        {
            unsigned long long value = size == 8 ? va_arg(arguments, unsigned long long) : va_arg(arguments, unsigned int);
            if (size == 2) value = (unsigned short)value;
            else if (size == 1) value = (unsigned char)value;
            integer(s, &f, value, 0, kind);
            break;
        }
        case 'p': integer(s, &f, (uintptr_t)va_arg(arguments, void *), 0, 'p'); break;
        case 'c':
            if (is_long) { wchar_t one[2] = { (wchar_t)va_arg(arguments, int), 0 }; f.precision = -1; wide(s, &f, one); }
            else { char c = (char)va_arg(arguments, int); f.zero = 0; number(s, &f, "", 0, &c, 1, 0); }
            break;
        case 's':
            if (is_long) { const wchar_t *text = va_arg(arguments, const wchar_t *); wide(s, &f, text ? text : L"(null)"); }
            else
            {
                const char *text = va_arg(arguments, const char *);
                size_t count = 0;
                if (!text) text = "(null)";
                while ((f.precision < 0 || count < (size_t)f.precision) && text[count]) count++;
                number(s, &f, "", 0, text, count, 0);
            }
            break;
        case 'a': case 'A': case 'e': case 'E': case 'f': case 'F': case 'g': case 'G': real(s, &f, va_arg(arguments, double), kind); break;
        case 'n':
        {
            void *to = va_arg(arguments, void *);
            if (size == 1) *(signed char *)to = (signed char)s->length;
            else if (size == 2) *(short *)to = (short)s->length;
            else if (size == 4) *(int *)to = (int)s->length;
            else *(long long *)to = s->length;
            break;
        }
        case '%': put(s, "%", 1); break;
        case 0: format--; break;
        default: put(s, "%", 1); put(s, &kind, 1); break;
        }
    }
    return s->length > INT_MAX ? -1 : (int)s->length;
}

int vsnprintf(char *restrict to, size_t size, const char *restrict format, va_list arguments)
{
    struct sink s = { .memory = to, .size = size ? size - 1 : 0 };
    int length = __nc_format(&s, format, arguments);
    if (size) to[(unsigned long long)s.length < size - 1 ? (size_t)s.length : size - 1] = 0;
    return length;
}

int vsprintf(char *restrict to, const char *restrict format, va_list arguments) { return vsnprintf(to, INT_MAX, format, arguments); }

int snprintf(char *restrict to, size_t size, const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int length = vsnprintf(to, size, format, arguments);
    va_end(arguments);
    return length;
}

int sprintf(char *restrict to, const char *restrict format, ...)
{
    va_list arguments;
    va_start(arguments, format);
    int length = vsnprintf(to, INT_MAX, format, arguments);
    va_end(arguments);
    return length;
}
