// Written by the work's scratch tables program from the CLR's answers (TO-DO "Native C#: Cultures"): what .NET keeps in a table of
// its own (IcuLocaleData) rather than asking ICU, for each culture .NET lists, those Windows lists beside them, and the deprecated zh-CHS and zh-CHT: the
// LCID, the Windows three-letter language name, the code pages, the list separator, the digit substitution, and a neutral culture's
// specific culture. A row is "name win3 pages listAndDigits lcid specific consoleFallback" (= for itself), by name in lower case, in ordinal order.
#nullable enable

namespace NativeCore
{
    static class CultureTables
    {
        /// <summary>The distinct code pages: ANSI, OEM, Mac and EBCDIC, four to a set.</summary>
        const string PageText =
            "0,1,2,500," +
            "1252,850,10000,500," +
            "1256,720,10004,20420," +
            "1252,850,10000,20284," +
            "1254,857,10081,20905," +
            "1251,866,10007,20880," +
            "1251,866,10007,500," +
            "1251,866,10007,21025," +
            "1252,850,10000,20297," +
            "1250,852,10082,870," +
            "1251,855,10082,870," +
            "1252,850,2,500," +
            "1250,852,10029,500," +
            "1252,850,10000,20285," +
            "1252,850,10000,20277," +
            "1252,850,10000,20273," +
            "1252,850,10000,870," +
            "1253,737,10006,20273," +
            "1252,437,10000,37," +
            "1252,850,10000,37," +
            "1252,437,10000,500," +
            "1257,775,10029,500," +
            "1252,850,10000,20278," +
            "1252,850,10079,20277," +
            "1255,862,10005,500," +
            "1250,852,10082,500," +
            "1252,850,10079,20871," +
            "1252,850,10000,20280," +
            "932,932,10001,20290," +
            "949,949,10003,20833," +
            "1250,852,10029,20880," +
            "1250,852,2,500," +
            "1251,866,2,500," +
            "1251,855,10007,21025," +
            "874,874,10021,20838," +
            "1251,866,10017,500," +
            "1256,720,2,500," +
            "1254,857,10029,500," +
            "1258,1258,10000,500," +
            "936,936,10008,500," +
            "950,950,10002,500";

        static int[]? s_pages;

        const string Rows =
            "aa  0 s1 4096 aa-ET en-US\n" +
            "aa-dj  0 s1 4096  en-US\n" +
            "aa-er  0 s1 4096  en-US\n" +
            "aa-et  0 s1 4096  en-US\n" +
            "af AFK 1 s1 54 af-ZA af-ZA\n" +
            "af-na  1 s1 4096  en-US\n" +
            "af-za AFK 1 s1 1078  =\n" +
            "agq  0 s1 4096 agq-CM en-US\n" +
            "agq-cm  0 s1 4096  en-US\n" +
            "ak  0 s1 4096 ak-GH en-US\n" +
            "ak-gh  0 s1 4096  en-US\n" +
            "am AMH 0 s1 94 am-ET en-US\n" +
            "am-et AMH 0 s1 1118  en-US\n" +
            "ar ARA 2 s0 1 ar-SA en-US\n" +
            "ar-001  2 s0 4096  en-US\n" +
            "ar-ae ARU 2 s0 14337  en-US\n" +
            "ar-bh ARH 2 s0 15361  en-US\n" +
            "ar-dj  2 s0 4096  en-US\n" +
            "ar-dz ARG 2 s1 5121  fr-FR\n" +
            "ar-eg ARE 2 s0 3073  en-US\n" +
            "ar-er  2 s0 4096  en-US\n" +
            "ar-il  2 s0 4096  en-US\n" +
            "ar-iq ARI 2 s0 2049  en-US\n" +
            "ar-jo ARJ 2 s0 11265  en-US\n" +
            "ar-km  2 s0 4096  en-US\n" +
            "ar-kw ARK 2 s0 13313  en-US\n" +
            "ar-lb ARB 2 s0 12289  en-US\n" +
            "ar-ly ARL 2 s1 4097  en-US\n" +
            "ar-ma ARM 2 s1 6145  fr-FR\n" +
            "ar-mr  2 s0 4096  en-US\n" +
            "ar-om ARO 2 s0 8193  en-US\n" +
            "ar-ps  2 s0 4096  en-US\n" +
            "ar-qa ARQ 2 s0 16385  en-US\n" +
            "ar-sa ARA 2 s0 1025  en-US\n" +
            "ar-sd  2 s0 4096  en-US\n" +
            "ar-so  2 s0 4096  en-US\n" +
            "ar-ss  2 s0 4096  en-US\n" +
            "ar-sy ARS 2 s0 10241  en-US\n" +
            "ar-td  2 s0 4096  en-US\n" +
            "ar-tn ART 2 s1 7169  fr-FR\n" +
            "ar-ye ARY 2 s0 9217  en-US\n" +
            "arn MPD 3 c1 122 arn-CL arn-CL\n" +
            "arn-cl MPD 3 c1 1146  =\n" +
            "as ASM 0 c1 77 as-IN en-US\n" +
            "as-in ASM 0 c1 1101  en-US\n" +
            "asa  0 s1 4096 asa-TZ en-US\n" +
            "asa-tz  0 s1 4096  en-US\n" +
            "ast  0 s1 4096 ast-ES en-US\n" +
            "ast-es  0 s1 4096  en-US\n" +
            "az AZE 4 s1 44 az-Latn-AZ az-Latn-AZ\n" +
            "az-cyrl AZC 5 s1 29740 az-Cyrl-AZ az-Cyrl-AZ\n" +
            "az-cyrl-az AZC 5 s1 2092  =\n" +
            "az-latn AZE 4 s1 30764 az-Latn-AZ az-Latn-AZ\n" +
            "az-latn-az AZE 4 s1 1068  =\n" +
            "ba BAS 5 s1 109 ba-RU ba-RU\n" +
            "ba-ru BAS 5 s1 1133  =\n" +
            "bas  0 s1 4096 bas-CM en-US\n" +
            "bas-cm  0 s1 4096  en-US\n" +
            "be BEL 6 s1 35 be-BY be-BY\n" +
            "be-by BEL 6 s1 1059  =\n" +
            "bem  0 s1 4096 bem-ZM en-US\n" +
            "bem-zm  0 s1 4096  en-US\n" +
            "bez  0 s1 4096 bez-TZ en-US\n" +
            "bez-tz  0 s1 4096  en-US\n" +
            "bg BGR 7 s1 2 bg-BG bg-BG\n" +
            "bg-bg BGR 7 s1 1026  =\n" +
            "bgc  0 c1 4096  \n" +
            "bgc-deva  0 c1 4096  \n" +
            "bgc-deva-in  0 c1 4096  \n" +
            "bgc-in  0 c1 4096  \n" +
            "bho  0 c1 4096  \n" +
            "bho-deva  0 c1 4096  \n" +
            "bho-deva-in  0 c1 4096  \n" +
            "bho-in  0 c1 4096  \n" +
            "bin  1 s1 102 bin-NG en-US\n" +
            "bin-ng  1 s1 1126  en-US\n" +
            "bm  0 s1 4096 bm-Latn-ML en-US\n" +
            "bm-latn  0 s1 4096 bm-Latn-ML en-US\n" +
            "bm-latn-ml  0 s1 4096  en-US\n" +
            "bm-ml  0 c1 4096  \n" +
            "bn BNB 0 c1 69 bn-BD en-US\n" +
            "bn-bd BNB 0 c1 2117  en-US\n" +
            "bn-in BNG 0 c1 1093  en-US\n" +
            "bo BOB 0 c1 81 bo-CN en-US\n" +
            "bo-cn BOB 0 c1 1105  en-US\n" +
            "bo-in  0 s1 4096  en-US\n" +
            "br BRE 8 s1 126 br-FR br-FR\n" +
            "br-fr BRE 8 s1 1150  =\n" +
            "brx  0 s1 4096 brx-IN en-US\n" +
            "brx-in  0 s1 4096  en-US\n" +
            "bs BSB 9 s1 30746 bs-Latn-BA bs-Latn-BA\n" +
            "bs-cyrl BSC 10 s1 25626 bs-Cyrl-BA bs-Cyrl-BA\n" +
            "bs-cyrl-ba BSC 10 s1 8218  =\n" +
            "bs-latn BSB 9 s1 26650 bs-Latn-BA bs-Latn-BA\n" +
            "bs-latn-ba BSB 9 s1 5146  =\n" +
            "byn  0 s1 4096 byn-ER en-US\n" +
            "byn-er  0 s1 4096  en-US\n" +
            "ca CAT 1 s1 3 ca-ES ca-ES\n" +
            "ca-ad  11 s1 4096  en-US\n" +
            "ca-es CAT 1 s1 1027  =\n" +
            "ca-es-valencia VAL 1 s1 2051  ca-ES\n" +
            "ca-fr  11 s1 4096  en-US\n" +
            "ca-it  11 s1 4096  en-US\n" +
            "ccp  0 c1 4096  \n" +
            "ccp-bd  0 c1 4096  \n" +
            "ccp-cakm  0 c1 4096  \n" +
            "ccp-cakm-bd  0 c1 4096  \n" +
            "ccp-cakm-in  0 c1 4096  \n" +
            "ccp-in  0 c1 4096  \n" +
            "ce  0 s1 4096 ce-RU en-US\n" +
            "ce-ru  0 s1 4096  en-US\n" +
            "ceb  0 c1 4096  \n" +
            "ceb-latn  0 c1 4096  \n" +
            "ceb-latn-ph  0 c1 4096  \n" +
            "ceb-ph  0 c1 4096  \n" +
            "cgg  0 s1 4096 cgg-UG en-US\n" +
            "cgg-ug  0 s1 4096  en-US\n" +
            "chr CRE 0 c1 92 chr-Cher-US en-US\n" +
            "chr-cher CRE 0 c1 31836 chr-Cher-US en-US\n" +
            "chr-cher-us CRE 0 c1 1116  en-US\n" +
            "chr-us  0 c1 4096  \n" +
            "ckb  2 c1 4096  \n" +
            "ckb-iq  2 c1 4096  \n" +
            "ckb-ir  0 c1 4096  \n" +
            "co COS 8 s1 131 co-FR co-FR\n" +
            "co-fr COS 8 s1 1155  =\n" +
            "cs CSY 12 s1 5 cs-CZ cs-CZ\n" +
            "cs-cz CSY 12 s1 1029  =\n" +
            "cu  0 s1 4096 cu-RU en-US\n" +
            "cu-ru  0 s1 4096  en-US\n" +
            "cv  0 c1 4096  \n" +
            "cv-cyrl  0 c1 4096  \n" +
            "cv-cyrl-ru  0 c1 4096  \n" +
            "cv-ru  0 c1 4096  \n" +
            "cy CYM 13 s1 82 cy-GB cy-GB\n" +
            "cy-gb CYM 13 s1 1106  =\n" +
            "da DAN 14 s1 6 da-DK da-DK\n" +
            "da-dk DAN 14 s1 1030  =\n" +
            "da-gl  11 s1 4096  en-US\n" +
            "dav  0 s1 4096 dav-KE en-US\n" +
            "dav-ke  0 s1 4096  en-US\n" +
            "de DEU 15 s1 7 de-DE de-DE\n" +
            "de-at DEA 15 s1 3079  =\n" +
            "de-be  15 s1 4096  en-US\n" +
            "de-ch DES 15 s1 2055  =\n" +
            "de-de DEU 15 s1 1031  =\n" +
            "de-it  0 s1 4096  en-US\n" +
            "de-li DEC 15 s1 5127  =\n" +
            "de-lu DEL 15 s1 4103  =\n" +
            "dje  0 s1 4096 dje-NE en-US\n" +
            "dje-ne  0 s1 4096  en-US\n" +
            "doi  0 c1 4096  \n" +
            "doi-deva  0 c1 4096  \n" +
            "doi-deva-in  0 c1 4096  \n" +
            "doi-in  0 c1 4096  \n" +
            "dsb DSB 16 s1 31790 dsb-DE dsb-DE\n" +
            "dsb-de DSB 16 s1 2094  =\n" +
            "dua  0 s1 4096 dua-CM en-US\n" +
            "dua-cm  0 s1 4096  en-US\n" +
            "dv DIV 0 a1 101 dv-MV en-US\n" +
            "dv-mv DIV 0 a1 1125  en-US\n" +
            "dyo  0 s1 4096 dyo-SN en-US\n" +
            "dyo-sn  0 s1 4096  en-US\n" +
            "dz  0 s2 4096 dz-BT en-US\n" +
            "dz-bt  0 s2 3153  en-US\n" +
            "ebu  0 s1 4096 ebu-KE en-US\n" +
            "ebu-ke  0 s1 4096  en-US\n" +
            "ee  0 s1 4096 ee-GH en-US\n" +
            "ee-gh  0 s1 4096  en-US\n" +
            "ee-tg  0 s1 4096  en-US\n" +
            "el ELL 17 s1 8 el-GR el-GR\n" +
            "el-cy  17 s1 4096  en-US\n" +
            "el-gr ELL 17 s1 1032  =\n" +
            "en ENU 18 c1 9 en-US en-US\n" +
            "en-001  1 c1 4096  en-US\n" +
            "en-029 ENB 1 c1 9225  =\n" +
            "en-150  0 c1 4096  en-US\n" +
            "en-ae  0 c1 4096  \n" +
            "en-ag  1 c1 4096  en-US\n" +
            "en-ai  1 c1 4096  en-US\n" +
            "en-as  1 c1 4096  en-US\n" +
            "en-at  0 c1 4096  en-US\n" +
            "en-au ENA 1 c1 3081  =\n" +
            "en-bb  1 c1 4096  en-US\n" +
            "en-be  1 c1 4096  en-US\n" +
            "en-bi  0 c1 4096  en-US\n" +
            "en-bm  1 c1 4096  en-US\n" +
            "en-bs  1 c1 4096  en-US\n" +
            "en-bw  1 c1 4096  en-US\n" +
            "en-bz ENL 1 c1 10249  =\n" +
            "en-ca ENC 19 c1 4105  =\n" +
            "en-cc  1 c1 4096  en-US\n" +
            "en-ch  0 c1 4096  en-US\n" +
            "en-ck  1 c1 4096  en-US\n" +
            "en-cm  1 c1 4096  en-US\n" +
            "en-cx  1 c1 4096  en-US\n" +
            "en-cy  0 c1 4096  en-US\n" +
            "en-de  0 c1 4096  en-US\n" +
            "en-dk  0 c1 4096  en-US\n" +
            "en-dm  1 c1 4096  en-US\n" +
            "en-er  1 c1 4096  en-US\n" +
            "en-fi  0 c1 4096  en-US\n" +
            "en-fj  1 c1 4096  en-US\n" +
            "en-fk  1 c1 4096  en-US\n" +
            "en-fm  1 c1 4096  en-US\n" +
            "en-gb ENG 13 c1 2057  =\n" +
            "en-gd  1 c1 4096  en-US\n" +
            "en-gg  1 c1 4096  en-US\n" +
            "en-gh  1 c1 4096  en-US\n" +
            "en-gi  1 c1 4096  en-US\n" +
            "en-gm  1 c1 4096  en-US\n" +
            "en-gu  1 c1 4096  en-US\n" +
            "en-gy  1 c1 4096  en-US\n" +
            "en-hk ENH 1 c1 15369  en-US\n" +
            "en-id  1 s1 14345  en-US\n" +
            "en-ie ENI 1 c1 6153  =\n" +
            "en-il  0 c1 4096  en-US\n" +
            "en-im  1 c1 4096  en-US\n" +
            "en-in ENN 18 c1 16393  =\n" +
            "en-io  1 c1 4096  en-US\n" +
            "en-je  1 c1 4096  en-US\n" +
            "en-jm ENJ 1 c1 8201  =\n" +
            "en-ke  1 c1 4096  en-US\n" +
            "en-ki  1 c1 4096  en-US\n" +
            "en-kn  1 c1 4096  en-US\n" +
            "en-ky  1 c1 4096  en-US\n" +
            "en-lc  1 c1 4096  en-US\n" +
            "en-lr  1 c1 4096  en-US\n" +
            "en-ls  1 c1 4096  en-US\n" +
            "en-mg  1 c1 4096  en-US\n" +
            "en-mh  1 c1 4096  en-US\n" +
            "en-mo  1 c1 4096  en-US\n" +
            "en-mp  1 c1 4096  en-US\n" +
            "en-ms  1 c1 4096  en-US\n" +
            "en-mt  1 c1 4096  en-US\n" +
            "en-mu  1 c1 4096  en-US\n" +
            "en-mv  0 c1 4096  \n" +
            "en-mw  1 c1 4096  en-US\n" +
            "en-my ENM 18 c1 17417  =\n" +
            "en-na  1 c1 4096  en-US\n" +
            "en-nf  1 c1 4096  en-US\n" +
            "en-ng  1 c1 4096  en-US\n" +
            "en-nl  0 c1 4096  en-US\n" +
            "en-nr  1 c1 4096  en-US\n" +
            "en-nu  1 c1 4096  en-US\n" +
            "en-nz ENZ 1 c1 5129  =\n" +
            "en-pg  1 c1 4096  en-US\n" +
            "en-ph ENP 20 c1 13321  =\n" +
            "en-pk  1 c1 4096  en-US\n" +
            "en-pn  1 c1 4096  en-US\n" +
            "en-pr  1 c1 4096  en-US\n" +
            "en-pw  1 c1 4096  en-US\n" +
            "en-rw  1 c1 4096  en-US\n" +
            "en-sb  1 c1 4096  en-US\n" +
            "en-sc  1 c1 4096  en-US\n" +
            "en-sd  1 c1 4096  en-US\n" +
            "en-se  0 c1 4096  en-US\n" +
            "en-sg ENE 18 c1 18441  =\n" +
            "en-sh  1 c1 4096  en-US\n" +
            "en-si  0 c1 4096  en-US\n" +
            "en-sl  1 c1 4096  en-US\n" +
            "en-ss  1 c1 4096  en-US\n" +
            "en-sx  1 c1 4096  en-US\n" +
            "en-sz  1 c1 4096  en-US\n" +
            "en-tc  1 c1 4096  en-US\n" +
            "en-tk  1 c1 4096  en-US\n" +
            "en-to  1 c1 4096  en-US\n" +
            "en-tt ENT 1 c1 11273  =\n" +
            "en-tv  1 c1 4096  en-US\n" +
            "en-tz  1 c1 4096  en-US\n" +
            "en-ug  1 c1 4096  en-US\n" +
            "en-um  1 c1 4096  en-US\n" +
            "en-us ENU 18 c1 1033  =\n" +
            "en-us-posix  18 c1 4096  \n" +
            "en-vc  1 c1 4096  en-US\n" +
            "en-vg  1 c1 4096  en-US\n" +
            "en-vi  1 c1 4096  en-US\n" +
            "en-vu  1 c1 4096  en-US\n" +
            "en-ws  1 c1 4096  en-US\n" +
            "en-za ENS 20 c1 7177  =\n" +
            "en-zm  1 c1 4096  en-US\n" +
            "en-zw ENW 20 c1 12297  =\n" +
            "eo  0 s1 4096 eo-001 en-US\n" +
            "eo-001  0 s1 4096  en-US\n" +
            "es ESP 3 s1 10 es-ES es-ES\n" +
            "es-419 ESJ 3 s1 22538  en-US\n" +
            "es-ar ESS 3 s1 11274  =\n" +
            "es-bo ESB 3 s1 16394  =\n" +
            "es-br  0 s1 4096  en-US\n" +
            "es-bz  0 c1 4096  \n" +
            "es-cl ESL 3 s1 13322  =\n" +
            "es-co ESO 3 s1 9226  =\n" +
            "es-cr ESC 3 s1 5130  =\n" +
            "es-cu ESK 3 s1 23562  en-US\n" +
            "es-do ESD 3 s1 7178  =\n" +
            "es-ec ESF 3 s1 12298  =\n" +
            "es-es ESN 3 s1 3082  =\n" +
            "es-gq  3 s1 4096  en-US\n" +
            "es-gt ESG 3 s1 4106  =\n" +
            "es-hn ESH 3 s1 18442  =\n" +
            "es-mx ESM 3 c1 2058  =\n" +
            "es-ni ESI 3 s1 19466  =\n" +
            "es-pa ESA 3 s1 6154  =\n" +
            "es-pe ESR 3 s1 10250  =\n" +
            "es-ph  3 s1 4096  en-US\n" +
            "es-pr ESU 3 s1 20490  =\n" +
            "es-py ESZ 3 s1 15370  =\n" +
            "es-sv ESE 3 s1 17418  =\n" +
            "es-us EST 3 c1 21514  =\n" +
            "es-uy ESY 3 s1 14346  =\n" +
            "es-ve ESV 3 s1 8202  =\n" +
            "et ETI 21 s1 37 et-EE et-EE\n" +
            "et-ee ETI 21 s1 1061  =\n" +
            "eu EUQ 11 s1 45 eu-ES en-US\n" +
            "eu-es EUQ 11 s1 1069  en-US\n" +
            "ewo  0 s1 4096 ewo-CM en-US\n" +
            "ewo-cm  0 s1 4096  en-US\n" +
            "fa FAR 2 b0 41 fa-IR en-US\n" +
            "fa-af  2 c1 4096  \n" +
            "fa-ir FAR 2 b0 1065  en-US\n" +
            "ff FUL 8 s1 103 ff-Latn-SN ff-Latn-SN\n" +
            "ff-adlm  0 c1 4096  \n" +
            "ff-adlm-bf  0 c1 4096  \n" +
            "ff-adlm-cm  0 c1 4096  \n" +
            "ff-adlm-gh  0 c1 4096  \n" +
            "ff-adlm-gm  0 c1 4096  \n" +
            "ff-adlm-gn  0 c1 4096  \n" +
            "ff-adlm-gw  0 c1 4096  \n" +
            "ff-adlm-lr  0 c1 4096  \n" +
            "ff-adlm-mr  0 c1 4096  \n" +
            "ff-adlm-ne  0 c1 4096  \n" +
            "ff-adlm-ng  0 c1 4096  \n" +
            "ff-adlm-sl  0 c1 4096  \n" +
            "ff-adlm-sn  0 c1 4096  \n" +
            "ff-latn FUL 8 s1 31847 ff-Latn-SN ff-Latn-SN\n" +
            "ff-latn-bf  0 c1 4096  \n" +
            "ff-latn-cm  8 c1 4096  \n" +
            "ff-latn-gh  0 c1 4096  \n" +
            "ff-latn-gm  0 c1 4096  \n" +
            "ff-latn-gn  8 c1 4096  \n" +
            "ff-latn-gw  0 c1 4096  \n" +
            "ff-latn-lr  0 c1 4096  \n" +
            "ff-latn-mr  8 c1 4096  \n" +
            "ff-latn-ne  0 c1 4096  \n" +
            "ff-latn-ng  8 c1 4096  \n" +
            "ff-latn-sl  0 c1 4096  \n" +
            "ff-latn-sn FUL 8 s1 2151  =\n" +
            "fi FIN 22 s1 11 fi-FI fi-FI\n" +
            "fi-fi FIN 22 s1 1035  =\n" +
            "fil FPO 20 s1 100 fil-PH fil-PH\n" +
            "fil-ph FPO 20 s1 1124  =\n" +
            "fo FOS 23 s1 56 fo-FO fo-FO\n" +
            "fo-dk  0 s1 4096  en-US\n" +
            "fo-fo FOS 23 s1 1080  =\n" +
            "fr FRA 8 s1 12 fr-FR fr-FR\n" +
            "fr-029  8 s1 7180  fr-FR\n" +
            "fr-be FRB 8 s1 2060  =\n" +
            "fr-bf  8 s1 4096  en-US\n" +
            "fr-bi  8 s1 4096  en-US\n" +
            "fr-bj  8 s1 4096  en-US\n" +
            "fr-bl  8 s1 4096  en-US\n" +
            "fr-ca FRC 8 s1 3084  =\n" +
            "fr-cd FRD 8 s1 9228  en-US\n" +
            "fr-cf  8 s1 4096  en-US\n" +
            "fr-cg  8 s1 4096  en-US\n" +
            "fr-ch FRS 8 s1 4108  =\n" +
            "fr-ci FRI 8 s1 12300  en-US\n" +
            "fr-cm FRE 8 s1 11276  en-US\n" +
            "fr-dj  8 s1 4096  en-US\n" +
            "fr-dz  8 s1 4096  en-US\n" +
            "fr-fr FRA 8 s1 1036  =\n" +
            "fr-ga  8 s1 4096  en-US\n" +
            "fr-gf  8 s1 4096  en-US\n" +
            "fr-gn  8 s1 4096  en-US\n" +
            "fr-gp  8 s1 4096  en-US\n" +
            "fr-gq  8 s1 4096  en-US\n" +
            "fr-ht FRH 8 s1 15372  en-US\n" +
            "fr-km  8 s1 4096  en-US\n" +
            "fr-lu FRL 8 s1 5132  =\n" +
            "fr-ma FRO 8 s1 14348  en-US\n" +
            "fr-mc FRM 8 s1 6156  =\n" +
            "fr-mf  8 s1 4096  en-US\n" +
            "fr-mg  8 s1 4096  en-US\n" +
            "fr-ml FRF 8 s1 13324  en-US\n" +
            "fr-mq  8 s1 4096  en-US\n" +
            "fr-mr  8 s1 4096  en-US\n" +
            "fr-mu  8 s1 4096  en-US\n" +
            "fr-nc  8 s1 4096  en-US\n" +
            "fr-ne  8 s1 4096  en-US\n" +
            "fr-pf  8 s1 4096  en-US\n" +
            "fr-pm  8 s1 4096  en-US\n" +
            "fr-re FRR 8 s1 8204  en-US\n" +
            "fr-rw  8 s1 4096  en-US\n" +
            "fr-sc  8 s1 4096  en-US\n" +
            "fr-sn FRN 8 s1 10252  en-US\n" +
            "fr-sy  8 s1 4096  en-US\n" +
            "fr-td  8 s1 4096  en-US\n" +
            "fr-tg  8 s1 4096  en-US\n" +
            "fr-tn  8 s1 4096  en-US\n" +
            "fr-vu  8 s1 4096  en-US\n" +
            "fr-wf  8 s1 4096  en-US\n" +
            "fr-yt  8 s1 4096  en-US\n" +
            "fur  0 s1 4096 fur-IT en-US\n" +
            "fur-it  0 s1 4096  en-US\n" +
            "fy FYN 1 s1 98 fy-NL fy-NL\n" +
            "fy-nl FYN 1 s1 1122  =\n" +
            "ga IRE 1 s1 60 ga-IE ga-IE\n" +
            "ga-gb  0 c1 4096  \n" +
            "ga-ie IRE 1 s1 2108  =\n" +
            "gd GLA 13 s1 145 gd-GB gd-GB\n" +
            "gd-gb GLA 13 s1 1169  =\n" +
            "gl GLC 1 s1 86 gl-ES gl-ES\n" +
            "gl-es GLC 1 s1 1110  =\n" +
            "gn GRN 3 c1 116 gn-PY gn-PY\n" +
            "gn-py GRN 3 c1 1140  =\n" +
            "gsw  8 s1 132 gsw-CH en-US\n" +
            "gsw-ch  8 s1 4096  en-US\n" +
            "gsw-fr GSW 8 s1 1156  =\n" +
            "gsw-li  8 s1 4096  en-US\n" +
            "gu GUJ 0 c1 71 gu-IN en-US\n" +
            "gu-in GUJ 0 c1 1095  en-US\n" +
            "guz  0 s1 4096 guz-KE en-US\n" +
            "guz-ke  0 s1 4096  en-US\n" +
            "gv  0 s1 4096 gv-IM en-US\n" +
            "gv-im  0 s1 4096  en-US\n" +
            "ha HAU 18 s1 104 ha-Latn-NG ha-Latn-NG\n" +
            "ha-gh  20 c1 4096  \n" +
            "ha-latn HAU 18 s1 31848 ha-Latn-NG ha-Latn-NG\n" +
            "ha-latn-gh  20 s1 4096  en-US\n" +
            "ha-latn-ne  20 s1 4096  en-US\n" +
            "ha-latn-ng HAU 18 s1 1128  =\n" +
            "ha-ne  20 c1 4096  \n" +
            "ha-ng  18 c1 4096  \n" +
            "haw HAW 18 s1 117 haw-US haw-US\n" +
            "haw-us HAW 18 s1 1141  =\n" +
            "he HEB 24 c1 13 he-IL en-US\n" +
            "he-il HEB 24 c1 1037  en-US\n" +
            "hi HIN 0 c1 57 hi-IN en-US\n" +
            "hi-in HIN 0 c1 1081  en-US\n" +
            "hi-latn  0 c1 4096  \n" +
            "hi-latn-in  0 c1 4096  \n" +
            "hr HRV 25 s1 26 hr-HR hr-HR\n" +
            "hr-ba HRB 9 s1 4122  =\n" +
            "hr-hr HRV 25 s1 1050  =\n" +
            "hsb HSB 16 s1 46 hsb-DE hsb-DE\n" +
            "hsb-de HSB 16 s1 1070  =\n" +
            "hu HUN 12 s1 14 hu-HU hu-HU\n" +
            "hu-hu HUN 12 s1 1038  =\n" +
            "hy HYE 0 c1 43 hy-AM hy-AM\n" +
            "hy-am HYE 0 c1 1067  =\n" +
            "ia  0 s1 4096 ia-FR en-US\n" +
            "ia-001  0 s1 4096  en-US\n" +
            "ibb  1 s1 105 ibb-NG en-US\n" +
            "ibb-ng  1 s1 1129  en-US\n" +
            "id IND 1 s1 33 id-ID id-ID\n" +
            "id-id IND 1 s1 1057  =\n" +
            "ig IBO 18 s1 112 ig-NG ig-NG\n" +
            "ig-ng IBO 18 s1 1136  =\n" +
            "ii III 0 s1 120 ii-CN en-US\n" +
            "ii-cn III 0 s1 1144  en-US\n" +
            "is ISL 26 s1 15 is-IS is-IS\n" +
            "is-is ISL 26 s1 1039  =\n" +
            "it ITA 27 s1 16 it-IT it-IT\n" +
            "it-ch ITS 1 s1 2064  =\n" +
            "it-it ITA 27 s1 1040  =\n" +
            "it-sm  27 s1 4096  en-US\n" +
            "it-va  0 c1 4096  \n" +
            "iu IUK 18 c1 93 iu-Latn-CA iu-Latn-CA\n" +
            "iu-ca  18 c1 4096  \n" +
            "iu-cans IUS 0 c1 30813 iu-Cans-CA en-US\n" +
            "iu-cans-ca IUS 0 c1 1117  en-US\n" +
            "iu-latn IUK 18 c1 31837 iu-Latn-CA iu-Latn-CA\n" +
            "iu-latn-ca IUK 18 c1 2141  =\n" +
            "ja JPN 28 c1 17 ja-JP ja-JP\n" +
            "ja-jp JPN 28 c1 1041  =\n" +
            "jgo  0 s1 4096 jgo-CM en-US\n" +
            "jgo-cm  0 s1 4096  en-US\n" +
            "jmc  0 s1 4096 jmc-TZ en-US\n" +
            "jmc-tz  0 s1 4096  en-US\n" +
            "jv JAV 1 s1 4096 jv-Latn-ID jv-Latn-ID\n" +
            "jv-id  1 c1 4096  \n" +
            "jv-java  1 s1 4096 jv-Java-ID jv-Latn-ID\n" +
            "jv-java-id  1 s1 4096  jv-Latn-ID\n" +
            "jv-latn JAV 1 s1 4096 jv-Latn-ID jv-Latn-ID\n" +
            "jv-latn-id JAV 1 s1 4096  =\n" +
            "ka KAT 0 s1 55 ka-GE ka-GE\n" +
            "ka-ge KAT 0 s1 1079  =\n" +
            "kab  0 s1 4096 kab-DZ en-US\n" +
            "kab-dz  0 s1 4096  en-US\n" +
            "kam  0 s1 4096 kam-KE en-US\n" +
            "kam-ke  0 s1 4096  en-US\n" +
            "kde  0 s1 4096 kde-TZ en-US\n" +
            "kde-tz  0 s1 4096  en-US\n" +
            "kea  0 s1 4096 kea-CV en-US\n" +
            "kea-cv  0 s1 4096  en-US\n" +
            "kgp  0 c1 4096  \n" +
            "kgp-br  0 c1 4096  \n" +
            "kgp-latn  0 c1 4096  \n" +
            "kgp-latn-br  0 c1 4096  \n" +
            "khq  0 s1 4096 khq-ML en-US\n" +
            "khq-ml  0 s1 4096  en-US\n" +
            "ki  0 s1 4096 ki-KE en-US\n" +
            "ki-ke  0 s1 4096  en-US\n" +
            "kk KKZ 0 s1 63 kk-KZ kk-KZ\n" +
            "kk-kz KKZ 0 s1 1087  =\n" +
            "kkj  0 s1 4096 kkj-CM en-US\n" +
            "kkj-cm  0 s1 4096  en-US\n" +
            "kl KAL 14 s1 111 kl-GL kl-GL\n" +
            "kl-gl KAL 14 s1 1135  =\n" +
            "kln  0 s1 4096 kln-KE en-US\n" +
            "kln-ke  0 s1 4096  en-US\n" +
            "km KHM 0 c2 83 km-KH en-US\n" +
            "km-kh KHM 0 c2 1107  en-US\n" +
            "kn KDI 0 c1 75 kn-IN en-US\n" +
            "kn-in KDI 0 c1 1099  en-US\n" +
            "ko KOR 29 c1 18 ko-KR ko-KR\n" +
            "ko-kp  0 s1 4096  en-US\n" +
            "ko-kr KOR 29 c1 1042  =\n" +
            "kok KNK 0 c1 87 kok-IN en-US\n" +
            "kok-in KNK 0 c1 1111  en-US\n" +
            "kr  1 s1 113 kr-NG en-US\n" +
            "kr-latn  1 c1 4096  \n" +
            "kr-latn-ng  1 c1 4096  \n" +
            "ks  0 s2 96 ks-Arab-IN en-US\n" +
            "ks-arab  0 s2 1120 ks-Arab-IN en-US\n" +
            "ks-arab-in  0 s2 4096  en-US\n" +
            "ks-deva  0 c1 4096 ks-Deva-IN en-IN\n" +
            "ks-deva-in  0 c1 2144  en-IN\n" +
            "ksb  0 s1 4096 ksb-TZ en-US\n" +
            "ksb-tz  0 s1 4096  en-US\n" +
            "ksf  0 s1 4096 ksf-CM en-US\n" +
            "ksf-cm  0 s1 4096  en-US\n" +
            "ksh  0 s1 4096 ksh-DE en-US\n" +
            "ksh-de  0 s1 4096  en-US\n" +
            "ku KUR 2 b0 146 ku-Arab-IQ en-US\n" +
            "ku-arab KUR 2 b0 31890 ku-Arab-IQ en-US\n" +
            "ku-arab-iq KUR 2 b0 1170  en-US\n" +
            "ku-arab-ir  0 s0 4096  en-US\n" +
            "kw  0 s1 4096 kw-GB en-US\n" +
            "kw-gb  0 s1 4096  en-US\n" +
            "ky KYR 5 s1 64 ky-KG ky-KG\n" +
            "ky-kg KYR 5 s1 1088  =\n" +
            "la  18 c1 118 la-001 en-US\n" +
            "la-va  18 c1 4096  \n" +
            "lag  0 s1 4096 lag-TZ en-US\n" +
            "lag-tz  0 s1 4096  en-US\n" +
            "lb LBX 8 s1 110 lb-LU lb-LU\n" +
            "lb-lu LBX 8 s1 1134  =\n" +
            "lg  0 s1 4096 lg-UG en-US\n" +
            "lg-ug  0 s1 4096  en-US\n" +
            "lkt  0 s1 4096 lkt-US en-US\n" +
            "lkt-us  0 s1 4096  en-US\n" +
            "ln  0 s1 4096 ln-CD en-US\n" +
            "ln-ao  0 s1 4096  en-US\n" +
            "ln-cd  0 s1 4096  en-US\n" +
            "ln-cf  0 s1 4096  en-US\n" +
            "ln-cg  0 s1 4096  en-US\n" +
            "lo LAO 0 s1 84 lo-LA en-US\n" +
            "lo-la LAO 0 s1 1108  en-US\n" +
            "lrc  0 s2 4096 lrc-IR en-US\n" +
            "lrc-iq  0 s2 4096  en-US\n" +
            "lrc-ir  0 s2 4096  en-US\n" +
            "lt LTH 21 s1 39 lt-LT lt-LT\n" +
            "lt-lt LTH 21 s1 1063  =\n" +
            "lu  0 s1 4096 lu-CD en-US\n" +
            "lu-cd  0 s1 4096  en-US\n" +
            "luo  0 s1 4096 luo-KE en-US\n" +
            "luo-ke  0 s1 4096  en-US\n" +
            "luy  0 s1 4096 luy-KE en-US\n" +
            "luy-ke  0 s1 4096  en-US\n" +
            "lv LVI 21 s1 38 lv-LV lv-LV\n" +
            "lv-lv LVI 21 s1 1062  =\n" +
            "mai  0 c1 4096  \n" +
            "mai-in  0 c1 4096  \n" +
            "mas  0 s1 4096 mas-KE en-US\n" +
            "mas-ke  0 s1 4096  en-US\n" +
            "mas-tz  0 s1 4096  en-US\n" +
            "mer  0 s1 4096 mer-KE en-US\n" +
            "mer-ke  0 s1 4096  en-US\n" +
            "mfe  0 s1 4096 mfe-MU en-US\n" +
            "mfe-mu  0 s1 4096  en-US\n" +
            "mg MLG 0 s1 4096 mg-MG en-US\n" +
            "mg-mg MLG 0 s1 4096  en-US\n" +
            "mgh  0 s1 4096 mgh-MZ en-US\n" +
            "mgh-mz  0 s1 4096  en-US\n" +
            "mgo  0 s1 4096 mgo-CM en-US\n" +
            "mgo-cm  0 s1 4096  en-US\n" +
            "mi MRI 0 c1 129 mi-NZ mi-NZ\n" +
            "mi-nz MRI 0 c1 1153  =\n" +
            "mk MKI 6 s1 47 mk-MK mk-MK\n" +
            "mk-mk MKI 6 s1 1071  =\n" +
            "ml MYM 0 s1 76 ml-IN en-US\n" +
            "ml-in MYM 0 s1 1100  en-US\n" +
            "mn MON 5 s1 80 mn-MN mn-MN\n" +
            "mn-cyrl MNN 5 s1 30800 mn-MN mn-MN\n" +
            "mn-mn MNN 5 s1 1104  =\n" +
            "mn-mong MNG 0 c1 31824 mn-Mong-CN mn-Mong-CN\n" +
            "mn-mong-cn MNG 0 c1 2128  =\n" +
            "mn-mong-mn MNM 0 c1 3152  =\n" +
            "mni  0 c1 88 mni-IN en-IN\n" +
            "mni-beng  0 c1 4096  \n" +
            "mni-beng-in  0 c1 4096  \n" +
            "mni-in  0 c1 1112  en-IN\n" +
            "moh MWK 19 c1 124 moh-CA en-US\n" +
            "moh-ca MWK 19 c1 1148  en-US\n" +
            "mr MAR 0 c1 78 mr-IN en-US\n" +
            "mr-in MAR 0 c1 1102  en-US\n" +
            "ms MSL 1 s1 62 ms-MY ms-MY\n" +
            "ms-bn MSB 1 s1 2110  =\n" +
            "ms-id  0 c1 4096  \n" +
            "ms-my MSL 1 s1 1086  =\n" +
            "ms-sg  1 s1 4096  en-US\n" +
            "mt MLT 0 s1 58 mt-MT mt-MT\n" +
            "mt-mt MLT 0 s1 1082  =\n" +
            "mua  0 s1 4096 mua-CM en-US\n" +
            "mua-cm  0 s1 4096  en-US\n" +
            "my MYA 0 s2 85 my-MM en-US\n" +
            "my-mm MYA 0 s2 1109  en-US\n" +
            "mzn  0 s2 4096 mzn-IR en-US\n" +
            "mzn-ir  0 s2 4096  en-US\n" +
            "naq  0 s1 4096 naq-NA en-US\n" +
            "naq-na  0 s1 4096  en-US\n" +
            "nb NOR 14 s1 31764 nb-NO nb-NO\n" +
            "nb-no NOR 14 s1 1044  =\n" +
            "nb-sj  14 s1 4096  en-US\n" +
            "nd  0 s1 4096 nd-ZW en-US\n" +
            "nd-zw  0 s1 4096  en-US\n" +
            "nds  0 s1 4096 nds-DE en-US\n" +
            "nds-de  0 s1 4096  en-US\n" +
            "nds-nl  0 s1 4096  en-US\n" +
            "ne NEP 0 c1 97 ne-NP en-US\n" +
            "ne-in NEI 0 s2 2145  en-US\n" +
            "ne-np NEP 0 c1 1121  en-US\n" +
            "nl NLD 1 s1 19 nl-NL nl-NL\n" +
            "nl-aw  1 s1 4096  en-US\n" +
            "nl-be NLB 1 s1 2067  =\n" +
            "nl-bq  1 s1 4096  en-US\n" +
            "nl-cw  1 s1 4096  en-US\n" +
            "nl-nl NLD 1 s1 1043  =\n" +
            "nl-sr  1 s1 4096  en-US\n" +
            "nl-sx  1 s1 4096  en-US\n" +
            "nmg  0 s1 4096 nmg-CM en-US\n" +
            "nmg-cm  0 s1 4096  en-US\n" +
            "nn NON 14 s1 30740 nn-NO nn-NO\n" +
            "nn-no NON 14 s1 2068  =\n" +
            "nnh  0 s1 4096 nnh-CM en-US\n" +
            "nnh-cm  0 s1 4096  en-US\n" +
            "no NOR 14 s1 20 nb-NO nb-NO\n" +
            "nqo NQO 0 a2 4096 nqo-GN en-US\n" +
            "nqo-gn NQO 0 a2 4096  en-US\n" +
            "nr  0 s1 4096 nr-ZA en-US\n" +
            "nr-za  0 s1 4096  en-US\n" +
            "nso NSO 1 s1 108 nso-ZA nso-ZA\n" +
            "nso-za NSO 1 s1 1132  =\n" +
            "nus  0 s1 4096 nus-SS en-US\n" +
            "nus-ss  0 s1 4096  en-US\n" +
            "nyn  0 s1 4096 nyn-UG en-US\n" +
            "nyn-ug  0 s1 4096  en-US\n" +
            "oc OCI 8 s1 130 oc-FR oc-FR\n" +
            "oc-es  0 c1 4096  \n" +
            "oc-fr OCI 8 s1 1154  =\n" +
            "om ORM 0 s1 114 om-ET en-US\n" +
            "om-et ORM 0 s1 1138  en-US\n" +
            "om-ke  0 s1 4096  en-US\n" +
            "or ORI 0 c1 72 or-IN en-US\n" +
            "or-in ORI 0 c1 1096  en-US\n" +
            "os  0 s1 4096 os-GE en-US\n" +
            "os-ge  0 s1 4096  en-US\n" +
            "os-ru  0 s1 4096  en-US\n" +
            "pa PAN 0 c1 70 pa-IN en-US\n" +
            "pa-arab PAP 2 s2 31814 pa-Arab-PK en-US\n" +
            "pa-arab-pk PAP 2 s2 2118  en-US\n" +
            "pa-guru  0 c1 4096  \n" +
            "pa-guru-in  0 c1 4096  \n" +
            "pa-in PAN 0 c1 1094  en-US\n" +
            "pap  1 c1 121 pap-029 en-029\n" +
            "pap-029  1 c1 1145  en-029\n" +
            "pcm  0 c1 4096  \n" +
            "pcm-latn  0 c1 4096  \n" +
            "pcm-latn-ng  0 c1 4096  \n" +
            "pcm-ng  0 c1 4096  \n" +
            "pl PLK 30 s1 21 pl-PL pl-PL\n" +
            "pl-pl PLK 30 s1 1045  =\n" +
            "prg  0 s1 4096 prg-001 en-US\n" +
            "prg-001  0 s1 4096  en-US\n" +
            "ps PAS 0 s2 99 ps-AF en-US\n" +
            "ps-af PAS 0 s2 1123  en-US\n" +
            "ps-pk  0 c1 4096  \n" +
            "pt PTB 1 s1 22 pt-BR pt-BR\n" +
            "pt-ao PTA 1 s1 4096  en-US\n" +
            "pt-br PTB 1 s1 1046  =\n" +
            "pt-ch  0 s1 4096  en-US\n" +
            "pt-cv  1 s1 4096  en-US\n" +
            "pt-gq  0 s1 4096  en-US\n" +
            "pt-gw  1 s1 4096  en-US\n" +
            "pt-lu  0 s1 4096  en-US\n" +
            "pt-mo  1 s1 4096  en-US\n" +
            "pt-mz  1 s1 4096  en-US\n" +
            "pt-pt PTG 1 s1 2070  =\n" +
            "pt-st  1 s1 4096  en-US\n" +
            "pt-tl  1 s1 4096  en-US\n" +
            "qu  3 c1 4096  \n" +
            "qu-bo  3 c1 4096  \n" +
            "qu-ec  3 c1 4096  \n" +
            "qu-pe  3 c1 4096  \n" +
            "quc QUC 3 c1 134 quc-Latn-GT quc-Latn-GT\n" +
            "quc-gt  3 c1 4096  \n" +
            "quc-latn QUT 3 c1 31878 quc-Latn-GT quc-Latn-GT\n" +
            "quc-latn-gt QUT 3 c1 1158  =\n" +
            "quz QUB 3 c1 107 quz-BO quz-BO\n" +
            "quz-bo QUB 3 c1 1131  =\n" +
            "quz-ec QUE 3 c1 2155  =\n" +
            "quz-pe QUP 3 c1 3179  =\n" +
            "raj  0 c1 4096  \n" +
            "raj-deva  0 c1 4096  \n" +
            "raj-deva-in  0 c1 4096  \n" +
            "raj-in  0 c1 4096  \n" +
            "rm RMC 15 s1 23 rm-CH rm-CH\n" +
            "rm-ch RMC 15 s1 1047  =\n" +
            "rn  0 s1 4096 rn-BI en-US\n" +
            "rn-bi  0 s1 4096  en-US\n" +
            "ro ROM 30 s1 24 ro-RO ro-RO\n" +
            "ro-md ROD 31 s1 2072  en-US\n" +
            "ro-ro ROM 30 s1 1048  =\n" +
            "rof  0 s1 4096 rof-TZ en-US\n" +
            "rof-tz  0 s1 4096  en-US\n" +
            "ru RUS 5 s1 25 ru-RU ru-RU\n" +
            "ru-by  32 s1 4096  en-US\n" +
            "ru-kg  32 s1 4096  en-US\n" +
            "ru-kz  32 s1 4096  en-US\n" +
            "ru-md RUM 32 s1 2073  en-US\n" +
            "ru-ru RUS 5 s1 1049  =\n" +
            "ru-ua  32 s1 4096  en-US\n" +
            "rw KIN 18 s1 135 rw-RW rw-RW\n" +
            "rw-rw KIN 18 s1 1159  =\n" +
            "rwk  0 s1 4096 rwk-TZ en-US\n" +
            "rwk-tz  0 s1 4096  en-US\n" +
            "sa SAN 0 c1 79 sa-IN en-US\n" +
            "sa-in SAN 0 c1 1103  en-US\n" +
            "sah SAH 5 s1 133 sah-RU sah-RU\n" +
            "sah-ru SAH 5 s1 1157  =\n" +
            "saq  0 s1 4096 saq-KE en-US\n" +
            "saq-ke  0 s1 4096  en-US\n" +
            "sat  0 c1 4096  \n" +
            "sat-olck  0 c1 4096  \n" +
            "sat-olck-in  0 c1 4096  \n" +
            "sbp  0 s1 4096 sbp-TZ en-US\n" +
            "sbp-tz  0 s1 4096  en-US\n" +
            "sc  0 c1 4096  \n" +
            "sc-it  0 c1 4096  \n" +
            "sc-latn  0 c1 4096  \n" +
            "sc-latn-it  0 c1 4096  \n" +
            "sd SIP 2 s2 89 sd-Arab-PK en-US\n" +
            "sd-arab SIP 2 s2 31833 sd-Arab-PK en-US\n" +
            "sd-arab-pk SIP 2 s2 2137  en-US\n" +
            "sd-deva  0 c1 4096 sd-Deva-IN en-IN\n" +
            "sd-deva-in  0 c1 1113  en-IN\n" +
            "se SME 14 s1 59 se-NO se-NO\n" +
            "se-fi SMG 22 s1 3131  =\n" +
            "se-no SME 14 s1 1083  =\n" +
            "se-se SMF 22 s1 2107  =\n" +
            "seh  0 s1 4096 seh-MZ en-US\n" +
            "seh-mz  0 s1 4096  en-US\n" +
            "ses  0 s1 4096 ses-ML en-US\n" +
            "ses-ml  0 s1 4096  en-US\n" +
            "sg  0 s1 4096 sg-CF en-US\n" +
            "sg-cf  0 s1 4096  en-US\n" +
            "shi  0 s1 4096 shi-Tfng-MA en-US\n" +
            "shi-latn  0 s1 4096 shi-Latn-MA en-US\n" +
            "shi-latn-ma  0 s1 4096  en-US\n" +
            "shi-tfng  0 s1 4096 shi-Tfng-MA en-US\n" +
            "shi-tfng-ma  0 s1 4096  en-US\n" +
            "si SIN 0 s1 91 si-LK en-US\n" +
            "si-lk SIN 0 s1 1115  en-US\n" +
            "sk SKY 30 s1 27 sk-SK sk-SK\n" +
            "sk-sk SKY 30 s1 1051  =\n" +
            "sl SLV 30 s1 36 sl-SI sl-SI\n" +
            "sl-si SLV 30 s1 1060  =\n" +
            "sma SMB 22 s1 30779 sma-SE sma-SE\n" +
            "sma-no SMA 14 s1 6203  =\n" +
            "sma-se SMB 22 s1 7227  =\n" +
            "smj SMK 22 s1 31803 smj-SE smj-SE\n" +
            "smj-no SMJ 14 s1 4155  =\n" +
            "smj-se SMK 22 s1 5179  =\n" +
            "smn SMN 22 s1 28731 smn-FI smn-FI\n" +
            "smn-fi SMN 22 s1 9275  =\n" +
            "sms SMS 22 s1 29755 sms-FI sms-FI\n" +
            "sms-fi SMS 22 s1 8251  =\n" +
            "sn SNA 0 s1 4096 sn-Latn-ZW en-US\n" +
            "sn-latn SNA 0 s1 4096 sn-Latn-ZW en-US\n" +
            "sn-latn-zw SNA 0 s1 4096  en-US\n" +
            "sn-zw  0 c1 4096  \n" +
            "so SOM 0 s1 119 so-SO en-US\n" +
            "so-dj  0 s1 4096  en-US\n" +
            "so-et  0 s1 4096  en-US\n" +
            "so-ke  0 s1 4096  en-US\n" +
            "so-so SOM 0 s1 1143  en-US\n" +
            "sq SQI 30 s1 28 sq-AL sq-AL\n" +
            "sq-al SQI 30 s1 1052  =\n" +
            "sq-mk  30 s1 4096  en-US\n" +
            "sq-xk  30 s1 4096  en-US\n" +
            "sr SRB 12 s1 31770 sr-Latn-RS sr-Latn-RS\n" +
            "sr-cyrl SRO 33 s1 27674 sr-Cyrl-RS sr-Cyrl-RS\n" +
            "sr-cyrl-ba SRN 33 s1 7194  =\n" +
            "sr-cyrl-me SRQ 33 s1 12314  =\n" +
            "sr-cyrl-rs SRO 33 s1 10266  =\n" +
            "sr-cyrl-xk  33 s1 4096  en-US\n" +
            "sr-latn SRM 12 s1 28698 sr-Latn-RS sr-Latn-RS\n" +
            "sr-latn-ba SRS 9 s1 6170  =\n" +
            "sr-latn-me SRP 12 s1 11290  =\n" +
            "sr-latn-rs SRM 12 s1 9242  =\n" +
            "sr-latn-xk  12 s1 4096  en-US\n" +
            "ss  0 s1 4096 ss-ZA en-US\n" +
            "ss-sz  0 s1 4096  en-US\n" +
            "ss-za  0 s1 4096  en-US\n" +
            "ssy  0 s1 4096 ssy-ER en-US\n" +
            "ssy-er  0 s1 4096  en-US\n" +
            "st SOT 0 s1 48 st-ZA en-US\n" +
            "st-ls  0 s1 4096  en-US\n" +
            "st-za SOT 0 s1 1072  en-US\n" +
            "su  0 c1 4096  \n" +
            "su-latn  0 c1 4096  \n" +
            "su-latn-id  0 c1 4096  \n" +
            "sv SVE 22 s1 29 sv-SE sv-SE\n" +
            "sv-ax  22 s1 4096  en-US\n" +
            "sv-fi SVF 22 s1 2077  =\n" +
            "sv-se SVE 22 s1 1053  =\n" +
            "sw SWK 20 s1 65 sw-KE sw-KE\n" +
            "sw-cd  20 s1 4096  sw-KE\n" +
            "sw-ke SWK 20 s1 1089  =\n" +
            "sw-tz  20 s1 4096  en-US\n" +
            "sw-ug  20 s1 4096  en-US\n" +
            "syr SYR 0 c1 90 syr-SY en-US\n" +
            "syr-sy SYR 0 c1 1114  en-US\n" +
            "ta TAI 0 c1 73 ta-IN en-US\n" +
            "ta-in TAI 0 c1 1097  en-US\n" +
            "ta-lk TAM 0 s1 2121  en-US\n" +
            "ta-my  0 s1 4096  en-US\n" +
            "ta-sg  0 s1 4096  en-US\n" +
            "te TEL 0 s1 74 te-IN en-US\n" +
            "te-in TEL 0 s1 1098  en-US\n" +
            "teo  0 s1 4096 teo-UG en-US\n" +
            "teo-ke  0 s1 4096  en-US\n" +
            "teo-ug  0 s1 4096  en-US\n" +
            "tg TAJ 5 s1 40 tg-Cyrl-TJ tg-Cyrl-TJ\n" +
            "tg-cyrl TAJ 5 s1 31784 tg-Cyrl-TJ tg-Cyrl-TJ\n" +
            "tg-cyrl-tj TAJ 5 s1 1064  =\n" +
            "tg-tj  5 c1 4096  \n" +
            "th THA 34 c1 30 th-TH en-US\n" +
            "th-th THA 34 c1 1054  en-US\n" +
            "ti TIR 0 s1 115 ti-ER en-US\n" +
            "ti-er TIR 0 s1 2163  en-US\n" +
            "ti-et TIE 0 s1 1139  en-US\n" +
            "tig  0 s1 4096 tig-ER en-US\n" +
            "tig-er  0 s1 4096  en-US\n" +
            "tk TUK 30 s1 66 tk-TM tk-TM\n" +
            "tk-tm TUK 30 s1 1090  =\n" +
            "tn TSN 1 s1 50 tn-ZA tn-ZA\n" +
            "tn-bw TSB 1 s1 2098  =\n" +
            "tn-za TSN 1 s1 1074  =\n" +
            "to  0 s1 4096 to-TO en-US\n" +
            "to-to  0 s1 4096  en-US\n" +
            "tr TRK 4 s1 31 tr-TR tr-TR\n" +
            "tr-cy  4 s1 4096  en-US\n" +
            "tr-tr TRK 4 s1 1055  =\n" +
            "ts TSO 0 s1 49 ts-ZA en-US\n" +
            "ts-za TSO 0 s1 1073  en-US\n" +
            "tt TTT 5 s1 68 tt-RU tt-RU\n" +
            "tt-ru TTT 5 s1 1092  =\n" +
            "twq  0 s1 4096 twq-NE en-US\n" +
            "twq-ne  0 s1 4096  en-US\n" +
            "tzm TZA 8 s1 95 tzm-Latn-DZ tzm-Latn-DZ\n" +
            "tzm-arab  2 s1 4096 tzm-Arab-MA en-US\n" +
            "tzm-arab-ma  2 s1 1119  en-US\n" +
            "tzm-dz  8 c1 4096  \n" +
            "tzm-latn TZA 8 s1 31839 tzm-Latn-DZ tzm-Latn-DZ\n" +
            "tzm-latn-dz TZA 8 s1 2143  =\n" +
            "tzm-latn-ma  0 s1 4096  en-US\n" +
            "tzm-ma  0 c1 4096  \n" +
            "tzm-tfng TZM 0 s1 30815 tzm-Tfng-MA fr-FR\n" +
            "tzm-tfng-ma TZM 0 s1 4191  fr-FR\n" +
            "ug UIG 2 c1 128 ug-CN en-US\n" +
            "ug-cn UIG 2 c1 1152  en-US\n" +
            "uk UKR 35 s1 34 uk-UA uk-UA\n" +
            "uk-ua UKR 35 s1 1058  =\n" +
            "ur URD 2 s1 32 ur-PK en-US\n" +
            "ur-in URI 36 s2 2080  en-US\n" +
            "ur-pk URD 2 s1 1056  en-US\n" +
            "uz UZB 37 s1 67 uz-Latn-UZ uz-Latn-UZ\n" +
            "uz-arab  0 s2 4096 uz-Arab-AF en-US\n" +
            "uz-arab-af  0 s2 4096  en-US\n" +
            "uz-cyrl UZC 5 s1 30787 uz-Cyrl-UZ uz-Cyrl-UZ\n" +
            "uz-cyrl-uz UZC 5 s1 2115  =\n" +
            "uz-latn UZB 37 s1 31811 uz-Latn-UZ uz-Latn-UZ\n" +
            "uz-latn-uz UZB 37 s1 1091  =\n" +
            "vai  0 s1 4096 vai-Vaii-LR en-US\n" +
            "vai-latn  0 s1 4096 vai-Latn-LR en-US\n" +
            "vai-latn-lr  0 s1 4096  en-US\n" +
            "vai-vaii  0 s1 4096 vai-Vaii-LR en-US\n" +
            "vai-vaii-lr  0 s1 4096  en-US\n" +
            "ve  0 s1 51 ve-ZA en-US\n" +
            "ve-za  0 s1 1075  en-US\n" +
            "vi VIT 38 c1 42 vi-VN en-US\n" +
            "vi-vn VIT 38 c1 1066  en-US\n" +
            "vo  0 s1 4096 vo-001 en-US\n" +
            "vo-001  0 s1 4096  en-US\n" +
            "vun  0 s1 4096 vun-TZ en-US\n" +
            "vun-tz  0 s1 4096  en-US\n" +
            "wae  0 s1 4096 wae-CH en-US\n" +
            "wae-ch  0 s1 4096  en-US\n" +
            "wal  0 s1 4096 wal-ET en-US\n" +
            "wal-et  0 s1 4096  en-US\n" +
            "wo WOL 8 s1 136 wo-SN wo-SN\n" +
            "wo-sn WOL 8 s1 1160  =\n" +
            "xh XHO 1 s1 52 xh-ZA xh-ZA\n" +
            "xh-za XHO 1 s1 1076  =\n" +
            "xog  0 s1 4096 xog-UG en-US\n" +
            "xog-ug  0 s1 4096  en-US\n" +
            "yav  0 s1 4096 yav-CM en-US\n" +
            "yav-cm  0 s1 4096  en-US\n" +
            "yi  0 s1 61 yi-001 en-US\n" +
            "yi-001  0 s1 1085  en-US\n" +
            "yo YOR 18 s1 106 yo-NG yo-NG\n" +
            "yo-bj  20 s1 4096  en-US\n" +
            "yo-ng YOR 18 s1 1130  =\n" +
            "yrl  0 c1 4096  \n" +
            "yrl-br  0 c1 4096  \n" +
            "yrl-co  0 c1 4096  \n" +
            "yrl-latn  0 c1 4096  \n" +
            "yrl-latn-br  0 c1 4096  \n" +
            "yrl-latn-co  0 c1 4096  \n" +
            "yrl-latn-ve  0 c1 4096  \n" +
            "yrl-ve  0 c1 4096  \n" +
            "zgh ZHG 0 s1 4096 zgh-Tfng-MA fr-FR\n" +
            "zgh-ma  0 c1 4096  \n" +
            "zgh-tfng ZHG 0 s1 4096 zgh-Tfng-MA fr-FR\n" +
            "zgh-tfng-ma ZHG 0 s1 4096  fr-FR\n" +
            "zh CHS 39 c1 30724 zh-CN zh-CN\n" +
            "zh-chs CHS 39 c1 4  zh-CN\n" +
            "zh-cht ZHH 40 c1 31748  zh-HK\n" +
            "zh-cn CHS 39 c1 2052  =\n" +
            "zh-hans CHS 39 c1 4 zh-CN zh-CN\n" +
            "zh-hans-cn  39 c1 4096  \n" +
            "zh-hans-hk  39 s1 4096  en-US\n" +
            "zh-hans-mo  39 s1 4096  en-US\n" +
            "zh-hans-sg  39 c1 4096  \n" +
            "zh-hant ZHH 40 c1 31748 zh-HK zh-HK\n" +
            "zh-hant-hk  40 c1 4096  \n" +
            "zh-hant-mo  40 c1 4096  \n" +
            "zh-hant-tw  40 c1 4096  \n" +
            "zh-hk ZHH 40 c1 3076  =\n" +
            "zh-mo ZHM 40 c1 5124  =\n" +
            "zh-sg ZHI 39 c1 4100  =\n" +
            "zh-tw CHT 40 c1 1028  =\n" +
            "zu ZUL 1 s1 53 zu-ZA zu-ZA\n" +
            "zu-za ZUL 1 s1 1077  =\n";

        /// <summary>A culture's row by its name, ignoring ASCII case, as its fields; null where the table has none.</summary>
        static string[]? Row(string name)
        {
            string key = CultureData.Lower(name) + " ";
            int at = Rows.StartsWith(key, System.StringComparison.Ordinal) ? 0 : Rows.IndexOf("\n" + key, System.StringComparison.Ordinal);
            if (at < 0) return null;
            if (Rows[at] == '\n') at++;
            int end = Rows.IndexOf('\n', at);
            return Rows.Substring(at, end - at).Split(' ');
        }

        /// <summary>The Windows three-letter language name, null for a culture the table does not list ("ZZZ" then).</summary>
        internal static string? ThreeLetterWindowsLanguageName(string name)
        {
            var row = Row(name);
            return row == null || row[1].Length == 0 ? null : row[1];
        }

        /// <summary>A neutral culture's specific culture, null where the table has none (the invariant culture then).</summary>
        internal static string? SpecificCultureName(string name)
        {
            var row = Row(name);
            return row == null || row.Length < 6 || row[5].Length == 0 ? null : row[5];
        }

        /// <summary>
        /// A code page (0 ANSI, 1 OEM, 2 Mac, 3 EBCDIC): the culture's, else that of the name without its last part, and so
        /// on, else the invariant culture's, as .NET's table finds them.
        /// </summary>
        internal static int CodePage(string name, int which)
        {
            var row = Row(name);
            string current = name;
            while (row == null)
            {
                int dash = current.LastIndexOf('-');
                if (dash <= 0) break;
                current = current.Substring(0, dash);
                row = Row(current);
            }
            if (row == null) return which == 0 ? 1252 : which == 1 ? 437 : which == 2 ? 10000 : 37;
            if (s_pages == null)
            {
                var parts = PageText.Split(',');
                var pages = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++) pages[i] = int.Parse(parts[i], System.Globalization.NumberStyles.None);
                s_pages = pages;
            }
            return s_pages[int.Parse(row[2], System.Globalization.NumberStyles.None) * 4 + which];
        }

        /// <summary>The LCID, LOCALE_CUSTOM_UNSPECIFIED for a culture the table does not list.</summary>
        internal static int Lcid(string name)
        {
            var row = Row(name);
            return row == null ? CultureData.CustomUnspecified : int.Parse(row[4], System.Globalization.NumberStyles.None);
        }

        /// <summary>The culture the console falls back to (GetConsoleFallbackUICulture), null for a culture the table does not list.</summary>
        internal static string? ConsoleFallbackName(string name)
        {
            var row = Row(name);
            if (row == null || row.Length < 7) return null;
            return row[6] == "=" ? name : row[6];
        }

        /// <summary>The name of an LCID, as .NET's table maps LCIDs to names, the deprecated ids left out; null for none.</summary>
        internal static string? NameOfLcid(int lcid)
        {
            string key = " " + lcid.ToString() + " ";
            int at = 0;
            while (true)
            {
                int found = Rows.IndexOf(key, at, System.StringComparison.Ordinal);
                if (found < 0) return null;
                int start = Rows.LastIndexOf('\n', found) + 1;
                int end = Rows.IndexOf('\n', found);
                var row = Rows.Substring(start, end - start).Split(' ');
                if (row.Length > 4 && row[4] == lcid.ToString() && row[0] != "zh-chs" && row[0] != "zh-cht") return row[0];
                at = end;
            }
        }

        /// <summary>The list separator, "," for a culture the table does not list.</summary>
        internal static string ListSeparator(string name)
        {
            var row = Row(name);
            if (row == null) return ",";
            return row[3][0] switch { 's' => ";", 'a' => "،", 'b' => "؛", 'd' => ",,", _ => "," };
        }

        /// <summary>The digit substitution (.NET's DigitShapes), None for a culture the table does not list.</summary>
        internal static int DigitSubstitution(string name)
        {
            var row = Row(name);
            return row == null ? 1 : row[3][1] - '0';
        }
    }
}
