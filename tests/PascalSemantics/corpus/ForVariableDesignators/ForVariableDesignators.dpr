program ForVariableDesignators;

{$APPTYPE CONSOLE}

{ A for or a for-in loop's variable that is no name alone, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: E1019 for a
  Qualified For-Loop Variable", its probes): a record's or an object's field, another unit's variable after its unit's
  name, an element, a dereference, a call, a typecast, a name in parentheses, an address, Self's field, each E1019 on the
  line of the := or the in after it; its bounds and elements given to its type as an assignment's values (E2010), its
  body bound. One whose name is undeclared or of what has no members is E2003 or E2671, and a for loop's E2029 at its :=,
  its first bound not read; an error in an index is not. The program's own global after the program's name is the
  variable: a loop's in the main block, W1019 in a routine. }

uses
  ForVariableDesignatorsUnit;

type
  TR = record X: Integer; S: string; D: Double; end;
  TC = class F: Integer; procedure M; end;
  TA = array[0..2] of Integer;

var
  R: TR; C: TC; A: TA; P: ^Integer; I: Integer; D: array of Integer; SA: array[0..1] of string;

function Fn: Integer;
begin
  Result := 0;
end;

procedure TC.M;
begin
  for Self.F := 1 to 2 do;
end;

procedure Loc;
var
  LR: TR;
  LA: TA;
  I: Integer;
begin
  for LR.X := 1 to 2 do;
  for LA[0] := 1 to 2 do;
  I := 0;
  for ForVariableDesignators.I := 1 to 2 do
    Write(I);
  for ForVariableDesignators.I in A do;
end;

begin
  for ForVariableDesignatorsUnit.V := 1 to 2 do;
  for R.X := 1 to 2 do;
  for C.F := 1 to 2 do;
  for A[0] := 1 to 2 do;
  for P^ := 1 to 2 do;
  for D[0] := 1 to 2 do;
  for R.X in A do;
  for A[1] in A do;
  for ForVariableDesignatorsUnit.V in A do;
  for P^ in [1, 2] do;
  for (I) := 1 to 2 do;
  for Byte(I) := 1 to 2 do;
  for Fn() := 1 to 2 do;
  for @I := 1 to 2 do;
  for (R).X := 1 to 2 do;
  for
    R
    .X
    :=
    1 to 2 do;
  for R.X := 1 to 2 do
    Undeclared1;
  for R.X :=
    'a' to 200 do;
  for R.X :=
    Undeclared2 to 2 do;
  for R.X in
    5 do;
  for R.X := 1 to 2 do
    for R.X := 1 to 2 do;
  for C.F := 1 to 2 do
  begin
    R.X := 1;
    Undeclared3;
  end;
  for R.S :=
    'a' to 'b' do;
  for R.D :=
    1 to 2 do;
  for R.S in
    SA do;
  for R.X in
    SA do;
  for R.S in
    A do;
  for Gone1.X := 1 to 2 do;
  for
    Gone2.X
    := 1 to 2 do
    Undeclared4;
  for
    Gone3.X
    :=
    Undeclared5
    downto
    Undeclared6
    do;
  for I.Y := 1 to 2 do;
  for
    I.Z
    := 1 to 2 do;
  for A[Undeclared7] := 1 to 2 do;
  for
    A[Undeclared8]
    := 1 to 2 do;
  for ForVariableDesignators.I := 1 to 2 do
    Write(ForVariableDesignators.I);
  for ForVariableDesignators.I in A do;
end.
