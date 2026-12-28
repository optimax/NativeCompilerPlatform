program ExternalAddresses;
{ External routines' addresses (TO-DO-PAS "Native Pascal: External Routines' Addresses"), as Delphi gives them: an
  external routine given to a procedural variable and called through it, with each kind of parameter and result the
  frontend passes an import (integers, a string, a byte string, a dynamic array, a var and an out parameter, a record by
  its address and one as the integer of its bytes, a character, reals, an object, records returned, a Currency); its
  address, @ and Addr, a pointer to code that calls the import, never nil, a delayed routine's included, and called
  through a Pointer cast to its type, or given to a procedural variable with @F :=; procedural values compared. }
uses
  System.SysUtils;

type
  TPoint = record
    X, Y: Integer;
  end;
  TRect = record
    Left, Top, Right, Bottom: Integer;
  end;
  TDivision = record
    Quotient, Remainder: Integer;
  end;
  TLongDivision = record
    Quotient, Remainder: Int64;
  end;
  TBox = class
    Value: Integer;
  end;
  TMulDiv = function(Number, Numerator, Denominator: Integer): Integer; stdcall;
  TLength = function(S: string): Integer; stdcall;
  TLengthA = function(const S: AnsiString): Integer; stdcall;
  TCharsLength = function(S: PChar): Integer; stdcall;
  TFill = procedure(Destination: TArray<Byte>; Length: NativeUInt; Fill: Byte); stdcall;
  TCounter = function(var Count: Int64): LongBool; stdcall;
  TInside = function(const Rect: TRect; P: TPoint): LongBool; stdcall;
  TAlpha = function(C: Char): LongBool; stdcall;
  TPower = function(X, Y: Double): Double; cdecl;
  TMover = function(Destination: TBox; Source: Pointer; Count: NativeUInt): TBox; cdecl;
  TDivide = function(Numerator, Denominator: Integer): TDivision; cdecl;
  TLongDivide = function(Numerator, Denominator: Int64): TLongDivision; cdecl;
  TProduct = function(Left, Right: Currency; out Product: Currency): HRESULT; stdcall;
  TTicks = function: Cardinal; stdcall;
  TTicks64 = function: UInt64; stdcall;
  TPause = procedure(Milliseconds: Cardinal); stdcall;

function MulDiv(Number, Numerator, Denominator: Integer): Integer; stdcall; external 'kernel32.dll';
function lstrlenW(S: string): Integer; stdcall; external 'kernel32.dll';
function lstrlenA(const S: AnsiString): Integer; stdcall; external 'kernel32.dll';
function CharsLength(S: PChar): Integer; stdcall; external 'kernel32.dll' name 'lstrlenW';
procedure RtlFillMemory(Destination: TArray<Byte>; Length: NativeUInt; Fill: Byte); stdcall; external 'kernel32.dll';
function QueryPerformanceCounter(var Count: Int64): LongBool; stdcall; external 'kernel32.dll';
function PtInRect(const Rect: TRect; P: TPoint): LongBool; stdcall; external 'user32.dll';
function IsCharAlphaW(C: Char): LongBool; stdcall; external 'user32.dll';
function pow(X, Y: Double): Double; cdecl; external 'msvcrt.dll';
function memmove(Destination: TBox; Source: Pointer; Count: NativeUInt): TBox; cdecl; external 'msvcrt.dll';
function cdiv(Numerator, Denominator: Integer): TDivision; cdecl; external 'msvcrt.dll' name 'div';
function lldiv(Numerator, Denominator: Int64): TLongDivision; cdecl; external 'ucrtbase.dll';
function VarCyMul(Left, Right: Currency; out Product: Currency): HRESULT; stdcall; external 'oleaut32.dll';
function GetTickCount: Cardinal; stdcall; external 'kernel32.dll';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' delayed;
procedure Sleep(Milliseconds: Cardinal); stdcall; external 'kernel32.dll';

var
  MulDivOf: TMulDiv;
  LengthOf: TLength;
  LengthAOf: TLengthA;
  Fill: TFill;
  Counter: TCounter;
  Inside: TInside;
  Alpha: TAlpha;
  Power: TPower;
  Mover: TMover;
  Divide: TDivide;
  LongDivide: TLongDivide;
  Product: TProduct;
  Ticks: TTicks;
  Ticks64: TTicks64;
  Pause: TPause;
  P, Q: Pointer;
  Count: Int64;
  Rect: TRect;
  Point: TPoint;
  Bytes: TArray<Byte>;
  I: Integer;
  Box: TBox;
  Price: Currency;

begin
  // Procedural variables given external routines, called through them.
  MulDivOf := MulDiv;
  WriteLn('integers: ', MulDivOf(1000000, 300000, 1000), ' ', MulDivOf(10, 6, 4));
  LengthOf := lstrlenW;
  LengthAOf := lstrlenA;
  WriteLn('strings: ', LengthOf('Hello, World'), ' ', LengthOf(''), ' ', LengthAOf('bytes'));
  Fill := RtlFillMemory;
  SetLength(Bytes, 5);
  Fill(Bytes, 3, 9);
  Write('array:');
  for I := 0 to High(Bytes) do
    Write(' ', Bytes[I]);
  WriteLn;
  Counter := QueryPerformanceCounter;
  Count := 0;
  WriteLn('var: ', Counter(Count), ' ', Count > 0);
  Inside := PtInRect;
  Rect.Left := 0;
  Rect.Top := 0;
  Rect.Right := 10;
  Rect.Bottom := 10;
  Point.X := 5;
  Point.Y := 5;
  Write('records: ', Inside(Rect, Point));
  Point.X := 15;
  WriteLn(' ', Inside(Rect, Point));
  Alpha := IsCharAlphaW;
  WriteLn('characters: ', Alpha('a'), ' ', Alpha('1'));
  Power := pow;
  WriteLn('reals: ', Power(2, 10):0:0, ' ', Power(9, 0.5):0:1);
  Mover := memmove;
  Box := TBox.Create;
  Box.Value := 42;
  WriteLn('object: ', Mover(Box, nil, 0) = Box, ' ', Mover(Box, nil, 0).Value);
  Box.Free;
  Divide := cdiv;
  LongDivide := lldiv;
  WriteLn('results: ', Divide(47, 5).Quotient, ' ', Divide(47, 5).Remainder, ' ', LongDivide(10000000000007, 1000).Quotient, ' ',
    LongDivide(10000000000007, 1000).Remainder);
  Product := VarCyMul;
  WriteLn('currency: ', Product(12.5, 4.25, Price), ' ', CurrToStr(Price));
  Ticks := GetTickCount;
  Pause := Sleep;
  Pause(1);
  WriteLn('no parameters: ', Ticks() > 0, ' ', Assigned(Ticks), ' ', @Ticks = @GetTickCount, ' ', @Pause = @Sleep);
  Ticks := nil;
  WriteLn('compared: ', @MulDivOf = @MulDiv, ' ', Assigned(Ticks), ' ', @Ticks = @GetTickCount);

  // Addresses: pointers to code that calls the import, never nil.
  P := @MulDiv;
  Q := Addr(MulDiv);
  WriteLn('addresses: ', P <> nil, ' ', P = Q, ' ', Assigned(@GetTickCount64), ' ', @GetTickCount <> nil, ' ', P = @CharsLength);
  WriteLn('through pointers: ', TMulDiv(P)(1000000, 300000, 1000), ' ', TCharsLength(@CharsLength)('Pascal'), ' ', TAlpha(@IsCharAlphaW)('Z'));
  P := @QueryPerformanceCounter;
  Count := 0;
  WriteLn('var through a pointer: ', TCounter(P)(Count), ' ', Count > 0);
  @Counter := @QueryPerformanceCounter;
  Count := 0;
  WriteLn('@F := @R: ', Counter(Count), ' ', Count > 0);
  P := @Sleep;
  TPause(P)(1);
  Ticks64 := TTicks64(@GetTickCount64);
  WriteLn('delayed: ', Ticks64() > 0);
end.
(* Output:
integers: 300000000 15
strings: 12 0 5
array: 9 9 9 0 0
var: TRUE TRUE
records: TRUE FALSE
characters: TRUE FALSE
reals: 1024 3.0
object: TRUE 42
results: 9 2 10000000000 7
currency: 0 53.125
no parameters: TRUE TRUE TRUE TRUE
compared: TRUE FALSE FALSE
addresses: TRUE TRUE TRUE TRUE FALSE
through pointers: 300000000 6 TRUE
var through a pointer: TRUE TRUE
@F := @R: TRUE TRUE
delayed: TRUE
*)
