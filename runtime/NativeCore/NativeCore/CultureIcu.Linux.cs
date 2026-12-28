// Dynamic versioned ICU loader for Linux (Documents/architecture/linux-target-v1-draft.md, section 5.1):
// Probes libicuuc.so.<v> and libicui18n.so.<v> via dlopen (versions 80 down to 60, plus unsuffixed fallback)
// and resolves version-suffixed symbols (e.g. uloc_getName_74) via dlsym with unsuffixed fallback.
// When ICU is absent on a minimal system, functions set *status = U_MISSING_RESOURCE_ERROR (2) and return 0.
#nullable enable
#if LINUX

namespace NativeCore
{
    using System;
    using System.Threading;

    static unsafe partial class Icu
    {
        const int UMissingResourceError = 2;

        static int s_lock;
        static int s_init; // 0 = not initialized, 1 = loaded, -1 = unavailable
        static nint s_uc;
        static nint s_i18n;
        static string s_suffix = "";

        static void EnsureLoaded()
        {
            if (Interlocked.CompareExchange(ref s_init, 0, 0) != 0) return;
            fixed (int* l = &s_lock)
            {
                LibSystem.AcquireLock(l);
                try
                {
                    if (s_init != 0) return;
                    int flags = LibSystem.RTLD_LAZY | LibSystem.RTLD_LOCAL;
                    for (int v = 80; v >= 60; v--)
                    {
                        var vStr = v.ToString();
                        var ucName = LibSystem.ToUtf8("libicuuc.so." + vStr);
                        nint uc;
                        fixed (byte* p = ucName) uc = LibSystem.DlOpen(p, flags);
                        if (uc == 0) continue;
                        var i18nName = LibSystem.ToUtf8("libicui18n.so." + vStr);
                        nint i18n;
                        fixed (byte* p = i18nName) i18n = LibSystem.DlOpen(p, flags);
                        s_uc = uc;
                        s_i18n = i18n;
                        long outside = Lasting.Begin();
                        s_suffix = "_" + vStr;
                        Lasting.End(outside);
                        Interlocked.Exchange(ref s_init, 1);
                        return;
                    }
                    {
                        var ucName = LibSystem.ToUtf8("libicuuc.so");
                        nint uc;
                        fixed (byte* p = ucName) uc = LibSystem.DlOpen(p, flags);
                        if (uc != 0)
                        {
                            var i18nName = LibSystem.ToUtf8("libicui18n.so");
                            nint i18n;
                            fixed (byte* p = i18nName) i18n = LibSystem.DlOpen(p, flags);
                            s_uc = uc;
                            s_i18n = i18n;
                            s_suffix = "";
                            Interlocked.Exchange(ref s_init, 1);
                            return;
                        }
                    }
                    Interlocked.Exchange(ref s_init, -1);
                }
                finally { LibSystem.ReleaseLock(l); }
            }
        }

        static nint Lookup(nint handle, string name)
        {
            if (handle == 0) return 0;
            if (s_suffix.Length > 0)
            {
                var suffixed = LibSystem.ToUtf8(name + s_suffix);
                fixed (byte* p = suffixed)
                {
                    nint fn = LibSystem.DlSym(handle, p);
                    if (fn != 0) return fn;
                }
            }
            var plain = LibSystem.ToUtf8(name);
            fixed (byte* p = plain) return LibSystem.DlSym(handle, p);
        }

        static nint Sym(ref nint slot, bool preferI18n, string name)
        {
            nint cached = Interlocked.CompareExchange(ref slot, 0, 0);
            if (cached != 0) return cached == -1 ? 0 : cached;
            EnsureLoaded();
            if (Interlocked.CompareExchange(ref s_init, 0, 0) != 1)
            {
                Interlocked.Exchange(ref slot, -1);
                return 0;
            }
            nint primary = preferI18n ? s_i18n : s_uc;
            nint secondary = preferI18n ? s_uc : s_i18n;
            nint fn = Lookup(primary, name);
            if (fn == 0) fn = Lookup(secondary, name);
            Interlocked.Exchange(ref slot, fn == 0 ? -1 : fn);
            return fn;
        }

        static int Missing(int* status)
        {
            if (status != null) *status = UMissingResourceError;
            return 0;
        }

        // Cached function pointers
        static nint p_uloc_getName, p_uloc_canonicalize, p_uloc_getLanguage, p_uloc_getCountry, p_uloc_getParent;
        static nint p_uloc_getISO3Language, p_uloc_getISO3Country, p_uloc_getDisplayName, p_uloc_getDisplayLanguage, p_uloc_getDisplayCountry;
        static nint p_uloc_countAvailable, p_uloc_getAvailable, p_uloc_getCharacterOrientation, p_uloc_setKeywordValue;
        static nint p_unum_open, p_unum_getSymbol, p_unum_getAttribute, p_unum_toPattern, p_unum_close;
        static nint p_udat_open, p_udat_toPattern, p_udat_getSymbols, p_udat_countSymbols, p_udat_setCalendar, p_udat_close;
        static nint p_udatpg_open, p_udatpg_getBestPattern, p_udatpg_close;
        static nint p_ucal_open, p_ucal_getAttribute, p_ucal_close, p_ucal_set, p_ucal_get, p_ucal_add, p_ucal_getKeywordValuesForLocale;
        static nint p_ucal_getWindowsTimeZoneID, p_ucal_getTimeZoneIDForWindowsID;
        static nint p_uenum_count, p_uenum_next, p_uenum_close;
        static nint p_uldn_open, p_uldn_keyValueDisplayName, p_uldn_close;
        static nint p_ures_open, p_ures_getByKey, p_ures_getSize, p_ures_getStringByIndex, p_ures_close;
        static nint p_unorm2_getNFCInstance, p_unorm2_getNFDInstance, p_unorm2_getNFKCInstance, p_unorm2_getNFKDInstance;
        static nint p_unorm2_isNormalized, p_unorm2_normalize;
        static nint p_ucol_open, p_ucol_openRules, p_ucol_strcoll, p_ucol_setAttribute, p_ucol_setMaxVariable;
        static nint p_ucol_getSortKey, p_ucol_getRules, p_ucol_getStrength;
        static nint p_uidna_openUTS46, p_uidna_close, p_uidna_nameToASCII, p_uidna_nameToUnicode;
        static nint p_usearch_openFromCollator, p_usearch_setText, p_usearch_setPattern, p_usearch_first, p_usearch_last;
        static nint p_usearch_getMatchedLength, p_usearch_close;
        static nint p_ucol_openElements, p_ucol_next, p_ucol_previous, p_ucol_getOffset, p_ucol_closeElements, p_ucol_getVersion;

        // uloc_*
        public static int uloc_getName(byte* localeID, byte* name, int nameCapacity, int* err)
        {
            nint fn = Sym(ref p_uloc_getName, false, "uloc_getName");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int, int*, int>)fn)(localeID, name, nameCapacity, err) : Missing(err);
        }
        public static int uloc_canonicalize(byte* localeID, byte* name, int nameCapacity, int* err)
        {
            nint fn = Sym(ref p_uloc_canonicalize, false, "uloc_canonicalize");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int, int*, int>)fn)(localeID, name, nameCapacity, err) : Missing(err);
        }
        public static int uloc_getLanguage(byte* localeID, byte* language, int languageCapacity, int* err)
        {
            nint fn = Sym(ref p_uloc_getLanguage, false, "uloc_getLanguage");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int, int*, int>)fn)(localeID, language, languageCapacity, err) : Missing(err);
        }
        public static int uloc_getCountry(byte* localeID, byte* country, int countryCapacity, int* err)
        {
            nint fn = Sym(ref p_uloc_getCountry, false, "uloc_getCountry");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int, int*, int>)fn)(localeID, country, countryCapacity, err) : Missing(err);
        }
        public static int uloc_getParent(byte* localeID, byte* parent, int parentCapacity, int* err)
        {
            nint fn = Sym(ref p_uloc_getParent, false, "uloc_getParent");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int, int*, int>)fn)(localeID, parent, parentCapacity, err) : Missing(err);
        }
        public static byte* uloc_getISO3Language(byte* localeID)
        {
            nint fn = Sym(ref p_uloc_getISO3Language, false, "uloc_getISO3Language");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*>)fn)(localeID) : null;
        }
        public static byte* uloc_getISO3Country(byte* localeID)
        {
            nint fn = Sym(ref p_uloc_getISO3Country, false, "uloc_getISO3Country");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*>)fn)(localeID) : null;
        }
        public static int uloc_getDisplayName(byte* localeID, byte* inLocaleID, char* result, int maxResultSize, int* err)
        {
            nint fn = Sym(ref p_uloc_getDisplayName, false, "uloc_getDisplayName");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, char*, int, int*, int>)fn)(localeID, inLocaleID, result, maxResultSize, err) : Missing(err);
        }
        public static int uloc_getDisplayLanguage(byte* locale, byte* displayLocale, char* language, int languageCapacity, int* status)
        {
            nint fn = Sym(ref p_uloc_getDisplayLanguage, false, "uloc_getDisplayLanguage");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, char*, int, int*, int>)fn)(locale, displayLocale, language, languageCapacity, status) : Missing(status);
        }
        public static int uloc_getDisplayCountry(byte* locale, byte* displayLocale, char* country, int countryCapacity, int* status)
        {
            nint fn = Sym(ref p_uloc_getDisplayCountry, false, "uloc_getDisplayCountry");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, char*, int, int*, int>)fn)(locale, displayLocale, country, countryCapacity, status) : Missing(status);
        }
        public static int uloc_countAvailable()
        {
            nint fn = Sym(ref p_uloc_countAvailable, false, "uloc_countAvailable");
            return fn != 0 ? ((delegate* unmanaged<int>)fn)() : 0;
        }
        public static byte* uloc_getAvailable(int n)
        {
            nint fn = Sym(ref p_uloc_getAvailable, false, "uloc_getAvailable");
            return fn != 0 ? ((delegate* unmanaged<int, byte*>)fn)(n) : null;
        }
        public static int uloc_getCharacterOrientation(byte* localeId, int* status)
        {
            nint fn = Sym(ref p_uloc_getCharacterOrientation, false, "uloc_getCharacterOrientation");
            return fn != 0 ? ((delegate* unmanaged<byte*, int*, int>)fn)(localeId, status) : Missing(status);
        }
        public static int uloc_setKeywordValue(byte* keywordName, byte* keywordValue, byte* buffer, int bufferCapacity, int* status)
        {
            nint fn = Sym(ref p_uloc_setKeywordValue, false, "uloc_setKeywordValue");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, byte*, int, int*, int>)fn)(keywordName, keywordValue, buffer, bufferCapacity, status) : Missing(status);
        }

        // unum_*
        public static nint unum_open(int style, char* pattern, int patternLength, byte* locale, nint parseErr, int* status)
        {
            nint fn = Sym(ref p_unum_open, true, "unum_open");
            return fn != 0 ? ((delegate* unmanaged<int, char*, int, byte*, nint, int*, nint>)fn)(style, pattern, patternLength, locale, parseErr, status) : Missing(status);
        }
        public static int unum_getSymbol(nint fmt, int symbol, char* buffer, int size, int* status)
        {
            nint fn = Sym(ref p_unum_getSymbol, true, "unum_getSymbol");
            return fn != 0 ? ((delegate* unmanaged<nint, int, char*, int, int*, int>)fn)(fmt, symbol, buffer, size, status) : Missing(status);
        }
        public static int unum_getAttribute(nint fmt, int attr)
        {
            nint fn = Sym(ref p_unum_getAttribute, true, "unum_getAttribute");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int>)fn)(fmt, attr) : 0;
        }
        public static int unum_toPattern(nint fmt, sbyte isPatternLocalized, char* result, int resultLength, int* status)
        {
            nint fn = Sym(ref p_unum_toPattern, true, "unum_toPattern");
            return fn != 0 ? ((delegate* unmanaged<nint, sbyte, char*, int, int*, int>)fn)(fmt, isPatternLocalized, result, resultLength, status) : Missing(status);
        }
        public static void unum_close(nint fmt)
        {
            nint fn = Sym(ref p_unum_close, true, "unum_close");
            if (fn != 0 && fmt != 0) ((delegate* unmanaged<nint, void>)fn)(fmt);
        }

        // udat_* & udatpg_*
        public static nint udat_open(int timeStyle, int dateStyle, byte* locale, char* tzID, int tzIDLength, char* pattern, int patternLength, int* status)
        {
            nint fn = Sym(ref p_udat_open, true, "udat_open");
            return fn != 0 ? ((delegate* unmanaged<int, int, byte*, char*, int, char*, int, int*, nint>)fn)(timeStyle, dateStyle, locale, tzID, tzIDLength, pattern, patternLength, status) : Missing(status);
        }
        public static int udat_toPattern(nint fmt, sbyte localized, char* result, int resultLength, int* status)
        {
            nint fn = Sym(ref p_udat_toPattern, true, "udat_toPattern");
            return fn != 0 ? ((delegate* unmanaged<nint, sbyte, char*, int, int*, int>)fn)(fmt, localized, result, resultLength, status) : Missing(status);
        }
        public static int udat_getSymbols(nint fmt, int type, int symbolIndex, char* result, int resultLength, int* status)
        {
            nint fn = Sym(ref p_udat_getSymbols, true, "udat_getSymbols");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int, char*, int, int*, int>)fn)(fmt, type, symbolIndex, result, resultLength, status) : Missing(status);
        }
        public static int udat_countSymbols(nint fmt, int type)
        {
            nint fn = Sym(ref p_udat_countSymbols, true, "udat_countSymbols");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int>)fn)(fmt, type) : 0;
        }
        public static void udat_setCalendar(nint fmt, nint calendarToSet)
        {
            nint fn = Sym(ref p_udat_setCalendar, true, "udat_setCalendar");
            if (fn != 0) ((delegate* unmanaged<nint, nint, void>)fn)(fmt, calendarToSet);
        }
        public static void udat_close(nint format)
        {
            nint fn = Sym(ref p_udat_close, true, "udat_close");
            if (fn != 0 && format != 0) ((delegate* unmanaged<nint, void>)fn)(format);
        }
        public static nint udatpg_open(byte* locale, int* pErrorCode)
        {
            nint fn = Sym(ref p_udatpg_open, true, "udatpg_open");
            return fn != 0 ? ((delegate* unmanaged<byte*, int*, nint>)fn)(locale, pErrorCode) : Missing(pErrorCode);
        }
        public static int udatpg_getBestPattern(nint dtpg, char* skeleton, int length, char* bestPattern, int capacity, int* pErrorCode)
        {
            nint fn = Sym(ref p_udatpg_getBestPattern, true, "udatpg_getBestPattern");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, char*, int, int*, int>)fn)(dtpg, skeleton, length, bestPattern, capacity, pErrorCode) : Missing(pErrorCode);
        }
        public static void udatpg_close(nint dtpg)
        {
            nint fn = Sym(ref p_udatpg_close, true, "udatpg_close");
            if (fn != 0 && dtpg != 0) ((delegate* unmanaged<nint, void>)fn)(dtpg);
        }

        // ucal_*
        public static nint ucal_open(char* zoneID, int len, byte* locale, int type, int* status)
        {
            nint fn = Sym(ref p_ucal_open, true, "ucal_open");
            return fn != 0 ? ((delegate* unmanaged<char*, int, byte*, int, int*, nint>)fn)(zoneID, len, locale, type, status) : Missing(status);
        }
        public static int ucal_getAttribute(nint cal, int attr)
        {
            nint fn = Sym(ref p_ucal_getAttribute, true, "ucal_getAttribute");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int>)fn)(cal, attr) : 0;
        }
        public static void ucal_close(nint cal)
        {
            nint fn = Sym(ref p_ucal_close, true, "ucal_close");
            if (fn != 0 && cal != 0) ((delegate* unmanaged<nint, void>)fn)(cal);
        }
        public static void ucal_set(nint cal, int field, int value)
        {
            nint fn = Sym(ref p_ucal_set, true, "ucal_set");
            if (fn != 0) ((delegate* unmanaged<nint, int, int, void>)fn)(cal, field, value);
        }
        public static int ucal_get(nint cal, int field, int* status)
        {
            nint fn = Sym(ref p_ucal_get, true, "ucal_get");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int*, int>)fn)(cal, field, status) : Missing(status);
        }
        public static void ucal_add(nint cal, int field, int amount, int* status)
        {
            nint fn = Sym(ref p_ucal_add, true, "ucal_add");
            if (fn != 0) ((delegate* unmanaged<nint, int, int, int*, void>)fn)(cal, field, amount, status);
            else Missing(status);
        }
        public static nint ucal_getKeywordValuesForLocale(byte* key, byte* locale, sbyte commonlyUsed, int* status)
        {
            nint fn = Sym(ref p_ucal_getKeywordValuesForLocale, true, "ucal_getKeywordValuesForLocale");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, sbyte, int*, nint>)fn)(key, locale, commonlyUsed, status) : Missing(status);
        }
        public static int ucal_getWindowsTimeZoneID(char* id, int length, char* windowsId, int capacity, int* status)
        {
            nint fn = Sym(ref p_ucal_getWindowsTimeZoneID, true, "ucal_getWindowsTimeZoneID");
            return fn != 0 ? ((delegate* unmanaged<char*, int, char*, int, int*, int>)fn)(id, length, windowsId, capacity, status) : Missing(status);
        }
        public static int ucal_getTimeZoneIDForWindowsID(char* windowsId, int length, byte* region, char* id, int capacity, int* status)
        {
            nint fn = Sym(ref p_ucal_getTimeZoneIDForWindowsID, true, "ucal_getTimeZoneIDForWindowsID");
            return fn != 0 ? ((delegate* unmanaged<char*, int, byte*, char*, int, int*, int>)fn)(windowsId, length, region, id, capacity, status) : Missing(status);
        }

        // uenum_*
        public static int uenum_count(nint en, int* status)
        {
            nint fn = Sym(ref p_uenum_count, false, "uenum_count");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int>)fn)(en, status) : Missing(status);
        }
        public static byte* uenum_next(nint en, int* resultLength, int* status)
        {
            nint fn = Sym(ref p_uenum_next, false, "uenum_next");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int*, byte*>)fn)(en, resultLength, status) : (byte*)Missing(status);
        }
        public static void uenum_close(nint en)
        {
            nint fn = Sym(ref p_uenum_close, false, "uenum_close");
            if (fn != 0 && en != 0) ((delegate* unmanaged<nint, void>)fn)(en);
        }

        // uldn_*
        public static nint uldn_open(byte* locale, int dialectHandling, int* pErrorCode)
        {
            nint fn = Sym(ref p_uldn_open, false, "uldn_open");
            return fn != 0 ? ((delegate* unmanaged<byte*, int, int*, nint>)fn)(locale, dialectHandling, pErrorCode) : Missing(pErrorCode);
        }
        public static int uldn_keyValueDisplayName(nint ldn, byte* key, byte* value, char* result, int maxResultSize, int* pErrorCode)
        {
            nint fn = Sym(ref p_uldn_keyValueDisplayName, false, "uldn_keyValueDisplayName");
            return fn != 0 ? ((delegate* unmanaged<nint, byte*, byte*, char*, int, int*, int>)fn)(ldn, key, value, result, maxResultSize, pErrorCode) : Missing(pErrorCode);
        }
        public static void uldn_close(nint ldn)
        {
            nint fn = Sym(ref p_uldn_close, false, "uldn_close");
            if (fn != 0 && ldn != 0) ((delegate* unmanaged<nint, void>)fn)(ldn);
        }

        // ures_*
        public static nint ures_open(byte* packageName, byte* locale, int* status)
        {
            nint fn = Sym(ref p_ures_open, false, "ures_open");
            return fn != 0 ? ((delegate* unmanaged<byte*, byte*, int*, nint>)fn)(packageName, locale, status) : Missing(status);
        }
        public static nint ures_getByKey(nint resourceBundle, byte* key, nint fillIn, int* status)
        {
            nint fn = Sym(ref p_ures_getByKey, false, "ures_getByKey");
            return fn != 0 ? ((delegate* unmanaged<nint, byte*, nint, int*, nint>)fn)(resourceBundle, key, fillIn, status) : Missing(status);
        }
        public static int ures_getSize(nint resourceBundle)
        {
            nint fn = Sym(ref p_ures_getSize, false, "ures_getSize");
            return fn != 0 ? ((delegate* unmanaged<nint, int>)fn)(resourceBundle) : 0;
        }
        public static char* ures_getStringByIndex(nint resourceBundle, int indexS, int* len, int* status)
        {
            nint fn = Sym(ref p_ures_getStringByIndex, false, "ures_getStringByIndex");
            return fn != 0 ? ((delegate* unmanaged<nint, int, int*, int*, char*>)fn)(resourceBundle, indexS, len, status) : (char*)Missing(status);
        }
        public static void ures_close(nint resourceBundle)
        {
            nint fn = Sym(ref p_ures_close, false, "ures_close");
            if (fn != 0 && resourceBundle != 0) ((delegate* unmanaged<nint, void>)fn)(resourceBundle);
        }

        // unorm2_*
        public static nint unorm2_getNFCInstance(int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_getNFCInstance, false, "unorm2_getNFCInstance");
            return fn != 0 ? ((delegate* unmanaged<int*, nint>)fn)(pErrorCode) : Missing(pErrorCode);
        }
        public static nint unorm2_getNFDInstance(int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_getNFDInstance, false, "unorm2_getNFDInstance");
            return fn != 0 ? ((delegate* unmanaged<int*, nint>)fn)(pErrorCode) : Missing(pErrorCode);
        }
        public static nint unorm2_getNFKCInstance(int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_getNFKCInstance, false, "unorm2_getNFKCInstance");
            return fn != 0 ? ((delegate* unmanaged<int*, nint>)fn)(pErrorCode) : Missing(pErrorCode);
        }
        public static nint unorm2_getNFKDInstance(int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_getNFKDInstance, false, "unorm2_getNFKDInstance");
            return fn != 0 ? ((delegate* unmanaged<int*, nint>)fn)(pErrorCode) : Missing(pErrorCode);
        }
        public static sbyte unorm2_isNormalized(nint norm2, char* s, int length, int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_isNormalized, false, "unorm2_isNormalized");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, int*, sbyte>)fn)(norm2, s, length, pErrorCode) : (sbyte)Missing(pErrorCode);
        }
        public static int unorm2_normalize(nint norm2, char* src, int length, char* dest, int capacity, int* pErrorCode)
        {
            nint fn = Sym(ref p_unorm2_normalize, false, "unorm2_normalize");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, char*, int, int*, int>)fn)(norm2, src, length, dest, capacity, pErrorCode) : Missing(pErrorCode);
        }

        // ucol_* & uidna_* & usearch_*
        public static nint ucol_open(byte* locale, int* status)
        {
            nint fn = Sym(ref p_ucol_open, true, "ucol_open");
            return fn != 0 ? ((delegate* unmanaged<byte*, int*, nint>)fn)(locale, status) : Missing(status);
        }
        public static nint ucol_openRules(char* rules, int rulesLength, int normalizationMode, int strength, nint parseError, int* status)
        {
            nint fn = Sym(ref p_ucol_openRules, true, "ucol_openRules");
            return fn != 0 ? ((delegate* unmanaged<char*, int, int, int, nint, int*, nint>)fn)(rules, rulesLength, normalizationMode, strength, parseError, status) : Missing(status);
        }
        public static int ucol_strcoll(nint collator, char* source, int sourceLength, char* target, int targetLength)
        {
            nint fn = Sym(ref p_ucol_strcoll, true, "ucol_strcoll");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, char*, int, int>)fn)(collator, source, sourceLength, target, targetLength) : 0;
        }
        public static void ucol_setAttribute(nint collator, int attribute, int value, int* status)
        {
            nint fn = Sym(ref p_ucol_setAttribute, true, "ucol_setAttribute");
            if (fn != 0) ((delegate* unmanaged<nint, int, int, int*, void>)fn)(collator, attribute, value, status);
            else Missing(status);
        }
        public static void ucol_setMaxVariable(nint collator, int group, int* status)
        {
            nint fn = Sym(ref p_ucol_setMaxVariable, true, "ucol_setMaxVariable");
            if (fn != 0) ((delegate* unmanaged<nint, int, int*, void>)fn)(collator, group, status);
            else Missing(status);
        }
        public static int ucol_getSortKey(nint collator, char* source, int sourceLength, byte* result, int resultLength)
        {
            nint fn = Sym(ref p_ucol_getSortKey, true, "ucol_getSortKey");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, byte*, int, int>)fn)(collator, source, sourceLength, result, resultLength) : 0;
        }
        public static char* ucol_getRules(nint collator, int* length)
        {
            nint fn = Sym(ref p_ucol_getRules, true, "ucol_getRules");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, char*>)fn)(collator, length) : null;
        }
        public static int ucol_getStrength(nint collator)
        {
            nint fn = Sym(ref p_ucol_getStrength, true, "ucol_getStrength");
            return fn != 0 ? ((delegate* unmanaged<nint, int>)fn)(collator) : 0;
        }
        public static nint uidna_openUTS46(uint options, int* status)
        {
            nint fn = Sym(ref p_uidna_openUTS46, false, "uidna_openUTS46");
            return fn != 0 ? ((delegate* unmanaged<uint, int*, nint>)fn)(options, status) : Missing(status);
        }
        public static void uidna_close(nint idna)
        {
            nint fn = Sym(ref p_uidna_close, false, "uidna_close");
            if (fn != 0 && idna != 0) ((delegate* unmanaged<nint, void>)fn)(idna);
        }
        public static int uidna_nameToASCII(nint idna, char* name, int length, char* dest, int capacity, byte* info, int* status)
        {
            nint fn = Sym(ref p_uidna_nameToASCII, false, "uidna_nameToASCII");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, char*, int, byte*, int*, int>)fn)(idna, name, length, dest, capacity, info, status) : Missing(status);
        }
        public static int uidna_nameToUnicode(nint idna, char* name, int length, char* dest, int capacity, byte* info, int* status)
        {
            nint fn = Sym(ref p_uidna_nameToUnicode, false, "uidna_nameToUnicode");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, char*, int, byte*, int*, int>)fn)(idna, name, length, dest, capacity, info, status) : Missing(status);
        }
        public static nint usearch_openFromCollator(char* pattern, int patternLength, char* text, int textLength, nint collator, nint breakIterator, int* status)
        {
            nint fn = Sym(ref p_usearch_openFromCollator, true, "usearch_openFromCollator");
            return fn != 0 ? ((delegate* unmanaged<char*, int, char*, int, nint, nint, int*, nint>)fn)(pattern, patternLength, text, textLength, collator, breakIterator, status) : Missing(status);
        }
        public static void usearch_setText(nint search, char* text, int textLength, int* status)
        {
            nint fn = Sym(ref p_usearch_setText, true, "usearch_setText");
            if (fn != 0) ((delegate* unmanaged<nint, char*, int, int*, void>)fn)(search, text, textLength, status);
            else Missing(status);
        }
        public static void usearch_setPattern(nint search, char* pattern, int patternLength, int* status)
        {
            nint fn = Sym(ref p_usearch_setPattern, true, "usearch_setPattern");
            if (fn != 0) ((delegate* unmanaged<nint, char*, int, int*, void>)fn)(search, pattern, patternLength, status);
            else Missing(status);
        }
        public static int usearch_first(nint search, int* status)
        {
            nint fn = Sym(ref p_usearch_first, true, "usearch_first");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int>)fn)(search, status) : Missing(status);
        }
        public static int usearch_last(nint search, int* status)
        {
            nint fn = Sym(ref p_usearch_last, true, "usearch_last");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int>)fn)(search, status) : Missing(status);
        }
        public static int usearch_getMatchedLength(nint search)
        {
            nint fn = Sym(ref p_usearch_getMatchedLength, true, "usearch_getMatchedLength");
            return fn != 0 ? ((delegate* unmanaged<nint, int>)fn)(search) : 0;
        }
        public static void usearch_close(nint search)
        {
            nint fn = Sym(ref p_usearch_close, true, "usearch_close");
            if (fn != 0 && search != 0) ((delegate* unmanaged<nint, void>)fn)(search);
        }
        public static nint ucol_openElements(nint collator, char* text, int textLength, int* status)
        {
            nint fn = Sym(ref p_ucol_openElements, true, "ucol_openElements");
            return fn != 0 ? ((delegate* unmanaged<nint, char*, int, int*, nint>)fn)(collator, text, textLength, status) : Missing(status);
        }
        public static int ucol_next(nint elements, int* status)
        {
            nint fn = Sym(ref p_ucol_next, true, "ucol_next");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int>)fn)(elements, status) : Missing(status);
        }
        public static int ucol_previous(nint elements, int* status)
        {
            nint fn = Sym(ref p_ucol_previous, true, "ucol_previous");
            return fn != 0 ? ((delegate* unmanaged<nint, int*, int>)fn)(elements, status) : Missing(status);
        }
        public static int ucol_getOffset(nint elements)
        {
            nint fn = Sym(ref p_ucol_getOffset, true, "ucol_getOffset");
            return fn != 0 ? ((delegate* unmanaged<nint, int>)fn)(elements) : 0;
        }
        public static void ucol_closeElements(nint elements)
        {
            nint fn = Sym(ref p_ucol_closeElements, true, "ucol_closeElements");
            if (fn != 0 && elements != 0) ((delegate* unmanaged<nint, void>)fn)(elements);
        }
        public static void ucol_getVersion(nint collator, byte* info)
        {
            nint fn = Sym(ref p_ucol_getVersion, true, "ucol_getVersion");
            if (fn != 0) ((delegate* unmanaged<nint, byte*, void>)fn)(collator, info);
        }
    }
}

#endif
