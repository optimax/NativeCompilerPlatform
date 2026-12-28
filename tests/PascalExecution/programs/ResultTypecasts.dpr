program ResultTypecasts;

{ A function's result cast to a record, a static array, a set, an ordinal or a real, and the typecasts beside it
  (TO-DO-PAS "Native Pascal: A Typecast of a Function's Result to a Record"): a call with parentheses (F()) cast to a
  record or a static array of its size is the result's bits read as the type, as an expression's (I + 1) is, a record's,
  an ordinal's and a real's result alike, read in a with statement and through a field; a function's name not called
  cast to an ordinal or a real is its call's result read so (Integer(FR), Single(FR)). The bits of a real and a record,
  a static array or a set, of a set and a record or a static array, of an ordinal and a static array or a set, and of a
  Currency and a record, read and written (Single(R) := 2.5, TR4(S).I := 1, TSet4(I) := [5], TArr4(I)[1] := 1), and of a
  pointer, an object or a class reference and a record, a static array or a real (TPtrRec(P), Pointer(R) := nil,
  TBox(R)). An integer, a set and a string cast to records with a class operator Explicit or Implicit from their type,
  of the record's size and of another, which dcc64 calls in place of reading the bits, a call's and an expression's
  value too; a routine's name given to a record's operator from a procedural type (TFn(F)). Its expected output is
  dcc64's. }

{$APPTYPE CONSOLE}

type
  TFunc = function: Integer;
  TR2 = record A, B: Byte; end;
  TR4 = record I: Integer; end;
  TR4b = record A, B: Word; end;
  TR8 = record I: Int64; end;
  TR8b = record A, B: Integer; end;
  TSet4 = set of 0..31;
  TSet1 = set of 0..7;
  TArr4 = array[0..3] of Byte;
  TArr8 = array[0..7] of Byte;
  TWords2 = array[0..1] of Word;
  TEI = record I: Integer; class operator Explicit(A: Integer): TEI; end;
  TII = record I: Integer; class operator Implicit(A: Integer): TII; end;
  TEI8 = record I: Int64; class operator Explicit(A: Integer): TEI8; end;
  TES = record I: Integer; class operator Explicit(A: TSet4): TES; end;
  TIS = record I: Integer; class operator Implicit(A: TSet4): TIS; end;
  TEStr = record P: NativeInt; class operator Explicit(const S: string): TEStr; end;
  TIStr4 = record I: Integer; class operator Implicit(const S: string): TIStr4; end;
  TBoth = record I: Integer; class operator Explicit(A: Integer): TBoth; class operator Implicit(A: Integer): TBoth; end;
  TFn = record F: TFunc; class operator Explicit(A: TFunc): TFn; end;
  TFnI = record F: TFunc; class operator Implicit(A: TFunc): TFnI; end;
  TPtrRec = record P: NativeInt; end;
  TBox = class
    N: Integer;
  end;

class operator TEI.Explicit(A: Integer): TEI; begin WriteLn('TEI.Explicit ', A); Result.I := A * 10; end;
class operator TII.Implicit(A: Integer): TII; begin WriteLn('TII.Implicit ', A); Result.I := A * 100; end;
class operator TEI8.Explicit(A: Integer): TEI8; begin WriteLn('TEI8.Explicit ', A); Result.I := A * 10; end;
class operator TES.Explicit(A: TSet4): TES; begin WriteLn('TES.Explicit ', 1 in A); Result.I := 10; end;
class operator TIS.Implicit(A: TSet4): TIS; begin WriteLn('TIS.Implicit ', 1 in A); Result.I := 100; end;
class operator TEStr.Explicit(const S: string): TEStr; begin WriteLn('TEStr.Explicit ', S); Result.P := 10; end;
class operator TIStr4.Implicit(const S: string): TIStr4; begin WriteLn('TIStr4.Implicit ', S); Result.I := 100; end;
class operator TBoth.Explicit(A: Integer): TBoth; begin WriteLn('TBoth.Explicit ', A); Result.I := A * 10; end;
class operator TBoth.Implicit(A: Integer): TBoth; begin WriteLn('TBoth.Implicit ', A); Result.I := A * 100; end;
class operator TFn.Explicit(A: TFunc): TFn; begin WriteLn('TFn.Explicit'); Result.F := A; end;
class operator TFnI.Implicit(A: TFunc): TFnI; begin WriteLn('TFnI.Implicit'); Result.F := A; end;

function FS: Single; begin WriteLn('FS'); Result := 1.5; end;
function FD: Double; begin WriteLn('FD'); Result := -2.25; end;
function FI: Integer; begin WriteLn('FI'); Result := $01020304; end;
function FW: Word; begin WriteLn('FW'); Result := $0506; end;
function FI64: Int64; begin WriteLn('FI64'); Result := $0102030405060708; end;
function FR4: TR4; begin WriteLn('FR4'); Result.I := $3FC00000; end;
function FR4b: TR4b; begin WriteLn('FR4b'); Result.A := 7; Result.B := 9; end;
function FR8: TR8; begin WriteLn('FR8'); Result.I := $4002000000000000; end;
function FR8b: TR8b; begin WriteLn('FR8b'); Result.A := 1; Result.B := 2; end;
function FSet: TSet4; begin WriteLn('FSet'); Result := [0, 4, 31]; end;
function FArr: TArr4; begin WriteLn('FArr'); Result[0] := 1; Result[1] := 2; Result[2] := 3; Result[3] := 4; end;
function FCur: Currency; begin WriteLn('FCur'); Result := 1.5; end;
function FStr: string; begin WriteLn('FStr'); Result := 'abc'; end;
function Four: Integer; begin Result := 4; end;
function FPtr: Pointer; begin WriteLn('FPtr'); Result := Pointer($1234); end;
function FPtrRec: TPtrRec; begin WriteLn('FPtrRec'); Result.P := $5678; end;

procedure ShowSet(const Title: string; const S: TSet4);
var
  I: Integer;
begin
  Write(Title);
  for I := 0 to 31 do
    if I in S then Write(' ', I);
  WriteLn;
end;

procedure Results;
var
  R4: TR4; R8: TR8; R8b: TR8b; R2: TR2; A4: TArr4; A8: TArr8; St: TSet4; I: Integer; I64: Int64; S: Single;
  D: Double; W: Word;
begin
  R4 := TR4(FR4b()); WriteLn('record as record ', R4.I);
  R8b := TR8b(FR8()); WriteLn('record as record ', R8b.A, ' ', R8b.B);
  R4 := TR4(FI()); WriteLn('integer as record ', R4.I);
  R2 := TR2(FW()); WriteLn('word as record ', R2.A, ' ', R2.B);
  R8b := TR8b(FI64()); WriteLn('int64 as record ', R8b.A, ' ', R8b.B);
  R4 := TR4((FI)); WriteLn('in parentheses ', R4.I);
  R4 := TR4(Four + 1); WriteLn('an expression ', R4.I);
  I := Integer(FR4b); WriteLn('name as integer ', I);
  I64 := Int64(FR8b); WriteLn('name as int64 ', I64);
  W := Word(FR4b().B); WriteLn('field ', W);
  R8 := TR8(FD()); WriteLn('double as record ', R8.I);
  R4 := TR4(FS()); WriteLn('single as record ', R4.I);
  S := Single(FR4); WriteLn('name as single ', S:0:2);
  D := Double(FR8); WriteLn('name as double ', D:0:2);
  S := Single(FR4()); WriteLn('record as single ', S:0:2);
  A4 := TArr4(FR4()); WriteLn('record as array ', A4[0], ' ', A4[3]);
  A4 := TArr4(FI()); WriteLn('integer as array ', A4[0], ' ', A4[3]);
  A8 := TArr8(FD()); WriteLn('double as array ', A8[7]);
  St := TSet4(FR4()); ShowSet('record as set', St);
  St := TSet4(FI()); ShowSet('integer as set', St);
  R4 := TR4(FSet()); WriteLn('set as record ', R4.I);
  I := Integer(FSet); WriteLn('name as integer ', I);
  I := Integer(FArr); WriteLn('name as integer ', I);
  I := Integer(FArr()); WriteLn('array as integer ', I);
  R8 := TR8(FCur()); WriteLn('currency as record ', R8.I);
  with TR4b(FI()) do WriteLn('with ', A, ' ', B);
  WriteLn('field ', TR4b(FR4()).B);
  WriteLn('integer ', Integer(FR4b()));
end;

procedure Variables;
var
  R4: TR4; R8: TR8; St: TSet4; St1: TSet1; A4: TArr4; A8: TArr8; W2: TWords2; I: Integer; S: Single;
  D: Double; Cur: Currency; B: Byte;
begin
  D := 1.25; R8 := TR8(D); WriteLn('double as record ', R8.I);
  S := 0.5; R4 := TR4(S); WriteLn('single as record ', R4.I);
  R4.I := $40400000; S := Single(R4); WriteLn('record as single ', S:0:2);
  Single(R4) := 2.5; WriteLn('single written ', R4.I);
  TR4(S).I := $40800000; WriteLn('record written ', S:0:2);
  TR8b(D).B := 0; WriteLn('field written ', D = 0);
  St := [1, 2]; R4 := TR4(St); WriteLn('set as record ', R4.I);
  R4.I := 5; St := TSet4(R4); ShowSet('record as set', St);
  TR4(St).I := 3; ShowSet('record written', St);
  TSet4(R4) := [3]; WriteLn('set written ', R4.I);
  I := $04030201; A4 := TArr4(I); WriteLn('integer as array ', A4[0], A4[3]);
  I := Integer(A4); WriteLn('array as integer ', I);
  St := [0, 9]; A4 := TArr4(St); WriteLn('set as array ', A4[0], ' ', A4[1]);
  St := TSet4(A4); ShowSet('array as set', St);
  W2 := TWords2(A4); WriteLn('array as array ', W2[0], ' ', W2[1]);
  I := 6; St := TSet4(I); ShowSet('integer as set', St);
  TSet4(I) := [5]; WriteLn('set written ', I);
  TArr4(I)[1] := 1; WriteLn('element written ', I);
  Cur := 2; R8 := TR8(Cur); WriteLn('currency as record ', R8.I);
  R8.I := 50000; Cur := Currency(R8); WriteLn('record as currency ', Cur:0:2);
  A8 := TArr8(D); WriteLn('double as array ', A8[0]);
  B := 5; St1 := TSet1(B); WriteLn('byte as set ', 2 in St1);
  B := Byte(St1); WriteLn('set as byte ', B);
  I := 7; S := Single(I); WriteLn('integer as single ', S:0:2);
end;

procedure References;
var
  R: TPtrRec; R8b: TR8b; A8: TArr8; P: Pointer; Box, Other: TBox; Cls: TClass; D: Double;
begin
  P := Pointer($00010002);
  R := TPtrRec(P); WriteLn('pointer as record ', R.P);
  R8b := TR8b(P); WriteLn('pointer as record ', R8b.A, ' ', R8b.B);
  R.P := 99; P := Pointer(R); WriteLn('record as pointer ', NativeInt(P));
  R := TPtrRec(FPtr()); WriteLn('pointer as record ', R.P);
  P := Pointer(FPtrRec); WriteLn('name as pointer ', NativeInt(P));
  A8 := TArr8(P); WriteLn('pointer as array ', A8[0]);
  TR8b(P).A := 7; WriteLn('record written ', NativeInt(P));
  Pointer(R) := Pointer(11); WriteLn('pointer written ', R.P);
  Box := TBox.Create;
  Box.N := 42;
  R := TPtrRec(Box); WriteLn('object as record ', R.P = NativeInt(Pointer(Box)));
  Other := TBox(R); WriteLn('record as object ', Other.N);
  Cls := TBox;
  R := TPtrRec(Cls); WriteLn('class reference as record ', R.P = NativeInt(Pointer(Cls)));
  Cls := TClass(R); WriteLn('record as class reference ', Cls.ClassName);
  Box.Free;
  D := 1.5; P := Pointer(D); WriteLn('double as pointer ', NativeInt(P));
  D := Double(P); WriteLn('pointer as double ', D:0:2);
end;

procedure Operators;
var
  I: Integer; B: Byte; St: TSet4; Str: string;
  EI: TEI; II: TII; EI8: TEI8; ES: TES; IS_: TIS; EStr: TEStr; IStr4: TIStr4; Both: TBoth; Fn: TFn; FnI: TFnI;
begin
  I := 3; B := 2; St := [0, 2]; Str := 'xyz';
  EI := TEI(I); WriteLn('explicit ', EI.I);
  EI := TEI(5); WriteLn('explicit ', EI.I);
  EI := TEI(FI()); WriteLn('explicit ', EI.I);
  EI := TEI(I + 1); WriteLn('explicit ', EI.I);
  EI := TEI(B); WriteLn('explicit ', EI.I);
  II := TII(I); WriteLn('implicit ', II.I);
  II := TII(5); WriteLn('implicit ', II.I);
  II := TII(B); WriteLn('implicit ', II.I);
  EI8 := TEI8(I); WriteLn('explicit of another size ', EI8.I);
  EI8 := TEI8(B); WriteLn('explicit of another size ', EI8.I);
  ES := TES(St); WriteLn('explicit ', ES.I);
  ES := TES([1, 2]); WriteLn('explicit ', ES.I);
  ES := TES(FSet()); WriteLn('explicit ', ES.I);
  IS_ := TIS(St); WriteLn('implicit ', IS_.I);
  EStr := TEStr(Str); WriteLn('explicit ', EStr.P);
  EStr := TEStr(FStr()); WriteLn('explicit ', EStr.P);
  IStr4 := TIStr4('abc'); WriteLn('implicit of another size ', IStr4.I);
  Both := TBoth(I); WriteLn('both ', Both.I);
  Fn := TFn(Four); WriteLn('routine ', Fn.F());
  FnI := TFnI(Four); WriteLn('routine ', FnI.F());
end;

begin
  Results;
  Variables;
  References;
  Operators;
end.

(* Output:
FR4b
record as record 589831
FR8
record as record 0 1073872896
FI
integer as record 16909060
FW
word as record 6 5
FI64
int64 as record 84281096 16909060
FI
in parentheses 16909060
an expression 5
FR4b
name as integer 589831
FR8b
name as int64 8589934593
FR4b
field 9
FD
double as record -4611123068473966592
FS
single as record 1069547520
FR4
name as single 1.50
FR8
name as double 2.25
FR4
record as single 1.50
FR4
record as array 0 63
FI
integer as array 4 1
FD
double as array 192
FR4
record as set 22 23 24 25 26 27 28 29
FI
integer as set 2 8 9 17 24
FSet
set as record -2147483631
FSet
name as integer -2147483631
FArr
name as integer 67305985
FArr
array as integer 67305985
FCur
currency as record 15000
FI
with 772 258
field FR4
16320
integer FR4b
589831
double as record 4608308318706860032
single as record 1056964608
record as single 3.00
single written 1075838976
record written 4.00
field written TRUE
set as record 6
record as set 0 2
record written 0 1
set written 8
integer as array 14
array as integer 67305985
set as array 1 2
array as set 0 9
array as array 513 0
integer as set 1 2
set written 32
element written 288
currency as record 20000
record as currency 5.00
double as array 0
byte as set TRUE
set as byte 5
integer as single 7.00
pointer as record 65538
pointer as record 65538 0
record as pointer 99
FPtr
pointer as record 4660
FPtrRec
name as pointer 22136
pointer as array 120
record written 7
pointer written 11
object as record TRUE
record as object 42
class reference as record TRUE
record as class reference TBox
double as pointer 4609434218613702656
pointer as double 1.50
TEI.Explicit 3
explicit 30
TEI.Explicit 5
explicit 50
FI
TEI.Explicit 16909060
explicit 169090600
TEI.Explicit 4
explicit 40
TEI.Explicit 2
explicit 20
TII.Implicit 3
implicit 300
TII.Implicit 5
implicit 500
TII.Implicit 2
implicit 200
TEI8.Explicit 3
explicit of another size 30
TEI8.Explicit 2
explicit of another size 20
TES.Explicit FALSE
explicit 10
TES.Explicit TRUE
explicit 10
FSet
TES.Explicit FALSE
explicit 10
TIS.Implicit FALSE
implicit 100
TEStr.Explicit xyz
explicit 10
FStr
TEStr.Explicit abc
explicit 10
TIStr4.Implicit abc
implicit of another size 100
TBoth.Explicit 3
both 30
TFn.Explicit
routine 4
TFnI.Implicit
routine 4
*)
