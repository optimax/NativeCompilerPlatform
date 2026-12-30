/* Wide input and output (C17 7.29.2, 7.29.3): a stream's bytes are UTF-8, and wide formats are read in it.
   Defines: fwide fgetwc getwc getwchar fgetws fputwc putwc putwchar fputws ungetwc wprintf fwprintf swprintf
   vwprintf vfwprintf vswprintf wscanf fwscanf swscanf vwscanf vfwscanf vswscanf. */
#include <wchar.h>
#include <stdlib.h>
#include <errno.h>

char *__nc_narrow(const wchar_t *text);
wchar_t *__nc_wide(const char *text, size_t *length);

/* Bytes and wide characters may be mixed on one stream: it has no orientation to set. */
int fwide(FILE *stream, int mode) { (void)stream; return mode; }

/* The second half of a character of two units waits for the next call of the thread. */
static _Thread_local wchar_t half;
static _Thread_local FILE *half_of;

wint_t fgetwc(FILE *stream)
{
    if (half && half_of == stream) { wchar_t c = half; half = 0; return c; }
    char bytes[5] = { 0 };
    int first = fgetc(stream);
    if (first == EOF) return WEOF;
    int more = first >= 0xF0 ? 3 : first >= 0xE0 ? 2 : first >= 0xC0 ? 1 : 0;
    bytes[0] = (char)first;
    if (!first) return 0;
    for (int i = 1; i <= more; i++)
    {
        int c = fgetc(stream);
        if ((c & 0xC0) != 0x80 || c == EOF) { ungetc(c, stream); errno = EILSEQ; return WEOF; }
        bytes[i] = (char)c;
    }
    wchar_t units[3];
    size_t count = mbstowcs(units, bytes, 3);
    if (count == (size_t)-1) return WEOF;
    if (count == 2) { half = units[1]; half_of = stream; }
    return units[0];
}

wint_t getwc(FILE *stream) { return fgetwc(stream); }
wint_t getwchar(void) { return fgetwc(stdin); }

/* Only a character of ASCII can go back, which is one byte. */
wint_t ungetwc(wint_t c, FILE *stream) { return c < 128 && ungetc((int)c, stream) != EOF ? c : WEOF; }

wchar_t *fgetws(wchar_t *restrict to, int size, FILE *restrict stream)
{
    int count = 0;
    wint_t c = 0;
    while (count < size - 1 && c != L'\n' && (c = fgetwc(stream)) != WEOF) to[count++] = (wchar_t)c;
    if (!count) return NULL;
    to[count] = 0;
    return to;
}

wint_t fputwc(wchar_t c, FILE *stream)
{
    static _Thread_local mbstate_t state;
    char bytes[4];
    size_t length = wcrtomb(bytes, c, &state);
    return length != (size_t)-1 && fwrite(bytes, 1, length, stream) == length ? (wint_t)c : WEOF;
}

wint_t putwc(wchar_t c, FILE *stream) { return fputwc(c, stream); }
wint_t putwchar(wchar_t c) { return fputwc(c, stdout); }

int fputws(const wchar_t *restrict text, FILE *restrict stream)
{
    char *narrow = __nc_narrow(text);
    int result = narrow ? fputs(narrow, stream) : EOF;
    free(narrow);
    return result;
}

int vfwprintf(FILE *restrict stream, const wchar_t *restrict format, va_list arguments)
{
    char *narrow = __nc_narrow(format);
    int length = narrow ? vfprintf(stream, narrow, arguments) : -1;
    free(narrow);
    return length;
}

int vswprintf(wchar_t *restrict to, size_t size, const wchar_t *restrict format, va_list arguments)
{
    char *narrow = __nc_narrow(format), *made = NULL;
    wchar_t *wide = NULL;
    size_t length = 0;
    va_list again;
    va_copy(again, arguments);
    int bytes = narrow ? vsnprintf(NULL, 0, narrow, arguments) : -1;
    if (bytes >= 0 && (made = malloc((size_t)bytes + 1)) != NULL)
    {
        vsnprintf(made, (size_t)bytes + 1, narrow, again);
        wide = __nc_wide(made, &length);
    }
    int result = wide && length < size ? (int)length : -1;
    if (size) { wmemcpy(to, wide ? wide : L"", wide ? length < size ? length + 1 : size : 1); to[size - 1] = result < 0 ? 0 : to[size - 1]; }
    free(narrow);
    free(made);
    free(wide);
    return result;
}

int vwprintf(const wchar_t *restrict format, va_list arguments) { return vfwprintf(stdout, format, arguments); }

int vfwscanf(FILE *restrict stream, const wchar_t *restrict format, va_list arguments)
{
    char *narrow = __nc_narrow(format);
    int given = narrow ? vfscanf(stream, narrow, arguments) : EOF;
    free(narrow);
    return given;
}

int vswscanf(const wchar_t *restrict text, const wchar_t *restrict format, va_list arguments)
{
    char *from = __nc_narrow(text), *narrow = __nc_narrow(format);
    int given = from && narrow ? vsscanf(from, narrow, arguments) : EOF;
    free(from);
    free(narrow);
    return given;
}

int vwscanf(const wchar_t *restrict format, va_list arguments) { return vfwscanf(stdin, format, arguments); }

#define VARIADIC(name, last, call) { va_list arguments; va_start(arguments, last); int result = call; va_end(arguments); return result; }
int fwprintf(FILE *restrict stream, const wchar_t *restrict format, ...) VARIADIC(fwprintf, format, vfwprintf(stream, format, arguments))
int wprintf(const wchar_t *restrict format, ...) VARIADIC(wprintf, format, vfwprintf(stdout, format, arguments))
int swprintf(wchar_t *restrict to, size_t size, const wchar_t *restrict format, ...) VARIADIC(swprintf, format, vswprintf(to, size, format, arguments))
int fwscanf(FILE *restrict stream, const wchar_t *restrict format, ...) VARIADIC(fwscanf, format, vfwscanf(stream, format, arguments))
int wscanf(const wchar_t *restrict format, ...) VARIADIC(wscanf, format, vfwscanf(stdin, format, arguments))
int swscanf(const wchar_t *restrict text, const wchar_t *restrict format, ...) VARIADIC(swscanf, format, vswscanf(text, format, arguments))
