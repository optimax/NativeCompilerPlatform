{ What Delphi's Winapi.Windows declares and Microsoft's metadata does not (it gives the C types' values, not their names,
  and has no C macros): the libraries' names, the C integer, pointer and text types under their names, LARGE_INTEGER and
  ULARGE_INTEGER, System.Types' geometry as Delphi's Windows gives it, Delphi's own types (TOwnerDrawState,
  TKeyboardState, TMaxLogPalette), the macros as routines or, where Delphi's are types (MakeIntResource, LoWord), as
  types, and HRESULT's tests. Written for Native Pascal with Delphi's names and parameters (TO-DO-PAS "Compile VCL:
  Microsoft's Windows Metadata and the Winapi Units Generated From It"). }

const
  kernel32 = 'kernel32.dll';
  user32 = 'user32.dll';
  gdi32 = 'gdi32.dll';
  advapi32 = 'advapi32.dll';
  comctl32 = 'comctl32.dll';
  _DELETE = $00010000;
  // Code pages System declares too, which a program may name as Winapi.Windows.CP_UTF8, as with Delphi's unit; the
  // generator writes no name of System.
  CP_ACP = 0;
  CP_UTF8 = 65001;
  // A resource's number as Delphi's MakeIntResource gives it, which FindResource takes as a name.
  CREATEPROCESS_MANIFEST_RESOURCE_ID = PWideChar(1);

type
  DWORD = Cardinal;
  UINT = Cardinal;
  ULONG = Cardinal;
  LONG = Longint;
  SHORT = SmallInt;
  USHORT = Word;
  UCHAR = Byte;
  LONGLONG = Int64;
  ULONGLONG = UInt64;
  DWORDLONG = UInt64;
  DWORD64 = UInt64;
  INT_PTR = NativeInt;
  UINT_PTR = NativeUInt;
  LONG_PTR = NativeInt;
  ULONG_PTR = NativeUInt;
  DWORD_PTR = ULONG_PTR;
  SIZE_T = ULONG_PTR;
  SSIZE_T = LONG_PTR;
  ATOM = Word;
  LANGID = Word;
  LCID = DWORD;
  ACCESS_MASK = DWORD;
  REGSAM = ACCESS_MASK;
  TLargeInteger = Int64;

  PDWORD = ^DWORD;
  LPDWORD = PDWORD;
  PBOOL = ^BOOL;
  PUINT = ^UINT;
  PULONG = ^ULONG;
  PLONG = ^LONG;
  PLargeInteger = ^TLargeInteger;
  PULONG_PTR = ^ULONG_PTR;
  PSIZE_T = ^SIZE_T;
  PHandle = ^THandle;
  HINST = THandle;
  PHKEY = ^HKEY;

  LPSTR = PAnsiChar;
  LPCSTR = PAnsiChar;
  LPWSTR = PWideChar;
  LPCWSTR = PWideChar;
  LPTSTR = PWideChar;
  LPCTSTR = PWideChar;
  PVOID = Pointer;
  LPVOID = Pointer;
  LPCVOID = Pointer;

  TPoint = System.Types.TPoint;
  PPoint = System.Types.PPoint;
  TRect = System.Types.TRect;
  PRect = System.Types.PRect;
  TSize = System.Types.TSize;
  PSize = ^TSize;
  SIZE = System.Types.SIZE;
  TSmallPoint = System.Types.TSmallPoint;
  PSmallPoint = System.Types.PSmallPoint;

  WCHAR = WideChar;
  PWCHAR = PWideChar;
  LPBYTE = PByte;
  PINT = ^Integer;
  PINT_PTR = ^INT_PTR;
  PUCHAR = ^Byte;
  ULONG64 = UInt64;
  PLPSTR = ^LPSTR;
  PLPWSTR = ^LPWSTR;
  SECURITY_INFORMATION = DWORD;
  CALID = DWORD;
  TAtom = Word;

  LARGE_INTEGER = record
    case Integer of
      0: (LowPart: DWORD; HighPart: Longint);
      1: (QuadPart: Int64);
  end;
  ULARGE_INTEGER = record
    case Integer of
      0: (LowPart: DWORD; HighPart: DWORD);
      1: (QuadPart: UInt64);
  end;
  TULargeInteger = ULARGE_INTEGER;
  PULargeInteger = ^TULargeInteger;

  TOwnerDrawStateItem = (odSelected, odGrayed, odDisabled, odChecked, odFocused, odDefault, odHotLight, odInactive, odNoAccel,
    odNoFocusRect, odReserved1, odReserved2, odComboBoxEdit);
  TOwnerDrawState = set of TOwnerDrawStateItem;

  TKeyboardState = array[0..255] of Byte;
  PKeyboardState = ^TKeyboardState;

  TMaxLogPalette = record
    palVersion: Word;
    palNumEntries: Word;
    palPalEntry: array[Byte] of TPaletteEntry;
  end;
  PMaxLogPalette = ^TMaxLogPalette;

  TFNThreadStartRoutine = Pointer;
  TFNDlgProc = Pointer;

  { Delphi's TNonClientMetrics.SizeOf: the size SystemParametersInfo takes, all of the record's on the Windows npas targets
    (before Vista, without iPaddedBorderWidth). }
  TNonClientMetricsHelper = record helper for TNonClientMetricsW
    class function SizeOf: Integer; static;
  end;

  { The macros that are typecasts. }
  MakeIntResourceA = LPSTR;
  MakeIntResourceW = LPWSTR;
  MakeIntResource = MakeIntResourceW;
  MakeIntAtomA = LPSTR;
  MakeIntAtomW = LPWSTR;
  MakeIntAtom = MakeIntAtomW;
  LOWORD = Word;
  LOBYTE = Byte;

function Succeeded(Status: HRESULT): Boolean;
function Failed(Status: HRESULT): Boolean;

function MakeWord(A, B: Byte): Word; inline;
function MakeLong(A, B: Word): Longint; inline;
function MakeWParam(l, h: Word): WPARAM; inline;
function MakeLParam(l, h: Word): LPARAM; inline;
function MakeLResult(l, h: Word): LRESULT; inline;
function HiWord(L: DWORD): Word; inline;
function HiByte(W: Word): Byte; inline;
function RGB(r, g, b: Byte): COLORREF; inline;
function GetRValue(rgb: DWORD): Byte; inline;
function GetGValue(rgb: DWORD): Byte; inline;
function GetBValue(rgb: DWORD): Byte; inline;
function MakeROP4(fore, back: DWORD): DWORD; inline;
function Is_IntResource(lpszType: PChar): BOOL; inline;
function SmallPointToPoint(const P: TSmallPoint): TPoint; inline;
function PointToSmallPoint(const P: TPoint): TSmallPoint; inline;
function PointToLParam(P: TPoint): LPARAM; inline;
function RotateAngleFromArgument(Arg: Word): Double; inline;
function InertiaVectorFromArgument(Arg: UInt64): TSmallPoint; inline;
procedure MoveMemory(Destination: Pointer; Source: Pointer; Length: NativeUInt); inline;
procedure CopyMemory(Destination: Pointer; Source: Pointer; Length: NativeUInt); inline;
procedure FillMemory(Destination: Pointer; Length: NativeUInt; Fill: Byte); inline;
procedure ZeroMemory(Destination: Pointer; Length: NativeUInt); inline;
function GetCurrentTime: DWORD; inline;
function UnlockResource(hResData: THandle): BOOL; inline;
function InterlockedExchangePointer(var Target: Pointer; Value: Pointer): Pointer; inline;
function InterlockedCompareExchangePointer(var Destination: Pointer; Exchange: Pointer; Comparand: Pointer): Pointer; inline;
function CreateWindow(lpClassName: LPCWSTR; lpWindowName: LPCWSTR; dwStyle: DWORD; X, Y, nWidth, nHeight: Integer;
  hWndParent: HWND; hMenu: HMENU; hInstance: HINST; lpParam: Pointer): HWND; inline;
function GetNextWindow(hWnd: HWND; uCmd: UINT): HWND; stdcall;

{ Delphi's StartDoc and ExtTextOut, whose plain names the metadata gives only Windows' printer escapes STARTDOC and
  EXTTEXTOUT (its routines are the A and W forms), which a root of the routine's name would find: the routines and their
  A and W forms with Delphi's parameters, each ExtTextOut with Delphi's overloads of a string, the rectangle by its
  pointer or as a TRect; and the two escapes under Delphi's names, its unit giving each escape whose name is a routine's
  a _ before it (_ABORTDOC, _ENDDOC, _STRETCHBLT) (TO-DO-PAS "Native Pascal: Winapi.Windows' StartDoc, ExtTextOut and
  ABORTPROC as Delphi Declares Them"). }
const
  _STARTDOC = 10;
  _EXTTEXTOUT = 512;

function StartDoc(DC: HDC; const p2: TDocInfo): Integer; stdcall; external gdi32 name 'StartDocW';
function StartDocA(DC: HDC; const p2: TDocInfoA): Integer; stdcall; external gdi32 name 'StartDocA';
function StartDocW(DC: HDC; const p2: TDocInfoW): Integer; stdcall; external gdi32 name 'StartDocW';
function ExtTextOut(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PWideChar; Count: Longint;
  Dx: PInteger): BOOL; stdcall; overload; external gdi32 name 'ExtTextOutW';
function ExtTextOut(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;
function ExtTextOut(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;
function ExtTextOutA(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PAnsiChar; Count: Longint;
  Dx: PInteger): BOOL; stdcall; overload; external gdi32 name 'ExtTextOutA';
function ExtTextOutA(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: AnsiString; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;
function ExtTextOutA(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: AnsiString; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;
function ExtTextOutW(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PWideChar; Count: Longint;
  Dx: PInteger): BOOL; stdcall; overload; external gdi32 name 'ExtTextOutW';
function ExtTextOutW(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;
function ExtTextOutW(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL; overload; inline;

{ Delphi's GetConsoleWindow, returning THandle where Microsoft's metadata gives HWND (TO-DO-PAS "Native Pascal:
  Winapi.Windows' GetConsoleWindow"). }
function GetConsoleWindow: THandle; stdcall; external kernel32 name 'GetConsoleWindow';
