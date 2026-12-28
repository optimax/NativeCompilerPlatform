program AbsoluteVariables;

{$APPTYPE CONSOLE}

{ Variables declared absolute, the storage of what they overlay seen as their own types, as dcc64 37.0 overlays them
  (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local"): globals over globals of other types and
  sizes (a Byte, a Word, a Char and a Boolean over an Integer, an Integer and an array over an Int64, a record over an array,
  an Int64 over a Double, a NativeInt over a Pointer), over a typed constant, written where $J is on, over another unit's
  variable and its absolute one, in parentheses; locals over locals, over a global and a typed constant, over value, var,
  const and out parameters, a record's too, over Result, over a record method's Self, over untyped and open array
  parameters, over another absolute variable, an object over a parameter of its ancestor's class, a Byte over a short
  string's length; a local of a nested routine over its outer routine's local, and one an anonymous method captures; writes
  through either name; a string and an interface over pointers, neither initialized nor finalized, held and released by
  their assignments; of several names only the first absolute. The output is dcc64's. }

uses
  AbsoluteVariablesUnit;

type
  TArr = array[0..3] of Byte;
  TRec = record A, B: Word; end;
  TBig = record X, Y, Z: Int64; end;
  TPair = record
    A, B: Integer;
    function Bits: Int64;
  end;
  TProc = reference to procedure;

  TBase = class
    Name: string;
  end;

  TChild = class(TBase)
    function Describe: string;
  end;

  TCounted = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

const
  TC: Integer = 5;
{$J+}
  TJ: Integer = 6;
{$J-}

var
  I: Integer;
  B: Byte absolute I;
  W: Word absolute I;
  Ch: Char absolute I;
  Bo: Boolean absolute I;
  L: Int64;
  LI: Integer absolute L;
  LHi: array[0..1] of Integer absolute L;
  Arr: TArr;
  R: TRec absolute Arr;
  D: Double;
  DI: Int64 absolute D;
  P: Pointer;
  N: NativeInt absolute P;
  X3: Integer absolute TC;
  XJ: Byte absolute TJ;
  XQ: Byte absolute AbsoluteVariablesUnit.UG;
  XU: Byte absolute UG;
  XUB: Word absolute UB;
  XP: Byte absolute (I);
  XA, XB: Byte absolute I;

function TPair.Bits: Int64;
var
  Both: Int64 absolute Self;
begin
  Result := Both;
end;

function TChild.Describe: string;
begin
  Result := 'child ' + Name;
end;

constructor TCounted.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TCounted.Destroy;
begin
  WriteLn('freed ', Name);
  inherited;
end;

procedure Globals;
begin
  I := 261;
  WriteLn('B W I: ', B, ' ', W, ' ', I);
  B := 7;
  WriteLn('B := 7: ', I);
  W := $FFFF;
  WriteLn('W := $FFFF: ', I);
  I := 65;
  WriteLn('Ch Bo: ', Ch, ' ', Bo);
  L := $123456789;
  WriteLn('LI LHi: ', LI, ' ', LHi[0], ' ', LHi[1]);
  LI := -1;
  WriteLn('LI := -1: ', L);
  Arr[0] := 1; Arr[1] := 2; Arr[2] := 3; Arr[3] := 4;
  WriteLn('R: ', R.A, ' ', R.B);
  R.B := $0605;
  WriteLn('R.B := $0605: ', Arr[2], ' ', Arr[3]);
  D := 1.0;
  WriteLn('DI: ', DI);
  DI := 4611686018427387904;
  WriteLn('DI := 2^62: ', D:0:1);
  P := nil;
  WriteLn('N: ', N);
  N := 16;
  WriteLn('N := 16: ', NativeInt(P));
  WriteLn('SizeOf: ', SizeOf(B), ' ', SizeOf(R), ' ', SizeOf(LHi));
  WriteLn('addresses: ', NativeInt(@B) = NativeInt(@I), ' ', NativeInt(@R) = NativeInt(@Arr), ' ', NativeInt(@X3) = NativeInt(@TC));
  WriteLn('X3: ', X3);
  XJ := 7;
  WriteLn('XJ := 7: ', TJ);
  UG := 513;
  WriteLn('XQ XU UB XUB: ', XQ, ' ', XU, ' ', UB, ' ', XUB);
  XQ := 9;
  WriteLn('XQ := 9: ', UG);
  I := 300;
  WriteLn('XP XA: ', XP, ' ', XA);
  XB := 1;
  WriteLn('XB := 1: ', XA, ' ', XB, ' ', I);
  WriteLn('LowWord: ', LowWord($00030004), ' ', LowWord($00010002));
end;

procedure Locals;
var
  I: Integer;
  B: Byte absolute I;
  W: array[0..1] of Word absolute I;
  R: TRec absolute I;
  L: Int64;
  LI: Integer absolute L;
  GB: Byte absolute AbsoluteVariables.I;
  Z: Integer absolute TC;
begin
  I := 261;
  WriteLn('locals: ', B, ' ', W[0], ' ', W[1], ' ', R.A);
  B := 9;
  WriteLn('B := 9: ', I);
  W[1] := 1;
  WriteLn('W[1] := 1: ', I);
  R.A := 2;
  WriteLn('R.A := 2: ', I);
  L := -1;
  LI := 0;
  WriteLn('LI := 0: ', L);
  AbsoluteVariables.I := 513;
  WriteLn('GB: ', GB);
  GB := 0;
  WriteLn('GB := 0: ', AbsoluteVariables.I);
  WriteLn('Z: ', Z);
end;

procedure Value(V: Integer);
var
  VB: Byte absolute V;
begin
  WriteLn('value: ', VB);
  VB := 1;
  WriteLn('VB := 1: ', V);
end;

procedure ByVar(var V: Integer);
var
  VB: Byte absolute V;
begin
  WriteLn('var: ', VB);
  VB := 2;
  WriteLn('VB := 2: ', V);
end;

procedure ByConst(const V: Integer);
var
  VB: Byte absolute V;
begin
  WriteLn('const: ', VB);
end;

procedure ByConstBig(const V: TBig);
var
  VB: Int64 absolute V;
begin
  WriteLn('const record: ', VB);
end;

procedure ByValueBig(V: TBig);
var
  VB: Int64 absolute V;
begin
  WriteLn('value record: ', VB);
  VB := 5;
  WriteLn('VB := 5: ', V.X);
end;

procedure ByOut(out V: Integer);
var
  VB: Byte absolute V;
begin
  V := 0;
  VB := 3;
end;

function Res: Integer;
var
  RB: Byte absolute Result;
begin
  Result := $1FF;
  RB := 0;
end;

procedure Untyped(var Buf; const C; Count: Integer);
var
  Bytes: array[0..7] of Byte absolute Buf;
  CB: TArr absolute C;
  K: Integer;
begin
  for K := 0 to Count - 1 do
    Bytes[K] := Bytes[K] + 1;
  WriteLn('untyped: ', CB[0], ' ', CB[3]);
end;

procedure Open(const A: array of Integer);
var
  First: Integer absolute A;
begin
  WriteLn('open: ', First);
end;

procedure Chain;
var
  L: Int64;
  W: array[0..3] of Word absolute L;
  B: TArr absolute W;
begin
  L := $0102030405060708;
  WriteLn('chain: ', B[0], ' ', B[3], ' ', W[3]);
  B[1] := 0;
  WriteLn('B[1] := 0: ', L);
end;

procedure Multi;
var
  R: Integer;
  XA, XB: Byte absolute R;
begin
  R := 300;
  XB := 1;
  WriteLn('multi: ', XA, ' ', XB, ' ', R);
end;

procedure Assign(Source: TObject);
var
  Base: TBase absolute Source;
  Child: TChild absolute Source;
begin
  WriteLn('assign: ', Base.Name, ' ', Child.Describe);
end;

procedure Shorts;
var
  S: string[20];
  Len: Byte absolute S;
begin
  S := 'hello';
  WriteLn('length byte: ', Len);
  Len := 3;
  WriteLn('Len := 3: ', S);
end;

procedure Outer;
var
  O: Integer;

  procedure Inner;
  var
    IB: Byte absolute O;
  begin
    WriteLn('inner: ', IB);
    IB := 1;
  end;

begin
  O := 258;
  Inner;
  WriteLn('IB := 1: ', O);
end;

procedure Anonymous;
var
  O: Integer;
  OB: Byte absolute O;
  Proc: TProc;
begin
  O := 515;
  Proc := procedure
    begin
      WriteLn('anonymous: ', OB);
      OB := 7;
    end;
  Proc;
  WriteLn('OB := 7: ', O);
end;

procedure Strings;
var
  Bits: NativeInt;
  S: string absolute Bits;
begin
  Bits := 0;
  S := 'ab';
  S := S + 'c';
  WriteLn('string: ', S, ' ', Bits <> 0, ' ', Length(S));
  S := '';
  WriteLn('S := '''': ', S = '', ' ', Length(S));
end;

procedure HeldOnward(const Given: IInterface);
var
  Bits: array[0..1] of Pointer;
  Held: IInterface absolute Bits;
begin
  Bits[0] := nil;
  Bits[1] := nil;
  Held := Given;
  WriteLn('held: ', Bits[0] <> nil);
end;

procedure Released;
var
  Bits: array[0..1] of Pointer;
  Held: IInterface absolute Bits;
begin
  Bits[0] := nil;
  Bits[1] := nil;
  Held := TCounted.Create('two');
  WriteLn('made');
  Held := nil;
  WriteLn('Held := nil: ', Bits[0] = nil);
end;

var
  G: Integer;
  Big: TBig;
  Pair: TPair;
  Child: TChild;
  Kept: IInterface;
  Values: array[0..1] of Integer;
begin
  Globals;
  Locals;
  Value(258);
  G := 515;
  ByVar(G);
  WriteLn('G: ', G);
  ByConst(772);
  Big.X := 42; Big.Y := 0; Big.Z := 0;
  ByConstBig(Big);
  ByValueBig(Big);
  WriteLn('Big.X: ', Big.X);
  ByOut(G);
  WriteLn('out: ', G);
  WriteLn('Res: ', Res);
  Pair.A := 0; Pair.B := 0;
  WriteLn('Self: ', Pair.Bits);
  Pair.A := 1;
  WriteLn('Self: ', Pair.Bits);
  G := $01020304;
  Untyped(G, G, 4);
  WriteLn('G: ', G);
  Values[0] := 7; Values[1] := 8;
  Open(Values);
  Open([9, 10]);
  Chain;
  Multi;
  Child := TChild.Create;
  Child.Name := 'one';
  Assign(Child);
  Child.Free;
  Shorts;
  Outer;
  Anonymous;
  Strings;
  Kept := TCounted.Create('one');
  HeldOnward(Kept);
  Kept := nil;
  WriteLn('Kept := nil');
  Released;
end.

(* Output:
B W I: 5 261 261
B := 7: 263
W := $FFFF: 65535
Ch Bo: A TRUE
LI LHi: 591751049 591751049 1
LI := -1: 8589934591
R: 513 1027
R.B := $0605: 5 6
DI: 4607182418800017408
DI := 2^62: 2.0
N: 0
N := 16: 16
SizeOf: 1 4 8
addresses: TRUE TRUE TRUE
X3: 5
XJ := 7: 7
XQ XU UB XUB: 1 1 1 513
XQ := 9: 521
XP XA: 44 44
XB := 1: 44 1 300
LowWord: 4 2
locals: 5 261 0 261
B := 9: 265
W[1] := 1: 65801
R.A := 2: 65538
LI := 0: -4294967296
GB: 1
GB := 0: 512
Z: 5
value: 2
VB := 1: 257
var: 3
VB := 2: 514
G: 514
const: 4
const record: 42
value record: 42
VB := 5: 5
Big.X: 42
out: 3
Res: 256
Self: 0
Self: 1
untyped: 5 2
G: 33752069
open: 7
open: 9
chain: 8 5 258
B[1] := 0: 72623859790381064
multi: 44 1 300
assign: one child one
length byte: 5
Len := 3: hel
inner: 2
IB := 1: 257
anonymous: 3
OB := 7: 519
string: abc TRUE 3
S := '': TRUE 0
held: TRUE
Kept := nil
made
freed two
Held := nil: TRUE
*)

(* Libraries: AbsoluteVariablesUnit *)
