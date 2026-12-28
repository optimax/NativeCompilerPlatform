// icu.dll's functions that the cultures' data takes (TO-DO "Native C#: Cultures"; CultureData.cs), declared by their names
// as the collation's are (Collation.cs; NativeCore.SystemLibraryOf in the frontend). A program that asks for no culture's
// data imports none of them.
#nullable enable

namespace NativeCore
{
#if !LINUX
    static unsafe partial class Icu
    {
        [NeverCallsBack] public static extern int uloc_getName(byte* localeID, byte* name, int nameCapacity, int* err);
        [NeverCallsBack] public static extern int uloc_canonicalize(byte* localeID, byte* name, int nameCapacity, int* err);
        [NeverCallsBack] public static extern int uloc_getLanguage(byte* localeID, byte* language, int languageCapacity, int* err);
        [NeverCallsBack] public static extern int uloc_getCountry(byte* localeID, byte* country, int countryCapacity, int* err);
        [NeverCallsBack] public static extern int uloc_getParent(byte* localeID, byte* parent, int parentCapacity, int* err);
        [NeverCallsBack] public static extern byte* uloc_getISO3Language(byte* localeID);
        [NeverCallsBack] public static extern byte* uloc_getISO3Country(byte* localeID);
        [NeverCallsBack] public static extern int uloc_getDisplayName(byte* localeID, byte* inLocaleID, char* result, int maxResultSize, int* err);
        [NeverCallsBack] public static extern int uloc_getDisplayLanguage(byte* locale, byte* displayLocale, char* language, int languageCapacity, int* status);
        [NeverCallsBack] public static extern int uloc_getDisplayCountry(byte* locale, byte* displayLocale, char* country, int countryCapacity, int* status);
        [NeverCallsBack] public static extern int uloc_countAvailable();
        [NeverCallsBack] public static extern byte* uloc_getAvailable(int n);
        [NeverCallsBack] public static extern int uloc_getCharacterOrientation(byte* localeId, int* status);
        [NeverCallsBack] public static extern int uloc_setKeywordValue(byte* keywordName, byte* keywordValue, byte* buffer, int bufferCapacity, int* status);
        [NeverCallsBack] public static extern nint unum_open(int style, char* pattern, int patternLength, byte* locale, nint parseErr, int* status);
        [NeverCallsBack] public static extern int unum_getSymbol(nint fmt, int symbol, char* buffer, int size, int* status);
        [NeverCallsBack] public static extern int unum_getAttribute(nint fmt, int attr);
        [NeverCallsBack] public static extern int unum_toPattern(nint fmt, sbyte isPatternLocalized, char* result, int resultLength, int* status);
        [NeverCallsBack] public static extern void unum_close(nint fmt);
        [NeverCallsBack] public static extern nint udat_open(int timeStyle, int dateStyle, byte* locale, char* tzID, int tzIDLength, char* pattern, int patternLength, int* status);
        [NeverCallsBack] public static extern int udat_toPattern(nint fmt, sbyte localized, char* result, int resultLength, int* status);
        [NeverCallsBack] public static extern int udat_getSymbols(nint fmt, int type, int symbolIndex, char* result, int resultLength, int* status);
        [NeverCallsBack] public static extern int udat_countSymbols(nint fmt, int type);
        [NeverCallsBack] public static extern void udat_setCalendar(nint fmt, nint calendarToSet);
        [NeverCallsBack] public static extern void udat_close(nint format);
        [NeverCallsBack] public static extern nint udatpg_open(byte* locale, int* pErrorCode);
        [NeverCallsBack] public static extern int udatpg_getBestPattern(nint dtpg, char* skeleton, int length, char* bestPattern, int capacity, int* pErrorCode);
        [NeverCallsBack] public static extern void udatpg_close(nint dtpg);
        [NeverCallsBack] public static extern nint ucal_open(char* zoneID, int len, byte* locale, int type, int* status);
        [NeverCallsBack] public static extern int ucal_getAttribute(nint cal, int attr);
        [NeverCallsBack] public static extern void ucal_close(nint cal);
        // The Japanese eras' starts (TO-DO "Native C#: Calendars"; CalendarSupport.cs).
        [NeverCallsBack] public static extern void ucal_set(nint cal, int field, int value);
        [NeverCallsBack] public static extern int ucal_get(nint cal, int field, int* status);
        [NeverCallsBack] public static extern void ucal_add(nint cal, int field, int amount, int* status);
        [NeverCallsBack] public static extern nint ucal_getKeywordValuesForLocale(byte* key, byte* locale, sbyte commonlyUsed, int* status);
        [NeverCallsBack] public static extern int uenum_count(nint en, int* status);
        [NeverCallsBack] public static extern byte* uenum_next(nint en, int* resultLength, int* status);
        [NeverCallsBack] public static extern void uenum_close(nint en);
        [NeverCallsBack] public static extern nint uldn_open(byte* locale, int dialectHandling, int* pErrorCode);
        [NeverCallsBack] public static extern int uldn_keyValueDisplayName(nint ldn, byte* key, byte* value, char* result, int maxResultSize, int* pErrorCode);
        [NeverCallsBack] public static extern void uldn_close(nint ldn);
        [NeverCallsBack] public static extern nint ures_open(byte* packageName, byte* locale, int* status);
        [NeverCallsBack] public static extern nint ures_getByKey(nint resourceBundle, byte* key, nint fillIn, int* status);
        [NeverCallsBack] public static extern int ures_getSize(nint resourceBundle);
        [NeverCallsBack] public static extern char* ures_getStringByIndex(nint resourceBundle, int indexS, int* len, int* status);
        [NeverCallsBack] public static extern void ures_close(nint resourceBundle);
        // Unicode normalization (unorm2.h, used on macOS via libicucore).
        [NeverCallsBack] public static extern nint unorm2_getNFCInstance(int* pErrorCode);
        [NeverCallsBack] public static extern nint unorm2_getNFDInstance(int* pErrorCode);
        [NeverCallsBack] public static extern nint unorm2_getNFKCInstance(int* pErrorCode);
        [NeverCallsBack] public static extern nint unorm2_getNFKDInstance(int* pErrorCode);
        [NeverCallsBack] public static extern sbyte unorm2_isNormalized(nint norm2, char* s, int length, int* pErrorCode);
        [NeverCallsBack] public static extern int unorm2_normalize(nint norm2, char* src, int length, char* dest, int capacity, int* pErrorCode);
    }
#endif
}
