program ParametersNamedOnlyInSizeOf;
{ A value parameter that a routine names only where dcc64 37.0 folds it away (TO-DO-PAS "Native Pascal: A Managed
  Record's Value Parameter Named Only in SizeOf, as dcc64"): as SizeOf's argument (SizeOf(A), SizeOf(A.X), SizeOf of an
  element of a field), or as Length's, High's or Low's where the call is a constant (a static array's, an ordinal's, a
  short string's High), which reads no value, is a parameter the routine never names: a custom managed record of 4 bytes
  or of 16, a record holding one, a static array of them, a record of a static array, in a routine that is not generic
  and in a generic one alike, is not copied, none of its operators run; an interface is not held (no _AddRef, no
  _Release), a record holding one is not copied, a string is not held (its count as the caller's); an inline routine's
  argument made by a call is kept until the routine's end, as one given to a parameter it never names; a value open
  array of custom managed records named only in SizeOf(A[0]) or Length(A[0].Arr) is not copied. Named
  elsewhere as well (SizeOf(A) + A.Id, Length of a string field, a generic routine's copy of it, A[0].Id), it is copied
  and held as before.
  Each line is what the operators did, I for Initialize, F for Finalize and A for Assign (lower case for TBig, w, x and
  y for TWithArr), + and - an interface's _AddRef and _Release. Written for these checks; dcc64 37.0's output at -O0
  and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TSmall = record
    Id: Integer;
    class operator Initialize(out Dest: TSmall);
    class operator Finalize(var Dest: TSmall);
    class operator Assign(var Dest: TSmall; const [ref] Src: TSmall);
  end;

  TBig = record
    Id: Integer;
    A, B, C: Integer;
    class operator Initialize(out Dest: TBig);
    class operator Finalize(var Dest: TBig);
    class operator Assign(var Dest: TBig; const [ref] Src: TBig);
  end;

  TPair = record
    Count: Integer;
    Item: TSmall;
  end;

  TWithArr = record
    Id: Integer;
    Arr: array[1..4] of Byte;
    S: string;
    class operator Initialize(out Dest: TWithArr);
    class operator Finalize(var Dest: TWithArr);
    class operator Assign(var Dest: TWithArr; const [ref] Src: TWithArr);
  end;

  TTwo = array[0..1] of TSmall;

  TCounted = class(TInterfacedObject, IInterface)
    Name: string;
    constructor Create(const AName: string);
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    destructor Destroy; override;
  end;

  TIntfRec = record
    Id: Integer;
    I: IInterface;
  end;

  TGen = class
    class function Size<T>(A: T): Integer; static;
    class function SizeRead<T>(A: T): Integer; static;
  end;

var
  Serial: Integer;
  Log: string;
  G: string;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

procedure Show(const Title: string);
begin
  if Log = '' then
    WriteLn(Title, ':')
  else
    WriteLn(Title, ': ', Log);
  Log := '';
end;

class operator TSmall.Initialize(out Dest: TSmall);
begin
  Inc(Serial);
  Dest.Id := Serial;
  Note('I' + IntToStr(Dest.Id));
end;

class operator TSmall.Finalize(var Dest: TSmall);
begin
  Note('F' + IntToStr(Dest.Id));
end;

class operator TSmall.Assign(var Dest: TSmall; const [ref] Src: TSmall);
begin
  Note('A' + IntToStr(Dest.Id) + '<' + IntToStr(Src.Id));
end;

class operator TBig.Initialize(out Dest: TBig);
begin
  Inc(Serial);
  Dest.Id := Serial;
  Note('i' + IntToStr(Dest.Id));
end;

class operator TBig.Finalize(var Dest: TBig);
begin
  Note('f' + IntToStr(Dest.Id));
end;

class operator TBig.Assign(var Dest: TBig; const [ref] Src: TBig);
begin
  Note('a' + IntToStr(Dest.Id) + '<' + IntToStr(Src.Id));
end;

class operator TWithArr.Initialize(out Dest: TWithArr);
begin
  Inc(Serial);
  Dest.Id := Serial;
  Note('w' + IntToStr(Dest.Id));
end;

class operator TWithArr.Finalize(var Dest: TWithArr);
begin
  Note('x' + IntToStr(Dest.Id));
end;

class operator TWithArr.Assign(var Dest: TWithArr; const [ref] Src: TWithArr);
begin
  Note('y' + IntToStr(Dest.Id) + '<' + IntToStr(Src.Id));
end;

constructor TCounted.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

function TCounted._AddRef: Integer;
begin
  Note('+' + Name);
  Result := inherited _AddRef;
end;

function TCounted._Release: Integer;
begin
  Note('-' + Name);
  Result := inherited _Release;
end;

destructor TCounted.Destroy;
begin
  Note('free ' + Name);
  inherited;
end;

function MakeI(const Name: string): IInterface;
begin
  Result := TCounted.Create(Name);
end;

function MakeR(const Name: string): TIntfRec;
begin
  Result.Id := 1;
  Result.I := TCounted.Create(Name);
end;

function MakeS: TSmall;
begin
  Note('MakeS');
end;

function SmallSize(A: TSmall): Integer;
begin
  Result := SizeOf(A);
end;

function BigSize(A: TBig): Integer;
begin
  Result := SizeOf(A);
end;

function SmallSizeTwice(A: TSmall): Integer;
begin
  Result := SizeOf(A) * 2 + SizeOf(A);
end;

function SmallFieldSize(A: TSmall): Integer;
begin
  Result := SizeOf(A.Id);
end;

function SmallSizeAndRead(A: TSmall): Integer;
begin
  Result := SizeOf(A) + A.Id;
end;

function SizeInIf(A: TSmall): Integer;
begin
  if SizeOf(A) > 2 then
    Result := 1
  else
    Result := 0;
end;

function SizeInCase(A: TBig): Integer;
begin
  case SizeOf(A) of
    16: Result := 16;
  else
    Result := 0;
  end;
end;

function SizeAsArgument(A: TSmall): string;
begin
  Result := IntToStr(SizeOf(A));
end;

function PairSize(A: TPair): Integer;
begin
  Result := SizeOf(A);
end;

function TwoSize(A: TTwo): Integer;
begin
  Result := SizeOf(A);
end;

function TwoLength(A: TTwo): Integer;
begin
  Result := Length(A) + High(A) + Low(A);
end;

function ArrLength(A: TWithArr): Integer;
begin
  Result := Length(A.Arr);
end;

function ArrHigh(A: TWithArr): Integer;
begin
  Result := High(A.Arr) * 10 + Low(A.Arr);
end;

function ArrSize(A: TWithArr): Integer;
begin
  Result := SizeOf(A.Arr) + SizeOf(A.Arr[1]);
end;

function HighOrdinal(A: TWithArr): Integer;
begin
  Result := High(A.Id) div 1000000000;
end;

function StrLength(A: TWithArr): Integer;
begin
  Result := Length(A.S);
end;

function TypeSize(A: TSmall): Integer;
begin
  Result := SizeOf(TSmall);
end;

function Unnamed(A: TSmall): Integer;
begin
  Result := 1;
end;

class function TGen.Size<T>(A: T): Integer;
begin
  Result := SizeOf(A);
end;

class function TGen.SizeRead<T>(A: T): Integer;
var
  B: T;
begin
  B := A;
  Result := SizeOf(A);
end;

function IntfSize(I: IInterface): Integer;
begin
  Result := Ord(SizeOf(I) > 0);
end;

function IntfRead(I: IInterface): Integer;
begin
  Result := Ord(I <> nil);
end;

function IntfRecSize(R: TIntfRec): Integer;
begin
  Result := Ord(SizeOf(R) > 8);
end;

function IntfRecRead(R: TIntfRec): Integer;
begin
  Result := R.Id;
end;

function StrSize(S: string): Integer;
begin
  Result := SizeOf(S) * 100 + StringRefCount(G);
end;

function StrRead(S: string): Integer;
begin
  Result := Length(S) * 100 + StringRefCount(G);
end;

function ShortHigh(S: ShortString): Integer;
begin
  Result := High(S);
end;

function InlineIntfSize(I: IInterface): Integer; inline;
begin
  Result := Ord(SizeOf(I) > 0);
end;

function InlineIntfRead(I: IInterface): Integer; inline;
begin
  Result := Ord(I <> nil);
end;

function InlineRecSize(R: TIntfRec): Integer; inline;
begin
  Result := Ord(SizeOf(R) > 8);
end;

function InlineRecRead(R: TIntfRec): Integer; inline;
begin
  Result := R.Id;
end;

function InlineSmallSize(S: TSmall): Integer; inline;
begin
  Result := SizeOf(S);
end;

function OpenElementSize(A: array of TWithArr): Integer;
begin
  Result := SizeOf(A[0]);
end;

function OpenElementLength(A: array of TWithArr): Integer;
begin
  Result := Length(A[0].Arr) + High(A[1].Arr);
end;

function OpenElementRead(A: array of TWithArr): Integer;
begin
  Result := SizeOf(A[0]) + A[0].Id - A[0].Id;
end;

function InlineSmallRead(S: TSmall): Integer; inline;
begin
  Result := S.Id - S.Id;
end;

procedure Records;
var
  S: TSmall;
  B: TBig;
  P: TPair;
  W: TWithArr;
  T: TTwo;
  N: Integer;
begin
  Show('locals');
  N := SmallSize(S);
  Show('SmallSize ' + IntToStr(N));
  N := BigSize(B);
  Show('BigSize ' + IntToStr(N));
  N := SmallSizeTwice(S);
  Show('SmallSizeTwice ' + IntToStr(N));
  N := SmallFieldSize(S);
  Show('SmallFieldSize ' + IntToStr(N));
  N := SmallSizeAndRead(S);
  Show('SmallSizeAndRead ' + IntToStr(N));
  N := SizeInIf(S);
  Show('SizeInIf ' + IntToStr(N));
  N := SizeInCase(B);
  Show('SizeInCase ' + IntToStr(N));
  Show('SizeAsArgument ' + SizeAsArgument(S));
  N := PairSize(P);
  Show('PairSize ' + IntToStr(N));
  N := TwoSize(T);
  Show('TwoSize ' + IntToStr(N));
  N := TwoLength(T);
  Show('TwoLength ' + IntToStr(N));
  N := ArrLength(W);
  Show('ArrLength ' + IntToStr(N));
  N := ArrHigh(W);
  Show('ArrHigh ' + IntToStr(N));
  N := ArrSize(W);
  Show('ArrSize ' + IntToStr(N));
  N := HighOrdinal(W);
  Show('HighOrdinal ' + IntToStr(N));
  N := StrLength(W);
  Show('StrLength ' + IntToStr(N));
  N := TypeSize(S);
  Show('TypeSize ' + IntToStr(N));
  N := Unnamed(S);
  Show('Unnamed ' + IntToStr(N));
  N := SmallSize(MakeS);
  Show('SmallSize call ' + IntToStr(N));
  N := TGen.Size<TSmall>(S);
  Show('Gen Size TSmall ' + IntToStr(N));
  N := TGen.Size<TBig>(B);
  Show('Gen Size TBig ' + IntToStr(N));
  N := TGen.Size<TPair>(P);
  Show('Gen Size TPair ' + IntToStr(N));
  N := TGen.SizeRead<TSmall>(S);
  Show('Gen SizeRead TSmall ' + IntToStr(N));
  N := TGen.Size<Integer>(5);
  Show('Gen Size Integer ' + IntToStr(N));
end;

procedure Counted;
var
  I: IInterface;
  R: TIntfRec;
  N: Integer;
begin
  I := TCounted.Create('v');
  R.Id := 2;
  R.I := TCounted.Create('r');
  Show('counted locals');
  N := IntfSize(I);
  Show('IntfSize ' + IntToStr(N));
  N := IntfRead(I);
  Show('IntfRead ' + IntToStr(N));
  N := IntfRecSize(R);
  Show('IntfRecSize ' + IntToStr(N));
  N := IntfRecRead(R);
  Show('IntfRecRead ' + IntToStr(N));
  G := 'abc';
  G := G + 'd';
  Show('StrSize ' + IntToStr(StrSize(G)));
  Show('StrRead ' + IntToStr(StrRead(G)));
  Show('ShortHigh ' + IntToStr(ShortHigh('xy')));
end;

procedure Inlined;
var
  I: IInterface;
  R: TIntfRec;
  S: TSmall;
  N: Integer;
begin
  I := TCounted.Create('iv');
  R.Id := 2;
  R.I := TCounted.Create('ir');
  Show('inline locals');
  N := InlineIntfSize(I);
  Show('InlineIntfSize var ' + IntToStr(N));
  N := InlineIntfRead(I);
  Show('InlineIntfRead var ' + IntToStr(N));
  N := InlineIntfSize(MakeI('a'));
  Show('InlineIntfSize call ' + IntToStr(N));
  N := InlineIntfRead(MakeI('b'));
  Show('InlineIntfRead call ' + IntToStr(N));
  N := InlineRecSize(R);
  Show('InlineRecSize var ' + IntToStr(N));
  N := InlineRecRead(R);
  Show('InlineRecRead var ' + IntToStr(N));
  N := InlineRecSize(MakeR('c'));
  Show('InlineRecSize call ' + IntToStr(N));
  N := InlineRecRead(MakeR('d'));
  Show('InlineRecRead call ' + IntToStr(N));
  N := InlineSmallSize(S);
  Show('InlineSmallSize var ' + IntToStr(N));
  N := InlineSmallRead(S);
  Show('InlineSmallRead var ' + IntToStr(N));
  N := InlineSmallSize(MakeS);
  Show('InlineSmallSize call ' + IntToStr(N));
end;

procedure OpenArrays;
var
  W: array[0..1] of TWithArr;
  N: Integer;
begin
  Show('open locals');
  N := OpenElementSize(W);
  Show('OpenElementSize ' + IntToStr(N));
  N := OpenElementLength(W);
  Show('OpenElementLength ' + IntToStr(N));
  N := OpenElementRead(W);
  Show('OpenElementRead ' + IntToStr(N));
end;

begin
  Records;
  Show('Records end');
  Counted;
  Show('Counted end');
  Inlined;
  Show('Inlined end');
  OpenArrays;
  Show('OpenArrays end');
end.

(* Output:
locals: I1 i2 I3 w4 I5 I6
SmallSize 4:
BigSize 16:
SmallSizeTwice 12:
SmallFieldSize 4:
SmallSizeAndRead 11: I7 A7<1 F7
SizeInIf 1:
SizeInCase 16:
SizeAsArgument 4:
PairSize 8:
TwoSize 8:
TwoLength 3:
ArrLength 4:
ArrHigh 41:
ArrSize 5:
HighOrdinal 2:
StrLength 0: w8 y8<4 x8
TypeSize 4:
Unnamed 1:
SmallSize call 4: I9 MakeS F9
Gen Size TSmall 4:
Gen Size TBig 16:
Gen Size TPair 8:
Gen SizeRead TSmall 4: I10 A10<1 I11 A11<10 F11 F10
Gen Size Integer 4:
Records end: F5 F6 x4 F3 f2 F1
counted locals: +v +r
IntfSize 1:
IntfRead 1: +v -v
IntfRecSize 1:
IntfRecRead 2: +r -r
StrSize 801:
StrRead 402:
ShortHigh 255:
Counted end: -r free r -v free v
inline locals: I12 +iv +ir
InlineIntfSize var 1:
InlineIntfRead var 1:
InlineIntfSize call 1: +a
InlineIntfRead call 1: +b -b free b
InlineRecSize var 1:
InlineRecRead var 2: +ir -ir
InlineRecSize call 1: +c
InlineRecRead call 1: +d -d free d
InlineSmallSize var 4:
InlineSmallRead var 0: I13 A13<12 F13
InlineSmallSize call 4: I14 MakeS F14
Inlined end: F12 -c free c -a free a -ir free ir -iv free iv
open locals: w15 w16
OpenElementSize 16:
OpenElementLength 8:
OpenElementRead 16: w17 w18 y17<15 y18<16 x17 x18
OpenArrays end: x15 x16
*)
