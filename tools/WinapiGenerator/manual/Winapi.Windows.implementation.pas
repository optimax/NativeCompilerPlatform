function Succeeded(Status: HRESULT): Boolean;
begin
  Result := Status >= 0;
end;

function Failed(Status: HRESULT): Boolean;
begin
  Result := Status < 0;
end;

function MakeWord(A, B: Byte): Word;
begin
  Result := Word(A) or (Word(B) shl 8);
end;

function MakeLong(A, B: Word): Longint;
begin
  Result := Longint(Cardinal(A) or (Cardinal(B) shl 16));
end;

{ The three are a Longint's 32 bits widened with their sign, as C's MAKEWPARAM's and Delphi's are on Win64. }
function MakeWParam(l, h: Word): WPARAM;
begin
  Result := WPARAM(NativeInt(MakeLong(l, h)));
end;

function MakeLParam(l, h: Word): LPARAM;
begin
  Result := MakeLong(l, h);
end;

function MakeLResult(l, h: Word): LRESULT;
begin
  Result := MakeLong(l, h);
end;

function HiWord(L: DWORD): Word;
begin
  Result := Word(L shr 16);
end;

function HiByte(W: Word): Byte;
begin
  Result := Byte(W shr 8);
end;

function RGB(r, g, b: Byte): COLORREF;
begin
  Result := COLORREF(Cardinal(r) or (Cardinal(g) shl 8) or (Cardinal(b) shl 16));
end;

function GetRValue(rgb: DWORD): Byte;
begin
  Result := Byte(rgb);
end;

function GetGValue(rgb: DWORD): Byte;
begin
  Result := Byte(rgb shr 8);
end;

function GetBValue(rgb: DWORD): Byte;
begin
  Result := Byte(rgb shr 16);
end;

function MakeROP4(fore, back: DWORD): DWORD;
begin
  Result := ((back shl 8) and $FF000000) or fore;
end;

function Is_IntResource(lpszType: PChar): BOOL;
begin
  Result := NativeUInt(lpszType) shr 16 = 0;
end;

function SmallPointToPoint(const P: TSmallPoint): TPoint;
begin
  Result.X := P.x;
  Result.Y := P.y;
end;

function PointToSmallPoint(const P: TPoint): TSmallPoint;
begin
  Result.x := SmallInt(P.X);
  Result.y := SmallInt(P.Y);
end;

function PointToLParam(P: TPoint): LPARAM;
begin
  Result := LPARAM(NativeInt(Longint(Cardinal(P.X and $FFFF) or (Cardinal(P.Y) shl 16))));
end;

{ A rotation gesture's angle, its argument's 16 bits over -2 pi to 2 pi. }
function RotateAngleFromArgument(Arg: Word): Double;
begin
  Result := Arg / 65535.0 * 4.0 * Pi - 2.0 * Pi;
end;

{ An inertia vector, in the upper 32 bits of a gesture's argument: x its low 16, y its high 16. }
function InertiaVectorFromArgument(Arg: UInt64): TSmallPoint;
begin
  Result.x := SmallInt(Word(Arg shr 32));
  Result.y := SmallInt(Word(Arg shr 48));
end;

procedure MoveMemory(Destination: Pointer; Source: Pointer; Length: NativeUInt);
begin
  Move(Source^, Destination^, Length);
end;

procedure CopyMemory(Destination: Pointer; Source: Pointer; Length: NativeUInt);
begin
  Move(Source^, Destination^, Length);
end;

procedure FillMemory(Destination: Pointer; Length: NativeUInt; Fill: Byte);
begin
  FillChar(Destination^, Length, Fill);
end;

procedure ZeroMemory(Destination: Pointer; Length: NativeUInt);
begin
  FillChar(Destination^, Length, 0);
end;

function GetCurrentTime: DWORD;
begin
  Result := GetTickCount;
end;

{ A resource needs no unlocking since 32-bit Windows. }
function UnlockResource(hResData: THandle): BOOL;
begin
  Result := False;
end;

function InterlockedExchangePointer(var Target: Pointer; Value: Pointer): Pointer;
begin
  Result := AtomicExchange(Target, Value);
end;

function InterlockedCompareExchangePointer(var Destination: Pointer; Exchange: Pointer; Comparand: Pointer): Pointer;
begin
  Result := AtomicCmpExchange(Destination, Exchange, Comparand);
end;

function CreateWindow(lpClassName: LPCWSTR; lpWindowName: LPCWSTR; dwStyle: DWORD; X, Y, nWidth, nHeight: Integer;
  hWndParent: HWND; hMenu: HMENU; hInstance: HINST; lpParam: Pointer): HWND;
begin
  Result := CreateWindowEx(0, lpClassName, lpWindowName, dwStyle, X, Y, nWidth, nHeight, hWndParent, hMenu, hInstance, lpParam);
end;

function GetNextWindow; external user32 name 'GetWindow';

const
  NonClientMetricsSize = SizeOf(TNonClientMetricsW);

class function TNonClientMetricsHelper.SizeOf: Integer;
begin
  Result := NonClientMetricsSize;
end;

{ ExtTextOut's overloads of a string: the external routine given the string's characters, and the rectangle's address. }
function ExtTextOut(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutW(DC, X, Y, Options, Rect, PWideChar(Str), Count, Dx);
end;

function ExtTextOut(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutW(DC, X, Y, Options, @Rect, PWideChar(Str), Count, Dx);
end;

function ExtTextOutA(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: AnsiString; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutA(DC, X, Y, Options, Rect, PAnsiChar(Str), Count, Dx);
end;

function ExtTextOutA(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: AnsiString; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutA(DC, X, Y, Options, @Rect, PAnsiChar(Str), Count, Dx);
end;

function ExtTextOutW(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutW(DC, X, Y, Options, Rect, PWideChar(Str), Count, Dx);
end;

function ExtTextOutW(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: string; Count: Longint;
  Dx: PInteger): BOOL;
begin
  Result := ExtTextOutW(DC, X, Y, Options, @Rect, PWideChar(Str), Count, Dx);
end;
