program InlineDeclarationValue;

{ var or const where a constant's value is wanted after its missing =, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as dcc64", its probes): an
  inline declaration whose names are declared in the constant's section with their types, a program's variables
  global ones, a routine's local ones; E2026 at the token after it, E2008 there for a variable's value after =, E2010
  for a typed constant of a long string, a pointer or a class reference; a type no scope declares E2003, then E2622
  at the token after it, among statements too; a value's errors before the E2026, none after a lone name no scope
  declares where the declaration has no type. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  N1 var A1: Integer;
  N2 var S2: string;
  N3 var V3, W3: Integer;
  N4 const K4 = 5;
  N5 const K5: Integer = 6;
  N6 var V6 := 7;
  N7
  var V7: Integer;
  N8 var
    V8: Integer
    =
    5
    ;
  N9 var
    V9:
    TMissing9
    ;
  N10 const
    K10 =
    Lost10
    +
    1
    ;
  N11 const
    K11 =
    Lost11
    ;
  N12 var
    V12: Integer :=
    'a'
    ;
  N13 var
    V13, W13: Integer
    =
    Lost13
    ;
  N14 const
    K14:
    TMissing14
    =
    5
    ;
  X15: string var V15: Integer;
  X16: Pointer var V16: Integer;
  X17: Integer var V17: Integer;

procedure P;
const
  N18 var V18: Integer;
  N19 const K19: Integer = 6;
begin
  V18 := 'a';
  K19 := 1;
  WriteLn(N18, N19);
  var Q:
    TMissing20
    ;
end;

begin
  A1 := 1;
  S2 := 1;
  V3 := 'a';
  W3 := 'a';
  WriteLn(K4);
  K4 := 1;
  WriteLn(K5);
  K5 := 2;
  V6 := 'a';
  WriteLn(N1);
  V7 := 'a';
  V8 := 'a';
  V12 := 'a';
  V15 := 'a';
  V17 := 'a';
  V18 := 1;
  WriteLn(X15, X16, X17);
end.
