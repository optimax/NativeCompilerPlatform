program ExternalParameters;
{ External routines' remaining parameters and results (TO-DO-PAS "Native Pascal: External Routines' Remaining
  Parameters"), as Delphi's Win64 calls pass them: a string as its characters with a #0 after them, a byte string as its
  bytes, a dynamic array as its first element's address, an object as its pointer, a routine's name given to a plain
  procedural type as its code (a callback; the overload of the type's signature), nil as nil; a record of 8 bytes returned in RAX, one of 16 where a hidden
  first parameter points, an object as its pointer; a Currency passed as its 8 bytes. }
uses
  System.SysUtils;

type
  TCompare = function(A, B: PInteger): Integer; cdecl;
  TCtrlHandler = function(CtrlType: Cardinal): LongBool; stdcall;
  TDivision = record
    Quotient, Remainder: Integer;
  end;
  TLongDivision = record
    Quotient, Remainder: Int64;
  end;
  TBox = class
    Value: Integer;
  end;

function lstrlenW(S: string): Integer; stdcall; external 'kernel32.dll';
function lstrlenA(const S: AnsiString): Integer; stdcall; external 'kernel32.dll';
function SetEnvironmentVariableW(const Name, Value: string): LongBool; stdcall; external 'kernel32.dll';
procedure RtlFillMemory(Destination: TArray<Byte>; Length: NativeUInt; Fill: Byte); stdcall; external 'kernel32.dll';
procedure qsort(Base: TArray<Integer>; Count, Width: NativeUInt; Compare: TCompare); cdecl; external 'msvcrt.dll';
function SetConsoleCtrlHandler(Handler: TCtrlHandler; Add: LongBool): LongBool; stdcall; external 'kernel32.dll';
function memmove(Destination: TBox; Source: Pointer; Count: NativeUInt): TBox; cdecl; external 'msvcrt.dll';
function cdiv(Numerator, Denominator: Integer): TDivision; cdecl; external 'msvcrt.dll' name 'div';
function lldiv(Numerator, Denominator: Int64): TLongDivision; cdecl; external 'ucrtbase.dll';
function VarCyMul(Left, Right: Currency; out Product: Currency): HRESULT; stdcall; external 'oleaut32.dll';

var
  Calls: Integer;

function Ascending(A, B: PInteger): Integer; cdecl;
begin
  Inc(Calls);
  Result := A^ - B^;
end;

function Descending(A, B: PInteger): Integer; cdecl;
begin
  Result := B^ - A^;
end;

function Order(X: Integer): Integer; overload;
begin
  Result := -X;
end;

function Order(A, B: PInteger): Integer; cdecl; overload;
begin
  Result := A^ - B^;
end;

function Ignore(CtrlType: Cardinal): LongBool; stdcall;
begin
  Result := True;
end;

var
  S: string;
  Bytes: TArray<Byte>;
  Numbers, Empty: TArray<Integer>;
  I: Integer;
  Box, Same: TBox;
  Division: TDivision;
  LongDivision: TLongDivision;
  Price: Currency;

begin
  S := 'Hello, World';
  WriteLn('strings: ', lstrlenW(S), ' ', lstrlenW(''), ' ', lstrlenW('caf' + #$E9), ' ', lstrlenA('bytes'), ' ', lstrlenA(''));
  WriteLn('environment: ', SetEnvironmentVariableW('NPAS_EXTERNAL', 'set from Pascal'), ' ', GetEnvironmentVariable('NPAS_EXTERNAL'));
  SetLength(Bytes, 6);
  RtlFillMemory(Bytes, 4, 7);
  Write('array:');
  for I := 0 to High(Bytes) do
    Write(' ', Bytes[I]);
  WriteLn;
  Numbers := [5, 3, 9, 1, 7, 2];
  qsort(Numbers, Length(Numbers), SizeOf(Integer), Ascending);
  Write('sorted:');
  for I := 0 to High(Numbers) do
    Write(' ', Numbers[I]);
  WriteLn(' (', Calls > 0, ')');
  qsort(Numbers, Length(Numbers), SizeOf(Integer), @Descending);
  Write('descending:');
  for I := 0 to High(Numbers) do
    Write(' ', Numbers[I]);
  WriteLn;
  qsort(Empty, 0, SizeOf(Integer), Ascending);
  Numbers := [4, 8, 6];
  qsort(Numbers, Length(Numbers), SizeOf(Integer), Order);
  WriteLn('overloaded: ', Numbers[0], ' ', Numbers[1], ' ', Numbers[2], ' ', Order(3));
  WriteLn('handlers: ', SetConsoleCtrlHandler(Ignore, True), ' ', SetConsoleCtrlHandler(Ignore, False), ' ', SetConsoleCtrlHandler(nil, True),
    ' ', SetConsoleCtrlHandler(nil, False));
  Box := TBox.Create;
  Box.Value := 42;
  Same := memmove(Box, nil, 0);
  WriteLn('object: ', Same = Box, ' ', Same.Value);
  Box.Free;
  Division := cdiv(47, 5);
  WriteLn('div: ', Division.Quotient, ' ', Division.Remainder);
  Division := cdiv(-47, 5);
  WriteLn('div: ', Division.Quotient, ' ', Division.Remainder);
  LongDivision := lldiv(10000000000007, 1000);
  WriteLn('lldiv: ', LongDivision.Quotient, ' ', LongDivision.Remainder);
  WriteLn('currency: ', VarCyMul(12.5, 4.25, Price), ' ', CurrToStr(Price));
end.
(* Output:
strings: 12 0 4 5 0
environment: TRUE set from Pascal
array: 7 7 7 7 0 0
sorted: 1 2 3 5 7 9 (TRUE)
descending: 9 7 5 3 2 1
overloaded: 4 6 8 -3
handlers: TRUE TRUE TRUE TRUE
object: TRUE 42
div: 9 2
div: -9 -2
lldiv: 10000000000 7
currency: 0 53.125
*)
