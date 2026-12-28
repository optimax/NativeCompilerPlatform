program ConstantsAssignedBeyondRange;

{ An integer constant assigned beyond the range of its integer type (TO-DO-PAS "Native Pascal: W1012 for an Integer
  Constant Assigned Beyond Its Type"), as dcc64 37.0 compiles it: W1012, and the value assigned cut to the type's size
  and sign. Assignments to each integer size, negative constants, untyped constants, constant expressions and typecasts
  to another type, a subrange's, a record's field, a static and a dynamic array's element, a property, Result, Exit, a
  typed constant, an initialized variable, a default parameter and a for loop's bounds. Under range checks the constant
  is converted when the program runs, and fails as a range error where it is reached: an assignment, an argument, a
  property, Result, Exit, a for loop's bound, an inline constant; a typed constant's, an initialized variable's and a
  default parameter's value is no constant there (E2026, tests\PascalSemantics' corpus ConstantsAssignedBeyondRange). A
  typed constant is a variable to the program and is assigned with no warning; a typecast's constant of the type itself
  is taken as it is. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TSmall = 1..10;
  TNeg = -5..5;
  TRec = record
    F: Byte;
  end;
  TObj = class
    FB: Byte;
    property PB: Byte read FB write FB;
  end;
  TStep = procedure;

const
  K = 10000000000;
  KB = 300;
  TK: Integer = 300;
  CB: Byte = 300;
  CS: TSmall = 20;
  CI: Integer = 10000000000;

var
  VB: Byte = 300;
  VW: Word = -1;
  VI: Integer = 3000000000;
  B: Byte;
  W: Word;
  SH: ShortInt;
  SM: SmallInt;
  I: Integer;
  C: Cardinal;
  I64: Int64;
  U64: UInt64;
  S: TSmall;
  N: TNeg;
  R: TRec;
  A: array[0..1] of Byte;
  D: array of Byte;
  O: TObj;

function ResultByte: Byte;
begin
  Result := 300;
end;

function ResultInteger: Integer;
begin
  Result := 10000000000;
end;

function ExitByte: Byte;
begin
  Exit(300);
end;

function ResultSmall: TSmall;
begin
  Result := 20;
end;

procedure Defaulted(X: Byte = 300; Y: ShortInt = 200);
begin
  WriteLn('Defaulted ', X, ' ', Y);
end;

procedure Loops;
var
  LB: Byte;
  LS: TSmall;
  LW: Word;
  Count: Integer;
begin
  Count := 0;
  for LB := 300 to 302 do Inc(Count);
  WriteLn('For ', Count);
  Count := 0;
  for LB := 1 to 256 do Inc(Count);
  WriteLn('For ', Count);
  Count := 0;
  for LS := 0 to 2 do Inc(Count);
  WriteLn('For ', Count);
  Count := 0;
  for LW := 65530 to 65540 do Inc(Count);
  WriteLn('For ', Count);
end;

procedure InlineConstant;
begin
  const X: Byte = 300;
  WriteLn('Inline ', X, ' ', X + 1);
end;

{$R+}

procedure TakeByte(X: Byte);
begin
  WriteLn('TakeByte ', X);
end;

procedure TakeConst(const X: Byte);
begin
  WriteLn('TakeConst ', X);
end;

function CheckedResult: Byte;
begin
  Result := 300;
end;

function CheckedExit: Byte;
begin
  Exit(-1);
end;

procedure CheckedAssign; begin B := 300; WriteLn(B); end;
procedure CheckedNegative; begin C := -1; WriteLn(C); end;
procedure CheckedWide; begin I := 10000000000; WriteLn(I); end;
procedure CheckedSubrange; begin S := 0; WriteLn(S); end;
procedure CheckedOwnCast; begin S := TSmall(20); WriteLn(S); end;
procedure CheckedOtherCast; begin B := Word(300); WriteLn(B); end;
procedure CheckedField; begin R.F := 300; WriteLn(R.F); end;
procedure CheckedElement; begin A[1] := 300; WriteLn(A[1]); end;
procedure CheckedProperty; begin O.PB := 300; WriteLn(O.PB); end;
procedure CheckedArgument; begin TakeByte(300); end;
procedure CheckedConstArgument; begin TakeConst(300); end;
procedure CheckedResultCall; begin WriteLn(CheckedResult); end;
procedure CheckedExitCall; begin WriteLn(CheckedExit); end;

procedure CheckedFor;
var
  LB: Byte;
  Count: Integer;
begin
  Count := 0;
  for LB := 250 to 256 do Inc(Count);
  WriteLn(Count);
end;

procedure CheckedForVariable;
var
  LB: Byte;
  Count, Last: Integer;
begin
  Last := 256;
  Count := 0;
  for LB := 250 to Last do Inc(Count);
  WriteLn(Count);
end;

procedure CheckedInline;
begin
  const X: Byte = 300;
  WriteLn(X);
end;

procedure CheckedWithin; begin B := 255; WriteLn(B); end;

{$R-}

procedure Try1(const Name: string; Step: TStep);
begin
  try
    Write(Name, ' ');
    Step;
    WriteLn(Name, ' ok');
  except
    on E: Exception do WriteLn(E.ClassName);
  end;
end;

begin
  B := 300;
  WriteLn('Byte ', B);
  B := -1;
  WriteLn('Byte ', B);
  B := KB;
  WriteLn('Byte ', B);
  B := 200 + 100;
  WriteLn('Byte ', B);
  B := Word(300);
  WriteLn('Byte ', B);
  B := Byte(300);
  WriteLn('Byte ', B);
  B := TK;
  WriteLn('Byte ', B);
  W := 70000;
  WriteLn('Word ', W);
  W := -1;
  WriteLn('Word ', W);
  W := -70000;
  WriteLn('Word ', W);
  SH := 200;
  WriteLn('ShortInt ', SH);
  SH := -200;
  WriteLn('ShortInt ', SH);
  SM := 40000;
  WriteLn('SmallInt ', SM);
  I := 10000000000;
  WriteLn('Integer ', I);
  I := K;
  WriteLn('Integer ', I);
  I := 3000000000;
  WriteLn('Integer ', I);
  I := High(Int64);
  WriteLn('Integer ', I);
  I := Low(Int64);
  WriteLn('Integer ', I);
  C := -1;
  WriteLn('Cardinal ', C);
  C := 10000000000;
  WriteLn('Cardinal ', C);
  I64 := 10000000000;
  WriteLn('Int64 ', I64);
  U64 := -1;
  WriteLn('UInt64 ', U64);
  S := 20;
  WriteLn('TSmall ', S);
  S := 0;
  WriteLn('TSmall ', S);
  S := 300;
  WriteLn('TSmall ', S);
  N := 300;
  WriteLn('TNeg ', N);
  N := -6;
  WriteLn('TNeg ', N);
  R.F := 300;
  WriteLn('Field ', R.F);
  A[0] := 300;
  WriteLn('Element ', A[0]);
  SetLength(D, 1);
  D[0] := 301;
  WriteLn('Dynamic ', D[0]);
  O := TObj.Create;
  O.PB := 302;
  WriteLn('Property ', O.PB);
  WriteLn('Result ', ResultByte, ' ', ResultInteger, ' ', ResultSmall);
  WriteLn('Exit ', ExitByte);
  WriteLn('Typed ', CB, ' ', CS, ' ', CI);
  WriteLn('Initialized ', VB, ' ', VW, ' ', VI);
  Defaulted;
  Loops;
  InlineConstant;
  Try1('Assign', CheckedAssign);
  Try1('Negative', CheckedNegative);
  Try1('Wide', CheckedWide);
  Try1('Subrange', CheckedSubrange);
  Try1('OwnCast', CheckedOwnCast);
  Try1('OtherCast', CheckedOtherCast);
  Try1('Field', CheckedField);
  Try1('Element', CheckedElement);
  Try1('Property', CheckedProperty);
  Try1('Argument', CheckedArgument);
  Try1('ConstArgument', CheckedConstArgument);
  Try1('Result', CheckedResultCall);
  Try1('Exit', CheckedExitCall);
  Try1('For', CheckedFor);
  Try1('ForVariable', CheckedForVariable);
  Try1('Inline', CheckedInline);
  Try1('Within', CheckedWithin);
  O.Free;
end.

(* Output:
Byte 44
Byte 255
Byte 44
Byte 44
Byte 44
Byte 44
Byte 44
Word 4464
Word 65535
Word 61072
ShortInt -56
ShortInt 56
SmallInt -25536
Integer 1410065408
Integer 1410065408
Integer -1294967296
Integer -1
Integer 0
Cardinal 4294967295
Cardinal 1410065408
Int64 10000000000
UInt64 18446744073709551615
TSmall 20
TSmall 0
TSmall 44
TNeg 44
TNeg -6
Field 44
Element 44
Dynamic 45
Property 46
Result 44 1410065408 20
Exit 44
Typed 44 20 1410065408
Initialized 44 65535 -1294967296
Defaulted 44 -56
For 3
For 0
For 3
For 0
Inline 44 45
Assign ERangeError
Negative ERangeError
Wide ERangeError
Subrange ERangeError
OwnCast 20
OwnCast ok
OtherCast ERangeError
Field ERangeError
Element ERangeError
Property ERangeError
Argument ERangeError
ConstArgument ERangeError
Result ERangeError
Exit ERangeError
For ERangeError
ForVariable ERangeError
Inline ERangeError
Within 255
Within ok
*)
