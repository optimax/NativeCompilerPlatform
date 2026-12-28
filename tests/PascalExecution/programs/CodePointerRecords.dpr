program CodePointerRecords;
{ Code pointers of record parameters (TO-DO-PAS "Native Pascal: Code Pointers of Record Parameters"), as dcc64 37.0
  passes them: a procedural type declared with a calling convention whose parameters include records, static arrays,
  sets or Currencies by value or const, or whose result is a record or a Currency, is a code pointer, a field of a packed
  record too; a call through it, through a Pointer cast to it, through a variable given an untyped Pointer or a field's
  code, passes a record of 1, 2, 4 or 8 bytes as the integer of its bytes, one of another size by its address, and one
  declared [Ref] (const [Ref], [Ref] alone, an Integer too) by its address, as an external routine's call does, and
  takes a record's result of 1, 2, 4 or 8 bytes as the integer of its bytes, one of another size from where a hidden
  first parameter points. Windows' user32 PtInRect (a const TRect by its address, a TPoint by its bits),
  MonitorFromPoint, comctl32's InitCommonControlsEx (a const [Ref] record of 8 bytes) and msvcrt's div and ldiv (a record
  result of 8 bytes) are called through GetProcAddress's pointers, the program's routines through their addresses, and
  msvcrt's qsort and gdi32's EnumFontsW are given routines through such types. A nil pointer is no routine, and two
  values of one pointer are equal. }

type
  TPt = record X, Y: Integer; end;
  TRc = record Left, Top, Right, Bottom: Integer; end;
  TSmall = record A, B: Word; end;
  TOdd = record A, B, C: Byte; end;
  TBig = record A, B, C, D: Integer; end;
  TArr2 = array[0..1] of Integer;
  TArr3 = array[0..2] of Byte;
  TSet4 = set of 0..31;
  TSet32 = set of Byte;
  TDivT = record Quot, Rem: Integer; end;
  TIcc = record Size, Classes: Cardinal; end;
  TFaceName = array[0..31] of WideChar;
  TLogFontW = record
    Height, Width, Escapement, Orientation, Weight: Integer;
    Italic, Underline, StrikeOut, CharSet, OutPrecision, ClipPrecision, Quality, PitchAndFamily: Byte;
    FaceName: TFaceName;
  end;
  TTextMetricW = record
    Height, Ascent, Descent, InternalLeading, ExternalLeading, AveCharWidth, MaxCharWidth, Weight, Overhang: Integer;
    DigitizedAspectX, DigitizedAspectY: Integer;
    FirstChar, LastChar, DefaultChar, BreakChar: WideChar;
    Italic, Underlined, StruckOut, PitchAndFamily, CharSet: Byte;
  end;

  TPtInRect = function(const R: TRc; P: TPt): LongBool; stdcall;
  TMonitorFromPoint = function(P: TPt; Flags: Cardinal): NativeUInt; stdcall;
  TInitCommonControlsEx = function(const [Ref] Icc: TIcc): LongBool; stdcall;
  TDiv = function(Num, Den: Integer): TDivT; cdecl;
  TRecords = function(P: TPt; S: TSmall; const B: TBig; O: TOdd): NativeInt; stdcall;
  TRefs = function(const [Ref] P: TPt; const S: TSmall; B: TBig; const [Ref] O: TOdd): NativeInt; stdcall;
  TArrays = function(A: TArr2; S: TSet4; const L: TSet32; T: TArr3): NativeInt; stdcall;
  TMoney = function(C: Currency; const D: Currency; N: Integer): NativeInt; cdecl;
  TPtResult = function(A, B: Integer): TPt; stdcall;
  TBigResult = function(A, B, C: Integer): TBig; stdcall;
  TOddResult = function(A: Integer): TOdd; stdcall;
  TCompare = function(const A, B: TBig): Integer; cdecl;
  TFontEnum = function(const LogFont: TLogFontW; const Metric: TTextMetricW; FontType: Cardinal; Data: NativeInt): Integer; stdcall;
  TRefInt = function(const [Ref] I: Integer; [Ref] R: TPt): NativeInt; stdcall;
  TTwoPointers = function(P, Q: Pointer): NativeInt; stdcall;
  TCurrResult = function(A: Integer): Currency; stdcall;

  THolder = packed record
    Tag: Byte;
    Records: TRecords;
    PtResult: TPtResult;
    BigResult: TBigResult;
    Compare: TCompare;
  end;

const
  THolderSize = SizeOf(THolder);

var
  User32, Comctl32, Msvcrt: NativeUInt;
  P: Pointer;
  R: TRc;
  Pt: TPt;
  Sm: TSmall;
  Od: TOdd;
  Bg: TBig;
  A2: TArr2;
  A3: TArr3;
  S4: TSet4;
  S32: TSet32;
  C: Currency;
  Icc: TIcc;
  D: TDivT;
  H: THolder;
  Monitor: TMonitorFromPoint;
  Divide: TDiv;
  Bigs: array[0..3] of TBig;
  I, Fonts: Integer;
  DC: NativeUInt;
  N: Integer;
  F, G: TRecords;

function LoadLibraryW(Name: PWideChar): NativeUInt; stdcall; external 'kernel32.dll';
function GetProcAddress(Module: NativeUInt; Name: PAnsiChar): Pointer; stdcall; external 'kernel32.dll';
function GetDC(Wnd: NativeUInt): NativeUInt; stdcall; external 'user32.dll';
function ReleaseDC(Wnd, DC: NativeUInt): Integer; stdcall; external 'user32.dll';
procedure qsort(Base: Pointer; Count, Size: NativeUInt; Compare: TCompare); cdecl; external 'msvcrt.dll';
function EnumFontsW(DC: NativeUInt; Face: PWideChar; Proc: TFontEnum; Data: NativeInt): Integer; stdcall; external 'gdi32.dll';

function Records(P: TPt; S: TSmall; const B: TBig; O: TOdd): NativeInt; stdcall;
begin
  Writeln('Records ', P.X, ' ', P.Y, ' ', S.A, ' ', S.B, ' ', B.A, ' ', B.D, ' ', O.A, ' ', O.C);
  Result := 7;
end;

function Refs(const [Ref] P: TPt; const S: TSmall; B: TBig; const [Ref] O: TOdd): NativeInt; stdcall;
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

function Money(C: Currency; const D: Currency; N: Integer): NativeInt; cdecl;
begin
  Writeln('Money ', C:0:4, ' ', D:0:4, ' ', N);
  Result := 10;
end;

function PtResult(A, B: Integer): TPt; stdcall;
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

function CompareBig(const A, B: TBig): Integer; cdecl;
begin
  Result := A.A - B.A;
end;

function RefInt(const [Ref] I: Integer; [Ref] R: TPt): NativeInt; stdcall;
begin
  Result := I * 100 + R.X * 10 + R.Y;
end;

function TwoPointers(P, Q: Pointer): NativeInt; stdcall;
begin
  Result := PInteger(P)^ * 1000 + PInteger(Q)^ * 10 + PInteger(PByte(Q) + 4)^;
end;

function CurrResult(A: Integer): Currency; stdcall;
begin
  Result := A + 0.25;
end;

function CountFont(const LogFont: TLogFontW; const Metric: TTextMetricW; FontType: Cardinal; Data: NativeInt): Integer; stdcall;
begin
  if (LogFont.FaceName[0] <> #0) and (Metric.Height > 0) then
    Inc(PInteger(Data)^);
  Result := 1;
end;

begin
  User32 := LoadLibraryW('user32.dll');
  Comctl32 := LoadLibraryW('comctl32.dll');
  Msvcrt := LoadLibraryW('msvcrt.dll');

  R.Left := 10; R.Top := 20; R.Right := 30; R.Bottom := 40;
  Pt.X := 15; Pt.Y := 25;
  P := GetProcAddress(User32, 'PtInRect');
  Write('PtInRect ', TPtInRect(P)(R, Pt));
  Pt.X := 35;
  Writeln(' ', TPtInRect(P)(R, Pt));

  Monitor := GetProcAddress(User32, 'MonitorFromPoint');
  Pt.X := 0; Pt.Y := 0;
  Write('MonitorFromPoint ', Monitor(Pt, 1) <> 0);
  Pt.X := -100000; Pt.Y := -100000;
  Writeln(' ', Monitor(Pt, 0));

  Icc.Size := SizeOf(TIcc);
  Icc.Classes := $FF;
  P := GetProcAddress(Comctl32, 'InitCommonControlsEx');
  Writeln('InitCommonControlsEx ', TInitCommonControlsEx(P)(Icc));

  @Divide := GetProcAddress(Msvcrt, 'div');
  D := Divide(17, 5);
  Write('div ', D.Quot, ' ', D.Rem);
  @Divide := GetProcAddress(Msvcrt, 'ldiv');
  D := Divide(-17, 5);
  Writeln(' ldiv ', D.Quot, ' ', D.Rem);

  Pt.X := 3; Pt.Y := 5;
  Sm.A := 6; Sm.B := 7;
  Bg.A := 11; Bg.B := 12; Bg.C := 13; Bg.D := 14;
  Od.A := 21; Od.B := 22; Od.C := 23;
  P := @Records;
  Writeln('-> ', TRecords(P)(Pt, Sm, Bg, Od));
  P := @Refs;
  Writeln('-> ', TRefs(P)(Pt, Sm, Bg, Od), ' ', Bg.A);
  A2[0] := 31; A2[1] := 32;
  S4 := [3, 9];
  S32 := [200];
  A3[0] := 41; A3[1] := 42; A3[2] := 43;
  P := @Arrays;
  Writeln('-> ', TArrays(P)(A2, S4, S32, A3));
  C := 1.5;
  P := @Money;
  Writeln('-> ', TMoney(P)(C, -2.25, 5));
  P := @OddResult;
  Od := TOddResult(P)(50);
  Writeln('OddResult ', Od.A, ' ', Od.B, ' ', Od.C);

  H.Tag := 1;
  H.Records := Records;
  H.PtResult := @PtResult;
  H.BigResult := BigResult;
  H.Compare := CompareBig;
  Writeln('Holder ', THolderSize, ' ', Assigned(H.Records), ' ', @H.PtResult = @PtResult, ' ', @H.BigResult <> @BigResult);
  Writeln('-> ', H.Records(Pt, Sm, Bg, Od));
  Pt := H.PtResult(4, 5);
  Writeln('PtResult ', Pt.X, ' ', Pt.Y);
  Bg := H.BigResult(5, 6, 7);
  Writeln('BigResult ', Bg.A, ' ', Bg.B, ' ', Bg.C, ' ', Bg.D);
  for I := 0 to 3 do
  begin
    Bigs[I].A := (I * 7) mod 4;
    Bigs[I].D := I;
  end;
  qsort(@Bigs[0], 4, SizeOf(TBig), H.Compare);
  Write('Bigs');
  for I := 0 to 3 do
    Write(' ', Bigs[I].A, ':', Bigs[I].D);
  Writeln(' ', H.Compare(Bigs[3], Bigs[1]));

  DC := GetDC(0);
  Fonts := 0;
  EnumFontsW(DC, nil, CountFont, NativeInt(@Fonts));
  ReleaseDC(0, DC);
  Writeln('EnumFontsW ', Fonts > 10);

  N := 7;
  Pt.X := 3; Pt.Y := 4;
  P := @RefInt;
  Write('RefInt ', TTwoPointers(P)(@N, @Pt));
  P := @TwoPointers;
  Writeln(' ', TRefInt(P)(N, Pt));
  P := @CurrResult;
  Writeln('CurrResult ', TCurrResult(P)(2):0:2);
  P := nil;
  F := TRecords(P);
  Write('Variables ', Assigned(F));
  P := @Records;
  F := TRecords(P);
  G := TRecords(P);
  Writeln(' ', Assigned(F), ' ', @F = @G);
  F := H.Records;
  Writeln('-> ', F(Pt, Sm, Bg, Od));
  H.Records := nil;
  Writeln('Holder nil ', Assigned(H.Records), ' ', @H.Records = nil);
end.

(* Output:
PtInRect TRUE FALSE
MonitorFromPoint TRUE 0
InitCommonControlsEx TRUE
div 3 2 ldiv -3 -2
-> Records 3 5 6 7 11 14 21 23
7
-> Refs 3 5 6 7 11 14 21 23
8 11
-> Arrays 31 32 TRUE FALSE TRUE FALSE 41 43
9
-> Money 1.5000 -2.2500 5
10
OddResult 50 51 52
Holder 33 TRUE TRUE FALSE
-> Records 3 5 6 7 11 14 50 52
7
PtResult 8 15
BigResult 5 6 7 44
Bigs 0:0 1:3 2:2 3:1 2
EnumFontsW TRUE
RefInt 734 7034
CurrResult 2.25
Variables FALSE TRUE TRUE
-> Records 3 4 6 7 5 44 50 52
7
Holder nil FALSE TRUE
*)
