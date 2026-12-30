/* Wide characters' classes (C17 7.30).
   Defines: iswalnum iswalpha iswblank iswcntrl iswdigit iswgraph iswlower iswprint iswpunct iswspace iswupper iswxdigit
   iswctype wctype towlower towupper towctrans wctrans. */
#include <wctype.h>
#include <ctype.h>
#include <string.h>

int iswalnum(wint_t c) { return c < 128 && isalnum((int)c); }
int iswalpha(wint_t c) { return c < 128 && isalpha((int)c); }
int iswblank(wint_t c) { return c < 128 && isblank((int)c); }
int iswcntrl(wint_t c) { return c < 128 && iscntrl((int)c); }
int iswdigit(wint_t c) { return c < 128 && isdigit((int)c); }
int iswgraph(wint_t c) { return c < 128 && isgraph((int)c); }
int iswlower(wint_t c) { return c < 128 && islower((int)c); }
int iswprint(wint_t c) { return c < 128 && isprint((int)c); }
int iswpunct(wint_t c) { return c < 128 && ispunct((int)c); }
int iswspace(wint_t c) { return c < 128 && isspace((int)c); }
int iswupper(wint_t c) { return c < 128 && isupper((int)c); }
int iswxdigit(wint_t c) { return c < 128 && isxdigit((int)c); }
wint_t towlower(wint_t c) { return c < 128 ? (wint_t)tolower((int)c) : c; }
wint_t towupper(wint_t c) { return c < 128 ? (wint_t)toupper((int)c) : c; }

static int (*const classes[])(wint_t) = { iswalnum, iswalpha, iswblank, iswcntrl, iswdigit, iswgraph, iswlower, iswprint, iswpunct, iswspace, iswupper, iswxdigit };
static const char *const names[] = { "alnum", "alpha", "blank", "cntrl", "digit", "graph", "lower", "print", "punct", "space", "upper", "xdigit" };

wctype_t wctype(const char *name)
{
    for (int i = 0; i < (int)(sizeof names / sizeof *names); i++) if (!strcmp(name, names[i])) return i + 1;
    return 0;
}

int iswctype(wint_t c, wctype_t type) { return type > 0 && type <= (int)(sizeof names / sizeof *names) && classes[type - 1](c); }
wctrans_t wctrans(const char *name) { return !strcmp(name, "tolower") ? 1 : !strcmp(name, "toupper") ? 2 : 0; }
wint_t towctrans(wint_t c, wctrans_t which) { return which == 1 ? towlower(c) : which == 2 ? towupper(c) : c; }
