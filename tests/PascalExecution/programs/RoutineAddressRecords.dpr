program RoutineAddressRecords;
{ The address of a routine of records and reals (TO-DO-PAS "Native Pascal: The Address of a Routine of Record and Real
  Parameters"), as dcc64 37.0 passes them: gdi32's EnumFonts and EnumFontFamiliesEx call routines of const records
  (TLogFont, TTextMetric, ENUMLOGFONTEXW's layout), which come by their addresses; user32's CallWindowProcW, given
  routines' addresses as Pointers, passes four integer registers, so a record of 1, 2, 4 or 8 bytes (a static array, a
  set, a Currency, a Comp, a record of a Double or of Singles too) comes as the integer of its bytes, one of another size
  (a Real48 too), a const one beyond 8 bytes and a const [Ref] one as its address, a value record's being the caller's
  copy, which the routine copies; a result of 1, 2, 4 or 8 bytes comes back as the integer of its bytes, one of another
  size where a hidden first parameter points, whose address it returns; msvcrt's qsort calls comparisons of const records
  beyond 8 bytes, of const [Ref] records of 8 and of value records. Routines of Doubles, Singles and Extendeds, their
  results too, are called through a record's fields of stdcall and cdecl types, in their XMM registers and on the stack;
  their addresses are compared and stored. An external routine's address takes a record and reals as Windows passes them
  too: user32's MonitorFromPoint of an 8-byte record called by CallWindowProcW, msvcrt's pow of Doubles through a Pointer
  cast to its type. The font enumeration's records and TRUETYPE_FONTTYPE are Winapi.Windows' TEnumLogFontEx,
  ENUMLOGFONTW, TNewTextMetric and TNewTextMetricEx, of Delphi's sizes (TO-DO-PAS "Compile VCL: Winapi.Windows' Font
  Enumeration Types"). }
uses
  Winapi.Windows;

type
  TSmall = record A, B: Word; end;
  TPair = record X, Y: Integer; end;
  TOdd = record A, B, C: Byte; end;
  TBig = record A, B, C, D: Integer; end;
  TArr2 = array[0..1] of Integer;
  TArr3 = array[0..2] of Byte;
  TSet4 = set of 0..31;
  TSet32 = set of Byte;
  TDoubleRec = record X: Double; end;
  TSingleRec = record X: Single; end;
  TTwoSingles = record X, Y: Single; end;

  TReal = function(X: Double; Y: Single; N: Integer): Double; stdcall;
  TSingleFn = function(X: Single): Single; stdcall;
  TMix = function(A: Integer; X: Double; B: Int64; Y: Single): Double; stdcall;
  TSix = function(A: Double; B: Integer; C: Single; D: Int64; E: Double; F: Single): Extended; cdecl;
  TExt = function(var X: Double; E: Extended): Boolean; stdcall;
  TPow = function(X, Y: Double): Double; cdecl;
  THolder = record
    Real: TReal;
    Sing: TSingleFn;
    Mix: TMix;
    Six: TSix;
    Ext: TExt;
  end;

var
  Fonts, Arial, TrueType, Families, I: Integer;
  DC: HDC;
  LF: TLogFont;
  P: Pointer;
  R: NativeInt;
  Pr: TPair;
  Sm: TSmall;
  Od: TOdd;
  Bg, Buf: TBig;
  A2: TArr2;
  A3: TArr3;
  S4: TSet4;
  S32: TSet32;
  C, C2: Currency;
  Cp: Comp;
  DR: TDoubleRec;
  SR: TSingleRec;
  TS: TTwoSingles;
  X48: Real48;
  Bigs: array[0..3] of TBig;
  Pairs: array[0..3] of TPair;
  H: THolder;
  D: Double;

function CallProc(Proc: Pointer; Wnd: NativeUInt; Msg: Cardinal; WParam: NativeUInt; LParam: NativeInt): NativeInt; stdcall;
  external 'user32.dll' name 'CallWindowProcW';
procedure qsort(Base: Pointer; Count, Size: NativeUInt; Compare: Pointer); cdecl; external 'msvcrt.dll';
function MonitorAt(Pt: TPair; Flags: DWORD): NativeUInt; stdcall; external 'user32.dll' name 'MonitorFromPoint';
function pow(X, Y: Double): Double; cdecl; external 'msvcrt.dll';

function CountFont(const LogFont: TLogFont; const Metric: TTextMetric; FontType: DWORD; Data: LPARAM): Integer; stdcall;
var
  S: string;
begin
  Inc(PInteger(Data)^);
  S := LogFont.lfFaceName;
  if S = 'Arial' then
  begin
    Inc(Arial);
    if (FontType and TRUETYPE_FONTTYPE <> 0) and (Metric.tmHeight > 0) and (Metric.tmAveCharWidth > 0) then
      Inc(TrueType);
  end;
  Result := 1;
end;

function CountFamily(const Font: TEnumLogFontEx; const Metric: TNewTextMetricEx; FontType: DWORD; Data: LPARAM): Integer; stdcall;
var
  S: string;
  Short: ^ENUMLOGFONTW;
  Tm: ^TNewTextMetric;
begin
  Short := @Font;
  Tm := @Metric.ntmTm;
  S := Short^.elfLogFont.lfFaceName;
  if (S = 'Arial') and (FontType and TRUETYPE_FONTTYPE <> 0) and (Tm^.tmHeight > 0) and (Font.elfFullName[0] = 'A') then
    Inc(Families, Data);
  Result := 1;
end;

function Records(P: TPair; S: TSmall; const B: TBig; O: TOdd): NativeInt; stdcall;
begin
  Writeln('Records ', P.X, ' ', P.Y, ' ', S.A, ' ', S.B, ' ', B.A, ' ', B.D, ' ', O.A, ' ', O.C);
  Result := 7;
end;

function Refs(const [Ref] P: TPair; const S: TSmall; B: TBig; const O: TOdd): NativeInt; stdcall;
begin
  Writeln('Refs ', P.X, ' ', P.Y, ' ', S.A, ' ', S.B, ' ', B.A, ' ', B.D, ' ', O.A, ' ', O.C);
  B.A := 99;
  Result := 8;
end;

function Arrays(A: TArr2; S: TSet4; const L: TSet32; T: TArr3): NativeInt; stdcall;
begin
  Writeln('Arrays ', A[0], ' ', A[1], ' ', 3 in S, ' ', 4 in S, ' ', 200 in L, ' ', 201 in L, ' ', T[0], ' ', T[2]);
  Result := 9;
end;

function Money(C: Currency; Cp: Comp; const D: Currency; X: Integer): NativeInt; stdcall;
begin
  Writeln('Money ', C:0:4, ' ', Cp:0:0, ' ', D:0:4, ' ', X);
  Result := 10;
end;

function RealRecords(D: TDoubleRec; S: TSingleRec; T: TTwoSingles; X: Real48): NativeInt; stdcall;
begin
  Writeln('Real records ', D.X:0:3, ' ', S.X:0:3, ' ', T.X:0:3, ' ', T.Y:0:3, ' ', X:0:3);
  Result := 11;
end;

function PairResult(A, B: Integer): TPair; stdcall;
begin
  Result.X := A * 2;
  Result.Y := B * 3;
end;

function BigResult(A, B, C: Integer): TBig; stdcall;
begin
  Result.A := A;
  Result.B := B;
  Result.C := C;
  Result.D := 44;
end;

function OddResult(A: Integer): TOdd; stdcall;
begin
  Result.A := A;
  Result.B := A + 1;
  Result.C := A + 2;
end;

function CurrResult(A: Integer): Currency; stdcall;
begin
  Result := A + 0.5;
end;

function DoubleRecResult(N: Integer): TDoubleRec; stdcall;
begin
  Result.X := N + 0.25;
end;

function TwoSinglesResult(N: Integer): TTwoSingles; stdcall;
begin
  Result.X := N + 0.5;
  Result.Y := N + 0.75;
end;

function Real48Result(N: Integer): Real48; stdcall;
begin
  Result := N + 0.5;
end;

function CompareBig(const A, B: TBig): Integer; cdecl;
begin
  Result := A.A - B.A;
end;

function ComparePairs(const [Ref] A, B: TPair): Integer; cdecl;
begin
  Result := A.X - B.X;
end;

function CompareBigValue(A, B: TBig): Integer; cdecl;
begin
  Result := B.D - A.D;
end;

function RealFn(X: Double; Y: Single; N: Integer): Double; stdcall;
begin
  Result := X * Y + N;
end;

function SingleFn(X: Single): Single; stdcall;
begin
  Result := X / 4;
end;

function MixFn(A: Integer; X: Double; B: Int64; Y: Single): Double; stdcall;
begin
  Result := A + X * 10 + B * 100 + Y * 1000;
end;

function SixFn(A: Double; B: Integer; C: Single; D: Int64; E: Double; F: Single): Extended; cdecl;
begin
  Result := A + B * 10 + C * 100 + D * 1000 + E * 10000 + F * 100000;
end;

function ExtFn(var X: Double; E: Extended): Boolean; stdcall;
begin
  X := X + E;
  Result := X > 10;
end;

begin
  DC := GetDC(0);
  EnumFonts(DC, nil, @CountFont, LPARAM(@Fonts));
  Writeln('EnumFonts ', Fonts > 10, ' ', Arial > 0, ' ', TrueType > 0);
  FillChar(LF, SizeOf(LF), 0);
  LF.lfCharSet := DEFAULT_CHARSET;
  EnumFontFamiliesEx(DC, LF, @CountFamily, 3, 0);
  Writeln('EnumFontFamiliesEx ', Families > 0, ' ', Families mod 3);
  Writeln('Font records ', SizeOf(TEnumLogFontEx), ' ', SizeOf(ENUMLOGFONTW), ' ', SizeOf(TNewTextMetric), ' ', SizeOf(TNewTextMetricEx));
  ReleaseDC(0, DC);
  P := @CountFont;
  Writeln('Stored ', P = @CountFont, ' ', P <> @CountFamily, ' ', Addr(CountFont) = P);

  Pr.X := 3; Pr.Y := 5;
  Sm.A := 6; Sm.B := 7;
  Bg.A := 11; Bg.B := 12; Bg.C := 13; Bg.D := 14;
  Od.A := 21; Od.B := 22; Od.C := 23;
  R := CallProc(@Records, PNativeUInt(@Pr)^, PCardinal(@Sm)^, NativeUInt(@Bg), NativeInt(@Od));
  Writeln('-> ', R);
  R := CallProc(@Refs, NativeUInt(@Pr), PCardinal(@Sm)^, NativeUInt(@Bg), NativeInt(@Od));
  Writeln('-> ', R, ' ', Bg.A);
  A2[0] := 31; A2[1] := 32;
  S4 := [3, 9];
  S32 := [200];
  A3[0] := 41; A3[1] := 42; A3[2] := 43;
  R := CallProc(@Arrays, PNativeUInt(@A2)^, PCardinal(@S4)^, NativeUInt(@S32), NativeInt(@A3));
  Writeln('-> ', R);
  C := 1.5;
  Cp := 77;
  C2 := -2.25;
  R := CallProc(@Money, PNativeUInt(@C)^, Cardinal(PNativeUInt(@Cp)^), PNativeUInt(@C2)^, 5);
  Writeln('-> ', R);
  DR.X := 1.5;
  SR.X := 2.5;
  TS.X := 3.5;
  TS.Y := 4.5;
  X48 := 6.25;
  R := CallProc(@RealRecords, PNativeUInt(@DR)^, PCardinal(@SR)^, PNativeUInt(@TS)^, NativeInt(@X48));
  Writeln('-> ', R);

  R := CallProc(@PairResult, 4, 5, 0, 0);
  Writeln('PairResult ', R and $FFFFFFFF, ' ', R shr 32);
  FillChar(Buf, SizeOf(Buf), 0);
  R := CallProc(@BigResult, NativeUInt(@Buf), 5, 6, 7);
  Writeln('BigResult ', Buf.A, ' ', Buf.B, ' ', Buf.C, ' ', Buf.D, ' ', R = NativeInt(@Buf));
  FillChar(Od, SizeOf(Od), 0);
  R := CallProc(@OddResult, NativeUInt(@Od), 50, 0, 0);
  Writeln('OddResult ', Od.A, ' ', Od.B, ' ', Od.C, ' ', R = NativeInt(@Od));
  R := CallProc(@CurrResult, 2, 0, 0, 0);
  Writeln('CurrResult ', R);
  R := CallProc(@DoubleRecResult, 3, 0, 0, 0);
  PNativeInt(@DR)^ := R;
  Writeln('DoubleRecResult ', DR.X:0:3);
  R := CallProc(@TwoSinglesResult, 3, 0, 0, 0);
  PNativeInt(@TS)^ := R;
  Writeln('TwoSinglesResult ', TS.X:0:3, ' ', TS.Y:0:3);
  FillChar(X48, SizeOf(X48), 0);
  R := CallProc(@Real48Result, NativeUInt(@X48), 7, 0, 0);
  Writeln('Real48Result ', X48:0:3, ' ', R = NativeInt(@X48));

  for I := 0 to 3 do
  begin
    Bigs[I].A := (I * 7) mod 4;
    Bigs[I].D := I;
    Pairs[I].X := (I * 3) mod 4;
    Pairs[I].Y := I;
  end;
  qsort(@Bigs[0], 4, SizeOf(TBig), @CompareBig);
  Write('Bigs');
  for I := 0 to 3 do
    Write(' ', Bigs[I].A, ':', Bigs[I].D);
  Writeln;
  qsort(@Pairs[0], 4, SizeOf(TPair), @ComparePairs);
  Write('Pairs');
  for I := 0 to 3 do
    Write(' ', Pairs[I].X, ':', Pairs[I].Y);
  Writeln;
  qsort(@Bigs[0], 4, SizeOf(TBig), @CompareBigValue);
  Write('Bigs by D');
  for I := 0 to 3 do
    Write(' ', Bigs[I].A, ':', Bigs[I].D);
  Writeln;

  H.Real := RealFn;
  H.Sing := @SingleFn;
  H.Mix := MixFn;
  H.Six := SixFn;
  H.Ext := ExtFn;
  Writeln('Real ', H.Real(1.5, 2.25, 3):0:4);
  Writeln('Single ', H.Sing(3):0:4);
  Writeln('Mix ', H.Mix(1, 2.5, 3, 4.25):0:4);
  Writeln('Six ', H.Six(1, 2, 3, 4, 5, 6.5):0:4);
  D := 7.5;
  Writeln('Ext ', H.Ext(D, 3.25), ' ', D:0:4);
  Writeln('Compared ', @H.Real = @RealFn, ' ', @H.Sing <> @SingleFn, ' ', Assigned(H.Mix));
  P := @SixFn;
  Writeln('Stored reals ', P = @SixFn, ' ', P = @H.Six, ' ', SizeOf(THolder));

  Pr.X := 0; Pr.Y := 0;
  R := CallProc(@MonitorAt, PNativeUInt(@Pr)^, 1, 0, 0);
  Writeln('MonitorFromPoint ', R <> 0, ' ', NativeUInt(R) = MonitorAt(Pr, 1));
  Pr.X := -100000; Pr.Y := -100000;
  Writeln('Nowhere ', CallProc(@MonitorAt, PNativeUInt(@Pr)^, 0, 0, 0), ' ', MonitorAt(Pr, 0));
  P := @pow;
  Writeln('pow ', TPow(P)(2, 10):0:1, ' ', TPow(P)(9, 0.5):0:1, ' ', P = @pow);
end.

(* Output:
EnumFonts TRUE TRUE TRUE
EnumFontFamiliesEx TRUE 0
Font records 348 284 76 100
Stored TRUE TRUE TRUE
Records 3 5 6 7 11 14 21 23
-> 7
Refs 3 5 6 7 11 14 21 23
-> 8 11
Arrays 31 32 TRUE FALSE TRUE FALSE 41 43
-> 9
Money 1.5000 77 -2.2500 5
-> 10
Real records 1.500 2.500 3.500 4.500 6.250
-> 11
PairResult 8 15
BigResult 5 6 7 44 TRUE
OddResult 50 51 52 TRUE
CurrResult 25000
DoubleRecResult 3.250
TwoSinglesResult 3.500 3.750
Real48Result 7.500 TRUE
Bigs 0:0 1:3 2:2 3:1
Pairs 0:0 1:3 2:2 3:1
Bigs by D 1:3 2:2 3:1 0:0
Real 6.3750
Single 0.7500
Mix 4576.0000
Six 704321.0000
Ext TRUE 10.7500
Compared TRUE FALSE TRUE
Stored reals TRUE TRUE 40
MonitorFromPoint TRUE TRUE
Nowhere 0 0
pow 1024.0 3.0 TRUE
*)
