program ResultTypecastErrors;

{ A typecast of a function's result (TO-DO-PAS "Native Pascal: A Typecast of a Function's Result to a Record"), on dcc64
  37.0's lines. A routine's name not called (F, Obj.Method, TFoo.Create, without parentheses) cast to a record, a static
  array or a set is the routine, no variable: E2089, whatever the result's type and size, the record's own type too, read,
  with a part written, in a with statement and as an argument; where the record has a class operator Explicit or Implicit
  that takes the result, E2010 naming the routine 'Procedure', as dcc64 names it; a record's operators from the result's
  type, a Pointer or the record itself take nothing. A real cast to an integer is E2089 (a variable's, a call's, a
  Currency's, a Comp's), and so is a constant cast to a static array or a set. A typecast that converts its operand's
  value, an integer to a real or an ordinal to an ordinal of another size, is no variable: E2064 assigned or given to Inc,
  and E2197 (Constant object cannot be passed as var parameter) as a var argument, as dcc64 reports it. What stays legal:
  a call with parentheses, in parentheses or in an expression cast to a record of its size, a routine's name cast to an
  ordinal or a real (its call), a property's value read through a getter, a procedural
  variable, a routine given to a record's operator from a procedural type, and a variable's typecast written. Written
  for these checks. }

{$APPTYPE CONSOLE}

type
  TFunc = function: Integer;
  TR1 = record B: Byte; end;
  TR4 = record I: Integer; end;
  TR4b = record A, B: Word; end;
  TR8 = record I: Int64; end;
  TR16 = record A, B: Int64; end;
  TSet4 = set of 0..31;
  TArr4 = array[0..3] of Byte;
  TEI = record I: Integer; class operator Explicit(A: Integer): TEI; end;
  TII = record I: Integer; class operator Implicit(A: Integer): TII; end;
  TES = record I: Integer; class operator Explicit(A: TSet4): TES; end;
  TEStr = record P: Pointer; class operator Explicit(const S: string): TEStr; end;
  TSrc = record I: Integer; end;
  TTarget = record I: Integer; class operator Implicit(const S: TSrc): TTarget; end;
  TTwo = record I: Int64; class operator Explicit(A: Int64): TTwo; class operator Explicit(A: Integer): TTwo; end;
  TPtrOp = record I: Integer; class operator Explicit(A: Pointer): TPtrOp; end;
  TConverted = record I: Integer; end;
  TSource = record I: Integer; class operator Explicit(const S: TSource): TConverted; end;
  TFn = record F: TFunc; class operator Explicit(A: TFunc): TFn; end;
  TFnInt = record I: Integer; class operator Explicit(A: TFunc): TFnInt; class operator Explicit(A: Integer): TFnInt; end;

  TKeeper = class
    FI: Integer;
    function GetI: Integer;
    function GetR: TR4b;
    class function ClassI: Integer;
    procedure Test;
    property PropGetter: Integer read GetI;
  end;

class operator TEI.Explicit(A: Integer): TEI; begin Result.I := A; end;
class operator TII.Implicit(A: Integer): TII; begin Result.I := A; end;
class operator TES.Explicit(A: TSet4): TES; begin Result.I := 1; end;
class operator TEStr.Explicit(const S: string): TEStr; begin Result.P := nil; end;
class operator TTarget.Implicit(const S: TSrc): TTarget; begin Result.I := S.I; end;
class operator TTwo.Explicit(A: Int64): TTwo; begin Result.I := A; end;
class operator TTwo.Explicit(A: Integer): TTwo; begin Result.I := A; end;
class operator TPtrOp.Explicit(A: Pointer): TPtrOp; begin Result.I := 1; end;
class operator TSource.Explicit(const S: TSource): TConverted; begin Result.I := S.I; end;
class operator TFn.Explicit(A: TFunc): TFn; begin Result.F := A; end;
class operator TFnInt.Explicit(A: TFunc): TFnInt; begin Result.I := 1; end;
class operator TFnInt.Explicit(A: Integer): TFnInt; begin Result.I := A; end;

function TKeeper.GetI: Integer; begin Result := FI; end;
function TKeeper.GetR: TR4b; begin Result.A := 1; end;
class function TKeeper.ClassI: Integer; begin Result := 2; end;

function FI: Integer; begin Result := 4; end;
function FW: Word; begin Result := 2; end;
function FB: Boolean; begin Result := True; end;
function FS: Single; begin Result := 1.5; end;
function FD: Double; begin Result := 2.5; end;
function FStr: string; begin Result := 'abc'; end;
function FObj: TObject; begin Result := nil; end;
function FR1: TR1; begin Result.B := 1; end;
function FR4: TR4; begin Result.I := 4; end;
function FR4b: TR4b; begin Result.A := 4; end;
function FR8: TR8; begin Result.I := 8; end;
function FR16: TR16; begin Result.A := 16; end;
function FSet: TSet4; begin Result := [1]; end;
function FII: TII; begin Result.I := 4; end;
function FSrc: TSrc; begin Result.I := 4; end;
function FSource: TSource; begin Result.I := 4; end;
function FDef(X: Integer = 1): Integer; begin Result := X; end;
function FGetFunc: TFunc; begin Result := FI; end;
procedure Show(R: TR4); begin end;
procedure ShowVar(var R: TR4); begin end;
procedure ChangeB(var B: Byte); begin end;

procedure TKeeper.Test;
var
  R4: TR4;
begin
  R4 := TR4(GetI);
  R4 := TR4(Self.GetI);
end;

procedure Nesting;
var
  R4: TR4;

  function Nested: Integer;
  begin
    Result := 1;
  end;

begin
  R4 := TR4(Nested);
end;

var
  R1: TR1; R4: TR4; R4b: TR4b; R8: TR8; R16: TR16; St: TSet4; A4: TArr4; EI: TEI; II: TII; ES: TES; EStr: TEStr;
  Tg: TTarget; Tw: TTwo; PO: TPtrOp; Cv: TConverted; Fn: TFn; FnInt: TFnInt; K: TKeeper; F: TFunc;
  I: Integer; I64: Int64; B: Byte; W: Word; C: Char; S: Single; D: Double; Cur: Currency; Cm: Comp;
begin
  { A routine's name cast to a record, a static array or a set. }
  R4 := TR4(FR4b);
  R4b := TR4b(FR4);
  R4 := TR4(FR4);
  R16 := TR16(FR16);
  R4 := TR4(FR8);
  R4 := TR4(FI);
  R1 := TR1(FB);
  R4 := TR4(FW);
  R4 := TR4(FS);
  R8 := TR8(FD);
  R8 := TR8(FStr);
  R8 := TR8(FObj);
  A4 := TArr4(FR4);
  A4 := TArr4(FI);
  St := TSet4(FI);
  St := TSet4(FSet);
  R4 := TR4(FSet);
  R4b := TR4b(K.GetR);
  R4 := TR4(K.GetI);
  R4 := TR4(TKeeper.ClassI);
  R8 := TR8(TObject.Create);
  R4 := TR4(FDef);
  R8 := TR8(FGetFunc);
  TR4(FI).I := 1;
  with TR4(FI) do I := 1;
  Show(TR4(FI));
  ShowVar(TR4(FI));
  { Of a record with class operators. }
  EI := TEI(FI);
  II := TII(FI);
  ES := TES(FSet);
  EStr := TEStr(FStr);
  Tg := TTarget(FSrc);
  Tw := TTwo(FI);
  FnInt := TFnInt(FI);
  PO := TPtrOp(FI);
  II := TII(FII);
  Cv := TConverted(FSource);
  { A real cast to an integer; a constant to a static array or a set. }
  I := Integer(S);
  I64 := Int64(D);
  I := Integer(FS);
  I64 := Int64(FD());
  I64 := Int64(Cur);
  I64 := Int64(Cm);
  Integer(S) := 1;
  A4 := TArr4(5);
  St := TSet4(5);
  { A typecast that converts the value written. }
  Single(I) := 1;
  Double(I64) := 1;
  Byte(I) := 5;
  Integer(B) := 5;
  Inc(Byte(I));
  ChangeB(Byte(I));
  { Legal. }
  R4 := TR4(FI());
  R4 := TR4((FI));
  R4 := TR4(FI + 0);
  R4 := TR4(FR4b());
  St := TSet4(FI());
  A4 := TArr4(FR4());
  R8 := TR8(FD());
  I := Integer(FR4);
  S := Single(FR4);
  D := Double(FR8);
  R4 := TR4(K.PropGetter);
  R8 := TR8(F);
  Fn := TFn(FI);
  EI := TEI(FI());
  TSet4(I) := [5];
  Single(R4) := 1;
  TR4(S).I := 1;
  Cardinal(I) := 5;
  Char(W) := 'a';
  Cur := Currency(I64);
  S := Single(I);
end.
