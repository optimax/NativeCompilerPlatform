program GenericTypedConstants;
{ Typed constants declared in generic bodies, each instance's own, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: A
  Generic Body's Typed Constants Per Instance, as dcc64"; the Language Reference's section 7, item 8): read-only
  ones of SizeOf(T) and of a true constant of it, of an ordinal, a Byte wrapped, an Int64, a Double, a character, a string, a
  record and an array, and one of another's address; writable ones (J+) read and written by two instances alternately, of
  an ordinal, a record, an array, a short string and a character, given to Inc and as a var argument, through with and a
  pointer; in a generic record's methods, which npas lowers as templates or specializes, a generic class's method and class
  method and a generic class's generic method; an instance used by the unit and by the program, the unit built from its
  source and as a .nlib; SizeOf of an array, a record and an array of records of T declared in the body, an Int64; and, outside
  generic bodies, typed constants and an initialized variable of an address (of a variable, a routine and a typed constant's
  field), which npas left nil. The output is dcc64's, at -O0 and -O2 alike. Written for these checks. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Variants,
  GenericTypedConstantsUnit;

type
  TRec3 = record
    A, B, C: Int64;
  end;

  TBox<T> = record
    V: T;
    procedure Show;
    procedure Grow;
    function Bump: Integer;
    function Pointed: Integer;
    procedure Sizes;
  end;

  TCls<T> = class
    function Count: Integer;
    class function ClassCount: Integer;
    class function Twice<U>: Integer;
  end;

procedure Sized(X: Integer); overload;
begin
  WriteLn('  Sized(Integer) ', X);
end;

procedure Sized(X: Int64); overload;
begin
  WriteLn('  Sized(Int64) ', X);
end;

procedure Doubled(var N: Integer);
begin
  N := N * 2;
end;

procedure TBox<T>.Show;
const
  K = SizeOf(T) * 2;
  TC: Integer = SizeOf(T);
  TK: Integer = K;
  TR: TPt = (X: SizeOf(T); Y: K + 1);
  TA: array[0..2] of Integer = (K, K * 2, SizeOf(T) - 1);
  TCh: Char = Chr(SizeOf(T) + 64);
  TS: string = 'abc';
  TB: Byte = SizeOf(T) * 100;
  TI64: Int64 = K * 1000000000;
  TD: Double = K / 4;
  TP: PInteger = @TC;
begin
  WriteLn('Box ', SizeOf(T), ': TC ', TC, ' TK ', TK, ' TR ', TR.X, ',', TR.Y, ' TA ', TA[0], ',', TA[1], ',', TA[2],
    ' TCh ', TCh, ' TS ', TS, ' TB ', TB, ' TI64 ', TI64, ' TD ', TD:0:2, ' TP^ ', TP^, ' TP=@TC ', TP = @TC);
end;

{$J+}
procedure TBox<T>.Grow;
const
  R: TPt = (X: 1; Y: SizeOf(T));
  A: array[0..1] of Integer = (100, 200);
  SS: string[10] = 'q';
  C: Char = 'a';
begin
  R.X := R.X * 2;
  R.Y := R.Y + 1;
  A[0] := A[0] + 1;
  A[1] := A[1] + SizeOf(T);
  SS := SS + 'z';
  C := Succ(C);
  WriteLn('Grow ', SizeOf(T), ': R ', R.X, ',', R.Y, ' A ', A[0], ',', A[1], ' SS ', SS, ' C ', C);
end;

function TBox<T>.Bump: Integer;
const
  N: Integer = 1;
  R: TPt = (X: 0; Y: SizeOf(T));
begin
  Inc(N, SizeOf(T));
  Doubled(N);
  with R do
  begin
    Inc(X);
    Y := Y + N;
  end;
  Result := N * 1000 + R.X * 100 + R.Y;
end;

function TBox<T>.Pointed: Integer;
const
  N: Integer = 50;
var
  P: PInteger;
begin
  P := @N;
  P^ := P^ + SizeOf(T);
  Result := N;
end;

function TCls<T>.Count: Integer;
const
  N: Integer = 20;
begin
  N := N + 1;
  Result := N;
end;

class function TCls<T>.ClassCount: Integer;
const
  N: Integer = 30;
begin
  N := N + 1;
  Result := N;
end;

class function TCls<T>.Twice<U>: Integer;
const
  N: Integer = 40;
begin
  N := N + SizeOf(U);
  Result := N;
end;
{$J-}

procedure TBox<T>.Sizes;
type
  AT = array[0..1] of T;
  RT = record
    A: T;
    B: Byte;
  end;
  ART = array[1..3] of RT;
  AAT = array[0..2] of AT;
var
  H: Variant;
  X: AT;
  N: Integer;
begin
  WriteLn('Sizes ', SizeOf(T));
  Sized(SizeOf(AT));
  Sized(SizeOf(RT));
  Sized(SizeOf(ART));
  Sized(SizeOf(AAT));
  Sized(SizeOf(X));
  H := SizeOf(AT);
  WriteLn('  ', VarTypeAsText(VarType(H)), ' ', H);
  N := SizeOf(AT) * 2 + SizeOf(RT);
  WriteLn('  N ', N);
  if SizeOf(AT) > 8 then WriteLn('  big') else WriteLn('  small');
end;

var
  GV: Integer = 7;
  VP: PInteger = @GV;
const
  GP: PInteger = @GV;
  PR: Pointer = @Doubled;
  GR: TPt = (X: 3; Y: 4);
  PY: PInteger = @GR.Y;

var
  BI, BI2: TBox<Integer>;
  BB: TBox<Byte>;
  BS: TBox<string>;
  BR: TBox<TRec3>;
  BW: TBox<Word>;
  CI: TCls<Integer>;
  CB: TCls<Byte>;
  UI: TCounter<Integer>;
  UB: TCounter<Byte>;
begin
  try
    WriteLn('-- read');
    BI.Show;
    BB.Show;
    BS.Show;
    BR.Show;
    BI.Show;
    WriteLn('-- written');
    BI.Grow;
    BB.Grow;
    BI2.Grow;
    BB.Grow;
    WriteLn(BI.Bump, ' ', BB.Bump, ' ', BI2.Bump, ' ', BB.Bump);
    WriteLn(BI.Pointed, ' ', BB.Pointed, ' ', BI.Pointed);
    WriteLn('-- classes');
    CI := TCls<Integer>.Create;
    CB := TCls<Byte>.Create;
    WriteLn(CI.Count, ' ', CB.Count, ' ', CI.Count, ' ', CB.Count);
    WriteLn(TCls<Integer>.ClassCount, ' ', TCls<Byte>.ClassCount, ' ', TCls<Integer>.ClassCount);
    WriteLn(TCls<Integer>.Twice<Byte>, ' ', TCls<Integer>.Twice<Integer>, ' ', TCls<Byte>.Twice<Byte>, ' ',
      TCls<Integer>.Twice<Byte>, ' ', TCls<Byte>.Twice<Byte>);
    CI.Free;
    CB.Free;
    WriteLn('-- the unit');
    WriteLn(UI.Count, ' ', UnitCount, ' ', UB.Count, ' ', UI.Count, ' ', UnitCount, ' ', UB.Count);
    WriteLn(UI.Sized, ' ', UB.Sized, ' ', UI.Sized);
    WriteLn(UI.Pair, ' ', UB.Pair, ' ', UI.Pair);
    WriteLn(TStore<Word>.Count, ' ', UnitStoreCount, ' ', TStore<Byte>.Count, ' ', UnitStoreCount);
    WriteLn('-- sizes');
    BI.Sizes;
    BB.Sizes;
    BS.Sizes;
    BR.Sizes;
    BW.Sizes;
    WriteLn('-- addresses');
    WriteLn(GP^, ' ', VP^, ' ', GP = @GV, ' ', VP = @GV, ' ', PR = @Doubled, ' ', PY^);
    Doubled(GP^);
    WriteLn(GV, ' ', VP^);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- read
Box 4: TC 4 TK 8 TR 4,9 TA 8,16,3 TCh D TS abc TB 144 TI64 8000000000 TD 2.00 TP^ 4 TP=@TC TRUE
Box 1: TC 1 TK 2 TR 1,3 TA 2,4,0 TCh A TS abc TB 100 TI64 2000000000 TD 0.50 TP^ 1 TP=@TC TRUE
Box 8: TC 8 TK 16 TR 8,17 TA 16,32,7 TCh H TS abc TB 32 TI64 16000000000 TD 4.00 TP^ 8 TP=@TC TRUE
Box 24: TC 24 TK 48 TR 24,49 TA 48,96,23 TCh X TS abc TB 96 TI64 48000000000 TD 12.00 TP^ 24 TP=@TC TRUE
Box 4: TC 4 TK 8 TR 4,9 TA 8,16,3 TCh D TS abc TB 144 TI64 8000000000 TD 2.00 TP^ 4 TP=@TC TRUE
-- written
Grow 4: R 2,5 A 101,204 SS qz C b
Grow 1: R 2,2 A 101,201 SS qz C b
Grow 4: R 4,6 A 102,208 SS qzz C c
Grow 1: R 4,3 A 102,202 SS qzz C c
10114 4105 28242 10215
54 51 58
-- classes
21 21 22 22
31 31 32
41 44 41 42 42
-- the unit
11 12 11 13 14 12
104009 101003 204009
505 205 605
52 54 51 56
-- sizes
Sizes 4
  Sized(Int64) 8
  Sized(Int64) 8
  Sized(Int64) 24
  Sized(Int64) 24
  Sized(Int64) 8
  Int64 8
  N 24
  small
Sizes 1
  Sized(Int64) 2
  Sized(Int64) 2
  Sized(Int64) 6
  Sized(Int64) 6
  Sized(Int64) 2
  Int64 2
  N 6
  small
Sizes 8
  Sized(Int64) 16
  Sized(Int64) 16
  Sized(Int64) 48
  Sized(Int64) 48
  Sized(Int64) 16
  Int64 16
  N 48
  big
Sizes 24
  Sized(Int64) 48
  Sized(Int64) 32
  Sized(Int64) 96
  Sized(Int64) 144
  Sized(Int64) 48
  Int64 48
  N 128
  big
Sizes 2
  Sized(Int64) 4
  Sized(Int64) 4
  Sized(Int64) 12
  Sized(Int64) 12
  Sized(Int64) 4
  Int64 4
  N 12
  small
-- addresses
7 7 TRUE TRUE TRUE 4
14 14
*)

(* Libraries: GenericTypedConstantsUnit *)
