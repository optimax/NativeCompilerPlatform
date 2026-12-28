unit System.SysUtils;

{ Delphi's System.SysUtils, as far as Native Pascal has it so far: FreeAndNil (TO-DO-PAS "Native Pascal: Classes"),
  Exception, the run-time library's exception classes and Abort (TO-DO-PAS "Native Pascal: Exceptions"), and the helpers
  of string and Integer with the conversions they use (TO-DO-PAS "Native Pascal: Helpers"), and the reference to types
  of anonymous methods (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers"), and the conversions between
  numbers and text, Format, the routines of strings and of file names, the encodings, and the files' routines (TO-DO-PAS "Native Pascal: The Run-Time Library"). Where a program
  uses this unit, the compiler raises its classes where an operation fails (EDivByZero, ERangeError, EIntOverflow,
  EInvalidCast, EAccessViolation, EArgumentOutOfRangeException) and where an abstract method is called (EAbstractError),
  and an exception the program does not handle ends it through _UnhandledException. TO-DO-PAS "Native Pascal: The
  Run-Time Library" writes the rest. Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's
  run-time libraries. }

interface

{ Winapi.Windows for TSystemTime (DateTimeToSystemTime), UINT and HMODULE, as Delphi's SysUtils uses it in its interface
  (TO-DO-PAS "Native Pascal: System.SysUtils for the VCL"). }
uses
{$IFDEF MSWINDOWS}
  Winapi.Windows;
{$ELSE}
  System.Types;
{$ENDIF}

{$IFDEF POSIX}
type
  UINT = Cardinal;
  LCID = Cardinal;
  HMODULE = NativeUInt;
  PHMODULE = ^HMODULE;
  DWORD = Cardinal;
  BOOL = LongBool;
  TSystemTime = record
    wYear: Word;
    wMonth: Word;
    wDayOfWeek: Word;
    wDay: Word;
    wHour: Word;
    wMinute: Word;
    wSecond: Word;
    wMilliseconds: Word;
  end;
  PSystemTime = ^TSystemTime;
{$ENDIF}

type
  { The root of the run-time library's exceptions: a message, also from a resource string (CreateRes and CreateResFmt: a
    TResStringRec's, or LoadStr's of the program's string table), and a help context; GetBaseException the exception
    itself, as Native Pascal's have no inner exception. Delphi's stack information (TO-DO-PAS "npas: -g and the Unhandled
    Exception's Frames"): as an exception is raised (not by raise; in a handler), RaisingException asks
    GetExceptionStackInfoProc, where a program has set it, for what StackInfo then holds, letting CleanUpStackInfoProc have
    what it held, and StackTrace is GetStackInfoStringProc's text of it, where a program has set that; none is set by the
    run-time library, so StackTrace is empty and StackInfo nil, as with Delphi's. Its own frames, those where it was first
    raised, which an unhandled exception's report writes, are kept apart (FFrames). }
  Exception = class(TObject)
  private
    FMessage: string;
    FInnerException: Exception;
    FHelpContext: Integer;
    FStackInfo: Pointer;
    FFrames: Pointer;
  protected
    function GetMessage: string; virtual;
    function GetStackTrace: string;
    procedure RaisingException(P: PExceptionRecord); virtual;
  public
    constructor Create(const Msg: string);
    constructor CreateFmt(const Msg: string; const Args: array of const);
    constructor CreateRes(Ident: NativeUInt); overload;
    constructor CreateRes(ResStringRec: PResStringRec); overload;
    constructor CreateResFmt(Ident: NativeUInt; const Args: array of const); overload;
    constructor CreateResFmt(ResStringRec: PResStringRec; const Args: array of const); overload;
    constructor CreateHelp(const Msg: string; AHelpContext: Integer);
    destructor Destroy; override;
    function GetBaseException: Exception; virtual;
    function ToString: string; override;
    class var
      GetExceptionStackInfoProc: function(P: PExceptionRecord): Pointer;
      GetStackInfoStringProc: function(Info: Pointer): string;
      CleanUpStackInfoProc: procedure(Info: Pointer);
    property BaseException: Exception read GetBaseException;
    property HelpContext: Integer read FHelpContext write FHelpContext;
    property InnerException: Exception read FInnerException;
    property Message: string read GetMessage write FMessage;
    property StackTrace: string read GetStackTrace;
    property StackInfo: Pointer read FStackInfo;
  end;

  ExceptClass = class of Exception;

  EAbort = class(Exception);
  EHeapException = class(Exception);
  EOutOfMemory = class(EHeapException);
  EInvalidPointer = class(EHeapException);
  EExternal = class(Exception)
  private
    FRecord: TExceptionRecord;
  public
    ExceptionRecord: PExceptionRecord;
  end;
  EIntError = class(EExternal);
  EDivByZero = class(EIntError);
  ERangeError = class(EIntError);
  EIntOverflow = class(EIntError);
  EMathError = class(EExternal);
  EInvalidOp = class(EMathError);
  EZeroDivide = class(EMathError);
  EOverflow = class(EMathError);
  EUnderflow = class(EMathError);
  EAccessViolation = class(EExternal);
  EStackOverflow = class(EExternal);
  { What System's Error raises for rePrivInstruction, reControlBreak and reExternalException, as dcc64 37.0's (TO-DO-PAS
    "Native Pascal: System Routines npas Lacks"); ENoMonitorSupportException and EObjectDisposed for reNoMonitorSupport and
    reObjectDisposed. }
  EPrivilege = class(EExternal);
  EControlC = class(EExternal);
  EExternalException = class(EExternal);
  EInvalidCast = class(Exception);
  { A variant's conversion or operation that fails; System.Variants' classes descend from it (TO-DO-PAS "Native Pascal: Variants"). }
  EVariantError = class(Exception);
  EConvertError = class(Exception);
  EAbstractError = class(Exception);
  EAssertionFailed = class(Exception);
  EArgumentException = class(Exception);
  EArgumentOutOfRangeException = class(EArgumentException);
  EArgumentNilException = class(EArgumentException);
  { The construction of a class that is not to be constructed so (System.Classes' TBaseAsyncResult without a context). }
  ENoConstructException = class(Exception);
  ENotImplemented = class(Exception);
  ENotSupportedException = class(Exception);
  EOperationCancelled = class(Exception);
  EInvalidOpException = class(Exception);
  EIntfCastError = class(Exception);
  { A safecall method's failure where nothing set SafeCallErrorProc (System.Win.ComObj sets it to raise EOleSysError). }
  ESafecallException = class(Exception);
  { The exception of a list's or a collection's operation that fails (Generics.Collections: a key not found, a key
    added twice, a stack or a queue popped empty). }
  EListError = class(Exception);

  { A call of Windows' that failed, and its error code (RaiseLastOSError). }
  EOSError = class(Exception)
  public
    ErrorCode: Cardinal;
  end;

  { An encoding given an index or a count outside its bytes. }
  EEncodingError = class(Exception);

  { A file's routine's I/O error under $I+ (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), as Delphi's: its
    code, the one IOResult gives under $I-, and Delphi's message of it. }
  { TMonitor's (TO-DO-PAS "Native Pascal: Threads"): Exit, Wait, Pulse or PulseAll of an object's monitor the thread
    does not hold. }
  EMonitor = class(Exception);
  EMonitorLockException = class(EMonitor);
  ENoMonitorSupportException = class(EMonitor);
  EObjectDisposed = class(Exception);

  { An error of input or output: Windows' error code, and the path it concerns, which Create and CreateRes with a path
    add to the message on a line of its own, in brackets, as Delphi 13's (TO-DO-PAS "Native Pascal: System.IOUtils'
    Errors as Delphi 13 Raises Them"). }
  EInOutError = class(Exception)
  public
    ErrorCode: Integer;
    Path: string;
    constructor Create(const Msg, Path: string); overload;
    constructor CreateRes(ResStringRec: PResStringRec; const Path: string); overload;
  end;

  { A file, a folder or a path that is not there or is too long (System.IOUtils), each an EInOutError, as Delphi's. }
  EFileNotFoundException = class(EInOutError);
  EDirectoryNotFoundException = class(EInOutError);
  EPathTooLongException = class(EInOutError);

  { An argument of System.IOUtils that is no path, file name or search pattern, with the path it concerns as
    EInOutError's. }
  EInOutArgumentException = class(EArgumentException)
  public
    Path: string;
    constructor Create(const Msg, Path: string); overload;
    constructor CreateRes(ResStringRec: PResStringRec; const Path: string); overload;
  end;

  { An array of bytes, as Delphi's; and a pointer to bytes indexed as an array (TO-DO-PAS "Native Pascal: System's and
    System.Types' Declarations for Delphi's Windows Units"), as Delphi's. }
  TBytes = TArray<Byte>;
  TByteArray = array[0..32767] of Byte;
  PByteArray = ^TByteArray;

  { Text's encodings, as Delphi's TEncoding: a string's characters as bytes (GetBytes), bytes as a string's characters
    (GetString), and the bytes that begin a file of the encoding where it names itself (GetPreamble). ANSI and Default
    are Windows' ANSI code page's, ASCII 7-bit ASCII's (another character as Windows maps it, an e for an é, a
    question mark where it has nothing near), UTF8 UTF-8's (its preamble
    EF BB BF), Unicode UTF-16's, little-endian (FF FE), and BigEndianUnicode UTF-16's, big-endian (FE FF): objects the
    unit keeps and frees, which a program does not free (IsStandardEncoding); GetEncoding and Clone make one the program
    frees. GetBufferEncoding: the encoding whose preamble a buffer begins with, or the default, and the preamble's
    length. Bytes that are not UTF-8 raise EEncodingError where UTF8 (TUTF8Encoding) decodes them, GetString and
    GetChars, and give 0 from GetCharCount, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Bytes That Are Not UTF-8 Decoded
    as UTF-8, as dcc64"). }
  TEncoding = class
  private
    class function GetANSI: TEncoding; static;
    class function GetASCII: TEncoding; static;
    class function GetBigEndianUnicode: TEncoding; static;
    class function GetDefault: TEncoding; static;
    class function GetUnicode: TEncoding; static;
    class function GetUTF8: TEncoding; static;
  protected
    function GetCodePage: Cardinal; virtual; abstract;
    function EncodeChars(const S: string): TBytes; virtual; abstract;
    function DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string; virtual; abstract;
    { The count of characters ByteCount bytes from ByteIndex give, 0 where they are not the encoding's: DecodeBytes'
      length, 0 where it raises EEncodingError. }
    function CountChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer; virtual;
  public
    { Bytes of Source's encoding as Destination's: all of them, or Count from StartIndex, which GetString checks (TO-DO-PAS
      "Compile VCL: The VCL's Errors in npas's Binding", from dcc64 37.0's probes). }
    class function Convert(const Source, Destination: TEncoding; const Bytes: array of Byte): TBytes; overload;
    class function Convert(const Source, Destination: TEncoding; const Bytes: TBytes): TBytes; overload;
    class function Convert(const Source, Destination: TEncoding; const Bytes: array of Byte; StartIndex, Count: Integer): TBytes; overload;
    class function Convert(const Source, Destination: TEncoding; const Bytes: TBytes; StartIndex, Count: Integer): TBytes; overload;
    class function GetBufferEncoding(const Buffer: TBytes; var AEncoding: TEncoding): Integer; overload;
    class function GetBufferEncoding(const Buffer: TBytes; var AEncoding: TEncoding; ADefaultEncoding: TEncoding): Integer; overload;
    class function GetEncoding(CodePage: Integer): TEncoding;
    class function IsStandardEncoding(AEncoding: TEncoding): Boolean;
    function Clone: TEncoding; virtual; abstract;
    function GetByteCount(const S: string): Integer;
    function GetBytes(const S: string): TBytes;
    function GetCharCount(const Bytes: TBytes): Integer; overload;
    function GetCharCount(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer; overload;
    { The bytes' characters as an array; all of them, or ByteCount from ByteIndex (checked as GetString checks them);
      or written into Chars from CharIndex, their count the result: EEncodingError "Invalid destination index (-1)"
      where CharIndex is not in Chars or just after it, "Invalid destination array" where they do not fit there. }
    function GetChars(const Bytes: TBytes): TArray<Char>; overload;
    function GetChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): TArray<Char>; overload;
    function GetChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer; const Chars: TArray<Char>;
      CharIndex: Integer): Integer; overload;
    function GetPreamble: TBytes; virtual; abstract;
    function GetString(const Bytes: TBytes): string; overload;
    function GetString(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string; overload;
    function IsSingleByte: Boolean; virtual;
    class property ANSI: TEncoding read GetANSI;
    class property ASCII: TEncoding read GetASCII;
    class property BigEndianUnicode: TEncoding read GetBigEndianUnicode;
    class property Default: TEncoding read GetDefault;
    class property Unicode: TEncoding read GetUnicode;
    class property UTF8: TEncoding read GetUTF8;
    property CodePage: Cardinal read GetCodePage;
  end;

  { A code page's encoding, through Windows' conversions: a character the code page does not have becomes its default
    character, and bytes it does not read U+FFFD (UTF-8's, TMBCSEncoding.Create(65001)'s) or its own. }
  TMBCSEncoding = class(TEncoding)
  private
    FCodePage: Cardinal;
    { MultiByteToWideChar's flags: MB_ERR_INVALID_CHARS for TUTF8Encoding, whose DecodeBytes raises EEncodingError
      with Windows' message where the bytes are not UTF-8, as dcc64 37.0's. }
    FDecodeFlags: Cardinal;
  protected
    function GetCodePage: Cardinal; override;
    function EncodeChars(const S: string): TBytes; override;
    function DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string; override;
    function CountChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer; override;
  public
    constructor Create; overload;
    constructor Create(CodePage: Integer); overload;
    function Clone: TEncoding; override;
    function GetPreamble: TBytes; override;
    function IsSingleByte: Boolean; override;
  end;

  { UTF-8, with its preamble; bytes that are not UTF-8 (a lone continuation byte, a sequence cut short, an overlong form,
    a surrogate's, one beyond U+10FFFF) raise EEncodingError. }
  TUTF8Encoding = class(TMBCSEncoding)
  public
    constructor Create; overload;
    function Clone: TEncoding; override;
    function GetPreamble: TBytes; override;
  end;

  { UTF-16, little-endian: a string's own characters. }
  TUnicodeEncoding = class(TEncoding)
  protected
    function GetCodePage: Cardinal; override;
    function EncodeChars(const S: string): TBytes; override;
    function DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string; override;
  public
    function Clone: TEncoding; override;
    function GetPreamble: TBytes; override;
  end;

  { UTF-16, big-endian. }
  TBigEndianUnicodeEncoding = class(TUnicodeEncoding)
  protected
    function GetCodePage: Cardinal; override;
    function EncodeChars(const S: string): TBytes; override;
    function DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string; override;
  public
    function Clone: TEncoding; override;
    function GetPreamble: TBytes; override;
  end;

  { The types of anonymous methods, as Delphi's: procedures and functions of up to four arguments, and predicates. }
  TProc = reference to procedure;
  TProc<T> = reference to procedure(Arg1: T);
  TProc<T1, T2> = reference to procedure(Arg1: T1; Arg2: T2);
  TProc<T1, T2, T3> = reference to procedure(Arg1: T1; Arg2: T2; Arg3: T3);
  TProc<T1, T2, T3, T4> = reference to procedure(Arg1: T1; Arg2: T2; Arg3: T3; Arg4: T4);
  TFunc<TResult> = reference to function: TResult;
  TFunc<T, TResult> = reference to function(Arg1: T): TResult;
  TFunc<T1, T2, TResult> = reference to function(Arg1: T1; Arg2: T2): TResult;
  TFunc<T1, T2, T3, TResult> = reference to function(Arg1: T1; Arg2: T2; Arg3: T3): TResult;
  TFunc<T1, T2, T3, T4, TResult> = reference to function(Arg1: T1; Arg2: T2; Arg3: T3; Arg4: T4): TResult;
  TPredicate<T> = reference to function(Arg1: T): Boolean;

  { StringReplace's flags: each occurrence replaced, not only the first; ASCII letters compared without their case. }
  TReplaceFlags = set of (rfReplaceAll, rfIgnoreCase);

{$SCOPEDENUMS ON}
  { TStringHelper.Split's options, as Delphi's: every part; no empty part; no empty last part. }
  TStringSplitOptions = (None, ExcludeEmpty, ExcludeLastEmpty);

  { How the Boolean helper's ToString writes a Boolean, as Delphi's: -1 and 0 (False), or True and False (True). }
  TUseBoolStrs = (False, True);
{$SCOPEDENUMS OFF}

  { A Windows locale's identifier. }
  TLocaleID = LCID;

  { How TStringHelper.Compare compares, as Delphi's options: each Windows' flag of CompareStringW (coLingIgnoreCase
    LINGUISTIC_IGNORECASE, coLingIgnoreDiacritic LINGUISTIC_IGNOREDIACRITIC, coIgnoreCase NORM_IGNORECASE, coIgnoreKanatype
    NORM_IGNOREKANATYPE, coIgnoreNonSpace NORM_IGNORENONSPACE, coIgnoreSymbols NORM_IGNORESYMBOLS, coIgnoreWidth
    NORM_IGNOREWIDTH, coLingCasing NORM_LINGUISTIC_CASING, coDigitAsNumbers SORT_DIGITSASNUMBERS, coStringSort
    SORT_STRINGSORT). }
  TCompareOption = (coLingIgnoreCase, coLingIgnoreDiacritic, coIgnoreCase, coIgnoreKanatype, coIgnoreNonSpace, coIgnoreSymbols,
    coIgnoreWidth, coLingCasing, coDigitAsNumbers, coStringSort);
  TCompareOptions = set of TCompareOption;

  { string's helper, as Delphi's TStringHelper: its characters indexed from 0, as the helper's are, and -1 where IndexOf
    and its kin find nothing (an empty Value is found nowhere). Compare, CompareTo and CompareText order as AnsiCompareStr
    and AnsiCompareText (the invariant locale's order), Compare in LocaleID where it is given (Windows' CompareStringW, with
    IgnoreCase's or Options' flags; an empty string below any other, whatever the parts; of parts, from IndexA and IndexB,
    Length characters of each, or a string's rest up to its first #0 where Length is negative, cut to the string's
    characters, which Delphi's reads past), CompareOrdinal by the characters' codes, as CompareStr; ToUpper
    and ToLower map every letter, as AnsiUpperCase and AnsiLowerCase, the class functions UpperCase and LowerCase ASCII's,
    as SysUtils' functions of those names. Split gives the parts between the separators, the earliest separator first
    and of those at one place the first listed, an empty part between two next to each other and none of an empty
    string, Count of them at most, the text after them left out; Options leave out the empty parts, or the last one
    where it is empty. }
  TStringHelper = record helper for string
  private
    function GetChars(Index: Integer): Char;
    function GetLength: Integer;
  public
    const
      Empty = '';
    class function Create(C: Char; Count: Integer): string; overload; static;
    class function Create(const Value: array of Char): string; overload; static;
    class function Create(const Value: array of Char; StartIndex, Length: Integer): string; overload; static;
    class function Compare(const StrA, StrB: string): Integer; overload; static;
    class function Compare(const StrA, StrB: string; LocaleID: TLocaleID): Integer; overload; static;
    class function Compare(const StrA, StrB: string; IgnoreCase: Boolean): Integer; overload; static;
    class function Compare(const StrA, StrB: string; IgnoreCase: Boolean; LocaleID: TLocaleID): Integer; overload; static;
    class function Compare(const StrA, StrB: string; Options: TCompareOptions): Integer; overload; static;
    class function Compare(const StrA, StrB: string; Options: TCompareOptions; LocaleID: TLocaleID): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
      LocaleID: TLocaleID): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
      IgnoreCase: Boolean): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
      IgnoreCase: Boolean; LocaleID: TLocaleID): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
      Options: TCompareOptions): Integer; overload; static;
    class function Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
      Options: TCompareOptions; LocaleID: TLocaleID): Integer; overload; static;
    class function CompareOrdinal(const StrA, StrB: string): Integer; overload; static;
    class function CompareOrdinal(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer): Integer; overload; static;
    class function CompareText(const StrA, StrB: string): Integer; static;
    class function Copy(const Str: string): string; static;
    class function Equals(const A, B: string): Boolean; overload; static;
    class function Format(const Format: string; const Args: array of const): string; static;
    class function IsNullOrEmpty(const Value: string): Boolean; static;
    class function IsNullOrWhiteSpace(const Value: string): Boolean; static;
    class function Join(const Separator: string; const Values: array of const): string; overload; static;
    class function Join(const Separator: string; const Values: array of string): string; overload; static;
    class function Join(const Separator: string; const Values: array of string; StartIndex, Count: Integer): string; overload; static;
    class function LowerCase(const S: string): string; static;
    class function UpperCase(const S: string): string; static;
    class function Parse(const Value: Integer): string; overload; static;
    class function Parse(const Value: Int64): string; overload; static;
    class function Parse(const Value: Boolean): string; overload; static;
    class function Parse(const Value: Extended): string; overload; static;
    class function ToBoolean(const S: string): Boolean; overload; static;
    class function ToInteger(const S: string): Integer; overload; static;
    class function ToInt64(const S: string): Int64; overload; static;
    class function ToSingle(const S: string): Single; overload; static;
    class function ToDouble(const S: string): Double; overload; static;
    class function ToExtended(const S: string): Extended; overload; static;
    class function StartsText(const ASubText, AText: string): Boolean; static;
    class function EndsText(const ASubText, AText: string): Boolean; static;
    function CompareTo(const StrB: string): Integer;
    function Contains(const Value: string): Boolean;
    procedure CopyTo(SourceIndex: Integer; var Destination: array of Char; DestinationIndex, Count: Integer);
    function CountChar(const C: Char): Integer;
    function DeQuotedString: string; overload;
    function DeQuotedString(const QuoteChar: Char): string; overload;
    function EndsWith(const Value: string): Boolean; overload;
    function EndsWith(const Value: string; IgnoreCase: Boolean): Boolean; overload;
    function Equals(const Value: string): Boolean; overload;
    function GetHashCode: Integer;
    function IndexOf(Value: Char): Integer; overload;
    function IndexOf(const Value: string): Integer; overload;
    function IndexOf(Value: Char; StartIndex: Integer): Integer; overload;
    function IndexOf(const Value: string; StartIndex: Integer): Integer; overload;
    function IndexOf(Value: Char; StartIndex, Count: Integer): Integer; overload;
    function IndexOf(const Value: string; StartIndex, Count: Integer): Integer; overload;
    function IndexOfAny(const AnyOf: array of Char): Integer; overload;
    function IndexOfAny(const AnyOf: array of Char; StartIndex: Integer): Integer; overload;
    function IndexOfAny(const AnyOf: array of Char; StartIndex, Count: Integer): Integer; overload;
    function Insert(StartIndex: Integer; const Value: string): string;
    function IsDelimiter(const Delimiters: string; Index: Integer): Boolean;
    function IsEmpty: Boolean;
    function LastDelimiter(const Delims: string): Integer;
    function LastIndexOf(Value: Char): Integer; overload;
    function LastIndexOf(const Value: string): Integer; overload;
    function LastIndexOf(Value: Char; StartIndex: Integer): Integer; overload;
    function LastIndexOf(const Value: string; StartIndex: Integer): Integer; overload;
    function LastIndexOf(Value: Char; StartIndex, Count: Integer): Integer; overload;
    function LastIndexOf(const Value: string; StartIndex, Count: Integer): Integer; overload;
    function LastIndexOfAny(const AnyOf: array of Char): Integer; overload;
    function LastIndexOfAny(const AnyOf: array of Char; StartIndex: Integer): Integer; overload;
    function LastIndexOfAny(const AnyOf: array of Char; StartIndex, Count: Integer): Integer; overload;
    function PadLeft(TotalWidth: Integer): string; overload;
    function PadLeft(TotalWidth: Integer; PaddingChar: Char): string; overload;
    function PadRight(TotalWidth: Integer): string; overload;
    function PadRight(TotalWidth: Integer; PaddingChar: Char): string; overload;
    function QuotedString: string; overload;
    function QuotedString(const QuoteChar: Char): string; overload;
    function Remove(StartIndex: Integer): string; overload;
    function Remove(StartIndex, Count: Integer): string; overload;
    function Replace(OldChar, NewChar: Char): string; overload;
    function Replace(OldChar, NewChar: Char; ReplaceFlags: TReplaceFlags): string; overload;
    function Replace(const OldValue, NewValue: string): string; overload;
    function Replace(const OldValue, NewValue: string; ReplaceFlags: TReplaceFlags): string; overload;
    function Split(const Separator: array of Char): TArray<string>; overload;
    function Split(const Separator: array of Char; Count: Integer): TArray<string>; overload;
    function Split(const Separator: array of Char; Options: TStringSplitOptions): TArray<string>; overload;
    function Split(const Separator: array of Char; Count: Integer; Options: TStringSplitOptions): TArray<string>; overload;
    function Split(const Separator: array of string): TArray<string>; overload;
    function Split(const Separator: array of string; Count: Integer): TArray<string>; overload;
    function Split(const Separator: array of string; Options: TStringSplitOptions): TArray<string>; overload;
    function Split(const Separator: array of string; Count: Integer; Options: TStringSplitOptions): TArray<string>; overload;
    function StartsWith(const Value: string): Boolean; overload;
    function StartsWith(const Value: string; IgnoreCase: Boolean): Boolean; overload;
    function Substring(StartIndex: Integer): string; overload;
    function Substring(StartIndex, Length: Integer): string; overload;
    function ToBoolean: Boolean; overload;
    function ToCharArray: TArray<Char>; overload;
    function ToCharArray(StartIndex, Length: Integer): TArray<Char>; overload;
    function ToDouble: Double; overload;
    function ToExtended: Extended; overload;
    function ToInt64: Int64; overload;
    function ToInteger: Integer; overload;
    function ToSingle: Single; overload;
    function ToLower: string;
    function ToLowerInvariant: string;
    function ToUpper: string;
    function ToUpperInvariant: string;
    function Trim: string; overload;
    function Trim(const TrimChars: array of Char): string; overload;
    function TrimLeft: string; overload;
    function TrimLeft(const TrimChars: array of Char): string; overload;
    function TrimRight: string; overload;
    function TrimRight(const TrimChars: array of Char): string; overload;
    property Chars[Index: Integer]: Char read GetChars;
    property Length: Integer read GetLength;
  end;

  { The formats of FloatToStrF, as Delphi's: ffGeneral, the shorter of fixed and scientific notation; ffExponent,
    scientific notation; ffFixed, fixed notation with a number of decimals; ffNumber, fixed notation with the thousands
    separated; ffCurrency, an amount of the currency. }
  TFloatFormat = (ffGeneral, ffExponent, ffFixed, ffNumber, ffCurrency);

  { What FloatToDecimal's Value holds, as Delphi's: a real (an Extended, Native Pascal's a Double) or a Currency. }
  TFloatValue = (fvExtended, fvCurrency);

  { A number's decimal digits, as FloatToDecimal gives them, Delphi's record: Digits, characters' codes followed by a #0,
    the number's magnitude being 0.Digits times 10 to the power Exponent, and its sign. }
  TFloatRec = packed record
    Exponent: Smallint;
    Negative: Boolean;
    Digits: array[0..20] of Byte;
  end;

  { The settings of the conversions between numbers and text, as Delphi's TFormatSettings, as far as they go: the
    currency's symbol, where it goes for an amount (CurrencyFormat) and for a negative one (NegCurrFormat, Delphi's 16
    orders), its decimals, and the separators of thousands and of the fraction. Native Pascal's FormatSettings are
    Create's, fixed (a point before the fraction, a comma between thousands, $ before an amount, a negative amount in
    parentheses), not the user's locale's, as Delphi's are; a program sets its own. Invariant is Delphi's invariant
    settings (the currency sign U+00A4). The dates' and times' settings: the separators FormatDateTime's / and : write,
    its formats' short and long dates and times (Create's those of the United States, M/d/yyyy and h:mm:ss AMPM,
    Invariant's MM/dd/yyyy and HH:mm:ss), the names of the months and of the days of the week (from Sunday), English,
    the texts of the morning and the afternoon, and the century window of the two digits of a year StrToDate reads. }
  TMonthNameArray = array[1..12] of string;
  TWeekNameArray = array[1..7] of string;

  TFormatSettings = record
    CurrencyString: string;
    CurrencyFormat: Byte;
    CurrencyDecimals: Byte;
    NegCurrFormat: Byte;
    ThousandSeparator: Char;
    DecimalSeparator: Char;
    DateSeparator: Char;
    TimeSeparator: Char;
    ShortDateFormat: string;
    LongDateFormat: string;
    TimeAMString: string;
    TimePMString: string;
    ShortTimeFormat: string;
    LongTimeFormat: string;
    ShortMonthNames: TMonthNameArray;
    LongMonthNames: TMonthNameArray;
    ShortDayNames: TWeekNameArray;
    LongDayNames: TWeekNameArray;
    TwoDigitYearCenturyWindow: Word;
    class function Create: TFormatSettings; static;
    class function Invariant: TFormatSettings; static;
  end;

  { The integer types' helpers, as Delphi's: MaxValue and MinValue; ToString, ToBoolean (not 0), ToHexString (the
    type's bits in hexadecimal, two digits a byte, or at least MinDigits), ToSingle, ToDouble and ToExtended; Size, and
    Parse and TryParse of StrToInt's text (StrToUInt's, StrToInt64's or StrToUInt64's for the types of their range),
    the smaller types' values cut to their bits, as Delphi's. }
  TByteHelper = record helper for Byte
  public
    const
      MaxValue = High(Byte);
      MinValue = Low(Byte);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: Byte): string; overload; static;
    class function Parse(const S: string): Byte; static;
    class function TryParse(const S: string; out Value: Byte): Boolean; static;
  end;

  TShortIntHelper = record helper for ShortInt
  public
    const
      MaxValue = High(ShortInt);
      MinValue = Low(ShortInt);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: ShortInt): string; overload; static;
    class function Parse(const S: string): ShortInt; static;
    class function TryParse(const S: string; out Value: ShortInt): Boolean; static;
  end;

  TSmallIntHelper = record helper for SmallInt
  public
    const
      MaxValue = High(SmallInt);
      MinValue = Low(SmallInt);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: SmallInt): string; overload; static;
    class function Parse(const S: string): SmallInt; static;
    class function TryParse(const S: string; out Value: SmallInt): Boolean; static;
  end;

  TWordHelper = record helper for Word
  public
    const
      MaxValue = High(Word);
      MinValue = Low(Word);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: Word): string; overload; static;
    class function Parse(const S: string): Word; static;
    class function TryParse(const S: string; out Value: Word): Boolean; static;
  end;

  TCardinalHelper = record helper for Cardinal
  public
    const
      MaxValue = High(Cardinal);
      MinValue = Low(Cardinal);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: Cardinal): string; overload; static;
    class function Parse(const S: string): Cardinal; static;
    class function TryParse(const S: string; out Value: Cardinal): Boolean; static;
  end;

  TIntegerHelper = record helper for Integer
  public
    const
      MaxValue = High(Integer);
      MinValue = Low(Integer);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: Integer): string; overload; static;
    class function Parse(const S: string): Integer; static;
    class function TryParse(const S: string; out Value: Integer): Boolean; static;
  end;

  TInt64Helper = record helper for Int64
  public
    const
      MaxValue = High(Int64);
      MinValue = Low(Int64);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: Int64): string; overload; static;
    class function Parse(const S: string): Int64; static;
    class function TryParse(const S: string; out Value: Int64): Boolean; static;
  end;

  TUInt64Helper = record helper for UInt64
  public
    const
      MaxValue = High(UInt64);
      MinValue = Low(UInt64);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: UInt64): string; overload; static;
    class function Parse(const S: string): UInt64; static;
    class function TryParse(const S: string; out Value: UInt64): Boolean; static;
  end;

  TNativeIntHelper = record helper for NativeInt
  public
    const
      MaxValue = High(NativeInt);
      MinValue = Low(NativeInt);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: NativeInt): string; overload; static;
    class function Parse(const S: string): NativeInt; static;
    class function TryParse(const S: string; out Value: NativeInt): Boolean; static;
  end;

  TNativeUIntHelper = record helper for NativeUInt
  public
    const
      MaxValue = High(NativeUInt);
      MinValue = Low(NativeUInt);
    function ToString: string; overload;
    function ToBoolean: Boolean;
    function ToHexString: string; overload;
    function ToHexString(const MinDigits: Word): string; overload;
    function ToSingle: Single;
    function ToDouble: Double;
    function ToExtended: Extended;
    class function Size: Integer; static;
    class function ToString(const Value: NativeUInt): string; overload; static;
    class function Parse(const S: string): NativeUInt; static;
    class function TryParse(const S: string; out Value: NativeUInt): Boolean; static;
  end;

  { The real types' helpers, as Delphi's: Epsilon (the least number above 0), MaxValue, MinValue, the infinities and
    NaN; ToString as FloatToStr and FloatToStrF; IsNan, IsInfinity, IsNegativeInfinity and IsPositiveInfinity, of the
    value and of another; Size, and Parse and TryParse as StrToFloat and TryStrToFloat. Extended is 8 bytes, as on
    Win64. }
  TSingleHelper = record helper for Single
  public
    const
      Epsilon = 1.4012984643248170709e-45;
      MaxValue = 340282346638528859811704183484516925440.0;
      MinValue = -340282346638528859811704183484516925440.0;
      PositiveInfinity = 1.0 / 0.0;
      NegativeInfinity = -1.0 / 0.0;
      NaN = 0.0 / 0.0;
    function ToString: string; overload;
    function ToString(const AFormatSettings: TFormatSettings): string; overload;
    function ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string; overload;
    function IsNan: Boolean; overload;
    function IsInfinity: Boolean; overload;
    function IsNegativeInfinity: Boolean; overload;
    function IsPositiveInfinity: Boolean; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Single): string; overload; static;
    class function Parse(const S: string): Single; static;
    class function TryParse(const S: string; out Value: Single): Boolean; static;
    class function IsNan(const Value: Single): Boolean; overload; static;
    class function IsInfinity(const Value: Single): Boolean; overload; static;
    class function IsNegativeInfinity(const Value: Single): Boolean; overload; static;
    class function IsPositiveInfinity(const Value: Single): Boolean; overload; static;
  end;

  TDoubleHelper = record helper for Double
  public
    const
      Epsilon = 4.9406564584124654418e-324;
      MaxValue = 1.7976931348623157081e+308;
      MinValue = -1.7976931348623157081e+308;
      PositiveInfinity = 1.0 / 0.0;
      NegativeInfinity = -1.0 / 0.0;
      NaN = 0.0 / 0.0;
    function ToString: string; overload;
    function ToString(const AFormatSettings: TFormatSettings): string; overload;
    function ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string; overload;
    function IsNan: Boolean; overload;
    function IsInfinity: Boolean; overload;
    function IsNegativeInfinity: Boolean; overload;
    function IsPositiveInfinity: Boolean; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Double): string; overload; static;
    class function Parse(const S: string): Double; static;
    class function TryParse(const S: string; out Value: Double): Boolean; static;
    class function IsNan(const Value: Double): Boolean; overload; static;
    class function IsInfinity(const Value: Double): Boolean; overload; static;
    class function IsNegativeInfinity(const Value: Double): Boolean; overload; static;
    class function IsPositiveInfinity(const Value: Double): Boolean; overload; static;
  end;

  TExtendedHelper = record helper for Extended
  public
    const
      Epsilon = 4.9406564584124654418e-324;
      MaxValue = 1.7976931348623157081e+308;
      MinValue = -1.7976931348623157081e+308;
      PositiveInfinity = 1.0 / 0.0;
      NegativeInfinity = -1.0 / 0.0;
      NaN = 0.0 / 0.0;
    function ToString: string; overload;
    function ToString(const AFormatSettings: TFormatSettings): string; overload;
    function ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string; overload;
    function IsNan: Boolean; overload;
    function IsInfinity: Boolean; overload;
    function IsNegativeInfinity: Boolean; overload;
    function IsPositiveInfinity: Boolean; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Extended): string; overload; static;
    class function Parse(const S: string): Extended; static;
    class function TryParse(const S: string; out Value: Extended): Boolean; static;
    class function IsNan(const Value: Extended): Boolean; overload; static;
    class function IsInfinity(const Value: Extended): Boolean; overload; static;
    class function IsNegativeInfinity(const Value: Extended): Boolean; overload; static;
    class function IsPositiveInfinity(const Value: Extended): Boolean; overload; static;
  end;

  { Boolean's helper, as Delphi's: ToInteger (Ord, 1 for True), ToString as BoolToStr (-1 and 0, or True and False
    with TUseBoolStrs.True), Size, Parse and TryToParse as StrToBool and TryStrToBool. }
  TBooleanHelper = record helper for Boolean
  public
    function ToInteger: Integer;
    function ToString(UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload; static;
    class function Parse(const S: string): Boolean; static;
    class function TryToParse(const S: string; out Value: Boolean): Boolean; static;
  end;

  { ByteBool's helper, as Boolean's. }
  TByteBoolHelper = record helper for ByteBool
  public
    function ToInteger: Integer;
    function ToString(UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload; static;
    class function Parse(const S: string): Boolean; static;
    class function TryToParse(const S: string; out Value: Boolean): Boolean; static;
  end;

  { WordBool's helper, as Boolean's. }
  TWordBoolHelper = record helper for WordBool
  public
    function ToInteger: Integer;
    function ToString(UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload; static;
    class function Parse(const S: string): Boolean; static;
    class function TryToParse(const S: string; out Value: Boolean): Boolean; static;
  end;

  { LongBool's helper, as Boolean's. }
  TLongBoolHelper = record helper for LongBool
  public
    function ToInteger: Integer;
    function ToString(UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload;
    class function Size: Integer; static;
    class function ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs = TUseBoolStrs.False): string; overload; static;
    class function Parse(const S: string): Boolean; static;
    class function TryToParse(const S: string; out Value: Boolean): Boolean; static;
  end;

  { TGUID's helper, as Delphi's: a GUID of its text (as GUIDToString writes it, EConvertError for another text),
    of its 16 bytes (TBytes, from an index) or of its parts; Empty, the GUID of zeros; NewGuid, a new one (CreateGUID's,
    EOSError where it fails); its bytes and its text. }
  TGUIDHelper = record helper for TGUID
  public
    class function Create(const S: string): TGUID; overload; static;
    class function Create(const B: TBytes; DataIndex: Integer = 0): TGUID; overload; static;
    class function Create(A: Cardinal; B, C: Word; D, E, F, G, H, I, J, K: Byte): TGUID; overload; static;
    class function Empty: TGUID; static;
    class function NewGuid: TGUID; static;
    function ToByteArray: TBytes;
    function ToString: string;
  end;

const
  { The characters of file names: between directories, after a drive's letter, and between paths. }
{$IFDEF POSIX}
  PathDelim = '/';
  DriveDelim = '';
  PathSep = ':';
{$ELSE}
  PathDelim = '\';
  DriveDelim = ':';
  PathSep = ';';
{$ENDIF}

  { FileOpen's modes, as Delphi's: the access (the low two bits), and what other handles of the file may do while this
    one is open (the next four). }
  fmOpenRead = $0000;
  fmOpenWrite = $0001;
  fmOpenReadWrite = $0002;
  fmExclusive = $0004;
  fmShareCompat = $0000;
  fmShareExclusive = $0010;
  fmShareDenyWrite = $0020;
  fmShareDenyRead = $0030;
  fmShareDenyNone = $0040;

  { A file's attributes, as Delphi's on Windows (TSearchRec.Attr), and faAnyFile, a search's of all files. }
  faReadOnly = $00000001;
  faHidden = $00000002;
  faSysFile = $00000004;
  faDirectory = $00000010;
  faArchive = $00000020;
  faNormal = $00000080;
  faTemporary = $00000100;
  faSymLink = $00000400;
  faCompressed = $00000800;
  faEncrypted = $00004000;
  faVirtual = $00010000;
  faAnyFile = $000001FF;

type
  { A set of byte characters (CharInSet). }
  TSysCharSet = set of AnsiChar;

  { CompareText's and SameText's locale: the invariant one's ASCII letters, or the user's, as AnsiCompareText compares. }
  TLocaleOptions = (loInvariantLocale, loUserLocale);

  { A file's name. }
  TFileName = string;

  { A file a search found (FindFirst, FindNext): its time, a DOS date and time of the local time; its size; its
    attributes; its name; the attributes the search passes over and its handle; its time as a TDateTime of the local
    time, a field where Delphi's is a property. }
  TSearchRec = record
    Time: Integer;
    Size: Int64;
    Attr: Integer;
    Name: TFileName;
    ExcludeAttr: Integer;
    FindHandle: THandle;
    TimeStamp: TDateTime;
  end;

var
  { The settings of the conversions that are not given others. }
  FormatSettings: TFormatSettings;

{ An integer's decimal text, with a minus sign where it is negative. }
function IntToStr(Value: Integer): string; overload;
function IntToStr(Value: Int64): string; overload;

{ An unsigned integer's decimal text. }
function UIntToStr(Value: Cardinal): string; overload;
function UIntToStr(Value: UInt64): string; overload;

{ An integer's hexadecimal text, in capitals: without Digits, as many digits as its type has nibbles (Int8's 2, Int64's
  16); with Digits, at least that many, a negative Int32's 32 bits, a negative Int64's 64. Delphi 13's overloads, so
  that the overload chosen for an argument (a constant's the smallest type holding it) gives Delphi's text. }
function IntToHex(Value: Int8): string; overload;
function IntToHex(Value: UInt8): string; overload;
function IntToHex(Value: Int16): string; overload;
function IntToHex(Value: UInt16): string; overload;
function IntToHex(Value: Int32): string; overload;
function IntToHex(Value: UInt32): string; overload;
function IntToHex(Value: Int64): string; overload;
function IntToHex(Value: UInt64): string; overload;
function IntToHex(Value: Int32; Digits: Integer): string; overload;
function IntToHex(Value: UInt32; Digits: Integer): string; overload;
function IntToHex(Value: Int64; Digits: Integer): string; overload;
function IntToHex(Value: UInt64; Digits: Integer): string; overload;

{ The integer a text gives, as Val reads it, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Val's Value After an Error"):
  spaces before it, a sign, then decimal digits, or hexadecimal ones after $, x or 0x (whose bits may be a negative
  integer's); EConvertError, Default, or False and the value Val read before the error, where it gives none, or one
  beyond the type's range (a Cardinal's read as an Int64's). }
function StrToInt(const S: string): Integer;
function StrToIntDef(const S: string; Default: Integer): Integer;
function TryStrToInt(const S: string; out Value: Integer): Boolean;
function StrToInt64(const S: string): Int64;
function StrToInt64Def(const S: string; const Default: Int64): Int64;
function TryStrToInt64(const S: string; out Value: Int64): Boolean;
function StrToUInt(const S: string): Cardinal;
function StrToUIntDef(const S: string; Default: Cardinal): Cardinal;
function TryStrToUInt(const S: string; out Value: Cardinal): Boolean;
function StrToUInt64(const S: string): UInt64;
function StrToUInt64Def(const S: string; const Default: UInt64): UInt64;
function TryStrToUInt64(const S: string; out Value: UInt64): Boolean;

{ A GUID's text: its 32 hexadecimal digits in upper case, in groups of 8, 4, 4, 4 and 12 between hyphens, in braces; a
  GUID of such a text, the digits in either case (EConvertError for another); and whether two GUIDs are one. }
function GUIDToString(const Guid: TGUID): string;
function StringToGUID(const S: string): TGUID;
function IsEqualGUID(const Guid1, Guid2: TGUID): Boolean;
{ A new GUID, ole32's CoCreateGuid's, and its HRESULT, S_OK where it is made, as Delphi's (TO-DO-PAS "Native Pascal: External Routines of Other Libraries"). }
function CreateGUID(out Guid: TGUID): HResult;

{ A Boolean's text, as Delphi's: True or False where UseBoolStrs, -1 or 0 where not; and the Boolean of such a text, of
  any case, or of an integer's (True for any but 0); EConvertError or False where it gives none. }
function BoolToStr(B: Boolean; UseBoolStrs: Boolean = False): string;
function StrToBool(const S: string): Boolean;
function TryStrToBool(const S: string; out Value: Boolean): Boolean;

{ A real's text: FloatToStr's the shorter of fixed and scientific notation with 15 significant digits; FloatToStrF's in
  a format of TFloatFormat's with Precision significant digits (at most 15, a Double's) and Digits, the decimals of
  ffFixed, ffNumber and ffCurrency or the least digits of the exponent of ffGeneral and ffExponent (at most 4), rounded
  a half away from zero, as Delphi's; NAN, INF and -INF for NaN and the infinities. A number with more digits before
  its point than Precision is written as ffGeneral writes it. }
function FloatToStr(Value: Extended): string; overload;
function FloatToStr(Value: Extended; const AFormatSettings: TFormatSettings): string; overload;
function FloatToStrF(Value: Extended; AFormat: TFloatFormat; Precision, Digits: Integer): string; overload;
function FloatToStrF(Value: Extended; AFormat: TFloatFormat; Precision, Digits: Integer;
  const AFormatSettings: TFormatSettings): string; overload;

{ Value's decimal digits in Result, as Delphi's FloatToDecimal gives them: Value a real (fvExtended) or a Currency
  (fvCurrency), its digits rounded to at most Precision of them (a real's, up to 18) and none beyond the Decimals-th
  after the point; Exponent 2047 for an infinity and 2048 for a NaN, as dcc64 37.0 gives them. }
procedure FloatToDecimal(var Result: TFloatRec; const Value; ValueType: TFloatValue; Precision, Decimals: Integer);

{ A real's text in a format of Delphi's FormatFloat: up to three sections separated by semicolons, for positive values,
  negative ones (written without their sign) and those that round to zero, an empty or missing one being the first's;
  in a section, 0 a digit always written and # one written where significant, the first point the decimal separator, a
  comma before it the thousands' separators, E+, E-, e+ or e- with the zeros after it scientific notation with at
  least that many digits in the exponent (its + written only for E+ and e+), text in quotes as it is, and any other
  character as it is. At most 15 significant digits, rounded once from the exact value, a half away from zero; for an
  empty format, FloatToStr's text. }
function FormatFloat(const Format: string; Value: Extended): string; overload;
function FormatFloat(const Format: string; Value: Extended; const AFormatSettings: TFormatSettings): string; overload;

{ A Currency's text (TO-DO-PAS "Native Pascal: Currency and Comp"), as FloatToStr's, FloatToStrF's and FormatFloat's, but
  of its own digits, exactly, up to 19 of them, those beyond the written ones rounding them a half away from zero, as
  Delphi's; and a text's Currency, as StrToFloat reads a real, its value rounded to four decimals exactly, a half to the
  even one, EConvertError, False or Default where it gives none or one beyond Currency's range. }
function CurrToStr(Value: Currency): string; overload;
function CurrToStr(Value: Currency; const AFormatSettings: TFormatSettings): string; overload;
function CurrToStrF(Value: Currency; Format: TFloatFormat; Digits: Integer): string; overload;
function CurrToStrF(Value: Currency; Format: TFloatFormat; Digits: Integer; const AFormatSettings: TFormatSettings): string; overload;
function FormatCurr(const Format: string; Value: Currency): string; overload;
function FormatCurr(const Format: string; Value: Currency; const AFormatSettings: TFormatSettings): string; overload;
function StrToCurr(const S: string): Currency; overload;
function StrToCurr(const S: string; const AFormatSettings: TFormatSettings): Currency; overload;
function StrToCurrDef(const S: string; const Default: Currency): Currency; overload;
function StrToCurrDef(const S: string; const Default: Currency; const AFormatSettings: TFormatSettings): Currency; overload;
function TryStrToCurr(const S: string; out Value: Currency): Boolean; overload;
function TryStrToCurr(const S: string; out Value: Currency; const AFormatSettings: TFormatSettings): Boolean; overload;

{ Dates and times (TO-DO-PAS "Native Pascal: The Run-Time Library", its fifth part), as Delphi's: a TDateTime counts
  the days since 30 December 1899, its fraction the time of the day, a date before it negative with its fraction still
  the time (-1.25 is 29 December 1899, 6:00). The years from 1 to 9999. }
const
  HoursPerDay = 24;
  MinsPerHour = 60;
  SecsPerMin = 60;
  MSecsPerSec = 1000;
  MinsPerDay = HoursPerDay * MinsPerHour;
  SecsPerHour = SecsPerMin * MinsPerHour;
  SecsPerDay = MinsPerDay * SecsPerMin;
  MSecsPerDay = SecsPerDay * MSecsPerSec;
  { The days from 1 January 1 to 30 December 1899, counting the first; and to 1 January 1970, Unix's first day. }
  DateDelta = 693594;
  UnixDateDelta = 25569;

type
  TDayTable = array[1..12] of Word;

const
  MonthDays: array[Boolean] of TDayTable = ((31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31),
    (31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31));

{ Whether a year has 29 February. }
function IsLeapYear(Year: Word): Boolean;
{ A date and a time of their parts: EConvertError for parts beyond their ranges, where the Try forms return False. }
function EncodeDate(Year, Month, Day: Word): TDateTime;
function EncodeTime(Hour, Min, Sec, MSec: Word): TDateTime;
function TryEncodeDate(Year, Month, Day: Word; out Date: TDateTime): Boolean;
function TryEncodeTime(Hour, Min, Sec, MSec: Word; out Time: TDateTime): Boolean;
{ The parts of a date (zeros before 1 January 1) and of a time (to the millisecond); DecodeDateFully's DOW the day of
  the week, 1 for Sunday, and its result whether the year is a leap year. }
procedure DecodeDate(const DateTime: TDateTime; var Year, Month, Day: Word);
function DecodeDateFully(const DateTime: TDateTime; var Year, Month, Day, DOW: Word): Boolean;
procedure DecodeTime(const DateTime: TDateTime; var Hour, Min, Sec, MSec: Word);
{ The day of the week, 1 for Sunday to 7 for Saturday. }
function DayOfWeek(const DateTime: TDateTime): Word;

type
  { A date as its days since 1 January 1 (that day 1) and its time as the milliseconds since midnight, as Delphi's
    (TO-DO-PAS "Native Pascal: System.DateUtils"). }
  TTimeStamp = record
    Time: Integer;
    Date: Integer;
  end;

{ A date and time as a time stamp, rounded to the millisecond (a date before 30 December 1899 its days negative, its time
  still the time of the day); a time stamp as a date and time; and a time stamp as its milliseconds since 1 January 1,
  and back. EConvertError for a time stamp whose date is not positive or whose time is not of a day. }
function DateTimeToTimeStamp(DateTime: TDateTime): TTimeStamp;
function TimeStampToDateTime(const TimeStamp: TTimeStamp): TDateTime;
function MSecsToTimeStamp(MSecs: Comp): TTimeStamp;
function TimeStampToMSecs(const TimeStamp: TTimeStamp): Comp;
{ A date NumberOfMonths months later (earlier for a negative number), its day the month's last where the month is
  shorter; the time kept. }
function IncMonth(const DateTime: TDateTime; NumberOfMonths: Integer = 1): TDateTime;
procedure IncAMonth(var Year, Month, Day: Word; NumberOfMonths: Integer = 1);
{ DateTime with NewTime's time, or with NewDate's date. }
procedure ReplaceTime(var DateTime: TDateTime; const NewTime: TDateTime);
procedure ReplaceDate(var DateTime: TDateTime; const NewDate: TDateTime);
{ Today's date, the time of the day and both, of the computer's clock in its time zone. }
function Date: TDateTime;
function Time: TDateTime;
function GetTime: TDateTime;
function Now: TDateTime;
{ A date's and a time's text in a format of Delphi's FormatDateTime, case not mattering: c the short date and, where
  the time is not midnight, the long time; d, dd, ddd and dddd the day, two digits, the day of the week's short and
  long names; ddddd and dddddd the short and long date; m, mm, mmm and mmmm the month likewise, but minutes after h or
  hh; yy and yyyy the year; h and hh the hour (of 12 where the format has am/pm, a/p or ampm), n and nn the minutes, s
  and ss the seconds, z and zzz the milliseconds; t and tt the short and long time; am/pm and a/p the morning's or the
  afternoon's letters as they are written, ampm the settings' TimeAMString or TimePMString; / and : the date's and the
  time's separators; text in quotes as it is, and any other character as it is. An empty format is c. DateToStr's
  format is ddddd, TimeToStr's tt and DateTimeToStr's c. }
function FormatDateTime(const Format: string; DateTime: TDateTime): string; overload;
function FormatDateTime(const Format: string; DateTime: TDateTime; const AFormatSettings: TFormatSettings): string; overload;
procedure DateTimeToString(var Result: string; const Format: string; DateTime: TDateTime); overload;
procedure DateTimeToString(var Result: string; const Format: string; DateTime: TDateTime;
  const AFormatSettings: TFormatSettings); overload;
function DateToStr(const DateTime: TDateTime): string; overload;
function DateToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string; overload;
function TimeToStr(const DateTime: TDateTime): string; overload;
function TimeToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string; overload;
function DateTimeToStr(const DateTime: TDateTime): string; overload;
function DateTimeToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string; overload;
{ A date of its text: two or three numbers between the date separators in the order of the short date format's d, m
  and y (this year's for two), a year of two digits within the century window's hundred years ending
  TwoDigitYearCenturyWindow years after this one; a time of its text, h, h:n, h:n:s or h:n:s.z with the time separator
  (the decimal separator before z), then the morning's or the afternoon's text (or AM or PM) for an hour of 12; a date
  and a time, the date followed by the time, or one of them. EConvertError for another text, where the Try forms
  return False and the Def forms Default. }
function StrToDate(const S: string): TDateTime; overload;
function StrToDate(const S: string; const AFormatSettings: TFormatSettings): TDateTime; overload;
function StrToDateDef(const S: string; const Default: TDateTime): TDateTime;
function TryStrToDate(const S: string; out Value: TDateTime): Boolean; overload;
function TryStrToDate(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean; overload;
function StrToTime(const S: string): TDateTime; overload;
function StrToTime(const S: string; const AFormatSettings: TFormatSettings): TDateTime; overload;
function StrToTimeDef(const S: string; const Default: TDateTime): TDateTime;
function TryStrToTime(const S: string; out Value: TDateTime): Boolean; overload;
function TryStrToTime(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean; overload;
function StrToDateTime(const S: string): TDateTime; overload;
function StrToDateTime(const S: string; const AFormatSettings: TFormatSettings): TDateTime; overload;
function StrToDateTimeDef(const S: string; const Default: TDateTime): TDateTime;
function TryStrToDateTime(const S: string; out Value: TDateTime): Boolean; overload;
function TryStrToDateTime(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean; overload;

{ The real a text gives: spaces before it, a sign, digits with the decimal separator among them or after them, then an
  exponent after E or e, spaces after it; or INF, +INF, -INF or NAN in any case, spaces before it only. EConvertError
  or Default where it gives none, or one beyond a Double's range; TryStrToFloat's False, Value left as it was, but an
  Extended's the infinity of the value's sign beyond a Double's range, and a Single's False beyond a Single's too, as
  dcc64 37.0's (TO-DO-PAS "Native Pascal: TryStrToFloat and TryStrToCurr on Failure, and INF and NaN, as dcc64's"). }
function StrToFloat(const S: string): Extended; overload;
function StrToFloat(const S: string; const AFormatSettings: TFormatSettings): Extended; overload;
function StrToFloatDef(const S: string; const Default: Extended): Extended; overload;
function StrToFloatDef(const S: string; const Default: Extended; const AFormatSettings: TFormatSettings): Extended; overload;
function TryStrToFloat(const S: string; out Value: Extended): Boolean; overload;
function TryStrToFloat(const S: string; out Value: Extended; const AFormatSettings: TFormatSettings): Boolean; overload;
function TryStrToFloat(const S: string; out Value: Double): Boolean; overload;
function TryStrToFloat(const S: string; out Value: Double; const AFormatSettings: TFormatSettings): Boolean; overload;
function TryStrToFloat(const S: string; out Value: Single): Boolean; overload;
function TryStrToFloat(const S: string; out Value: Single; const AFormatSettings: TFormatSettings): Boolean; overload;

type
  { A dynamic array of characters, as Delphi's. }
  TCharArray = TArray<Char>;

  { A string built in place (TO-DO-PAS "Native Pascal: SysUtils' TStringBuilder"), as Delphi's: its characters in a
    buffer of Capacity characters (16 at first) that grows by half, or to twice what it must hold where that is more,
    up to MaxCapacity; indexes from 0. Append and Insert take each built-in type's text (IntToStr's, FloatToStr's,
    CurrToStr's, BoolToStr's True and False, an object's ToString), a character repeated, a string's or a character
    array's part (a character array whole up to its first #0); AppendFormat Format's text, AppendLine a line break
    after the text. Each returns the builder, so that calls chain. ToString(True) also cuts the capacity to the length,
    and ToString of no characters is '' wherever it starts (TO-DO-PAS "Native Pascal: The Run-Time Library's Overloads
    the VCL Calls"). Setting Length cuts the text, or grows it by the characters its buffer holds there (those a
    Remove, a Clear or a shorter Length left, as dcc64 37.0's; #0s where never written), and Remove halves the capacity
    where the length left is at most a quarter of it (TO-DO-PAS "Native Pascal: TStringBuilder's Remove Capacity and
    Length Padding as dcc64's"). ERangeError with Delphi 13's messages for an index or a
    count outside the text ('List index out of bounds (N).  TStringBuilder range is 0..M'), a negative argument
    ('Parameter StartIndex cannot be a negative value'), a part past an array's or a string's end ('Input buffer
    exceeded for StartIndex = N, Count = M'), or a capacity below the length or beyond MaxCapacity ('List capacity out
    of bounds (N)'), each method checking as dcc64 37.0's (TO-DO-PAS "Native Pascal: TStringBuilder's Range Errors as
    Delphi 13's"). }
  TStringBuilder = class
  private
    FData: TArray<Char>;
    FLength: Integer;
    FMaxCapacity: Integer;
    function GetCapacity: Integer;
    procedure SetCapacity(Value: Integer);
    function GetChars(Index: Integer): Char;
    procedure SetChars(Index: Integer; Value: Char);
    procedure SetLength(Value: Integer);
    procedure Grow(Needed: Integer);
    procedure Place(Index: Integer; const Value: string);
  public
    constructor Create; overload;
    constructor Create(ACapacity: Integer); overload;
    constructor Create(const Value: string); overload;
    constructor Create(ACapacity, AMaxCapacity: Integer); overload;
    constructor Create(const Value: string; ACapacity: Integer); overload;
    constructor Create(const Value: string; StartIndex, Length, ACapacity: Integer); overload;
    function Append(const Value: Boolean): TStringBuilder; overload;
    function Append(const Value: Byte): TStringBuilder; overload;
    function Append(const Value: Char): TStringBuilder; overload;
    function Append(const Value: Currency): TStringBuilder; overload;
    function Append(const Value: Double): TStringBuilder; overload;
    function Append(const Value: Extended): TStringBuilder; overload;
    function Append(const Value: SmallInt): TStringBuilder; overload;
    function Append(const Value: Integer): TStringBuilder; overload;
    function Append(const Value: Int64): TStringBuilder; overload;
    function Append(const Value: TObject): TStringBuilder; overload;
    function Append(const Value: ShortInt): TStringBuilder; overload;
    function Append(const Value: Single): TStringBuilder; overload;
    function Append(const Value: string): TStringBuilder; overload;
    function Append(const Value: UInt64): TStringBuilder; overload;
    function Append(const Value: TCharArray): TStringBuilder; overload;
    function Append(const Value: Word): TStringBuilder; overload;
    function Append(const Value: Cardinal): TStringBuilder; overload;
    function Append(const Value: Char; RepeatCount: Integer): TStringBuilder; overload;
    function Append(const Value: string; StartIndex: Integer; Count: Integer = -1): TStringBuilder; overload;
    function Append(const Value: TCharArray; StartIndex, CharCount: Integer): TStringBuilder; overload;
    function AppendFormat(const Format: string; const Args: array of const): TStringBuilder;
    function AppendLine: TStringBuilder; overload;
    function AppendLine(const Value: string): TStringBuilder; overload;
    procedure Clear;
    procedure CopyTo(SourceIndex: Integer; const Destination: TCharArray; DestinationIndex, Count: Integer);
    function EnsureCapacity(ACapacity: Integer): Integer;
    function Equals(StringBuilder: TStringBuilder): Boolean; reintroduce;
    function Insert(Index: Integer; const Value: Boolean): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Byte): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Char): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Currency): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Double): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Extended): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: SmallInt): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Integer): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Int64): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: TObject): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: ShortInt): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Single): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: string): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: UInt64): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: TCharArray): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Word): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: Cardinal): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: string; Count: Integer): TStringBuilder; overload;
    function Insert(Index: Integer; const Value: TCharArray; StartIndex, CharCount: Integer): TStringBuilder; overload;
    function Remove(StartIndex, RemLength: Integer): TStringBuilder;
    function Replace(const OldChar, NewChar: Char): TStringBuilder; overload;
    function Replace(const OldValue, NewValue: string): TStringBuilder; overload;
    function Replace(const OldChar, NewChar: Char; StartIndex, Count: Integer): TStringBuilder; overload;
    function Replace(const OldValue, NewValue: string; StartIndex, Count: Integer): TStringBuilder; overload;
    function ToString: string; overload; override;
    function ToString(UpdateCapacity: Boolean): string; reintroduce; overload;
    function ToString(StartIndex, StrLength: Integer): string; reintroduce; overload;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property Chars[Index: Integer]: Char read GetChars write SetChars; default;
    property Length: Integer read FLength write SetLength;
    property MaxCapacity: Integer read FMaxCapacity;
  end;

{ Fmt with each format specifier replaced by its argument's text, as Delphi's Format: %[index:][-][width][.precision]type,
  the index (of the argument, from 0, the next ones following it), the width (spaces before the text, or after it
  with -) and the precision each digits or * (the next argument, an Integer); the types d (an integer, the precision its
  least digits), u (unsigned), x (hexadecimal), e, f, g, n and m (a real in ffExponent, ffFixed, ffGeneral, ffNumber and
  ffCurrency, the precision its significant digits for e and g, its decimals for the others), p (a pointer) and s (a
  string or a character, the precision its most characters); %% is a %. EConvertError where a specifier is invalid or
  does not fit its argument, or has none. }
function Format(const Fmt: string; const Args: array of const): string; overload;
function Format(const Fmt: string; const Args: array of const; const AFormatSettings: TFormatSettings): string; overload;

{ A string with its ASCII letters in upper or lower case, as Delphi's UpperCase and LowerCase; others are kept. }
function UpperCase(const S: string): string; overload;
function LowerCase(const S: string): string; overload;

{ A string without the spaces and control characters at its ends. }
function Trim(const S: string): string; overload;
function TrimLeft(const S: string): string; overload;
function TrimRight(const S: string): string; overload;

{ Two strings' characters compared in order, as Delphi's: below 0, 0 or above 0, the first characters that differ or the
  lengths; CompareText and SameText compare ASCII letters without their case, and with loUserLocale as AnsiCompareText
  does (TLocaleOptions). }
function CompareStr(const S1, S2: string): Integer; overload;
function CompareText(const S1, S2: string): Integer; overload;
function CompareText(const S1, S2: string; LocaleOptions: TLocaleOptions): Integer; overload;
function SameStr(const S1, S2: string): Boolean; overload;
function SameText(const S1, S2: string): Boolean; overload;
function SameText(const S1, S2: string; LocaleOptions: TLocaleOptions): Boolean; overload;

{ Two strings compared as Windows sorts text, as Delphi's AnsiCompareStr and AnsiCompareText (the second without the
  letters' case): below 0, 0 or above 0. Native Pascal's sort by the invariant locale's order, not the user's locale's,
  as its FormatSettings are fixed (the dialect document); and a string in the upper or lower case of its letters,
  any alphabet's. }
function AnsiCompareStr(const S1, S2: string): Integer; overload;
function AnsiCompareText(const S1, S2: string): Integer; overload;
function AnsiSameStr(const S1, S2: string): Boolean; overload;
function AnsiSameText(const S1, S2: string): Boolean; overload;
{ Two names of the same file, as Windows compares them: whatever their characters' case. }
function SameFileName(const S1, S2: string): Boolean;
function AnsiUpperCase(const S: string): string; overload;
function AnsiLowerCase(const S: string): string; overload;

{ A string in quotes, each quote in it doubled; and the text of a string in quotes, as Delphi's AnsiDequotedStr: the
  string itself where it does not begin with the quote, or its quote is not closed. }
function QuotedStr(const S: string): string; overload;
function AnsiQuotedStr(const S: string; Quote: Char): string; overload;
function AnsiDequotedStr(const S: string; AQuote: Char): string; overload;

{ S with OldPattern replaced by NewPattern: its first occurrence, or each with rfReplaceAll; letters of either case with
  rfIgnoreCase, as AnsiUpperCase gives them, as Delphi's. }
function StringReplace(const S, OldPattern, NewPattern: string; Flags: TReplaceFlags): string; overload;

{ The parts of a file's name, as Delphi's: the position of the last of Delimiters in S (0 for none); whether S[Index] is
  the path delimiter; a path with the delimiter at its end, or without it; a file name's path (with its last
  delimiter), its directory (without it, but for a root's), its drive (C: or \\server\share), its name, its extension (with
  its point), and the name with another extension. }
function LastDelimiter(const Delimiters, S: string): Integer;
function IsPathDelimiter(const S: string; Index: Integer): Boolean;
{ Whether S[Index] is one of Delimiters' characters before its first #0, or is a #0 itself; False for an Index outside S
  and for either half of a surrogate pair, as Delphi 13's (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL
  Uses That npas's Units Lack", from dcc64 37.0's probes). }
function IsDelimiter(const Delimiters, S: string; Index: Integer): Boolean; overload;
function IncludeTrailingPathDelimiter(const S: string): string;
function ExcludeTrailingPathDelimiter(const S: string): string;
function ExtractFilePath(const FileName: string): string;
function ExtractFileDir(const FileName: string): string;
{ A name relative to a folder, as Delphi's: one that neither starts with a backslash nor has a colon second (C:x is not
  relative). }
function IsRelativePath(const Path: string): Boolean;
function ExtractFileDrive(const FileName: string): string;
function ExtractFileName(const FileName: string): string;
function ExtractFileExt(const FileName: string): string;
function ChangeFileExt(const FileName, Extension: string): string;

{ Files through their handles, as Delphi's on Windows: FileOpen opens a file that exists in a mode (fmOpenRead and the
  others), FileCreate makes a file or empties one, each THandle(-1) where it cannot; FileRead and FileWrite give the
  count of bytes read or written, or -1; FileSeek the position from the file's start, or -1, Origin 0, 1 or 2 counting
  from the start, the position or the end; FileClose closes the handle. }
function FileOpen(const FileName: string; Mode: LongWord): THandle;
function FileCreate(const FileName: string): THandle; overload;
function FileCreate(const FileName: string; Rights: Integer): THandle; overload;
function FileCreate(const FileName: string; Mode: LongWord; Rights: Integer): THandle; overload;
function FileRead(Handle: THandle; var Buffer; Count: LongWord): Integer;
function FileWrite(Handle: THandle; const Buffer; Count: LongWord): Integer;
function FileSeek(Handle: THandle; Offset, Origin: Integer): Integer; overload;
function FileSeek(Handle: THandle; const Offset: Int64; Origin: Integer): Int64; overload;
procedure FileClose(Handle: THandle);

{ Files and directories by their names: whether a file or a directory is there; a file deleted or renamed, a directory
  made or removed, each True where it was; the current directory; a name with the current directory's path where it
  has none, and its . and .. resolved. }
function FileExists(const FileName: string; FollowLink: Boolean = True): Boolean;
function DirectoryExists(const Directory: string; FollowLink: Boolean = True): Boolean;
function DeleteFile(const FileName: string): Boolean;
function RenameFile(const OldName, NewName: string): Boolean;
function CreateDir(const Dir: string): Boolean;
function RemoveDir(const Dir: string): Boolean;
function GetCurrentDir: string;
{ The process's current folder set to Dir: False where Windows refuses it. }
function SetCurrentDir(const Dir: string): Boolean;
function ExpandFileName(const FileName: string): string;

{ Directories made where they are not, each of a path's in turn, True where the last is there (EInOutError for ''); and
  a path with a backslash at its end and without one, Delphi's older names of IncludeTrailingPathDelimiter and
  ExcludeTrailingPathDelimiter (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"). }
function ForceDirectories(Dir: string): Boolean;
function IncludeTrailingBackslash(const S: string): string;
function ExcludeTrailingBackslash(const S: string): string;

{ The files and directories a name or a pattern (* and ?) matches, as Delphi's on Windows: FindFirst finds the first,
  FindNext the next, each 0 where there is one and Windows' error code where there is none (ERROR_FILE_NOT_FOUND, 2, or
  ERROR_NO_MORE_FILES, 18), F given its name, size, attributes and time; those with one of the attributes faHidden,
  faSysFile and faDirectory that Attr does not have are passed over. FindClose ends the search, which a FindFirst that
  finds none has ended. }
function FindFirst(const Path: string; Attr: Integer; var F: TSearchRec): Integer;
function FindNext(var F: TSearchRec): Integer;
procedure FindClose(var F: TSearchRec);

{ An environment variable's value, '' where the process has none; and the thread suspended for a number of
  milliseconds, as Windows' Sleep. }
function GetEnvironmentVariable(const Name: string): string;
procedure Sleep(Milliseconds: Cardinal);

{ Windows' default beep, user32's MessageBeep of 0, user32 loaded where it is called (TO-DO-PAS "Native Pascal:
  System.SysUtils' Beep"). }
procedure Beep;

{ Windows' text of an error code, without its period and line break, as Delphi's; and EOSError raised for the last
  error of Windows' calls of this thread (GetLastError), with that text. }
function SysErrorMessage(ErrorCode: Cardinal; AModuleHandle: THandle = 0): string;
procedure RaiseLastOSError; overload;
procedure RaiseLastOSError(LastError: Integer); overload;

{ Whether a string is an identifier: a letter or _, then letters, digits and _ (any alphabet's letters and digits), and
  with AllowDots, several such joined by points. }
function IsValidIdent(const Ident: string; AllowDots: Boolean = False): Boolean;

{ Whether a character is in a set of byte characters, as Delphi's: a WideChar beyond #$FF is in none (TO-DO-PAS
  "Native Pascal: The Reference's Smaller Gaps"). }
function CharInSet(C: AnsiChar; const CharSet: TSysCharSet): Boolean; overload;
function CharInSet(C: WideChar; const CharSet: TSysCharSet): Boolean; overload;

{ Substr's position in S, as Pos's: 0 where it is not there. }
function AnsiPos(const Substr, S: string): Integer; overload;

{ Whether Length bytes from P1 and from P2 are the same. }
function CompareMem(P1, P2: Pointer; Length: Integer): Boolean;

{ Strings of characters that end with #0 (PChar), as Delphi's: StrLen their count of characters, StrEnd the address of
  their #0 (Delphi's of PAnsiChar are in System.AnsiStrings); StrMove Count characters copied, overlapping or not; StrCopy a string copied with its
  #0, StrECopy too, giving the address of the copy's #0; StrLCopy at most MaxLen characters of one, StrPCopy and
  StrPLCopy (at most MaxLen) a string's characters, with a #0; StrCat a string appended to Dest, StrLCat as much of it
  as Dest takes in MaxLen characters; each giving Dest. StrComp, StrIComp (the letters A to Z the same in either case),
  StrLComp and StrLIComp (of MaxLen characters at most) their order: below 0, 0 or above. StrScan and StrRScan the
  first and the last of a character (#0's the end), StrPos the first of a string, nil where there is none and for an
  empty one; StrUpper and StrLower the letters a to z, or A to Z, changed in place; StrPas a PChar's string; StrAlloc a
  buffer of Size characters, StrBufSize that Size, StrNew a string copied into one (nil for nil), StrDispose a buffer
  of StrAlloc's or StrNew's freed. StrLen of a PAnsiChar too, its count of bytes, deprecated as dcc64 37.0 declares it,
  so that a call beside System.AnsiStrings' is ambiguous, E2251, as dcc64's (TO-DO-PAS "Native Pascal: W1058 Before
  Concat's E2010 With a Variant, and SysUtils' StrLen of a PAnsiChar", its probes). }
function StrLen(const Str: PChar): Cardinal; overload;
function StrLen(const Str: PAnsiChar): Cardinal; overload; deprecated 'Moved to the AnsiStrings unit';
function StrEnd(const Str: PChar): PChar; overload;
function StrMove(Dest: PChar; const Source: PChar; Count: Cardinal): PChar; overload;
function StrCopy(Dest: PChar; const Source: PChar): PChar; overload;
function StrECopy(Dest: PChar; const Source: PChar): PChar; overload;
function StrLCopy(Dest: PChar; const Source: PChar; MaxLen: Cardinal): PChar; overload;
function StrPCopy(Dest: PChar; const Source: string): PChar; overload;
function StrPLCopy(Dest: PChar; const Source: string; MaxLen: Cardinal): PChar; overload;
function StrCat(Dest: PChar; const Source: PChar): PChar; overload;
function StrLCat(Dest: PChar; const Source: PChar; MaxLen: Cardinal): PChar; overload;
function StrComp(const Str1, Str2: PChar): Integer; overload;
function StrIComp(const Str1, Str2: PChar): Integer; overload;
function StrLComp(const Str1, Str2: PChar; MaxLen: Cardinal): Integer; overload;
function StrLIComp(const Str1, Str2: PChar; MaxLen: Cardinal): Integer; overload;
function StrScan(const Str: PChar; Chr: Char): PChar; overload;
function StrRScan(const Str: PChar; Chr: Char): PChar; overload;
function StrPos(const Str1, Str2: PChar): PChar; overload;
function StrUpper(Str: PChar): PChar; overload;
function StrLower(Str: PChar): PChar; overload;
function StrPas(const Str: PChar): string; overload;
function StrAlloc(Size: Cardinal): PChar;
function StrBufSize(const Str: PChar): Cardinal;
function StrNew(const Str: PChar): PChar;
procedure StrDispose(Str: PChar);

{ Obj set to nil, then the object it held freed, as Delphi 10.4's FreeAndNil does: an operation of the compiler's. }
procedure FreeAndNil(const [ref] Obj: TObject); external '$hnir' name 'free-and-nil';

{ EAbort raised: the silent exception, which ends what the program is doing without a message. }
procedure Abort;

{ An exception's text as Delphi's ShowException gives it, 'Exception EClass in module Name at Address.', a line break and
  its message ending with a period, copied into Buffer up to Size - 1 characters and a #0; the characters copied. }
function ExceptionErrorMessage(ExceptObject: TObject; ExceptAddr: Pointer; Buffer: PChar; Size: Integer): Integer;
{ That text written to the console's output, as a console program's ShowException writes it. }
procedure ShowException(ExceptObject: TObject; ExceptAddr: Pointer);

{ Whether an object or an interface's object implements the interface whose GUID is IID (an interface type's name
  given where a TGUID is expected is its GUID), and a reference to it in Intf, which must be a variable of that
  interface (TO-DO-PAS "Native Pascal: Interfaces"). }
function Supports(const Instance: IInterface; const IID: TGUID; out Intf): Boolean; overload;
function Supports(const Instance: TObject; const IID: TGUID; out Intf): Boolean; overload;
function Supports(const Instance: IInterface; const IID: TGUID): Boolean; overload;
function Supports(const Instance: TObject; const IID: TGUID): Boolean; overload;
{ Whether a class or an ancestor implements the interface whose GUID is IID, by a property too, from the class alone, as
  Delphi's: an interface only an interface it lists descends from is not; EAccessViolation for a nil class (TO-DO-PAS
  "Native Pascal: Supports of a Class Reference"). }
function Supports(const AClass: TClass; const IID: TGUID): Boolean; overload;

{ Synchronizers of readers and writers (TO-DO-PAS "Native Pascal: System.Threading and the Remaining Synchronization
  Objects"). IReadWriteSync: what reads and writes of shared state call around them. TMultiReadExclusiveWriteSynchronizer
  (TMREWSync): any number of threads read at a time, one writes, alone; BeginRead waits while another thread writes or
  waits to write (a writer goes first), BeginWrite while any other thread reads or writes. A thread may read again while
  it reads or writes, and write again while it writes; one that begins to write while it reads gives its reads up until
  it ends writing, and BeginWrite is False where another thread wrote in between, so that what it read may have changed.
  Writers write in the order they began to wait, a thread that began to write while it read too. RevisionLevel counts
  the writes begun. TSimpleRWSync: one thread at a time reads or writes. }
type
  IReadWriteSync = interface
    ['{7B108C52-1D8F-4784-9A9B-4F2D5A1C3E70}']
    procedure BeginRead;
    procedure EndRead;
    function BeginWrite: Boolean;
    procedure EndWrite;
  end;

  { A thread's reads of a TMultiReadExclusiveWriteSynchronizer: all of them, and those counted among its readers. }
  TThreadReads = record
    Thread: Cardinal;
    Count: Integer;
    Counted: Integer;
  end;

  TMultiReadExclusiveWriteSynchronizer = class(TInterfacedObject, IReadWriteSync)
  private
    FLock: Pointer;
    FChanged: Pointer;
    FReaders: Integer;
    FWriter: Cardinal;
    FWriteDepth: Integer;
    FWaitingWriters: Integer;
    FRevision: Cardinal;
    FTicket: Cardinal;
    FServing: Cardinal;
    FReads: TArray<TThreadReads>;
    function ReadsOf(Thread: Cardinal; Add: Boolean): Integer;
  public
    constructor Create;
    procedure BeginRead;
    procedure EndRead;
    function BeginWrite: Boolean;
    procedure EndWrite;
    property RevisionLevel: Cardinal read FRevision;
  end;

  TMREWSync = TMultiReadExclusiveWriteSynchronizer;

  TSimpleRWSync = class(TInterfacedObject, IReadWriteSync)
  private
    FLock: Pointer;
  public
    constructor Create;
    procedure BeginRead;
    procedure EndRead;
    function BeginWrite: Boolean;
    procedure EndWrite;
  end;

{ What the VCL uses besides (TO-DO-PAS "Native Pascal: System.SysUtils for the VCL"), with Delphi 13's names and
  parameters. }
type
  { A Word's bytes, the low one first. }
  WordRec = packed record
    case Integer of
      0: (Lo, Hi: Byte);
      1: (Bytes: array[0..1] of Byte);
  end;

  { A procedure of no parameters (AddExitProc), and a function asked whether the program may end (AddTerminateProc). }
  TProcedure = procedure;
  TTerminateProc = function: Boolean;

  { A character's place in a multibyte character: alone, its first unit, or a later one (ByteType). }
  TMbcsByteType = (mbSingleByte, mbLeadByte, mbTrailByte);

  { The user's locale (SysLocale): its identifier, its primary language and sublanguage, and whether Windows is set for
    East Asian or for Middle Eastern languages. }
  TSysLocale = packed record
    DefaultLCID: TLocaleID;
    PriLangID: Integer;
    SubLangID: Integer;
    FarEast: Boolean;
    MiddleEast: Boolean;
  end;

  { The operating system the program runs on: its architecture, platform, version, build, service pack and name; Check
    whether it is a version or a later one. Its class constructor fills it, as Delphi's does. }
  TOSVersion = record
  public type
    TArchitecture = (arIntelX86, arIntelX64, arARM32, arARM64);
    TPlatform = (pfWindows, pfMacOS, pfiOS, pfAndroid, pfWinRT, pfLinux);
  public const
    AllArchitectures = [arIntelX86, arIntelX64, arARM32, arARM64];
    AllPlatforms = [pfWindows, pfMacOS, pfiOS, pfAndroid, pfWinRT, pfLinux];
  private
    class var FArchitecture: TArchitecture;
    class var FBuild: Integer;
    class var FMajor: Integer;
    class var FMinor: Integer;
    class var FName: string;
    class var FPlatform: TPlatform;
    class var FServicePackMajor: Integer;
    class var FServicePackMinor: Integer;
    class constructor Create;
  public
    class function Check(AMajor: Integer): Boolean; overload; static;
    class function Check(AMajor, AMinor: Integer): Boolean; overload; static;
    class function Check(AMajor, AMinor, AServicePackMajor: Integer): Boolean; overload; static;
    class function ToString: string; static;
    class property Architecture: TArchitecture read FArchitecture;
    class property Build: Integer read FBuild;
    class property Major: Integer read FMajor;
    class property Minor: Integer read FMinor;
    class property Name: string read FName;
    class property Platform: TPlatform read FPlatform;
    class property ServicePackMajor: Integer read FServicePackMajor;
    class property ServicePackMinor: Integer read FServicePackMinor;
  end;

  TArchitectures = set of TOSVersion.TArchitecture;
  TPlatforms = set of TOSVersion.TPlatform;

var
  SysLocale: TSysLocale;
  { The prefix of hexadecimal numbers shown, Pascal's. }
  HexDisplayPrefix: string = '$';

{ The Windows version: its platform (2, VER_PLATFORM_WIN32_NT), major and minor version, build and service pack's text;
  CheckWin32Version whether it is AMajor.AMinor or a later one. GetFileVersion: the most significant 32 bits of a file's
  version (its major and minor version), Cardinal(-1) where it has none. }
function Win32Platform: Integer;
function Win32MajorVersion: Integer;
function Win32MinorVersion: Integer;
function Win32BuildNumber: Integer;
function Win32CSDVersion: string;
function CheckWin32Version(AMajor: Integer; AMinor: Integer = 0): Boolean;
function GetFileVersion(const AFileName: string): Cardinal;

{ A library loaded with Windows' error mode ErrorMode for the call (SEM_NOOPENFILEERRORBOX's $8000: no message box where
  it is missing), 0 where it fails. }
function SafeLoadLibrary(const FileName: string; ErrorMode: UINT = $8000): HMODULE;

{ A locale's information as text (Windows' GetLocaleInfo), Default where it has none; GetFormatSettings sets SysLocale and
  FormatSettings again. }
function GetLocaleStr(Locale, LocaleType: Integer; const Default: string): string;
procedure GetFormatSettings;

{ A string of the program's string table, '' where it has none. }
function LoadStr(Ident: NativeUInt): string;

{ A character's place in a string of UTF-16 characters: a surrogate pair's first or second, or alone (Index from 1 in a
  string, from 0 in a PChar); IsLeadChar whether a character is a surrogate, or a byte a lead byte of the system's code
  page. ByteLength: a string's bytes. }
function ByteType(const S: string; Index: Integer): TMbcsByteType; overload;
function StrByteType(Str: PChar; Index: Cardinal): TMbcsByteType; overload;
function IsLeadChar(C: AnsiChar): Boolean; overload;
function IsLeadChar(C: Byte): Boolean; overload;
function IsLeadChar(C: WideChar): Boolean; overload;
function ByteLength(const S: string): Integer; overload;
function ByteLength(const S: RawByteString): Integer; overload;

{ PChar's routines: a character's first and last place in a string (nil for none); two strings' first MaxLen characters
  compared as AnsiCompareText compares; the next character (past a surrogate pair's two); Format's text in Buffer, which
  is returned. FmtStr: Format's text in Result. }
function AnsiStrScan(Str: PWideChar; Chr: WideChar): PWideChar; overload;
function AnsiStrRScan(Str: PWideChar; Chr: WideChar): PWideChar; overload;
function AnsiStrLIComp(S1, S2: PWideChar; MaxLen: Cardinal): Integer; overload;
function StrNextChar(const Str: PWideChar): PWideChar; overload;
function StrFmt(Buffer, Format: PWideChar; const Args: array of const): PWideChar; overload;
function StrFmt(Buffer, Format: PWideChar; const Args: array of const; const AFormatSettings: TFormatSettings): PWideChar; overload;
procedure FmtStr(var Result: string; const Format: string; const Args: array of const); overload;
procedure FmtStr(var Result: string; const Format: string; const Args: array of const; const AFormatSettings: TFormatSettings); overload;

{ A string's line breaks made Style's, each CR, LF or CR LF one break; a string's last character's address, nil for the
  empty string; a WideString in the upper or the lower case of its letters, as AnsiUpperCase and AnsiLowerCase. }
function AdjustLineBreaks(const S: string; Style: TTextLineBreakStyle = tlbsCRLF): string;
function AnsiLastChar(const S: UnicodeString): PWideChar; overload;
function WideUpperCase(const S: WideString): WideString;
function WideLowerCase(const S: WideString): WideString;

{ A TDateTime as Windows' TSystemTime, and back. }
procedure DateTimeToSystemTime(const DateTime: TDateTime; var SystemTime: TSystemTime);
function SystemTimeToDateTime(const SystemTime: TSystemTime): TDateTime;

{ A list's index outside 0..AMaxIndex: its message, naming the index, the list (its class, <nil> for none) and its
  range, or that it is empty where AMaxIndex is negative; EListError or ERangeError of it raised. }
function ListIndexErrorMsg(AIndex, AMaxIndex: NativeInt; const AListObjName: string): string; overload;
function ListIndexErrorMsg(AIndex, AMaxIndex: NativeInt; AListObj: TObject): string; overload;
procedure ListIndexError(AIndex, AMaxIndex: NativeInt; AListObj: TObject); noreturn;
procedure RangeIndexError(AIndex, AMaxIndex: NativeInt; AListObj: TObject); noreturn;

{ Whether two method pointers' code addresses (@M) are one. }
function DelegatesEqual(A, B: Pointer): Boolean;

{ Procedures the unit calls as it is finalized, the last added first (AddExitProc); functions CallTerminateProcs asks, in
  the order they were added, whether the program may end, False at the first that says no (AddTerminateProc). }
procedure AddExitProc(Proc: TProcedure);
procedure AddTerminateProc(TerminateProc: TTerminateProc);
function CallTerminateProcs: Boolean;

{ What the compiler calls: EAbstractError raised where an abstract method is called, and what the program does with an
  exception it does not handle, as Delphi's SysUtils does in a console program: "Exception EClass in module Name at
  Offset.", the message ending with a period and an empty line written to the standard error, and exit code 1 (TO-DO-PAS
  "Native Pascal: The Unhandled Exception's Line With SysUtils as dcc64's"); then the frames where it was first raised,
  an Exception's (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"). }
procedure _RaiseAbstractError;
function _UnhandledException(E: TObject): Integer;
{ What an `as` with an interface does where the object does not give it: EIntfCastError raised, as Delphi's. }
procedure _RaiseIntfCastError;
{ What the compiler's EAccessViolation failure and fault constructors call: sets E's ExceptionRecord and message as
  Delphi's for Code, Data and Access (0 Read, 1 Write, 8 Execution; access-violation-v1-draft.md, section 5.6). }
procedure _AccessViolation(E: EAccessViolation; Code, Data: Pointer; Access: Integer);
{ Cross-language stack trace hook ("Across" slice 8): returns '' in a Pascal-only program, wired by NlibJoin to
  System.Exception.get_StackTrace() when joined with C#'s core. }
function _ExceptionStackTrace(E: Exception): string;

implementation

uses
  System.SysConst, System.RTLConsts;

{ Exception }

constructor Exception.Create(const Msg: string);
begin
  FMessage := Msg;
end;

constructor Exception.CreateFmt(const Msg: string; const Args: array of const);
begin
  FMessage := Format(Msg, Args);
end;

constructor Exception.CreateRes(Ident: NativeUInt);
begin
  FMessage := LoadStr(Ident);
end;

constructor Exception.CreateRes(ResStringRec: PResStringRec);
begin
  FMessage := LoadResString(ResStringRec);
end;

{ EInOutError and EInOutArgumentException }

{ A message with the path it concerns on a line of its own, in brackets. }
function MessageWithPath(const Msg, Path: string): string;
begin
  Result := Msg + sLineBreak + '[' + Path + ']';
end;

constructor EInOutError.Create(const Msg, Path: string);
begin
  inherited Create(MessageWithPath(Msg, Path));
  Self.Path := Path;
end;

constructor EInOutError.CreateRes(ResStringRec: PResStringRec; const Path: string);
begin
  inherited Create(MessageWithPath(LoadResString(ResStringRec), Path));
  Self.Path := Path;
end;

constructor EInOutArgumentException.Create(const Msg, Path: string);
begin
  inherited Create(MessageWithPath(Msg, Path));
  Self.Path := Path;
end;

constructor EInOutArgumentException.CreateRes(ResStringRec: PResStringRec; const Path: string);
begin
  inherited Create(MessageWithPath(LoadResString(ResStringRec), Path));
  Self.Path := Path;
end;

constructor Exception.CreateResFmt(Ident: NativeUInt; const Args: array of const);
begin
  FMessage := Format(LoadStr(Ident), Args);
end;

constructor Exception.CreateResFmt(ResStringRec: PResStringRec; const Args: array of const);
begin
  FMessage := Format(LoadResString(ResStringRec), Args);
end;

constructor Exception.CreateHelp(const Msg: string; AHelpContext: Integer);
begin
  FMessage := Msg;
  FHelpContext := AHelpContext;
end;

function Exception.GetBaseException: Exception;
begin
  Result := Self;
  while Result.FInnerException <> nil do
    Result := Result.FInnerException;
end;

function Exception.GetMessage: string;
begin
  Result := FMessage;
end;

function Exception.ToString: string;
begin
  Result := FMessage;
end;

function _ExceptionStackTrace(E: Exception): string;
begin
  Result := '';
end;

{ Delphi's stack information and the frames an exception keeps (TO-DO-PAS "npas: -g and the Unhandled Exception's
  Frames"; Documents/architecture/native-debug-info-v1-draft.md, section 7.3), as dcc64 37.0 runs a program's hooks:
  GetExceptionStackInfoProc asked at each raise of an Exception (not raise; in a handler, nor a raise of another object),
  what it gave before let go after it; StackTrace GetStackInfoStringProc's text of StackInfo, nil too, where that is set,
  else empty; CleanUpStackInfoProc given StackInfo, where it is not nil, as the exception is destroyed. }

type
  { The frames System's _Raising kept for an exception where it was first raised: their count, then their return
    addresses, the raising routine's first, in a block of Windows' memory (LocalAlloc: no exception where there is none)
    of the count's size, which the exception frees as it is destroyed. }
  TKeptFrames = record
    Count: NativeInt;
    Frames: array[0..59] of Pointer;
  end;
  PKeptFrames = ^TKeptFrames;

{$IFDEF POSIX}
function PosixMalloc(Size: NativeUInt): Pointer; cdecl; external 'libSystem.B.dylib' name 'malloc';
procedure PosixFree(P: Pointer); cdecl; external 'libSystem.B.dylib' name 'free';
function LocalAlloc(Flags: Cardinal; Bytes: NativeUInt): Pointer;
begin
  Result := PosixMalloc(Bytes);
  if (Result <> nil) and ((Flags and $40) <> 0) then
    FillChar(Result^, Bytes, 0);
end;
function LocalFree(Memory: Pointer): Pointer;
begin
  if Memory <> nil then
    PosixFree(Memory);
  Result := nil;
end;
{$ELSE}
function LocalAlloc(Flags: Cardinal; Bytes: NativeUInt): Pointer; stdcall; external 'kernel32.dll' name 'LocalAlloc';
function LocalFree(Memory: Pointer): Pointer; stdcall; external 'kernel32.dll' name 'LocalFree';
{$ENDIF}

destructor Exception.Destroy;
begin
  if (FStackInfo <> nil) and Assigned(CleanUpStackInfoProc) then
    CleanUpStackInfoProc(FStackInfo);
  if FFrames <> nil then
    LocalFree(FFrames);
  if (TObject.ClassParent = nil) and (FInnerException <> nil) then
    FInnerException.Free;
  inherited Destroy;
end;

function Exception.GetStackTrace: string;
begin
  if Assigned(GetStackInfoStringProc) then
    Result := GetStackInfoStringProc(FStackInfo)
  else
    Result := _ExceptionStackTrace(Self);
end;

procedure Exception.RaisingException(P: PExceptionRecord);
var
  Info: Pointer;
begin
  if not Assigned(GetExceptionStackInfoProc) then
    Exit;
  Info := GetExceptionStackInfoProc(P);
  if (FStackInfo <> nil) and Assigned(CleanUpStackInfoProc) then
    CleanUpStackInfoProc(FStackInfo);
  FStackInfo := Info;
end;

{ System's _RaisingProc, which this unit's initialization sets: an Exception keeps the frames where it is first raised,
  for a hardware fault from the faulting routine on (leaving out the fault constructor, __nc_fault_throw and
  __nc_fault_entry, found by the mark after __nc_fault_entry's call, as NativeCore's StackTraces.FromFault finds it),
  then its RaisingException is given the fault's TExceptionRecord where it is a first-raised EExternal with one, else
  the raise's TExceptionRecord as Delphi's describes a raise (the code $0EEDFADE, not continuable, its address the
  raising routine's or what raise … at gave, ExceptAddr and ExceptObject its two parameters). Another object keeps
  nothing. }
procedure ExceptionRaising(E: TObject; Address: Pointer; Frames: PPointer; Count: Integer);
const
  FaultAt = UInt64($5441544C554146CC);
  FaultIn = UInt64($4E49544C554146CC);
var
  Raised: Exception;
  Kept: PKeptFrames;
  Rec: TExceptionRecord;
  Start, Left, I: Integer;
  FirstRaise, HasRecord, AdjustFirst: Boolean;
  FaultRec: PExceptionRecord;
  Frame: Pointer;
  Mark: UInt64;
begin
  if not (E is Exception) or not (E is TObject) then
    Exit;
  Raised := Exception(E);
  FirstRaise := Raised.FFrames = nil;
  FaultRec := nil;
  if FirstRaise then
  begin
    if Raised is EExternal then
      FaultRec := EExternal(Raised).ExceptionRecord
    else if Raised is EAccessViolation then
      FaultRec := EAccessViolation(Raised).ExceptionRecord;
  end;
  HasRecord := FaultRec <> nil;
  Start := 0;
  Left := Count;
  AdjustFirst := False;
  if HasRecord then
    for I := 0 to Count - 1 do
    begin
      Frame := PPointer(NativeUInt(Frames) + NativeUInt(I) * SizeOf(Pointer))^;
      if Frame <> nil then
      begin
        Mark := PUInt64(Frame)^;
        if (Mark = FaultAt) or (Mark = FaultIn) then
        begin
          Start := I + 1;
          Left := Count - Start;
          AdjustFirst := Mark = FaultAt;
          Break;
        end;
      end;
    end;
  if FirstRaise and (Left > 0) then
  begin
    Kept := LocalAlloc(0, SizeOf(Pointer) * NativeUInt(Left + 1));
    if Kept <> nil then
    begin
      Kept^.Count := Left;
      for I := 0 to Left - 1 do
        Kept^.Frames[I] := PPointer(NativeUInt(Frames) + NativeUInt(Start + I) * SizeOf(Pointer))^;
      if AdjustFirst then
        Kept^.Frames[0] := Pointer(NativeUInt(Kept^.Frames[0]) + 1);
      Raised.FFrames := Kept;
    end;
  end;
  if HasRecord then
    Raised.RaisingException(FaultRec)
  else
  begin
    FillChar(Rec, SizeOf(Rec), 0);
    Rec.ExceptionCode := $0EEDFADE;
    Rec.ExceptionFlags := 1;
    Rec.ExceptionAddress := Address;
    Rec.NumberParameters := 2;
    Rec.ExceptAddr := Rec.ExceptionAddress;
    Rec.ExceptObject := Pointer(E);
    Raised.RaisingException(@Rec);
  end;
end;

procedure Abort;
begin
  { At its caller's address, as Delphi's (TO-DO-PAS "Native Pascal: Abort's ExceptAddr as Its Caller's"). }
  raise EAbort.Create('Operation aborted') at ReturnAddress;
end;

{ ExceptionErrorMessage's text. }
function ExceptionText(ExceptObject: TObject; ExceptAddr: Pointer): string;
var
  Text: string;
begin
  if ExceptObject is Exception then
    Text := Exception(ExceptObject).Message
  else
    Text := '';
  if (Text = '') or (Text[Length(Text)] <> '.') then
    Text := Text + '.';
  Result := Format('Exception %s in module %s at %p.', [ExceptObject.ClassName, ExtractFileName(ParamStr(0)), ExceptAddr])
    + sLineBreak + Text;
end;

function ExceptionErrorMessage(ExceptObject: TObject; ExceptAddr: Pointer; Buffer: PChar; Size: Integer): Integer;
var
  Text: string;
begin
  Result := 0;
  if (Buffer = nil) or (Size <= 0) then
    Exit;
  Text := ExceptionText(ExceptObject, ExceptAddr);
  Result := Length(Text);
  if Result > Size - 1 then
    Result := Size - 1;
  if Result > 0 then
    Move(PChar(Text)^, Buffer^, Result * SizeOf(Char));
  PChar(NativeUInt(Buffer) + NativeUInt(Result) * SizeOf(Char))^ := #0;
end;

procedure ShowException(ExceptObject: TObject; ExceptAddr: Pointer);
begin
  WriteLn(ExceptionText(ExceptObject, ExceptAddr));
end;

function Supports(const Instance: IInterface; const IID: TGUID; out Intf): Boolean;
begin
  Result := (Instance <> nil) and (Instance.QueryInterface(IID, Intf) = S_OK);
end;

{ An object is asked through its IInterface where its class lists one (TInterfacedObject does), a reference that counts
  the object until Supports returns, then by GetInterface where that refuses, as dcc64 37.0's Supports asks it: an
  object whose count was 0 is destroyed as the reference goes, unless Intf now holds it (TO-DO-PAS "Native Pascal:
  Supports of an Object Whose Count Is 0 Frees It"). }
function Supports(const Instance: TObject; const IID: TGUID; out Intf): Boolean;
var
  Unknown: IInterface;
begin
  Result := False;
  if Instance = nil then
    Exit;
  if Instance.GetInterface(IInterface, Unknown) then
    Result := Unknown.QueryInterface(IID, Intf) = S_OK;
  if not Result then
    Result := Instance.GetInterface(IID, Intf);
end;

{ The reference found is a Pascal interface's two words or, where IID is a COM interface's, a COM reference's one, which
  System's _ReleaseQueried tells apart and releases (TO-DO-PAS "Native Pascal: COM's Remaining Parts"). }
function Supports(const Instance: IInterface; const IID: TGUID): Boolean;
var
  Found: array[0..1] of Pointer;
begin
  Found[0] := nil;
  Found[1] := nil;
  Result := Supports(Instance, IID, Found);
  _ReleaseQueried(@Found);
end;

function Supports(const Instance: TObject; const IID: TGUID): Boolean;
var
  Found: array[0..1] of Pointer;
begin
  Found[0] := nil;
  Found[1] := nil;
  Result := Supports(Instance, IID, Found);
  _ReleaseQueried(@Found);
end;

function Supports(const AClass: TClass; const IID: TGUID): Boolean;
begin
  Result := _ClassGetInterface(AClass, IID);
end;

procedure _RaiseAbstractError;
begin
  raise EAbstractError.Create('Abstract Error');
end;

procedure _RaiseIntfCastError;
begin
  raise EIntfCastError.Create('Interface not supported');
end;

function IntToStr(Value: Integer): string;
begin
  Result := IntToStr(Int64(Value));
end;

function IntToStr(Value: Int64): string;
var
  Digits: array[0..19] of Char;
  Count: Integer;
  Magnitude: UInt64;
begin
  { The magnitude of Int64's lowest value is not an Int64's, but is a UInt64's. }
  if Value < 0 then
    Magnitude := UInt64(-(Value + 1)) + 1
  else
    Magnitude := Value;
  Count := 0;
  repeat
    Digits[Count] := Chr(Ord('0') + Integer(Magnitude mod 10));
    Magnitude := Magnitude div 10;
    Inc(Count);
  until Magnitude = 0;
  if Value < 0 then
    Result := '-'
  else
    Result := '';
  while Count > 0 do
  begin
    Dec(Count);
    Result := Result + Digits[Count];
  end;
end;

function UIntToStr(Value: UInt64): string;
var
  Digits: array[0..19] of Char;
  Count: Integer;
  Rest: UInt64;
begin
  Rest := Value;
  Count := 0;
  repeat
    Digits[Count] := Chr(Ord('0') + Integer(Rest mod 10));
    Rest := Rest div 10;
    Inc(Count);
  until Rest = 0;
  Result := '';
  while Count > 0 do
  begin
    Dec(Count);
    Result := Result + Digits[Count];
  end;
end;

function UIntToStr(Value: Cardinal): string;
begin
  Result := UIntToStr(UInt64(Value));
end;

{ Value's hexadecimal digits in capitals, at least Digits of them. }
function HexOf(Value: UInt64; Digits: Integer): string;
var
  Rest: UInt64;
  Digit: Integer;
begin
  Rest := Value;
  Result := '';
  repeat
    Digit := Integer(Rest and 15);
    if Digit < 10 then
      Result := Chr(Ord('0') + Digit) + Result
    else
      Result := Chr(Ord('A') + Digit - 10) + Result;
    Rest := Rest shr 4;
  until Rest = 0;
  while Length(Result) < Digits do
    Result := '0' + Result;
end;

function IntToHex(Value: Int8): string;
begin
  Result := HexOf(UInt64(Int64(Value)) and $FF, 2);
end;

function IntToHex(Value: UInt8): string;
begin
  Result := HexOf(Value, 2);
end;

function IntToHex(Value: Int16): string;
begin
  Result := HexOf(UInt64(Int64(Value)) and $FFFF, 4);
end;

function IntToHex(Value: UInt16): string;
begin
  Result := HexOf(Value, 4);
end;

function IntToHex(Value: Int32): string;
begin
  Result := HexOf(UInt64(Int64(Value)) and $FFFFFFFF, 8);
end;

function IntToHex(Value: UInt32): string;
begin
  Result := HexOf(Value, 8);
end;

function IntToHex(Value: Int64): string;
begin
  Result := HexOf(UInt64(Value), 16);
end;

function IntToHex(Value: UInt64): string;
begin
  Result := HexOf(Value, 16);
end;

function IntToHex(Value: Int32; Digits: Integer): string;
begin
  Result := HexOf(UInt64(Int64(Value)) and $FFFFFFFF, Digits);
end;

function IntToHex(Value: UInt32; Digits: Integer): string;
begin
  Result := HexOf(Value, Digits);
end;

function IntToHex(Value: Int64; Digits: Integer): string;
begin
  Result := HexOf(UInt64(Value), Digits);
end;

function IntToHex(Value: UInt64; Digits: Integer): string;
begin
  Result := HexOf(Value, Digits);
end;

{ The integer a text gives, as StrToInt's and StrToInt64's: Bits, 32 or 64, the bits of its type. }
function ParseInteger(const S: string; Bits: Integer; out Value: Int64): Boolean;
var
  Text: string;
  I, Digit: Integer;
  Negative, Hex: Boolean;
  Magnitude, Limit: UInt64;
begin
  Result := False;
  Value := 0;
  Text := Trim(S);
  I := 1;
  Negative := False;
  if (Text <> '') and ((Text[1] = '-') or (Text[1] = '+')) then
  begin
    Negative := Text[1] = '-';
    I := 2;
  end;
  Hex := False;
  if (I <= Length(Text)) and ((Text[I] = '$') or (Text[I] = 'x') or (Text[I] = 'X')) then
  begin
    Hex := True;
    Inc(I);
  end
  else if (I < Length(Text)) and (Text[I] = '0') and ((Text[I + 1] = 'x') or (Text[I + 1] = 'X')) then
  begin
    Hex := True;
    Inc(I, 2);
  end;
  if I > Length(Text) then
    Exit;
  { The largest magnitude: all the type's bits for hexadecimal digits, its largest or its lowest value for decimal ones. }
  if Hex and (Bits = 64) then
    Limit := High(UInt64)
  else if Hex then
    Limit := $FFFFFFFF
  else if Bits = 64 then
    Limit := UInt64(High(Int64)) + UInt64(Ord(Negative))
  else
    Limit := UInt64(High(Integer)) + UInt64(Ord(Negative));
  Magnitude := 0;
  while I <= Length(Text) do
  begin
    case Text[I] of
      '0'..'9': Digit := Ord(Text[I]) - Ord('0');
      'A'..'F': Digit := Ord(Text[I]) - Ord('A') + 10;
      'a'..'f': Digit := Ord(Text[I]) - Ord('a') + 10;
    else
      Exit;
    end;
    if Hex then
    begin
      if Magnitude > (Limit - UInt64(Digit)) div 16 then
        Exit;
      Magnitude := Magnitude * 16 + UInt64(Digit);
    end
    else
    begin
      if (Digit > 9) or (Magnitude > (Limit - UInt64(Digit)) div 10) then
        Exit;
      Magnitude := Magnitude * 10 + UInt64(Digit);
    end;
    Inc(I);
  end;
  { The digits' bits: an Integer's for 32 hexadecimal bits, an Int64's beyond High(Int64), negated after a minus sign
    (but for Low(Int64), which is its own negation). }
  if Hex and (Bits = 32) and (Magnitude > $7FFFFFFF) then
    Value := Int64(Magnitude) - $100000000
  else if Magnitude > UInt64(High(Int64)) then
    Value := -Int64(not Magnitude) - 1
  else
    Value := Int64(Magnitude);
  if Negative and (Value <> Low(Int64)) then
    Value := -Value;
  Result := True;
end;

function StrToInt(const S: string): Integer;
begin
  if not TryStrToInt(S, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid integer value');
end;

function StrToIntDef(const S: string; Default: Integer): Integer;
begin
  if not TryStrToInt(S, Result) then
    Result := Default;
end;

{ Val's value, which it gives with False where S is no Integer, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Val's Value
  After an Error"); and so of the others. }
function TryStrToInt(const S: string; out Value: Integer): Boolean;
var
  Code: Integer;
begin
  Val(S, Value, Code);
  Result := Code = 0;
end;

function StrToInt64(const S: string): Int64;
begin
  if not TryStrToInt64(S, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid integer value');
end;

function StrToInt64Def(const S: string; const Default: Int64): Int64;
begin
  if not TryStrToInt64(S, Result) then
    Result := Default;
end;

function TryStrToInt64(const S: string; out Value: Int64): Boolean;
var
  Code: Integer;
begin
  Val(S, Value, Code);
  Result := Code = 0;
end;

function StrToUInt(const S: string): Cardinal;
begin
  if not TryStrToUInt(S, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid integer value');
end;

function StrToUIntDef(const S: string; Default: Cardinal): Cardinal;
begin
  if not TryStrToUInt(S, Result) then
    Result := Default;
end;

{ An Int64 as Val reads one, False where it is not a Cardinal's, its low 32 bits given (-12 4294967284), as dcc64 37.0's. }
function TryStrToUInt(const S: string; out Value: Cardinal): Boolean;
var
  Code: Integer;
  Parsed: Int64;
begin
  Val(S, Parsed, Code);
  Value := Cardinal(Parsed);
  Result := (Code = 0) and (Parsed >= 0) and (Parsed <= High(Cardinal));
end;

function StrToUInt64(const S: string): UInt64;
begin
  if not TryStrToUInt64(S, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid integer value');
end;

function StrToUInt64Def(const S: string; const Default: UInt64): UInt64;
begin
  if not TryStrToUInt64(S, Result) then
    Result := Default;
end;

function TryStrToUInt64(const S: string; out Value: UInt64): Boolean;
var
  Code: Integer;
begin
  Val(S, Value, Code);
  Result := Code = 0;
end;

{$IFDEF POSIX}
{$IFDEF LINUX}
function PosixGetRandom(Buf: Pointer; Len: NativeUInt; Flags: Cardinal): NativeInt; cdecl; external 'libc.so.6' name 'getrandom';
{$ELSE}
procedure PosixArc4RandomBuf(Buf: Pointer; Len: NativeUInt); cdecl; external 'libSystem.B.dylib' name 'arc4random_buf';
{$ENDIF}
function CoCreateGuid(out Guid: TGUID): HResult;
begin
{$IFDEF LINUX}
  PosixGetRandom(@Guid, SizeOf(TGUID), 0);
{$ELSE}
  PosixArc4RandomBuf(@Guid, SizeOf(TGUID));
{$ENDIF}
  Guid.D3 := (Guid.D3 and $0FFF) or $4000;
  Guid.D4[0] := (Guid.D4[0] and $3F) or $80;
  Result := 0;
end;
{$ELSE}
function CoCreateGuid(out Guid: TGUID): HResult; stdcall; external 'ole32.dll' name 'CoCreateGuid';
{$ENDIF}

function CreateGUID(out Guid: TGUID): HResult;
begin
  Result := CoCreateGuid(Guid);
end;

function GUIDToString(const Guid: TGUID): string;
begin
  Result := '{' + IntToHex(Int64(Guid.D1), 8) + '-' + IntToHex(Int64(Guid.D2), 4) + '-' + IntToHex(Int64(Guid.D3), 4) + '-'
    + IntToHex(Int64(Guid.D4[0]), 2) + IntToHex(Int64(Guid.D4[1]), 2) + '-' + IntToHex(Int64(Guid.D4[2]), 2)
    + IntToHex(Int64(Guid.D4[3]), 2) + IntToHex(Int64(Guid.D4[4]), 2) + IntToHex(Int64(Guid.D4[5]), 2)
    + IntToHex(Int64(Guid.D4[6]), 2) + IntToHex(Int64(Guid.D4[7]), 2) + '}';
end;

{ The value of Count hexadecimal digits of S from Start, False where one is not a digit. }
function HexDigits(const S: string; Start, Count: Integer; out Value: UInt64): Boolean;
var
  I: Integer;
begin
  Value := 0;
  for I := Start to Start + Count - 1 do
    case S[I] of
      '0'..'9': Value := Value * 16 + UInt64(Ord(S[I]) - Ord('0'));
      'A'..'F': Value := Value * 16 + UInt64(Ord(S[I]) - Ord('A') + 10);
      'a'..'f': Value := Value * 16 + UInt64(Ord(S[I]) - Ord('a') + 10);
    else
      Exit(False);
    end;
  Result := True;
end;

function StringToGUID(const S: string): TGUID;
var
  Part: UInt64;
  I: Integer;
  Valid: Boolean;
begin
  Valid := (Length(S) = 38) and (S[1] = '{') and (S[10] = '-') and (S[15] = '-') and (S[20] = '-') and (S[25] = '-')
    and (S[38] = '}');
  if Valid and HexDigits(S, 2, 8, Part) then
    Result.D1 := Cardinal(Part)
  else
    Valid := False;
  if Valid and HexDigits(S, 11, 4, Part) then
    Result.D2 := Word(Part)
  else
    Valid := False;
  if Valid and HexDigits(S, 16, 4, Part) then
    Result.D3 := Word(Part)
  else
    Valid := False;
  for I := 0 to 7 do
    if Valid and HexDigits(S, 21 + 2 * I + Ord(I >= 2), 2, Part) then
      Result.D4[I] := Byte(Part)
    else
      Valid := False;
  if not Valid then
    raise EConvertError.Create('''' + S + ''' is not a valid GUID value');
end;

function IsEqualGUID(const Guid1, Guid2: TGUID): Boolean;
var
  I: Integer;
begin
  Result := (Guid1.D1 = Guid2.D1) and (Guid1.D2 = Guid2.D2) and (Guid1.D3 = Guid2.D3);
  for I := 0 to 7 do
    if Guid1.D4[I] <> Guid2.D4[I] then
      Result := False;
end;

function BoolToStr(B: Boolean; UseBoolStrs: Boolean): string;
begin
  if UseBoolStrs and B then
    Result := 'True'
  else if UseBoolStrs then
    Result := 'False'
  else if B then
    Result := '-1'
  else
    Result := '0';
end;

function TryStrToBool(const S: string; out Value: Boolean): Boolean;
var
  Number: Int64;
begin
  Result := True;
  Value := False;
  if SameText(Trim(S), 'True') then
    Value := True
  else if not SameText(Trim(S), 'False') then
  begin
    Result := ParseInteger(S, 64, Number);
    Value := Result and (Number <> 0);
  end;
end;

function StrToBool(const S: string): Boolean;
begin
  if not TryStrToBool(S, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid boolean value');
end;

const
  { The Decimals of FloatDigits and CurrencyDigits that limits no digit; any other, below 0 too, limits them to that
    many after the point (FloatToStrF's Digits -1 to the tens, as dcc64 37.0 rounds them). }
  AnyDecimals = -1000000;

{ Text, a number's digits, cut to its first Count (0 or more), and one added to the last of them where Up: the nines
  carried, to a digit more and one more to Exponent where all are nines. }
procedure RoundDigits(var Text: string; Count: Integer; Up: Boolean; var Exponent: Integer);
var
  I: Integer;
begin
  Text := System.Copy(Text, 1, Count);
  if not Up then
    Exit;
  I := Count;
  while (I > 0) and (Text[I] = '9') do
  begin
    Text[I] := '0';
    Dec(I);
  end;
  if I = 0 then
  begin
    Text := '1' + Text;
    Inc(Exponent);
  end
  else
    Text[I] := Chr(Ord(Text[I]) + 1);
end;

{ X, above 0, scaled to 18 digits as dcc64 37.0 scales a real (TO-DO-PAS "Native Pascal: SysUtils' Real Digits Where
  dcc64 Scales to 18 Digits", fitted to its probes): K, an estimate of the power of ten of X's first digit from its
  binary exponent E (X is M times 2^E, M from 1 to below 2, a subnormal's E by its first bit), E times 1233 divided by
  4096 rounded down; X times 10 to the power N = 17 - K in three steps, by 10^B, then by 10^(32A), then by 10^(256C),
  where the magnitude of N is 256C + 32A + B, B below 32 and A below 8 (each part of N's sign), each product or quotient
  rounded to the nearest double; where that is 10^18 or more, divided by ten and K one more. Exponent is K + 1. The
  result is at least 10^17 but where the estimate is one too high, in two binades (E -681 and -877), where it is below
  and its digits begin with a 0, as dcc64 writes them (2^-681 at 17 digits 0.9967194951097568E-205). }
function ScaledToDigits(X: Double; out Exponent: Integer): Double;
var
  Bits: UInt64;
  Binary, Estimate, N, Sign: Integer;
begin
  Bits := PUInt64(@X)^;
  Binary := Integer((Bits shr 52) and $7FF);
  if Binary = 0 then
  begin
    Bits := Bits and $FFFFFFFFFFFFF;
    Binary := -1075;
    while Bits <> 0 do
    begin
      Inc(Binary);
      Bits := Bits shr 1;
    end;
  end
  else
    Binary := Binary - 1023;
  Estimate := Binary * 1233;
  if Estimate >= 0 then
    Estimate := Estimate div 4096
  else
    Estimate := -((4095 - Estimate) div 4096);
  N := 17 - Estimate;
  Sign := 1;
  if N < 0 then
  begin
    Sign := -1;
    N := -N;
  end;
  X := _TimesPower10(X, Sign * (N mod 32));
  X := _TimesPower10(X, Sign * (N mod 256 - N mod 32));
  X := _TimesPower10(X, Sign * (N - N mod 256));
  if X >= 1E18 then
  begin
    X := X / 10;
    Inc(Estimate);
  end;
  Exponent := Estimate + 1;
  Result := X;
end;

{ A real's significant digits, as dcc64 37.0's FloatToStrF finds them: Digits, without the zeros at their end, and
  Exponent, Value's magnitude being 0.Digits times 10 to the power Exponent; at most Precision of them (2 to 18), and,
  where Decimals is not AnyDecimals, none beyond the Decimals-th after the point. They are the 18 digits of the value
  scaled by ScaledToDigits, rounded a half up: so -12.055 (-12.0549999999999997...) is -12.06 at 2 decimals,
  99999999999999.95 (99999999999999.953125) 99999999999999.9 at 15 digits and 13.200000000000001 1.3200000000000000E+1
  at 17, as in dcc64, where the exact value's digits differ; a 0 first where ScaledToDigits' are below 10^17. '' and 0
  for 0, and for what rounds to it, but '' and the value's Exponent where its first digit is the one just past the
  Decimals-th after the point and rounds down, as dcc64 keeps it (FormatFloat('#.##', 0.001) '.00', of 0.0001 ''). }
procedure FloatDigits(Value: Double; Precision, Decimals: Integer; out Digits: string; out Exponent: Integer);
var
  Text: string;
  Count, I: Integer;
begin
  Digits := '';
  Exponent := 0;
  if Value = 0 then
    Exit;
  Text := UIntToStr(UInt64(Trunc(ScaledToDigits(Abs(Value), Exponent))));
  if Length(Text) < 18 then
    Text := '0' + Text;
  Count := Precision;
  if (Decimals <> AnyDecimals) and (Exponent + Decimals < Count) then
    Count := Exponent + Decimals;
  if Count < 0 then
  begin
    Exponent := 0;
    Exit;
  end;
  if Count < Length(Text) then
    RoundDigits(Text, Count, Text[Count + 1] >= '5', Exponent);
  I := Length(Text);
  while (I > 0) and (Text[I] = '0') do
    Dec(I);
  Digits := Copy(Text, 1, I);
  if (Digits = '') and (Exponent > 0) then
    Exponent := 0;
end;

{ A Currency's significant digits, as FloatDigits gives a real's, of Bits, its ten-thousandths: at most Precision of them
  (1 to 19), and none beyond the Decimals-th after the point where Decimals is not AnyDecimals, rounded a half to the
  even neighbour, as dcc64 37.0 rounds them (CurrToStrF(0.005, ffFixed, 2) 0.00, of 0.015 0.02, of 0.025 0.02: TO-DO-PAS
  "Native Pascal: CurrToStrF, FormatCurr and %e of a Currency as dcc64's"). }
procedure CurrencyDigits(Bits: Int64; Precision, Decimals: Integer; out Digits: string; out Exponent: Integer);
var
  Magnitude: UInt64;
  Text: string;
  Count, I: Integer;
  Up: Boolean;
begin
  Digits := '';
  Exponent := 0;
  if Bits = 0 then
    Exit;
  if Bits < 0 then
    Magnitude := UInt64(-(Bits + 1)) + 1
  else
    Magnitude := UInt64(Bits);
  Text := UIntToStr(Magnitude);
  Exponent := Length(Text) - 4;
  Count := Precision;
  if (Decimals <> AnyDecimals) and (Exponent + Decimals < Count) then
    Count := Exponent + Decimals;
  if Count < 0 then
  begin
    Exponent := 0;
    Exit;
  end;
  if Count < Length(Text) then
  begin
    Up := Text[Count + 1] > '5';
    if Text[Count + 1] = '5' then
    begin
      Up := (Count > 0) and Odd(Ord(Text[Count]));
      for I := Count + 2 to Length(Text) do
        if Text[I] <> '0' then
          Up := True;
    end;
    RoundDigits(Text, Count, Up, Exponent);
  end;
  I := Length(Text);
  while (I > 0) and (Text[I] = '0') do
    Dec(I);
  Digits := System.Copy(Text, 1, I);
  if Digits = '' then
    Exponent := 0;
end;

{ A Currency's digits where Scaled, its ten-thousandths, is given, otherwise the real Value's. }
procedure ValueDigits(Value: Double; Scaled: PInt64; Precision, Decimals: Integer; out Digits: string; out Exponent: Integer);
begin
  if Scaled <> nil then
    CurrencyDigits(Scaled^, Precision, Decimals, Digits, Exponent)
  else
    FloatDigits(Value, Precision, Decimals, Digits, Exponent);
end;

type
  { A TFloatRec's bytes: Exponent's two, Negative's, then Digits' from the third. }
  TFloatRecBytes = array[0..SizeOf(TFloatRec) - 1] of Byte;
  PFloatRecBytes = ^TFloatRecBytes;

{ FloatToDecimal as dcc64 37.0's (TO-DO-PAS "Native Pascal: SysUtils' FloatToDecimal and TFloatRec", its probes). A
  Currency's digits are CurrencyDigits' (Precision taken as 19, Decimals as 0 to 4), a #0 after them. A real's are the
  18 of ScaledToDigits (a 0 first where they are below 10^17), a #0 after them, Exponent its first digit's power plus
  one; 0, -0 too, has none, Exponent 0 and Negative False; an infinity none and Exponent 2047, a NaN none, Exponent 2048
  and Negative False. Where Exponent + Decimals is below 0 the real rounds to 0: Digits[0] #0, Exponent 0, Negative
  False. Otherwise they are rounded at Count, the least of Exponent + Decimals, Precision and 18, a half up as
  FloatDigits rounds them, and as dcc64 leaves the bytes: rounded up, Digits[Count] and the byte after it are #0, the
  nines before it carried, to a 1 first and Exponent one more where all are nines; rounded down, Digits[Count] is #0;
  then the zeros before it are #0s, and where Count is 0 or less and rounded down, Negative is False (Digits empty, the
  Exponent kept). A Count below 0 (a Precision below 0, outside Delphi's 1 to 18) names the record's bytes before
  Digits, as dcc64's rounding does (-1 Negative, -2 and -3 Exponent's); below -3, where dcc64's writes before the
  record, the digits are left as they are and Negative is False. }
procedure FloatToDecimal(var Result: TFloatRec; const Value; ValueType: TFloatValue; Precision, Decimals: Integer);
var
  Bits: UInt64;
  Bytes: PFloatRecBytes;
  Text: string;
  Exponent, Count, Place, I: Integer;
begin
  if ValueType = fvCurrency then
  begin
    if Decimals < 0 then
      Decimals := 0
    else if Decimals > 4 then
      Decimals := 4;
    CurrencyDigits(PInt64(@Value)^, 19, Decimals, Text, Exponent);
    Result.Exponent := Exponent;
    Result.Negative := (Text <> '') and (PInt64(@Value)^ < 0);
    for I := 1 to Length(Text) do
      Result.Digits[I - 1] := Ord(Text[I]);
    Result.Digits[Length(Text)] := 0;
    Exit;
  end;
  Bits := PUInt64(@Value)^;
  Result.Digits[0] := 0;
  Result.Negative := (Bits shr 63) <> 0;
  if (Bits shr 52) and $7FF = $7FF then
  begin
    if Bits and $FFFFFFFFFFFFF = 0 then
      Result.Exponent := 2047
    else
    begin
      Result.Exponent := 2048;
      Result.Negative := False;
    end;
    Exit;
  end;
  if Bits shl 1 = 0 then
  begin
    Result.Exponent := 0;
    Result.Negative := False;
    Exit;
  end;
  Text := UIntToStr(UInt64(Trunc(ScaledToDigits(Abs(PDouble(@Value)^), Exponent))));
  if Length(Text) < 18 then
    Text := '0' + Text;
  for I := 0 to 17 do
    Result.Digits[I] := Ord(Text[I + 1]);
  Result.Digits[18] := 0;
  Result.Exponent := Exponent;
  Count := Exponent + Decimals;
  if Count < 0 then
  begin
    Result.Digits[0] := 0;
    Result.Exponent := 0;
    Result.Negative := False;
    Exit;
  end;
  if Count > Precision then
    Count := Precision;
  if Count > 18 then
    Count := 18;
  Bytes := PFloatRecBytes(@Result);
  Place := Count + 3;
  if (Place >= 0) and (Bytes^[Place] >= Ord('5')) then
  begin
    Bytes^[Place] := 0;
    Bytes^[Place + 1] := 0;
    I := Count - 1;
    while (I >= 0) and (Result.Digits[I] = Ord('9')) do
    begin
      Result.Digits[I] := Ord('0');
      Dec(I);
    end;
    if I >= 0 then
      Inc(Result.Digits[I])
    else
    begin
      Result.Digits[0] := Ord('1');
      Result.Exponent := Result.Exponent + 1;
    end;
  end
  else
  begin
    if Place >= 0 then
      Bytes^[Place] := 0;
    if Count <= 0 then
      Result.Negative := False;
  end;
  I := Count - 1;
  while (I >= 0) and (Result.Digits[I] = Ord('0')) do
  begin
    Result.Digits[I] := 0;
    Dec(I);
  end;
end;

{ The digit at Position (from 1) of a real's Digits: 0 beyond them. }
function DigitAt(const Digits: string; Position: Integer): Char;
begin
  if (Position >= 1) and (Position <= Length(Digits)) then
    Result := Digits[Position]
  else
    Result := '0';
end;

{ 0.Digits times 10 to the power Exponent in fixed notation: Decimals digits after the decimal separator (no separator
  for none, the separator alone for fewer, the value rounded before the point, as dcc64 37.0 writes it), and the
  integer's digits in threes with the thousands separator between them where Thousands. }
function FixedText(const Digits: string; Exponent, Decimals: Integer; Thousands: Boolean; const Settings: TFormatSettings): string;
var
  I: Integer;
begin
  Result := '';
  if Exponent <= 0 then
    Result := '0'
  else
    for I := 1 to Exponent do
    begin
      if Thousands and (I > 1) and ((Exponent - I + 1) mod 3 = 0) then
        Result := Result + Settings.ThousandSeparator;
      Result := Result + DigitAt(Digits, I);
    end;
  if Decimals > 0 then
  begin
    Result := Result + Settings.DecimalSeparator;
    for I := Exponent + 1 to Exponent + Decimals do
      Result := Result + DigitAt(Digits, I);
  end
  else if Decimals < 0 then
    Result := Result + Settings.DecimalSeparator;
end;

{ 0.Digits times 10 to the power Exponent in scientific notation: Shown significant digits, the decimal separator after
  the first where there are more, E, the exponent's sign (+ only where Plus) and at least ExponentDigits digits. }
function ScientificText(const Digits: string; Exponent, Shown, ExponentDigits: Integer; Plus: Boolean;
  const Settings: TFormatSettings): string;
var
  I, Power: Integer;
  Text: string;
begin
  Result := DigitAt(Digits, 1);
  if Shown > 1 then
  begin
    Result := Result + Settings.DecimalSeparator;
    for I := 2 to Shown do
      Result := Result + DigitAt(Digits, I);
  end;
  Power := 0;
  if Digits <> '' then
    Power := Exponent - 1;
  Result := Result + 'E';
  if Power < 0 then
    Result := Result + '-'
  else if Plus then
    Result := Result + '+';
  Text := IntToStr(Abs(Power));
  while Length(Text) < ExponentDigits do
    Text := '0' + Text;
  Result := Result + Text;
end;

{ An amount's text with the currency's symbol, in the order of CurrencyFormat, or of NegCurrFormat for a negative
  amount, as Delphi's. }
function CurrencyText(const Amount: string; Negative: Boolean; const Settings: TFormatSettings): string;
var
  C: string;
begin
  C := Settings.CurrencyString;
  if not Negative then
  begin
    case Settings.CurrencyFormat of
      0: Result := C + Amount;
      1: Result := Amount + C;
      2: Result := C + ' ' + Amount;
    else
      Result := Amount + ' ' + C;
    end;
  end
  else
  begin
    case Settings.NegCurrFormat of
      0: Result := '(' + C + Amount + ')';
      1: Result := '-' + C + Amount;
      2: Result := C + '-' + Amount;
      3: Result := C + Amount + '-';
      4: Result := '(' + Amount + C + ')';
      5: Result := '-' + Amount + C;
      6: Result := Amount + '-' + C;
      7: Result := Amount + C + '-';
      8: Result := '-' + Amount + ' ' + C;
      9: Result := '-' + C + ' ' + Amount;
      10: Result := Amount + ' ' + C + '-';
      11: Result := C + ' ' + Amount + '-';
      12: Result := C + ' -' + Amount;
      13: Result := Amount + '- ' + C;
      14: Result := '(' + C + ' ' + Amount + ')';
    else
      Result := '(' + Amount + ' ' + C + ')';
    end;
  end;
end;

{ FloatToStrF's text, or CurrToStrF's of the Currency whose ten-thousandths Scaled gives, Value its real, as dcc64 37.0
  writes them (TO-DO-PAS "Native Pascal: SysUtils' Formatting of Reals as dcc64's", its probes): Precision 2 to 17 (a
  Currency's 19); for ffGeneral and ffExponent, Digits the exponent's digits, 0 outside 0 to 4; for the others, Digits
  the decimals, at most 17, those below 0 rounding a real before the point (a Currency to the units) with the separator
  alone after it, and a value of
  more digits before the point than Precision in scientific notation, Digits its exponent's digits as before, without
  the currency's symbol. }
function RealToStrF(Value: Double; Scaled: PInt64; AFormat: TFloatFormat; Precision, Digits: Integer;
  const AFormatSettings: TFormatSettings): string;
var
  Text: string;
  Exponent, Decimals, Most: Integer;
begin
  if Value <> Value then
    Exit('NAN');
  if Value - Value <> 0 then
  begin
    if Value > 0 then
      Exit('INF');
    Exit('-INF');
  end;
  Most := 17;
  if Scaled <> nil then
    Most := 19;
  if Precision > Most then
    Precision := Most
  else if Precision < 2 then
    Precision := 2;
  if AFormat in [ffGeneral, ffExponent] then
  begin
    if (Digits < 0) or (Digits > 4) then
      Digits := 0;
    ValueDigits(Value, Scaled, Precision, AnyDecimals, Text, Exponent);
    if AFormat = ffExponent then
      Result := ScientificText(Text, Exponent, Precision, Digits, True, AFormatSettings)
    else if (Exponent > Precision) or (Exponent < -3) then
      Result := ScientificText(Text, Exponent, Length(Text), Digits, False, AFormatSettings)
    else
    begin
      Decimals := Length(Text) - Exponent;
      if Decimals < 0 then
        Decimals := 0;
      Result := FixedText(Text, Exponent, Decimals, False, AFormatSettings);
    end;
  end
  else
  begin
    if Digits > 17 then
      Digits := 17;
    { A Currency's Digits below 0 round to the units (CurrToStrF(5555.5, ffFixed, -2) '5556.'), a real's before them. }
    Decimals := Digits;
    if (Scaled <> nil) and (Decimals < 0) then
      Decimals := 0;
    ValueDigits(Value, Scaled, Precision, Decimals, Text, Exponent);
    if Exponent > Precision then
    begin
      if (Digits < 0) or (Digits > 4) then
        Digits := 0;
      Result := ScientificText(Text, Exponent, Length(Text), Digits, False, AFormatSettings);
      if Value < 0 then
        Result := '-' + Result;
      Exit;
    end;
    Result := FixedText(Text, Exponent, Digits, AFormat <> ffFixed, AFormatSettings);
  end;
  if AFormat = ffCurrency then
    Result := CurrencyText(Result, (Text <> '') and (Value < 0), AFormatSettings)
  else if (Text <> '') and (Value < 0) then
    Result := '-' + Result;
end;

function FloatToStrF(Value: Extended; AFormat: TFloatFormat; Precision, Digits: Integer;
  const AFormatSettings: TFormatSettings): string;
begin
  Result := RealToStrF(Value, nil, AFormat, Precision, Digits, AFormatSettings);
end;

function FloatToStrF(Value: Extended; AFormat: TFloatFormat; Precision, Digits: Integer): string;
begin
  Result := FloatToStrF(Value, AFormat, Precision, Digits, FormatSettings);
end;

function FloatToStr(Value: Extended; const AFormatSettings: TFormatSettings): string;
begin
  Result := FloatToStrF(Value, ffGeneral, 15, 0, AFormatSettings);
end;

function FloatToStr(Value: Extended): string;
begin
  Result := FloatToStrF(Value, ffGeneral, 15, 0, FormatSettings);
end;

{ The Index-th (from 0) of a FormatFloat format's sections: semicolons in quotes do not separate them. }
function FormatSection(const Format: string; Index: Integer): string;
var
  I, Current: Integer;
  Quote: Char;
begin
  Result := '';
  Current := 0;
  Quote := #0;
  for I := 1 to Length(Format) do
  begin
    if Quote <> #0 then
    begin
      if Format[I] = Quote then
        Quote := #0;
    end
    else if (Format[I] = '''') or (Format[I] = '"') then
      Quote := Format[I]
    else if Format[I] = ';' then
    begin
      Inc(Current);
      if Current > Index then
        Exit;
      Continue;
    end;
    if Current = Index then
      Result := Result + Format[I];
  end;
end;

{ A FormatFloat section's text of Value's magnitude, or of the Currency's whose ten-thousandths Scaled gives: Empty where
  the magnitude rounds to zero in it. }
function FormatMagnitude(const Section: string; Value: Double; Scaled: PInt64; const Settings: TFormatSettings; out Empty: Boolean): string;
var
  Before, After, FirstZero, LastZero, ExponentDigits, Exponent, Power, Index, Position, Placed, I, Most: Integer;
  Thousands, Scientific, Plus, Point: Boolean;
  Digits, IntText, DecText, Text: string;
  C, Quote: Char;

  procedure Place(Digit: Integer);
  begin
    Result := Result + IntText[Length(IntText) - Digit];
    if Thousands and (Digit > 0) and (Digit mod 3 = 0) then
      Result := Result + Settings.ThousandSeparator;
  end;

begin
  { The section's placeholders: Before and After the point, the first 0 before it and the last after it. }
  Before := 0;
  After := 0;
  FirstZero := -1;
  LastZero := 0;
  ExponentDigits := 0;
  Thousands := False;
  Scientific := False;
  Plus := False;
  Point := False;
  I := 1;
  while I <= Length(Section) do
  begin
    C := Section[I];
    if (C = '''') or (C = '"') then
    begin
      Inc(I);
      while (I <= Length(Section)) and (Section[I] <> C) do
        Inc(I);
    end
    else if (C = '0') or (C = '#') then
    begin
      if Point then
      begin
        Inc(After);
        if C = '0' then
          LastZero := After;
      end
      else
      begin
        if (C = '0') and (FirstZero < 0) then
          FirstZero := Before;
        Inc(Before);
      end;
    end
    else if C = '.' then
      Point := True
    else if (C = ',') and not Point then
      Thousands := True
    else if ((C = 'E') or (C = 'e')) and not Scientific and (I < Length(Section))
      and ((Section[I + 1] = '+') or (Section[I + 1] = '-')) then
    begin
      Scientific := True;
      Plus := Section[I + 1] = '+';
      Inc(I, 2);
      while (I <= Length(Section)) and (Section[I] = '0') do
      begin
        Inc(ExponentDigits);
        Inc(I);
      end;
      Continue;
    end;
    Inc(I);
  end;
  if ExponentDigits > 4 then
    ExponentDigits := 4;
  { The digits: the integer's, at least as many as the placeholders from the first 0, and After decimals, those beyond the
    last 0 only where not zeros at the end. In scientific notation, as dcc64 37.0 writes it, a digit for each placeholder
    before the point, 0 too (0 with '#,##0.00E+0' '0,000.00E-4'), the exponent less their count (0's exponent being 0),
    and a Currency's digits cut, not rounded (FormatCurr('0.00E+00', 12.355) '1.23E+01'). }
  Power := 0;
  Most := 17;
  if Scaled <> nil then
    Most := 19;
  { A real's 18 digits in scientific notation, where fixed notation shows 17, as dcc64 37.0 writes them
    (FormatFloat('0.00000000000000000E+00', Pi) '3.14159265358979328E+00'; TO-DO-PAS "Native Pascal: SysUtils' Real
    Digits Where dcc64 Scales to 18 Digits"). }
  if Scientific and (Scaled = nil) then
    Most := 18;
  if Scientific then
  begin
    Index := Before + After;
    if Index < 1 then
      Index := 1;
    if Index > Most then
      Index := Most;
    if Scaled <> nil then
    begin
      CurrencyDigits(Scaled^, Most, AnyDecimals, Digits, Exponent);
      Digits := System.Copy(Digits, 1, Index);
    end
    else
      FloatDigits(Value, Index, AnyDecimals, Digits, Exponent);
    Power := Exponent - Before;
    IntText := '';
    for I := 1 to Before do
      IntText := IntText + DigitAt(Digits, I);
    Index := Before;
  end
  else
  begin
    ValueDigits(Value, Scaled, Most, After, Digits, Exponent);
    IntText := '';
    for I := 1 to Exponent do
      IntText := IntText + DigitAt(Digits, I);
    Index := Exponent;
  end;
  Empty := Digits = '';
  DecText := '';
  for I := Index + 1 to Index + After do
    DecText := DecText + DigitAt(Digits, I);
  { The zeros before a real's first digit kept, where it rounded away just past the decimals (FloatDigits). }
  I := Length(DecText);
  while (I > LastZero) and (Scientific or (I > -Exponent)) and (DecText[I] = '0') do
    Dec(I);
  DecText := System.Copy(DecText, 1, I);
  if not Scientific then
  begin
    I := 1;
    while (I < Length(IntText)) and (IntText[I] = '0') do
      Inc(I);
    IntText := System.Copy(IntText, I, Length(IntText));
    if IntText = '0' then
      IntText := '';
    if FirstZero >= 0 then
      while Length(IntText) < Before - FirstZero do
        IntText := '0' + IntText;
  end;
  { The text: each placeholder before the point its digit, the first all the digits beyond the placeholders too. }
  Result := '';
  Placed := 0;
  Point := False;
  I := 1;
  while I <= Length(Section) do
  begin
    C := Section[I];
    if (C = '''') or (C = '"') then
    begin
      Quote := C;
      Inc(I);
      while (I <= Length(Section)) and (Section[I] <> Quote) do
      begin
        Result := Result + Section[I];
        Inc(I);
      end;
    end
    else if (C = '0') or (C = '#') then
    begin
      if Point then
      begin
        if Placed < Length(DecText) then
          Result := Result + DecText[Placed + 1];
        Inc(Placed);
      end
      else
      begin
        Position := Before - 1 - Placed;
        if Placed = 0 then
        begin
          for Index := Length(IntText) - 1 downto Position do
            Place(Index);
        end
        else if Position < Length(IntText) then
          Place(Position);
        Inc(Placed);
      end;
    end
    else if C = '.' then
    begin
      if not Point then
      begin
        if Before = 0 then
          for Index := Length(IntText) - 1 downto 0 do
            Place(Index);
        Point := True;
        Placed := 0;
        if DecText <> '' then
          Result := Result + Settings.DecimalSeparator;
      end;
    end
    else if C = ',' then
    begin
    end
    else if ((C = 'E') or (C = 'e')) and Scientific and (I < Length(Section))
      and ((Section[I + 1] = '+') or (Section[I + 1] = '-')) then
    begin
      Result := Result + C;
      if Power < 0 then
        Result := Result + '-'
      else if Plus then
        Result := Result + '+';
      Text := IntToStr(Abs(Power));
      while Length(Text) < ExponentDigits do
        Text := '0' + Text;
      Result := Result + Text;
      Scientific := False;
      Inc(I, 2);
      while (I <= Length(Section)) and (Section[I] = '0') do
        Inc(I);
      Continue;
    end
    else
      Result := Result + C;
    Inc(I);
  end;
end;

{ Whether a FormatFloat section writes its value in scientific notation: an E or e followed by + or -, outside quotes. }
function ScientificSection(const Section: string): Boolean;
var
  I: Integer;
  Quote: Char;
begin
  Result := False;
  Quote := #0;
  for I := 1 to Length(Section) - 1 do
    if Quote <> #0 then
    begin
      if Section[I] = Quote then
        Quote := #0;
    end
    else if (Section[I] = '''') or (Section[I] = '"') then
      Quote := Section[I]
    else if ((Section[I] = 'E') or (Section[I] = 'e')) and ((Section[I + 1] = '+') or (Section[I + 1] = '-')) then
      Exit(True);
end;

{ FormatFloat's text, or FormatCurr's of the Currency whose ten-thousandths Scaled gives, Value its real, as dcc64 37.0
  writes it (TO-DO-PAS "Native Pascal: SysUtils' Formatting of Reals as dcc64's", its probes): the third section for an
  exact 0 only; the general format (FloatToStr's, CurrToStr's) for an empty section, and for a real of 18 digits or more
  before the point in a section without an exponent ('0.00' of 1E20 '1E20'). }
function FormatReal(const Format: string; Value: Double; Scaled: PInt64; const AFormatSettings: TFormatSettings): string;
var
  Section: string;
  Empty: Boolean;
  Precision: Integer;
begin
  Precision := 15;
  if Scaled <> nil then
    Precision := 19;
  if (Format = '') or (Value <> Value) or (Value - Value <> 0) then
    Exit(RealToStrF(Value, Scaled, ffGeneral, Precision, 0, AFormatSettings));
  Section := '';
  if Value = 0 then
    Section := FormatSection(Format, 2)
  else if Value < 0 then
    Section := FormatSection(Format, 1);
  if Section = '' then
    Section := FormatSection(Format, 0);
  if (Section = '') or ((Abs(Value) >= 1E17) and not ScientificSection(Section)) then
    Exit(RealToStrF(Value, Scaled, ffGeneral, Precision, 0, AFormatSettings));
  Result := FormatMagnitude(Section, Abs(Value), Scaled, AFormatSettings, Empty);
  if (Value < 0) and not Empty and (FormatSection(Format, 1) = '') then
    Result := '-' + Result;
end;

function FormatFloat(const Format: string; Value: Extended; const AFormatSettings: TFormatSettings): string;
begin
  Result := FormatReal(Format, Value, nil, AFormatSettings);
end;

function FormatFloat(const Format: string; Value: Extended): string;
begin
  Result := FormatFloat(Format, Value, FormatSettings);
end;

function CurrToStrF(Value: Currency; Format: TFloatFormat; Digits: Integer; const AFormatSettings: TFormatSettings): string;
begin
  Result := RealToStrF(Value, PInt64(@Value), Format, 19, Digits, AFormatSettings);
end;

function CurrToStrF(Value: Currency; Format: TFloatFormat; Digits: Integer): string;
begin
  Result := CurrToStrF(Value, Format, Digits, FormatSettings);
end;

function CurrToStr(Value: Currency; const AFormatSettings: TFormatSettings): string;
begin
  Result := CurrToStrF(Value, ffGeneral, 0, AFormatSettings);
end;

function CurrToStr(Value: Currency): string;
begin
  Result := CurrToStrF(Value, ffGeneral, 0, FormatSettings);
end;

function FormatCurr(const Format: string; Value: Currency; const AFormatSettings: TFormatSettings): string;
begin
  Result := FormatReal(Format, Value, PInt64(@Value), AFormatSettings);
end;

function FormatCurr(const Format: string; Value: Currency): string;
begin
  Result := FormatCurr(Format, Value, FormatSettings);
end;

type
  { What ReadFloat finds in a text: a real, none, or one beyond the greatest double. }
  TFloatRead = (frReal, frNone, frOverflow);

{ The real a text gives, as StrToFloat reads it (TO-DO-PAS "Native Pascal: TryStrToFloat and TryStrToCurr on Failure,
  and INF and NaN, as dcc64's", its probes of dcc64 37.0): the spaces (#32) before it skipped, then INF, +INF, -INF or
  NAN in any case with nothing after it, or a number (a sign, digits with the decimal separator, an exponent) with
  spaces after it, the double nearest its value (System's _DigitsToReal). The text ends at its first #0, as dcc64
  37.0's (TO-DO-PAS "Native Pascal: ParseJSONValue's Errors and TJSONNumber.Create of a Text Not a Number, as dcc64"):
  1#0x is 1. frReal with Value set; frNone; frOverflow where the number is beyond the greatest double, Value the
  infinity of its sign. }
function ReadFloat(const S: string; const Settings: TFormatSettings; out Value: Double): TFloatRead;
const
  PlusInfinity = 1.0 / 0.0;
  NotANumber = 0.0 / 0.0;
var
  I, Power, Last: Integer;
  Negative, NegativePower, Any: Boolean;
  Digits: _TDigits;
  Rest: string;
begin
  Result := frNone;
  Value := 0;
  Last := Pos(#0, S) - 1;
  if Last < 0 then
    Last := Length(S);
  I := 1;
  while (I <= Last) and (S[I] = ' ') do
    Inc(I);
  Rest := UpperCase(Copy(S, I, Last - I + 1));
  if (Rest = 'INF') or (Rest = '+INF') or (Rest = '-INF') or (Rest = 'NAN') then
  begin
    if Rest = 'NAN' then
      Value := NotANumber
    else if Rest[1] = '-' then
      Value := -PlusInfinity
    else
      Value := PlusInfinity;
    Exit(frReal);
  end;
  Negative := False;
  if (I <= Last) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  _StartDigits(Digits);
  Any := False;
  while (I <= Last) and (S[I] >= '0') and (S[I] <= '9') do
  begin
    Any := True;
    _AddDigit(Digits, Ord(S[I]) - Ord('0'), False);
    Inc(I);
  end;
  if (I <= Last) and (S[I] = Settings.DecimalSeparator) then
  begin
    Inc(I);
    while (I <= Last) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      Any := True;
      _AddDigit(Digits, Ord(S[I]) - Ord('0'), True);
      Inc(I);
    end;
  end;
  if not Any then
    Exit;
  if (I <= Last) and ((S[I] = 'E') or (S[I] = 'e')) then
  begin
    Inc(I);
    NegativePower := False;
    if (I <= Last) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      NegativePower := S[I] = '-';
      Inc(I);
    end;
    if (I > Last) or (S[I] < '0') or (S[I] > '9') then
      Exit;
    Power := 0;
    while (I <= Last) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      if Power < 100000 then
        Power := Power * 10 + Ord(S[I]) - Ord('0');
      Inc(I);
    end;
    if NegativePower then
      Power := -Power;
    Digits.Exponent := Digits.Exponent + Power;
  end;
  while (I <= Last) and (S[I] = ' ') do
    Inc(I);
  if I <= Last then
    Exit;
  Value := _DigitsToReal(Digits);
  if Negative then
    Value := -Value;
  if Value - Value <> 0 then
    Exit(frOverflow);
  Result := frReal;
end;

function StrToFloat(const S: string; const AFormatSettings: TFormatSettings): Extended;
var
  Value: Double;
begin
  if ReadFloat(S, AFormatSettings, Value) <> frReal then
    raise EConvertError.Create('''' + S + ''' is not a valid floating point value');
  Result := Value;
end;

function StrToFloat(const S: string): Extended;
begin
  Result := StrToFloat(S, FormatSettings);
end;

function StrToFloatDef(const S: string; const Default: Extended; const AFormatSettings: TFormatSettings): Extended;
var
  Value: Double;
begin
  if ReadFloat(S, AFormatSettings, Value) = frReal then
    Result := Value
  else
    Result := Default;
end;

function StrToFloatDef(const S: string; const Default: Extended): Extended;
begin
  Result := StrToFloatDef(S, Default, FormatSettings);
end;

function TryStrToFloat(const S: string; out Value: Extended; const AFormatSettings: TFormatSettings): Boolean;
var
  Read: Double;
  Found: TFloatRead;
begin
  Found := ReadFloat(S, AFormatSettings, Read);
  if Found <> frNone then
    Value := Read;
  Result := Found = frReal;
end;

function TryStrToFloat(const S: string; out Value: Extended): Boolean;
begin
  Result := TryStrToFloat(S, Value, FormatSettings);
end;

function TryStrToFloat(const S: string; out Value: Double; const AFormatSettings: TFormatSettings): Boolean;
var
  Read: Double;
begin
  Result := ReadFloat(S, AFormatSettings, Read) = frReal;
  if Result then
    Value := Read;
end;

function TryStrToFloat(const S: string; out Value: Double): Boolean;
begin
  Result := TryStrToFloat(S, Value, FormatSettings);
end;

function TryStrToFloat(const S: string; out Value: Single; const AFormatSettings: TFormatSettings): Boolean;
const
  GreatestSingle = 3.40282346638528859811704183484516925440e+38;
var
  Read: Double;
begin
  Result := (ReadFloat(S, AFormatSettings, Read) = frReal) and not ((Read - Read = 0) and (Abs(Read) > GreatestSingle));
  if Result then
    Value := Read;
end;

function TryStrToFloat(const S: string; out Value: Single): Boolean;
begin
  Result := TryStrToFloat(S, Value, FormatSettings);
end;

{ StrToCurr's text read exactly (TO-DO-PAS "Native Pascal: Currency and Comp"), as System's Val of a Currency read
  it before it took Val's double (TO-DO-PAS "Native Pascal: Val's Value After an Error"): S's significant digits,
  without leading zeros, and the count of those after the point; the value is their integer times 10 to the power of
  the exponent less that count, in ten-thousandths 4 more: Kept of its digits make the integer, the next one and those
  after it round it; 0 and Code where S is no number or beyond Currency's range. An exponent of no digits is 0 ('1E',
  '1E-'), as dcc64 37.0's StrToCurr reads it (TO-DO-PAS "Native Pascal: TryStrToFloat and TryStrToCurr on Failure, and
  INF and NaN, as dcc64's"). }
function CurrencyOfText(const S: string; var Code: Integer): Int64;
var
  I, Power, Fraction, Kept, K: Integer;
  Negative, NegativePower, Any, Sticky: Boolean;
  Digits: string;
  Magnitude, Limit: UInt64;
  Next: Integer;
begin
  Result := 0;
  I := 1;
  while (I <= Length(S)) and (S[I] = ' ') do
    Inc(I);
  Negative := False;
  if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  Digits := '';
  Fraction := 0;
  Any := False;
  while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
  begin
    Any := True;
    if (Digits <> '') or (S[I] <> '0') then
      Digits := Digits + S[I];
    Inc(I);
  end;
  if (I <= Length(S)) and (S[I] = '.') then
  begin
    Inc(I);
    while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      Any := True;
      if (Digits <> '') or (S[I] <> '0') then
        Digits := Digits + S[I];
      Inc(Fraction);
      Inc(I);
    end;
  end;
  if not Any then
  begin
    Code := I;
    Exit;
  end;
  Power := 0;
  if (I <= Length(S)) and ((S[I] = 'E') or (S[I] = 'e')) then
  begin
    Inc(I);
    NegativePower := False;
    if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      NegativePower := S[I] = '-';
      Inc(I);
    end;
    while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      if Power < 100000 then
        Power := Power * 10 + Ord(S[I]) - Ord('0');
      Inc(I);
    end;
    if NegativePower then
      Power := -Power;
  end;
  if I <= Length(S) then
  begin
    Code := I;
    Exit;
  end;
  Code := 0;
  if Digits = '' then
    Exit;
  Kept := Length(Digits) + Power - Fraction + 4;
  if Kept > 19 then
  begin
    Code := Length(S) + 1;
    Exit;
  end;
  Magnitude := 0;
  for K := 1 to Kept do
    if K <= Length(Digits) then
      Magnitude := Magnitude * 10 + UInt64(Ord(Digits[K]) - Ord('0'))
    else
      Magnitude := Magnitude * 10;
  if (Kept >= 0) and (Kept < Length(Digits)) then
  begin
    Next := Ord(Digits[Kept + 1]) - Ord('0');
    Sticky := False;
    for K := Kept + 2 to Length(Digits) do
      if Digits[K] <> '0' then
        Sticky := True;
    if (Next > 5) or (Next = 5) and (Sticky or Odd(Magnitude)) then
      Inc(Magnitude);
  end;
  Limit := UInt64($7FFFFFFFFFFFFFFF);
  if Negative then
    Inc(Limit);
  if Magnitude > Limit then
  begin
    Code := Length(S) + 1;
    Exit;
  end;
  if Negative and (Magnitude <> 0) then
    Result := -Int64(Magnitude - 1) - 1
  else
    Result := Int64(Magnitude);
end;

{ A text's Currency: the spaces (#32) around it trimmed, the decimal separator read as a point (and a point as no
  number's), then CurrencyOfText; Value set only where it is one, as dcc64 37.0's TryStrToCurr leaves it otherwise
  (TO-DO-PAS "Native Pascal: TryStrToFloat and TryStrToCurr on Failure, and INF and NaN, as dcc64's"). }
function ParseCurrency(const S: string; const Settings: TFormatSettings; var Value: Currency): Boolean;
var
  Text: string;
  First, Last, I, Code: Integer;
  Bits: Int64;
begin
  First := 1;
  while (First <= Length(S)) and (S[First] = ' ') do
    Inc(First);
  Last := Length(S);
  while (Last >= First) and (S[Last] = ' ') do
    Dec(Last);
  Text := Copy(S, First, Last - First + 1);
  for I := 1 to Length(Text) do
    if Text[I] = Settings.DecimalSeparator then
      Text[I] := '.'
    else if Text[I] = '.' then
      Text[I] := '?';
  Bits := CurrencyOfText(Text, Code);
  Result := (Code = 0) and (Text <> '');
  if Result then
    PInt64(@Value)^ := Bits;
end;

function StrToCurr(const S: string; const AFormatSettings: TFormatSettings): Currency;
begin
  Result := 0;
  if not ParseCurrency(S, AFormatSettings, Result) then
    raise EConvertError.Create('''' + S + ''' is not a valid floating point value');
end;

function StrToCurr(const S: string): Currency;
begin
  Result := StrToCurr(S, FormatSettings);
end;

function StrToCurrDef(const S: string; const Default: Currency; const AFormatSettings: TFormatSettings): Currency;
begin
  Result := Default;
  ParseCurrency(S, AFormatSettings, Result);
end;

function StrToCurrDef(const S: string; const Default: Currency): Currency;
begin
  Result := StrToCurrDef(S, Default, FormatSettings);
end;

function TryStrToCurr(const S: string; out Value: Currency; const AFormatSettings: TFormatSettings): Boolean;
var
  Read: Currency;
begin
  Read := 0;
  Result := ParseCurrency(S, AFormatSettings, Read);
  if Result then
    Value := Read;
end;

function TryStrToCurr(const S: string; out Value: Currency): Boolean;
begin
  Result := TryStrToCurr(S, Value, FormatSettings);
end;

{ Format's EConvertError for a specifier that is invalid or does not fit its argument. }
procedure FormatError(const Fmt: string);
begin
  raise EConvertError.Create('Format ''' + Fmt + ''' invalid or incompatible with argument');
end;

{ The letters and numbers beyond ASCII, NativeCore's UnicodeData's: derived by tests\PascalSemantics --update, which checks them; do not edit. }
const
  LettersAndNumbers =
    #$00AA#$00AB#$00B2#$00B4#$00B5#$00B6#$00B9#$00BB#$00BC#$00BF#$00C0#$00D7#$00D8#$00F7#$00F8#$02C2 +
    #$02C6#$02D2#$02E0#$02E5#$02EC#$02ED#$02EE#$02EF#$0370#$0375#$0376#$0378#$037A#$037E#$037F#$0380 +
    #$0386#$0387#$0388#$038B#$038C#$038D#$038E#$03A2#$03A3#$03F6#$03F7#$0482#$048A#$0530#$0531#$0557 +
    #$0559#$055A#$0560#$0589#$05D0#$05EB#$05EF#$05F3#$0620#$064B#$0660#$066A#$066E#$0670#$0671#$06D4 +
    #$06D5#$06D6#$06E5#$06E7#$06EE#$06FD#$06FF#$0700#$0710#$0711#$0712#$0730#$074D#$07A6#$07B1#$07B2 +
    #$07C0#$07EB#$07F4#$07F6#$07FA#$07FB#$0800#$0816#$081A#$081B#$0824#$0825#$0828#$0829#$0840#$0859 +
    #$0860#$086B#$0870#$0888#$0889#$088F#$08A0#$08CA#$0904#$093A#$093D#$093E#$0950#$0951#$0958#$0962 +
    #$0966#$0970#$0971#$0981#$0985#$098D#$098F#$0991#$0993#$09A9#$09AA#$09B1#$09B2#$09B3#$09B6#$09BA +
    #$09BD#$09BE#$09CE#$09CF#$09DC#$09DE#$09DF#$09E2#$09E6#$09F2#$09F4#$09FA#$09FC#$09FD#$0A05#$0A0B +
    #$0A0F#$0A11#$0A13#$0A29#$0A2A#$0A31#$0A32#$0A34#$0A35#$0A37#$0A38#$0A3A#$0A59#$0A5D#$0A5E#$0A5F +
    #$0A66#$0A70#$0A72#$0A75#$0A85#$0A8E#$0A8F#$0A92#$0A93#$0AA9#$0AAA#$0AB1#$0AB2#$0AB4#$0AB5#$0ABA +
    #$0ABD#$0ABE#$0AD0#$0AD1#$0AE0#$0AE2#$0AE6#$0AF0#$0AF9#$0AFA#$0B05#$0B0D#$0B0F#$0B11#$0B13#$0B29 +
    #$0B2A#$0B31#$0B32#$0B34#$0B35#$0B3A#$0B3D#$0B3E#$0B5C#$0B5E#$0B5F#$0B62#$0B66#$0B70#$0B71#$0B78 +
    #$0B83#$0B84#$0B85#$0B8B#$0B8E#$0B91#$0B92#$0B96#$0B99#$0B9B#$0B9C#$0B9D#$0B9E#$0BA0#$0BA3#$0BA5 +
    #$0BA8#$0BAB#$0BAE#$0BBA#$0BD0#$0BD1#$0BE6#$0BF3#$0C05#$0C0D#$0C0E#$0C11#$0C12#$0C29#$0C2A#$0C3A +
    #$0C3D#$0C3E#$0C58#$0C5B#$0C5D#$0C5E#$0C60#$0C62#$0C66#$0C70#$0C78#$0C7F#$0C80#$0C81#$0C85#$0C8D +
    #$0C8E#$0C91#$0C92#$0CA9#$0CAA#$0CB4#$0CB5#$0CBA#$0CBD#$0CBE#$0CDD#$0CDF#$0CE0#$0CE2#$0CE6#$0CF0 +
    #$0CF1#$0CF3#$0D04#$0D0D#$0D0E#$0D11#$0D12#$0D3B#$0D3D#$0D3E#$0D4E#$0D4F#$0D54#$0D57#$0D58#$0D62 +
    #$0D66#$0D79#$0D7A#$0D80#$0D85#$0D97#$0D9A#$0DB2#$0DB3#$0DBC#$0DBD#$0DBE#$0DC0#$0DC7#$0DE6#$0DF0 +
    #$0E01#$0E31#$0E32#$0E34#$0E40#$0E47#$0E50#$0E5A#$0E81#$0E83#$0E84#$0E85#$0E86#$0E8B#$0E8C#$0EA4 +
    #$0EA5#$0EA6#$0EA7#$0EB1#$0EB2#$0EB4#$0EBD#$0EBE#$0EC0#$0EC5#$0EC6#$0EC7#$0ED0#$0EDA#$0EDC#$0EE0 +
    #$0F00#$0F01#$0F20#$0F34#$0F40#$0F48#$0F49#$0F6D#$0F88#$0F8D#$1000#$102B#$103F#$104A#$1050#$1056 +
    #$105A#$105E#$1061#$1062#$1065#$1067#$106E#$1071#$1075#$1082#$108E#$108F#$1090#$109A#$10A0#$10C6 +
    #$10C7#$10C8#$10CD#$10CE#$10D0#$10FB#$10FC#$1249#$124A#$124E#$1250#$1257#$1258#$1259#$125A#$125E +
    #$1260#$1289#$128A#$128E#$1290#$12B1#$12B2#$12B6#$12B8#$12BF#$12C0#$12C1#$12C2#$12C6#$12C8#$12D7 +
    #$12D8#$1311#$1312#$1316#$1318#$135B#$1369#$137D#$1380#$1390#$13A0#$13F6#$13F8#$13FE#$1401#$166D +
    #$166F#$1680#$1681#$169B#$16A0#$16EB#$16EE#$16F9#$1700#$1712#$171F#$1732#$1740#$1752#$1760#$176D +
    #$176E#$1771#$1780#$17B4#$17D7#$17D8#$17DC#$17DD#$17E0#$17EA#$17F0#$17FA#$1810#$181A#$1820#$1879 +
    #$1880#$1885#$1887#$18A9#$18AA#$18AB#$18B0#$18F6#$1900#$191F#$1946#$196E#$1970#$1975#$1980#$19AC +
    #$19B0#$19CA#$19D0#$19DB#$1A00#$1A17#$1A20#$1A55#$1A80#$1A8A#$1A90#$1A9A#$1AA7#$1AA8#$1B05#$1B34 +
    #$1B45#$1B4D#$1B50#$1B5A#$1B83#$1BA1#$1BAE#$1BE6#$1C00#$1C24#$1C40#$1C4A#$1C4D#$1C7E#$1C80#$1C8B +
    #$1C90#$1CBB#$1CBD#$1CC0#$1CE9#$1CED#$1CEE#$1CF4#$1CF5#$1CF7#$1CFA#$1CFB#$1D00#$1DC0#$1E00#$1F16 +
    #$1F18#$1F1E#$1F20#$1F46#$1F48#$1F4E#$1F50#$1F58#$1F59#$1F5A#$1F5B#$1F5C#$1F5D#$1F5E#$1F5F#$1F7E +
    #$1F80#$1FB5#$1FB6#$1FBD#$1FBE#$1FBF#$1FC2#$1FC5#$1FC6#$1FCD#$1FD0#$1FD4#$1FD6#$1FDC#$1FE0#$1FED +
    #$1FF2#$1FF5#$1FF6#$1FFD#$2070#$2072#$2074#$207A#$207F#$208A#$2090#$209D#$2102#$2103#$2107#$2108 +
    #$210A#$2114#$2115#$2116#$2119#$211E#$2124#$2125#$2126#$2127#$2128#$2129#$212A#$212E#$212F#$213A +
    #$213C#$2140#$2145#$214A#$214E#$214F#$2150#$218A#$2460#$249C#$24EA#$2500#$2776#$2794#$2C00#$2CE5 +
    #$2CEB#$2CEF#$2CF2#$2CF4#$2CFD#$2CFE#$2D00#$2D26#$2D27#$2D28#$2D2D#$2D2E#$2D30#$2D68#$2D6F#$2D70 +
    #$2D80#$2D97#$2DA0#$2DA7#$2DA8#$2DAF#$2DB0#$2DB7#$2DB8#$2DBF#$2DC0#$2DC7#$2DC8#$2DCF#$2DD0#$2DD7 +
    #$2DD8#$2DDF#$2E2F#$2E30#$3005#$3008#$3021#$302A#$3031#$3036#$3038#$303D#$3041#$3097#$309D#$30A0 +
    #$30A1#$30FB#$30FC#$3100#$3105#$3130#$3131#$318F#$3192#$3196#$31A0#$31C0#$31F0#$3200#$3220#$322A +
    #$3248#$3250#$3251#$3260#$3280#$328A#$32B1#$32C0#$3400#$4DC0#$4E00#$A48D#$A4D0#$A4FE#$A500#$A60D +
    #$A610#$A62C#$A640#$A66F#$A67F#$A69E#$A6A0#$A6F0#$A717#$A720#$A722#$A789#$A78B#$A7CE#$A7D0#$A7D2 +
    #$A7D3#$A7D4#$A7D5#$A7DD#$A7F2#$A802#$A803#$A806#$A807#$A80B#$A80C#$A823#$A830#$A836#$A840#$A874 +
    #$A882#$A8B4#$A8D0#$A8DA#$A8F2#$A8F8#$A8FB#$A8FC#$A8FD#$A8FF#$A900#$A926#$A930#$A947#$A960#$A97D +
    #$A984#$A9B3#$A9CF#$A9DA#$A9E0#$A9E5#$A9E6#$A9FF#$AA00#$AA29#$AA40#$AA43#$AA44#$AA4C#$AA50#$AA5A +
    #$AA60#$AA77#$AA7A#$AA7B#$AA7E#$AAB0#$AAB1#$AAB2#$AAB5#$AAB7#$AAB9#$AABE#$AAC0#$AAC1#$AAC2#$AAC3 +
    #$AADB#$AADE#$AAE0#$AAEB#$AAF2#$AAF5#$AB01#$AB07#$AB09#$AB0F#$AB11#$AB17#$AB20#$AB27#$AB28#$AB2F +
    #$AB30#$AB5B#$AB5C#$AB6A#$AB70#$ABE3#$ABF0#$ABFA#$AC00#$D7A4#$D7B0#$D7C7#$D7CB#$D7FC#$F900#$FA6E +
    #$FA70#$FADA#$FB00#$FB07#$FB13#$FB18#$FB1D#$FB1E#$FB1F#$FB29#$FB2A#$FB37#$FB38#$FB3D#$FB3E#$FB3F +
    #$FB40#$FB42#$FB43#$FB45#$FB46#$FBB2#$FBD3#$FD3E#$FD50#$FD90#$FD92#$FDC8#$FDF0#$FDFC#$FE70#$FE75 +
    #$FE76#$FEFD#$FF10#$FF1A#$FF21#$FF3B#$FF41#$FF5B#$FF66#$FFBF#$FFC2#$FFC8#$FFCA#$FFD0#$FFD2#$FFD8 +
    #$FFDA#$FFDD;
{ The end of the letters and numbers. }

{ Whether a character beyond ASCII is a letter or a number by its Unicode category (letters of each case, modifier and
  other letters, decimal, letter and other numbers), as System.Character classifies it, the platform's tables:
  LettersAndNumbers holds the first character of each run of them and of each run of others after it, from #$80, so
  that the count of those at or before C is odd within a run of letters and numbers. }
function IsLetterOrNumberBeyondAscii(C: Char): Boolean;
var
  Low, High, Middle: Integer;
begin
  Low := 0;
  High := Length(LettersAndNumbers);
  while Low < High do
  begin
    Middle := (Low + High) div 2;
    if LettersAndNumbers[Middle + 1] <= C then
      Low := Middle + 1
    else
      High := Middle;
  end;
  Result := Odd(Low);
end;

{ Whether the specifier after a % at Fmt[I] ends Format's text there, without an error, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: Format's Invalid Specifier and StrToInt of Spaced Text as dcc64's"): where the format ends before its
  type, or its type is neither a letter nor a number ('%', 'a%!b' and 'a%--5d' end at 'a'), its * taking no argument;
  a letter or a number that is no type is EConvertError, as a type that does not fit its argument. A character beyond
  ASCII is a letter or a number by its Unicode category (IsLetterOrNumberBeyondAscii; TO-DO-PAS "Native Pascal: Format's
  Specifier of a Character Beyond ASCII, as dcc64": '%'#$BC, a number, EConvertError, '%'#$D7, a symbol, the text's
  end). }
function FormatEnds(const Fmt: string; I: Integer): Boolean;

  procedure SkipNumber(var I: Integer; var Found: Boolean);
  begin
    if (I <= Length(Fmt)) and (Fmt[I] = '*') then
    begin
      Inc(I);
      Found := True;
    end
    else
      while (I <= Length(Fmt)) and (Fmt[I] >= '0') and (Fmt[I] <= '9') do
      begin
        Inc(I);
        Found := True;
      end;
  end;

var
  Found, Unused: Boolean;
  C: Char;
begin
  { %[index:][-][width][.precision]type, as Format reads it. }
  Found := False;
  Unused := False;
  SkipNumber(I, Found);
  if (I <= Length(Fmt)) and (Fmt[I] = ':') then
  begin
    Found := False;
    Inc(I);
  end;
  if (I <= Length(Fmt)) and (Fmt[I] = '-') then
    Inc(I);
  if not Found then
    SkipNumber(I, Unused);
  if (I <= Length(Fmt)) and (Fmt[I] = '.') then
  begin
    Inc(I);
    SkipNumber(I, Unused);
  end;
  if I > Length(Fmt) then
    Exit(True);
  C := Fmt[I];
  if Ord(C) < $80 then
    Result := not (((C >= 'A') and (C <= 'Z')) or ((C >= 'a') and (C <= 'z')) or ((C >= '0') and (C <= '9')))
  else
    Result := not IsLetterOrNumberBeyondAscii(C);
end;

{ Format's next argument, EConvertError where there is none. }
function FormatArgument(const Fmt: string; const Args: array of const; var Next: Integer): TVarRec;
begin
  if (Next < 0) or (Next > High(Args)) then
    raise EConvertError.Create('No argument for format ''' + Fmt + '''');
  Result := Args[Next];
  Inc(Next);
end;

{ A number of a format specifier at Fmt[I]: its digits, or * and the next argument, an Integer; -1 where it has none. }
function FormatNumber(const Fmt: string; var I: Integer; const Args: array of const; var Next: Integer): Integer;
var
  Arg: TVarRec;
begin
  Result := -1;
  if (I <= Length(Fmt)) and (Fmt[I] = '*') then
  begin
    Arg := FormatArgument(Fmt, Args, Next);
    if Arg.VType <> vtInteger then
      FormatError(Fmt);
    Result := Arg.VInteger;
    Inc(I);
  end
  else
    while (I <= Length(Fmt)) and (Fmt[I] >= '0') and (Fmt[I] <= '9') do
    begin
      if Result < 0 then
        Result := 0;
      Result := Result * 10 + Ord(Fmt[I]) - Ord('0');
      Inc(I);
    end;
end;

{ A format specifier's text of its argument: Kind its type, in capitals, Precision -1 where it has none. }
function FormatValue(const Fmt: string; Kind: Char; const Arg: TVarRec; Precision: Integer; const Settings: TFormatSettings): string;
var
  Value: Int64;
  Magnitude: UInt64;
  Real: Double;
  Scaled: PInt64;
  Most: Integer;
begin
  Result := '';
  Value := 0;
  Real := 0;
  case Kind of
    'D', 'U', 'X':
      begin
        { A variant is no integer here, whatever it holds: EConvertError, as dcc64 37.0 raises it (TO-DO-PAS "Native
          Pascal: Format's %x of a Variant as dcc64's"). }
        if Arg.VType = vtInteger then
          Value := Arg.VInteger
        else if Arg.VType = vtInt64 then
          Value := Arg.VInt64^
        else
          FormatError(Fmt);
        { An Integer's 32 bits for u and x, an Int64's 64. }
        if (Kind <> 'D') and (Arg.VType = vtInteger) then
          Magnitude := UInt64(Value) and $FFFFFFFF
        else if (Kind <> 'D') or (Value >= 0) then
          Magnitude := UInt64(Value)
        else
          Magnitude := UInt64(-(Value + 1)) + 1;
        if Kind = 'X' then
          Result := HexOf(Magnitude, Precision)
        else
        begin
          Result := UIntToStr(Magnitude);
          while Length(Result) < Precision do
            Result := '0' + Result;
          if (Kind = 'D') and (Value < 0) then
            Result := '-' + Result;
        end;
      end;
    'E', 'F', 'G', 'N', 'M':
      begin
        { A Currency's own digits, up to 19 of them (TO-DO-PAS "Native Pascal: Currency and Comp"), all of them for e and
          g whatever the precision; a precision above 18 the default's, as dcc64 37.0 takes them (TO-DO-PAS "Native
          Pascal: SysUtils' Formatting of Reals as dcc64's", "Native Pascal: CurrToStrF, FormatCurr and %e of a Currency
          as dcc64's"). }
        Scaled := nil;
        Most := 17;
        if Precision > 18 then
          Precision := -1;
        if Arg.VType = vtCurrency then
        begin
          Real := Arg.VCurrency^;
          Scaled := PInt64(Arg.VCurrency);
          Most := 19;
        end
        else if Arg.VType = vtExtended then
          Real := Arg.VExtended^
        else
          { A variant is no number here either, as dcc64 37.0 takes it. }
          FormatError(Fmt);
        case Kind of
          'E':
            begin
              if Precision < 0 then
                Precision := 15;
              if Scaled <> nil then
                Precision := Most;
              Result := RealToStrF(Real, Scaled, ffExponent, Precision, 3, Settings);
            end;
          'F':
            begin
              if Precision < 0 then
                Precision := 2;
              Result := RealToStrF(Real, Scaled, ffFixed, Most, Precision, Settings);
            end;
          'G':
            begin
              if Precision < 0 then
                Precision := 15;
              if Scaled <> nil then
                Precision := Most;
              Result := RealToStrF(Real, Scaled, ffGeneral, Precision, 3, Settings);
            end;
          'N':
            begin
              if Precision < 0 then
                Precision := 2;
              Result := RealToStrF(Real, Scaled, ffNumber, Most, Precision, Settings);
            end;
        else
          if Precision < 0 then
            Precision := Settings.CurrencyDecimals;
          Result := RealToStrF(Real, Scaled, ffCurrency, Most, Precision, Settings);
        end;
      end;
    'P':
      begin
        if Arg.VType <> vtPointer then
          FormatError(Fmt);
        Result := HexOf(UInt64(NativeUInt(Arg.VPointer)), 16);
      end;
    'S':
      begin
        case Arg.VType of
          vtUnicodeString: Result := Arg.VUnicodeString;
          vtWideString: Result := Arg.VWideString;
          vtAnsiString: Result := string(Arg.VAnsiString);
          vtString: Result := string(Arg.VString^);
          { An AnsiChar as the Char of its byte's code, Format('%s', [#128]) #$80, as dcc64 37.0 formats it. }
          vtChar: Result := Char(Ord(Arg.VChar));
          vtWideChar: Result := Arg.VWideChar;
          vtPChar: Result := string(AnsiString(Arg.VPChar));
          vtPWideChar: Result := string(Arg.VPWideChar);
          { A variant's text, as System.Variants writes it for Format: Null's '', a variant array's
            EVariantTypeCastError, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Format's %x of a Variant as dcc64's"). }
          vtVariant:
            if Assigned(_VarToUStrProc) then
              Result := _VarToUStrProc(TVarData(Arg.VVariant^))
            else
              FormatError(Fmt);
        else
          FormatError(Fmt);
        end;
        if (Precision >= 0) and (Precision < Length(Result)) then
          Result := Copy(Result, 1, Precision);
      end;
  else
    FormatError(Fmt);
  end;
end;

function Format(const Fmt: string; const Args: array of const; const AFormatSettings: TFormatSettings): string;
var
  I, Next, Number, Width, Precision: Integer;
  LeftJustify: Boolean;
  Kind: Char;
  Text: string;
begin
  Result := '';
  Next := 0;
  I := 1;
  while I <= Length(Fmt) do
  begin
    if Fmt[I] <> '%' then
    begin
      Result := Result + Fmt[I];
      Inc(I);
      Continue;
    end;
    Inc(I);
    if (I <= Length(Fmt)) and (Fmt[I] = '%') then
    begin
      Result := Result + '%';
      Inc(I);
      Continue;
    end;
    { %[index:][-][width][.precision]type; the text ends where the specifier is cut short or its type is no letter. }
    if FormatEnds(Fmt, I) then
      Exit;
    Number := FormatNumber(Fmt, I, Args, Next);
    if (I <= Length(Fmt)) and (Fmt[I] = ':') then
    begin
      Next := Number;
      if Next < 0 then
        Next := 0;
      Number := -1;
      Inc(I);
    end;
    LeftJustify := (I <= Length(Fmt)) and (Fmt[I] = '-');
    if LeftJustify then
      Inc(I);
    if Number < 0 then
      Number := FormatNumber(Fmt, I, Args, Next);
    Width := Number;
    Precision := -1;
    if (I <= Length(Fmt)) and (Fmt[I] = '.') then
    begin
      Inc(I);
      Precision := FormatNumber(Fmt, I, Args, Next);
      if Precision < 0 then
        Precision := 0;
    end;
    if I > Length(Fmt) then
      FormatError(Fmt);
    Kind := Fmt[I];
    if (Kind >= 'a') and (Kind <= 'z') then
      Kind := Chr(Ord(Kind) - 32);
    Inc(I);
    Text := FormatValue(Fmt, Kind, FormatArgument(Fmt, Args, Next), Precision, AFormatSettings);
    while Length(Text) < Width do
      if LeftJustify then
        Text := Text + ' '
      else
        Text := ' ' + Text;
    Result := Result + Text;
  end;
end;

function Format(const Fmt: string; const Args: array of const): string;
begin
  Result := Format(Fmt, Args, FormatSettings);
end;

function UpperCase(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if (S[I] >= 'a') and (S[I] <= 'z') then
      Result := Result + Chr(Ord(S[I]) - 32)
    else
      Result := Result + S[I];
end;

function LowerCase(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if (S[I] >= 'A') and (S[I] <= 'Z') then
      Result := Result + Chr(Ord(S[I]) + 32)
    else
      Result := Result + S[I];
end;

function TrimLeft(const S: string): string;
var
  First: Integer;
begin
  First := 1;
  while (First <= Length(S)) and (S[First] <= ' ') do
    Inc(First);
  Result := Copy(S, First, MaxInt);
end;

function TrimRight(const S: string): string;
var
  Last: Integer;
begin
  Last := Length(S);
  while (Last > 0) and (S[Last] <= ' ') do
    Dec(Last);
  Result := Copy(S, 1, Last);
end;

function CompareStr(const S1, S2: string): Integer;
var
  I, Count: Integer;
begin
  Count := Length(S1);
  if Length(S2) < Count then
    Count := Length(S2);
  for I := 1 to Count do
    if S1[I] <> S2[I] then
      Exit(Ord(S1[I]) - Ord(S2[I]));
  Result := Length(S1) - Length(S2);
end;

function CompareText(const S1, S2: string): Integer;
begin
  Result := CompareStr(UpperCase(S1), UpperCase(S2));
end;

function SameStr(const S1, S2: string): Boolean;
begin
  Result := S1 = S2;
end;

function SameText(const S1, S2: string): Boolean;
begin
  Result := CompareText(S1, S2) = 0;
end;

function CompareText(const S1, S2: string; LocaleOptions: TLocaleOptions): Integer;
begin
  if LocaleOptions = loUserLocale then
    Result := AnsiCompareText(S1, S2)
  else
    Result := CompareText(S1, S2);
end;

function SameText(const S1, S2: string; LocaleOptions: TLocaleOptions): Boolean;
begin
  Result := CompareText(S1, S2, LocaleOptions) = 0;
end;

function AnsiQuotedStr(const S: string; Quote: Char): string;
var
  I: Integer;
begin
  Result := Quote;
  for I := 1 to Length(S) do
  begin
    Result := Result + S[I];
    if S[I] = Quote then
      Result := Result + Quote;
  end;
  Result := Result + Quote;
end;

function QuotedStr(const S: string): string;
begin
  Result := AnsiQuotedStr(S, '''');
end;

function AnsiDequotedStr(const S: string; AQuote: Char): string;
var
  I: Integer;
begin
  if (S = '') or (S[1] <> AQuote) then
    Exit(S);
  Result := '';
  I := 2;
  while I <= Length(S) do
  begin
    if S[I] = AQuote then
    begin
      if (I = Length(S)) or (S[I + 1] <> AQuote) then
        Break;
      Inc(I);
    end;
    Result := Result + S[I];
    Inc(I);
  end;
  { The string itself where nothing is in its quotes, or its quote is not closed, but for a string that ends in one. }
  if ((Result = '') or (I >= Length(S))) and (S[Length(S)] <> AQuote) then
    Result := S;
end;

function StringReplace(const S, OldPattern, NewPattern: string; Flags: TReplaceFlags): string;
var
  Text, Pattern: string;
  Start, Found: Integer;
begin
  Text := S;
  Pattern := OldPattern;
  if rfIgnoreCase in Flags then
  begin
    Text := AnsiUpperCase(S);
    Pattern := AnsiUpperCase(OldPattern);
  end;
  Result := '';
  Start := 1;
  if Pattern <> '' then
    repeat
      Found := Pos(Pattern, Text, Start);
      if Found = 0 then
        Break;
      Result := Result + Copy(S, Start, Found - Start) + NewPattern;
      Start := Found + Length(Pattern);
    until not (rfReplaceAll in Flags);
  Result := Result + Copy(S, Start, MaxInt);
end;

function LastDelimiter(const Delimiters, S: string): Integer;
begin
  Result := Length(S);
  while (Result > 0) and (Pos(S[Result], Delimiters) = 0) do
    Dec(Result);
end;

function IsPathDelimiter(const S: string; Index: Integer): Boolean;
begin
  Result := (Index > 0) and (Index <= Length(S)) and (S[Index] = PathDelim);
end;

function IsDelimiter(const Delimiters, S: string; Index: Integer): Boolean;
var
  C: Char;
  I: Integer;
begin
  Result := False;
  if (Index <= 0) or (Index > Length(S)) then
    Exit;
  C := S[Index];
  if (Ord(C) >= $D800) and (Ord(C) <= $DFFF) then
    Exit;
  if C = #0 then
    Exit(True);
  for I := 1 to Length(Delimiters) do
  begin
    if Delimiters[I] = #0 then
      Exit;
    if Delimiters[I] = C then
      Exit(True);
  end;
end;

function IncludeTrailingPathDelimiter(const S: string): string;
begin
  Result := S;
  if not IsPathDelimiter(S, Length(S)) then
    Result := S + PathDelim;
end;

function ExcludeTrailingPathDelimiter(const S: string): string;
begin
  Result := S;
  if IsPathDelimiter(S, Length(S)) then
    Result := Copy(S, 1, Length(S) - 1);
end;

function ExtractFilePath(const FileName: string): string;
begin
  Result := Copy(FileName, 1, LastDelimiter(PathDelim + DriveDelim, FileName));
end;

function ExtractFileDir(const FileName: string): string;
var
  I: Integer;
begin
  I := LastDelimiter(PathDelim + DriveDelim, FileName);
  if (I > 1) and (FileName[I] = PathDelim) and (Pos(FileName[I - 1], PathDelim + DriveDelim) = 0) then
    Dec(I);
  Result := Copy(FileName, 1, I);
end;

function IsRelativePath(const Path: string): Boolean;
begin
  Result := ((Path = '') or (Path[1] <> PathDelim)) and ((Length(Path) <= 1) or (Path[2] <> DriveDelim));
end;

function ExtractFileDrive(const FileName: string): string;
var
  I, Delimiters: Integer;
begin
  Result := '';
  if (Length(FileName) >= 2) and (FileName[2] = DriveDelim) then
    Result := Copy(FileName, 1, 2)
  else if (Length(FileName) >= 2) and (FileName[1] = PathDelim) and (FileName[2] = PathDelim) then
  begin
    { \\server\share: to the delimiter after the share's name. }
    Delimiters := 0;
    I := 3;
    while (I < Length(FileName)) and (Delimiters < 2) do
    begin
      if FileName[I] = PathDelim then
        Inc(Delimiters);
      if Delimiters < 2 then
        Inc(I);
    end;
    if (I <= Length(FileName)) and (FileName[I] = PathDelim) then
      Dec(I);
    Result := Copy(FileName, 1, I);
  end;
end;

function ExtractFileName(const FileName: string): string;
begin
  Result := Copy(FileName, LastDelimiter(PathDelim + DriveDelim, FileName) + 1, MaxInt);
end;

function ExtractFileExt(const FileName: string): string;
var
  I: Integer;
begin
  Result := '';
  I := LastDelimiter('.' + PathDelim + DriveDelim, FileName);
  if (I > 0) and (FileName[I] = '.') then
    Result := Copy(FileName, I, MaxInt);
end;

function ChangeFileExt(const FileName, Extension: string): string;
var
  I: Integer;
begin
  I := LastDelimiter('.' + PathDelim + DriveDelim, FileName);
  if (I = 0) or (FileName[I] <> '.') then
    I := Length(FileName) + 1;
  Result := Copy(FileName, 1, I - 1) + Extension;
end;

function Trim(const S: string): string;
var
  First, Last: Integer;
begin
  First := 1;
  Last := Length(S);
  while (First <= Last) and (S[First] <= ' ') do
    Inc(First);
  while (Last >= First) and (S[Last] <= ' ') do
    Dec(Last);
  Result := Copy(S, First, Last - First + 1);
end;

{ TFormatSettings }

class function TFormatSettings.Create: TFormatSettings;
const
  Months: array[1..12] of string = ('January', 'February', 'March', 'April', 'May', 'June', 'July', 'August',
    'September', 'October', 'November', 'December');
  Days: array[1..7] of string = ('Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday');
var
  I: Integer;
begin
  Result.CurrencyString := '$';
  Result.CurrencyFormat := 0;
  Result.CurrencyDecimals := 2;
  Result.NegCurrFormat := 0;
  Result.ThousandSeparator := ',';
  Result.DecimalSeparator := '.';
  Result.DateSeparator := '/';
  Result.TimeSeparator := ':';
  Result.ShortDateFormat := 'M/d/yyyy';
  Result.LongDateFormat := 'dddd, MMMM d, yyyy';
  Result.TimeAMString := 'AM';
  Result.TimePMString := 'PM';
  Result.ShortTimeFormat := 'h:mm AMPM';
  Result.LongTimeFormat := 'h:mm:ss AMPM';
  for I := 1 to 12 do
  begin
    Result.LongMonthNames[I] := Months[I];
    Result.ShortMonthNames[I] := System.Copy(Months[I], 1, 3);
  end;
  for I := 1 to 7 do
  begin
    Result.LongDayNames[I] := Days[I];
    Result.ShortDayNames[I] := System.Copy(Days[I], 1, 3);
  end;
  Result.TwoDigitYearCenturyWindow := 50;
end;

class function TFormatSettings.Invariant: TFormatSettings;
begin
  Result := Create;
  Result.CurrencyString := #$00A4;
  Result.ShortDateFormat := 'MM/dd/yyyy';
  Result.LongDateFormat := 'dddd, dd MMMM yyyy';
  Result.ShortTimeFormat := 'HH:mm';
  Result.LongTimeFormat := 'HH:mm:ss';
end;

{ TStringHelper }

{ Whether a character is one of Chars. }
function InChars(C: Char; const Chars: array of Char): Boolean;
var
  I: Integer;
begin
  for I := 0 to High(Chars) do
    if Chars[I] = C then
      Exit(True);
  Result := False;
end;

{ The parts of S between any of Separators, as TStringHelper.Split gives them. }
function SplitParts(const S: string; const Separators: array of string; Count: Integer; Options: TStringSplitOptions): TArray<string>;
var
  Total, Start, I, J, Found, FoundLength: Integer;
  Part: string;
begin
  Result := nil;
  Total := 0;
  if (S = '') or (Count <= 0) then
    Exit;
  Start := 1;
  while Total < Count do
  begin
    Found := 0;
    FoundLength := 0;
    I := Start;
    while (Found = 0) and (I <= Length(S)) do
    begin
      for J := 0 to High(Separators) do
        if (Separators[J] <> '') and (Copy(S, I, Length(Separators[J])) = Separators[J]) then
        begin
          Found := I;
          FoundLength := Length(Separators[J]);
          Break;
        end;
      Inc(I);
    end;
    if Found = 0 then
      Part := Copy(S, Start, MaxInt)
    else
      Part := Copy(S, Start, Found - Start);
    if (Part <> '') or (Options = TStringSplitOptions.None) or ((Options = TStringSplitOptions.ExcludeLastEmpty) and (Found <> 0)) then
    begin
      if Total = Length(Result) then
        SetLength(Result, Total * 2 + 4);
      Result[Total] := Part;
      Inc(Total);
    end;
    if Found = 0 then
      Break;
    Start := Found + FoundLength;
  end;
  SetLength(Result, Total);
end;

{ Characters as strings of one, for SplitParts. }
function CharsAsStrings(const Chars: array of Char): TArray<string>;
var
  I: Integer;
begin
  SetLength(Result, Length(Chars));
  for I := 0 to High(Chars) do
    Result[I] := Chars[I];
end;

function TStringHelper.GetChars(Index: Integer): Char;
begin
  Result := Self[Index + 1];
end;

function TStringHelper.GetLength: Integer;
begin
  Result := System.Length(Self);
end;

class function TStringHelper.Create(C: Char; Count: Integer): string;
begin
  Result := StringOfChar(C, Count);
end;

class function TStringHelper.Create(const Value: array of Char): string;
begin
  Result := Create(Value, 0, System.Length(Value));
end;

class function TStringHelper.Create(const Value: array of Char; StartIndex, Length: Integer): string;
var
  I: Integer;
begin
  SetLength(Result, Length);
  for I := 0 to Length - 1 do
    Result[I + 1] := Value[StartIndex + I];
end;

class function TStringHelper.CompareOrdinal(const StrA, StrB: string): Integer;
begin
  Result := CompareStr(StrA, StrB);
end;

class function TStringHelper.CompareOrdinal(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer): Integer;
begin
  Result := CompareStr(System.Copy(StrA, IndexA + 1, Length), System.Copy(StrB, IndexB + 1, Length));
end;

class function TStringHelper.CompareText(const StrA, StrB: string): Integer;
begin
  Result := AnsiCompareText(StrA, StrB);
end;

class function TStringHelper.Copy(const Str: string): string;
begin
  Result := Str;
end;

class function TStringHelper.Equals(const A, B: string): Boolean;
begin
  Result := A = B;
end;

class function TStringHelper.Format(const Format: string; const Args: array of const): string;
begin
  Result := System.SysUtils.Format(Format, Args);
end;

class function TStringHelper.IsNullOrEmpty(const Value: string): Boolean;
begin
  Result := Value = '';
end;

class function TStringHelper.IsNullOrWhiteSpace(const Value: string): Boolean;
begin
  Result := System.SysUtils.Trim(Value) = '';
end;

{ The values of an array of const joined, each written as dcc64 37.0's Join writes it (TO-DO-PAS "Native Pascal:
  string.Join of a Bracketed List Ambiguous as dcc64", its probes): an integer, a real, a Currency, a Boolean (True,
  False), an AnsiChar, a string and a PAnsiChar's text; an object's ToString, a class's name; any other kind
  '(Unknown) : ' and its VType. }
class function TStringHelper.Join(const Separator: string; const Values: array of const): string;
var
  I: Integer;
  Item: string;
begin
  Result := '';
  for I := 0 to System.High(Values) do
  begin
    case Values[I].VType of
      vtInteger: Item := IntToStr(Values[I].VInteger);
      vtInt64: Item := IntToStr(Values[I].VInt64^);
      vtExtended: Item := FloatToStr(Values[I].VExtended^);
      vtCurrency: Item := CurrToStr(Values[I].VCurrency^);
      vtBoolean: Item := BoolToStr(Values[I].VBoolean, True);
      vtChar: Item := string(AnsiString(Values[I].VChar));
      vtUnicodeString: Item := Values[I].VUnicodeString;
      vtPChar: Item := string(AnsiString(Values[I].VPChar));
      vtObject: Item := Values[I].VObject.ToString;
      vtClass: Item := Values[I].VClass.ClassName;
    else
      Item := '(Unknown) : ' + IntToStr(Values[I].VType);
    end;
    if I > 0 then
      Result := Result + Separator;
    Result := Result + Item;
  end;
end;

class function TStringHelper.Join(const Separator: string; const Values: array of string): string;
begin
  Result := Join(Separator, Values, 0, System.Length(Values));
end;

class function TStringHelper.Join(const Separator: string; const Values: array of string; StartIndex, Count: Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := StartIndex to StartIndex + Count - 1 do
  begin
    if I > StartIndex then
      Result := Result + Separator;
    Result := Result + Values[I];
  end;
end;

class function TStringHelper.LowerCase(const S: string): string;
begin
  Result := System.SysUtils.LowerCase(S);
end;

class function TStringHelper.UpperCase(const S: string): string;
begin
  Result := System.SysUtils.UpperCase(S);
end;

class function TStringHelper.Parse(const Value: Integer): string;
begin
  Result := IntToStr(Value);
end;

class function TStringHelper.Parse(const Value: Int64): string;
begin
  Result := IntToStr(Value);
end;

class function TStringHelper.Parse(const Value: Boolean): string;
begin
  Result := BoolToStr(Value);
end;

class function TStringHelper.Parse(const Value: Extended): string;
begin
  Result := FloatToStr(Value);
end;

class function TStringHelper.ToBoolean(const S: string): Boolean;
begin
  Result := StrToBool(S);
end;

class function TStringHelper.ToInteger(const S: string): Integer;
begin
  Result := StrToInt(S);
end;

class function TStringHelper.ToInt64(const S: string): Int64;
begin
  Result := StrToInt64(S);
end;

class function TStringHelper.ToSingle(const S: string): Single;
begin
  Result := StrToFloat(S);
end;

class function TStringHelper.ToDouble(const S: string): Double;
begin
  Result := StrToFloat(S);
end;

class function TStringHelper.ToExtended(const S: string): Extended;
begin
  Result := StrToFloat(S);
end;

class function TStringHelper.StartsText(const ASubText, AText: string): Boolean;
begin
  Result := AText.StartsWith(ASubText, True);
end;

class function TStringHelper.EndsText(const ASubText, AText: string): Boolean;
begin
  Result := AText.EndsWith(ASubText, True);
end;

function TStringHelper.CompareTo(const StrB: string): Integer;
begin
  Result := AnsiCompareStr(Self, StrB);
end;

function TStringHelper.Contains(const Value: string): Boolean;
begin
  Result := Pos(Value, Self) > 0;
end;

procedure TStringHelper.CopyTo(SourceIndex: Integer; var Destination: array of Char; DestinationIndex, Count: Integer);
var
  I: Integer;
begin
  for I := 0 to Count - 1 do
    Destination[DestinationIndex + I] := Self[SourceIndex + I + 1];
end;

function TStringHelper.CountChar(const C: Char): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 1 to System.Length(Self) do
    if Self[I] = C then
      Inc(Result);
end;

function TStringHelper.DeQuotedString: string;
begin
  Result := DeQuotedString('''');
end;

function TStringHelper.DeQuotedString(const QuoteChar: Char): string;
var
  I, Last: Integer;
begin
  Last := System.Length(Self);
  if (Last < 2) or (Self[1] <> QuoteChar) or (Self[Last] <> QuoteChar) then
    Exit(Self);
  Result := '';
  I := 2;
  while I < Last do
  begin
    Result := Result + Self[I];
    if (Self[I] = QuoteChar) and (I + 1 < Last) and (Self[I + 1] = QuoteChar) then
      Inc(I);
    Inc(I);
  end;
end;

function TStringHelper.EndsWith(const Value: string): Boolean;
begin
  Result := EndsWith(Value, False);
end;

function TStringHelper.EndsWith(const Value: string; IgnoreCase: Boolean): Boolean;
var
  Tail: string;
begin
  if System.Length(Value) > System.Length(Self) then
    Exit(False);
  Tail := System.Copy(Self, System.Length(Self) - System.Length(Value) + 1, System.Length(Value));
  if IgnoreCase then
    Result := AnsiSameText(Tail, Value)
  else
    Result := Tail = Value;
end;

function TStringHelper.Equals(const Value: string): Boolean;
begin
  Result := Self = Value;
end;

{ FNV-1a of the characters, as Generics.Defaults' default comparer of strings hashes them. }
function TStringHelper.GetHashCode: Integer;
var
  Hash: Cardinal;
  I: Integer;
begin
  Hash := 2166136261;
  for I := 1 to System.Length(Self) do
    Hash := (Hash xor Ord(Self[I])) * 16777619;
  Result := Integer(Hash);
end;

function TStringHelper.IndexOf(Value: Char): Integer;
begin
  Result := Pos(Value, Self) - 1;
end;

function TStringHelper.IndexOf(const Value: string): Integer;
begin
  Result := Pos(Value, Self) - 1;
end;

function TStringHelper.IndexOf(Value: Char; StartIndex: Integer): Integer;
var
  S: string;
begin
  S := Value;
  Result := IndexOf(S, StartIndex, System.Length(Self) - StartIndex);
end;

function TStringHelper.IndexOf(const Value: string; StartIndex: Integer): Integer;
begin
  Result := IndexOf(Value, StartIndex, System.Length(Self) - StartIndex);
end;

function TStringHelper.IndexOf(Value: Char; StartIndex, Count: Integer): Integer;
var
  S: string;
begin
  S := Value;
  Result := IndexOf(S, StartIndex, Count);
end;

function TStringHelper.IndexOf(const Value: string; StartIndex, Count: Integer): Integer;
begin
  Result := Pos(Value, System.Copy(Self, StartIndex + 1, Count)) - 1;
  if Result >= 0 then
    Inc(Result, StartIndex);
end;

function TStringHelper.IndexOfAny(const AnyOf: array of Char): Integer;
begin
  Result := IndexOfAny(AnyOf, 0, System.Length(Self));
end;

function TStringHelper.IndexOfAny(const AnyOf: array of Char; StartIndex: Integer): Integer;
begin
  Result := IndexOfAny(AnyOf, StartIndex, System.Length(Self) - StartIndex);
end;

function TStringHelper.IndexOfAny(const AnyOf: array of Char; StartIndex, Count: Integer): Integer;
var
  I, Last: Integer;
begin
  Last := StartIndex + Count - 1;
  if Last >= System.Length(Self) then
    Last := System.Length(Self) - 1;
  for I := StartIndex to Last do
    if InChars(Self[I + 1], AnyOf) then
      Exit(I);
  Result := -1;
end;

function TStringHelper.Insert(StartIndex: Integer; const Value: string): string;
begin
  Result := System.Copy(Self, 1, StartIndex) + Value + System.Copy(Self, StartIndex + 1, MaxInt);
end;

function TStringHelper.IsDelimiter(const Delimiters: string; Index: Integer): Boolean;
begin
  Result := (Index >= 0) and (Index < System.Length(Self)) and (Pos(Self[Index + 1], Delimiters) > 0);
end;

function TStringHelper.IsEmpty: Boolean;
begin
  Result := Self = '';
end;

function TStringHelper.LastDelimiter(const Delims: string): Integer;
begin
  Result := System.SysUtils.LastDelimiter(Delims, Self) - 1;
end;

function TStringHelper.LastIndexOf(Value: Char): Integer;
var
  S: string;
begin
  S := Value;
  Result := LastIndexOf(S, System.Length(Self) - 1, System.Length(Self));
end;

function TStringHelper.LastIndexOf(const Value: string): Integer;
begin
  Result := LastIndexOf(Value, System.Length(Self) - 1, System.Length(Self));
end;

function TStringHelper.LastIndexOf(Value: Char; StartIndex: Integer): Integer;
var
  S: string;
begin
  S := Value;
  Result := LastIndexOf(S, StartIndex, StartIndex + 1);
end;

function TStringHelper.LastIndexOf(const Value: string; StartIndex: Integer): Integer;
begin
  Result := LastIndexOf(Value, StartIndex, StartIndex + 1);
end;

function TStringHelper.LastIndexOf(Value: Char; StartIndex, Count: Integer): Integer;
var
  S: string;
begin
  S := Value;
  Result := LastIndexOf(S, StartIndex, Count);
end;

{ The last place of Value that lies within the Count characters that end at StartIndex. }
function TStringHelper.LastIndexOf(const Value: string; StartIndex, Count: Integer): Integer;
var
  I, Lowest: Integer;
begin
  if StartIndex >= System.Length(Self) then
    StartIndex := System.Length(Self) - 1;
  Lowest := StartIndex - Count + 1;
  if Lowest < 0 then
    Lowest := 0;
  if Value <> '' then
    for I := StartIndex - System.Length(Value) + 1 downto Lowest do
      if System.Copy(Self, I + 1, System.Length(Value)) = Value then
        Exit(I);
  Result := -1;
end;

function TStringHelper.LastIndexOfAny(const AnyOf: array of Char): Integer;
begin
  Result := LastIndexOfAny(AnyOf, System.Length(Self) - 1, System.Length(Self));
end;

function TStringHelper.LastIndexOfAny(const AnyOf: array of Char; StartIndex: Integer): Integer;
begin
  Result := LastIndexOfAny(AnyOf, StartIndex, StartIndex + 1);
end;

function TStringHelper.LastIndexOfAny(const AnyOf: array of Char; StartIndex, Count: Integer): Integer;
var
  I, Lowest: Integer;
begin
  if StartIndex >= System.Length(Self) then
    StartIndex := System.Length(Self) - 1;
  Lowest := StartIndex - Count + 1;
  if Lowest < 0 then
    Lowest := 0;
  for I := StartIndex downto Lowest do
    if InChars(Self[I + 1], AnyOf) then
      Exit(I);
  Result := -1;
end;

function TStringHelper.PadLeft(TotalWidth: Integer): string;
begin
  Result := PadLeft(TotalWidth, ' ');
end;

function TStringHelper.PadLeft(TotalWidth: Integer; PaddingChar: Char): string;
begin
  if TotalWidth > System.Length(Self) then
    Result := StringOfChar(PaddingChar, TotalWidth - System.Length(Self)) + Self
  else
    Result := Self;
end;

function TStringHelper.PadRight(TotalWidth: Integer): string;
begin
  Result := PadRight(TotalWidth, ' ');
end;

function TStringHelper.PadRight(TotalWidth: Integer; PaddingChar: Char): string;
begin
  if TotalWidth > System.Length(Self) then
    Result := Self + StringOfChar(PaddingChar, TotalWidth - System.Length(Self))
  else
    Result := Self;
end;

function TStringHelper.QuotedString: string;
begin
  Result := QuotedString('''');
end;

function TStringHelper.QuotedString(const QuoteChar: Char): string;
var
  I: Integer;
begin
  Result := QuoteChar;
  for I := 1 to System.Length(Self) do
  begin
    Result := Result + Self[I];
    if Self[I] = QuoteChar then
      Result := Result + QuoteChar;
  end;
  Result := Result + QuoteChar;
end;

function TStringHelper.Remove(StartIndex: Integer): string;
begin
  Result := System.Copy(Self, 1, StartIndex);
end;

function TStringHelper.Remove(StartIndex, Count: Integer): string;
begin
  Result := System.Copy(Self, 1, StartIndex) + System.Copy(Self, StartIndex + Count + 1, MaxInt);
end;

function TStringHelper.Replace(OldChar, NewChar: Char): string;
begin
  Result := Replace(OldChar, NewChar, [rfReplaceAll]);
end;

function TStringHelper.Replace(OldChar, NewChar: Char; ReplaceFlags: TReplaceFlags): string;
var
  OldValue, NewValue: string;
begin
  OldValue := OldChar;
  NewValue := NewChar;
  Result := StringReplace(Self, OldValue, NewValue, ReplaceFlags);
end;

function TStringHelper.Replace(const OldValue, NewValue: string): string;
begin
  Result := StringReplace(Self, OldValue, NewValue, [rfReplaceAll]);
end;

function TStringHelper.Replace(const OldValue, NewValue: string; ReplaceFlags: TReplaceFlags): string;
begin
  Result := StringReplace(Self, OldValue, NewValue, ReplaceFlags);
end;

function TStringHelper.Split(const Separator: array of Char): TArray<string>;
begin
  Result := SplitParts(Self, CharsAsStrings(Separator), MaxInt, TStringSplitOptions.None);
end;

function TStringHelper.Split(const Separator: array of Char; Count: Integer): TArray<string>;
begin
  Result := SplitParts(Self, CharsAsStrings(Separator), Count, TStringSplitOptions.None);
end;

function TStringHelper.Split(const Separator: array of Char; Options: TStringSplitOptions): TArray<string>;
begin
  Result := SplitParts(Self, CharsAsStrings(Separator), MaxInt, Options);
end;

function TStringHelper.Split(const Separator: array of Char; Count: Integer; Options: TStringSplitOptions): TArray<string>;
begin
  Result := SplitParts(Self, CharsAsStrings(Separator), Count, Options);
end;

function TStringHelper.Split(const Separator: array of string): TArray<string>;
begin
  Result := SplitParts(Self, Separator, MaxInt, TStringSplitOptions.None);
end;

function TStringHelper.Split(const Separator: array of string; Count: Integer): TArray<string>;
begin
  Result := SplitParts(Self, Separator, Count, TStringSplitOptions.None);
end;

function TStringHelper.Split(const Separator: array of string; Options: TStringSplitOptions): TArray<string>;
begin
  Result := SplitParts(Self, Separator, MaxInt, Options);
end;

function TStringHelper.Split(const Separator: array of string; Count: Integer; Options: TStringSplitOptions): TArray<string>;
begin
  Result := SplitParts(Self, Separator, Count, Options);
end;

function TStringHelper.StartsWith(const Value: string): Boolean;
begin
  Result := StartsWith(Value, False);
end;

function TStringHelper.StartsWith(const Value: string; IgnoreCase: Boolean): Boolean;
var
  Head: string;
begin
  if System.Length(Value) > System.Length(Self) then
    Exit(False);
  Head := System.Copy(Self, 1, System.Length(Value));
  if IgnoreCase then
    Result := AnsiSameText(Head, Value)
  else
    Result := Head = Value;
end;

function TStringHelper.Substring(StartIndex: Integer): string;
begin
  Result := System.Copy(Self, StartIndex + 1, MaxInt);
end;

function TStringHelper.Substring(StartIndex, Length: Integer): string;
begin
  Result := System.Copy(Self, StartIndex + 1, Length);
end;

function TStringHelper.ToBoolean: Boolean;
begin
  Result := StrToBool(Self);
end;

function TStringHelper.ToCharArray: TArray<Char>;
begin
  Result := ToCharArray(0, System.Length(Self));
end;

function TStringHelper.ToCharArray(StartIndex, Length: Integer): TArray<Char>;
var
  I: Integer;
begin
  SetLength(Result, Length);
  for I := 0 to Length - 1 do
    Result[I] := Self[StartIndex + I + 1];
end;

function TStringHelper.ToDouble: Double;
begin
  Result := StrToFloat(Self);
end;

function TStringHelper.ToExtended: Extended;
begin
  Result := StrToFloat(Self);
end;

function TStringHelper.ToInt64: Int64;
begin
  Result := StrToInt64(Self);
end;

function TStringHelper.ToInteger: Integer;
begin
  Result := StrToInt(Self);
end;

function TStringHelper.ToSingle: Single;
begin
  Result := StrToFloat(Self);
end;

function TStringHelper.ToLower: string;
begin
  Result := AnsiLowerCase(Self);
end;

function TStringHelper.ToLowerInvariant: string;
begin
  Result := AnsiLowerCase(Self);
end;

function TStringHelper.ToUpper: string;
begin
  Result := AnsiUpperCase(Self);
end;

function TStringHelper.ToUpperInvariant: string;
begin
  Result := AnsiUpperCase(Self);
end;

function TStringHelper.Trim: string;
begin
  Result := System.SysUtils.Trim(Self);
end;

function TStringHelper.Trim(const TrimChars: array of Char): string;
begin
  Result := TrimLeft(TrimChars).TrimRight(TrimChars);
end;

function TStringHelper.TrimLeft: string;
begin
  Result := System.SysUtils.TrimLeft(Self);
end;

function TStringHelper.TrimLeft(const TrimChars: array of Char): string;
var
  I: Integer;
begin
  I := 1;
  while (I <= System.Length(Self)) and InChars(Self[I], TrimChars) do
    Inc(I);
  Result := System.Copy(Self, I, MaxInt);
end;

function TStringHelper.TrimRight: string;
begin
  Result := System.SysUtils.TrimRight(Self);
end;

function TStringHelper.TrimRight(const TrimChars: array of Char): string;
var
  I: Integer;
begin
  I := System.Length(Self);
  while (I >= 1) and InChars(Self[I], TrimChars) do
    Dec(I);
  Result := System.Copy(Self, 1, I);
end;

{ The integer helpers' Parse and TryParse, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Byte.Parse and Integer.Parse Errors
  as dcc64's", its probes): Parse's EConvertError names the type ("'258' is not a valid integer value for Byte type",
  NativeInt's 'Int64', NativeUInt's 'UInt64'); a Byte, a ShortInt, a SmallInt and a Word are read as an Integer is
  (TryStrToInt, '$FFFFFFFF' -1), a Cardinal as an Int64 is (TryStrToUInt), and each refuses a value beyond its range,
  TryParse leaving Value as it was; Integer's, Int64's and UInt64's TryParse give Val's value, as TryStrToInt does. }
procedure IntegerParseError(const S, TypeName: string);
begin
  raise EConvertError.Create('''' + S + ''' is not a valid integer value for ' + TypeName + ' type');
end;

{ Whether S is an Integer as TryStrToInt reads it, of Low..High, Value its value then. }
function SmallIntegerOf(const S: string; Low, High: Integer; out Value: Integer): Boolean;
begin
  Result := TryStrToInt(S, Value) and (Value >= Low) and (Value <= High);
end;

{ TByteHelper }

function TByteHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TByteHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TByteHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Byte(Self)), SizeOf(Byte) * 2);
end;

function TByteHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Byte(Self)), MinDigits);
end;

function TByteHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TByteHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TByteHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TByteHelper.Size: Integer;
begin
  Result := SizeOf(Byte);
end;

class function TByteHelper.ToString(const Value: Byte): string;
var
  V: Byte;
begin
  V := Value;
  Result := IntToStr(Integer(V));
end;

class function TByteHelper.Parse(const S: string): Byte;
var
  Parsed: Integer;
begin
  if not SmallIntegerOf(S, 0, 255, Parsed) then
    IntegerParseError(S, 'Byte');
  Result := Parsed;
end;

class function TByteHelper.TryParse(const S: string; out Value: Byte): Boolean;
var
  Parsed: Integer;
begin
  Result := SmallIntegerOf(S, 0, 255, Parsed);
  if Result then
    Value := Parsed;
end;

{ TShortIntHelper }

function TShortIntHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TShortIntHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TShortIntHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Byte(Self)), SizeOf(ShortInt) * 2);
end;

function TShortIntHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Byte(Self)), MinDigits);
end;

function TShortIntHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TShortIntHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TShortIntHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TShortIntHelper.Size: Integer;
begin
  Result := SizeOf(ShortInt);
end;

class function TShortIntHelper.ToString(const Value: ShortInt): string;
var
  V: ShortInt;
begin
  V := Value;
  Result := IntToStr(Integer(V));
end;

class function TShortIntHelper.Parse(const S: string): ShortInt;
var
  Parsed: Integer;
begin
  if not SmallIntegerOf(S, -128, 127, Parsed) then
    IntegerParseError(S, 'ShortInt');
  Result := Parsed;
end;

class function TShortIntHelper.TryParse(const S: string; out Value: ShortInt): Boolean;
var
  Parsed: Integer;
begin
  Result := SmallIntegerOf(S, -128, 127, Parsed);
  if Result then
    Value := Parsed;
end;

{ TSmallIntHelper }

function TSmallIntHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TSmallIntHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TSmallIntHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Word(Self)), SizeOf(SmallInt) * 2);
end;

function TSmallIntHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Word(Self)), MinDigits);
end;

function TSmallIntHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TSmallIntHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TSmallIntHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TSmallIntHelper.Size: Integer;
begin
  Result := SizeOf(SmallInt);
end;

class function TSmallIntHelper.ToString(const Value: SmallInt): string;
var
  V: SmallInt;
begin
  V := Value;
  Result := IntToStr(Integer(V));
end;

class function TSmallIntHelper.Parse(const S: string): SmallInt;
var
  Parsed: Integer;
begin
  if not SmallIntegerOf(S, -32768, 32767, Parsed) then
    IntegerParseError(S, 'SmallInt');
  Result := Parsed;
end;

class function TSmallIntHelper.TryParse(const S: string; out Value: SmallInt): Boolean;
var
  Parsed: Integer;
begin
  Result := SmallIntegerOf(S, -32768, 32767, Parsed);
  if Result then
    Value := Parsed;
end;

{ TWordHelper }

function TWordHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TWordHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TWordHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Word(Self)), SizeOf(Word) * 2);
end;

function TWordHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Word(Self)), MinDigits);
end;

function TWordHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TWordHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TWordHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TWordHelper.Size: Integer;
begin
  Result := SizeOf(Word);
end;

class function TWordHelper.ToString(const Value: Word): string;
var
  V: Word;
begin
  V := Value;
  Result := IntToStr(Integer(V));
end;

class function TWordHelper.Parse(const S: string): Word;
var
  Parsed: Integer;
begin
  if not SmallIntegerOf(S, 0, 65535, Parsed) then
    IntegerParseError(S, 'Word');
  Result := Parsed;
end;

class function TWordHelper.TryParse(const S: string; out Value: Word): Boolean;
var
  Parsed: Integer;
begin
  Result := SmallIntegerOf(S, 0, 65535, Parsed);
  if Result then
    Value := Parsed;
end;

{ TCardinalHelper }

function TCardinalHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TCardinalHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TCardinalHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Cardinal(Self)), SizeOf(Cardinal) * 2);
end;

function TCardinalHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Cardinal(Self)), MinDigits);
end;

function TCardinalHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TCardinalHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TCardinalHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TCardinalHelper.Size: Integer;
begin
  Result := SizeOf(Cardinal);
end;

class function TCardinalHelper.ToString(const Value: Cardinal): string;
var
  V: Cardinal;
begin
  V := Value;
  Result := UIntToStr(V);
end;

class function TCardinalHelper.Parse(const S: string): Cardinal;
begin
  if not TryStrToUInt(S, Result) then
    IntegerParseError(S, 'Cardinal');
end;

class function TCardinalHelper.TryParse(const S: string; out Value: Cardinal): Boolean;
var
  Parsed: Cardinal;
begin
  Result := TryStrToUInt(S, Parsed);
  if Result then
    Value := Parsed;
end;

{ TIntegerHelper }

function TIntegerHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TIntegerHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TIntegerHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(Cardinal(Self)), SizeOf(Integer) * 2);
end;

function TIntegerHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(Cardinal(Self)), MinDigits);
end;

function TIntegerHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TIntegerHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TIntegerHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TIntegerHelper.Size: Integer;
begin
  Result := SizeOf(Integer);
end;

class function TIntegerHelper.ToString(const Value: Integer): string;
var
  V: Integer;
begin
  V := Value;
  Result := IntToStr(V);
end;

class function TIntegerHelper.Parse(const S: string): Integer;
begin
  if not TryStrToInt(S, Result) then
    IntegerParseError(S, 'Integer');
end;

class function TIntegerHelper.TryParse(const S: string; out Value: Integer): Boolean;
begin
  Result := TryStrToInt(S, Value);
end;

{ TInt64Helper }

function TInt64Helper.ToString: string;
begin
  Result := ToString(Self);
end;

function TInt64Helper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TInt64Helper.ToHexString: string;
begin
  Result := IntToHex(Int64(UInt64(Self)), SizeOf(Int64) * 2);
end;

function TInt64Helper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(UInt64(Self)), MinDigits);
end;

function TInt64Helper.ToSingle: Single;
begin
  Result := Self;
end;

function TInt64Helper.ToDouble: Double;
begin
  Result := Self;
end;

function TInt64Helper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TInt64Helper.Size: Integer;
begin
  Result := SizeOf(Int64);
end;

class function TInt64Helper.ToString(const Value: Int64): string;
var
  V: Int64;
begin
  V := Value;
  Result := IntToStr(V);
end;

class function TInt64Helper.Parse(const S: string): Int64;
begin
  if not TryStrToInt64(S, Result) then
    IntegerParseError(S, 'Int64');
end;

class function TInt64Helper.TryParse(const S: string; out Value: Int64): Boolean;
begin
  Result := TryStrToInt64(S, Value);
end;

{ TUInt64Helper }

function TUInt64Helper.ToString: string;
begin
  Result := ToString(Self);
end;

function TUInt64Helper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TUInt64Helper.ToHexString: string;
begin
  Result := IntToHex(Int64(UInt64(Self)), SizeOf(UInt64) * 2);
end;

function TUInt64Helper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(UInt64(Self)), MinDigits);
end;

function TUInt64Helper.ToSingle: Single;
begin
  Result := Self;
end;

function TUInt64Helper.ToDouble: Double;
begin
  Result := Self;
end;

function TUInt64Helper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TUInt64Helper.Size: Integer;
begin
  Result := SizeOf(UInt64);
end;

class function TUInt64Helper.ToString(const Value: UInt64): string;
var
  V: UInt64;
begin
  V := Value;
  Result := UIntToStr(V);
end;

class function TUInt64Helper.Parse(const S: string): UInt64;
begin
  if not TryStrToUInt64(S, Result) then
    IntegerParseError(S, 'UInt64');
end;

class function TUInt64Helper.TryParse(const S: string; out Value: UInt64): Boolean;
begin
  Result := TryStrToUInt64(S, Value);
end;

{ TNativeIntHelper }

function TNativeIntHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TNativeIntHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TNativeIntHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(UInt64(Self)), SizeOf(NativeInt) * 2);
end;

function TNativeIntHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(UInt64(Self)), MinDigits);
end;

function TNativeIntHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TNativeIntHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TNativeIntHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TNativeIntHelper.Size: Integer;
begin
  Result := SizeOf(NativeInt);
end;

class function TNativeIntHelper.ToString(const Value: NativeInt): string;
var
  V: NativeInt;
begin
  V := Value;
  Result := IntToStr(Int64(V));
end;

class function TNativeIntHelper.Parse(const S: string): NativeInt;
var
  Parsed: Int64;
begin
  if not TryStrToInt64(S, Parsed) then
    IntegerParseError(S, 'Int64');
  Result := Parsed;
end;

class function TNativeIntHelper.TryParse(const S: string; out Value: NativeInt): Boolean;
var
  Parsed: Int64;
begin
  Result := TryStrToInt64(S, Parsed);
  Value := Parsed;
end;

{ TNativeUIntHelper }

function TNativeUIntHelper.ToString: string;
begin
  Result := ToString(Self);
end;

function TNativeUIntHelper.ToBoolean: Boolean;
begin
  Result := Self <> 0;
end;

function TNativeUIntHelper.ToHexString: string;
begin
  Result := IntToHex(Int64(UInt64(Self)), SizeOf(NativeUInt) * 2);
end;

function TNativeUIntHelper.ToHexString(const MinDigits: Word): string;
begin
  Result := IntToHex(Int64(UInt64(Self)), MinDigits);
end;

function TNativeUIntHelper.ToSingle: Single;
begin
  Result := Self;
end;

function TNativeUIntHelper.ToDouble: Double;
begin
  Result := Self;
end;

function TNativeUIntHelper.ToExtended: Extended;
begin
  Result := Self;
end;

class function TNativeUIntHelper.Size: Integer;
begin
  Result := SizeOf(NativeUInt);
end;

class function TNativeUIntHelper.ToString(const Value: NativeUInt): string;
var
  V: NativeUInt;
begin
  V := Value;
  Result := UIntToStr(UInt64(V));
end;

class function TNativeUIntHelper.Parse(const S: string): NativeUInt;
var
  Parsed: UInt64;
begin
  if not TryStrToUInt64(S, Parsed) then
    IntegerParseError(S, 'UInt64');
  Result := Parsed;
end;

class function TNativeUIntHelper.TryParse(const S: string; out Value: NativeUInt): Boolean;
var
  Parsed: UInt64;
begin
  Result := TryStrToUInt64(S, Parsed);
  Value := Parsed;
end;

{ TSingleHelper }

function TSingleHelper.ToString: string;
begin
  Result := FloatToStr(Self);
end;

function TSingleHelper.ToString(const AFormatSettings: TFormatSettings): string;
begin
  Result := FloatToStr(Self, AFormatSettings);
end;

function TSingleHelper.ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string;
begin
  Result := FloatToStrF(Self, Format, Precision, Digits);
end;

function TSingleHelper.IsNan: Boolean;
begin
  Result := IsNan(Self);
end;

function TSingleHelper.IsInfinity: Boolean;
begin
  Result := IsInfinity(Self);
end;

function TSingleHelper.IsNegativeInfinity: Boolean;
begin
  Result := IsNegativeInfinity(Self);
end;

function TSingleHelper.IsPositiveInfinity: Boolean;
begin
  Result := IsPositiveInfinity(Self);
end;

class function TSingleHelper.Size: Integer;
begin
  Result := SizeOf(Single);
end;

class function TSingleHelper.ToString(const Value: Single): string;
begin
  Result := FloatToStr(Value);
end;

class function TSingleHelper.Parse(const S: string): Single;
begin
  Result := StrToFloat(S);
end;

class function TSingleHelper.TryParse(const S: string; out Value: Single): Boolean;
begin
  Result := TryStrToFloat(S, Value);
end;

class function TSingleHelper.IsNan(const Value: Single): Boolean;
begin
  Result := Value <> Value;
end;

class function TSingleHelper.IsInfinity(const Value: Single): Boolean;
begin
  Result := (Value = PositiveInfinity) or (Value = NegativeInfinity);
end;

class function TSingleHelper.IsNegativeInfinity(const Value: Single): Boolean;
begin
  Result := Value = NegativeInfinity;
end;

class function TSingleHelper.IsPositiveInfinity(const Value: Single): Boolean;
begin
  Result := Value = PositiveInfinity;
end;

{ TDoubleHelper }

function TDoubleHelper.ToString: string;
begin
  Result := FloatToStr(Self);
end;

function TDoubleHelper.ToString(const AFormatSettings: TFormatSettings): string;
begin
  Result := FloatToStr(Self, AFormatSettings);
end;

function TDoubleHelper.ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string;
begin
  Result := FloatToStrF(Self, Format, Precision, Digits);
end;

function TDoubleHelper.IsNan: Boolean;
begin
  Result := IsNan(Self);
end;

function TDoubleHelper.IsInfinity: Boolean;
begin
  Result := IsInfinity(Self);
end;

function TDoubleHelper.IsNegativeInfinity: Boolean;
begin
  Result := IsNegativeInfinity(Self);
end;

function TDoubleHelper.IsPositiveInfinity: Boolean;
begin
  Result := IsPositiveInfinity(Self);
end;

class function TDoubleHelper.Size: Integer;
begin
  Result := SizeOf(Double);
end;

class function TDoubleHelper.ToString(const Value: Double): string;
begin
  Result := FloatToStr(Value);
end;

class function TDoubleHelper.Parse(const S: string): Double;
begin
  Result := StrToFloat(S);
end;

class function TDoubleHelper.TryParse(const S: string; out Value: Double): Boolean;
var
  Parsed: Double;
begin
  Result := TryStrToFloat(S, Parsed);
  Value := Parsed;
end;

class function TDoubleHelper.IsNan(const Value: Double): Boolean;
begin
  Result := Value <> Value;
end;

class function TDoubleHelper.IsInfinity(const Value: Double): Boolean;
begin
  Result := (Value = PositiveInfinity) or (Value = NegativeInfinity);
end;

class function TDoubleHelper.IsNegativeInfinity(const Value: Double): Boolean;
begin
  Result := Value = NegativeInfinity;
end;

class function TDoubleHelper.IsPositiveInfinity(const Value: Double): Boolean;
begin
  Result := Value = PositiveInfinity;
end;

{ TExtendedHelper }

function TExtendedHelper.ToString: string;
begin
  Result := FloatToStr(Self);
end;

function TExtendedHelper.ToString(const AFormatSettings: TFormatSettings): string;
begin
  Result := FloatToStr(Self, AFormatSettings);
end;

function TExtendedHelper.ToString(const Format: TFloatFormat; const Precision, Digits: Integer): string;
begin
  Result := FloatToStrF(Self, Format, Precision, Digits);
end;

function TExtendedHelper.IsNan: Boolean;
begin
  Result := IsNan(Self);
end;

function TExtendedHelper.IsInfinity: Boolean;
begin
  Result := IsInfinity(Self);
end;

function TExtendedHelper.IsNegativeInfinity: Boolean;
begin
  Result := IsNegativeInfinity(Self);
end;

function TExtendedHelper.IsPositiveInfinity: Boolean;
begin
  Result := IsPositiveInfinity(Self);
end;

class function TExtendedHelper.Size: Integer;
begin
  Result := SizeOf(Extended);
end;

class function TExtendedHelper.ToString(const Value: Extended): string;
begin
  Result := FloatToStr(Value);
end;

class function TExtendedHelper.Parse(const S: string): Extended;
begin
  Result := StrToFloat(S);
end;

class function TExtendedHelper.TryParse(const S: string; out Value: Extended): Boolean;
var
  Parsed: Double;
begin
  Result := TryStrToFloat(S, Parsed);
  Value := Parsed;
end;

class function TExtendedHelper.IsNan(const Value: Extended): Boolean;
begin
  Result := Value <> Value;
end;

class function TExtendedHelper.IsInfinity(const Value: Extended): Boolean;
begin
  Result := (Value = PositiveInfinity) or (Value = NegativeInfinity);
end;

class function TExtendedHelper.IsNegativeInfinity(const Value: Extended): Boolean;
begin
  Result := Value = NegativeInfinity;
end;

class function TExtendedHelper.IsPositiveInfinity(const Value: Extended): Boolean;
begin
  Result := Value = PositiveInfinity;
end;

{ TBooleanHelper }

function TBooleanHelper.ToInteger: Integer;
begin
  Result := Ord(Self);
end;

function TBooleanHelper.ToString(UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Self, UseBoolStrs = TUseBoolStrs.True);
end;

class function TBooleanHelper.Size: Integer;
begin
  Result := SizeOf(Boolean);
end;

class function TBooleanHelper.ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Value, UseBoolStrs = TUseBoolStrs.True);
end;

class function TBooleanHelper.Parse(const S: string): Boolean;
begin
  Result := StrToBool(S);
end;

class function TBooleanHelper.TryToParse(const S: string; out Value: Boolean): Boolean;
begin
  Result := TryStrToBool(S, Value);
end;

{ TByteBoolHelper }

function TByteBoolHelper.ToInteger: Integer;
begin
  if Self then Result := 1 else Result := 0;
end;

function TByteBoolHelper.ToString(UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Boolean(Self), UseBoolStrs = TUseBoolStrs.True);
end;

class function TByteBoolHelper.Size: Integer;
begin
  Result := SizeOf(ByteBool);
end;

class function TByteBoolHelper.ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Value, UseBoolStrs = TUseBoolStrs.True);
end;

class function TByteBoolHelper.Parse(const S: string): Boolean;
begin
  Result := StrToBool(S);
end;

class function TByteBoolHelper.TryToParse(const S: string; out Value: Boolean): Boolean;
begin
  Result := TryStrToBool(S, Value);
end;

{ TWordBoolHelper }

function TWordBoolHelper.ToInteger: Integer;
begin
  if Self then Result := 1 else Result := 0;
end;

function TWordBoolHelper.ToString(UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Boolean(Self), UseBoolStrs = TUseBoolStrs.True);
end;

class function TWordBoolHelper.Size: Integer;
begin
  Result := SizeOf(WordBool);
end;

class function TWordBoolHelper.ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Value, UseBoolStrs = TUseBoolStrs.True);
end;

class function TWordBoolHelper.Parse(const S: string): Boolean;
begin
  Result := StrToBool(S);
end;

class function TWordBoolHelper.TryToParse(const S: string; out Value: Boolean): Boolean;
begin
  Result := TryStrToBool(S, Value);
end;

{ TLongBoolHelper }

function TLongBoolHelper.ToInteger: Integer;
begin
  if Self then Result := 1 else Result := 0;
end;

function TLongBoolHelper.ToString(UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Boolean(Self), UseBoolStrs = TUseBoolStrs.True);
end;

class function TLongBoolHelper.Size: Integer;
begin
  Result := SizeOf(LongBool);
end;

class function TLongBoolHelper.ToString(const Value: Boolean; UseBoolStrs: TUseBoolStrs): string;
begin
  Result := BoolToStr(Value, UseBoolStrs = TUseBoolStrs.True);
end;

class function TLongBoolHelper.Parse(const S: string): Boolean;
begin
  Result := StrToBool(S);
end;

class function TLongBoolHelper.TryToParse(const S: string; out Value: Boolean): Boolean;
begin
  Result := TryStrToBool(S, Value);
end;

{ TGUIDHelper }

class function TGUIDHelper.Create(const S: string): TGUID;
begin
  Result := StringToGUID(S);
end;

class function TGUIDHelper.Create(const B: TBytes; DataIndex: Integer): TGUID;
var
  I: Integer;
begin
  if Length(B) - DataIndex < 16 then
    raise EArgumentException.Create('Byte array for GUID must be exactly 16 bytes long');
  Result.D1 := Cardinal(B[DataIndex]) or Cardinal(B[DataIndex + 1]) shl 8 or Cardinal(B[DataIndex + 2]) shl 16 or Cardinal(B[DataIndex + 3]) shl 24;
  Result.D2 := Word(B[DataIndex + 4] or B[DataIndex + 5] shl 8);
  Result.D3 := Word(B[DataIndex + 6] or B[DataIndex + 7] shl 8);
  for I := 0 to 7 do
    Result.D4[I] := B[DataIndex + 8 + I];
end;

class function TGUIDHelper.Create(A: Cardinal; B, C: Word; D, E, F, G, H, I, J, K: Byte): TGUID;
begin
  Result.D1 := A;
  Result.D2 := B;
  Result.D3 := C;
  Result.D4[0] := D;
  Result.D4[1] := E;
  Result.D4[2] := F;
  Result.D4[3] := G;
  Result.D4[4] := H;
  Result.D4[5] := I;
  Result.D4[6] := J;
  Result.D4[7] := K;
end;

class function TGUIDHelper.NewGuid: TGUID;
var
  Error: HResult;
begin
  Error := CreateGUID(Result);
  if Error <> 0 then
    raise EOSError.Create(SysErrorMessage(Cardinal(Error)));
end;

class function TGUIDHelper.Empty: TGUID;
var
  I: Integer;
begin
  Result.D1 := 0;
  Result.D2 := 0;
  Result.D3 := 0;
  for I := 0 to 7 do
    Result.D4[I] := 0;
end;

function TGUIDHelper.ToByteArray: TBytes;
var
  I: Integer;
begin
  SetLength(Result, 16);
  for I := 0 to 3 do
    Result[I] := Byte(Self.D1 shr (8 * I));
  Result[4] := Byte(Self.D2);
  Result[5] := Byte(Self.D2 shr 8);
  Result[6] := Byte(Self.D3);
  Result[7] := Byte(Self.D3 shr 8);
  for I := 0 to 7 do
    Result[8 + I] := Self.D4[I];
end;

function TGUIDHelper.ToString: string;
begin
  Result := GUIDToString(Self);
end;

procedure WriteUnhandled(E: TObject; Address: Pointer; const Msg: string); forward;

function _UnhandledException(E: TObject): Integer;
var
  Msg: string;
  Address: Pointer;
begin
  { Where it was raised, then nothing raised is handled after it: a library's thread goes on. }
  Address := nil;
  if ExceptObject = E then
    Address := ExceptAddr;
  _Unhandled;
  Msg := '';
  if E is Exception then
    Msg := Exception(E).Message;
  { A period after the message, where it does not end in one, as Delphi's. }
  if (Msg <> '') and (Msg[Length(Msg)] > '.') then
    Msg := Msg + '.';
  WriteUnhandled(E, Address, Msg);
  Result := 1;
end;

{ Windows' calls (kernel32.dll) of the encodings, the files and the comparisons, with their constants. }

const
  GENERIC_READ = $80000000;
  GENERIC_WRITE = $40000000;
  FILE_SHARE_READ = 1;
  FILE_SHARE_WRITE = 2;
  CREATE_NEW = 1;
  CREATE_ALWAYS = 2;
  OPEN_EXISTING = 3;
  FILE_ATTRIBUTE_DIRECTORY = $10;
  FILE_ATTRIBUTE_NORMAL = $80;
  INVALID_FILE_ATTRIBUTES = $FFFFFFFF;
  LOCALE_INVARIANT = $007F;
  NORM_IGNORECASE = 1;
  NORM_IGNORENONSPACE = 2;
  NORM_IGNORESYMBOLS = 4;
  SORT_DIGITSASNUMBERS = 8;
  LINGUISTIC_IGNORECASE = $10;
  LINGUISTIC_IGNOREDIACRITIC = $20;
  SORT_STRINGSORT = $1000;
  NORM_IGNOREKANATYPE = $10000;
  NORM_IGNOREWIDTH = $20000;
  NORM_LINGUISTIC_CASING = $8000000;
  LCMAP_LOWERCASE = $100;
  LCMAP_UPPERCASE = $200;
  FORMAT_MESSAGE_IGNORE_INSERTS = $200;
  FORMAT_MESSAGE_FROM_SYSTEM = $1000;
  FORMAT_MESSAGE_ARGUMENT_ARRAY = $2000;
  CT_CTYPE1 = 1;
  C1_DIGIT = $0004;
  C1_ALPHA = $0100;
  CP_UTF8 = 65001;
  CP_ASCII = 20127;
  MB_ERR_INVALID_CHARS = 8;
  InvalidHandle = THandle(-1);

type
  { A code page's information (GetCPInfo): the most bytes of a character. }
  TCodePageInfo = record
    MaxCharSize: Cardinal;
    DefaultChar: array[0..1] of Byte;
    LeadByte: array[0..11] of Byte;
  end;

{$IFDEF POSIX}
type
  TPosixTimespec = record
    Sec: Int64;
    Nsec: Int64;
  end;
  TPosixTm = record
    Sec, Min, Hour, MDay, Mon, Year, WDay, YDay, IsDst: Integer;
    Pad: Integer;
    GmtOff: Int64;
    Zone: PAnsiChar;
  end;
  TPosixStat = array[0..143] of Byte;
  TPosixDlInfo = record
    FileName: PAnsiChar;
    BaseAddress: Pointer;
    SymbolName: PAnsiChar;
    SymbolAddress: Pointer;
  end;

{$IFDEF LINUX}
const
  PosixOCreat = $0040;
  PosixOTrunc = $0200;
  PosixOExcl = $0080;
function PosixErrnoPtr: PInteger; cdecl; external 'libc.so.6' name '__errno_location';
{$ELSE}
const
  PosixOCreat = $0200;
  PosixOTrunc = $0400;
  PosixOExcl = $0800;
function PosixErrnoPtr: PInteger; cdecl; external 'libSystem.B.dylib' name '__error';
{$ENDIF}
function PosixOpen(Path: PAnsiChar; Flags: Integer; Mode: Cardinal): Integer; cdecl; external 'libSystem.B.dylib' name 'open';
function PosixRead(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem.B.dylib' name 'read';
function PosixWrite(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem.B.dylib' name 'write';
function PosixLseek(Fd: Integer; Offset: Int64; Whence: Integer): Int64; cdecl; external 'libSystem.B.dylib' name 'lseek';
function PosixClose(Fd: Integer): Integer; cdecl; external 'libSystem.B.dylib' name 'close';
{$IFDEF MACOS}
{$IFDEF CPUX64}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'stat$INODE64';
function PosixReaddir(Dir: Pointer): Pointer; cdecl; external 'libSystem.B.dylib' name 'readdir$INODE64';
{$ELSE}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'stat';
function PosixReaddir(Dir: Pointer): Pointer; cdecl; external 'libSystem.B.dylib' name 'readdir';
{$ENDIF}
{$ELSE}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libc.so.6' name 'stat';
function PosixReaddir(Dir: Pointer): Pointer; cdecl; external 'libc.so.6' name 'readdir';
{$ENDIF}
function PosixUnlink(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'unlink';
function PosixRename(OldPath, NewPath: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'rename';
function PosixMkdir(Path: PAnsiChar; Mode: Cardinal): Integer; cdecl; external 'libSystem.B.dylib' name 'mkdir';
function PosixRmdir(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'rmdir';
function PosixGetcwd(Buf: PAnsiChar; Size: NativeUInt): PAnsiChar; cdecl; external 'libSystem.B.dylib' name 'getcwd';
function PosixChdir(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'chdir';
function PosixRealpath(Path, Resolved: PAnsiChar): PAnsiChar; cdecl; external 'libSystem.B.dylib' name 'realpath';
function PosixOpendir(Path: PAnsiChar): Pointer; cdecl; external 'libSystem.B.dylib' name 'opendir';
function PosixClosedir(Dir: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'closedir';
function PosixGetenv(Name: PAnsiChar): PAnsiChar; cdecl; external 'libSystem.B.dylib' name 'getenv';
function PosixNanosleep(Req, Rem: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'nanosleep';
function PosixClockGettime(ClockId: Integer; Tp: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'clock_gettime';
function PosixLocaltimeR(TimeP: PInt64; ResultTm: Pointer): Pointer; cdecl; external 'libSystem.B.dylib' name 'localtime_r';
function PosixDlopen(Path: PAnsiChar; Mode: Integer): Pointer; cdecl; external 'libSystem.B.dylib' name 'dlopen';
function PosixDlsym(Handle: Pointer; Name: PAnsiChar): Pointer; cdecl; external 'libSystem.B.dylib' name 'dlsym';
function PosixDladdr(Addr: Pointer; Info: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'dladdr';
{$IFDEF LINUX}
function PosixStrerrorR(ErrNum: Integer; Buf: PAnsiChar; BufLen: NativeUInt): Integer; cdecl; external 'libc.so.6' name '__xpg_strerror_r';
function PosixSchedYield: Integer; cdecl; external 'libc.so.6' name 'sched_yield';
procedure PosixUnfairLockLock(Lock: PCardinal);
begin
  while AtomicCmpExchange(Lock^, 1, 0) <> 0 do
    PosixSchedYield;
end;

procedure PosixUnfairLockUnlock(Lock: PCardinal);
begin
  AtomicExchange(Lock^, 0);
end;
{$ELSE}
function PosixStrerrorR(ErrNum: Integer; Buf: PAnsiChar; BufLen: NativeUInt): Integer; cdecl; external 'libSystem.B.dylib' name 'strerror_r';
procedure PosixUnfairLockLock(Lock: PCardinal); cdecl; external 'libSystem.B.dylib' name 'os_unfair_lock_lock';
procedure PosixUnfairLockUnlock(Lock: PCardinal); cdecl; external 'libSystem.B.dylib' name 'os_unfair_lock_unlock';
{$ENDIF}
function PosixPthreadSelf: Pointer; cdecl; external 'libSystem.B.dylib' name 'pthread_self';

function GetLastError: Cardinal;
begin
  Result := Cardinal(PosixErrnoPtr^);
end;

function GetCurrentThreadId: Cardinal;
begin
  Result := Cardinal(NativeUInt(PosixPthreadSelf) and $FFFFFFFF);
end;

function UTF8ToUnicodeString(P: PAnsiChar): string;
begin
  if P = nil then
    Result := ''
  else
    Result := UTF8ToString(RawByteString(P));
end;

function PosixUtf8FromWide(P: PChar): RawByteString;
begin
  if P = nil then
    Result := ''
  else
    Result := UTF8Encode(string(P));
end;

function PosixCopyWide(const S: string; Buffer: PChar; Capacity: Cardinal): Cardinal;
var
  Count, I: Cardinal;
begin
  Count := Cardinal(Length(S));
  if (Buffer = nil) or (Capacity = 0) then
    Exit(Count + 1);
  if Count >= Capacity then
    Count := Capacity - 1;
  for I := 0 to Count - 1 do
    Buffer[I] := S[Integer(I) + 1];
  Buffer[Count] := #0;
  Result := Count;
end;

function CreateFileW(FileName: PChar; Access, Share: Cardinal; Security: Pointer; Disposition, Flags: Cardinal; Template: THandle): THandle;
var
  Utf8: RawByteString;
  OpenFlags, Fd: Integer;
begin
  Utf8 := PosixUtf8FromWide(FileName);
  if ((Access and GENERIC_READ) <> 0) and ((Access and GENERIC_WRITE) <> 0) then
    OpenFlags := 2
  else if (Access and GENERIC_WRITE) <> 0 then
    OpenFlags := 1
  else
    OpenFlags := 0;
  if Disposition = CREATE_NEW then
    OpenFlags := OpenFlags or PosixOCreat or PosixOExcl
  else if Disposition = CREATE_ALWAYS then
    OpenFlags := OpenFlags or PosixOCreat or PosixOTrunc;
  Fd := PosixOpen(PAnsiChar(Utf8), OpenFlags, $1B6);
  if Fd < 0 then
    Result := InvalidHandle
  else
    Result := THandle(Fd);
end;

function ReadFile(Handle: THandle; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool;
var
  N: NativeInt;
begin
  N := PosixRead(Integer(Handle), Buffer, Count);
  if N < 0 then
  begin
    if Done <> nil then Done^ := 0;
    Result := False;
  end
  else
  begin
    if Done <> nil then Done^ := Cardinal(N);
    Result := True;
  end;
end;

function WriteFile(Handle: THandle; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool;
var
  N: NativeInt;
begin
  N := PosixWrite(Integer(Handle), Buffer, Count);
  if N < 0 then
  begin
    if Done <> nil then Done^ := 0;
    Result := False;
  end
  else
  begin
    if Done <> nil then Done^ := Cardinal(N);
    Result := True;
  end;
end;

function SetFilePointerEx(Handle: THandle; Distance: Int64; NewPosition: PInt64; Method: Cardinal): LongBool;
var
  Pos: Int64;
begin
  Pos := PosixLseek(Integer(Handle), Distance, Integer(Method));
  if Pos < 0 then
    Result := False
  else
  begin
    if NewPosition <> nil then NewPosition^ := Pos;
    Result := True;
  end;
end;

function CloseHandle(Handle: THandle): LongBool;
begin
  Result := PosixClose(Integer(Handle)) = 0;
end;

function PosixStatMode(const St: TPosixStat): Cardinal;
begin
{$IFDEF LINUX}
  {$IFDEF CPUARM64}
  Result := PCardinal(@St[16])^;
  {$ELSE}
  Result := PCardinal(@St[24])^;
  {$ENDIF}
{$ELSE}
  Result := Cardinal(PWord(@St[4])^);
{$ENDIF}
end;

function GetFileAttributesW(FileName: PChar): Cardinal;
var
  Utf8: RawByteString;
  St: TPosixStat;
  Mode: Cardinal;
begin
  Utf8 := PosixUtf8FromWide(FileName);
  if PosixStat(PAnsiChar(Utf8), @St[0]) <> 0 then
    Exit(INVALID_FILE_ATTRIBUTES);
  Mode := PosixStatMode(St);
  Result := 0;
  if (Mode and $F000) = $4000 then
    Result := Result or FILE_ATTRIBUTE_DIRECTORY;
  if (Mode and $80) = 0 then
    Result := Result or faReadOnly;
  if Result = 0 then
    Result := FILE_ATTRIBUTE_NORMAL;
end;

function DeleteFileW(FileName: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := PosixUtf8FromWide(FileName);
  Result := PosixUnlink(PAnsiChar(Utf8)) = 0;
end;

function MoveFileW(OldName, NewName: PChar): LongBool;
var
  OldUtf8, NewUtf8: RawByteString;
begin
  OldUtf8 := PosixUtf8FromWide(OldName);
  NewUtf8 := PosixUtf8FromWide(NewName);
  Result := PosixRename(PAnsiChar(OldUtf8), PAnsiChar(NewUtf8)) = 0;
end;

function CreateDirectoryW(Name: PChar; Security: Pointer): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := PosixUtf8FromWide(Name);
  Result := PosixMkdir(PAnsiChar(Utf8), $1FF) = 0;
end;

function RemoveDirectoryW(Name: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := PosixUtf8FromWide(Name);
  Result := PosixRmdir(PAnsiChar(Utf8)) = 0;
end;

function GetCurrentDirectoryW(Count: Cardinal; Buffer: PChar): Cardinal;
var
  Raw: array[0..4095] of AnsiChar;
  S: string;
begin
  if PosixGetcwd(@Raw[0], SizeOf(Raw)) = nil then
    Exit(0);
  S := UTF8ToUnicodeString(@Raw[0]);
  Result := PosixCopyWide(S, Buffer, Count);
end;

function SetCurrentDirectoryW(Name: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := PosixUtf8FromWide(Name);
  Result := PosixChdir(PAnsiChar(Utf8)) = 0;
end;

function GetFullPathNameW(FileName: PChar; Count: Cardinal; Buffer: PChar; FilePart: Pointer): Cardinal;
var
  Utf8: RawByteString;
  Resolved: array[0..4095] of AnsiChar;
  Cwd: array[0..4095] of AnsiChar;
  S: string;
begin
  Utf8 := PosixUtf8FromWide(FileName);
  if PosixRealpath(PAnsiChar(Utf8), @Resolved[0]) <> nil then
    S := UTF8ToUnicodeString(@Resolved[0])
  else
  begin
    S := string(FileName);
    if (Length(S) = 0) or (S[1] <> '/') then
      if PosixGetcwd(@Cwd[0], SizeOf(Cwd)) <> nil then
        S := UTF8ToUnicodeString(@Cwd[0]) + '/' + S;
  end;
  Result := PosixCopyWide(S, Buffer, Count);
end;

function FormatMessageW(Flags: Cardinal; Source: Pointer; MessageId, LanguageId: Cardinal; Buffer: PChar; Size: Cardinal;
  Arguments: Pointer): Cardinal;
var
  Raw: array[0..511] of AnsiChar;
  S: string;
begin
  Raw[0] := #0;
  if PosixStrerrorR(Integer(MessageId), @Raw[0], SizeOf(Raw)) = 0 then
    S := UTF8ToUnicodeString(@Raw[0])
  else
    S := 'OS error ' + IntToStr(Integer(MessageId));
  Result := PosixCopyWide(S, Buffer, Size);
end;

function CompareStringW(Locale, Flags: Cardinal; S1: PChar; Count1: Integer; S2: PChar; Count2: Integer): Integer;
var
  L1, L2, MinL, I: Integer;
  C1, C2: Char;
  IgnoreCase: Boolean;
begin
  if Count1 < 0 then L1 := Length(string(S1)) else L1 := Count1;
  if Count2 < 0 then L2 := Length(string(S2)) else L2 := Count2;
  IgnoreCase := (Flags and (NORM_IGNORECASE or LINGUISTIC_IGNORECASE)) <> 0;
  if L1 < L2 then MinL := L1 else MinL := L2;
  for I := 0 to MinL - 1 do
  begin
    C1 := S1[I];
    C2 := S2[I];
    if IgnoreCase then
    begin
      if (C1 >= 'A') and (C1 <= 'Z') then C1 := Chr(Ord(C1) + 32);
      if (C2 >= 'A') and (C2 <= 'Z') then C2 := Chr(Ord(C2) + 32);
    end;
    if C1 < C2 then Exit(1);
    if C1 > C2 then Exit(3);
  end;
  if L1 < L2 then Result := 1
  else if L1 > L2 then Result := 3
  else Result := 2;
end;

function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
var
  I: Integer;
  C: Char;
begin
  if SourceCount < 0 then
  begin
    SourceCount := 0;
    while Source[SourceCount] <> #0 do
      Inc(SourceCount);
  end;
  if (Dest = nil) or (DestCount = 0) then
    Exit(SourceCount);
  if DestCount < SourceCount then
    SourceCount := DestCount;
  for I := 0 to SourceCount - 1 do
  begin
    C := Source[I];
    if ((Flags and LCMAP_UPPERCASE) <> 0) and (C >= 'a') and (C <= 'z') then
      C := Chr(Ord(C) - 32)
    else if ((Flags and LCMAP_LOWERCASE) <> 0) and (C >= 'A') and (C <= 'Z') then
      C := Chr(Ord(C) + 32);
    Dest[I] := C;
  end;
  Result := SourceCount;
end;

function GetStringTypeW(InfoType: Cardinal; Source: PChar; Count: Integer; CharTypes: PWord): LongBool;
var
  I: Integer;
  C: Char;
  T: Word;
begin
  for I := 0 to Count - 1 do
  begin
    C := Source[I];
    T := 0;
    if (C >= '0') and (C <= '9') then
      T := C1_DIGIT
    else if ((C >= 'A') and (C <= 'Z')) or ((C >= 'a') and (C <= 'z')) then
      T := C1_ALPHA;
    PWord(NativeUInt(CharTypes) + NativeUInt(I) * SizeOf(Word))^ := T;
  end;
  Result := True;
end;

function MultiByteToWideChar(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer): Integer;
var
  P: PByte;
  OutP: PChar;
  I, OutLen, Need: Integer;
  B, B1, B2, B3: Byte;
  Cp: Cardinal;
begin
  if SourceCount < 0 then
  begin
    P := PByte(Source);
    SourceCount := 0;
    while PByte(NativeUInt(P) + NativeUInt(SourceCount))^ <> 0 do
      Inc(SourceCount);
    Inc(SourceCount);
  end;
  P := PByte(Source);
  OutP := PChar(Dest);
  I := 0;
  OutLen := 0;
  while I < SourceCount do
  begin
    B := PByte(NativeUInt(P) + NativeUInt(I))^;
    if B < $80 then
    begin
      Cp := B;
      Inc(I);
    end
    else if CodePage = CP_ASCII then
    begin
      if (Flags and MB_ERR_INVALID_CHARS) <> 0 then
        Exit(0);
      Cp := Ord('?');
      Inc(I);
    end
    else if ((B and $E0) = $C0) and (I + 1 < SourceCount) then
    begin
      B1 := PByte(NativeUInt(P) + NativeUInt(I + 1))^;
      if (B1 and $C0) <> $80 then
      begin
        if (Flags and MB_ERR_INVALID_CHARS) <> 0 then Exit(0);
        Cp := $FFFD;
        Inc(I);
      end
      else
      begin
        Cp := (Cardinal(B and $1F) shl 6) or Cardinal(B1 and $3F);
        Inc(I, 2);
      end;
    end
    else if ((B and $F0) = $E0) and (I + 2 < SourceCount) then
    begin
      B1 := PByte(NativeUInt(P) + NativeUInt(I + 1))^;
      B2 := PByte(NativeUInt(P) + NativeUInt(I + 2))^;
      if ((B1 and $C0) <> $80) or ((B2 and $C0) <> $80) then
      begin
        if (Flags and MB_ERR_INVALID_CHARS) <> 0 then Exit(0);
        Cp := $FFFD;
        Inc(I);
      end
      else
      begin
        Cp := (Cardinal(B and $0F) shl 12) or (Cardinal(B1 and $3F) shl 6) or Cardinal(B2 and $3F);
        Inc(I, 3);
      end;
    end
    else if ((B and $F8) = $F0) and (I + 3 < SourceCount) then
    begin
      B1 := PByte(NativeUInt(P) + NativeUInt(I + 1))^;
      B2 := PByte(NativeUInt(P) + NativeUInt(I + 2))^;
      B3 := PByte(NativeUInt(P) + NativeUInt(I + 3))^;
      if ((B1 and $C0) <> $80) or ((B2 and $C0) <> $80) or ((B3 and $C0) <> $80) then
      begin
        if (Flags and MB_ERR_INVALID_CHARS) <> 0 then Exit(0);
        Cp := $FFFD;
        Inc(I);
      end
      else
      begin
        Cp := (Cardinal(B and $07) shl 18) or (Cardinal(B1 and $3F) shl 12) or (Cardinal(B2 and $3F) shl 6) or Cardinal(B3 and $3F);
        Inc(I, 4);
      end;
    end
    else
    begin
      if (Flags and MB_ERR_INVALID_CHARS) <> 0 then Exit(0);
      Cp := $FFFD;
      Inc(I);
    end;
    if Cp <= $FFFF then
      Need := 1
    else
      Need := 2;
    if (OutP <> nil) and (DestCount > 0) then
    begin
      if OutLen + Need > DestCount then
        Exit(0);
      if Need = 1 then
        OutP[OutLen] := Char(Cp)
      else
      begin
        Dec(Cp, $10000);
        OutP[OutLen] := Char($D800 + (Cp shr 10));
        OutP[OutLen + 1] := Char($DC00 + (Cp and $3FF));
      end;
    end;
    Inc(OutLen, Need);
  end;
  Result := OutLen;
end;

function WideCharToMultiByte(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer;
  DefaultChar, UsedDefaultChar: Pointer): Integer;
var
  InP: PChar;
  OutP: PByte;
  I, OutLen: Integer;
  C, C2: Word;
  Cp: Cardinal;
begin
  if SourceCount < 0 then
  begin
    InP := PChar(Source);
    SourceCount := 0;
    while InP[SourceCount] <> #0 do
      Inc(SourceCount);
    Inc(SourceCount);
  end;
  InP := PChar(Source);
  OutP := PByte(Dest);
  I := 0;
  OutLen := 0;
  while I < SourceCount do
  begin
    C := Ord(InP[I]);
    Inc(I);
    if CodePage = CP_ASCII then
    begin
      if C > $7F then
        Cp := Ord('?')
      else
        Cp := C;
      if (OutP <> nil) and (DestCount > 0) then
      begin
        if OutLen >= DestCount then Exit(0);
        PByte(NativeUInt(OutP) + NativeUInt(OutLen))^ := Byte(Cp);
      end;
      Inc(OutLen);
    end
    else
    begin
      if (C >= $D800) and (C <= $DBFF) and (I < SourceCount) then
      begin
        C2 := Ord(InP[I]);
        if (C2 >= $DC00) and (C2 <= $DFFF) then
        begin
          Cp := $10000 + (Cardinal(C - $D800) shl 10) + Cardinal(C2 - $DC00);
          Inc(I);
        end
        else
          Cp := $FFFD;
      end
      else
        Cp := C;
      if Cp < $80 then
      begin
        if (OutP <> nil) and (DestCount > 0) then
        begin
          if OutLen >= DestCount then Exit(0);
          PByte(NativeUInt(OutP) + NativeUInt(OutLen))^ := Byte(Cp);
        end;
        Inc(OutLen);
      end
      else if Cp < $800 then
      begin
        if (OutP <> nil) and (DestCount > 0) then
        begin
          if OutLen + 2 > DestCount then Exit(0);
          PByte(NativeUInt(OutP) + NativeUInt(OutLen))^ := Byte($C0 or (Cp shr 6));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 1))^ := Byte($80 or (Cp and $3F));
        end;
        Inc(OutLen, 2);
      end
      else if Cp < $10000 then
      begin
        if (OutP <> nil) and (DestCount > 0) then
        begin
          if OutLen + 3 > DestCount then Exit(0);
          PByte(NativeUInt(OutP) + NativeUInt(OutLen))^ := Byte($E0 or (Cp shr 12));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 1))^ := Byte($80 or ((Cp shr 6) and $3F));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 2))^ := Byte($80 or (Cp and $3F));
        end;
        Inc(OutLen, 3);
      end
      else
      begin
        if (OutP <> nil) and (DestCount > 0) then
        begin
          if OutLen + 4 > DestCount then Exit(0);
          PByte(NativeUInt(OutP) + NativeUInt(OutLen))^ := Byte($F0 or (Cp shr 18));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 1))^ := Byte($80 or ((Cp shr 12) and $3F));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 2))^ := Byte($80 or ((Cp shr 6) and $3F));
          PByte(NativeUInt(OutP) + NativeUInt(OutLen + 3))^ := Byte($80 or (Cp and $3F));
        end;
        Inc(OutLen, 4);
      end;
    end;
  end;
  Result := OutLen;
end;

type
  PCodePageInfo = ^TCodePageInfo;

function GetCPInfo(CodePage: Cardinal; Info: Pointer): LongBool;
var
  P: PCodePageInfo;
begin
  P := Info;
  FillChar(P^, SizeOf(TCodePageInfo), 0);
  if CodePage = CP_UTF8 then
    P^.MaxCharSize := 4
  else
    P^.MaxCharSize := 1;
  P^.DefaultChar[0] := Ord('?');
  Result := True;
end;

function GetACP: Cardinal;
begin
  Result := CP_UTF8;
end;
{$ELSE}
function CreateFileW(FileName: PChar; Access, Share: Cardinal; Security: Pointer; Disposition, Flags: Cardinal; Template: THandle): THandle;
  stdcall; external 'kernel32.dll' name 'CreateFileW';
function ReadFile(Handle: THandle; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool;
  stdcall; external 'kernel32.dll' name 'ReadFile';
function WriteFile(Handle: THandle; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool;
  stdcall; external 'kernel32.dll' name 'WriteFile';
function SetFilePointerEx(Handle: THandle; Distance: Int64; NewPosition: PInt64; Method: Cardinal): LongBool;
  stdcall; external 'kernel32.dll' name 'SetFilePointerEx';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'CloseHandle';
function GetFileAttributesW(FileName: PChar): Cardinal; stdcall; external 'kernel32.dll' name 'GetFileAttributesW';
function DeleteFileW(FileName: PChar): LongBool; stdcall; external 'kernel32.dll' name 'DeleteFileW';
function MoveFileW(OldName, NewName: PChar): LongBool; stdcall; external 'kernel32.dll' name 'MoveFileW';
function CreateDirectoryW(Name: PChar; Security: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'CreateDirectoryW';
function RemoveDirectoryW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'RemoveDirectoryW';
function GetCurrentDirectoryW(Count: Cardinal; Buffer: PChar): Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentDirectoryW';
function SetCurrentDirectoryW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'SetCurrentDirectoryW';
function GetFullPathNameW(FileName: PChar; Count: Cardinal; Buffer: PChar; FilePart: Pointer): Cardinal;
  stdcall; external 'kernel32.dll' name 'GetFullPathNameW';
function FormatMessageW(Flags: Cardinal; Source: Pointer; MessageId, LanguageId: Cardinal; Buffer: PChar; Size: Cardinal;
  Arguments: Pointer): Cardinal; stdcall; external 'kernel32.dll' name 'FormatMessageW';
function CompareStringW(Locale, Flags: Cardinal; S1: PChar; Count1: Integer; S2: PChar; Count2: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'CompareStringW';
function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'LCMapStringW';
function GetStringTypeW(InfoType: Cardinal; Source: PChar; Count: Integer; CharTypes: PWord): LongBool;
  stdcall; external 'kernel32.dll' name 'GetStringTypeW';
function MultiByteToWideChar(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'MultiByteToWideChar';
function WideCharToMultiByte(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer;
  DefaultChar, UsedDefaultChar: Pointer): Integer; stdcall; external 'kernel32.dll' name 'WideCharToMultiByte';
function GetCPInfo(CodePage: Cardinal; Info: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'GetCPInfo';
function GetACP: Cardinal; stdcall; external 'kernel32.dll' name 'GetACP';
{$ENDIF}

var
  { The standard encodings, each made when first asked for and kept until the unit's finalization section frees them:
    ANSI, ASCII, UTF-8, UTF-16 and UTF-16 big-endian. }
  StandardEncodings: array[0..4] of TEncoding;

{ The standard encodings made, freed at the end (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped
  Places"). }
procedure FreeStandardEncodings;
var
  I: Integer;
begin
  for I := 0 to High(StandardEncodings) do
  begin
    StandardEncodings[I].Free;
    StandardEncodings[I] := nil;
  end;
end;

function StandardEncoding(Index: Integer): TEncoding;
begin
  if StandardEncodings[Index] = nil then
    case Index of
      0: StandardEncodings[0] := TMBCSEncoding.Create(Integer(GetACP));
      1: StandardEncodings[1] := TMBCSEncoding.Create(CP_ASCII);
      2: StandardEncodings[2] := TUTF8Encoding.Create;
      3: StandardEncodings[3] := TUnicodeEncoding.Create;
    else
      StandardEncodings[4] := TBigEndianUnicodeEncoding.Create;
    end;
  Result := StandardEncodings[Index];
end;

{ Whether Buffer begins with Preamble, which has bytes. }
function BeginsWith(const Buffer, Preamble: TBytes): Boolean;
var
  I: Integer;
begin
  Result := (Length(Preamble) > 0) and (Length(Buffer) >= Length(Preamble));
  if Result then
    for I := 0 to High(Preamble) do
      if Buffer[I] <> Preamble[I] then
        Exit(False);
end;

{ TEncoding }

class function TEncoding.GetANSI: TEncoding;
begin
  Result := StandardEncoding(0);
end;

class function TEncoding.GetASCII: TEncoding;
begin
  Result := StandardEncoding(1);
end;

class function TEncoding.GetUTF8: TEncoding;
begin
  Result := StandardEncoding(2);
end;

class function TEncoding.GetUnicode: TEncoding;
begin
  Result := StandardEncoding(3);
end;

class function TEncoding.GetBigEndianUnicode: TEncoding;
begin
  Result := StandardEncoding(4);
end;

{ Windows' ANSI code page's, as Delphi's on Windows. }
class function TEncoding.GetDefault: TEncoding;
begin
  Result := StandardEncoding(0);
end;

{ An open array's bytes as a TBytes, for Convert. }
function CopiedBytes(const Bytes: array of Byte): TBytes;
begin
  SetLength(Result, Length(Bytes));
  if Length(Bytes) > 0 then
    Move(Bytes[0], Result[0], Length(Bytes));
end;

class function TEncoding.Convert(const Source, Destination: TEncoding; const Bytes: array of Byte): TBytes;
begin
  Result := Destination.GetBytes(Source.GetString(CopiedBytes(Bytes)));
end;

class function TEncoding.Convert(const Source, Destination: TEncoding; const Bytes: TBytes): TBytes;
begin
  Result := Destination.GetBytes(Source.GetString(Bytes));
end;

class function TEncoding.Convert(const Source, Destination: TEncoding; const Bytes: array of Byte; StartIndex, Count: Integer): TBytes;
begin
  Result := Destination.GetBytes(Source.GetString(CopiedBytes(Bytes), StartIndex, Count));
end;

class function TEncoding.Convert(const Source, Destination: TEncoding; const Bytes: TBytes; StartIndex, Count: Integer): TBytes;
begin
  Result := Destination.GetBytes(Source.GetString(Bytes, StartIndex, Count));
end;

class function TEncoding.GetBufferEncoding(const Buffer: TBytes; var AEncoding: TEncoding): Integer;
begin
  Result := GetBufferEncoding(Buffer, AEncoding, GetDefault);
end;

{ The given encoding's preamble's length where the buffer begins with it; without one, the encoding whose preamble the
  buffer begins with (UTF-8, UTF-16, UTF-16 big-endian) and its preamble's length, or the default and 0. }
class function TEncoding.GetBufferEncoding(const Buffer: TBytes; var AEncoding: TEncoding; ADefaultEncoding: TEncoding): Integer;
var
  Index: Integer;
begin
  if AEncoding <> nil then
  begin
    if BeginsWith(Buffer, AEncoding.GetPreamble) then
      Result := Length(AEncoding.GetPreamble)
    else
      Result := 0;
    Exit;
  end;
  for Index := 2 to 4 do
    if BeginsWith(Buffer, StandardEncoding(Index).GetPreamble) then
    begin
      AEncoding := StandardEncoding(Index);
      Exit(Length(AEncoding.GetPreamble));
    end;
  AEncoding := ADefaultEncoding;
  Result := 0;
end;

class function TEncoding.GetEncoding(CodePage: Integer): TEncoding;
begin
  case CodePage of
    1200: Result := TUnicodeEncoding.Create;
    1201: Result := TBigEndianUnicodeEncoding.Create;
    CP_UTF8: Result := TUTF8Encoding.Create;
  else
    Result := TMBCSEncoding.Create(CodePage);
  end;
end;

class function TEncoding.IsStandardEncoding(AEncoding: TEncoding): Boolean;
var
  I: Integer;
begin
  Result := False;
  if AEncoding <> nil then
    for I := 0 to High(StandardEncodings) do
      if StandardEncodings[I] = AEncoding then
        Exit(True);
end;

function TEncoding.GetByteCount(const S: string): Integer;
begin
  Result := Length(EncodeChars(S));
end;

function TEncoding.GetBytes(const S: string): TBytes;
begin
  Result := EncodeChars(S);
end;

{ ByteCount bytes from ByteIndex of Bytes, or EEncodingError, as dcc64 37.0's GetString, GetCharCount and GetChars check
  them. }
procedure CheckByteRange(const Bytes: TBytes; ByteIndex, ByteCount: Integer);
begin
  if (Length(Bytes) = 0) and (ByteCount <> 0) then
    raise EEncodingError.Create('Invalid source array');
  if ByteIndex < 0 then
    raise EEncodingError.CreateFmt('Start index out of bounds (%d)', [ByteIndex]);
  if (ByteCount < 0) or (Length(Bytes) - ByteIndex < ByteCount) then
    raise EEncodingError.CreateFmt('Invalid count (%d)', [ByteCount]);
end;

{ A string's characters as an array. }
function CharsOf(const S: string): TArray<Char>;
var
  I: Integer;
begin
  SetLength(Result, Length(S));
  for I := 1 to Length(S) do
    Result[I - 1] := S[I];
end;

function TEncoding.CountChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer;
begin
  try
    Result := Length(DecodeBytes(Bytes, ByteIndex, ByteCount));
  except
    on EEncodingError do
      Result := 0;
  end;
end;

function TEncoding.GetCharCount(const Bytes: TBytes): Integer;
begin
  Result := CountChars(Bytes, 0, Length(Bytes));
end;

function TEncoding.GetCharCount(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer;
begin
  CheckByteRange(Bytes, ByteIndex, ByteCount);
  Result := CountChars(Bytes, ByteIndex, ByteCount);
end;

function TEncoding.GetChars(const Bytes: TBytes): TArray<Char>;
begin
  Result := CharsOf(DecodeBytes(Bytes, 0, Length(Bytes)));
end;

function TEncoding.GetChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): TArray<Char>;
begin
  CheckByteRange(Bytes, ByteIndex, ByteCount);
  Result := CharsOf(DecodeBytes(Bytes, ByteIndex, ByteCount));
end;

function TEncoding.GetChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer; const Chars: TArray<Char>;
  CharIndex: Integer): Integer;
var
  S: string;
  I: Integer;
begin
  CheckByteRange(Bytes, ByteIndex, ByteCount);
  S := DecodeBytes(Bytes, ByteIndex, ByteCount);
  if (CharIndex < 0) or (CharIndex > Length(Chars)) then
    raise EEncodingError.CreateFmt('Invalid destination index (%d)', [CharIndex]);
  if Length(Chars) - CharIndex < Length(S) then
    raise EEncodingError.Create('Invalid destination array');
  for I := 1 to Length(S) do
    Chars[CharIndex + I - 1] := S[I];
  Result := Length(S);
end;

function TEncoding.GetString(const Bytes: TBytes): string;
begin
  Result := DecodeBytes(Bytes, 0, Length(Bytes));
end;

function TEncoding.GetString(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string;
begin
  CheckByteRange(Bytes, ByteIndex, ByteCount);
  Result := DecodeBytes(Bytes, ByteIndex, ByteCount);
end;

function TEncoding.IsSingleByte: Boolean;
begin
  Result := False;
end;

{ TMBCSEncoding }

constructor TMBCSEncoding.Create;
begin
  inherited Create;
  FCodePage := GetACP;
end;

constructor TMBCSEncoding.Create(CodePage: Integer);
begin
  inherited Create;
  FCodePage := Cardinal(CodePage);
end;

function TMBCSEncoding.GetCodePage: Cardinal;
begin
  Result := FCodePage;
end;

function TMBCSEncoding.EncodeChars(const S: string): TBytes;
var
  Count: Integer;
begin
  Result := nil;
  if S = '' then
    Exit;
  Count := WideCharToMultiByte(FCodePage, 0, PChar(S), Length(S), nil, 0, nil, nil);
  if Count <= 0 then
    Exit;
  SetLength(Result, Count);
  WideCharToMultiByte(FCodePage, 0, PChar(S), Length(S), @Result[0], Count, nil, nil);
end;

{ Bytes that are not the code page's raise EEncodingError with Windows' message where FDecodeFlags asks for it (UTF-8's
  "No mapping for the Unicode character exists in the target multi-byte code page"), else give '' or what Windows
  makes of them. }
function TMBCSEncoding.DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string;
var
  Chars: array of Char;
  Count: Integer;
begin
  Result := '';
  if ByteCount <= 0 then
    Exit;
  Count := MultiByteToWideChar(FCodePage, FDecodeFlags, @Bytes[ByteIndex], ByteCount, nil, 0);
  if Count <= 0 then
  begin
    if FDecodeFlags and MB_ERR_INVALID_CHARS <> 0 then
      raise EEncodingError.Create(SysErrorMessage(Cardinal(GetLastError)));
    Exit;
  end;
  SetLength(Chars, Count);
  MultiByteToWideChar(FCodePage, FDecodeFlags, @Bytes[ByteIndex], ByteCount, @Chars[0], Count);
  SetString(Result, PChar(@Chars[0]), Count);
end;

function TMBCSEncoding.CountChars(const Bytes: TBytes; ByteIndex, ByteCount: Integer): Integer;
begin
  Result := 0;
  if ByteCount > 0 then
    Result := MultiByteToWideChar(FCodePage, FDecodeFlags, @Bytes[ByteIndex], ByteCount, nil, 0);
end;

function TMBCSEncoding.Clone: TEncoding;
begin
  Result := TMBCSEncoding.Create(Integer(FCodePage));
end;

function TMBCSEncoding.GetPreamble: TBytes;
begin
  Result := nil;
end;

function TMBCSEncoding.IsSingleByte: Boolean;
var
  Info: TCodePageInfo;
begin
  if not GetCPInfo(FCodePage, @Info) then
    Exit(False);
  Result := Info.MaxCharSize = 1;
end;

{ TUTF8Encoding }

constructor TUTF8Encoding.Create;
begin
  inherited Create(CP_UTF8);
  FDecodeFlags := MB_ERR_INVALID_CHARS;
end;

function TUTF8Encoding.Clone: TEncoding;
begin
  Result := TUTF8Encoding.Create;
end;

function TUTF8Encoding.GetPreamble: TBytes;
begin
  SetLength(Result, 3);
  Result[0] := $EF;
  Result[1] := $BB;
  Result[2] := $BF;
end;

{ TUnicodeEncoding }

function TUnicodeEncoding.GetCodePage: Cardinal;
begin
  Result := 1200;
end;

function TUnicodeEncoding.EncodeChars(const S: string): TBytes;
begin
  Result := nil;
  if S = '' then
    Exit;
  SetLength(Result, Length(S) * SizeOf(Char));
  Move(PChar(S)^, Result[0], Length(S) * SizeOf(Char));
end;

function TUnicodeEncoding.DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string;
begin
  Result := '';
  if ByteCount div SizeOf(Char) > 0 then
    SetString(Result, PChar(@Bytes[ByteIndex]), ByteCount div SizeOf(Char));
end;

function TUnicodeEncoding.Clone: TEncoding;
begin
  Result := TUnicodeEncoding.Create;
end;

function TUnicodeEncoding.GetPreamble: TBytes;
begin
  SetLength(Result, 2);
  Result[0] := $FF;
  Result[1] := $FE;
end;

{ TBigEndianUnicodeEncoding }

function TBigEndianUnicodeEncoding.GetCodePage: Cardinal;
begin
  Result := 1201;
end;

function TBigEndianUnicodeEncoding.EncodeChars(const S: string): TBytes;
var
  I: Integer;
  B: Byte;
begin
  Result := inherited EncodeChars(S);
  for I := 0 to Length(Result) div 2 - 1 do
  begin
    B := Result[2 * I];
    Result[2 * I] := Result[2 * I + 1];
    Result[2 * I + 1] := B;
  end;
end;

function TBigEndianUnicodeEncoding.DecodeBytes(const Bytes: TBytes; ByteIndex, ByteCount: Integer): string;
var
  Swapped: TBytes;
  I, Count: Integer;
begin
  Count := ByteCount div 2;
  SetLength(Swapped, Count * 2);
  for I := 0 to Count - 1 do
  begin
    Swapped[2 * I] := Bytes[ByteIndex + 2 * I + 1];
    Swapped[2 * I + 1] := Bytes[ByteIndex + 2 * I];
  end;
  Result := inherited DecodeBytes(Swapped, 0, Count * 2);
end;

function TBigEndianUnicodeEncoding.Clone: TEncoding;
begin
  Result := TBigEndianUnicodeEncoding.Create;
end;

function TBigEndianUnicodeEncoding.GetPreamble: TBytes;
begin
  SetLength(Result, 2);
  Result[0] := $FE;
  Result[1] := $FF;
end;

{ Comparisons and cases by Windows' rules, in the invariant locale. }

function AnsiCompareStr(const S1, S2: string): Integer;
begin
  Result := CompareStringW(LOCALE_INVARIANT, 0, PChar(S1), Length(S1), PChar(S2), Length(S2)) - 2;
end;

function AnsiCompareText(const S1, S2: string): Integer;
begin
  Result := CompareStringW(LOCALE_INVARIANT, NORM_IGNORECASE, PChar(S1), Length(S1), PChar(S2), Length(S2)) - 2;
end;

{ TStringHelper.Compare (TO-DO-PAS "Native Pascal: The Run-Time Library's Overloads the VCL Calls"). }

{ S's part from Index (from 0), Count characters, or its rest up to its first #0 where Count is negative, cut to S's
  characters: the address of its first character and its count. }
function PartOf(const S: string; Index, Count: Integer; out Size: Integer): PChar;
var
  Start, Stop: Int64;
begin
  Start := Index;
  if Start < 0 then
    Start := 0;
  if Start > Length(S) then
    Start := Length(S);
  if Count < 0 then
  begin
    Stop := Start;
    while (Stop < Length(S)) and (S[Stop + 1] <> #0) do
      Inc(Stop);
  end
  else
  begin
    Stop := Int64(Index) + Count;
    if Stop > Length(S) then
      Stop := Length(S);
    if Stop < Start then
      Stop := Start;
  end;
  Size := Stop - Start;
  Result := PChar(NativeUInt(PChar(S)) + NativeUInt(Start) * SizeOf(Char));
end;

{ StrA's part from IndexA, CountA characters, and StrB's from IndexB, CountB characters (PartOf), compared by Windows'
  CompareStringW in Locale with Options' flags: below 0, 0 or above 0. An empty string is below any other, whatever the
  parts. }
function CompareParts(const StrA: string; IndexA, CountA: Integer; const StrB: string; IndexB, CountB: Integer;
  Options: TCompareOptions; Locale: TLocaleID): Integer;
const
  OptionFlags: array[TCompareOption] of Cardinal = (LINGUISTIC_IGNORECASE, LINGUISTIC_IGNOREDIACRITIC, NORM_IGNORECASE,
    NORM_IGNOREKANATYPE, NORM_IGNORENONSPACE, NORM_IGNORESYMBOLS, NORM_IGNOREWIDTH, NORM_LINGUISTIC_CASING,
    SORT_DIGITSASNUMBERS, SORT_STRINGSORT);
var
  Flags: Cardinal;
  Option: TCompareOption;
  PartA, PartB: PChar;
  SizeA, SizeB: Integer;
begin
  if StrA = '' then
  begin
    if StrB = '' then
      Result := 0
    else
      Result := -1;
    Exit;
  end;
  if StrB = '' then
    Exit(1);
  Flags := 0;
  for Option := Low(TCompareOption) to High(TCompareOption) do
    if Option in Options then
      Flags := Flags or OptionFlags[Option];
  PartA := PartOf(StrA, IndexA, CountA, SizeA);
  PartB := PartOf(StrB, IndexB, CountB, SizeB);
  Result := CompareStringW(Locale, Flags, PartA, SizeA, PartB, SizeB) - 2;
end;

{ The options of IgnoreCase. }
function CaseOptions(IgnoreCase: Boolean): TCompareOptions;
begin
  if IgnoreCase then
    Result := [coIgnoreCase]
  else
    Result := [];
end;

class function TStringHelper.Compare(const StrA, StrB: string): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), [], LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA, StrB: string; LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), [], LocaleID);
end;

class function TStringHelper.Compare(const StrA, StrB: string; IgnoreCase: Boolean): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), CaseOptions(IgnoreCase), LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA, StrB: string; IgnoreCase: Boolean; LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), CaseOptions(IgnoreCase), LocaleID);
end;

class function TStringHelper.Compare(const StrA, StrB: string; Options: TCompareOptions): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), Options, LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA, StrB: string; Options: TCompareOptions; LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, 0, System.Length(StrA), StrB, 0, System.Length(StrB), Options, LocaleID);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, [], LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
  LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, [], LocaleID);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
  IgnoreCase: Boolean): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, CaseOptions(IgnoreCase), LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
  IgnoreCase: Boolean; LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, CaseOptions(IgnoreCase), LocaleID);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
  Options: TCompareOptions): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, Options, LOCALE_INVARIANT);
end;

class function TStringHelper.Compare(const StrA: string; IndexA: Integer; const StrB: string; IndexB, Length: Integer;
  Options: TCompareOptions; LocaleID: TLocaleID): Integer;
begin
  Result := CompareParts(StrA, IndexA, Length, StrB, IndexB, Length, Options, LocaleID);
end;

function AnsiSameStr(const S1, S2: string): Boolean;
begin
  Result := AnsiCompareStr(S1, S2) = 0;
end;

function AnsiSameText(const S1, S2: string): Boolean;
begin
  Result := AnsiCompareText(S1, S2) = 0;
end;

function SameFileName(const S1, S2: string): Boolean;
begin
  Result := AnsiCompareText(S1, S2) = 0;
end;

{ A string's characters mapped by LCMapStringW: to their upper or lower case. }
function MapCase(const S: string; Flags: Cardinal): string;
var
  Chars: array of Char;
  Count: Integer;
begin
  Result := S;
  if S = '' then
    Exit;
  Count := LCMapStringW(LOCALE_INVARIANT, Flags, PChar(S), Length(S), nil, 0);
  if Count <= 0 then
    Exit;
  SetLength(Chars, Count);
  LCMapStringW(LOCALE_INVARIANT, Flags, PChar(S), Length(S), @Chars[0], Count);
  SetString(Result, PChar(@Chars[0]), Count);
end;

function AnsiUpperCase(const S: string): string;
begin
  Result := MapCase(S, LCMAP_UPPERCASE);
end;

function AnsiLowerCase(const S: string): string;
begin
  Result := MapCase(S, LCMAP_LOWERCASE);
end;

{ Files. Windows' calls take names ending in #0, which a string's characters need not. }

function NullEnded(const S: string): string;
begin
  Result := S + #0;
end;

{ A mode's access: read, write, or both. }
function AccessOf(Mode: LongWord): Cardinal;
begin
  case Mode and 3 of
    fmOpenRead: Result := GENERIC_READ;
    fmOpenWrite: Result := GENERIC_WRITE;
  else
    Result := GENERIC_READ or GENERIC_WRITE;
  end;
end;

{ What a mode lets other handles do: fmShareCompat and fmShareExclusive nothing, fmShareDenyWrite read, fmShareDenyRead
  write, fmShareDenyNone both, as Delphi's on Windows. }
function ShareOf(Mode: LongWord): Cardinal;
begin
  case (Mode and $F0) shr 4 of
    2: Result := FILE_SHARE_READ;
    3: Result := FILE_SHARE_WRITE;
    4: Result := FILE_SHARE_READ or FILE_SHARE_WRITE;
  else
    Result := 0;
  end;
end;

function FileOpen(const FileName: string; Mode: LongWord): THandle;
var
  Name: string;
begin
  Result := InvalidHandle;
  if ((Mode and 3) > fmOpenReadWrite) or ((Mode and $F0) > fmShareDenyNone) then
    Exit;
  Name := NullEnded(FileName);
  Result := CreateFileW(PChar(Name), AccessOf(Mode), ShareOf(Mode), nil, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);
end;

function FileCreate(const FileName: string): THandle;
begin
  Result := FileCreate(FileName, fmShareExclusive, 0);
end;

function FileCreate(const FileName: string; Rights: Integer): THandle;
begin
  Result := FileCreate(FileName, fmShareExclusive, Rights);
end;

{ A file made, or emptied where it is there; with fmExclusive only made, failing where it is there. Rights are Unix's,
  which Windows does not have. }
function FileCreate(const FileName: string; Mode: LongWord; Rights: Integer): THandle;
var
  Name: string;
  Disposition: Cardinal;
begin
  Result := InvalidHandle;
  if (Mode and $F0) > fmShareDenyNone then
    Exit;
  if Mode and fmExclusive <> 0 then
    Disposition := CREATE_NEW
  else
    Disposition := CREATE_ALWAYS;
  Name := NullEnded(FileName);
  Result := CreateFileW(PChar(Name), GENERIC_READ or GENERIC_WRITE, ShareOf(Mode), nil, Disposition, FILE_ATTRIBUTE_NORMAL, 0);
end;

function FileRead(Handle: THandle; var Buffer; Count: LongWord): Integer;
var
  Done: Cardinal;
begin
  Done := 0;
  if ReadFile(Handle, @Buffer, Count, @Done, nil) then
    Result := Integer(Done)
  else
    Result := -1;
end;

function FileWrite(Handle: THandle; const Buffer; Count: LongWord): Integer;
var
  Done: Cardinal;
begin
  Done := 0;
  if WriteFile(Handle, @Buffer, Count, @Done, nil) then
    Result := Integer(Done)
  else
    Result := -1;
end;

function FileSeek(Handle: THandle; Offset, Origin: Integer): Integer;
begin
  Result := Integer(FileSeek(Handle, Int64(Offset), Origin));
end;

function FileSeek(Handle: THandle; const Offset: Int64; Origin: Integer): Int64;
var
  Position: Int64;
begin
  Position := 0;
  if SetFilePointerEx(Handle, Offset, @Position, Cardinal(Origin)) then
    Result := Position
  else
    Result := -1;
end;

procedure FileClose(Handle: THandle);
begin
  CloseHandle(Handle);
end;

{ A name's attributes, INVALID_FILE_ATTRIBUTES where nothing is there. }
function AttributesOf(const FileName: string): Cardinal;
var
  Name: string;
begin
  Name := NullEnded(FileName);
  Result := GetFileAttributesW(PChar(Name));
end;

function FileExists(const FileName: string; FollowLink: Boolean): Boolean;
var
  Attributes: Cardinal;
begin
  Attributes := AttributesOf(FileName);
  Result := (Attributes <> INVALID_FILE_ATTRIBUTES) and (Attributes and FILE_ATTRIBUTE_DIRECTORY = 0);
end;

function DirectoryExists(const Directory: string; FollowLink: Boolean): Boolean;
var
  Attributes: Cardinal;
begin
  Attributes := AttributesOf(Directory);
  Result := (Attributes <> INVALID_FILE_ATTRIBUTES) and (Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0);
end;

function DeleteFile(const FileName: string): Boolean;
var
  Name: string;
begin
  Name := NullEnded(FileName);
  Result := DeleteFileW(PChar(Name));
end;

function RenameFile(const OldName, NewName: string): Boolean;
var
  Old, Target: string;
begin
  Old := NullEnded(OldName);
  Target := NullEnded(NewName);
  Result := MoveFileW(PChar(Old), PChar(Target));
end;

function CreateDir(const Dir: string): Boolean;
var
  Name: string;
begin
  Name := NullEnded(Dir);
  Result := CreateDirectoryW(PChar(Name), nil);
end;

function RemoveDir(const Dir: string): Boolean;
var
  Name: string;
begin
  Name := NullEnded(Dir);
  Result := RemoveDirectoryW(PChar(Name));
end;

function SetCurrentDir(const Dir: string): Boolean;
begin
  Result := SetCurrentDirectoryW(PChar(Dir));
end;

function GetCurrentDir: string;
var
  Chars: array of Char;
  Count: Cardinal;
begin
  Result := '';
  Count := GetCurrentDirectoryW(0, nil);
  if Count = 0 then
    Exit;
  SetLength(Chars, Count);
  Count := GetCurrentDirectoryW(Count, @Chars[0]);
  SetString(Result, PChar(@Chars[0]), Count);
end;

function ExpandFileName(const FileName: string): string;
var
  Name: string;
  Chars: array of Char;
  Count: Cardinal;
begin
  Name := NullEnded(FileName);
  Count := GetFullPathNameW(PChar(Name), 0, nil, nil);
  if Count = 0 then
    Exit(FileName);
  SetLength(Chars, Count);
  Count := GetFullPathNameW(PChar(Name), Count, @Chars[0], nil);
  SetString(Result, PChar(@Chars[0]), Count);
end;

function SysErrorMessage(ErrorCode: Cardinal; AModuleHandle: THandle): string;
var
  Chars: array of Char;
  Count: Cardinal;
begin
  SetLength(Chars, 1024);
  Count := FormatMessageW(FORMAT_MESSAGE_FROM_SYSTEM or FORMAT_MESSAGE_IGNORE_INSERTS or FORMAT_MESSAGE_ARGUMENT_ARRAY, nil,
    ErrorCode, 0, @Chars[0], 1024, nil);
  while (Count > 0) and ((Chars[Count - 1] <= ' ') or (Chars[Count - 1] = '.')) do
    Dec(Count);
  Result := '';
  if Count > 0 then
    SetString(Result, PChar(@Chars[0]), Count);
end;

procedure RaiseLastOSError;
begin
  RaiseLastOSError(GetLastError);
end;

procedure RaiseLastOSError(LastError: Integer);
var
  Error: EOSError;
begin
  if LastError <> 0 then
    Error := EOSError.CreateFmt('System Error.  Code: %d.' + sLineBreak + '%s', [LastError, SysErrorMessage(Cardinal(LastError))])
  else
    Error := EOSError.Create('A call to an OS function failed');
  Error.ErrorCode := Cardinal(LastError);
  raise Error;
end;

{ A character's types by Windows (C1_ALPHA, C1_DIGIT), for the letters and digits of alphabets other than ASCII's. }
function CharTypesOf(C: Char): Word;
var
  Types: Word;
begin
  Types := 0;
  GetStringTypeW(CT_CTYPE1, @C, 1, @Types);
  Result := Types;
end;

function IsValidIdent(const Ident: string; AllowDots: Boolean): Boolean;
var
  I: Integer;
  Start: Boolean;
  C: Char;
  Types: Word;
begin
  Result := False;
  { Start: at the first character of the identifier or of a part after a point, where a digit cannot be. }
  Start := True;
  for I := 1 to Length(Ident) do
  begin
    C := Ident[I];
    if C = '.' then
    begin
      if not AllowDots or Start or (I = Length(Ident)) then
        Exit;
      Start := True;
    end
    else if (C = '_') or (C >= 'A') and (C <= 'Z') or (C >= 'a') and (C <= 'z') then
      Start := False
    else if (C >= '0') and (C <= '9') then
    begin
      if Start then
        Exit;
    end
    else if C >= #$0080 then
    begin
      Types := CharTypesOf(C);
      if Types and C1_ALPHA <> 0 then
        Start := False
      else if (Types and C1_DIGIT = 0) or Start then
        Exit;
    end
    else
      Exit;
  end;
  Result := not Start;
end;

{ Dates and times }

type
  { Windows' SYSTEMTIME, as GetLocalTime fills it. }
  TLocalTime = record
    Year, Month, WeekDay, Day, Hour, Minute, Second, Milliseconds: Word;
  end;
  PLocalTime = ^TLocalTime;

{$IFDEF POSIX}
procedure GetLocalTime(LocalTime: PLocalTime);
var
  Ts: TPosixTimespec;
  Tm: TPosixTm;
  Sec: Int64;
begin
  FillChar(Ts, SizeOf(Ts), 0);
  FillChar(Tm, SizeOf(Tm), 0);
  PosixClockGettime(0, @Ts);
  Sec := Ts.Sec;
  PosixLocaltimeR(@Sec, @Tm);
  LocalTime^.Year := Word(Tm.Year + 1900);
  LocalTime^.Month := Word(Tm.Mon + 1);
  LocalTime^.WeekDay := Word(Tm.WDay);
  LocalTime^.Day := Word(Tm.MDay);
  LocalTime^.Hour := Word(Tm.Hour);
  LocalTime^.Minute := Word(Tm.Min);
  LocalTime^.Second := Word(Tm.Sec);
  LocalTime^.Milliseconds := Word(Ts.Nsec div 1000000);
end;
{$ELSE}
procedure GetLocalTime(LocalTime: PLocalTime); stdcall; external 'kernel32.dll' name 'GetLocalTime';
{$ENDIF}

function IsLeapYear(Year: Word): Boolean;
begin
  Result := (Year mod 4 = 0) and ((Year mod 100 <> 0) or (Year mod 400 = 0));
end;

function TryEncodeDate(Year, Month, Day: Word; out Date: TDateTime): Boolean;
var
  I, Days: Integer;
begin
  Result := False;
  if (Year < 1) or (Year > 9999) or (Month < 1) or (Month > 12) or (Day < 1) or (Day > MonthDays[IsLeapYear(Year)][Month]) then
    Exit;
  Days := Day;
  for I := 1 to Month - 1 do
    Inc(Days, MonthDays[IsLeapYear(Year)][I]);
  I := Year - 1;
  Date := I * 365 + I div 4 - I div 100 + I div 400 + Days - DateDelta;
  Result := True;
end;

function TryEncodeTime(Hour, Min, Sec, MSec: Word; out Time: TDateTime): Boolean;
begin
  Result := (Hour < HoursPerDay) and (Min < MinsPerHour) and (Sec < SecsPerMin) and (MSec < MSecsPerSec);
  if Result then
    Time := (Integer(Hour) * 3600000 + Integer(Min) * 60000 + Integer(Sec) * 1000 + Integer(MSec)) / MSecsPerDay;
end;

function EncodeDate(Year, Month, Day: Word): TDateTime;
begin
  if not TryEncodeDate(Year, Month, Day, Result) then
    raise EConvertError.Create(SDateEncodeError);
end;

function EncodeTime(Hour, Min, Sec, MSec: Word): TDateTime;
begin
  if not TryEncodeTime(Hour, Min, Sec, MSec, Result) then
    raise EConvertError.Create('Invalid argument to time encode');
end;

{ A date's parts, of its time stamp's day: the date rounded to the millisecond first, as dcc64 37.0 decodes one, so that
  a time within half a millisecond of midnight is the next day's (0.99999999999 is 31 December 1899, -0.99999999999 29
  December: TO-DO-PAS "Native Pascal: Dates Within Half a Millisecond of Midnight as dcc64's"). From the year 10000 on,
  as dcc64 37.0 decodes one (TO-DO-PAS "Native Pascal: Dates' Text at the Ends of Their Range as dcc64's"): its day's
  number from 1 January 1 held in an Integer (zeros where it wraps below 1), the year its low 16 bits, whose leap year
  the months follow. }
function DecodeDateFully(const DateTime: TDateTime; var Year, Month, Day, DOW: Word): Boolean;
var
  N, Y400, Y100, Y4, Y1, M, Days: Integer;
  Leap: Boolean;
begin
  { N, the days since 1 January 1: of 400 years, then of 100 (the fourth hundred one day longer), of 4 and of 1. }
  Days := DateTimeToTimeStamp(DateTime).Date;
  N := Days - 1;
  if Days <= 0 then
  begin
    Year := 0;
    Month := 0;
    Day := 0;
    DOW := 0;
    Exit(False);
  end;
  DOW := (N + 1) mod 7 + 1;
  Y400 := N div 146097;
  N := N mod 146097;
  Y100 := N div 36524;
  if Y100 = 4 then
    Y100 := 3;
  N := N - Y100 * 36524;
  Y4 := N div 1461;
  N := N mod 1461;
  Y1 := N div 365;
  if Y1 = 4 then
    Y1 := 3;
  N := N - Y1 * 365;
  Year := Word(Y400 * 400 + Y100 * 100 + Y4 * 4 + Y1 + 1);
  Leap := IsLeapYear(Year);
  M := 1;
  while (M < 12) and (N >= MonthDays[Leap][M]) do
  begin
    Dec(N, MonthDays[Leap][M]);
    Inc(M);
  end;
  Month := M;
  Day := N + 1;
  Result := Leap;
end;

procedure DecodeDate(const DateTime: TDateTime; var Year, Month, Day: Word);
var
  DOW: Word;
begin
  DecodeDateFully(DateTime, Year, Month, Day, DOW);
end;

{ A date's time, its time stamp's: rounded to the millisecond, a time within half a millisecond of midnight the next day's
  0:00:00.000, as dcc64 37.0 decodes one (TO-DO-PAS "Native Pascal: Dates Within Half a Millisecond of Midnight as
  dcc64's"). The stamp's minutes and the milliseconds left of them are cut to Words before they are parted, so that the
  negative time of a date of 2^63 milliseconds or more, NaN or an infinity (-25975808, Low(Int64) mod MSecsPerDay)
  decodes to 1085:04:09.728, as dcc64 37.0's (TO-DO-PAS "Native Pascal: DecodeTime and TimeOf of a Date Beyond Int64's
  Milliseconds"). }
procedure DecodeTime(const DateTime: TDateTime; var Hour, Min, Sec, MSec: Word);
var
  MSecs: Integer;
  Minutes, Rest: Word;
begin
  MSecs := DateTimeToTimeStamp(DateTime).Time;
  Minutes := Word(MSecs div 60000);
  Rest := Word(MSecs mod 60000);
  Hour := Minutes div 60;
  Min := Minutes mod 60;
  Sec := Rest div 1000;
  MSec := Rest mod 1000;
end;

function DateTimeToTimeStamp(DateTime: TDateTime): TTimeStamp;
var
  Milliseconds: Int64;
begin
  Milliseconds := Round(DateTime * MSecsPerDay);
  Result.Date := DateDelta + Milliseconds div MSecsPerDay;
  Result.Time := Abs(Milliseconds) mod MSecsPerDay;
end;

procedure ValidateTimeStamp(const TimeStamp: TTimeStamp);
begin
  if (TimeStamp.Time < 0) or (TimeStamp.Date <= 0) or (TimeStamp.Time >= MSecsPerDay) then
    raise EConvertError.Create(QuotedStr(Format('%d.%d', [TimeStamp.Date, TimeStamp.Time])) + ' is not a valid timestamp');
end;

function TimeStampToDateTime(const TimeStamp: TTimeStamp): TDateTime;
var
  Milliseconds: Int64;
begin
  ValidateTimeStamp(TimeStamp);
  Milliseconds := Int64(TimeStamp.Date - DateDelta) * MSecsPerDay;
  if Milliseconds >= 0 then
    Milliseconds := Milliseconds + TimeStamp.Time
  else
    Milliseconds := Milliseconds - TimeStamp.Time;
  Result := Milliseconds / MSecsPerDay;
end;

function MSecsToTimeStamp(MSecs: Comp): TTimeStamp;
var
  Milliseconds: Int64;
begin
  Milliseconds := Trunc(MSecs);
  Result.Date := Milliseconds div MSecsPerDay;
  Result.Time := Milliseconds mod MSecsPerDay;
end;

function TimeStampToMSecs(const TimeStamp: TTimeStamp): Comp;
begin
  ValidateTimeStamp(TimeStamp);
  Result := Int64(TimeStamp.Date) * MSecsPerDay + TimeStamp.Time;
end;

{ The day of the week of the time stamp's day, its number held in an Integer, as DecodeDateFully's and dcc64 37.0's. }
function DayOfWeek(const DateTime: TDateTime): Word;
begin
  Result := Word(DateTimeToTimeStamp(DateTime).Date mod 7 + 1);
end;

procedure IncAMonth(var Year, Month, Day: Word; NumberOfMonths: Integer);
var
  Months: Integer;
begin
  Months := Integer(Year) * 12 + Month - 1 + NumberOfMonths;
  Year := Months div 12;
  Month := Months mod 12 + 1;
  if Day > MonthDays[IsLeapYear(Year)][Month] then
    Day := MonthDays[IsLeapYear(Year)][Month];
end;

procedure ReplaceTime(var DateTime: TDateTime; const NewTime: TDateTime);
begin
  DateTime := Trunc(DateTime);
  if DateTime >= 0 then
    DateTime := DateTime + Abs(Frac(NewTime))
  else
    DateTime := DateTime - Abs(Frac(NewTime));
end;

procedure ReplaceDate(var DateTime: TDateTime; const NewDate: TDateTime);
var
  Made: TDateTime;
begin
  Made := NewDate;
  ReplaceTime(Made, DateTime);
  DateTime := Made;
end;

function IncMonth(const DateTime: TDateTime; NumberOfMonths: Integer): TDateTime;
var
  Year, Month, Day: Word;
begin
  DecodeDate(DateTime, Year, Month, Day);
  IncAMonth(Year, Month, Day, NumberOfMonths);
  Result := EncodeDate(Year, Month, Day);
  ReplaceTime(Result, DateTime);
end;

function Date: TDateTime;
var
  Clock: TLocalTime;
begin
  GetLocalTime(@Clock);
  Result := EncodeDate(Clock.Year, Clock.Month, Clock.Day);
end;

function Time: TDateTime;
var
  Clock: TLocalTime;
begin
  GetLocalTime(@Clock);
  Result := EncodeTime(Clock.Hour, Clock.Minute, Clock.Second, Clock.Milliseconds);
end;

function GetTime: TDateTime;
begin
  Result := Time;
end;

function Now: TDateTime;
var
  Clock: TLocalTime;
begin
  GetLocalTime(@Clock);
  Result := EncodeDate(Clock.Year, Clock.Month, Clock.Day) + EncodeTime(Clock.Hour, Clock.Minute, Clock.Second, Clock.Milliseconds);
end;

{ Value's digits, at least Digits of them. }
function PadNumber(Value, Digits: Integer): string;
begin
  Result := IntToStr(Value);
  while Length(Result) < Digits do
    Result := '0' + Result;
end;

{ Whether Format has Text at Position, case not mattering. }
function TextAt(const Format: string; Position: Integer; const Text: string): Boolean;
begin
  Result := (Text <> '') and SameText(System.Copy(Format, Position, Length(Text)), Text);
end;

{ DateTime's text in a format of FormatDateTime's, appended to Result; Depth bounds the formats that name formats. }
procedure AppendDateTime(var Result: string; const Format: string; DateTime: TDateTime; const Settings: TFormatSettings;
  Depth: Integer);
var
  Year, Month, Day, DOW, Hour, Minute, Second, MSec: Word;
  I, Count, Clock: Integer;
  C, Token, LastToken: Char;
  TwelveHour: Boolean;
begin
  DecodeDateFully(DateTime, Year, Month, Day, DOW);
  { A day before 1 January 1 named by its DayOfWeek, as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: Round of NaN as
    dcc64's" and "Native Pascal: Day Names of a Date Before the Year 1 as dcc64's"): Sunday where it is 1 (the day 0, a
    time stamp out of range's), the names before the day names' where it is 0 ('December' and 'Sat'), and an access
    violation where it is a Word of a negative number, as dcc64's reads outside the names (below). }
  if DOW = 0 then
    DOW := DayOfWeek(DateTime);
  DecodeTime(DateTime, Hour, Minute, Second, MSec);
  { The hours are of 12 where the format has a morning's or afternoon's specifier outside quotes. }
  TwelveHour := False;
  I := 1;
  while I <= Length(Format) do
  begin
    C := Format[I];
    if (C = '''') or (C = '"') then
    begin
      Inc(I);
      while (I <= Length(Format)) and (Format[I] <> C) do
        Inc(I);
    end
    else if TextAt(Format, I, 'am/pm') or TextAt(Format, I, 'a/p') or TextAt(Format, I, 'ampm') then
      TwelveHour := True;
    Inc(I);
  end;
  LastToken := ' ';
  I := 1;
  while I <= Length(Format) do
  begin
    C := Format[I];
    Token := UpCase(C);
    { A run of one letter: Count of them. }
    Count := 1;
    while (I + Count <= Length(Format)) and (UpCase(Format[I + Count]) = Token) and (Token >= 'A') and (Token <= 'Z') do
      Inc(Count);
    if (Token = 'M') and (LastToken = 'H') then
      Token := 'N';
    case Token of
      '''', '"':
        begin
          Count := 1;
          while (I + Count <= Length(Format)) and (Format[I + Count] <> C) do
          begin
            Result := Result + Format[I + Count];
            Inc(Count);
          end;
          Inc(Count);
        end;
      'C':
        begin
          Count := 1;
          if Depth < 2 then
          begin
            AppendDateTime(Result, Settings.ShortDateFormat, DateTime, Settings, Depth + 1);
            { The time where it decodes to one, as dcc64 37.0 writes it: not for -1.00000000001, whose time rounds to
              0:00:00.000 (TO-DO-PAS "Native Pascal: Dates Within Half a Millisecond of Midnight as dcc64's"). }
            if (Hour <> 0) or (Minute <> 0) or (Second <> 0) or (MSec <> 0) then
            begin
              Result := Result + ' ';
              AppendDateTime(Result, Settings.LongTimeFormat, DateTime, Settings, Depth + 1);
            end;
          end;
        end;
      'D':
        case Count of
          1: Result := Result + IntToStr(Day);
          2: Result := Result + PadNumber(Day, 2);
          3, 4:
            begin
              if DOW > 7 then
                System.Error(reAccessViolation);
              if Count = 3 then
                Result := Result + Settings.ShortDayNames[DOW]
              else
                Result := Result + Settings.LongDayNames[DOW];
            end;
          5:
            if Depth < 2 then
              AppendDateTime(Result, Settings.ShortDateFormat, DateTime, Settings, Depth + 1);
        else
          if Depth < 2 then
            AppendDateTime(Result, Settings.LongDateFormat, DateTime, Settings, Depth + 1);
        end;
      'M':
        case Count of
          1: Result := Result + IntToStr(Month);
          2: Result := Result + PadNumber(Month, 2);
          3: Result := Result + Settings.ShortMonthNames[Month];
        else
          Result := Result + Settings.LongMonthNames[Month];
        end;
      'Y':
        if Count <= 2 then
          Result := Result + PadNumber(Year mod 100, 2)
        else
          Result := Result + PadNumber(Year, 4);
      'H':
        begin
          Clock := Hour;
          if TwelveHour then
          begin
            { An hour from noon less 12, once, so that the hour beyond a day's of a time stamp out of range (1085 of NaN's)
              is 1073, as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: Round of NaN as dcc64's"); midnight 12. }
            if Clock >= 12 then
              Dec(Clock, 12);
            if Clock = 0 then
              Clock := 12;
          end;
          if Count = 1 then
            Result := Result + IntToStr(Clock)
          else
            Result := Result + PadNumber(Clock, 2);
        end;
      'N':
        if Count = 1 then
          Result := Result + IntToStr(Minute)
        else
          Result := Result + PadNumber(Minute, 2);
      'S':
        if Count = 1 then
          Result := Result + IntToStr(Second)
        else
          Result := Result + PadNumber(Second, 2);
      'Z':
        if Count < 3 then
          Result := Result + IntToStr(MSec)
        else
          Result := Result + PadNumber(MSec, 3);
      'T':
        if Depth < 2 then
          if Count = 1 then
            AppendDateTime(Result, Settings.ShortTimeFormat, DateTime, Settings, Depth + 1)
          else
            AppendDateTime(Result, Settings.LongTimeFormat, DateTime, Settings, Depth + 1);
      'A':
        if TextAt(Format, I, 'am/pm') then
        begin
          if Hour < 12 then
            Result := Result + System.Copy(Format, I, 2)
          else
            Result := Result + System.Copy(Format, I + 3, 2);
          Count := 5;
        end
        else if TextAt(Format, I, 'a/p') then
        begin
          if Hour < 12 then
            Result := Result + Format[I]
          else
            Result := Result + Format[I + 2];
          Count := 3;
        end
        else if TextAt(Format, I, 'ampm') then
        begin
          if Hour < 12 then
            Result := Result + Settings.TimeAMString
          else
            Result := Result + Settings.TimePMString;
          Count := 4;
        end
        else
        begin
          Result := Result + C;
          Count := 1;
        end;
      '/':
        Result := Result + Settings.DateSeparator;
      ':':
        Result := Result + Settings.TimeSeparator;
    else
      begin
        Count := 1;
        Result := Result + C;
      end;
    end;
    if (Token >= 'A') and (Token <= 'Z') then
      LastToken := Token;
    Inc(I, Count);
  end;
end;

procedure DateTimeToString(var Result: string; const Format: string; DateTime: TDateTime;
  const AFormatSettings: TFormatSettings);
begin
  Result := '';
  if Format = '' then
    AppendDateTime(Result, 'c', DateTime, AFormatSettings, 0)
  else
    AppendDateTime(Result, Format, DateTime, AFormatSettings, 0);
end;

procedure DateTimeToString(var Result: string; const Format: string; DateTime: TDateTime);
begin
  DateTimeToString(Result, Format, DateTime, FormatSettings);
end;

function FormatDateTime(const Format: string; DateTime: TDateTime; const AFormatSettings: TFormatSettings): string;
begin
  DateTimeToString(Result, Format, DateTime, AFormatSettings);
end;

function FormatDateTime(const Format: string; DateTime: TDateTime): string;
begin
  DateTimeToString(Result, Format, DateTime, FormatSettings);
end;

function DateToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string;
begin
  DateTimeToString(Result, 'ddddd', DateTime, AFormatSettings);
end;

function DateToStr(const DateTime: TDateTime): string;
begin
  DateTimeToString(Result, 'ddddd', DateTime, FormatSettings);
end;

function TimeToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string;
begin
  DateTimeToString(Result, 'tt', DateTime, AFormatSettings);
end;

function TimeToStr(const DateTime: TDateTime): string;
begin
  DateTimeToString(Result, 'tt', DateTime, FormatSettings);
end;

function DateTimeToStr(const DateTime: TDateTime; const AFormatSettings: TFormatSettings): string;
begin
  DateTimeToString(Result, 'c', DateTime, AFormatSettings);
end;

function DateTimeToStr(const DateTime: TDateTime): string;
begin
  DateTimeToString(Result, 'c', DateTime, FormatSettings);
end;

procedure SkipSpaces(const S: string; var P: Integer);
begin
  while (P <= Length(S)) and (S[P] = ' ') do
    Inc(P);
end;

{ The number of S's digits from P, at most nine of them: False where there are none; Digits, how many. }
function ScanNumber(const S: string; var P: Integer; out Value, Digits: Integer): Boolean;
begin
  Value := 0;
  Digits := 0;
  while (P <= Length(S)) and (S[P] >= '0') and (S[P] <= '9') and (Digits < 9) do
  begin
    Value := Value * 10 + Ord(S[P]) - Ord('0');
    Inc(Digits);
    Inc(P);
  end;
  Result := Digits > 0;
end;

{ The order of a short date format's day, month and year: D, M and Y in the order of their first letters, those it
  lacks after them in the order MDY. }
function DateOrder(const Format: string): string;
var
  I: Integer;
  C: Char;
begin
  Result := '';
  for I := 1 to Length(Format) do
  begin
    C := UpCase(Format[I]);
    if ((C = 'D') or (C = 'M') or (C = 'Y')) and (Pos(C, Result) = 0) then
      Result := Result + C;
  end;
  for I := 1 to 3 do
    if Pos('MDY'[I], Result) = 0 then
      Result := Result + 'MDY'[I];
end;

{ A date of S from P, as StrToDate reads it: P after it. }
function ScanDate(const S: string; var P: Integer; const Settings: TFormatSettings; out Value: TDateTime): Boolean;
var
  Numbers, Lengths: array[1..3] of Integer;
  Count, Year, Month, Day, YearDigits, Base, I: Integer;
  Order: string;
  Clock: TLocalTime;
begin
  Result := False;
  SkipSpaces(S, P);
  Count := 0;
  while Count < 3 do
  begin
    if Count > 0 then
    begin
      if (P > Length(S)) or (S[P] <> Settings.DateSeparator) then
        Break;
      Inc(P);
    end;
    Inc(Count);
    if not ScanNumber(S, P, Numbers[Count], Lengths[Count]) then
      Exit;
  end;
  if Count < 2 then
    Exit;
  Order := DateOrder(Settings.ShortDateFormat);
  if Count = 2 then
    Delete(Order, Pos('Y', Order), 1);
  GetLocalTime(@Clock);
  Year := Clock.Year;
  YearDigits := 4;
  Month := 0;
  Day := 0;
  for I := 1 to Count do
    case Order[I] of
      'Y':
        begin
          Year := Numbers[I];
          YearDigits := Lengths[I];
        end;
      'M': Month := Numbers[I];
      'D': Day := Numbers[I];
    end;
  if YearDigits <= 2 then
  begin
    Base := Clock.Year - Settings.TwoDigitYearCenturyWindow;
    Inc(Year, Base div 100 * 100);
    if (Settings.TwoDigitYearCenturyWindow > 0) and (Year < Base) then
      Inc(Year, 100);
  end;
  Result := (Year >= 1) and (Year <= 9999) and (Month >= 1) and (Month <= 12) and (Day >= 1) and (Day <= 31)
    and TryEncodeDate(Year, Month, Day, Value);
end;

{ Whether S has Text at P, case not mattering: P after it where it has. }
function ScanText(const S: string; var P: Integer; const Text: string): Boolean;
begin
  Result := TextAt(S, P, Text);
  if Result then
    Inc(P, Length(Text));
end;

{ A time of S from P, as StrToTime reads it: P after it. }
function ScanTime(const S: string; var P: Integer; const Settings: TFormatSettings; out Value: TDateTime): Boolean;
var
  Hour, Minute, Second, MSec, Digits: Integer;
  Morning, Afternoon: Boolean;
begin
  Result := False;
  SkipSpaces(S, P);
  if not ScanNumber(S, P, Hour, Digits) then
    Exit;
  Minute := 0;
  Second := 0;
  MSec := 0;
  if (P <= Length(S)) and (S[P] = Settings.TimeSeparator) then
  begin
    Inc(P);
    if not ScanNumber(S, P, Minute, Digits) then
      Exit;
    if (P <= Length(S)) and (S[P] = Settings.TimeSeparator) then
    begin
      Inc(P);
      if not ScanNumber(S, P, Second, Digits) then
        Exit;
      if (P <= Length(S)) and (S[P] = Settings.DecimalSeparator) then
      begin
        Inc(P);
        if not ScanNumber(S, P, MSec, Digits) then
          Exit;
      end;
    end;
  end;
  SkipSpaces(S, P);
  Morning := ScanText(S, P, Settings.TimeAMString) or ScanText(S, P, 'AM');
  Afternoon := not Morning and (ScanText(S, P, Settings.TimePMString) or ScanText(S, P, 'PM'));
  if Morning or Afternoon then
  begin
    if (Hour < 1) or (Hour > 12) then
      Exit;
    if Morning and (Hour = 12) then
      Hour := 0
    else if Afternoon and (Hour < 12) then
      Inc(Hour, 12);
  end;
  Result := (Hour < HoursPerDay) and (Minute < MinsPerHour) and (Second < SecsPerMin) and (MSec < MSecsPerSec)
    and TryEncodeTime(Hour, Minute, Second, MSec, Value);
end;

function TryStrToDate(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean;
var
  P: Integer;
begin
  P := 1;
  Result := ScanDate(S, P, AFormatSettings, Value);
  SkipSpaces(S, P);
  Result := Result and (P > Length(S));
end;

function TryStrToDate(const S: string; out Value: TDateTime): Boolean;
begin
  Result := TryStrToDate(S, Value, FormatSettings);
end;

function StrToDate(const S: string; const AFormatSettings: TFormatSettings): TDateTime;
begin
  if not TryStrToDate(S, Result, AFormatSettings) then
    raise EConvertError.Create('''' + S + ''' is not a valid date');
end;

function StrToDate(const S: string): TDateTime;
begin
  Result := StrToDate(S, FormatSettings);
end;

function StrToDateDef(const S: string; const Default: TDateTime): TDateTime;
begin
  if not TryStrToDate(S, Result, FormatSettings) then
    Result := Default;
end;

function TryStrToTime(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean;
var
  P: Integer;
begin
  P := 1;
  Result := ScanTime(S, P, AFormatSettings, Value);
  SkipSpaces(S, P);
  Result := Result and (P > Length(S));
end;

function TryStrToTime(const S: string; out Value: TDateTime): Boolean;
begin
  Result := TryStrToTime(S, Value, FormatSettings);
end;

function StrToTime(const S: string; const AFormatSettings: TFormatSettings): TDateTime;
begin
  if not TryStrToTime(S, Result, AFormatSettings) then
    raise EConvertError.Create('''' + S + ''' is not a valid time');
end;

function StrToTime(const S: string): TDateTime;
begin
  Result := StrToTime(S, FormatSettings);
end;

function StrToTimeDef(const S: string; const Default: TDateTime): TDateTime;
begin
  if not TryStrToTime(S, Result, FormatSettings) then
    Result := Default;
end;

function TryStrToDateTime(const S: string; out Value: TDateTime; const AFormatSettings: TFormatSettings): Boolean;
var
  P: Integer;
  DatePart, TimePart: TDateTime;
begin
  P := 1;
  if not ScanDate(S, P, AFormatSettings, DatePart) then
    Exit(TryStrToTime(S, Value, AFormatSettings));
  SkipSpaces(S, P);
  if P > Length(S) then
  begin
    Value := DatePart;
    Exit(True);
  end;
  Result := ScanTime(S, P, AFormatSettings, TimePart);
  SkipSpaces(S, P);
  Result := Result and (P > Length(S));
  if Result then
    if DatePart < 0 then
      Value := DatePart - TimePart
    else
      Value := DatePart + TimePart;
end;

function TryStrToDateTime(const S: string; out Value: TDateTime): Boolean;
begin
  Result := TryStrToDateTime(S, Value, FormatSettings);
end;

function StrToDateTime(const S: string; const AFormatSettings: TFormatSettings): TDateTime;
begin
  if not TryStrToDateTime(S, Result, AFormatSettings) then
    raise EConvertError.Create('''' + S + ''' is not a valid date and time');
end;

function StrToDateTime(const S: string): TDateTime;
begin
  Result := StrToDateTime(S, FormatSettings);
end;

function StrToDateTimeDef(const S: string; const Default: TDateTime): TDateTime;
begin
  if not TryStrToDateTime(S, Result, FormatSettings) then
    Result := Default;
end;

{ The System unit's _IOErrorProc where the program uses SysUtils: the I/O error raised as EInOutError, with Delphi's
  message of its code. }
{ A Real48's overflow (System's _DoubleToReal48): EOverflow, as Delphi's floating point overflow. }
procedure RaiseOverflowError;
begin
  raise EOverflow.Create('Floating point overflow');
end;

{ A safecall method's failure that SafeCallErrorProc did not raise (System's _SafeCallError): ESafecallException, as Delphi's. }
procedure RaiseSafeCallError(ErrorCode: HRESULT);
begin
  raise ESafecallException.Create('Exception in safecall method');
end;

procedure RaiseMonitorLockError;
begin
  raise EMonitorLockException.Create('Object lock not owned');
end;

procedure RaiseInOutError(Code: Integer);
var
  Text: string;
  E: EInOutError;
begin
  case Code of
    2: Text := 'File not found';
    3: Text := 'Invalid filename';
    4: Text := 'Too many open files';
    5: Text := 'File access denied';
    100: Text := 'Read beyond end of file';
    101: Text := 'Disk full';
    106: Text := 'Invalid numeric input';
  else
    Text := 'I/O error ' + IntToStr(Code);
  end;
  E := EInOutError.Create(Text);
  E.ErrorCode := Code;
  raise E;
end;

{ The System unit's _ErrorProc where the program uses SysUtils: System's Error of a TRuntimeError's kind (its ordinal)
  raised as the exception dcc64 37.0's programs raise for it, with its message (TO-DO-PAS "Native Pascal: System Routines
  npas Lacks"); for reNone and a kind beyond them, the EInOutError of InOutRes, which it clears. }
procedure RaiseRuntimeError(Kind: Integer);
var
  Code: Integer;
begin
  case Kind of
    1: raise EOutOfMemory.Create('Out of memory');
    2: raise EInvalidPointer.Create('Invalid pointer operation');
    3: raise EDivByZero.Create('Division by zero');
    4: raise ERangeError.Create('Range check error');
    5: raise EIntOverflow.Create('Integer overflow');
    6: raise EInvalidOp.Create('Invalid floating point operation');
    7: raise EZeroDivide.Create('Floating point division by zero');
    8: raise EOverflow.Create('Floating point overflow');
    9: raise EUnderflow.Create('Floating point underflow');
    10: raise EInvalidCast.Create('Invalid class typecast');
    11: raise EAccessViolation.Create('Access violation');
    12: raise EPrivilege.Create('Privileged instruction');
    13: raise EControlC.Create('Control-C hit');
    14: raise EStackOverflow.Create('Stack overflow');
    15: raise EVariantError.Create('Invalid variant type conversion');
    16: raise EVariantError.Create('Invalid variant operation');
    17: raise EVariantError.Create('Variant method calls not supported');
    18: raise EVariantError.Create('Error creating variant or safe array');
    19: raise EVariantError.Create('Invalid argument');
    20: raise EVariantError.Create('Variant or safe array index out of bounds');
    21: raise EAssertionFailed.Create('Assertion failed');
    22: raise EExternalException.Create('External exception %x');
    23: raise EIntfCastError.Create('Interface not supported');
    24: raise ESafecallException.Create('Exception in safecall method');
    25: raise EMonitorLockException.Create('Object lock not owned');
    26: raise ENoMonitorSupportException.Create('Monitor support function not initialized');
    27: raise ENotImplemented.Create('Feature not implemented');
    28: raise EObjectDisposed.Create('Method called on disposed object');
  end;
  Code := InOutRes;
  InOutRes := 0;
  RaiseInOutError(Code);
end;

{ What TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps" adds: the routines of directories, searches, the
  environment, characters and PChar strings. }

type
  { A file's time, of 100 nanoseconds from 1601, in two halves; what FindFirstFileW and FindNextFileW find
    (WIN32_FIND_DATAW). }
  TWinFileTime = record
    Low, High: Cardinal;
  end;

  TWinFindData = record
    Attributes: Cardinal;
    CreationTime, LastAccessTime, LastWriteTime: TWinFileTime;
    SizeHigh, SizeLow: Cardinal;
    Reserved0, Reserved1: Cardinal;
    FileName: array[0..259] of Char;
    AlternateFileName: array[0..13] of Char;
  end;

{$IFDEF POSIX}
type
  PWinFindData = ^TWinFindData;
  PPosixFindState = ^TPosixFindState;
  TPosixFindState = record
    Dir: Pointer;
    DirPath: array[0..1023] of AnsiChar;
    Pattern: array[0..255] of Char;
  end;

function PosixWildcardMatch(Name, Pattern: PChar): Boolean;
begin
  if Pattern^ = #0 then
    Exit(Name^ = #0);
  if Pattern^ = '*' then
  begin
    while Pattern^ = '*' do
      Pattern := PChar(NativeUInt(Pattern) + SizeOf(Char));
    if Pattern^ = #0 then
      Exit(True);
    while Name^ <> #0 do
    begin
      if PosixWildcardMatch(Name, Pattern) then
        Exit(True);
      Name := PChar(NativeUInt(Name) + SizeOf(Char));
    end;
    Exit(False);
  end;
  if Name^ = #0 then
    Exit(False);
  if (Pattern^ = '?') or (Pattern^ = Name^) then
    Result := PosixWildcardMatch(PChar(NativeUInt(Name) + SizeOf(Char)), PChar(NativeUInt(Pattern) + SizeOf(Char)))
  else
    Result := False;
end;

function PosixFindNextInternal(State: PPosixFindState; Data: PWinFindData): LongBool;
var
  Entry: Pointer;
  EntryName: PAnsiChar;
  FullUtf8: RawByteString;
  NameStr: string;
  St: TPosixStat;
  Mode: Word;
  FileSize: UInt64;
  MtimeFt: UInt64;
  I, CopyLen: Integer;
begin
  Result := False;
  if (State = nil) or (State^.Dir = nil) then
    Exit;
  while True do
  begin
    Entry := PosixReaddir(State^.Dir);
    if Entry = nil then
    begin
      PosixErrnoPtr^ := 18;
      Exit(False);
    end;
{$IFDEF LINUX}
    EntryName := PAnsiChar(NativeUInt(Entry) + 19);
{$ELSE}
    EntryName := PAnsiChar(NativeUInt(Entry) + 21);
{$ENDIF}
    NameStr := UTF8ToUnicodeString(EntryName);
    if not PosixWildcardMatch(PChar(NameStr), @State^.Pattern[0]) then
      Continue;
    FillChar(Data^, SizeOf(TWinFindData), 0);
    CopyLen := Length(NameStr);
    if CopyLen > 259 then CopyLen := 259;
    for I := 0 to CopyLen - 1 do
      Data^.FileName[I] := NameStr[I + 1];
    Data^.FileName[CopyLen] := #0;
    FullUtf8 := RawByteString(PAnsiChar(@State^.DirPath[0])) + '/' + RawByteString(EntryName);
    if PosixStat(PAnsiChar(FullUtf8), @St[0]) = 0 then
    begin
      Mode := Word(PosixStatMode(St));
      if (Mode and $F000) = $4000 then
        Data^.Attributes := Data^.Attributes or FILE_ATTRIBUTE_DIRECTORY;
      if (Mode and $80) = 0 then
        Data^.Attributes := Data^.Attributes or faReadOnly;
      if (Length(NameStr) > 0) and (NameStr[1] = '.') and (NameStr <> '.') and (NameStr <> '..') then
        Data^.Attributes := Data^.Attributes or faHidden;
      if Data^.Attributes = 0 then
        Data^.Attributes := FILE_ATTRIBUTE_NORMAL;
{$IFDEF LINUX}
      FileSize := UInt64(PInt64(@St[48])^);
      MtimeFt := (UInt64(PInt64(@St[88])^) + UInt64(11644473600)) * UInt64(10000000);
{$ELSE}
      FileSize := UInt64(PInt64(@St[96])^);
      MtimeFt := (UInt64(PInt64(@St[48])^) + UInt64(11644473600)) * UInt64(10000000);
{$ENDIF}
      Data^.SizeLow := Cardinal(FileSize and $FFFFFFFF);
      Data^.SizeHigh := Cardinal(FileSize shr 32);
      Data^.LastWriteTime.Low := Cardinal(MtimeFt and $FFFFFFFF);
      Data^.LastWriteTime.High := Cardinal(MtimeFt shr 32);
      Data^.CreationTime := Data^.LastWriteTime;
      Data^.LastAccessTime := Data^.LastWriteTime;
    end
    else
      Data^.Attributes := FILE_ATTRIBUTE_NORMAL;
    Exit(True);
  end;
end;

function FindFirstFileW(FileName: PChar; Data: Pointer): THandle;
var
  S, DirStr, PatStr: string;
  Slash, I, Len: Integer;
  DirUtf8: RawByteString;
  DirPtr: Pointer;
  State: PPosixFindState;
begin
  S := string(FileName);
  Slash := 0;
  for I := Length(S) downto 1 do
    if S[I] = '/' then
    begin
      Slash := I;
      Break;
    end;
  if Slash > 0 then
  begin
    if Slash = 1 then DirStr := '/' else DirStr := Copy(S, 1, Slash - 1);
    PatStr := Copy(S, Slash + 1, Length(S) - Slash);
  end
  else
  begin
    DirStr := '.';
    PatStr := S;
  end;
  if (PatStr = '*.*') or (PatStr = '') then
    PatStr := '*';
  DirUtf8 := UTF8Encode(DirStr);
  DirPtr := PosixOpendir(PAnsiChar(DirUtf8));
  if DirPtr = nil then
    Exit(InvalidHandle);
  State := PPosixFindState(PosixMalloc(SizeOf(TPosixFindState)));
  if State = nil then
  begin
    PosixClosedir(DirPtr);
    Exit(InvalidHandle);
  end;
  FillChar(State^, SizeOf(TPosixFindState), 0);
  State^.Dir := DirPtr;
  Len := Length(DirUtf8);
  if Len > 1023 then Len := 1023;
  if Len > 0 then
    Move(PAnsiChar(DirUtf8)^, State^.DirPath[0], Len);
  State^.DirPath[Len] := #0;
  Len := Length(PatStr);
  if Len > 255 then Len := 255;
  for I := 0 to Len - 1 do
    State^.Pattern[I] := PatStr[I + 1];
  State^.Pattern[Len] := #0;
  if not PosixFindNextInternal(State, Data) then
  begin
    PosixClosedir(DirPtr);
    PosixFree(State);
    Exit(InvalidHandle);
  end;
  Result := THandle(NativeUInt(State));
end;

function FindNextFileW(Handle: THandle; Data: Pointer): LongBool;
begin
  Result := PosixFindNextInternal(PPosixFindState(NativeUInt(Handle)), Data);
end;

function WinFindClose(Handle: THandle): LongBool;
var
  State: PPosixFindState;
begin
  State := PPosixFindState(NativeUInt(Handle));
  if State <> nil then
  begin
    if State^.Dir <> nil then
      PosixClosedir(State^.Dir);
    PosixFree(State);
  end;
  Result := True;
end;

function FileTimeToLocalFileTime(FileTime, LocalTime: Pointer): LongBool;
begin
  Move(FileTime^, LocalTime^, SizeOf(TWinFileTime));
  Result := True;
end;

type
  PWinFileTime = ^TWinFileTime;

function FileTimeToDosDateTime(FileTime: Pointer; Date, Time: PWord): LongBool;
var
  Ft: PWinFileTime;
  Ticks, UnixSec: Int64;
  Tm: TPosixTm;
  Y: Integer;
begin
  Ft := FileTime;
  Ticks := (Int64(Ft^.High) shl 32) or Int64(Ft^.Low);
  UnixSec := (Ticks div 10000000) - Int64(11644473600);
  FillChar(Tm, SizeOf(Tm), 0);
  PosixLocaltimeR(@UnixSec, @Tm);
  Y := Tm.Year + 1900 - 1980;
  if Y < 0 then Y := 0;
  Date^ := Word((Y shl 9) or ((Tm.Mon + 1) shl 5) or Tm.MDay);
  Time^ := Word((Tm.Hour shl 11) or (Tm.Min shl 5) or (Tm.Sec shr 1));
  Result := True;
end;

function GetEnvironmentVariableW(Name, Buffer: PChar; Size: Cardinal): Cardinal;
var
  KeyUtf8: RawByteString;
  ValPtr: PAnsiChar;
  ValStr: string;
begin
  KeyUtf8 := PosixUtf8FromWide(Name);
  ValPtr := PosixGetenv(PAnsiChar(KeyUtf8));
  if ValPtr = nil then
    Exit(0);
  ValStr := UTF8ToUnicodeString(ValPtr);
  Result := PosixCopyWide(ValStr, Buffer, Size);
end;

procedure WinSleep(Milliseconds: Cardinal);
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := Milliseconds div 1000;
  Ts.Nsec := Int64(Milliseconds mod 1000) * 1000000;
  PosixNanosleep(@Ts, nil);
end;
{$ELSE}
function FindFirstFileW(FileName: PChar; Data: Pointer): THandle; stdcall; external 'kernel32.dll' name 'FindFirstFileW';
function FindNextFileW(Handle: THandle; Data: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'FindNextFileW';
function WinFindClose(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'FindClose';
function FileTimeToLocalFileTime(FileTime, LocalTime: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'FileTimeToLocalFileTime';
function FileTimeToDosDateTime(FileTime: Pointer; Date, Time: PWord): LongBool; stdcall; external 'kernel32.dll' name 'FileTimeToDosDateTime';
function GetEnvironmentVariableW(Name, Buffer: PChar; Size: Cardinal): Cardinal; stdcall; external 'kernel32.dll' name 'GetEnvironmentVariableW';
procedure WinSleep(Milliseconds: Cardinal); stdcall; external 'kernel32.dll' name 'Sleep';
{$ENDIF}

function ForceDirectories(Dir: string): Boolean;
var
  Parent: string;
begin
  if Dir = '' then
    raise EInOutError.Create('Unable to create directory');
  Dir := ExcludeTrailingPathDelimiter(Dir);
  if DirectoryExists(Dir) then
    Exit(True);
  Parent := ExtractFileDir(Dir);
  Result := ((Parent = '') or (Parent = Dir) or ForceDirectories(Parent)) and (CreateDir(Dir) or DirectoryExists(Dir));
end;

function IncludeTrailingBackslash(const S: string): string;
begin
  Result := IncludeTrailingPathDelimiter(S);
end;

function ExcludeTrailingBackslash(const S: string): string;
begin
  Result := ExcludeTrailingPathDelimiter(S);
end;

{ The search's file Data, given to F, where it has none of the attributes the search passes over; else the next that
  has none, or Windows' error code where there is no more. }
function FindMatching(var F: TSearchRec; var Data: TWinFindData): Integer;
var
  Local: TWinFileTime;
  DosDate, DosTime: Word;
  Ticks: Int64;
begin
  while Integer(Data.Attributes) and F.ExcludeAttr <> 0 do
    if not FindNextFileW(F.FindHandle, @Data) then
      Exit(GetLastError);
  FileTimeToLocalFileTime(@Data.LastWriteTime, @Local);
  FileTimeToDosDateTime(@Local, @DosDate, @DosTime);
  F.Time := Integer(Cardinal(DosDate) shl 16 or DosTime);
  // 864000000000 of 100 nanoseconds a day, 109205 days from 1601-01-01 to TDateTime's 0, 1899-12-30.
  Ticks := Int64(Local.High) shl 32 or Local.Low;
  F.TimeStamp := Ticks / 864000000000 - 109205;
  F.Size := Int64(Data.SizeHigh) shl 32 or Data.SizeLow;
  F.Attr := Integer(Data.Attributes);
  F.Name := StrPas(PChar(@Data.FileName[0]));
  Result := 0;
end;

function FindFirst(const Path: string; Attr: Integer; var F: TSearchRec): Integer;
var
  Name: string;
  Data: TWinFindData;
begin
  F.ExcludeAttr := not Attr and (faHidden or faSysFile or faDirectory);
  Name := NullEnded(Path);
  F.FindHandle := FindFirstFileW(PChar(Name), @Data);
  if F.FindHandle = InvalidHandle then
    Exit(GetLastError);
  Result := FindMatching(F, Data);
  if Result <> 0 then
    FindClose(F);
end;

function FindNext(var F: TSearchRec): Integer;
var
  Data: TWinFindData;
begin
  if FindNextFileW(F.FindHandle, @Data) then
    Result := FindMatching(F, Data)
  else
    Result := GetLastError;
end;

procedure FindClose(var F: TSearchRec);
begin
  if F.FindHandle <> InvalidHandle then
  begin
    WinFindClose(F.FindHandle);
    F.FindHandle := InvalidHandle;
  end;
end;

function GetEnvironmentVariable(const Name: string): string;
var
  Key: string;
  Chars: array of Char;
  Count: Cardinal;
begin
  Result := '';
  Key := NullEnded(Name);
  Count := GetEnvironmentVariableW(PChar(Key), nil, 0);
  if Count = 0 then
    Exit;
  SetLength(Chars, Count);
  Count := GetEnvironmentVariableW(PChar(Key), @Chars[0], Count);
  SetString(Result, PChar(@Chars[0]), Count);
end;

procedure Sleep(Milliseconds: Cardinal);
begin
  WinSleep(Milliseconds);
end;

function CharInSet(C: AnsiChar; const CharSet: TSysCharSet): Boolean;
begin
  Result := C in CharSet;
end;

function CharInSet(C: WideChar; const CharSet: TSysCharSet): Boolean;
begin
  Result := (Ord(C) <= $FF) and (AnsiChar(Ord(C)) in CharSet);
end;

function AnsiPos(const Substr, S: string): Integer;
begin
  Result := Pos(Substr, S);
end;

function CompareMem(P1, P2: Pointer; Length: Integer): Boolean;
var
  A, B: PAnsiChar;
  I: Integer;
begin
  A := P1;
  B := P2;
  for I := 0 to Length - 1 do
    if A[I] <> B[I] then
      Exit(False);
  Result := True;
end;

function StrLen(const Str: PChar): Cardinal;
begin
  Result := 0;
  while Str[Result] <> #0 do
    Inc(Result);
end;

function StrLen(const Str: PAnsiChar): Cardinal;
begin
  Result := 0;
  while Str[Result] <> #0 do
    Inc(Result);
end;

function StrEnd(const Str: PChar): PChar;
begin
  Result := @Str[StrLen(Str)];
end;

function StrMove(Dest: PChar; const Source: PChar; Count: Cardinal): PChar;
var
  I: Integer;
begin
  // Backwards where Dest is after Source, so that an overlap is copied before it is written over.
  if NativeUInt(Dest) > NativeUInt(Source) then
    for I := Integer(Count) - 1 downto 0 do
      Dest[I] := Source[I]
  else
    for I := 0 to Integer(Count) - 1 do
      Dest[I] := Source[I];
  Result := Dest;
end;

function StrCopy(Dest: PChar; const Source: PChar): PChar;
begin
  Result := StrMove(Dest, Source, StrLen(Source) + 1);
end;

function StrECopy(Dest: PChar; const Source: PChar): PChar;
var
  Count: Cardinal;
begin
  Count := StrLen(Source);
  StrMove(Dest, Source, Count + 1);
  Result := @Dest[Count];
end;

function StrLCopy(Dest: PChar; const Source: PChar; MaxLen: Cardinal): PChar;
var
  Count: Cardinal;
begin
  Count := 0;
  while (Count < MaxLen) and (Source[Count] <> #0) do
    Inc(Count);
  StrMove(Dest, Source, Count);
  Dest[Count] := #0;
  Result := Dest;
end;

function StrPCopy(Dest: PChar; const Source: string): PChar;
begin
  Result := StrPLCopy(Dest, Source, Length(Source));
end;

function StrPLCopy(Dest: PChar; const Source: string; MaxLen: Cardinal): PChar;
var
  Count, I: Integer;
begin
  Count := Length(Source);
  if Cardinal(Count) > MaxLen then
    Count := MaxLen;
  for I := 0 to Count - 1 do
    Dest[I] := Source[I + 1];
  Dest[Count] := #0;
  Result := Dest;
end;

function StrCat(Dest: PChar; const Source: PChar): PChar;
begin
  StrCopy(StrEnd(Dest), Source);
  Result := Dest;
end;

function StrLCat(Dest: PChar; const Source: PChar; MaxLen: Cardinal): PChar;
var
  Count: Cardinal;
begin
  Count := StrLen(Dest);
  if Count < MaxLen then
    StrLCopy(@Dest[Count], Source, MaxLen - Count);
  Result := Dest;
end;

{ A character's capital where it is a letter of a to z. }
function AsciiUpper(C: Char): Char;
begin
  if (C >= 'a') and (C <= 'z') then
    Result := Chr(Ord(C) - 32)
  else
    Result := C;
end;

{ The order of at most MaxLen characters of two strings, the letters of a to z as their capitals where Fold. }
function CompareChars(const Str1, Str2: PChar; MaxLen: Cardinal; Fold: Boolean): Integer;
var
  I: Cardinal;
  A, B: Char;
begin
  I := 0;
  while I < MaxLen do
  begin
    A := Str1[I];
    B := Str2[I];
    if Fold then
    begin
      A := AsciiUpper(A);
      B := AsciiUpper(B);
    end;
    if (A <> B) or (A = #0) then
      Exit(Ord(A) - Ord(B));
    Inc(I);
  end;
  Result := 0;
end;

function StrComp(const Str1, Str2: PChar): Integer;
begin
  Result := CompareChars(Str1, Str2, High(Cardinal), False);
end;

function StrIComp(const Str1, Str2: PChar): Integer;
begin
  Result := CompareChars(Str1, Str2, High(Cardinal), True);
end;

function StrLComp(const Str1, Str2: PChar; MaxLen: Cardinal): Integer;
begin
  Result := CompareChars(Str1, Str2, MaxLen, False);
end;

function StrLIComp(const Str1, Str2: PChar; MaxLen: Cardinal): Integer;
begin
  Result := CompareChars(Str1, Str2, MaxLen, True);
end;

function StrScan(const Str: PChar; Chr: Char): PChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> Chr do
  begin
    if Str[I] = #0 then
      Exit(nil);
    Inc(I);
  end;
  Result := @Str[I];
end;

function StrRScan(const Str: PChar; Chr: Char): PChar;
var
  I, Found: Integer;
begin
  Found := -1;
  I := 0;
  repeat
    if Str[I] = Chr then
      Found := I;
    if Str[I] = #0 then
      Break;
    Inc(I);
  until False;
  if Found < 0 then
    Result := nil
  else
    Result := @Str[Found];
end;

function StrPos(const Str1, Str2: PChar): PChar;
var
  I, J: Integer;
begin
  Result := nil;
  if (Str1 = nil) or (Str2 = nil) or (Str2[0] = #0) then
    Exit;
  I := 0;
  while Str1[I] <> #0 do
  begin
    J := 0;
    while (Str2[J] <> #0) and (Str1[I + J] = Str2[J]) do
      Inc(J);
    if Str2[J] = #0 then
      Exit(@Str1[I]);
    Inc(I);
  end;
end;

function StrUpper(Str: PChar): PChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> #0 do
  begin
    Str[I] := AsciiUpper(Str[I]);
    Inc(I);
  end;
  Result := Str;
end;

function StrLower(Str: PChar): PChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> #0 do
  begin
    if (Str[I] >= 'A') and (Str[I] <= 'Z') then
      Str[I] := Chr(Ord(Str[I]) + 32);
    Inc(I);
  end;
  Result := Str;
end;

function StrPas(const Str: PChar): string;
begin
  Result := Str;
end;

{ A buffer of StrAlloc's: its Size, a Cardinal, before its characters. }
function StrAlloc(Size: Cardinal): PChar;
var
  Block: Pointer;
begin
  GetMem(Block, SizeOf(Cardinal) + Size * SizeOf(Char));
  PCardinal(Block)^ := Size;
  Result := PChar(NativeUInt(Block) + SizeOf(Cardinal));
end;

function StrBufSize(const Str: PChar): Cardinal;
begin
  Result := PCardinal(NativeUInt(Str) - SizeOf(Cardinal))^;
end;

function StrNew(const Str: PChar): PChar;
var
  Size: Cardinal;
begin
  if Str = nil then
    Exit(nil);
  Size := StrLen(Str) + 1;
  Result := StrMove(StrAlloc(Size), Str, Size);
end;

procedure StrDispose(Str: PChar);
begin
  if Str <> nil then
    FreeMem(Pointer(NativeUInt(Str) - SizeOf(Cardinal)));
end;

{ TStringBuilder (TO-DO-PAS "Native Pascal: SysUtils' TStringBuilder"); its errors as Delphi 13's (TO-DO-PAS "Native
  Pascal: TStringBuilder's Range Errors as Delphi 13's"), all ERangeErrors, from probes of dcc64 37.0: an index outside
  the text ListIndexErrorMsg's text with the builder's class name and the range the method checks, a negative
  argument's 'Parameter %s cannot be a negative value', a character array or a string too short for the part asked
  'Input buffer exceeded for %s = %d, %s = %d', a capacity 'List capacity out of bounds (%d)'. }

const
  BuilderCapacity = 16;

procedure BuilderIndexError(Builder: TStringBuilder; Index, MaxIndex: Integer);
begin
  raise ERangeError.Create(ListIndexErrorMsg(Index, MaxIndex, Builder));
end;

procedure BuilderNegativeError(const Name: string);
begin
  raise ERangeError.CreateFmt('Parameter %s cannot be a negative value', [Name]);
end;

procedure BuilderBufferError(const IndexName: string; Index: Integer; const CountName: string; Count: Integer);
begin
  raise ERangeError.CreateFmt('Input buffer exceeded for %s = %d, %s = %d', [IndexName, Index, CountName, Count]);
end;

procedure BuilderCapacityError(Capacity: Integer);
begin
  raise ERangeError.CreateFmt('List capacity out of bounds (%d)', [Capacity]);
end;

constructor TStringBuilder.Create;
begin
  Create(BuilderCapacity, MaxInt);
end;

constructor TStringBuilder.Create(ACapacity: Integer);
begin
  Create(ACapacity, MaxInt);
end;

constructor TStringBuilder.Create(const Value: string);
begin
  Create(BuilderCapacity, MaxInt);
  Append(Value);
end;

constructor TStringBuilder.Create(ACapacity, AMaxCapacity: Integer);
begin
  inherited Create;
  if AMaxCapacity <= 0 then
    raise ERangeError.Create('Range check error');
  FMaxCapacity := AMaxCapacity;
  if (ACapacity < 0) or (ACapacity > AMaxCapacity) then
    BuilderCapacityError(ACapacity);
  System.SetLength(FData, ACapacity);
end;

constructor TStringBuilder.Create(const Value: string; ACapacity: Integer);
begin
  Create(ACapacity, MaxInt);
  Append(Value);
end;

{ Value's part as Copy takes it, so that no index or length is an error, as dcc64 37.0's. }
constructor TStringBuilder.Create(const Value: string; StartIndex, Length, ACapacity: Integer);
begin
  Create(ACapacity, MaxInt);
  Append(System.Copy(Value, StartIndex + 1, Length));
end;

function TStringBuilder.GetCapacity: Integer;
begin
  Result := System.Length(FData);
end;

procedure TStringBuilder.SetCapacity(Value: Integer);
begin
  if (Value < FLength) or (Value > FMaxCapacity) then
    BuilderCapacityError(Value);
  System.SetLength(FData, Value);
end;

{ Room for Needed characters: the capacity grown by half, or to twice Needed where that is more, at most MaxCapacity. }
procedure TStringBuilder.Grow(Needed: Integer);
var
  Grown: Int64;
begin
  if Needed <= System.Length(FData) then
    Exit;
  if Needed > FMaxCapacity then
    BuilderCapacityError(Needed);
  Grown := Int64(System.Length(FData)) * 3 div 2;
  if Grown < Needed then
    Grown := Int64(Needed) * 2;
  if Grown > FMaxCapacity then
    Grown := FMaxCapacity;
  System.SetLength(FData, Grown);
end;

function TStringBuilder.GetChars(Index: Integer): Char;
begin
  if Index < 0 then
    BuilderNegativeError('Index');
  if Index >= FLength then
    BuilderIndexError(Self, Index, FLength - 1);
  Result := FData[Index];
end;

procedure TStringBuilder.SetChars(Index: Integer; Value: Char);
begin
  if Index < 0 then
    BuilderNegativeError('Index');
  if Index >= FLength then
    BuilderIndexError(Self, Index, FLength - 1);
  FData[Index] := Value;
end;

{ The characters past the length kept, as dcc64 37.0 keeps them: a Length set beyond the text shows what the buffer held
  there ('abcdef', Length 2, Length 6 is 'abcdef' again); the buffer's characters never written are #0s, where Delphi's
  are what its memory held. }
procedure TStringBuilder.SetLength(Value: Integer);
begin
  if Value < 0 then
    BuilderNegativeError('Value');
  Grow(Value);
  FLength := Value;
end;

{ Value's characters put at Index, those from Index moved after them. }
procedure TStringBuilder.Place(Index: Integer; const Value: string);
var
  Count, I: Integer;
begin
  if (Index < 0) or (Index > FLength) then
    BuilderIndexError(Self, Index, FLength);
  Count := System.Length(Value);
  if Count = 0 then
    Exit;
  Grow(FLength + Count);
  for I := FLength - 1 downto Index do
    FData[I + Count] := FData[I];
  for I := 1 to Count do
    FData[Index + I - 1] := Value[I];
  Inc(FLength, Count);
end;

{ CharCount characters of Value from StartIndex, which its caller has checked; none where CharCount is not above 0. }
function CharsText(const Value: TCharArray; StartIndex, CharCount: Integer): string;
var
  I: Integer;
begin
  if CharCount <= 0 then
    Exit('');
  System.SetLength(Result, CharCount);
  for I := 1 to CharCount do
    Result[I] := Value[StartIndex + I - 1];
end;

{ A character array's text up to its first #0. }
function CharsUntilNull(const Value: TCharArray): string;
var
  Count: Integer;
begin
  Count := 0;
  while (Count < System.Length(Value)) and (Value[Count] <> #0) do
    Inc(Count);
  Result := CharsText(Value, 0, Count);
end;

{ Beyond MaxCapacity, the error names MaxCapacity, as dcc64 37.0's Append does (Insert names the length needed). }
function TStringBuilder.Append(const Value: string): TStringBuilder;
begin
  if Int64(FLength) + System.Length(Value) > FMaxCapacity then
    BuilderCapacityError(FMaxCapacity);
  Place(FLength, Value);
  Result := Self;
end;

function TStringBuilder.Append(const Value: Boolean): TStringBuilder;
begin
  Result := Append(BoolToStr(Value, True));
end;

function TStringBuilder.Append(const Value: Byte): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: Char): TStringBuilder;
begin
  if FLength >= FMaxCapacity then
    BuilderCapacityError(FMaxCapacity);
  Grow(FLength + 1);
  FData[FLength] := Value;
  Inc(FLength);
  Result := Self;
end;

function TStringBuilder.Append(const Value: Currency): TStringBuilder;
begin
  Result := Append(CurrToStr(Value));
end;

function TStringBuilder.Append(const Value: Double): TStringBuilder;
begin
  Result := Append(FloatToStr(Value));
end;

{ An Extended's text, as Delphi's overload of it, which a real constant takes before the Double's, Single's and
  Currency's (SB.Append(0.1); TO-DO-PAS "Native Pascal: A Real Constant and a Generic Class's Self Among Overloads, as
  dcc64"). }
function TStringBuilder.Append(const Value: Extended): TStringBuilder;
begin
  Result := Append(FloatToStr(Value));
end;

function TStringBuilder.Append(const Value: SmallInt): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: Integer): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: Int64): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: TObject): TStringBuilder;
begin
  Result := Append(Value.ToString);
end;

function TStringBuilder.Append(const Value: ShortInt): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: Single): TStringBuilder;
begin
  Result := Append(FloatToStr(Value));
end;

function TStringBuilder.Append(const Value: UInt64): TStringBuilder;
begin
  Result := Append(UIntToStr(Value));
end;

function TStringBuilder.Append(const Value: TCharArray): TStringBuilder;
begin
  Result := Append(CharsUntilNull(Value));
end;

function TStringBuilder.Append(const Value: Word): TStringBuilder;
begin
  Result := Append(IntToStr(Value));
end;

function TStringBuilder.Append(const Value: Cardinal): TStringBuilder;
begin
  Result := Append(UIntToStr(Value));
end;

function TStringBuilder.Append(const Value: Char; RepeatCount: Integer): TStringBuilder;
begin
  Result := Append(StringOfChar(Value, RepeatCount));
end;

{ A negative Count takes the rest of Value; a part past Value's end appends nothing. The range an error gives is up to
  Value's length less Count, as dcc64 37.0's. }
function TStringBuilder.Append(const Value: string; StartIndex: Integer; Count: Integer): TStringBuilder;
begin
  if Count < 0 then
    Count := System.Length(Value) - StartIndex;
  if (StartIndex < 0) or (Int64(StartIndex) + Count > System.Length(Value)) then
    BuilderIndexError(Self, StartIndex, System.Length(Value) - Count);
  Result := Append(System.Copy(Value, StartIndex + 1, Count));
end;

{ A negative CharCount appends nothing; the range an error gives is up to Value's length less CharCount. }
function TStringBuilder.Append(const Value: TCharArray; StartIndex, CharCount: Integer): TStringBuilder;
begin
  if (StartIndex < 0) or (Int64(StartIndex) + CharCount > System.Length(Value)) then
    BuilderIndexError(Self, StartIndex, System.Length(Value) - CharCount);
  Result := Append(CharsText(Value, StartIndex, CharCount));
end;

function TStringBuilder.AppendFormat(const Format: string; const Args: array of const): TStringBuilder;
begin
  Result := Append(System.SysUtils.Format(Format, Args));
end;

function TStringBuilder.AppendLine: TStringBuilder;
begin
  Result := Append(sLineBreak);
end;

function TStringBuilder.AppendLine(const Value: string): TStringBuilder;
begin
  Result := Append(Value).Append(sLineBreak);
end;

{ The capacity back to 16, an error where MaxCapacity is less, as dcc64 37.0's. }
procedure TStringBuilder.Clear;
begin
  FLength := 0;
  SetCapacity(BuilderCapacity);
end;

{ The destination checked first, then, where Count is above 0, the builder's characters. }
procedure TStringBuilder.CopyTo(SourceIndex: Integer; const Destination: TCharArray; DestinationIndex, Count: Integer);
var
  I: Integer;
begin
  if Count < 0 then
    BuilderNegativeError('Count');
  if DestinationIndex < 0 then
    BuilderNegativeError('DestinationIndex');
  if Int64(DestinationIndex) + Count > System.Length(Destination) then
    BuilderBufferError('DestinationIndex', DestinationIndex, 'Count', Count);
  if Count = 0 then
    Exit;
  if SourceIndex < 0 then
    BuilderIndexError(Self, SourceIndex, FLength - 1);
  if Int64(SourceIndex) + Count > FLength then
    BuilderIndexError(Self, SourceIndex + Count - 1, FLength - 1);
  for I := 0 to Count - 1 do
    Destination[DestinationIndex + I] := FData[SourceIndex + I];
end;

function TStringBuilder.EnsureCapacity(ACapacity: Integer): Integer;
begin
  if (ACapacity < 0) or (ACapacity > FMaxCapacity) then
    BuilderIndexError(Self, ACapacity, FMaxCapacity);
  if ACapacity > System.Length(FData) then
    SetCapacity(ACapacity);
  Result := System.Length(FData);
end;

function TStringBuilder.Equals(StringBuilder: TStringBuilder): Boolean;
var
  I: Integer;
begin
  Result := (StringBuilder <> nil) and (StringBuilder.FLength = FLength) and (StringBuilder.FMaxCapacity = FMaxCapacity);
  if Result then
    for I := 0 to FLength - 1 do
      if FData[I] <> StringBuilder.FData[I] then
        Exit(False);
end;

function TStringBuilder.Insert(Index: Integer; const Value: string): TStringBuilder;
begin
  Place(Index, Value);
  Result := Self;
end;

function TStringBuilder.Insert(Index: Integer; const Value: Boolean): TStringBuilder;
begin
  Result := Insert(Index, BoolToStr(Value, True));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Byte): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Char): TStringBuilder;
begin
  Result := Insert(Index, string(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Currency): TStringBuilder;
begin
  Result := Insert(Index, CurrToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Double): TStringBuilder;
begin
  Result := Insert(Index, FloatToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Extended): TStringBuilder;
begin
  Result := Insert(Index, FloatToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: SmallInt): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Integer): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Int64): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: TObject): TStringBuilder;
begin
  Result := Insert(Index, Value.ToString);
end;

function TStringBuilder.Insert(Index: Integer; const Value: ShortInt): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Single): TStringBuilder;
begin
  Result := Insert(Index, FloatToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: UInt64): TStringBuilder;
begin
  Result := Insert(Index, UIntToStr(Value));
end;

{ The whole array, its #0s too, where Append stops at the first #0, as dcc64 37.0's. }
function TStringBuilder.Insert(Index: Integer; const Value: TCharArray): TStringBuilder;
begin
  Result := Insert(Index, CharsText(Value, 0, System.Length(Value)));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Word): TStringBuilder;
begin
  Result := Insert(Index, IntToStr(Value));
end;

function TStringBuilder.Insert(Index: Integer; const Value: Cardinal): TStringBuilder;
begin
  Result := Insert(Index, UIntToStr(Value));
end;

{ Count copies of Value at Index. }
function TStringBuilder.Insert(Index: Integer; const Value: string; Count: Integer): TStringBuilder;
var
  Text: string;
  I: Integer;
begin
  Result := Self;
  if Count <= 0 then
    Exit;
  Text := '';
  for I := 1 to Count do
    Text := Text + Value;
  Result := Insert(Index, Text);
end;

{ Index checked first, then the part of Value. }
function TStringBuilder.Insert(Index: Integer; const Value: TCharArray; StartIndex, CharCount: Integer): TStringBuilder;
begin
  if (Index < 0) or (Index > FLength) then
    BuilderIndexError(Self, Index, FLength);
  if StartIndex < 0 then
    BuilderNegativeError('StartIndex');
  if CharCount < 0 then
    BuilderNegativeError('CharCount');
  if Int64(StartIndex) + CharCount > System.Length(Value) then
    BuilderBufferError('StartIndex', StartIndex, 'CharCount', CharCount);
  Result := Insert(Index, CharsText(Value, StartIndex, CharCount));
end;

{ The Count characters of Builder from StartIndex checked, as Remove, Replace and ToString check them: the range an error
  gives is the builder's, the index the part's last. }
procedure CheckBuilderPart(Builder: TStringBuilder; StartIndex, Count: Integer; const CountName: string);
begin
  if StartIndex < 0 then
    BuilderNegativeError('StartIndex');
  if Count < 0 then
    BuilderNegativeError(CountName);
  if Int64(StartIndex) + Count > Builder.Length then
    BuilderIndexError(Builder, StartIndex + Count - 1, Builder.Length - 1);
end;

{ Nothing checked where RemLength is 0, as dcc64 37.0's; the capacity halved, once, where the length left is at most a
  quarter of it (Remove(0, 2) of 6 characters in 16 leaves 8, of 1 in 1 leaves 0), the characters moved leaving their
  old places' as they were, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TStringBuilder's Remove Capacity and Length
  Padding as dcc64's"). }
function TStringBuilder.Remove(StartIndex, RemLength: Integer): TStringBuilder;
var
  I: Integer;
begin
  Result := Self;
  if RemLength = 0 then
    Exit;
  CheckBuilderPart(Self, StartIndex, RemLength, 'RemLength');
  for I := StartIndex + RemLength to FLength - 1 do
    FData[I - RemLength] := FData[I];
  Dec(FLength, RemLength);
  if FLength <= System.Length(FData) div 4 then
    System.SetLength(FData, System.Length(FData) div 2);
end;

function TStringBuilder.Replace(const OldChar, NewChar: Char): TStringBuilder;
begin
  Result := Replace(OldChar, NewChar, 0, FLength);
end;

function TStringBuilder.Replace(const OldValue, NewValue: string): TStringBuilder;
begin
  Result := Replace(OldValue, NewValue, 0, FLength);
end;

{ Nothing checked where Count is 0, as dcc64 37.0's. }
function TStringBuilder.Replace(const OldChar, NewChar: Char; StartIndex, Count: Integer): TStringBuilder;
var
  I: Integer;
begin
  Result := Self;
  if Count = 0 then
    Exit;
  CheckBuilderPart(Self, StartIndex, Count, 'Count');
  for I := StartIndex to StartIndex + Count - 1 do
    if FData[I] = OldChar then
      FData[I] := NewChar;
end;

{ Each OldValue that lies whole in the Count characters from StartIndex, from the left, replaced by NewValue. Nothing
  checked where Count is 0; one character by one replaced as characters are, with their errors; a part past the end
  'Input buffer exceeded', as dcc64 37.0's. An empty OldValue replaces nothing (dcc64's reads through nil). The
  capacity never shrinks, as dcc64's (Replace('abcdef', 'x') of 'abcdef' in 16 keeps 16), where Remove's halves. }
function TStringBuilder.Replace(const OldValue, NewValue: string; StartIndex, Count: Integer): TStringBuilder;
var
  I, J, Last: Integer;
  Found: Boolean;
begin
  Result := Self;
  if Count = 0 then
    Exit;
  if StartIndex < 0 then
    BuilderNegativeError('StartIndex');
  if Count < 0 then
    BuilderNegativeError('Count');
  if (System.Length(OldValue) = 1) and (System.Length(NewValue) = 1) then
    Exit(Replace(OldValue[1], NewValue[1], StartIndex, Count));
  if Int64(StartIndex) + Count > FLength then
    BuilderBufferError('StartIndex', StartIndex, 'Count', Count);
  if OldValue = '' then
    Exit;
  I := StartIndex;
  Last := StartIndex + Count - System.Length(OldValue);
  while I <= Last do
  begin
    Found := True;
    for J := 1 to System.Length(OldValue) do
      if FData[I + J - 1] <> OldValue[J] then
      begin
        Found := False;
        Break;
      end;
    if Found then
    begin
      for J := I + System.Length(OldValue) to FLength - 1 do
        FData[J - System.Length(OldValue)] := FData[J];
      Dec(FLength, System.Length(OldValue));
      Place(I, NewValue);
      Inc(I, System.Length(NewValue));
      Inc(Last, System.Length(NewValue) - System.Length(OldValue));
    end
    else
      Inc(I);
  end;
end;

function TStringBuilder.ToString: string;
begin
  Result := ToString(0, FLength);
end;

function TStringBuilder.ToString(UpdateCapacity: Boolean): string;
begin
  Result := ToString(0, FLength);
  if UpdateCapacity then
    System.SetLength(FData, FLength);
end;

function TStringBuilder.ToString(StartIndex, StrLength: Integer): string;
var
  I: Integer;
begin
  if StrLength = 0 then
    Exit('');
  CheckBuilderPart(Self, StartIndex, StrLength, 'StrLength');
  System.SetLength(Result, StrLength);
  for I := 1 to StrLength do
    Result[I] := FData[StartIndex + I - 1];
end;

{ The synchronizers of readers and writers: their state under a slim reader/writer lock, held exclusively, waits on a
  condition variable with it, every waiter woken at a change. }

{$IFDEF POSIX}
procedure InitializeSRWLock(Lock: Pointer);
begin
  PCardinal(Lock)^ := 0;
end;

procedure AcquireSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockLock(PCardinal(Lock));
end;

procedure ReleaseSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockUnlock(PCardinal(Lock));
end;

procedure InitializeConditionVariable(Variable: Pointer);
begin
  PCardinal(Variable)^ := 0;
end;

function SleepConditionVariableSRW(Variable, Lock: Pointer; Milliseconds: Cardinal; Flags: Cardinal): LongBool;
var
  Gen: Cardinal;
  Ts: TPosixTimespec;
begin
  Gen := AtomicCmpExchange(PCardinal(Variable)^, 0, 0);
  PosixUnfairLockUnlock(PCardinal(Lock));
  Ts.Sec := 0;
  Ts.Nsec := 1000000;
  if AtomicCmpExchange(PCardinal(Variable)^, 0, 0) = Gen then
    PosixNanosleep(@Ts, nil);
  PosixUnfairLockLock(PCardinal(Lock));
  Result := True;
end;

procedure WakeAllConditionVariable(Variable: Pointer);
begin
  AtomicIncrement(PCardinal(Variable)^);
end;

function SyncThreadId: Cardinal;
begin
  Result := Cardinal(NativeUInt(PosixPthreadSelf) and $FFFFFFFF);
end;
{$ELSE}
procedure InitializeSRWLock(Lock: Pointer); stdcall; external 'kernel32.dll' name 'InitializeSRWLock';
procedure AcquireSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'AcquireSRWLockExclusive';
procedure ReleaseSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'ReleaseSRWLockExclusive';
procedure InitializeConditionVariable(Variable: Pointer); stdcall; external 'kernel32.dll' name 'InitializeConditionVariable';
function SleepConditionVariableSRW(Variable, Lock: Pointer; Milliseconds: Cardinal; Flags: Cardinal): LongBool; stdcall;
  external 'kernel32.dll' name 'SleepConditionVariableSRW';
procedure WakeAllConditionVariable(Variable: Pointer); stdcall; external 'kernel32.dll' name 'WakeAllConditionVariable';
function SyncThreadId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentThreadId';
{$ENDIF}

constructor TMultiReadExclusiveWriteSynchronizer.Create;
begin
  inherited Create;
  InitializeSRWLock(@FLock);
  InitializeConditionVariable(@FChanged);
end;

{ The thread's reads, the lock held: their index, -1 for none unless Add. }
function TMultiReadExclusiveWriteSynchronizer.ReadsOf(Thread: Cardinal; Add: Boolean): Integer;
var
  I: Integer;
begin
  Result := -1;
  for I := 0 to High(FReads) do
    if FReads[I].Thread = Thread then
      Result := I;
  if (Result < 0) and Add then
  begin
    Result := Length(FReads);
    SetLength(FReads, Result + 1);
    FReads[Result].Thread := Thread;
    FReads[Result].Count := 0;
    FReads[Result].Counted := 0;
  end;
end;

procedure TMultiReadExclusiveWriteSynchronizer.BeginRead;
var
  Me: Cardinal;
  Mine: Integer;
begin
  Me := SyncThreadId;
  AcquireSRWLockExclusive(@FLock);
  Mine := ReadsOf(Me, True);
  if (FWriter <> Me) and (FReads[Mine].Count = 0) then
    while (FWriter <> 0) or (FWaitingWriters > 0) do
      SleepConditionVariableSRW(@FChanged, @FLock, INFINITE, 0);
  Mine := ReadsOf(Me, True);
  Inc(FReads[Mine].Count);
  if FWriter <> Me then
  begin
    Inc(FReads[Mine].Counted);
    Inc(FReaders);
  end;
  ReleaseSRWLockExclusive(@FLock);
end;

procedure TMultiReadExclusiveWriteSynchronizer.EndRead;
var
  Mine: Integer;
begin
  AcquireSRWLockExclusive(@FLock);
  Mine := ReadsOf(SyncThreadId, False);
  if (Mine >= 0) and (FReads[Mine].Count > 0) then
  begin
    Dec(FReads[Mine].Count);
    if FReads[Mine].Counted > FReads[Mine].Count then
    begin
      Dec(FReads[Mine].Counted);
      Dec(FReaders);
      if FReaders = 0 then
        WakeAllConditionVariable(@FChanged);
    end;
  end;
  ReleaseSRWLockExclusive(@FLock);
end;

function TMultiReadExclusiveWriteSynchronizer.BeginWrite: Boolean;
var
  Me, Seen, Ticket: Cardinal;
  Mine: Integer;
begin
  Me := SyncThreadId;
  AcquireSRWLockExclusive(@FLock);
  if FWriter = Me then
  begin
    Inc(FWriteDepth);
    Result := True;
  end
  else
  begin
    Seen := FRevision;
    { Its own reads given up while it writes. }
    Mine := ReadsOf(Me, False);
    if (Mine >= 0) and (FReads[Mine].Counted > 0) then
    begin
      Dec(FReaders, FReads[Mine].Counted);
      FReads[Mine].Counted := 0;
      WakeAllConditionVariable(@FChanged);
    end;
    { Its turn among the writers, in the order they came. }
    Ticket := FTicket;
    Inc(FTicket);
    Inc(FWaitingWriters);
    while (FWriter <> 0) or (FReaders > 0) or (FServing <> Ticket) do
      SleepConditionVariableSRW(@FChanged, @FLock, INFINITE, 0);
    Dec(FWaitingWriters);
    FWriter := Me;
    FWriteDepth := 1;
    Result := FRevision = Seen;
    Inc(FRevision);
  end;
  ReleaseSRWLockExclusive(@FLock);
end;

procedure TMultiReadExclusiveWriteSynchronizer.EndWrite;
var
  Mine: Integer;
begin
  AcquireSRWLockExclusive(@FLock);
  if FWriter = SyncThreadId then
  begin
    Dec(FWriteDepth);
    if FWriteDepth = 0 then
    begin
      FWriter := 0;
      Inc(FServing);
      { Its reads counted again. }
      Mine := ReadsOf(SyncThreadId, False);
      if Mine >= 0 then
      begin
        Inc(FReaders, FReads[Mine].Count - FReads[Mine].Counted);
        FReads[Mine].Counted := FReads[Mine].Count;
      end;
      WakeAllConditionVariable(@FChanged);
    end;
  end;
  ReleaseSRWLockExclusive(@FLock);
end;

constructor TSimpleRWSync.Create;
begin
  inherited Create;
  InitializeSRWLock(@FLock);
end;

procedure TSimpleRWSync.BeginRead;
begin
  AcquireSRWLockExclusive(@FLock);
end;

procedure TSimpleRWSync.EndRead;
begin
  ReleaseSRWLockExclusive(@FLock);
end;

function TSimpleRWSync.BeginWrite: Boolean;
begin
  AcquireSRWLockExclusive(@FLock);
  Result := True;
end;

procedure TSimpleRWSync.EndWrite;
begin
  ReleaseSRWLockExclusive(@FLock);
end;

{ What the VCL uses besides (TO-DO-PAS "Native Pascal: System.SysUtils for the VCL"). }

type
  { Windows' RTL_OSVERSIONINFOEXW: ntdll's RtlGetVersion gives the version Windows is, where GetVersionEx gives the one a
    program's manifest declares. }
  TWindowsVersion = record
    Size: Cardinal;
    Major: Cardinal;
    Minor: Cardinal;
    Build: Cardinal;
    PlatformId: Cardinal;
    ServicePack: array[0..127] of WideChar;
    ServicePackMajor: Word;
    ServicePackMinor: Word;
    SuiteMask: Word;
    ProductType: Byte;
    Reserved: Byte;
  end;

  { version.dll's routines, which GetFileVersion loads where it is called, and the first fields of a VS_FIXEDFILEINFO. }
  TGetFileVersionInfoSize = function(FileName: PChar; Handle: PCardinal): Cardinal; stdcall;
  TGetFileVersionInfo = function(FileName: PChar; Handle, Size: Cardinal; Data: Pointer): LongBool; stdcall;
  TVerQueryValue = function(Block: Pointer; SubBlock: PChar; var Buffer: Pointer; var Size: Cardinal): LongBool; stdcall;
  { user32's MessageBeep, which Beep loads where it is called, so that no program imports user32 for it. }
  TMessageBeep = function(BeepType: Cardinal): LongBool; stdcall;
  TFixedFileInfo = record
    Signature: Cardinal;
    StructureVersion: Cardinal;
    FileVersionMS: Cardinal;
    FileVersionLS: Cardinal;
  end;
  PFixedFileInfo = ^TFixedFileInfo;

var
  WindowsVersion: TWindowsVersion;
  ExitProcs: array of TProcedure;
  TerminateProcs: array of TTerminateProc;

{$IFDEF POSIX}
function RtlGetVersion(var Info: TWindowsVersion): Integer;
begin
  Info.Major := 13;
  Info.Minor := 0;
  Info.Build := 0;
  Info.PlatformId := 0;
  Result := 0;
end;

function SetErrorMode(Mode: Cardinal): Cardinal;
begin
  Result := 0;
end;

function LoadLibraryW(FileName: PChar): HMODULE;
var
  Utf8: RawByteString;
begin
  Utf8 := PosixUtf8FromWide(FileName);
  Result := HMODULE(PosixDlopen(PAnsiChar(Utf8), 2));
end;

function GetProcAddress(Module: HMODULE; Name: PAnsiChar): Pointer;
begin
  Result := PosixDlsym(Pointer(Module), Name);
end;

function GetLocaleInfoW(Locale, LocaleType: Cardinal; Data: PChar; Count: Integer): Integer;
begin
  Result := 0;
end;

function GetUserDefaultLCID: Cardinal;
begin
  Result := $0409;
end;

function IsDBCSLeadByte(TestChar: Byte): LongBool;
begin
  Result := False;
end;
{$ELSE}
function RtlGetVersion(var Info: TWindowsVersion): Integer; stdcall; external 'ntdll.dll' name 'RtlGetVersion';
function SetErrorMode(Mode: Cardinal): Cardinal; stdcall; external 'kernel32.dll' name 'SetErrorMode';
function LoadLibraryW(FileName: PChar): HMODULE; stdcall; external 'kernel32.dll' name 'LoadLibraryW';
function GetProcAddress(Module: HMODULE; Name: PAnsiChar): Pointer; stdcall; external 'kernel32.dll' name 'GetProcAddress';
function GetLocaleInfoW(Locale, LocaleType: Cardinal; Data: PChar; Count: Integer): Integer; stdcall;
  external 'kernel32.dll' name 'GetLocaleInfoW';
function GetUserDefaultLCID: Cardinal; stdcall; external 'kernel32.dll' name 'GetUserDefaultLCID';
function IsDBCSLeadByte(TestChar: Byte): LongBool; stdcall; external 'kernel32.dll' name 'IsDBCSLeadByte';
{$ENDIF}

{ Windows' name by its version and product type (1, a workstation's). }
function WindowsName: string;
begin
  if WindowsVersion.ProductType = 1 then
  begin
    if (WindowsVersion.Major = 10) and (WindowsVersion.Build >= 22000) then
      Result := 'Windows 11'
    else if WindowsVersion.Major = 10 then
      Result := 'Windows 10'
    else if (WindowsVersion.Major = 6) and (WindowsVersion.Minor = 3) then
      Result := 'Windows 8.1'
    else if (WindowsVersion.Major = 6) and (WindowsVersion.Minor = 2) then
      Result := 'Windows 8'
    else if (WindowsVersion.Major = 6) and (WindowsVersion.Minor = 1) then
      Result := 'Windows 7'
    else
      Result := 'Windows';
  end
  else if WindowsVersion.Major = 10 then
  begin
    if WindowsVersion.Build >= 26100 then
      Result := 'Windows Server 2025'
    else if WindowsVersion.Build >= 20348 then
      Result := 'Windows Server 2022'
    else if WindowsVersion.Build >= 17763 then
      Result := 'Windows Server 2019'
    else
      Result := 'Windows Server 2016';
  end
  else
    Result := 'Windows Server';
end;

{ TOSVersion's class variables and SysLocale, as the unit is initialized: the user's locale, East Asian where the system's
  code page is a double-byte one, Middle Eastern where it is Hebrew or Arabic. }
{ Windows' version, read once: by TOSVersion's class constructor, which runs before the initialization section where the
  program uses TOSVersion, else by the initialization section, for Win32MajorVersion and the others. }
procedure ReadWindowsVersion;
begin
  if WindowsVersion.Size <> 0 then
    Exit;
  WindowsVersion.Size := SizeOf(WindowsVersion);
  RtlGetVersion(WindowsVersion);
end;

class constructor TOSVersion.Create;
begin
{$IFDEF POSIX}
  ReadWindowsVersion;
  {$IFDEF CPUARM64}
  FArchitecture := TOSVersion.TArchitecture.arARM64;
  {$ELSEIF Defined(CPUX86)}
  FArchitecture := TOSVersion.TArchitecture.arIntelX86;
  {$ELSE}
  FArchitecture := TOSVersion.TArchitecture.arIntelX64;
  {$ENDIF}
{$IFDEF LINUX}
  FPlatform := TOSVersion.TPlatform.pfLinux;
  FMajor := Integer(WindowsVersion.Major);
  FMinor := Integer(WindowsVersion.Minor);
  FBuild := Integer(WindowsVersion.Build);
  FServicePackMajor := 0;
  FServicePackMinor := 0;
  FName := 'Linux';
{$ELSE}
  FPlatform := TOSVersion.TPlatform.pfMacOS;
  FMajor := Integer(WindowsVersion.Major);
  FMinor := Integer(WindowsVersion.Minor);
  FBuild := Integer(WindowsVersion.Build);
  FServicePackMajor := 0;
  FServicePackMinor := 0;
  FName := 'macOS';
{$ENDIF}
{$ELSE}
  ReadWindowsVersion;
  {$IFDEF CPUARM64}
  FArchitecture := TOSVersion.TArchitecture.arARM64;
  {$ELSEIF Defined(CPUX86)}
  FArchitecture := TOSVersion.TArchitecture.arIntelX86;
  {$ELSE}
  FArchitecture := TOSVersion.TArchitecture.arIntelX64;
  {$ENDIF}
  FPlatform := TOSVersion.TPlatform.pfWindows;
  FMajor := Integer(WindowsVersion.Major);
  FMinor := Integer(WindowsVersion.Minor);
  FBuild := Integer(WindowsVersion.Build);
  FServicePackMajor := WindowsVersion.ServicePackMajor;
  FServicePackMinor := WindowsVersion.ServicePackMinor;
  FName := WindowsName;
{$ENDIF}
end;

procedure InitSysLocale;
var
  CodePage: Cardinal;
begin
  SysLocale.DefaultLCID := GetUserDefaultLCID;
  SysLocale.PriLangID := Integer(SysLocale.DefaultLCID and $3FF);
  SysLocale.SubLangID := Integer((SysLocale.DefaultLCID shr 10) and $3F);
  CodePage := GetACP;
  SysLocale.FarEast := (CodePage = 932) or (CodePage = 936) or (CodePage = 949) or (CodePage = 950);
  SysLocale.MiddleEast := (CodePage = 1255) or (CodePage = 1256);
end;

class function TOSVersion.Check(AMajor: Integer): Boolean;
begin
  Result := FMajor >= AMajor;
end;

class function TOSVersion.Check(AMajor, AMinor: Integer): Boolean;
begin
  Result := (FMajor > AMajor) or (FMajor = AMajor) and (FMinor >= AMinor);
end;

class function TOSVersion.Check(AMajor, AMinor, AServicePackMajor: Integer): Boolean;
begin
  Result := (FMajor > AMajor) or (FMajor = AMajor) and ((FMinor > AMinor) or (FMinor = AMinor) and (FServicePackMajor >= AServicePackMajor));
end;

class function TOSVersion.ToString: string;
begin
  Result := Format('%s (Version %d.%d, Build %d, 64-bit Edition)', [FName, FMajor, FMinor, FBuild]);
  if FServicePackMajor <> 0 then
    Result := Result + Format(' Service Pack %d', [FServicePackMajor]);
end;

function Win32Platform: Integer;
begin
  Result := Integer(WindowsVersion.PlatformId);
end;

function Win32MajorVersion: Integer;
begin
  Result := Integer(WindowsVersion.Major);
end;

function Win32MinorVersion: Integer;
begin
  Result := Integer(WindowsVersion.Minor);
end;

function Win32BuildNumber: Integer;
begin
  Result := Integer(WindowsVersion.Build);
end;

function Win32CSDVersion: string;
begin
  Result := string(PChar(@WindowsVersion.ServicePack[0]));
end;

function CheckWin32Version(AMajor: Integer; AMinor: Integer = 0): Boolean;
begin
  Result := (Win32MajorVersion > AMajor) or (Win32MajorVersion = AMajor) and (Win32MinorVersion >= AMinor);
end;

function GetFileVersion(const AFileName: string): Cardinal;
var
  Module: HMODULE;
  SizeAddress, InfoAddress, QueryAddress, Fixed: Pointer;
  InfoSize: TGetFileVersionInfoSize;
  Info: TGetFileVersionInfo;
  Query: TVerQueryValue;
  Size, Ignored, FixedSize: Cardinal;
  Data: TBytes;
begin
  Result := Cardinal(-1);
  Module := LoadLibraryW('version.dll');
  if Module = 0 then
    Exit;
  SizeAddress := GetProcAddress(Module, 'GetFileVersionInfoSizeW');
  InfoAddress := GetProcAddress(Module, 'GetFileVersionInfoW');
  QueryAddress := GetProcAddress(Module, 'VerQueryValueW');
  if (SizeAddress = nil) or (InfoAddress = nil) or (QueryAddress = nil) then
    Exit;
  InfoSize := TGetFileVersionInfoSize(SizeAddress);
  Info := TGetFileVersionInfo(InfoAddress);
  Query := TVerQueryValue(QueryAddress);
  Size := InfoSize(PChar(AFileName), @Ignored);
  if Size = 0 then
    Exit;
  SetLength(Data, Size);
  if not Info(PChar(AFileName), 0, Size, @Data[0]) then
    Exit;
  Fixed := nil;
  FixedSize := 0;
  if Query(@Data[0], '\', Fixed, FixedSize) and (Fixed <> nil) and (FixedSize >= SizeOf(TFixedFileInfo)) then
    Result := PFixedFileInfo(Fixed)^.FileVersionMS;
end;

procedure Beep;
var
  Module: HMODULE;
  Address: Pointer;
  MessageBeep: TMessageBeep;
begin
  Module := LoadLibraryW('user32.dll');
  if Module = 0 then
    Exit;
  Address := GetProcAddress(Module, 'MessageBeep');
  if Address = nil then
    Exit;
  MessageBeep := TMessageBeep(Address);
  MessageBeep(0);
end;

function SafeLoadLibrary(const FileName: string; ErrorMode: UINT = $8000): HMODULE;
var
  Previous: Cardinal;
begin
  Previous := SetErrorMode(ErrorMode);
  try
    Result := LoadLibraryW(PChar(FileName));
  finally
    SetErrorMode(Previous);
  end;
end;

function GetLocaleStr(Locale, LocaleType: Integer; const Default: string): string;
var
  Buffer: array[0..255] of Char;
begin
  if GetLocaleInfoW(Cardinal(Locale), Cardinal(LocaleType), @Buffer[0], Length(Buffer)) > 0 then
    Result := string(PChar(@Buffer[0]))
  else
    Result := Default;
end;

procedure GetFormatSettings;
begin
  InitSysLocale;
  FormatSettings := TFormatSettings.Create;
end;

function LoadStr(Ident: NativeUInt): string;
var
  Rec: TResStringRec;
begin
  Rec.Module := @HInstance;
  Rec.Identifier := Ident;
  Result := LoadResString(@Rec);
end;

function StrByteType(Str: PChar; Index: Cardinal): TMbcsByteType;
var
  C: Char;
begin
  C := Str[Index];
  if (C >= #$D800) and (C <= #$DBFF) then
    Result := mbLeadByte
  else if (C >= #$DC00) and (C <= #$DFFF) then
    Result := mbTrailByte
  else
    Result := mbSingleByte;
end;

function ByteType(const S: string; Index: Integer): TMbcsByteType;
begin
  Result := StrByteType(PChar(S), Cardinal(Index - 1));
end;

function IsLeadChar(C: AnsiChar): Boolean;
begin
  Result := IsDBCSLeadByte(Byte(C));
end;

function IsLeadChar(C: Byte): Boolean;
begin
  Result := IsDBCSLeadByte(C);
end;

function IsLeadChar(C: WideChar): Boolean;
begin
  Result := (C >= #$D800) and (C <= #$DFFF);
end;

function ByteLength(const S: string): Integer;
begin
  Result := Length(S) * SizeOf(Char);
end;

function ByteLength(const S: RawByteString): Integer;
begin
  Result := Length(S);
end;

function AnsiStrScan(Str: PWideChar; Chr: WideChar): PWideChar;
begin
  Result := StrScan(Str, Chr);
end;

function AnsiStrRScan(Str: PWideChar; Chr: WideChar): PWideChar;
begin
  Result := StrRScan(Str, Chr);
end;

function AnsiStrLIComp(S1, S2: PWideChar; MaxLen: Cardinal): Integer;
begin
  Result := AnsiCompareText(Copy(string(S1), 1, Integer(MaxLen)), Copy(string(S2), 1, Integer(MaxLen)));
end;

function StrNextChar(const Str: PWideChar): PWideChar;
begin
  Result := Str;
  if Result^ = #0 then
    Exit;
  if (Result^ >= #$D800) and (Result^ <= #$DBFF) and (Result[1] >= #$DC00) and (Result[1] <= #$DFFF) then
    Inc(Result, 2)
  else
    Inc(Result);
end;

function StrFmt(Buffer, Format: PWideChar; const Args: array of const): PWideChar;
begin
  Result := StrFmt(Buffer, Format, Args, FormatSettings);
end;

function StrFmt(Buffer, Format: PWideChar; const Args: array of const; const AFormatSettings: TFormatSettings): PWideChar;
var
  Text: string;
begin
  Text := System.SysUtils.Format(string(Format), Args, AFormatSettings);
  if Text <> '' then
    Move(Text[1], Buffer^, Length(Text) * SizeOf(Char));
  Buffer[Length(Text)] := #0;
  Result := Buffer;
end;

procedure FmtStr(var Result: string; const Format: string; const Args: array of const);
begin
  Result := System.SysUtils.Format(Format, Args);
end;

procedure FmtStr(var Result: string; const Format: string; const Args: array of const; const AFormatSettings: TFormatSettings);
begin
  Result := System.SysUtils.Format(Format, Args, AFormatSettings);
end;

function AdjustLineBreaks(const S: string; Style: TTextLineBreakStyle = tlbsCRLF): string;
var
  I, Count, Next: Integer;
begin
  Count := 0;
  I := 1;
  while I <= Length(S) do
  begin
    if (S[I] = #13) or (S[I] = #10) then
    begin
      if (S[I] = #13) and (I < Length(S)) and (S[I + 1] = #10) then
        Inc(I);
      if Style = tlbsCRLF then
        Inc(Count, 2)
      else
        Inc(Count);
    end
    else
      Inc(Count);
    Inc(I);
  end;
  SetLength(Result, Count);
  Next := 1;
  I := 1;
  while I <= Length(S) do
  begin
    if (S[I] = #13) or (S[I] = #10) then
    begin
      if (S[I] = #13) and (I < Length(S)) and (S[I + 1] = #10) then
        Inc(I);
      if Style = tlbsCRLF then
      begin
        Result[Next] := #13;
        Inc(Next);
      end;
      Result[Next] := #10;
    end
    else
      Result[Next] := S[I];
    Inc(Next);
    Inc(I);
  end;
end;

function AnsiLastChar(const S: UnicodeString): PWideChar;
var
  Last: Integer;
begin
  Last := Length(S);
  if Last = 0 then
    Exit(nil);
  if (Last > 1) and (S[Last] >= #$DC00) and (S[Last] <= #$DFFF) and (S[Last - 1] >= #$D800) and (S[Last - 1] <= #$DBFF) then
    Dec(Last);
  Result := @S[Last];
end;

function WideUpperCase(const S: WideString): WideString;
begin
  Result := AnsiUpperCase(S);
end;

function WideLowerCase(const S: WideString): WideString;
begin
  Result := AnsiLowerCase(S);
end;

procedure DateTimeToSystemTime(const DateTime: TDateTime; var SystemTime: TSystemTime);
var
  Year, Month, Day, DayOfTheWeek, Hour, Minute, Second, MSec: Word;
begin
  DecodeDateFully(DateTime, Year, Month, Day, DayOfTheWeek);
  DecodeTime(DateTime, Hour, Minute, Second, MSec);
  SystemTime.wYear := Year;
  SystemTime.wMonth := Month;
  SystemTime.wDayOfWeek := DayOfTheWeek - 1;
  SystemTime.wDay := Day;
  SystemTime.wHour := Hour;
  SystemTime.wMinute := Minute;
  SystemTime.wSecond := Second;
  SystemTime.wMilliseconds := MSec;
end;

function SystemTimeToDateTime(const SystemTime: TSystemTime): TDateTime;
var
  Time: TDateTime;
begin
  Result := EncodeDate(SystemTime.wYear, SystemTime.wMonth, SystemTime.wDay);
  Time := EncodeTime(SystemTime.wHour, SystemTime.wMinute, SystemTime.wSecond, SystemTime.wMilliseconds);
  { A day before 30 December 1899 counts its time back from it: its fraction is the time's, the whole number the day's. }
  if Result < 0 then
    Result := Result - Time
  else
    Result := Result + Time;
end;

{ The message of a list's index outside its range: the index, the list, and its range or that it is empty. }
function ListIndexErrorMsg(AIndex, AMaxIndex: NativeInt; const AListObjName: string): string;
begin
  Result := Format(SListIndexError, [AIndex]);
  if AMaxIndex < 0 then
    Result := Result + Format(SListIndexErrorEmptyReason, [AListObjName])
  else
    Result := Result + Format(SListIndexErrorRangeReason, [AListObjName, AMaxIndex]);
end;

function ListIndexErrorMsg(AIndex, AMaxIndex: NativeInt; AListObj: TObject): string;
begin
  if AListObj = nil then
    Result := ListIndexErrorMsg(AIndex, AMaxIndex, '<nil>')
  else
    Result := ListIndexErrorMsg(AIndex, AMaxIndex, AListObj.ClassName);
end;

procedure ListIndexError(AIndex, AMaxIndex: NativeInt; AListObj: TObject);
begin
  raise EListError.Create(ListIndexErrorMsg(AIndex, AMaxIndex, AListObj));
end;

procedure RangeIndexError(AIndex, AMaxIndex: NativeInt; AListObj: TObject);
begin
  raise ERangeError.Create(ListIndexErrorMsg(AIndex, AMaxIndex, AListObj));
end;

function DelegatesEqual(A, B: Pointer): Boolean;
begin
  Result := A = B;
end;

procedure AddExitProc(Proc: TProcedure);
begin
  SetLength(ExitProcs, Length(ExitProcs) + 1);
  ExitProcs[High(ExitProcs)] := Proc;
end;

procedure AddTerminateProc(TerminateProc: TTerminateProc);
begin
  SetLength(TerminateProcs, Length(TerminateProcs) + 1);
  TerminateProcs[High(TerminateProcs)] := TerminateProc;
end;

function CallTerminateProcs: Boolean;
var
  I: Integer;
  Proc: TTerminateProc;
begin
  Result := True;
  for I := 0 to High(TerminateProcs) do
  begin
    Proc := TerminateProcs[I];
    if not Proc() then
      Exit(False);
  end;
end;

{ An unhandled exception's frames (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"; Documents/architecture/
  native-debug-info-v1-draft.md, section 7.3): those an Exception kept where it was first raised (ExceptionRaising), written
  on the standard error after Delphi's line (_UnhandledException), one "   at " line each, as the native core's stack traces
  are: a frame the PDB beside its module names as "   at Unit.Routine in D:\app\Unit.pas:line 12", each call inlined there a
  frame of its own before it, the innermost first; any other frame its module and its offset in it, "   at app.exe+0x1A2B";
  an address outside every module itself. System32's dbghelp.dll names them, loaded by its full path when a trace is first
  written, never imported, its calls under one lock, as the core's Symbols (runtime\NativeCore\NativeCore\StackTraces.cs)
  does. With the environment variable NATIVE_PASCAL_VERBOSE set, to anything but 0, as much as is practical: first a line of
  the exception's class, the thread, the executable and the message; after each named frame its module and offset; and why
  the raising module's frames have no names, that dbghelp could not be loaded, that frames beyond 60 were not kept, or that
  none were. }

const
  { The longest name read, in characters: dbghelp's MAX_SYM_NAME. }
  MostSymbolName = 2000;

type
  TSymSetOptions = function(Options: Cardinal): Cardinal; stdcall;
  TSymInitializeW = function(Process: THandle; SearchPath: PChar; Invade: LongBool): LongBool; stdcall;
  TSymLoadModuleExW = function(Process, FileHandle: THandle; ImageName, ModuleName: PChar; BaseOfDll: UInt64; DllSize: Cardinal;
    Data: Pointer; Flags: Cardinal): UInt64; stdcall;
  TSymFromAddrW = function(Process: THandle; Address: UInt64; Displacement, Symbol: Pointer): LongBool; stdcall;
  TSymGetLineFromAddrW64 = function(Process: THandle; Address: UInt64; Displacement, Line: Pointer): LongBool; stdcall;
  TSymAddrIncludeInlineTrace = function(Process: THandle; Address: UInt64): Cardinal; stdcall;
  TSymQueryInlineTrace = function(Process: THandle; StartAddress: UInt64; StartContext: Cardinal; StartReturn, Current: UInt64;
    Context, FrameIndex: Pointer): LongBool; stdcall;
  TSymFromInlineContextW = function(Process: THandle; Address: UInt64; Context: Cardinal; Displacement, Symbol: Pointer): LongBool;
    stdcall;
  TSymGetLineFromInlineContextW = function(Process: THandle; Address: UInt64; Context: Cardinal; ModuleBase: UInt64;
    Displacement, Line: Pointer): LongBool; stdcall;

var
  { The lock; whether dbghelp was tried (1 loaded, 2 missing or failed); the duplicate of the process's handle its session
    is on, so that a program's own use of dbghelp is another session; its functions, those of inlined calls nil where this
    dbghelp has none. }
  SymbolsLock: Pointer;
  SymbolsState: Integer;
  SymbolsProcess: THandle;
  SymLoadModule: TSymLoadModuleExW;
  SymFromAddress: TSymFromAddrW;
  SymLineFromAddress: TSymGetLineFromAddrW64;
  SymInlinedCount: TSymAddrIncludeInlineTrace;
  SymInlinedQuery: TSymQueryInlineTrace;
  SymFromInlined: TSymFromInlineContextW;
  SymLineFromInlined: TSymGetLineFromInlineContextW;

{$IFDEF POSIX}
function LoadLibraryExW(FileName: PChar; Reserved: THandle; Flags: Cardinal): HMODULE;
begin
  Result := LoadLibraryW(FileName);
end;

function GetModuleHandleExW(Flags: Cardinal; Address, Module: Pointer): LongBool;
var
  Info: TPosixDlInfo;
begin
  FillChar(Info, SizeOf(Info), 0);
  if (Address <> nil) and (PosixDladdr(Address, @Info) <> 0) and (Info.BaseAddress <> nil) then
  begin
    PHMODULE(Module)^ := HMODULE(Info.BaseAddress);
    Result := True;
  end
  else
    Result := False;
end;

function GetModuleFileNameW(Module: HMODULE; Buffer: PChar; Size: Cardinal): Cardinal;
var
  Info: TPosixDlInfo;
  S: string;
begin
  FillChar(Info, SizeOf(Info), 0);
  if (Module <> 0) and (PosixDladdr(Pointer(Module), @Info) <> 0) and (Info.FileName <> nil) then
  begin
    S := UTF8ToUnicodeString(Info.FileName);
    Result := PosixCopyWide(S, Buffer, Size);
  end
  else
    Result := 0;
end;

function LoadSymbols: Boolean;
begin
  Result := False;
end;
{$ELSE}
function LoadLibraryExW(FileName: PChar; Reserved: THandle; Flags: Cardinal): HMODULE; stdcall; external 'kernel32.dll' name 'LoadLibraryExW';
function GetModuleHandleExW(Flags: Cardinal; Address, Module: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'GetModuleHandleExW';
function DuplicateHandle(SourceProcess, Source, TargetProcess: THandle; Target: Pointer; Access: Cardinal; Inherit: LongBool;
  Options: Cardinal): LongBool; stdcall; external 'kernel32.dll' name 'DuplicateHandle';

{ System32's dbghelp.dll by its full path (LOAD_LIBRARY_SEARCH_SYSTEM32: its own imports from there too), its functions, its
  options and a session of its own, searching the executable's folder; False where any of it fails, and no frame is named. }
function LoadSymbols: Boolean;
var
  Folder: array[0..260] of Char;
  Count: Cardinal;
  Path: string;
  Module: HMODULE;
  SetOptions: TSymSetOptions;
  Initialize: TSymInitializeW;
  Current, Process: THandle;
begin
  Result := False;
  Count := GetSystemDirectoryW(@Folder[0], 261);
  if (Count = 0) or (Count >= 261) then
    Exit;
  SetString(Path, PChar(@Folder[0]), Count);
  Module := LoadLibraryExW(PChar(Path + '\dbghelp.dll'), 0, $800);
  if Module = 0 then
    Exit;
  SetOptions := TSymSetOptions(GetProcAddress(Module, 'SymSetOptions'));
  Initialize := TSymInitializeW(GetProcAddress(Module, 'SymInitializeW'));
  SymLoadModule := TSymLoadModuleExW(GetProcAddress(Module, 'SymLoadModuleExW'));
  SymFromAddress := TSymFromAddrW(GetProcAddress(Module, 'SymFromAddrW'));
  SymLineFromAddress := TSymGetLineFromAddrW64(GetProcAddress(Module, 'SymGetLineFromAddrW64'));
  if not Assigned(SetOptions) or not Assigned(Initialize) or not Assigned(SymLoadModule) or not Assigned(SymFromAddress)
    or not Assigned(SymLineFromAddress) then
    Exit;
  { The core's options: deferred loads, lines, no critical-error boxes, no prompts, no symbol server nor _NT_SYMBOL_PATH (no
    network while a report is written), no publics (a frame named by a function its PDB describes, or not at all), and the
    image's record of its PDB ignored, which names it without a folder (a PDB read beside its image or the executable only). }
  SetOptions($02089294);
  Current := THandle(GetCurrentProcess);
  Process := 0;
  { DUPLICATE_SAME_ACCESS. }
  if not DuplicateHandle(Current, Current, Current, @Process, 0, False, 2) then
    Exit;
  if not Initialize(Process, PChar(ExtractFilePath(ParamStr(0))), False) then
  begin
    CloseHandle(Process);
    Exit;
  end;
  SymbolsProcess := Process;
  SymInlinedCount := TSymAddrIncludeInlineTrace(GetProcAddress(Module, 'SymAddrIncludeInlineTrace'));
  SymInlinedQuery := TSymQueryInlineTrace(GetProcAddress(Module, 'SymQueryInlineTrace'));
  SymFromInlined := TSymFromInlineContextW(GetProcAddress(Module, 'SymFromInlineContextW'));
  SymLineFromInlined := TSymGetLineFromInlineContextW(GetProcAddress(Module, 'SymGetLineFromInlineContextW'));
  if not Assigned(SymInlinedCount) or not Assigned(SymInlinedQuery) or not Assigned(SymFromInlined) or not Assigned(SymLineFromInlined) then
    SymInlinedCount := nil;
  Result := True;
end;
{$ENDIF}

{ The function at Address into Symbol, a SYMBOL_INFOW (SizeOfStruct at 0, Flags at 40, MaxNameLen at 80, its Name at 84)
  with its name's room, or the inlined call's of Context where Inlined; False where there is none. }
function SymbolAt(Symbol: PByte; Address: UInt64; Context: Cardinal; Inlined: Boolean): Boolean;
var
  Displacement: UInt64;
  Found: LongBool;
begin
  FillChar(Symbol^, 88, 0);
  PCardinal(Symbol)^ := 88;
  PCardinal(NativeUInt(Symbol) + 80)^ := MostSymbolName;
  Displacement := 0;
  if Inlined then
    Found := SymFromInlined(SymbolsProcess, Address, Context, @Displacement, Symbol)
  else
    Found := SymFromAddress(SymbolsProcess, Address, @Displacement, Symbol);
  Result := Found and (PChar(NativeUInt(Symbol) + 84)^ <> #0);
end;

{ The name Symbol holds, then " in " the file ":line " the line at Address, of the inlined call of Context or of the
  function's own code, where the PDB has one: an IMAGEHLP_LINEW64 (SizeOfStruct at 0, LineNumber at 16, FileName at 24),
  line 0 code without a line (an artificial function's), 0xF00000 and above lines hidden from debuggers. }
function SymbolText(Symbol: PByte; Address: UInt64; Context: Cardinal; Inlined: Boolean): string;
var
  {$IFDEF CPU32BITS}
  Line: array[0..23] of Byte;
  {$ELSE}
  Line: array[0..39] of Byte;
  {$ENDIF}
  Displacement, Number: Cardinal;
  Found: LongBool;
  FileName: PChar;
begin
  Result := string(PChar(NativeUInt(Symbol) + 84));
  FillChar(Line, SizeOf(Line), 0);
  PCardinal(@Line[0])^ := SizeOf(Line);
  Displacement := 0;
  if Inlined then
    Found := SymLineFromInlined(SymbolsProcess, Address, Context, 0, @Displacement, @Line[0])
  else
    Found := SymLineFromAddress(SymbolsProcess, Address, @Displacement, @Line[0]);
  if not Found then
    Exit;
  {$IFDEF CPU32BITS}
  Number := PCardinal(@Line[8])^;
  FileName := PChar(PPointer(@Line[12])^);
  {$ELSE}
  Number := PCardinal(@Line[16])^;
  FileName := PChar(PPointer(@Line[24])^);
  {$ENDIF}
  if (Number = 0) or (Number >= $F00000) or (FileName = nil) or (FileName^ = #0) then
    Exit;
  Result := Result + ' in ' + string(FileName) + ':line ' + IntToStr(Int64(Number));
end;

{ A frame's names, from the PDB beside its module: each call inlined at its return address, the innermost first, then the
  function's own; none where no PDB names it (none beside the module, one of another build, or only the module's exports).
  A return address is looked up less one, in the call. The module (its base and its path) goes to dbghelp first with its
  image's SizeOfImage, without which the first address asked in a module was not found in it. Under the lock. }
function FrameNames(Frame: Pointer; Module: HMODULE; const Path: string): TArray<string>;
var
  Size, Inlined, Context, Index, K: Cardinal;
  Address: UInt64;
  Symbol: array[0..4095] of Byte;
begin
  Result := nil;
  { IMAGE_DOS_HEADER's e_lfanew at 0x3C; SizeOfImage after the NT headers' signature, the file header and 56 bytes. }
  Size := PCardinal(NativeUInt(Module) + NativeUInt(PInteger(NativeUInt(Module) + $3C)^) + 4 + 20 + 56)^;
  SymLoadModule(SymbolsProcess, 0, PChar(Path), nil, UInt64(Module), Size, nil, 0);
  Address := UInt64(NativeUInt(Frame)) - 1;
  { SYMFLAG_EXPORT: a name of the module's exports, not of its PDB. }
  if not SymbolAt(@Symbol[0], Address, 0, False) or (PCardinal(@Symbol[40])^ and $200 <> 0) then
    Exit;
  Inlined := 0;
  if Assigned(SymInlinedCount) then
    Inlined := SymInlinedCount(SymbolsProcess, Address);
  Context := 0;
  Index := 0;
  if (Inlined > 0) and SymInlinedQuery(SymbolsProcess, Address, 0, Address, Address, @Context, @Index) then
    for K := 0 to Inlined - 1 do
      if SymbolAt(@Symbol[0], Address, Context + K, True) then
        Result := Result + [SymbolText(@Symbol[0], Address, Context + K, True)];
  SymbolAt(@Symbol[0], Address, 0, False);
  Result := Result + [SymbolText(@Symbol[0], Address, 0, False)];
end;

{ The frames kept, a line each (CRLF after each); with Verbose, each named frame's module and offset after it, and the notes. }
function FramesText(Kept: PKeptFrames; Verbose: Boolean): string;
var
  I, J: Integer;
  Module, Raising: HMODULE;
  Path: array[0..260] of Char;
  Count: Cardinal;
  ModulePath, RaisingPath, Place: string;
  Names: TArray<string>;
  RaisingNamed: Boolean;
begin
  Result := '';
  Raising := 0;
  RaisingNamed := False;
  AcquireSRWLockExclusive(@SymbolsLock);
  try
    if SymbolsState = 0 then
      if LoadSymbols then
        SymbolsState := 1
      else
        SymbolsState := 2;
    for I := 0 to Kept^.Count - 1 do
    begin
      Module := 0;
      Count := 0;
      { GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT. }
      if GetModuleHandleExW(6, Kept^.Frames[I], @Module) then
        Count := GetModuleFileNameW(Module, @Path[0], 261);
      if (Count = 0) or (Count >= 261) then
      begin
        Result := Result + '   at 0x' + IntToHex(UInt64(NativeUInt(Kept^.Frames[I])), 16) + sLineBreak;
        Continue;
      end;
      SetString(ModulePath, PChar(@Path[0]), Count);
      Place := ExtractFileName(ModulePath) + '+0x' + IntToHex(UInt64(NativeUInt(Kept^.Frames[I]) - NativeUInt(Module)), 1);
      Names := nil;
      if SymbolsState = 1 then
        Names := FrameNames(Kept^.Frames[I], Module, ModulePath);
      if I = 0 then
      begin
        Raising := Module;
        RaisingPath := ModulePath;
      end;
      if (Module = Raising) and (Length(Names) > 0) then
        RaisingNamed := True;
      if Length(Names) = 0 then
        Result := Result + '   at ' + Place + sLineBreak
      else
        for J := 0 to High(Names) do
          if Verbose then
            Result := Result + '   at ' + Names[J] + ' (' + Place + ')' + sLineBreak
          else
            Result := Result + '   at ' + Names[J] + sLineBreak;
    end;
  finally
    ReleaseSRWLockExclusive(@SymbolsLock);
  end;
  if not Verbose then
    Exit;
  if SymbolsState <> 1 then
    Result := Result + '   (dbghelp.dll could not be loaded: no frame is named)' + sLineBreak
  else if (Raising <> 0) and not RaisingNamed then
    if FileExists(ChangeFileExt(RaisingPath, '.pdb')) then
      Result := Result + '   (' + ExtractFileName(ChangeFileExt(RaisingPath, '.pdb')) + ' beside ' + ExtractFileName(RaisingPath)
        + ' is not of its build: its routines are not named)' + sLineBreak
    else
      Result := Result + '   (no ' + ExtractFileName(ChangeFileExt(RaisingPath, '.pdb')) + ' beside ' + ExtractFileName(RaisingPath)
        + ': npas -g writes it, which names its routines and their lines)' + sLineBreak;
  if Kept^.Count >= Length(Kept^.Frames) then
    Result := Result + '   (the frames beyond these ' + IntToStr(Length(Kept^.Frames)) + ' were not kept)' + sLineBreak;
end;

{ Text on the standard error, as UTF-8, as System writes the console's. }
procedure WriteStandardError(const Text: string);
var
  Bytes: RawByteString;
  Done: Cardinal;
begin
  if Text = '' then
    Exit;
  Bytes := UTF8Encode(Text);
  Done := 0;
{$IFDEF POSIX}
  WriteFile(THandle(2), PAnsiChar(Bytes), Length(Bytes), @Done, nil);
{$ELSE}
  WriteFile(THandle(GetStdHandle(STD_ERROR_HANDLE)), PAnsiChar(Bytes), Length(Bytes), @Done, nil);
{$ENDIF}
end;

{ The module that holds Address: its file name and the address less its base, or the program's own file name and the
  address itself (0 for nil) where no module holds it. }
procedure ModuleAt(Address: Pointer; out Name: string; out Offset: NativeUInt);
var
  Module: HMODULE;
  Path: array[0..260] of Char;
  Count: Cardinal;
  ModulePath: string;
begin
  Name := ExtractFileName(ParamStr(0));
  Offset := NativeUInt(Address);
  Module := 0;
  { GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT. }
  if (Address <> nil) and GetModuleHandleExW(6, Address, @Module) then
  begin
    Count := GetModuleFileNameW(Module, @Path[0], 261);
    if (Count > 0) and (Count < 261) then
    begin
      SetString(ModulePath, PChar(@Path[0]), Count);
      Name := ExtractFileName(ModulePath);
    end;
    Offset := NativeUInt(Address) - NativeUInt(Module);
  end;
end;

{ EAccessViolation's message as dcc64 37.0 formats it (access-violation-v1-draft.md, sections 3.1 and 5.6):
  "Access violation at address <code> in module '<file>' (offset <offset>). <access> of address <data>". }
function FormatAccessViolation(Code, Data: Pointer; Access: Integer): string;
var
  Name, Kind: string;
  Offset: NativeUInt;
begin
  ModuleAt(Code, Name, Offset);
  case Access of
    1: Kind := 'Write';
    8: Kind := 'Execution';
  else
    Kind := 'Read';
  end;
  Result := 'Access violation at address ' + HexOf(UInt64(NativeUInt(Code)), 16)
    + ' in module ''' + Name + ''' (offset ' + HexOf(UInt64(Offset), 1)
    + '). ' + Kind + ' of address ' + HexOf(UInt64(NativeUInt(Data)), 16);
end;

procedure _AccessViolation(E: EAccessViolation; Code, Data: Pointer; Access: Integer);
begin
  FillChar(E.FRecord, SizeOf(E.FRecord), 0);
  E.FRecord.ExceptionCode := $C0000005;
  E.FRecord.ExceptionAddress := Code;
  E.FRecord.NumberParameters := 2;
  E.FRecord.ExceptionInformation[0] := NativeUInt(Access);
  E.FRecord.ExceptionInformation[1] := NativeUInt(Data);
  E.ExceptionRecord := @E.FRecord;
  E.FMessage := FormatAccessViolation(Code, Data, Access);
end;

{ What _UnhandledException writes on the standard error, as dcc64 37.0's programs write it (TO-DO-PAS "Native Pascal: The
  Unhandled Exception's Line With SysUtils as dcc64's"): 'Exception EClass in module Name at Offset.', Offset where it was
  raised from the start of the module that holds that address, in 16 hexadecimal digits (the address itself, 0 for nil,
  where no module holds it, the program named), then Msg's line and an empty one. After them, which dcc64's output has
  not, the exception's frames, an Exception's that kept them; with NATIVE_PASCAL_VERBOSE, its line of the class, the
  thread, the executable and Msg first, and why there are no frames where there are none. Nothing that fails here leaves
  it. }
procedure WriteUnhandled(E: TObject; Address: Pointer; const Msg: string);
var
  Setting, Text, Name: string;
  Verbose: Boolean;
  Offset: NativeUInt;
begin
  try
    ModuleAt(Address, Name, Offset);
    WriteStandardError('Exception ' + E.ClassName + ' in module ' + Name + ' at ' + IntToHex(UInt64(Offset), 16) + '.' + sLineBreak
      + Msg + sLineBreak + sLineBreak);
  except
  end;
  try
    Setting := GetEnvironmentVariable('NATIVE_PASCAL_VERBOSE');
    Verbose := (Setting <> '') and (Setting <> '0');
    Text := '';
    if Verbose then
      Text := 'Exception ' + E.ClassName + ' in thread ' + IntToStr(Int64(GetCurrentThreadId)) + ' of ' + ParamStr(0) + ': ' + Msg + sLineBreak;
    if (E is Exception) and (Exception(E).FFrames <> nil) then
      Text := Text + FramesText(PKeptFrames(Exception(E).FFrames), Verbose)
    else if Verbose and (E is Exception) then
      Text := Text + '   (no frames were kept: it was raised before System.SysUtils was initialized)' + sLineBreak
    else if Verbose then
      Text := Text + '   (no frames were kept: only an Exception keeps them)' + sLineBreak;
    WriteStandardError(Text);
  except
  end;
end;

{ The procedures AddExitProc added, the last first. }
procedure CallExitProcs;
var
  I: Integer;
  Proc: TProcedure;
begin
  for I := High(ExitProcs) downto 0 do
  begin
    Proc := ExitProcs[I];
    Proc;
  end;
  ExitProcs := nil;
end;

initialization
  ReadWindowsVersion;
  InitSysLocale;
  FormatSettings := TFormatSettings.Create;
  _IOErrorProc := RaiseInOutError;
  _ErrorProc := RaiseRuntimeError;
  _MonitorErrorProc := RaiseMonitorLockError;
  _OverflowErrorProc := RaiseOverflowError;
  _SafeCallErrorProc := RaiseSafeCallError;
  _IntfCastErrorProc := _RaiseIntfCastError;
  _AbstractErrorProc := _RaiseAbstractError;
  _UnhandledProc := _UnhandledException;
  _RaisingProc := ExceptionRaising;

finalization
  CallExitProcs;
  FreeStandardEncodings;
end.
