program TypeNameConstantValue;
{ A type's name that is no class's as a constant's, a typed constant's or an initialized variable's value, as dcc64 37.0
  reads it, a typecast whose parenthesis is missing: "'(' expected" at the token after the name; where that is the
  declaration's semicolon, E2026 at the token after it, the next declaration read from there (D1 to D5 declared), E2066
  at a begin; after + or -, the operands bound (Lost8's E2003), E2026 at the token after the value where they hold no
  error; after another operator E2066 at the operand after it. Written for these checks (TO-DO-PAS "Native Pascal: A
  Type's Name Used as a Value, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;
  TEnum = (eA, eB);
  PInt = ^Integer;

const
  C1: Integer = Integer;
  D1 = 'a';

  C2 = TEnum;
  D2: Char = 'b';

  C3 = TRec;
  D3 = 'c';

  C4 = PInt;
  D4 = 'd';

  C5                Integer            ;
  D5 = 'e';

  C6 = Integer                         +                    1                    ;
  D6 = 'f';

  C7: Integer = Integer
    -
    1
    +
    2
    ;
  D7 = 'g';

  C8 = Integer                         +                    Lost8;
  D8 = 'h';

  C9 = Integer                         *                    9                    ;
  D9 = 'i';

  C11: Integer = Integer;
  D11: Integer = 'k';

var
  V12: Integer = Integer;
  W12: Integer;

procedure P13;
const
  C13 = Integer;
begin
  W12 := 'l';
end;

procedure P14;
const
  C14 = Integer;
var
  X14: Integer;
begin
  X14 := 'm';
end;

procedure P15;
const
  C15: Integer = Integer;
type
  T15 = Integer;
begin
end;

procedure P16;
const
  C16 = Integer;
procedure Q16;
begin
end;
begin
  Q16;
end;

procedure P17;
begin
  W12 := D1;
  W12 := D2;
  W12 := D3;
  W12 := D4;
  W12 := D5;
  W12 := D6;
  W12 := D7;
  W12 := D8;
  W12 := D9;
  W12 := C1;
  W12 := C2;
end;

const
  C18 = Integer;

begin
end.
