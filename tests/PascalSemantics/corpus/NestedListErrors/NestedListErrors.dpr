program NestedListErrors;

{ Nested bracketed lists given to a dynamic array of dynamic arrays, as dcc64 37.0 reports their errors (TO-DO-PAS
  "Native Pascal: Nested Bracketed Lists Given to a Dynamic Array of Dynamic Arrays", its probes): an inner element of
  another type E2010 naming the inner array's element type and its own, at two and three levels, assigned and as an
  argument; a value of no array where an inner array is expected E2010 naming the inner array's type and its own; an
  inner list with a range a set (E2010 'TInts' and 'Set'); a list of lists given to an open array of arrays a set too.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TM = array of TInts;
  TM3 = array of TM;

var
  M: TM;
  M3: TM3;
  A: TInts;

procedure Take(const X: TM);
begin
end;

procedure TakeOpen(const X: array of TInts);
begin
end;

begin
  M := [[1], ['a']];
  M := [1, 2];
  M := [[1], 2];
  M := [[1..2], [3]];
  M := [A, [1]];
  M := [[1], A];
  M3 := [[1], [2]];
  M3 := [[[1]], [['a']]];
  Take([[1], ['x']]);
  Take([1]);
  M := [[nil]];
  M := [A];
  TakeOpen([[1, 2], [3]]);
end.
