unit System.Character;

{ Delphi's System.Character, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth
  part): TUnicodeCategory, and TCharHelper with the categories, classifications, case mappings, numeric values and
  surrogates of characters, and the deprecated TCharacter and routines of their names. Characters are classified by the
  platform's Unicode tables, the ones the C# frontend's NativeCore searches (runtime\NativeCore\NativeCore\UnicodeData.cs,
  generated from the CLR's), copied below, so that a Pascal program classifies a character as a C# program does;
  tests\PascalSemantics checks that the copy is the same, and --update copies it again. Case is mapped one code point to
  one: a character by TCharHelper's ToUpper and ToLower as Windows' casing maps it, as dcc64 37.0's do, a code point by
  ToUpperCodePoint and ToLowerCodePoint as the invariant culture maps it.
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

type
  { Unicode's general categories, in Delphi's order (that of their two letters); scoped, as dcc64 37.0's are, a member
    named through its type (TUnicodeCategory.ucOtherSymbol), one named alone E2003 (TO-DO-PAS "Native Pascal:
    TUnicodeCategory's Members Named With Their Type, as dcc64"). }
{$SCOPEDENUMS ON}
  TUnicodeCategory = (ucControl, ucFormat, ucUnassigned, ucPrivateUse, ucSurrogate, ucLowercaseLetter, ucModifierLetter,
    ucOtherLetter, ucTitlecaseLetter, ucUppercaseLetter, ucCombiningMark, ucEnclosingMark, ucNonSpacingMark,
    ucDecimalNumber, ucLetterNumber, ucOtherNumber, ucConnectPunctuation, ucDashPunctuation, ucClosePunctuation,
    ucFinalPunctuation, ucInitialPunctuation, ucOtherPunctuation, ucOpenPunctuation, ucCurrencySymbol, ucModifierSymbol,
    ucMathSymbol, ucOtherSymbol, ucLineSeparator, ucParagraphSeparator, ucSpaceSeparator);
{$SCOPEDENUMS OFF}

  { Char's helper, as Delphi's TCharHelper: a character's category and what it is (IsLetter: a letter of any case;
    IsDigit: a decimal digit; IsNumber: any number; IsWhiteSpace: a separator, or #9 to #13 or #$85; IsDefined: of a
    category other than ucUnassigned); its case mapped; its numeric value (-1 for none); surrogates and the code points
    of their pairs. As dcc64 37.0's (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a String and a UCS4Char,
    and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"), the class functions take a code point, a UCS4Char (beyond
    $10FFFF unassigned), or a string's character at its Index from 0, EArgumentOutOfRangeException where the index is
    not the string's, and, but for the surrogates' own tests, where the character is a low surrogate or a high one
    without a low one after it; ToUpper and ToLower of a string map each character, a pair's code point too; a character
    itself is classified and mapped by the methods. }
  TCharHelper = record helper for Char
  public
    const
      MinHighSurrogate = #$D800;
      MaxHighSurrogate = #$DBFF;
      MinLowSurrogate = #$DC00;
      MaxLowSurrogate = #$DFFF;
      MinSurrogate = #$D800;
      MaxSurrogate = #$DFFF;
    class function ConvertFromUtf32(C: UCS4Char): string; static;
    class function ConvertToUtf32(const S: string; Index: Integer): UCS4Char; overload; static;
    class function ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char; overload; static;
    class function ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char; overload; static;
    class function GetNumericValue(const S: string; Index: Integer): Double; overload; static;
    class function GetNumericValue(C: UCS4Char): Double; overload; static;
    class function GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory; overload; static;
    class function GetUnicodeCategory(C: UCS4Char): TUnicodeCategory; overload; static;
    class function IsControl(const S: string; Index: Integer): Boolean; overload; static;
    class function IsControl(C: UCS4Char): Boolean; overload; static;
    class function IsDefined(const S: string; Index: Integer): Boolean; overload; static;
    class function IsDefined(C: UCS4Char): Boolean; overload; static;
    class function IsDigit(const S: string; Index: Integer): Boolean; overload; static;
    class function IsDigit(C: UCS4Char): Boolean; overload; static;
    class function IsHighSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsHighSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsInArray(const S: string; Index: Integer; const SomeChars: array of Char): Boolean; overload; static;
    class function IsLetter(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLetter(C: UCS4Char): Boolean; overload; static;
    class function IsLetterOrDigit(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLetterOrDigit(C: UCS4Char): Boolean; overload; static;
    class function IsLower(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLower(C: UCS4Char): Boolean; overload; static;
    class function IsLowSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLowSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsNumber(const S: string; Index: Integer): Boolean; overload; static;
    class function IsNumber(C: UCS4Char): Boolean; overload; static;
    class function IsPunctuation(const S: string; Index: Integer): Boolean; overload; static;
    class function IsPunctuation(C: UCS4Char): Boolean; overload; static;
    class function IsSeparator(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSeparator(C: UCS4Char): Boolean; overload; static;
    class function IsSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean; overload; static;
    class function IsSurrogatePair(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSymbol(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSymbol(C: UCS4Char): Boolean; overload; static;
    class function IsUpper(const S: string; Index: Integer): Boolean; overload; static;
    class function IsUpper(C: UCS4Char): Boolean; overload; static;
    class function IsWhiteSpace(const S: string; Index: Integer): Boolean; overload; static;
    class function IsWhiteSpace(C: UCS4Char): Boolean; overload; static;
    class function ToLower(const S: string): string; overload; static;
    class function ToLower(C: UCS4Char): UCS4Char; overload; static;
    class function ToUpper(const S: string): string; overload; static;
    class function ToUpper(C: UCS4Char): UCS4Char; overload; static;
    function GetNumericValue: Double; overload;
    function GetUnicodeCategory: TUnicodeCategory; overload;
    function IsControl: Boolean; overload;
    function IsDefined: Boolean; overload;
    function IsDigit: Boolean; overload;
    function IsHighSurrogate: Boolean; overload;
    function IsInArray(const SomeChars: array of Char): Boolean; overload;
    function IsLetter: Boolean; overload;
    function IsLetterOrDigit: Boolean; overload;
    function IsLower: Boolean; overload;
    function IsLowSurrogate: Boolean; overload;
    function IsNumber: Boolean; overload;
    function IsPunctuation: Boolean; overload;
    function IsSeparator: Boolean; overload;
    function IsSurrogate: Boolean; overload;
    function IsSymbol: Boolean; overload;
    function IsUpper: Boolean; overload;
    function IsWhiteSpace: Boolean; overload;
    function ToLower: Char; overload;
    function ToUpper: Char; overload;
    function ToUCS4Char: UCS4Char;
  end;

  { Delphi's deprecated TCharacter (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a String and a UCS4Char,
    and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"), a record of no fields whose class functions are TCharHelper's
    of a character, of a code point and of a string's character at its Index from 1 (ConvertToUtf32 of two arguments
    gives the one from 0 the Index before it, as dcc64 37.0's), and ToUpper and ToLower of a string. }
  TCharacter = record
  public
    const
      MinHighSurrogate = #$D800;
      MaxHighSurrogate = #$DBFF;
      MinLowSurrogate = #$DC00;
      MaxLowSurrogate = #$DFFF;
      MinSurrogate = #$D800;
      MaxSurrogate = #$DFFF;
    class function ConvertFromUtf32(C: UCS4Char): string; static;
    class function ConvertToUtf32(const S: string; Index: Integer): UCS4Char; overload; static;
    class function ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char; overload; static;
    class function ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char; overload; static;
    class function GetNumericValue(C: Char): Double; overload; static;
    class function GetNumericValue(const S: string; Index: Integer): Double; overload; static;
    class function GetNumericValue(C: UCS4Char): Double; overload; static;
    class function GetUnicodeCategory(C: Char): TUnicodeCategory; overload; static;
    class function GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory; overload; static;
    class function GetUnicodeCategory(C: UCS4Char): TUnicodeCategory; overload; static;
    class function IsControl(C: Char): Boolean; overload; static;
    class function IsControl(const S: string; Index: Integer): Boolean; overload; static;
    class function IsControl(C: UCS4Char): Boolean; overload; static;
    class function IsDefined(C: Char): Boolean; overload; static;
    class function IsDefined(const S: string; Index: Integer): Boolean; overload; static;
    class function IsDefined(C: UCS4Char): Boolean; overload; static;
    class function IsDigit(C: Char): Boolean; overload; static;
    class function IsDigit(const S: string; Index: Integer): Boolean; overload; static;
    class function IsDigit(C: UCS4Char): Boolean; overload; static;
    class function IsHighSurrogate(C: Char): Boolean; overload; static;
    class function IsHighSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsHighSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsLetter(C: Char): Boolean; overload; static;
    class function IsLetter(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLetter(C: UCS4Char): Boolean; overload; static;
    class function IsLetterOrDigit(C: Char): Boolean; overload; static;
    class function IsLetterOrDigit(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLetterOrDigit(C: UCS4Char): Boolean; overload; static;
    class function IsLower(C: Char): Boolean; overload; static;
    class function IsLower(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLower(C: UCS4Char): Boolean; overload; static;
    class function IsLowSurrogate(C: Char): Boolean; overload; static;
    class function IsLowSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsLowSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsNumber(C: Char): Boolean; overload; static;
    class function IsNumber(const S: string; Index: Integer): Boolean; overload; static;
    class function IsNumber(C: UCS4Char): Boolean; overload; static;
    class function IsPunctuation(C: Char): Boolean; overload; static;
    class function IsPunctuation(const S: string; Index: Integer): Boolean; overload; static;
    class function IsPunctuation(C: UCS4Char): Boolean; overload; static;
    class function IsSeparator(C: Char): Boolean; overload; static;
    class function IsSeparator(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSeparator(C: UCS4Char): Boolean; overload; static;
    class function IsSurrogate(C: Char): Boolean; overload; static;
    class function IsSurrogate(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSurrogate(C: UCS4Char): Boolean; overload; static;
    class function IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean; overload; static;
    class function IsSurrogatePair(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSymbol(C: Char): Boolean; overload; static;
    class function IsSymbol(const S: string; Index: Integer): Boolean; overload; static;
    class function IsSymbol(C: UCS4Char): Boolean; overload; static;
    class function IsUpper(C: Char): Boolean; overload; static;
    class function IsUpper(const S: string; Index: Integer): Boolean; overload; static;
    class function IsUpper(C: UCS4Char): Boolean; overload; static;
    class function IsWhiteSpace(C: Char): Boolean; overload; static;
    class function IsWhiteSpace(const S: string; Index: Integer): Boolean; overload; static;
    class function IsWhiteSpace(C: UCS4Char): Boolean; overload; static;
    class function ToLower(C: Char): Char; overload; static;
    class function ToLower(const S: string): string; overload; static;
    class function ToLower(C: UCS4Char): UCS4Char; overload; static;
    class function ToUpper(C: Char): Char; overload; static;
    class function ToUpper(const S: string): string; overload; static;
    class function ToUpper(C: UCS4Char): UCS4Char; overload; static;
  end deprecated 'Use TCharHelper';

{ The category of a code point (0 to $10FFFF), and its case mapped as the invariant culture maps it. }
function GetUnicodeCategoryOf(CodePoint: Integer): TUnicodeCategory;
function ToLowerCodePoint(CodePoint: Integer): Integer;
function ToUpperCodePoint(CodePoint: Integer): Integer;

{ Delphi's deprecated routines of TCharacter's names, of a character, of a string's character at its Index from 1 and
  of a code point, each as TCharacter's (ConvertToUtf32 of two arguments takes its Index from 1 too), as dcc64 37.0's
  (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a String and a UCS4Char, and Winapi.ShlObj's
  DEVICE_SCALE_FACTOR, as Delphi's"). }
function ConvertFromUtf32(C: UCS4Char): string; deprecated 'Use TCharHelper';
function ConvertToUtf32(const S: string; Index: Integer): UCS4Char; overload; deprecated 'Use TCharHelper';
function ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char; overload;
  deprecated 'Use TCharHelper';
function ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char; overload; deprecated 'Use TCharHelper';
function GetNumericValue(C: Char): Double; overload; deprecated 'Use TCharHelper';
function GetNumericValue(const S: string; Index: Integer): Double; overload; deprecated 'Use TCharHelper';
function GetNumericValue(C: UCS4Char): Double; overload; deprecated 'Use TCharHelper';
function GetUnicodeCategory(C: Char): TUnicodeCategory; overload; deprecated 'Use TCharHelper';
function GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory; overload; deprecated 'Use TCharHelper';
function GetUnicodeCategory(C: UCS4Char): TUnicodeCategory; overload; deprecated 'Use TCharHelper';
function IsControl(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsControl(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsControl(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsDefined(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsDefined(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsDefined(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsDigit(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsDigit(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsDigit(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsHighSurrogate(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsHighSurrogate(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsHighSurrogate(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetter(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetter(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetter(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetterOrDigit(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetterOrDigit(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsLetterOrDigit(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLower(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLower(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsLower(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLowSurrogate(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsLowSurrogate(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsLowSurrogate(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsNumber(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsNumber(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsNumber(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsPunctuation(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsPunctuation(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsPunctuation(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSeparator(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSeparator(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsSeparator(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSurrogate(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSurrogate(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsSurrogate(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSurrogatePair(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsSymbol(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsSymbol(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsSymbol(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsUpper(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsUpper(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsUpper(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsWhiteSpace(C: Char): Boolean; overload; deprecated 'Use TCharHelper';
function IsWhiteSpace(const S: string; Index: Integer): Boolean; overload; deprecated 'Use TCharHelper';
function IsWhiteSpace(C: UCS4Char): Boolean; overload; deprecated 'Use TCharHelper';
function ToLower(C: Char): Char; overload; deprecated 'Use TCharHelper';
function ToLower(const S: string): string; overload; deprecated 'Use TCharHelper';
function ToLower(C: UCS4Char): UCS4Char; overload; deprecated 'Use TCharHelper';
function ToUpper(C: Char): Char; overload; deprecated 'Use TCharHelper';
function ToUpper(const S: string): string; overload; deprecated 'Use TCharHelper';
function ToUpper(C: UCS4Char): UCS4Char; overload; deprecated 'Use TCharHelper';

implementation

uses
  System.SysUtils;

{ The tables, NativeCore's UnicodeData: copied by tests\PascalSemantics --update, which checks them; do not edit. }
const
  Categories =
    '0000000E0000200B000021180000241A00002518000028140000291500002A1800002B1900002C18' +
    '00002D1300002E180000300800003A1800003C1900003F180000410000005B1400005C1800005D15' +
    '00005E1B00005F120000601B0000610100007B1400007C1900007D1500007E1900007F0E0000A00B' +
    '0000A1180000A21A0000A61C0000A7180000A81B0000A91C0000AA040000AB160000AC190000AD0F' +
    '0000AE1C0000AF1B0000B01C0000B1190000B20A0000B41B0000B5010000B6180000B81B0000B90A' +
    '0000BA040000BB170000BC0A0000BF180000C0000000D7190000D8000000DF010000F7190000F801' +
    '00010000000101010001020000010301000104000001050100010600000107010001080000010901' +
    '00010A0000010B0100010C0000010D0100010E0000010F0100011000000111010001120000011301' +
    '00011400000115010001160000011701000118000001190100011A0000011B0100011C0000011D01' +
    '00011E0000011F010001200000012101000122000001230100012400000125010001260000012701' +
    '000128000001290100012A0000012B0100012C0000012D0100012E0000012F010001300000013101' +
    '0001320000013301000134000001350100013600000137010001390000013A0100013B0000013C01' +
    '00013D0000013E0100013F0000014001000141000001420100014300000144010001450000014601' +
    '000147000001480100014A0000014B0100014C0000014D0100014E0000014F010001500000015101' +
    '000152000001530100015400000155010001560000015701000158000001590100015A0000015B01' +
    '00015C0000015D0100015E0000015F01000160000001610100016200000163010001640000016501' +
    '0001660000016701000168000001690100016A0000016B0100016C0000016D0100016E0000016F01' +
    '00017000000171010001720000017301000174000001750100017600000177010001780000017A01' +
    '00017B0000017C0100017D0000017E01000181000001830100018400000185010001860000018801' +
    '0001890000018C0100018E00000192010001930000019501000196000001990100019C0000019E01' +
    '00019F000001A1010001A2000001A3010001A4000001A5010001A6000001A8010001A9000001AA01' +
    '0001AC000001AD010001AE000001B0010001B1000001B4010001B5000001B6010001B7000001B901' +
    '0001BB040001BC000001BD010001C0040001C4000001C5020001C6010001C7000001C8020001C901' +
    '0001CA000001CB020001CC010001CD000001CE010001CF000001D0010001D1000001D2010001D300' +
    '0001D4010001D5000001D6010001D7000001D8010001D9000001DA010001DB000001DC010001DE00' +
    '0001DF010001E0000001E1010001E2000001E3010001E4000001E5010001E6000001E7010001E800' +
    '0001E9010001EA000001EB010001EC000001ED010001EE000001EF010001F1000001F2020001F301' +
    '0001F4000001F5010001F6000001F9010001FA000001FB010001FC000001FD010001FE000001FF01' +
    '00020000000201010002020000020301000204000002050100020600000207010002080000020901' +
    '00020A0000020B0100020C0000020D0100020E0000020F0100021000000211010002120000021301' +
    '00021400000215010002160000021701000218000002190100021A0000021B0100021C0000021D01' +
    '00021E0000021F010002200000022101000222000002230100022400000225010002260000022701' +
    '000228000002290100022A0000022B0100022C0000022D0100022E0000022F010002300000023101' +
    '000232000002330100023A0000023C0100023D0000023F0100024100000242010002430000024701' +
    '000248000002490100024A0000024B0100024C0000024D0100024E0000024F010002940400029501' +
    '0002B0030002C21B0002C6030002D21B0002E0030002E51B0002EC030002ED1B0002EE030002EF1B' +
    '0003000500037000000371010003720000037301000374030003751B00037600000377010003781D' +
    '00037A0300037B0100037E1800037F000003801D0003841B00038600000387180003880000038B1D' +
    '00038C0000038D1D00038E0000039001000391000003A21D0003A3000003AC010003CF000003D001' +
    '0003D2000003D5010003D8000003D9010003DA000003DB010003DC000003DD010003DE000003DF01' +
    '0003E0000003E1010003E2000003E3010003E4000003E5010003E6000003E7010003E8000003E901' +
    '0003EA000003EB010003EC000003ED010003EE000003EF010003F4000003F5010003F6190003F700' +
    '0003F8010003F9000003FB010003FD00000430010004600000046101000462000004630100046400' +
    '000465010004660000046701000468000004690100046A0000046B0100046C0000046D0100046E00' +
    '00046F01000470000004710100047200000473010004740000047501000476000004770100047800' +
    '0004790100047A0000047B0100047C0000047D0100047E0000047F0100048000000481010004821C' +
    '000483050004880700048A0000048B0100048C0000048D0100048E0000048F010004900000049101' +
    '000492000004930100049400000495010004960000049701000498000004990100049A0000049B01' +
    '00049C0000049D0100049E0000049F010004A0000004A1010004A2000004A3010004A4000004A501' +
    '0004A6000004A7010004A8000004A9010004AA000004AB010004AC000004AD010004AE000004AF01' +
    '0004B0000004B1010004B2000004B3010004B4000004B5010004B6000004B7010004B8000004B901' +
    '0004BA000004BB010004BC000004BD010004BE000004BF010004C0000004C2010004C3000004C401' +
    '0004C5000004C6010004C7000004C8010004C9000004CA010004CB000004CC010004CD000004CE01' +
    '0004D0000004D1010004D2000004D3010004D4000004D5010004D6000004D7010004D8000004D901' +
    '0004DA000004DB010004DC000004DD010004DE000004DF010004E0000004E1010004E2000004E301' +
    '0004E4000004E5010004E6000004E7010004E8000004E9010004EA000004EB010004EC000004ED01' +
    '0004EE000004EF010004F0000004F1010004F2000004F3010004F4000004F5010004F6000004F701' +
    '0004F8000004F9010004FA000004FB010004FC000004FD010004FE000004FF010005000000050101' +
    '000502000005030100050400000505010005060000050701000508000005090100050A0000050B01' +
    '00050C0000050D0100050E0000050F01000510000005110100051200000513010005140000051501' +
    '0005160000051701000518000005190100051A0000051B0100051C0000051D0100051E0000051F01' +
    '00052000000521010005220000052301000524000005250100052600000527010005280000052901' +
    '00052A0000052B0100052C0000052D0100052E0000052F010005301D000531000005571D00055903' +
    '00055A18000560010005891800058A1300058B1D00058D1C00058F1A0005901D000591050005BE13' +
    '0005BF050005C0180005C1050005C3180005C4050005C6180005C7050005C81D0005D0040005EB1D' +
    '0005EF040005F3180005F51D0006000F000606190006091800060B1A00060C1800060E1C00061005' +
    '00061B1800061C0F00061D1800062004000640030006410400064B050006600800066A1800066E04' +
    '00067005000671040006D4180006D5040006D6050006DD0F0006DE1C0006DF050006E5030006E705' +
    '0006E91C0006EA050006EE040006F0080006FA040006FD1C0006FF040007001800070E1D00070F0F' +
    '0007100400071105000712040007300500074B1D00074D040007A6050007B1040007B21D0007C008' +
    '0007CA040007EB050007F4030007F61C0007F7180007FA030007FB1D0007FD050007FE1A00080004' +
    '0008160500081A0300081B050008240300082505000828030008290500082E1D0008301800083F1D' +
    '000840040008590500085C1D00085E1800085F1D0008600400086B1D000870040008881B00088904' +
    '00088F1D0008900F0008921D000897050008A0040008C9030008CA050008E20F0008E30500090306' +
    '0009040400093A0500093B0600093C0500093D0400093E06000941050009490600094D0500094E06' +
    '00095004000951050009580400096205000964180009660800097018000971030009720400098105' +
    '000982060009841D0009850400098D1D00098F040009911D000993040009A91D0009AA040009B11D' +
    '0009B2040009B31D0009B6040009BA1D0009BC050009BD040009BE060009C1050009C51D0009C706' +
    '0009C91D0009CB060009CD050009CE040009CF1D0009D7060009D81D0009DC040009DE1D0009DF04' +
    '0009E2050009E41D0009E6080009F0040009F21A0009F40A0009FA1C0009FB1A0009FC040009FD18' +
    '0009FE050009FF1D000A0105000A0306000A041D000A0504000A0B1D000A0F04000A111D000A1304' +
    '000A291D000A2A04000A311D000A3204000A341D000A3504000A371D000A3804000A3A1D000A3C05' +
    '000A3D1D000A3E06000A4105000A431D000A4705000A491D000A4B05000A4E1D000A5105000A521D' +
    '000A5904000A5D1D000A5E04000A5F1D000A6608000A7005000A7204000A7505000A7618000A771D' +
    '000A8105000A8306000A841D000A8504000A8E1D000A8F04000A921D000A9304000AA91D000AAA04' +
    '000AB11D000AB204000AB41D000AB504000ABA1D000ABC05000ABD04000ABE06000AC105000AC61D' +
    '000AC705000AC906000ACA1D000ACB06000ACD05000ACE1D000AD004000AD11D000AE004000AE205' +
    '000AE41D000AE608000AF018000AF11A000AF21D000AF904000AFA05000B001D000B0105000B0206' +
    '000B041D000B0504000B0D1D000B0F04000B111D000B1304000B291D000B2A04000B311D000B3204' +
    '000B341D000B3504000B3A1D000B3C05000B3D04000B3E06000B3F05000B4006000B4105000B451D' +
    '000B4706000B491D000B4B06000B4D05000B4E1D000B5505000B5706000B581D000B5C04000B5E1D' +
    '000B5F04000B6205000B641D000B6608000B701C000B7104000B720A000B781D000B8205000B8304' +
    '000B841D000B8504000B8B1D000B8E04000B911D000B9204000B961D000B9904000B9B1D000B9C04' +
    '000B9D1D000B9E04000BA01D000BA304000BA51D000BA804000BAB1D000BAE04000BBA1D000BBE06' +
    '000BC005000BC106000BC31D000BC606000BC91D000BCA06000BCD05000BCE1D000BD004000BD11D' +
    '000BD706000BD81D000BE608000BF00A000BF31C000BF91A000BFA1C000BFB1D000C0005000C0106' +
    '000C0405000C0504000C0D1D000C0E04000C111D000C1204000C291D000C2A04000C3A1D000C3C05' +
    '000C3D04000C3E05000C4106000C451D000C4605000C491D000C4A05000C4E1D000C5505000C571D' +
    '000C5804000C5B1D000C5D04000C5E1D000C6004000C6205000C641D000C6608000C701D000C7718' +
    '000C780A000C7F1C000C8004000C8105000C8206000C8418000C8504000C8D1D000C8E04000C911D' +
    '000C9204000CA91D000CAA04000CB41D000CB504000CBA1D000CBC05000CBD04000CBE06000CBF05' +
    '000CC006000CC51D000CC605000CC706000CC91D000CCA06000CCC05000CCE1D000CD506000CD71D' +
    '000CDD04000CDF1D000CE004000CE205000CE41D000CE608000CF01D000CF104000CF306000CF41D' +
    '000D0005000D0206000D0404000D0D1D000D0E04000D111D000D1204000D3B05000D3D04000D3E06' +
    '000D4105000D451D000D4606000D491D000D4A06000D4D05000D4E04000D4F1C000D501D000D5404' +
    '000D5706000D580A000D5F04000D6205000D641D000D6608000D700A000D791C000D7A04000D801D' +
    '000D8105000D8206000D841D000D8504000D971D000D9A04000DB21D000DB304000DBC1D000DBD04' +
    '000DBE1D000DC004000DC71D000DCA05000DCB1D000DCF06000DD205000DD51D000DD605000DD71D' +
    '000DD806000DE01D000DE608000DF01D000DF206000DF418000DF51D000E0104000E3105000E3204' +
    '000E3405000E3B1D000E3F1A000E4004000E4603000E4705000E4F18000E5008000E5A18000E5C1D' +
    '000E8104000E831D000E8404000E851D000E8604000E8B1D000E8C04000EA41D000EA504000EA61D' +
    '000EA704000EB105000EB204000EB405000EBD04000EBE1D000EC004000EC51D000EC603000EC71D' +
    '000EC805000ECF1D000ED008000EDA1D000EDC04000EE01D000F0004000F011C000F0418000F131C' +
    '000F1418000F151C000F1805000F1A1C000F2008000F2A0A000F341C000F3505000F361C000F3705' +
    '000F381C000F3905000F3A14000F3B15000F3C14000F3D15000F3E06000F4004000F481D000F4904' +
    '000F6D1D000F7105000F7F06000F8005000F8518000F8605000F8804000F8D05000F981D000F9905' +
    '000FBD1D000FBE1C000FC605000FC71C000FCD1D000FCE1C000FD018000FD51C000FD918000FDB1D' +
    '0010000400102B0600102D050010310600103205001038060010390500103B0600103D0500103F04' +
    '0010400800104A1800105004001056060010580500105A0400105E05001061040010620600106504' +
    '0010670600106E0400107105001075040010820500108306001085050010870600108D0500108E04' +
    '00108F060010900800109A0600109D0500109E1C0010A0000010C61D0010C7000010C81D0010CD00' +
    '0010CE1D0010D0010010FB180010FC030010FD01001100040012491D00124A0400124E1D00125004' +
    '0012571D001258040012591D00125A0400125E1D001260040012891D00128A0400128E1D00129004' +
    '0012B11D0012B2040012B61D0012B8040012BF1D0012C0040012C11D0012C2040012C61D0012C804' +
    '0012D71D0012D8040013111D001312040013161D0013180400135B1D00135D05001360180013690A' +
    '00137D1D001380040013901C00139A1D0013A0000013F61D0013F8010013FE1D0014001300140104' +
    '00166D1C00166E1800166F040016800B0016810400169B1400169C1500169D1D0016A0040016EB18' +
    '0016EE090016F1040016F91D0017000400171205001715060017161D00171F040017320500173406' +
    '001735180017371D00174004001752050017541D0017600400176D1D00176E040017711D00177205' +
    '0017741D001780040017B4050017B6060017B7050017BE060017C6050017C7060017C9050017D418' +
    '0017D7030017D8180017DB1A0017DC040017DD050017DE1D0017E0080017EA1D0017F00A0017FA1D' +
    '00180018001806130018071800180B0500180E0F00180F050018100800181A1D0018200400184303' +
    '001844040018791D0018800400188505001887040018A9050018AA040018AB1D0018B0040018F61D' +
    '0019000400191F1D0019200500192306001927050019290600192C1D001930060019320500193306' +
    '0019390500193C1D0019401C0019411D00194418001946080019500400196E1D001970040019751D' +
    '001980040019AC1D0019B0040019CA1D0019D0080019DA0A0019DB1D0019DE1C001A0004001A1705' +
    '001A1906001A1B05001A1C1D001A1E18001A2004001A5506001A5605001A5706001A5805001A5F1D' +
    '001A6005001A6106001A6205001A6306001A6505001A6D06001A7305001A7D1D001A7F05001A8008' +
    '001A8A1D001A9008001A9A1D001AA018001AA703001AA818001AAE1D001AB005001ABE07001ABF05' +
    '001ACF1D001B0005001B0406001B0504001B3405001B3506001B3605001B3B06001B3C05001B3D06' +
    '001B4205001B4306001B4504001B4D1D001B4E18001B5008001B5A18001B611C001B6B05001B741C' +
    '001B7D18001B8005001B8206001B8304001BA106001BA205001BA606001BA805001BAA06001BAB05' +
    '001BAE04001BB008001BBA04001BE605001BE706001BE805001BEA06001BED05001BEE06001BEF05' +
    '001BF206001BF41D001BFC18001C0004001C2406001C2C05001C3406001C3605001C381D001C3B18' +
    '001C4008001C4A1D001C4D04001C5008001C5A04001C7803001C7E18001C8001001C8900001C8A01' +
    '001C8B1D001C9000001CBB1D001CBD00001CC018001CC81D001CD005001CD318001CD405001CE106' +
    '001CE205001CE904001CED05001CEE04001CF405001CF504001CF706001CF805001CFA04001CFB1D' +
    '001D0001001D2C03001D6B01001D7803001D7901001D9B03001DC005001E0000001E0101001E0200' +
    '001E0301001E0400001E0501001E0600001E0701001E0800001E0901001E0A00001E0B01001E0C00' +
    '001E0D01001E0E00001E0F01001E1000001E1101001E1200001E1301001E1400001E1501001E1600' +
    '001E1701001E1800001E1901001E1A00001E1B01001E1C00001E1D01001E1E00001E1F01001E2000' +
    '001E2101001E2200001E2301001E2400001E2501001E2600001E2701001E2800001E2901001E2A00' +
    '001E2B01001E2C00001E2D01001E2E00001E2F01001E3000001E3101001E3200001E3301001E3400' +
    '001E3501001E3600001E3701001E3800001E3901001E3A00001E3B01001E3C00001E3D01001E3E00' +
    '001E3F01001E4000001E4101001E4200001E4301001E4400001E4501001E4600001E4701001E4800' +
    '001E4901001E4A00001E4B01001E4C00001E4D01001E4E00001E4F01001E5000001E5101001E5200' +
    '001E5301001E5400001E5501001E5600001E5701001E5800001E5901001E5A00001E5B01001E5C00' +
    '001E5D01001E5E00001E5F01001E6000001E6101001E6200001E6301001E6400001E6501001E6600' +
    '001E6701001E6800001E6901001E6A00001E6B01001E6C00001E6D01001E6E00001E6F01001E7000' +
    '001E7101001E7200001E7301001E7400001E7501001E7600001E7701001E7800001E7901001E7A00' +
    '001E7B01001E7C00001E7D01001E7E00001E7F01001E8000001E8101001E8200001E8301001E8400' +
    '001E8501001E8600001E8701001E8800001E8901001E8A00001E8B01001E8C00001E8D01001E8E00' +
    '001E8F01001E9000001E9101001E9200001E9301001E9400001E9501001E9E00001E9F01001EA000' +
    '001EA101001EA200001EA301001EA400001EA501001EA600001EA701001EA800001EA901001EAA00' +
    '001EAB01001EAC00001EAD01001EAE00001EAF01001EB000001EB101001EB200001EB301001EB400' +
    '001EB501001EB600001EB701001EB800001EB901001EBA00001EBB01001EBC00001EBD01001EBE00' +
    '001EBF01001EC000001EC101001EC200001EC301001EC400001EC501001EC600001EC701001EC800' +
    '001EC901001ECA00001ECB01001ECC00001ECD01001ECE00001ECF01001ED000001ED101001ED200' +
    '001ED301001ED400001ED501001ED600001ED701001ED800001ED901001EDA00001EDB01001EDC00' +
    '001EDD01001EDE00001EDF01001EE000001EE101001EE200001EE301001EE400001EE501001EE600' +
    '001EE701001EE800001EE901001EEA00001EEB01001EEC00001EED01001EEE00001EEF01001EF000' +
    '001EF101001EF200001EF301001EF400001EF501001EF600001EF701001EF800001EF901001EFA00' +
    '001EFB01001EFC00001EFD01001EFE00001EFF01001F0800001F1001001F161D001F1800001F1E1D' +
    '001F2001001F2800001F3001001F3800001F4001001F461D001F4800001F4E1D001F5001001F581D' +
    '001F5900001F5A1D001F5B00001F5C1D001F5D00001F5E1D001F5F00001F6001001F6800001F7001' +
    '001F7E1D001F8001001F8802001F9001001F9802001FA001001FA802001FB001001FB51D001FB601' +
    '001FB800001FBC02001FBD1B001FBE01001FBF1B001FC201001FC51D001FC601001FC800001FCC02' +
    '001FCD1B001FD001001FD41D001FD601001FD800001FDC1D001FDD1B001FE001001FE800001FED1B' +
    '001FF01D001FF201001FF51D001FF601001FF800001FFC02001FFD1B001FFF1D0020000B00200B0F' +
    '0020101300201618002018160020191700201A1400201B1600201D1700201E1400201F1600202018' +
    '0020280C0020290D00202A0F00202F0B002030180020391600203A1700203B1800203F1200204118' +
    '002044190020451400204615002047180020521900205318002054120020551800205F0B0020600F' +
    '0020651D0020660F0020700A002071030020721D0020740A00207A1900207D1400207E1500207F03' +
    '0020800A00208A1900208D1400208E1500208F1D0020900300209D1D0020A01A0020C11D0020D005' +
    '0020DD070020E1050020E2070020E5050020F11D0021001C002102000021031C002107000021081C' +
    '00210A0100210B0000210E0100211000002113010021141C002115000021161C0021181900211900' +
    '00211E1C002124000021251C002126000021271C002128000021291C00212A0000212E1C00212F01' +
    '0021300000213401002135040021390100213A1C00213C0100213E00002140190021450000214601' +
    '00214A1C00214B1900214C1C00214E0100214F1C0021500A00216009002183000021840100218509' +
    '0021890A00218A1C00218C1D002190190021951C00219A1900219C1C0021A0190021A11C0021A319' +
    '0021A41C0021A6190021A71C0021AE190021AF1C0021CE190021D01C0021D2190021D31C0021D419' +
    '0021D51C0021F4190023001C002308140023091500230A1400230B1500230C1C002320190023221C' +
    '0023291400232A1500232B1C00237C1900237D1C00239B190023B41C0023DC190023E21C00242A1D' +
    '0024401C00244B1D0024600A00249C1C0024EA0A0025001C0025B7190025B81C0025C1190025C21C' +
    '0025F8190026001C00266F190026701C002768140027691500276A1400276B1500276C1400276D15' +
    '00276E1400276F150027701400277115002772140027731500277414002775150027760A0027941C' +
    '0027C0190027C5140027C6150027C7190027E6140027E7150027E8140027E9150027EA140027EB15' +
    '0027EC140027ED150027EE140027EF150027F0190028001C00290019002983140029841500298514' +
    '0029861500298714002988150029891400298A1500298B1400298C1500298D1400298E1500298F14' +
    '00299015002991140029921500299314002994150029951400299615002997140029981500299919' +
    '0029D8140029D9150029DA140029DB150029DC190029FC140029FD150029FE19002B001C002B3019' +
    '002B451C002B4719002B4D1C002B741D002B761C002B961D002B971C002C0000002C3001002C6000' +
    '002C6101002C6200002C6501002C6700002C6801002C6900002C6A01002C6B00002C6C01002C6D00' +
    '002C7101002C7200002C7301002C7500002C7601002C7C03002C7E00002C8101002C8200002C8301' +
    '002C8400002C8501002C8600002C8701002C8800002C8901002C8A00002C8B01002C8C00002C8D01' +
    '002C8E00002C8F01002C9000002C9101002C9200002C9301002C9400002C9501002C9600002C9701' +
    '002C9800002C9901002C9A00002C9B01002C9C00002C9D01002C9E00002C9F01002CA000002CA101' +
    '002CA200002CA301002CA400002CA501002CA600002CA701002CA800002CA901002CAA00002CAB01' +
    '002CAC00002CAD01002CAE00002CAF01002CB000002CB101002CB200002CB301002CB400002CB501' +
    '002CB600002CB701002CB800002CB901002CBA00002CBB01002CBC00002CBD01002CBE00002CBF01' +
    '002CC000002CC101002CC200002CC301002CC400002CC501002CC600002CC701002CC800002CC901' +
    '002CCA00002CCB01002CCC00002CCD01002CCE00002CCF01002CD000002CD101002CD200002CD301' +
    '002CD400002CD501002CD600002CD701002CD800002CD901002CDA00002CDB01002CDC00002CDD01' +
    '002CDE00002CDF01002CE000002CE101002CE200002CE301002CE51C002CEB00002CEC01002CED00' +
    '002CEE01002CEF05002CF200002CF301002CF41D002CF918002CFD0A002CFE18002D0001002D261D' +
    '002D2701002D281D002D2D01002D2E1D002D3004002D681D002D6F03002D7018002D711D002D7F05' +
    '002D8004002D971D002DA004002DA71D002DA804002DAF1D002DB004002DB71D002DB804002DBF1D' +
    '002DC004002DC71D002DC804002DCF1D002DD004002DD71D002DD804002DDF1D002DE005002E0018' +
    '002E0216002E0317002E0416002E0517002E0618002E0916002E0A17002E0B18002E0C16002E0D17' +
    '002E0E18002E1713002E1818002E1A13002E1B18002E1C16002E1D17002E1E18002E2016002E2117' +
    '002E2214002E2315002E2414002E2515002E2614002E2715002E2814002E2915002E2A18002E2F03' +
    '002E3018002E3A13002E3C18002E4013002E4118002E4214002E4318002E501C002E5218002E5514' +
    '002E5615002E5714002E5815002E5914002E5A15002E5B14002E5C15002E5D13002E5E1D002E801C' +
    '002E9A1D002E9B1C002EF41D002F001C002FD61D002FF01C0030000B003001180030041C00300503' +
    '0030060400300709003008140030091500300A1400300B1500300C1400300D1500300E1400300F15' +
    '00301014003011150030121C00301414003015150030161400301715003018140030191500301A14' +
    '00301B1500301C1300301D1400301E150030201C0030210900302A0500302E060030301300303103' +
    '0030361C0030380900303B0300303C0400303D1800303E1C0030401D003041040030971D00309905' +
    '00309B1B00309D0300309F040030A0130030A1040030FB180030FC030030FF040031001D00310504' +
    '0031301D0031310400318F1D0031901C0031920A0031961C0031A0040031C01C0031E61D0031EF1C' +
    '0031F0040032001C00321F1D0032200A00322A1C0032480A0032501C0032510A0032601C0032800A' +
    '00328A1C0032B10A0032C01C00340004004DC01C004E000400A0150300A0160400A48D1D00A4901C' +
    '00A4C71D00A4D00400A4F80300A4FE1800A5000400A60C0300A60D1800A6100400A6200800A62A04' +
    '00A62C1D00A6400000A6410100A6420000A6430100A6440000A6450100A6460000A6470100A64800' +
    '00A6490100A64A0000A64B0100A64C0000A64D0100A64E0000A64F0100A6500000A6510100A65200' +
    '00A6530100A6540000A6550100A6560000A6570100A6580000A6590100A65A0000A65B0100A65C00' +
    '00A65D0100A65E0000A65F0100A6600000A6610100A6620000A6630100A6640000A6650100A66600' +
    '00A6670100A6680000A6690100A66A0000A66B0100A66C0000A66D0100A66E0400A66F0500A67007' +
    '00A6731800A6740500A67E1800A67F0300A6800000A6810100A6820000A6830100A6840000A68501' +
    '00A6860000A6870100A6880000A6890100A68A0000A68B0100A68C0000A68D0100A68E0000A68F01' +
    '00A6900000A6910100A6920000A6930100A6940000A6950100A6960000A6970100A6980000A69901' +
    '00A69A0000A69B0100A69C0300A69E0500A6A00400A6E60900A6F00500A6F21800A6F81D00A7001B' +
    '00A7170300A7201B00A7220000A7230100A7240000A7250100A7260000A7270100A7280000A72901' +
    '00A72A0000A72B0100A72C0000A72D0100A72E0000A72F0100A7320000A7330100A7340000A73501' +
    '00A7360000A7370100A7380000A7390100A73A0000A73B0100A73C0000A73D0100A73E0000A73F01' +
    '00A7400000A7410100A7420000A7430100A7440000A7450100A7460000A7470100A7480000A74901' +
    '00A74A0000A74B0100A74C0000A74D0100A74E0000A74F0100A7500000A7510100A7520000A75301' +
    '00A7540000A7550100A7560000A7570100A7580000A7590100A75A0000A75B0100A75C0000A75D01' +
    '00A75E0000A75F0100A7600000A7610100A7620000A7630100A7640000A7650100A7660000A76701' +
    '00A7680000A7690100A76A0000A76B0100A76C0000A76D0100A76E0000A76F0100A7700300A77101' +
    '00A7790000A77A0100A77B0000A77C0100A77D0000A77F0100A7800000A7810100A7820000A78301' +
    '00A7840000A7850100A7860000A7870100A7880300A7891B00A78B0000A78C0100A78D0000A78E01' +
    '00A78F0400A7900000A7910100A7920000A7930100A7960000A7970100A7980000A7990100A79A00' +
    '00A79B0100A79C0000A79D0100A79E0000A79F0100A7A00000A7A10100A7A20000A7A30100A7A400' +
    '00A7A50100A7A60000A7A70100A7A80000A7A90100A7AA0000A7AF0100A7B00000A7B50100A7B600' +
    '00A7B70100A7B80000A7B90100A7BA0000A7BB0100A7BC0000A7BD0100A7BE0000A7BF0100A7C000' +
    '00A7C10100A7C20000A7C30100A7C40000A7C80100A7C90000A7CA0100A7CB0000A7CD0100A7CE1D' +
    '00A7D00000A7D10100A7D21D00A7D30100A7D41D00A7D50100A7D60000A7D70100A7D80000A7D901' +
    '00A7DA0000A7DB0100A7DC0000A7DD1D00A7F20300A7F50000A7F60100A7F70400A7F80300A7FA01' +
    '00A7FB0400A8020500A8030400A8060500A8070400A80B0500A80C0400A8230600A8250500A82706' +
    '00A8281C00A82C0500A82D1D00A8300A00A8361C00A8381A00A8391C00A83A1D00A8400400A87418' +
    '00A8781D00A8800600A8820400A8B40600A8C40500A8C61D00A8CE1800A8D00800A8DA1D00A8E005' +
    '00A8F20400A8F81800A8FB0400A8FC1800A8FD0400A8FF0500A9000800A90A0400A9260500A92E18' +
    '00A9300400A9470500A9520600A9541D00A95F1800A9600400A97D1D00A9800500A9830600A98404' +
    '00A9B30500A9B40600A9B60500A9BA0600A9BC0500A9BE0600A9C11800A9CE1D00A9CF0300A9D008' +
    '00A9DA1D00A9DE1800A9E00400A9E50500A9E60300A9E70400A9F00800A9FA0400A9FF1D00AA0004' +
    '00AA290500AA2F0600AA310500AA330600AA350500AA371D00AA400400AA430500AA440400AA4C05' +
    '00AA4D0600AA4E1D00AA500800AA5A1D00AA5C1800AA600400AA700300AA710400AA771C00AA7A04' +
    '00AA7B0600AA7C0500AA7D0600AA7E0400AAB00500AAB10400AAB20500AAB50400AAB70500AAB904' +
    '00AABE0500AAC00400AAC10500AAC20400AAC31D00AADB0400AADD0300AADE1800AAE00400AAEB06' +
    '00AAEC0500AAEE0600AAF01800AAF20400AAF30300AAF50600AAF60500AAF71D00AB010400AB071D' +
    '00AB090400AB0F1D00AB110400AB171D00AB200400AB271D00AB280400AB2F1D00AB300100AB5B1B' +
    '00AB5C0300AB600100AB690300AB6A1B00AB6C1D00AB700100ABC00400ABE30600ABE50500ABE606' +
    '00ABE80500ABE90600ABEB1800ABEC0600ABED0500ABEE1D00ABF00800ABFA1D00AC000400D7A41D' +
    '00D7B00400D7C71D00D7CB0400D7FC1D00D8001000E0001100F9000400FA6E1D00FA700400FADA1D' +
    '00FB000100FB071D00FB130100FB181D00FB1D0400FB1E0500FB1F0400FB291900FB2A0400FB371D' +
    '00FB380400FB3D1D00FB3E0400FB3F1D00FB400400FB421D00FB430400FB451D00FB460400FBB21B' +
    '00FBC31D00FBD30400FD3E1500FD3F1400FD401C00FD500400FD901D00FD920400FDC81D00FDCF1C' +
    '00FDD01D00FDF00400FDFC1A00FDFD1C00FE000500FE101800FE171400FE181500FE191800FE1A1D' +
    '00FE200500FE301800FE311300FE331200FE351400FE361500FE371400FE381500FE391400FE3A15' +
    '00FE3B1400FE3C1500FE3D1400FE3E1500FE3F1400FE401500FE411400FE421500FE431400FE4415' +
    '00FE451800FE471400FE481500FE491800FE4D1200FE501800FE531D00FE541800FE581300FE5914' +
    '00FE5A1500FE5B1400FE5C1500FE5D1400FE5E1500FE5F1800FE621900FE631300FE641900FE671D' +
    '00FE681800FE691A00FE6A1800FE6C1D00FE700400FE751D00FE760400FEFD1D00FEFF0F00FF001D' +
    '00FF011800FF041A00FF051800FF081400FF091500FF0A1800FF0B1900FF0C1800FF0D1300FF0E18' +
    '00FF100800FF1A1800FF1C1900FF1F1800FF210000FF3B1400FF3C1800FF3D1500FF3E1B00FF3F12' +
    '00FF401B00FF410100FF5B1400FF5C1900FF5D1500FF5E1900FF5F1400FF601500FF611800FF6214' +
    '00FF631500FF641800FF660400FF700300FF710400FF9E0300FFA00400FFBF1D00FFC20400FFC81D' +
    '00FFCA0400FFD01D00FFD20400FFD81D00FFDA0400FFDD1D00FFE01A00FFE21900FFE31B00FFE41C' +
    '00FFE51A00FFE71D00FFE81C00FFE91900FFED1C00FFEF1D00FFF90F00FFFC1C00FFFE1D01000004' +
    '01000C1D01000D040100271D0100280401003B1D01003C0401003E1D01003F0401004E1D01005004' +
    '01005E1D010080040100FB1D010100180101031D0101070A0101341D0101371C010140090101750A' +
    '0101791C01018A0A01018C1C01018F1D0101901C01019D1D0101A01C0101A11D0101D01C0101FD05' +
    '0101FE1D0102800401029D1D0102A0040102D11D0102E0050102E10A0102FC1D010300040103200A' +
    '0103241D01032D04010341090103420401034A0901034B1D010350040103760501037B1D01038004' +
    '01039E1D01039F180103A0040103C41D0103C8040103D0180103D1090103D61D0104000001042801' +
    '0104500401049E1D0104A0080104AA1D0104B0000104D41D0104D8010104FC1D010500040105281D' +
    '010530040105641D01056F180105700001057B1D01057C0001058B1D01058C000105931D01059400' +
    '0105961D010597010105A21D0105A3010105B21D0105B3010105BA1D0105BB010105BD1D0105C004' +
    '0105F41D010600040107371D010740040107561D010760040107681D010780030107861D01078703' +
    '0107B11D0107B2030107BB1D010800040108061D010808040108091D01080A040108361D01083704' +
    '0108391D01083C0401083D1D01083F040108561D010857180108580A010860040108771C0108790A' +
    '0108800401089F1D0108A70A0108B01D0108E0040108F31D0108F4040108F61D0108FB0A01090004' +
    '0109160A01091C1D01091F180109200401093A1D01093F180109401D010980040109B81D0109BC0A' +
    '0109BE040109C00A0109D01D0109D20A010A0004010A0105010A041D010A0505010A071D010A0C05' +
    '010A1004010A141D010A1504010A181D010A1904010A361D010A3805010A3B1D010A3F05010A400A' +
    '010A491D010A5018010A591D010A6004010A7D0A010A7F18010A8004010A9D0A010AA01D010AC004' +
    '010AC81C010AC904010AE505010AE71D010AEB0A010AF018010AF71D010B0004010B361D010B3918' +
    '010B4004010B561D010B580A010B6004010B731D010B780A010B8004010B921D010B9918010B9D1D' +
    '010BA90A010BB01D010C0004010C491D010C8000010CB31D010CC001010CF31D010CFA0A010D0004' +
    '010D2405010D281D010D3008010D3A1D010D4008010D4A04010D4E03010D4F04010D5000010D661D' +
    '010D6905010D6E13010D6F03010D7001010D861D010D8E19010D901D010E600A010E7F1D010E8004' +
    '010EAA1D010EAB05010EAD13010EAE1D010EB004010EB21D010EC204010EC51D010EFC05010F0004' +
    '010F1D0A010F2704010F281D010F3004010F4605010F510A010F5518010F5A1D010F7004010F8205' +
    '010F8618010F8A1D010FB004010FC50A010FCC1D010FE004010FF71D011000060110010501100206' +
    '01100304011038050110471801104E1D0110520A0110660801107005011071040110730501107504' +
    '0110761D01107F0501108206011083040110B0060110B3050110B7060110B9050110BB180110BD0F' +
    '0110BE180110C2050110C31D0110CD0F0110CE1D0110D0040110E91D0110F0080110FA1D01110005' +
    '011103040111270501112C0601112D050111351D0111360801114018011144040111450601114704' +
    '0111481D011150040111730501117418011176040111771D0111800501118206011183040111B306' +
    '0111B6050111BF060111C1040111C5180111C9050111CD180111CE060111CF050111D0080111DA04' +
    '0111DB180111DC040111DD180111E01D0111E10A0111F51D011200040112121D0112130401122C06' +
    '01122F05011232060112340501123506011236050112381801123E0501123F04011241050112421D' +
    '011280040112871D011288040112891D01128A0401128E1D01128F0401129E1D01129F040112A918' +
    '0112AA1D0112B0040112DF050112E0060112E3050112EB1D0112F0080112FA1D0113000501130206' +
    '0113041D0113050401130D1D01130F040113111D011313040113291D01132A040113311D01133204' +
    '0113341D0113350401133A1D01133B0501133D0401133E0601134005011341060113451D01134706' +
    '0113491D01134B0601134E1D011350040113511D011357060113581D01135D04011362060113641D' +
    '0113660501136D1D011370050113751D0113800401138A1D01138B0401138C1D01138E0401138F1D' +
    '011390040113B61D0113B7040113B8060113BB050113C11D0113C2060113C31D0113C5060113C61D' +
    '0113C7060113CB1D0113CC060113CE050113CF060113D0050113D1040113D2050113D3040113D418' +
    '0113D61D0113D7180113D91D0113E1050113E31D0114000401143506011438050114400601144205' +
    '01144506011446050114470401144B180114500801145A1801145C1D01145D1801145E0501145F04' +
    '0114621D011480040114B0060114B3050114B9060114BA050114BB060114BF050114C1060114C205' +
    '0114C4040114C6180114C7040114C81D0114D0080114DA1D011580040115AF060115B2050115B61D' +
    '0115B8060115BC050115BE060115BF050115C1180115D8040115DC050115DE1D0116000401163006' +
    '0116330501163B0601163D0501163E0601163F0501164118011644040116451D0116500801165A1D' +
    '0116601801166D1D011680040116AB050116AC060116AD050116AE060116B0050116B6060116B705' +
    '0116B8040116B9180116BA1D0116C0080116CA1D0116D0080116E41D0117000401171B1D01171D05' +
    '01171E0601171F050117200601172205011726060117270501172C1D0117300801173A0A01173C18' +
    '01173F1C011740040117471D0118000401182C0601182F05011838060118390501183B1801183C1D' +
    '0118A0000118C0010118E0080118EA0A0118F31D0118FF040119071D0119090401190A1D01190C04' +
    '0119141D011915040119171D01191804011930060119361D011937060119391D01193B0501193D06' +
    '01193E0501193F0401194006011941040119420601194305011944180119471D0119500801195A1D' +
    '0119A0040119A81D0119AA040119D1060119D4050119D81D0119DA050119DC060119E0050119E104' +
    '0119E2180119E3040119E4060119E51D011A0004011A0105011A0B04011A3305011A3906011A3A04' +
    '011A3B05011A3F18011A4705011A481D011A5004011A5105011A5706011A5905011A5C04011A8A05' +
    '011A9706011A9805011A9A18011A9D04011A9E18011AA31D011AB004011AF91D011B0018011B0A1D' +
    '011BC004011BE118011BE21D011BF008011BFA1D011C0004011C091D011C0A04011C2F06011C3005' +
    '011C371D011C3805011C3E06011C3F05011C4004011C4118011C461D011C5008011C5A0A011C6D1D' +
    '011C7018011C7204011C901D011C9205011CA81D011CA906011CAA05011CB106011CB205011CB406' +
    '011CB505011CB71D011D0004011D071D011D0804011D0A1D011D0B04011D3105011D371D011D3A05' +
    '011D3B1D011D3C05011D3E1D011D3F05011D4604011D4705011D481D011D5008011D5A1D011D6004' +
    '011D661D011D6704011D691D011D6A04011D8A06011D8F1D011D9005011D921D011D9306011D9505' +
    '011D9606011D9705011D9804011D991D011DA008011DAA1D011EE004011EF305011EF506011EF718' +
    '011EF91D011F0005011F0204011F0306011F0404011F111D011F1204011F3406011F3605011F3B1D' +
    '011F3E06011F4005011F4106011F4205011F4318011F5008011F5A05011F5B1D011FB004011FB11D' +
    '011FC00A011FD51C011FDD1A011FE11C011FF21D011FFF180120000401239A1D0124000901246F1D' +
    '012470180124751D012480040125441D012F9004012FF118012FF31D013000040134300F01344005' +
    '01344104013447050134561D013460040143FB1D014400040146471D0161000401611E0501612A06' +
    '01612D050161300801613A1D01680004016A391D016A4004016A5F1D016A6008016A6A1D016A6E18' +
    '016A7004016ABF1D016AC008016ACA1D016AD004016AEE1D016AF005016AF518016AF61D016B0004' +
    '016B3005016B3718016B3C1C016B4003016B4418016B451C016B461D016B5008016B5A1D016B5B0A' +
    '016B621D016B6304016B781D016B7D04016B901D016D4003016D4304016D6B03016D6D18016D7008' +
    '016D7A1D016E4000016E6001016E800A016E9718016E9B1D016F0004016F4B1D016F4F05016F5004' +
    '016F5106016F881D016F8F05016F9303016FA01D016FE003016FE218016FE303016FE405016FE51D' +
    '016FF006016FF21D017000040187F81D01880004018CD61D018CFF04018D091D01AFF00301AFF41D' +
    '01AFF50301AFFC1D01AFFD0301AFFF1D01B0000401B1231D01B1320401B1331D01B1500401B1531D' +
    '01B1550401B1561D01B1640401B1681D01B1700401B2FC1D01BC000401BC6B1D01BC700401BC7D1D' +
    '01BC800401BC891D01BC900401BC9A1D01BC9C1C01BC9D0501BC9F1801BCA00F01BCA41D01CC001C' +
    '01CCF00801CCFA1D01CD001C01CEB41D01CF000501CF2E1D01CF300501CF471D01CF501C01CFC41D' +
    '01D0001C01D0F61D01D1001C01D1271D01D1291C01D1650601D1670501D16A1C01D16D0601D1730F' +
    '01D17B0501D1831C01D1850501D18C1C01D1AA0501D1AE1C01D1EB1D01D2001C01D2420501D2451C' +
    '01D2461D01D2C00A01D2D41D01D2E00A01D2F41D01D3001C01D3571D01D3600A01D3791D01D40000' +
    '01D41A0101D4340001D44E0101D4551D01D4560101D4680001D4820101D49C0001D49D1D01D49E00' +
    '01D4A01D01D4A20001D4A31D01D4A50001D4A71D01D4A90001D4AD1D01D4AE0001D4B60101D4BA1D' +
    '01D4BB0101D4BC1D01D4BD0101D4C41D01D4C50101D4D00001D4EA0101D5040001D5061D01D50700' +
    '01D50B1D01D50D0001D5151D01D5160001D51D1D01D51E0101D5380001D53A1D01D53B0001D53F1D' +
    '01D5400001D5451D01D5460001D5471D01D54A0001D5511D01D5520101D56C0001D5860101D5A000' +
    '01D5BA0101D5D40001D5EE0101D6080001D6220101D63C0001D6560101D6700001D68A0101D6A61D' +
    '01D6A80001D6C11901D6C20101D6DB1901D6DC0101D6E20001D6FB1901D6FC0101D7151901D71601' +
    '01D71C0001D7351901D7360101D74F1901D7500101D7560001D76F1901D7700101D7891901D78A01' +
    '01D7900001D7A91901D7AA0101D7C31901D7C40101D7CA0001D7CB0101D7CC1D01D7CE0801D8001C' +
    '01DA000501DA371C01DA3B0501DA6D1C01DA750501DA761C01DA840501DA851C01DA871801DA8C1D' +
    '01DA9B0501DAA01D01DAA10501DAB01D01DF000101DF0A0401DF0B0101DF1F1D01DF250101DF2B1D' +
    '01E0000501E0071D01E0080501E0191D01E01B0501E0221D01E0230501E0251D01E0260501E02B1D' +
    '01E0300301E06E1D01E08F0501E0901D01E1000401E12D1D01E1300501E1370301E13E1D01E14008' +
    '01E14A1D01E14E0401E14F1C01E1501D01E2900401E2AE0501E2AF1D01E2C00401E2EC0501E2F008' +
    '01E2FA1D01E2FF1A01E3001D01E4D00401E4EB0301E4EC0501E4F00801E4FA1D01E5D00401E5EE05' +
    '01E5F00401E5F10801E5FB1D01E5FF1801E6001D01E7E00401E7E71D01E7E80401E7EC1D01E7ED04' +
    '01E7EF1D01E7F00401E7FF1D01E8000401E8C51D01E8C70A01E8D00501E8D71D01E9000001E92201' +
    '01E9440501E94B0301E94C1D01E9500801E95A1D01E95E1801E9601D01EC710A01ECAC1C01ECAD0A' +
    '01ECB01A01ECB10A01ECB51D01ED010A01ED2E1C01ED2F0A01ED3E1D01EE000401EE041D01EE0504' +
    '01EE201D01EE210401EE231D01EE240401EE251D01EE270401EE281D01EE290401EE331D01EE3404' +
    '01EE381D01EE390401EE3A1D01EE3B0401EE3C1D01EE420401EE431D01EE470401EE481D01EE4904' +
    '01EE4A1D01EE4B0401EE4C1D01EE4D0401EE501D01EE510401EE531D01EE540401EE551D01EE5704' +
    '01EE581D01EE590401EE5A1D01EE5B0401EE5C1D01EE5D0401EE5E1D01EE5F0401EE601D01EE6104' +
    '01EE631D01EE640401EE651D01EE670401EE6B1D01EE6C0401EE731D01EE740401EE781D01EE7904' +
    '01EE7D1D01EE7E0401EE7F1D01EE800401EE8A1D01EE8B0401EE9C1D01EEA10401EEA41D01EEA504' +
    '01EEAA1D01EEAB0401EEBC1D01EEF01901EEF21D01F0001C01F02C1D01F0301C01F0941D01F0A01C' +
    '01F0AF1D01F0B11C01F0C01D01F0C11C01F0D01D01F0D11C01F0F61D01F1000A01F10D1C01F1AE1D' +
    '01F1E61C01F2031D01F2101C01F23C1D01F2401C01F2491D01F2501C01F2521D01F2601C01F2661D' +
    '01F3001C01F3FB1B01F4001C01F6D81D01F6DC1C01F6ED1D01F6F01C01F6FD1D01F7001C01F7771D' +
    '01F77B1C01F7DA1D01F7E01C01F7EC1D01F7F01C01F7F11D01F8001C01F80C1D01F8101C01F8481D' +
    '01F8501C01F85A1D01F8601C01F8881D01F8901C01F8AE1D01F8B01C01F8BC1D01F8C01C01F8C21D' +
    '01F9001C01FA541D01FA601C01FA6E1D01FA701C01FA7D1D01FA801C01FA8A1D01FA8F1C01FAC71D' +
    '01FACE1C01FADD1D01FADF1C01FAEA1D01FAF01C01FAF91D01FB001C01FB931D01FB941C01FBF008' +
    '01FBFA1D0200000402A6E01D02A7000402B73A1D02B7400402B81E1D02B8200402CEA21D02CEB004' +
    '02EBE11D02EBF00402EE5E1D02F8000402FA1E1D0300000403134B1D031350040323B01D0E00010F' +
    '0E00021D0E00200F0E00801D0E0100050E01F01D0F0000110FFFFE1D1000001110FFFE1D';
  Lower =
    '00004100005A10000200000C00000D610000200000D80000DE100002000010000012E2000001' +
    '0001320001362000001000139000147200000100014A00017620000010001780001781FFFF87' +
    '00017900017D200000100018100018110000D2000182000184200000100018600018610000CE' +
    '000187000187100000100018900018A10000CD00018B00018B100000100018E00018E100004F' +
    '00018F00018F10000CA00019000019010000CB000191000191100000100019300019310000CD' +
    '00019400019410000CF00019600019610000D300019700019710000D10001980001981000001' +
    '00019C00019C10000D300019D00019D10000D500019F00019F10000D60001A00001A42000001' +
    '0001A60001A610000DA0001A70001A710000010001A90001A910000DA0001AC0001AC1000001' +
    '0001AE0001AE10000DA0001AF0001AF10000010001B10001B210000D90001B30001B52000001' +
    '0001B70001B710000DB0001B80001B810000010001BC0001BC10000010001C40001C41000002' +
    '0001C50001C510000010001C70001C710000020001C80001C810000010001CA0001CA1000002' +
    '0001CB0001DB20000010001DE0001EE20000010001F10001F110000020001F20001F42000001' +
    '0001F60001F61FFFF9F0001F70001F71FFFFC80001F800021E20000010002200002201FFFF7E' +
    '000222000232200000100023A00023A1002A2B00023B00023B100000100023D00023D1FFFF5D' +
    '00023E00023E1002A2800024100024110000010002430002431FFFF3D0002440002441000045' +
    '000245000245100004700024600024E200000100037000037220000010003760003761000001' +
    '00037F00037F1000074000386000386100002600038800038A100002500038C00038C1000040' +
    '00038E00038F100003F0003910003A110000200003A30003AB10000200003CF0003CF1000008' +
    '0003D80003EE20000010003F40003F41FFFFC40003F70003F710000010003F90003F91FFFFF9' +
    '0003FA0003FA10000010003FD0003FF1FFFF7E00040000040F100005000041000042F1000020' +
    '000460000480200000100048A0004BE20000010004C00004C0100000F0004C10004CD2000001' +
    '0004D000052E200000100053100055610000300010A00010C51001C600010C70010C71001C60' +
    '0010CD0010CD1001C600013A00013EF10097D00013F00013F51000008001C90001CBA1FFF440' +
    '001CBD001CBF1FFF440001E00001E942000001001E9E001E9E1FFE241001EA0001EFE2000001' +
    '001F08001F0F1FFFFF8001F18001F1D1FFFFF8001F28001F2F1FFFFF8001F38001F3F1FFFFF8' +
    '001F48001F4D1FFFFF8001F59001F5F2FFFFF8001F68001F6F1FFFFF8001F88001F8F1FFFFF8' +
    '001F98001F9F1FFFFF8001FA8001FAF1FFFFF8001FB8001FB91FFFFF8001FBA001FBB1FFFFB6' +
    '001FBC001FBC1FFFFF7001FC8001FCB1FFFFAA001FCC001FCC1FFFFF7001FD8001FD91FFFFF8' +
    '001FDA001FDB1FFFF9C001FE8001FE91FFFFF8001FEA001FEB1FFFF90001FEC001FEC1FFFFF9' +
    '001FF8001FF91FFFF80001FFA001FFB1FFFF82001FFC001FFC1FFFFF70021260021261FFE2A3' +
    '00212A00212A1FFDF4100212B00212B1FFDFBA002132002132100001C00216000216F1000010' +
    '00218300218310000010024B60024CF100001A002C00002C2F1000030002C60002C601000001' +
    '002C62002C621FFD609002C63002C631FFF11A002C64002C641FFD619002C67002C6B2000001' +
    '002C6D002C6D1FFD5E4002C6E002C6E1FFD603002C6F002C6F1FFD5E1002C70002C701FFD5E2' +
    '002C72002C721000001002C75002C751000001002C7E002C7F1FFD5C1002C80002CE22000001' +
    '002CEB002CED2000001002CF2002CF2100000100A64000A66C200000100A68000A69A2000001' +
    '00A72200A72E200000100A73200A76E200000100A77900A77B200000100A77D00A77D1FF75FC' +
    '00A77E00A786200000100A78B00A78B100000100A78D00A78D1FF5AD800A79000A7922000001' +
    '00A79600A7A8200000100A7AA00A7AA1FF5ABC00A7AB00A7AB1FF5AB100A7AC00A7AC1FF5AB5' +
    '00A7AD00A7AD1FF5ABF00A7AE00A7AE1FF5ABC00A7B000A7B01FF5AEE00A7B100A7B11FF5AD6' +
    '00A7B200A7B21FF5AEB00A7B300A7B310003A000A7B400A7C2200000100A7C400A7C41FFFFD0' +
    '00A7C500A7C51FF5ABD00A7C600A7C61FF75C800A7C700A7C9200000100A7D000A7D01000001' +
    '00A7D600A7D8200000100A7F500A7F5100000100FF2100FF3A10000200104000104271000028' +
    '0104B00104D3100002801057001057A100002701057C01058A100002701058C0105921000027' +
    '0105940105951000027010C80010CB210000400118A00118BF1000020016E40016E5F1000020' +
    '01E90001E9211000022';
  Upper =
    '00006100007A1FFFFE00000B50000B510002E70000E00000F61FFFFE00000F80000FE1FFFFE0' +
    '0000FF0000FF100007900010100012F2FFFFFF0001330001372FFFFFF00013A0001482FFFFFF' +
    '00014B0001772FFFFFF00017A00017E2FFFFFF00017F00017F1FFFED400018000018010000C3' +
    '0001830001852FFFFFF0001880001881FFFFFF00018C00018C1FFFFFF0001920001921FFFFFF' +
    '00019500019510000610001990001991FFFFFF00019A00019A10000A300019E00019E1000082' +
    '0001A10001A52FFFFFF0001A80001A81FFFFFF0001AD0001AD1FFFFFF0001B00001B01FFFFFF' +
    '0001B40001B62FFFFFF0001B90001B91FFFFFF0001BD0001BD1FFFFFF0001BF0001BF1000038' +
    '0001C50001C51FFFFFF0001C60001C61FFFFFE0001C80001C81FFFFFF0001C90001C91FFFFFE' +
    '0001CB0001CB1FFFFFF0001CC0001CC1FFFFFE0001CE0001DC2FFFFFF0001DD0001DD1FFFFB1' +
    '0001DF0001EF2FFFFFF0001F20001F21FFFFFF0001F30001F31FFFFFE0001F50001F51FFFFFF' +
    '0001F900021F2FFFFFF0002230002332FFFFFF00023C00023C1FFFFFF00023F0002401002A3F' +
    '0002420002421FFFFFF00024700024F2FFFFFF0002500002501002A1F0002510002511002A1C' +
    '0002520002521002A1E0002530002531FFFF2E0002540002541FFFF320002560002571FFFF33' +
    '0002590002591FFFF3600025B00025B1FFFF3500025C00025C100A54F0002600002601FFFF33' +
    '000261000261100A54B0002630002631FFFF31000265000265100A528000266000266100A544' +
    '0002680002681FFFF2F0002690002691FFFF2D00026A00026A100A54400026B00026B10029F7' +
    '00026C00026C100A54100026F00026F1FFFF2D00027100027110029FD0002720002721FFFF2B' +
    '0002750002751FFFF2A00027D00027D10029E70002800002801FFFF26000282000282100A543' +
    '0002830002831FFFF26000287000287100A52A0002880002881FFFF260002890002891FFFFBB' +
    '00028A00028B1FFFF2700028C00028C1FFFFB90002920002921FFFF2500029D00029D100A515' +
    '00029E00029E100A51200034500034510000540003710003732FFFFFF0003770003771FFFFFF' +
    '00037B00037D10000820003AC0003AC1FFFFDA0003AD0003AF1FFFFDB0003B10003C11FFFFE0' +
    '0003C20003C21FFFFE10003C30003CB1FFFFE00003CC0003CC1FFFFC00003CD0003CE1FFFFC1' +
    '0003D00003D01FFFFC20003D10003D11FFFFC70003D50003D51FFFFD10003D60003D61FFFFCA' +
    '0003D70003D71FFFFF80003D90003EF2FFFFFF0003F00003F01FFFFAA0003F10003F11FFFFB0' +
    '0003F20003F210000070003F30003F31FFFF8C0003F50003F51FFFFA00003F80003F81FFFFFF' +
    '0003FB0003FB1FFFFFF00043000044F1FFFFE000045000045F1FFFFB00004610004812FFFFFF' +
    '00048B0004BF2FFFFFF0004C20004CE2FFFFFF0004CF0004CF1FFFFF10004D100052F2FFFFFF' +
    '0005610005861FFFFD00010D00010FA1000BC00010FD0010FF1000BC00013F80013FD1FFFFF8' +
    '001C80001C801FFE792001C81001C811FFE793001C82001C821FFE79C001C83001C841FFE79E' +
    '001C85001C851FFE79D001C86001C861FFE7A4001C87001C871FFE7DB001C88001C8810089C2' +
    '001D79001D791008A04001D7D001D7D1000EE6001D8E001D8E1008A38001E01001E952FFFFFF' +
    '001E9B001E9B1FFFFC5001EA1001EFF2FFFFFF001F00001F071000008001F10001F151000008' +
    '001F20001F271000008001F30001F371000008001F40001F451000008001F51001F572000008' +
    '001F60001F671000008001F70001F71100004A001F72001F751000056001F76001F771000064' +
    '001F78001F791000080001F7A001F7B1000070001F7C001F7D100007E001F80001F871000008' +
    '001F90001F971000008001FA0001FA71000008001FB0001FB11000008001FB3001FB31000009' +
    '001FBE001FBE1FFE3DB001FC3001FC31000009001FD0001FD11000008001FE0001FE11000008' +
    '001FE5001FE51000007001FF3001FF3100000900214E00214E1FFFFE400217000217F1FFFFF0' +
    '0021840021841FFFFFF0024D00024E91FFFFE6002C30002C5F1FFFFD0002C61002C611FFFFFF' +
    '002C65002C651FFD5D5002C66002C661FFD5D8002C68002C6C2FFFFFF002C73002C731FFFFFF' +
    '002C76002C761FFFFFF002C81002CE32FFFFFF002CEC002CEE2FFFFFF002CF3002CF31FFFFFF' +
    '002D00002D251FFE3A0002D27002D271FFE3A0002D2D002D2D1FFE3A000A64100A66D2FFFFFF' +
    '00A68100A69B2FFFFFF00A72300A72F2FFFFFF00A73300A76F2FFFFFF00A77A00A77C2FFFFFF' +
    '00A77F00A7872FFFFFF00A78C00A78C1FFFFFF00A79100A7932FFFFFF00A79400A7941000030' +
    '00A79700A7A92FFFFFF00A7B500A7C32FFFFFF00A7C800A7CA2FFFFFF00A7D100A7D11FFFFFF' +
    '00A7D700A7D92FFFFFF00A7F600A7F61FFFFFF00AB5300AB531FFFC6000AB7000ABBF1FF6830' +
    '00FF4100FF5A1FFFFE001042801044F1FFFFD80104D80104FB1FFFFD80105970105A11FFFFD9' +
    '0105A30105B11FFFFD90105B30105B91FFFFD90105BB0105BC1FFFFD9010CC0010CF21FFFFC0' +
    '0118C00118DF1FFFFE0016E60016E7F1FFFFE001E92201E9431FFFFDE';
  Numeric =
    '00003000003921000000B20000B311010000B90000B910020000BC0000BC00030000BD0000BD0004' +
    '0000BE0000BE000500066000066921000006F00006F921000007C00007C9210000096600096F2100' +
    '0009E60009EF21000009F40009F400060009F50009F500070009F60009F600080009F70009F70003' +
    '0009F80009F800050009F90009F90009000A66000A6F2100000AE6000AEF2100000B66000B6F2100' +
    '000B72000B720003000B73000B730004000B74000B740005000B75000B750006000B76000B760007' +
    '000B77000B770008000BE6000BEF2100000BF0000BF0000A000BF1000BF1000B000BF2000BF2000C' +
    '000C66000C6F2100000C78000C7B0100000C7C000C7E0102000CE6000CEF2100000D58000D58000D' +
    '000D59000D59000E000D5A000D5A000F000D5B000D5B0010000D5C000D5C0011000D5D000D5D0012' +
    '000D5E000D5E0013000D66000D6F2100000D70000D70000A000D71000D71000B000D72000D72000C' +
    '000D73000D730003000D74000D740004000D75000D750005000D76000D760006000D77000D770007' +
    '000D78000D780008000DE6000DEF2100000E50000E592100000ED0000ED92100000F20000F292100' +
    '000F2A000F320104000F33000F330014001040001049210000109000109921000013690013711102' +
    '001372001372000A0013730013730015001374001374001600137500137500170013760013760018' +
    '0013770013770019001378001378001A001379001379001B00137A00137A001C00137B00137B000B' +
    '00137C00137C001D0016EE0016F0011E0017E00017E921000017F00017F901000018100018192100' +
    '00194600194F21000019D00019D921000019DA0019DA1002001A80001A892100001A90001A992100' +
    '001B50001B592100001BB0001BB92100001C40001C492100001C50001C5921000020700020701000' +
    '002074002079111F0020800020891100002150002150002000215100215100210021520021520011' +
    '00215300215300220021540021540023002155002155001300215600215600240021570021570025' +
    '0021580021580026002159002159002700215A00215A002800215B00215B000700215C00215C0029' +
    '00215D00215D002A00215E00215E002B00215F002160000200216100216B010100216C00216C0018' +
    '00216D00216D000B00216E00216E002C00216F00216F000C00217000217B010200217C00217C0018' +
    '00217D00217D000B00217E00217E002C00217F002180000C002181002181002D002182002182001D' +
    '002185002185002E0021860021860018002187002187002F00218800218800300021890021890000' +
    '0024600024681102002469002473010A00247400247C110200247D002487010A0024880024901102' +
    '00249100249B010A0024EA0024EA10000024EB0024F401310024F50024FD11020024FE0024FE000A' +
    '0024FF0024FF100000277600277E110200277F00277F000A0027800027881102002789002789000A' +
    '00278A0027921102002793002793000A002CFD002CFD000400300700300700000030210030290102' +
    '003038003038000A003039003039001500303A00303A001600319200319501020032200032290102' +
    '003248003248000A003249003249001500324A00324A001600324B00324B001700324C00324C0018' +
    '00324D00324D001900324E00324E001A00324F00324F001B00325100325F01320032800032890102' +
    '0032B10032BF013300A62000A629210000A6E600A6EE010200A6EF00A6EF000000A83000A8300003' +
    '00A83100A831000400A83200A832000500A83300A833000600A83400A834000700A83500A8350008' +
    '00A8D000A8D9210000A90000A909210000A9D000A9D9210000A9F000A9F9210000AA5000AA592100' +
    '00ABF000ABF9210000F96B00F96B003400F97300F973000A00F97800F978000100F9B200F9B20000' +
    '00F9D100F9D1002E00F9D300F9D3002E00F9FD00F9FD000A00FF1000FF1921000101070101100102' +
    '01011101011100150101120101120016010113010113001701011401011400180101150101150019' +
    '010116010116001A010117010117001B010118010118001C010119010119000B01011A01011A0035' +
    '01011B01011B003601011C01011C003701011D01011D002C01011E01011E003801011F01011F0039' +
    '010120010120003A010121010121003B010122010122000C010123010123003C010124010124003D' +
    '010125010125003E010126010126002D010127010127003F01012801012800400101290101290041' +
    '01012A01012A004201012B01012B001D01012C01012C004301012D01012D004401012E01012E0045' +
    '01012F01012F002F0101300101300046010131010131004701013201013200480101330101330049' +
    '010140010140000301014101014100040101420101420002010143010143004A0101440101440018' +
    '010145010145002C010146010146002D010147010147002F010148010148004A010149010149000A' +
    '01014A01014A001801014B01014B000B01014C01014C002C01014D01014D000C01014E01014E002D' +
    '01014F01014F004A010150010150000A0101510101510018010152010152000B010153010153002C' +
    '010154010154000C010155010155001D010156010156002F010157010157000A01015801015A0002' +
    '01015B01015E000101015F01015F004A010160010164000A01016501016500160101660101690018' +
    '01016A01016A000B01016B01016B003601016C010170002C010171010171000C010172010172002D' +
    '010173010173004A0101740101740018010175010176000401017701017700230101780101780005' +
    '01018A01018A000001018B01018B00030102E10102EA01020102EB0102EB00150102EC0102EC0016' +
    '0102ED0102ED00170102EE0102EE00180102EF0102EF00190102F00102F0001A0102F10102F1001B' +
    '0102F20102F2001C0102F30102F3000B0102F40102F400350102F50102F500360102F60102F60037' +
    '0102F70102F7002C0102F80102F800380102F90102F900390102FA0102FA003A0102FB0102FB003B' +
    '0103200103200002010321010321004A010322010322000A0103230103230018010341010341001C' +
    '01034A01034A003B0103D10103D201020103D30103D3000A0103D40103D400150103D50103D5000B' +
    '0104A00104A9210001085801085A010201085B01085B000A01085C01085C001501085D01085D000B' +
    '01085E01085E000C01085F01085F001D01087901087D010201087E01087E000A01087F01087F0015' +
    '0108A70108AA01020108AB0108AC011F0108AD0108AD000A0108AE0108AE00150108AF0108AF000B' +
    '0108FB0108FB00020108FC0108FC004A0108FD0108FD000A0108FE0108FE00150108FF0108FF000B' +
    '0109160109160002010917010917000A0109180109180015010919010919000B01091A01091B0101' +
    '0109BC0109BC004B0109BD0109BD00040109C00109C901020109CA0109CA00150109CB0109CB0016' +
    '0109CC0109CC00170109CD0109CD00180109CE0109CE00190109CF0109CF001A0109D20109D2000B' +
    '0109D30109D300350109D40109D400360109D50109D500370109D60109D6002C0109D70109D70038' +
    '0109D80109D800390109D90109D9003A0109DA0109DA003B0109DB0109DB000C0109DC0109DC003C' +
    '0109DD0109DD003D0109DE0109DE003E0109DF0109DF002D0109E00109E0003F0109E10109E10040' +
    '0109E20109E200410109E30109E300420109E40109E4001D0109E50109E500430109E60109E60044' +
    '0109E70109E700450109E80109E8002F0109E90109E900460109EA0109EA00470109EB0109EB0048' +
    '0109EC0109EC00490109ED0109ED00300109EE0109EE004C0109EF0109EF004D0109F00109F0004E' +
    '0109F10109F1004F0109F20109F200500109F30109F300510109F40109F400520109F50109F50053' +
    '0109F60109F600540109F70109F700270109F80109F800030109F90109F900220109FA0109FA0055' +
    '0109FB0109FB00040109FC0109FC00560109FD0109FD00230109FE0109FE00050109FF0109FF0028' +
    '010A40010A431102010A44010A44000A010A45010A450015010A46010A46000B010A47010A47000C' +
    '010A48010A480004010A7D010A7D0002010A7E010A7E0018010A9D010A9D0002010A9E010A9E000A' +
    '010A9F010A9F0015010AEB010AEB0002010AEC010AEC004A010AED010AED000A010AEE010AEE0015' +
    '010AEF010AEF000B010B58010B5B0102010B5C010B5C000A010B5D010B5D0015010B5E010B5E000B' +
    '010B5F010B5F000C010B78010B7B0102010B7C010B7C000A010B7D010B7D0015010B7E010B7E000B' +
    '010B7F010B7F000C010BA9010BAC0102010BAD010BAD000A010BAE010BAE0015010BAF010BAF000B' +
    '010CFA010CFA0002010CFB010CFB004A010CFC010CFC000A010CFD010CFD0018010CFE010CFE000B' +
    '010CFF010CFF000C010D30010D392100010D40010D492100010E60010E681102010E69010E69000A' +
    '010E6A010E6A0015010E6B010E6B0016010E6C010E6C0017010E6D010E6D0018010E6E010E6E0019' +
    '010E6F010E6F001A010E70010E70001B010E71010E71001C010E72010E72000B010E73010E730035' +
    '010E74010E740036010E75010E750037010E76010E76002C010E77010E770038010E78010E780039' +
    '010E79010E79003A010E7A010E7A003B010E7B010E7B0004010E7C010E7C0003010E7D010E7D0022' +
    '010E7E010E7E0023010F1D010F210102010F22010F22000A010F23010F230015010F24010F240016' +
    '010F25010F25000B010F26010F260004010F51010F510002010F52010F52000A010F53010F530015' +
    '010F54010F54000B010FC5010FC80102010FC9010FC9000A010FCA010FCA0015010FCB010FCB000B' +
    '01105201105A110201105B01105B000A01105C01105C001501105D01105D001601105E01105E0017' +
    '01105F01105F00180110600110600019011061011061001A011062011062001B011063011063001C' +
    '011064011064000B011065011065000C01106601106F21000110F00110F9210001113601113F2100' +
    '0111D00111D921000111E10111EA01020111EB0111EB00150111EC0111EC00160111ED0111ED0017' +
    '0111EE0111EE00180111EF0111EF00190111F00111F0001A0111F10111F1001B0111F20111F2001C' +
    '0111F30111F3000B0111F40111F4000C0112F00112F9210001145001145921000114D00114D92100' +
    '01165001165921000116C00116C921000116D00116D921000116DA0116E321000117300117392100' +
    '01173A01173A000A01173B01173B00150118E00118E921000118EA0118EA000A0118EB0118EB0015' +
    '0118EC0118EC00160118ED0118ED00170118EE0118EE00180118EF0118EF00190118F00118F0001A' +
    '0118F10118F1001B0118F20118F2001C0119500119592100011BF0011BF92100011C50011C592100' +
    '011C5A011C630102011C64011C640015011C65011C650016011C66011C660017011C67011C670018' +
    '011C68011C680019011C69011C69001A011C6A011C6A001B011C6B011C6B001C011C6C011C6C000B' +
    '011D50011D592100011DA0011DA92100011F50011F592100011FC0011FC00057011FC1011FC1000D' +
    '011FC2011FC20058011FC3011FC30059011FC4011FC4000E011FC5011FC5005A011FC6011FC6000F' +
    '011FC7011FC7005B011FC8011FC80010011FC9011FCA0006011FCB011FCB0011011FCC011FCC0007' +
    '011FCD011FCD0012011FCE011FCE0008011FCF011FCF0013011FD0011FD00003011FD1011FD20004' +
    '011FD3011FD30005011FD4011FD40057012400012407010101240801240E013401240F012414011F' +
    '01241501241D010201241E0124220102012423012424010101242501242B013401242C01242E0102' +
    '01242F0124310134012432012432005C012433012433005D01243401243601020124370124390134' +
    '01243A01243B003401243C01243F001F012440012441012E012442012443005E012444012445005F' +
    '012446012449006001244A01244E010101244F0124520102012453012454011F012455012455004A' +
    '0124560124570101012458012459010201245A01245A002201245B01245B002301245C01245C0028' +
    '01245D01245D002201245E01245E002301245F01245F000701246001246000030124610124610027' +
    '01246201246300030124640124640004012465012465002201246601246600230124670124670017' +
    '012468012468001801246901246E011F0161300161392100016A60016A692100016AC0016AC92100' +
    '016B50016B592100016B5B016B5B000A016B5C016B5C000B016B5D016B5D001D016B5E016B5E0061' +
    '016B5F016B5F0062016B60016B600063016B61016B610064016D70016D792100016E80016E930100' +
    '016E94016E96010201CCF001CCF9210001D2C001D2D3010001D2E001D2F3010001D36001D3690102' +
    '01D36A01D36A001501D36B01D36B001601D36C01D36C001701D36D01D36D001801D36E01D36E0019' +
    '01D36F01D36F001A01D37001D370001B01D37101D371001C01D37201D376010201D37701D3770002' +
    '01D37801D378004A01D7CE01D7D7210001D7D801D7E1210001D7E201D7EB210001D7EC01D7F52100' +
    '01D7F601D7FF210001E14001E149210001E2F001E2F9210001E4F001E4F9210001E5F101E5FA2100' +
    '01E8C701E8CF010201E95001E959210001EC7101EC7A010201EC7B01EC7B001501EC7C01EC7C0016' +
    '01EC7D01EC7D001701EC7E01EC7E001801EC7F01EC7F001901EC8001EC80001A01EC8101EC81001B' +
    '01EC8201EC82001C01EC8301EC83000B01EC8401EC84003501EC8501EC85003601EC8601EC860037' +
    '01EC8701EC87002C01EC8801EC88003801EC8901EC89003901EC8A01EC8A003A01EC8B01EC8B003B' +
    '01EC8C01EC8C000C01EC8D01EC8D003C01EC8E01EC8E003D01EC8F01EC8F003E01EC9001EC90002D' +
    '01EC9101EC91003F01EC9201EC92004001EC9301EC93004101EC9401EC94004201EC9501EC95001D' +
    '01EC9601EC96004301EC9701EC97004401EC9801EC98004501EC9901EC99002F01EC9A01EC9A0046' +
    '01EC9B01EC9B004701EC9C01EC9C004801EC9D01EC9D004901EC9E01EC9E003001EC9F01EC9F004C' +
    '01ECA001ECA0003001ECA101ECA1006501ECA201ECA2006601ECA301ECAB010201ECAD01ECAD0003' +
    '01ECAE01ECAE000401ECAF01ECAF000501ECB101ECB2010201ECB301ECB3001D01ECB401ECB40030' +
    '01ED0101ED0A010201ED0B01ED0B001501ED0C01ED0C001601ED0D01ED0D001701ED0E01ED0E0018' +
    '01ED0F01ED0F001901ED1001ED10001A01ED1101ED11001B01ED1201ED12001C01ED1301ED13000B' +
    '01ED1401ED14003501ED1501ED15003601ED1601ED16003701ED1701ED17002C01ED1801ED180038' +
    '01ED1901ED19003901ED1A01ED1A003A01ED1B01ED1B003B01ED1C01ED1C000C01ED1D01ED1D003C' +
    '01ED1E01ED1E003D01ED1F01ED1F003E01ED2001ED20002D01ED2101ED21003F01ED2201ED220040' +
    '01ED2301ED23004101ED2401ED24004201ED2501ED25001D01ED2601ED26004301ED2701ED270044' +
    '01ED2801ED28004501ED2901ED29002F01ED2A01ED2A004601ED2B01ED2B004701ED2C01ED2C0048' +
    '01ED2D01ED2D004901ED2F01ED37010101ED3801ED38003701ED3901ED39003801ED3A01ED3A003C' +
    '01ED3B01ED3B001D01ED3C01ED3C000401ED3D01ED3D002701F10001F101100001F10201F10A1102' +
    '01F10B01F10C000001FBF001FBF9210002F89002F8900060';
  NumericValues =
    '000000000000000040000000000000003FF00000000000003FD00000000000003FE0000000000000' +
    '3FE80000000000003FB00000000000003FC00000000000003FC80000000000004030000000000000' +
    '40240000000000004059000000000000408F4000000000003F7999999999999A3F9999999999999A' +
    '3FA33333333333333FA999999999999A3FB999999999999A3FC33333333333333FC999999999999A' +
    'BFE00000000000004034000000000000403E00000000000040440000000000004049000000000000' +
    '404E00000000000040518000000000004054000000000000405680000000000040C3880000000000' +
    '403100000000000040100000000000003FC24924924924923FBC71C71C71C71C3FD5555555555555' +
    '3FE55555555555553FD999999999999A3FE33333333333333FE999999999999A3FC5555555555555' +
    '3FEAAAAAAAAAAAAB3FD80000000000003FE40000000000003FEC000000000000407F400000000000' +
    '40B3880000000000401800000000000040E86A000000000040F86A00000000004026000000000000' +
    '40350000000000004042000000000000400800000000000040690000000000004072C00000000000' +
    '40790000000000004082C000000000004085E000000000004089000000000000408C200000000000' +
    '409F40000000000040A770000000000040AF40000000000040B770000000000040BB580000000000' +
    '40BF40000000000040C194000000000040D388000000000040DD4C000000000040E3880000000000' +
    '40ED4C000000000040F117000000000040F388000000000040F5F900000000004014000000000000' +
    '3FED55555555555541086A000000000041124F800000000041186A0000000000411E848000000000' +
    '41224F800000000041255CC00000000041286A0000000000412B7740000000003FB5555555555555' +
    '3FDAAAAAAAAAAAAB3FE2AAAAAAAAAAAB3F6999999999999A3F8999999999999A3F90000000000000' +
    '3FA00000000000003FA8000000000000410A5E0000000000411A5E0000000000401C000000000000' +
    '40200000000000004022000000000000412E8480000000004197D784000000004202A05F20000000' +
    '426D1A94A2000000416312D000000000417312D000000000';
{ The end of the tables. }

const
  CategoryRecord = 8;
  CaseRecord = 19;
  NumericRecord = 16;

  { .NET's UnicodeCategory, the tables' numbers, as Delphi's. }
  FromNet: array[0..29] of TUnicodeCategory = (TUnicodeCategory.ucUppercaseLetter, TUnicodeCategory.ucLowercaseLetter,
    TUnicodeCategory.ucTitlecaseLetter, TUnicodeCategory.ucModifierLetter, TUnicodeCategory.ucOtherLetter,
    TUnicodeCategory.ucNonSpacingMark, TUnicodeCategory.ucCombiningMark, TUnicodeCategory.ucEnclosingMark,
    TUnicodeCategory.ucDecimalNumber, TUnicodeCategory.ucLetterNumber, TUnicodeCategory.ucOtherNumber,
    TUnicodeCategory.ucSpaceSeparator, TUnicodeCategory.ucLineSeparator, TUnicodeCategory.ucParagraphSeparator,
    TUnicodeCategory.ucControl, TUnicodeCategory.ucFormat, TUnicodeCategory.ucSurrogate, TUnicodeCategory.ucPrivateUse,
    TUnicodeCategory.ucConnectPunctuation, TUnicodeCategory.ucDashPunctuation, TUnicodeCategory.ucOpenPunctuation,
    TUnicodeCategory.ucClosePunctuation, TUnicodeCategory.ucInitialPunctuation, TUnicodeCategory.ucFinalPunctuation,
    TUnicodeCategory.ucOtherPunctuation, TUnicodeCategory.ucMathSymbol, TUnicodeCategory.ucCurrencySymbol,
    TUnicodeCategory.ucModifierSymbol, TUnicodeCategory.ucOtherSymbol, TUnicodeCategory.ucUnassigned);

{ The value of Digits hexadecimal digits of a table from At (from 0). }
function Hex(const Table: string; At, Digits: Integer): Integer;
var
  I, C: Integer;
begin
  Result := 0;
  for I := 1 to Digits do
  begin
    C := Ord(Table[At + I]);
    if C <= Ord('9') then
      Result := Result * 16 + C - Ord('0')
    else
      Result := Result * 16 + C - Ord('A') + 10;
  end;
end;

{ The last record of a table whose first code point is CodePoint or below it, -1 for none. }
function Run(const Table: string; RecordLength, CodePoint: Integer): Integer;
var
  Low, High, Middle: Integer;
begin
  Result := -1;
  Low := 0;
  High := Length(Table) div RecordLength - 1;
  while Low <= High do
  begin
    Middle := (Low + High) shr 1;
    if Hex(Table, Middle * RecordLength, 6) <= CodePoint then
    begin
      Result := Middle;
      Low := Middle + 1;
    end
    else
      High := Middle - 1;
  end;
end;

function GetUnicodeCategoryOf(CodePoint: Integer): TUnicodeCategory;
var
  Found: Integer;
begin
  Found := Run(Categories, CategoryRecord, CodePoint);
  if Found < 0 then
    Found := 0;
  Result := FromNet[Hex(Categories, Found * CategoryRecord + 6, 2)];
end;

{ A code point as a case table maps it: the run that may hold it, if it does; else itself. }
function MapCase(const Table: string; CodePoint: Integer): Integer;
var
  Found, At: Integer;
begin
  Found := Run(Table, CaseRecord, CodePoint);
  if Found < 0 then
    Exit(CodePoint);
  At := Found * CaseRecord;
  if (CodePoint > Hex(Table, At + 6, 6)) or ((CodePoint - Hex(Table, At, 6)) mod Hex(Table, At + 12, 1) <> 0) then
    Exit(CodePoint);
  Result := (CodePoint + Hex(Table, At + 13, 6)) and $FFFFFF;
end;

function ToLowerCodePoint(CodePoint: Integer): Integer;
begin
  if CodePoint < $80 then
  begin
    if (CodePoint >= Ord('A')) and (CodePoint <= Ord('Z')) then
      Result := CodePoint + 32
    else
      Result := CodePoint;
  end
  else
    Result := MapCase(Lower, CodePoint);
end;

function ToUpperCodePoint(CodePoint: Integer): Integer;
begin
  if CodePoint < $80 then
  begin
    if (CodePoint >= Ord('a')) and (CodePoint <= Ord('z')) then
      Result := CodePoint - 32
    else
      Result := CodePoint;
  end
  else
    Result := MapCase(Upper, CodePoint);
end;

{ A character's case as Windows maps it (LCMapStringW of the invariant locale, without linguistic casing), as dcc64
  37.0's TCharHelper maps it, its probes found, the same character for every UTF-16 code unit (TO-DO-PAS "Native Pascal:
  TCharHelper's ToUpper and ToLower of Every Character, as dcc64's"): of the 2,357 the tables map, 411 kept as they are
  (the micro sign, the long s, final sigma, the title case digraphs, the Kelvin and Ohm signs, Cherokee's and
  Georgian's letters of the later Unicode versions and others). }
const
  LOCALE_INVARIANT = $007F;
  LCMAP_LOWERCASE = $100;
  LCMAP_UPPERCASE = $200;

{$IFDEF POSIX}
function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
var
  I: Integer;
  C: Char;
begin
  if SourceCount < 0 then
  begin
    SourceCount := 0;
    while PChar(NativeUInt(Source) + NativeUInt(SourceCount) * 2)^ <> #0 do Inc(SourceCount);
  end;
  if (Dest <> nil) and (DestCount > 0) then
  begin
    for I := 0 to SourceCount - 1 do
    begin
      if I >= DestCount then Break;
      C := PChar(NativeUInt(Source) + NativeUInt(I) * 2)^;
      if ((Flags and LCMAP_UPPERCASE) <> 0) and (C >= 'a') and (C <= 'z') then
        C := Char(Ord(C) - 32)
      else if ((Flags and LCMAP_LOWERCASE) <> 0) and (C >= 'A') and (C <= 'Z') then
        C := Char(Ord(C) + 32);
      PChar(NativeUInt(Dest) + NativeUInt(I) * 2)^ := C;
    end;
  end;
  Result := SourceCount;
end;
{$ELSE}
function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'LCMapStringW';
{$ENDIF}

function WindowsCase(C: Char; Flags: Cardinal): Char;
begin
  if LCMapStringW(LOCALE_INVARIANT, Flags, @C, 1, @Result, 1) <> 1 then
    Result := C;
end;

{ A code point's numeric value, -1 for none: the run that may hold it gives its first code point's value, and one more
  for each code point after it in a run of steps. }
function NumericOf(CodePoint: Integer): Double;
var
  Found, At, Value: Integer;
  Bits: UInt64;
begin
  if CodePoint < $80 then
  begin
    if (CodePoint >= Ord('0')) and (CodePoint <= Ord('9')) then
      Exit(CodePoint - Ord('0'));
    Exit(-1);
  end;
  Found := Run(Numeric, NumericRecord, CodePoint);
  if Found < 0 then
    Exit(-1);
  At := Found * NumericRecord;
  if CodePoint > Hex(Numeric, At + 6, 6) then
    Exit(-1);
  Value := Hex(Numeric, At + 14, 2) * 16;
  Bits := (UInt64(Cardinal(Hex(NumericValues, Value, 8))) shl 32) or UInt64(Cardinal(Hex(NumericValues, Value + 8, 8)));
  Result := PDouble(@Bits)^;
  if Hex(Numeric, At + 13, 1) = 1 then
    Result := Result + (CodePoint - Hex(Numeric, At, 6));
end;

{ What dcc64 37.0's TCharHelper raises, as its probes show (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a
  String and a UCS4Char, and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"). }
const
  SStringIndexRange = 'String index out of range (%d).  Must be >= %d and <= %d';
  SLowSurrogateAlone = 'Low surrogate char without a preceding high surrogate char at index: %d. Check that the string '
    + 'is encoded properly';
  SHighSurrogateAlone = 'High surrogate char without a following low surrogate char at index: %d. Check that the string '
    + 'is encoded properly';
  SInvalidUtf32 = 'Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges';
  SInvalidHighSurrogate = 'A valid high surrogate character is >= $D800 and <= $DBFF';
  SInvalidLowSurrogate = 'A valid low surrogate character is >= $DC00 and <= $DFFF';

  LetterCategories = [TUnicodeCategory.ucLowercaseLetter, TUnicodeCategory.ucModifierLetter,
    TUnicodeCategory.ucOtherLetter, TUnicodeCategory.ucTitlecaseLetter, TUnicodeCategory.ucUppercaseLetter];
  NumberCategories = [TUnicodeCategory.ucDecimalNumber, TUnicodeCategory.ucLetterNumber, TUnicodeCategory.ucOtherNumber];
  PunctuationCategories = [TUnicodeCategory.ucConnectPunctuation, TUnicodeCategory.ucDashPunctuation,
    TUnicodeCategory.ucClosePunctuation, TUnicodeCategory.ucFinalPunctuation, TUnicodeCategory.ucInitialPunctuation,
    TUnicodeCategory.ucOtherPunctuation, TUnicodeCategory.ucOpenPunctuation];
  SeparatorCategories = [TUnicodeCategory.ucLineSeparator, TUnicodeCategory.ucParagraphSeparator,
    TUnicodeCategory.ucSpaceSeparator];
  SymbolCategories = [TUnicodeCategory.ucCurrencySymbol, TUnicodeCategory.ucModifierSymbol,
    TUnicodeCategory.ucMathSymbol, TUnicodeCategory.ucOtherSymbol];

{ A code point's category, ucUnassigned beyond Unicode. }
function CategoryOf(C: UCS4Char): TUnicodeCategory;
begin
  if C > $10FFFF then
    Result := TUnicodeCategory.ucUnassigned
  else
    Result := GetUnicodeCategoryOf(C);
end;

function WhiteSpaceOf(C: UCS4Char): Boolean;
begin
  Result := (C >= 9) and (C <= 13) or (C = $85) or (CategoryOf(C) in SeparatorCategories);
end;

function NumericValueOf(C: UCS4Char): Double;
begin
  if C > $10FFFF then
    Result := -1
  else
    Result := NumericOf(C);
end;

function HighSurrogateOf(C: UCS4Char): Boolean;
begin
  Result := (C >= $D800) and (C <= $DBFF);
end;

function LowSurrogateOf(C: UCS4Char): Boolean;
begin
  Result := (C >= $DC00) and (C <= $DFFF);
end;

function PairCode(High, Low: Char): UCS4Char;
begin
  Result := (Cardinal(Ord(High)) - $D800) shl 10 + (Cardinal(Ord(Low)) - $DC00) + $10000;
end;

{ A character in its case as Windows maps it; ASCII's as the tables map it, the same. }
function CharCase(C: Char; Flags: Cardinal): Char;
begin
  if Ord(C) >= $80 then
    Result := WindowsCase(C, Flags)
  else if Flags = LCMAP_UPPERCASE then
    Result := Char(ToUpperCodePoint(Ord(C)))
  else
    Result := Char(ToLowerCodePoint(Ord(C)));
end;

{ A code point in its case as dcc64 37.0's TCharHelper maps it: one of 16 bits as its character, another as Windows maps
  its pair (LCMapStringW of the two characters); EArgumentOutOfRangeException beyond Unicode. }
function CaseOf(C: UCS4Char; Flags: Cardinal): UCS4Char;
var
  Pair, Mapped: array[0..1] of Char;
begin
  if C > $10FFFF then
    raise EArgumentOutOfRangeException.Create(SInvalidUtf32);
  if C <= $FFFF then
    Exit(Ord(CharCase(Char(C), Flags)));
  Pair[0] := Char($D800 + (C - $10000) shr 10);
  Pair[1] := Char($DC00 + (C - $10000) and $3FF);
  if (LCMapStringW(LOCALE_INVARIANT, Flags, @Pair[0], 2, @Mapped[0], 2) = 2) and HighSurrogateOf(Ord(Mapped[0]))
    and LowSurrogateOf(Ord(Mapped[1])) then
    Result := PairCode(Mapped[0], Mapped[1])
  else
    Result := C;
end;

{ A string's characters in their case as Windows maps them, a pair's code point too (LCMapStringW of the whole string), as
  dcc64 37.0's TCharHelper.ToUpper and ToLower of a string. }
function StringCase(const S: string; Flags: Cardinal): string;
var
  I: Integer;
begin
  SetLength(Result, Length(S));
  if (S <> '') and (LCMapStringW(LOCALE_INVARIANT, Flags, PChar(S), Length(S), PChar(Result), Length(S)) <> Length(S))
    then
    for I := 1 to Length(S) do
      Result[I] := CharCase(S[I], Flags);
end;

{ EArgumentOutOfRangeException where Index, from First, is not one of the string's characters. }
procedure CheckIndex(const S: string; Index, First: Integer);
begin
  if (Index < First) or (Index > Length(S) - 1 + First) then
    raise EArgumentOutOfRangeException.CreateFmt(SStringIndexRange, [Index, First, Length(S) - 1 + First]);
end;

{ The string's character at its Index from First. }
function CharAt(const S: string; Index, First: Integer): Char;
begin
  CheckIndex(S, Index, First);
  Result := S[Index - First + 1];
end;

{ An Index from 1 checked, and the one from 0 of its character. }
function IndexFrom1(const S: string; Index: Integer): Integer;
begin
  CheckIndex(S, Index, 1);
  Result := Index - 1;
end;

{ The code point at a string's Index from 0 and its characters' count, as dcc64 37.0's TCharHelper reads it: a pair's,
  EArgumentOutOfRangeException at a low surrogate (one after a high one too) and at a high one without a low one after
  it. }
function CodePointAt(const S: string; Index: Integer; out CharLength: Integer): UCS4Char;
var
  C: Char;
begin
  C := CharAt(S, Index, 0);
  if HighSurrogateOf(Ord(C)) then
  begin
    if (Index + 1 >= Length(S)) or not LowSurrogateOf(Ord(S[Index + 2])) then
      raise EArgumentOutOfRangeException.CreateFmt(SHighSurrogateAlone, [Index]);
    Result := PairCode(C, S[Index + 2]);
    CharLength := 2;
  end
  else if LowSurrogateOf(Ord(C)) then
    raise EArgumentOutOfRangeException.CreateFmt(SLowSurrogateAlone, [Index])
  else
  begin
    Result := Ord(C);
    CharLength := 1;
  end;
end;

function CodePointOf(const S: string; Index: Integer): UCS4Char;
var
  CharLength: Integer;
begin
  Result := CodePointAt(S, Index, CharLength);
end;

{ TCharHelper }

class function TCharHelper.ConvertFromUtf32(C: UCS4Char): string;
begin
  if (C > $10FFFF) or (C >= $D800) and (C <= $DFFF) then
    raise EArgumentOutOfRangeException.Create(SInvalidUtf32);
  if C < $10000 then
    Result := Char(C)
  else
    Result := Char($D800 + (C - $10000) shr 10) + Char($DC00 + (C - $10000) and $3FF);
end;

class function TCharHelper.ConvertToUtf32(const S: string; Index: Integer): UCS4Char;
begin
  Result := CodePointOf(S, Index);
end;

class function TCharHelper.ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char;
begin
  Result := CodePointAt(S, Index, CharLength);
end;

class function TCharHelper.ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char;
begin
  if not HighSurrogateOf(Ord(HighSurrogate)) then
    raise EArgumentOutOfRangeException.Create(SInvalidHighSurrogate);
  if not LowSurrogateOf(Ord(LowSurrogate)) then
    raise EArgumentOutOfRangeException.Create(SInvalidLowSurrogate);
  Result := PairCode(HighSurrogate, LowSurrogate);
end;

class function TCharHelper.GetNumericValue(const S: string; Index: Integer): Double;
begin
  Result := NumericValueOf(CodePointOf(S, Index));
end;

class function TCharHelper.GetNumericValue(C: UCS4Char): Double;
begin
  Result := NumericValueOf(C);
end;

class function TCharHelper.GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory;
begin
  Result := CategoryOf(CodePointOf(S, Index));
end;

class function TCharHelper.GetUnicodeCategory(C: UCS4Char): TUnicodeCategory;
begin
  Result := CategoryOf(C);
end;

class function TCharHelper.IsControl(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) = TUnicodeCategory.ucControl;
end;

class function TCharHelper.IsControl(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) = TUnicodeCategory.ucControl;
end;

class function TCharHelper.IsDefined(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) <> TUnicodeCategory.ucUnassigned;
end;

class function TCharHelper.IsDefined(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) <> TUnicodeCategory.ucUnassigned;
end;

class function TCharHelper.IsDigit(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) = TUnicodeCategory.ucDecimalNumber;
end;

class function TCharHelper.IsDigit(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) = TUnicodeCategory.ucDecimalNumber;
end;

class function TCharHelper.IsHighSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := HighSurrogateOf(Ord(CharAt(S, Index, 0)));
end;

class function TCharHelper.IsHighSurrogate(C: UCS4Char): Boolean;
begin
  Result := HighSurrogateOf(C);
end;

class function TCharHelper.IsInArray(const S: string; Index: Integer; const SomeChars: array of Char): Boolean;
begin
  Result := CharAt(S, Index, 0).IsInArray(SomeChars);
end;

class function TCharHelper.IsLetter(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in LetterCategories;
end;

class function TCharHelper.IsLetter(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in LetterCategories;
end;

class function TCharHelper.IsLetterOrDigit(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in LetterCategories + [TUnicodeCategory.ucDecimalNumber];
end;

class function TCharHelper.IsLetterOrDigit(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in LetterCategories + [TUnicodeCategory.ucDecimalNumber];
end;

class function TCharHelper.IsLower(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) = TUnicodeCategory.ucLowercaseLetter;
end;

class function TCharHelper.IsLower(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) = TUnicodeCategory.ucLowercaseLetter;
end;

class function TCharHelper.IsLowSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := LowSurrogateOf(Ord(CharAt(S, Index, 0)));
end;

class function TCharHelper.IsLowSurrogate(C: UCS4Char): Boolean;
begin
  Result := LowSurrogateOf(C);
end;

class function TCharHelper.IsNumber(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in NumberCategories;
end;

class function TCharHelper.IsNumber(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in NumberCategories;
end;

class function TCharHelper.IsPunctuation(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in PunctuationCategories;
end;

class function TCharHelper.IsPunctuation(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in PunctuationCategories;
end;

class function TCharHelper.IsSeparator(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in SeparatorCategories;
end;

class function TCharHelper.IsSeparator(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in SeparatorCategories;
end;

class function TCharHelper.IsSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSurrogate(UCS4Char(Ord(CharAt(S, Index, 0))));
end;

class function TCharHelper.IsSurrogate(C: UCS4Char): Boolean;
begin
  Result := (C >= $D800) and (C <= $DFFF);
end;

class function TCharHelper.IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean;
begin
  Result := HighSurrogateOf(Ord(HighSurrogate)) and LowSurrogateOf(Ord(LowSurrogate));
end;

{ Whether a high surrogate at Index from 0 and a low one after it are a pair; EArgumentOutOfRangeException only where
  Index is not the string's, as dcc64 37.0's. }
class function TCharHelper.IsSurrogatePair(const S: string; Index: Integer): Boolean;
begin
  CheckIndex(S, Index, 0);
  Result := (Index + 1 < Length(S)) and HighSurrogateOf(Ord(S[Index + 1])) and LowSurrogateOf(Ord(S[Index + 2]));
end;

class function TCharHelper.IsSymbol(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) in SymbolCategories;
end;

class function TCharHelper.IsSymbol(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) in SymbolCategories;
end;

class function TCharHelper.IsUpper(const S: string; Index: Integer): Boolean;
begin
  Result := CategoryOf(CodePointOf(S, Index)) = TUnicodeCategory.ucUppercaseLetter;
end;

class function TCharHelper.IsUpper(C: UCS4Char): Boolean;
begin
  Result := CategoryOf(C) = TUnicodeCategory.ucUppercaseLetter;
end;

class function TCharHelper.IsWhiteSpace(const S: string; Index: Integer): Boolean;
begin
  Result := WhiteSpaceOf(CodePointOf(S, Index));
end;

class function TCharHelper.IsWhiteSpace(C: UCS4Char): Boolean;
begin
  Result := WhiteSpaceOf(C);
end;

class function TCharHelper.ToLower(const S: string): string;
begin
  Result := StringCase(S, LCMAP_LOWERCASE);
end;

class function TCharHelper.ToLower(C: UCS4Char): UCS4Char;
begin
  Result := CaseOf(C, LCMAP_LOWERCASE);
end;

class function TCharHelper.ToUpper(const S: string): string;
begin
  Result := StringCase(S, LCMAP_UPPERCASE);
end;

class function TCharHelper.ToUpper(C: UCS4Char): UCS4Char;
begin
  Result := CaseOf(C, LCMAP_UPPERCASE);
end;

function TCharHelper.GetNumericValue: Double;
begin
  Result := NumericOf(Ord(Self));
end;

function TCharHelper.GetUnicodeCategory: TUnicodeCategory;
begin
  Result := GetUnicodeCategoryOf(Ord(Self));
end;

function TCharHelper.IsControl: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) = TUnicodeCategory.ucControl;
end;

function TCharHelper.IsDefined: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) <> TUnicodeCategory.ucUnassigned;
end;

function TCharHelper.IsDigit: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) = TUnicodeCategory.ucDecimalNumber;
end;

function TCharHelper.IsHighSurrogate: Boolean;
begin
  Result := HighSurrogateOf(Ord(Self));
end;

function TCharHelper.IsInArray(const SomeChars: array of Char): Boolean;
var
  I: Integer;
begin
  for I := 0 to High(SomeChars) do
    if SomeChars[I] = Self then
      Exit(True);
  Result := False;
end;

function TCharHelper.IsLetter: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in LetterCategories;
end;

function TCharHelper.IsLetterOrDigit: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in LetterCategories + [TUnicodeCategory.ucDecimalNumber];
end;

function TCharHelper.IsLower: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) = TUnicodeCategory.ucLowercaseLetter;
end;

function TCharHelper.IsLowSurrogate: Boolean;
begin
  Result := LowSurrogateOf(Ord(Self));
end;

function TCharHelper.IsNumber: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in NumberCategories;
end;

function TCharHelper.IsPunctuation: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in PunctuationCategories;
end;

function TCharHelper.IsSeparator: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in SeparatorCategories;
end;

function TCharHelper.IsSurrogate: Boolean;
begin
  Result := (Self >= MinSurrogate) and (Self <= MaxSurrogate);
end;

function TCharHelper.IsSymbol: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) in SymbolCategories;
end;

function TCharHelper.IsUpper: Boolean;
begin
  Result := GetUnicodeCategoryOf(Ord(Self)) = TUnicodeCategory.ucUppercaseLetter;
end;

function TCharHelper.IsWhiteSpace: Boolean;
begin
  Result := WhiteSpaceOf(Ord(Self));
end;

function TCharHelper.ToLower: Char;
begin
  Result := CharCase(Self, LCMAP_LOWERCASE);
end;

function TCharHelper.ToUpper: Char;
begin
  Result := CharCase(Self, LCMAP_UPPERCASE);
end;

function TCharHelper.ToUCS4Char: UCS4Char;
begin
  Result := Ord(Self);
end;

{ TCharacter: TCharHelper's class functions and its character's methods; a string's Index from 1. }

class function TCharacter.ConvertFromUtf32(C: UCS4Char): string;
begin
  Result := Char.ConvertFromUtf32(C);
end;

class function TCharacter.ConvertToUtf32(const S: string; Index: Integer): UCS4Char;
begin
  Result := Char.ConvertToUtf32(S, Index - 1);
end;

class function TCharacter.ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char;
begin
  Result := Char.ConvertToUtf32(S, IndexFrom1(S, Index), CharLength);
end;

class function TCharacter.ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char;
begin
  Result := Char.ConvertToUtf32(HighSurrogate, LowSurrogate);
end;

class function TCharacter.GetNumericValue(C: Char): Double;
begin
  Result := C.GetNumericValue;
end;

class function TCharacter.GetNumericValue(const S: string; Index: Integer): Double;
begin
  Result := Char.GetNumericValue(S, IndexFrom1(S, Index));
end;

class function TCharacter.GetNumericValue(C: UCS4Char): Double;
begin
  Result := Char.GetNumericValue(C);
end;

class function TCharacter.GetUnicodeCategory(C: Char): TUnicodeCategory;
begin
  Result := C.GetUnicodeCategory;
end;

class function TCharacter.GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory;
begin
  Result := Char.GetUnicodeCategory(S, IndexFrom1(S, Index));
end;

class function TCharacter.GetUnicodeCategory(C: UCS4Char): TUnicodeCategory;
begin
  Result := Char.GetUnicodeCategory(C);
end;

class function TCharacter.IsControl(C: Char): Boolean;
begin
  Result := C.IsControl;
end;

class function TCharacter.IsControl(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsControl(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsControl(C: UCS4Char): Boolean;
begin
  Result := Char.IsControl(C);
end;

class function TCharacter.IsDefined(C: Char): Boolean;
begin
  Result := C.IsDefined;
end;

class function TCharacter.IsDefined(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsDefined(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsDefined(C: UCS4Char): Boolean;
begin
  Result := Char.IsDefined(C);
end;

class function TCharacter.IsDigit(C: Char): Boolean;
begin
  Result := C.IsDigit;
end;

class function TCharacter.IsDigit(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsDigit(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsDigit(C: UCS4Char): Boolean;
begin
  Result := Char.IsDigit(C);
end;

class function TCharacter.IsHighSurrogate(C: Char): Boolean;
begin
  Result := C.IsHighSurrogate;
end;

class function TCharacter.IsHighSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsHighSurrogate(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsHighSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsHighSurrogate(C);
end;

class function TCharacter.IsLetter(C: Char): Boolean;
begin
  Result := C.IsLetter;
end;

class function TCharacter.IsLetter(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLetter(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsLetter(C: UCS4Char): Boolean;
begin
  Result := Char.IsLetter(C);
end;

class function TCharacter.IsLetterOrDigit(C: Char): Boolean;
begin
  Result := C.IsLetterOrDigit;
end;

class function TCharacter.IsLetterOrDigit(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLetterOrDigit(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsLetterOrDigit(C: UCS4Char): Boolean;
begin
  Result := Char.IsLetterOrDigit(C);
end;

class function TCharacter.IsLower(C: Char): Boolean;
begin
  Result := C.IsLower;
end;

class function TCharacter.IsLower(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLower(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsLower(C: UCS4Char): Boolean;
begin
  Result := Char.IsLower(C);
end;

class function TCharacter.IsLowSurrogate(C: Char): Boolean;
begin
  Result := C.IsLowSurrogate;
end;

class function TCharacter.IsLowSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLowSurrogate(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsLowSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsLowSurrogate(C);
end;

class function TCharacter.IsNumber(C: Char): Boolean;
begin
  Result := C.IsNumber;
end;

class function TCharacter.IsNumber(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsNumber(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsNumber(C: UCS4Char): Boolean;
begin
  Result := Char.IsNumber(C);
end;

class function TCharacter.IsPunctuation(C: Char): Boolean;
begin
  Result := C.IsPunctuation;
end;

class function TCharacter.IsPunctuation(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsPunctuation(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsPunctuation(C: UCS4Char): Boolean;
begin
  Result := Char.IsPunctuation(C);
end;

class function TCharacter.IsSeparator(C: Char): Boolean;
begin
  Result := C.IsSeparator;
end;

class function TCharacter.IsSeparator(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSeparator(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsSeparator(C: UCS4Char): Boolean;
begin
  Result := Char.IsSeparator(C);
end;

class function TCharacter.IsSurrogate(C: Char): Boolean;
begin
  Result := C.IsSurrogate;
end;

class function TCharacter.IsSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSurrogate(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsSurrogate(C);
end;

class function TCharacter.IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean;
begin
  Result := Char.IsSurrogatePair(HighSurrogate, LowSurrogate);
end;

class function TCharacter.IsSurrogatePair(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSurrogatePair(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsSymbol(C: Char): Boolean;
begin
  Result := C.IsSymbol;
end;

class function TCharacter.IsSymbol(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSymbol(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsSymbol(C: UCS4Char): Boolean;
begin
  Result := Char.IsSymbol(C);
end;

class function TCharacter.IsUpper(C: Char): Boolean;
begin
  Result := C.IsUpper;
end;

class function TCharacter.IsUpper(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsUpper(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsUpper(C: UCS4Char): Boolean;
begin
  Result := Char.IsUpper(C);
end;

class function TCharacter.IsWhiteSpace(C: Char): Boolean;
begin
  Result := C.IsWhiteSpace;
end;

class function TCharacter.IsWhiteSpace(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsWhiteSpace(S, IndexFrom1(S, Index));
end;

class function TCharacter.IsWhiteSpace(C: UCS4Char): Boolean;
begin
  Result := Char.IsWhiteSpace(C);
end;

class function TCharacter.ToLower(C: Char): Char;
begin
  Result := C.ToLower;
end;

class function TCharacter.ToLower(const S: string): string;
begin
  Result := Char.ToLower(S);
end;

class function TCharacter.ToLower(C: UCS4Char): UCS4Char;
begin
  Result := Char.ToLower(C);
end;

class function TCharacter.ToUpper(C: Char): Char;
begin
  Result := C.ToUpper;
end;

class function TCharacter.ToUpper(const S: string): string;
begin
  Result := Char.ToUpper(S);
end;

class function TCharacter.ToUpper(C: UCS4Char): UCS4Char;
begin
  Result := Char.ToUpper(C);
end;

{ The deprecated routines, as TCharacter's class functions of their names. }

function ConvertFromUtf32(C: UCS4Char): string;
begin
  Result := Char.ConvertFromUtf32(C);
end;

function ConvertToUtf32(const S: string; Index: Integer): UCS4Char;
begin
  Result := Char.ConvertToUtf32(S, IndexFrom1(S, Index));
end;

function ConvertToUtf32(const S: string; Index: Integer; out CharLength: Integer): UCS4Char;
begin
  Result := Char.ConvertToUtf32(S, IndexFrom1(S, Index), CharLength);
end;

function ConvertToUtf32(const HighSurrogate, LowSurrogate: Char): UCS4Char;
begin
  Result := Char.ConvertToUtf32(HighSurrogate, LowSurrogate);
end;

function GetNumericValue(C: Char): Double;
begin
  Result := C.GetNumericValue;
end;

function GetNumericValue(const S: string; Index: Integer): Double;
begin
  Result := Char.GetNumericValue(S, IndexFrom1(S, Index));
end;

function GetNumericValue(C: UCS4Char): Double;
begin
  Result := Char.GetNumericValue(C);
end;

function GetUnicodeCategory(C: Char): TUnicodeCategory;
begin
  Result := C.GetUnicodeCategory;
end;

function GetUnicodeCategory(const S: string; Index: Integer): TUnicodeCategory;
begin
  Result := Char.GetUnicodeCategory(S, IndexFrom1(S, Index));
end;

function GetUnicodeCategory(C: UCS4Char): TUnicodeCategory;
begin
  Result := Char.GetUnicodeCategory(C);
end;

function IsControl(C: Char): Boolean;
begin
  Result := C.IsControl;
end;

function IsControl(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsControl(S, IndexFrom1(S, Index));
end;

function IsControl(C: UCS4Char): Boolean;
begin
  Result := Char.IsControl(C);
end;

function IsDefined(C: Char): Boolean;
begin
  Result := C.IsDefined;
end;

function IsDefined(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsDefined(S, IndexFrom1(S, Index));
end;

function IsDefined(C: UCS4Char): Boolean;
begin
  Result := Char.IsDefined(C);
end;

function IsDigit(C: Char): Boolean;
begin
  Result := C.IsDigit;
end;

function IsDigit(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsDigit(S, IndexFrom1(S, Index));
end;

function IsDigit(C: UCS4Char): Boolean;
begin
  Result := Char.IsDigit(C);
end;

function IsHighSurrogate(C: Char): Boolean;
begin
  Result := C.IsHighSurrogate;
end;

function IsHighSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsHighSurrogate(S, IndexFrom1(S, Index));
end;

function IsHighSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsHighSurrogate(C);
end;

function IsLetter(C: Char): Boolean;
begin
  Result := C.IsLetter;
end;

function IsLetter(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLetter(S, IndexFrom1(S, Index));
end;

function IsLetter(C: UCS4Char): Boolean;
begin
  Result := Char.IsLetter(C);
end;

function IsLetterOrDigit(C: Char): Boolean;
begin
  Result := C.IsLetterOrDigit;
end;

function IsLetterOrDigit(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLetterOrDigit(S, IndexFrom1(S, Index));
end;

function IsLetterOrDigit(C: UCS4Char): Boolean;
begin
  Result := Char.IsLetterOrDigit(C);
end;

function IsLower(C: Char): Boolean;
begin
  Result := C.IsLower;
end;

function IsLower(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLower(S, IndexFrom1(S, Index));
end;

function IsLower(C: UCS4Char): Boolean;
begin
  Result := Char.IsLower(C);
end;

function IsLowSurrogate(C: Char): Boolean;
begin
  Result := C.IsLowSurrogate;
end;

function IsLowSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsLowSurrogate(S, IndexFrom1(S, Index));
end;

function IsLowSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsLowSurrogate(C);
end;

function IsNumber(C: Char): Boolean;
begin
  Result := C.IsNumber;
end;

function IsNumber(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsNumber(S, IndexFrom1(S, Index));
end;

function IsNumber(C: UCS4Char): Boolean;
begin
  Result := Char.IsNumber(C);
end;

function IsPunctuation(C: Char): Boolean;
begin
  Result := C.IsPunctuation;
end;

function IsPunctuation(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsPunctuation(S, IndexFrom1(S, Index));
end;

function IsPunctuation(C: UCS4Char): Boolean;
begin
  Result := Char.IsPunctuation(C);
end;

function IsSeparator(C: Char): Boolean;
begin
  Result := C.IsSeparator;
end;

function IsSeparator(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSeparator(S, IndexFrom1(S, Index));
end;

function IsSeparator(C: UCS4Char): Boolean;
begin
  Result := Char.IsSeparator(C);
end;

function IsSurrogate(C: Char): Boolean;
begin
  Result := C.IsSurrogate;
end;

function IsSurrogate(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSurrogate(S, IndexFrom1(S, Index));
end;

function IsSurrogate(C: UCS4Char): Boolean;
begin
  Result := Char.IsSurrogate(C);
end;

function IsSurrogatePair(const HighSurrogate, LowSurrogate: Char): Boolean;
begin
  Result := Char.IsSurrogatePair(HighSurrogate, LowSurrogate);
end;

function IsSurrogatePair(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSurrogatePair(S, IndexFrom1(S, Index));
end;

function IsSymbol(C: Char): Boolean;
begin
  Result := C.IsSymbol;
end;

function IsSymbol(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsSymbol(S, IndexFrom1(S, Index));
end;

function IsSymbol(C: UCS4Char): Boolean;
begin
  Result := Char.IsSymbol(C);
end;

function IsUpper(C: Char): Boolean;
begin
  Result := C.IsUpper;
end;

function IsUpper(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsUpper(S, IndexFrom1(S, Index));
end;

function IsUpper(C: UCS4Char): Boolean;
begin
  Result := Char.IsUpper(C);
end;

function IsWhiteSpace(C: Char): Boolean;
begin
  Result := C.IsWhiteSpace;
end;

function IsWhiteSpace(const S: string; Index: Integer): Boolean;
begin
  Result := Char.IsWhiteSpace(S, IndexFrom1(S, Index));
end;

function IsWhiteSpace(C: UCS4Char): Boolean;
begin
  Result := Char.IsWhiteSpace(C);
end;

function ToLower(C: Char): Char;
begin
  Result := C.ToLower;
end;

function ToLower(const S: string): string;
begin
  Result := Char.ToLower(S);
end;

function ToLower(C: UCS4Char): UCS4Char;
begin
  Result := Char.ToLower(C);
end;

function ToUpper(C: Char): Char;
begin
  Result := C.ToUpper;
end;

function ToUpper(const S: string): string;
begin
  Result := Char.ToUpper(S);
end;

function ToUpper(C: UCS4Char): UCS4Char;
begin
  Result := Char.ToUpper(C);
end;

end.
