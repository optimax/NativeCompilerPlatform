program NotAType;
{ Names of no type where a type should be (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units", "Native Pascal: A Variable,
  Routine or Constant Used as a Type, as dcc64 Reports It"), on dcc64 37.0's lines: E2005 where only a type's name stands
  (a parameter's type, an open array parameter's element, a result, a procedural type's result, a property's type, a
  pointer's target, class of); E2622 as an inline variable's type; elsewhere E2007 for a variable, a typed constant, a
  parameter and a routine (a System routine dcc64 declares, Sin, ParamStr, too), E2029 "'..' expected" at the token after a
  constant or an enumeration's value (after a typed constant's value), E2026 for WriteLn and Halt, E2029 "'(' expected"
  for Length and SizeOf, E2097 for Break. }

type
  TE = (eA, eB);

const
  C = 5;
  TC: Integer = 1;

var
  Count: Integer;
  Copy: Count;
  Line: WriteLn;
  K: C;
  L: eA;
  M: TC;
  N: Sin;
  O: ParamStr;
  P: Length;
  Q: Halt;
  R: Break;
  S: array of C;
  K2: C = 0;

type
  TR = record
    F: Count;
    G: SizeOf;
  end;
  TA = array[0..1] of Count;
  TS = set of eA;
  TP = function: Count;
  PC = ^C;
  CC = class of Count;
  TC1 = class
    FX: Integer;
    property X: TC read FX;
  end;

procedure Take(A: Count; const B: array of WriteLn);
var
  D: A;
begin
end;

function Make: C;
begin
end;

procedure Own;
begin
end;

var
  T: Own;

begin
  var I: Count;
  var J: C;
end.
