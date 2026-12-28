program ConcatListErrors;

{ Concat of bracketed lists alone given to a dynamic array, as dcc64 37.0 reports its errors (TO-DO-PAS "Native Pascal:
  Concat of Bracketed Lists Alone Given to a Dynamic Array", its probes): an element of another type E2010 naming the
  array's element type and its own, the first list's or a later one's; a list with a range E2008, beside an array too;
  a join of lists with - or * E2015, beside an array too; a join in parentheses a set, E2008 beside an array. Written for
  these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;

var
  A: TInts;

procedure Take(const X: TInts);
begin
end;

begin
  A := Concat([1], ['a']);
  A := Concat(['a'], [1]);
  A := Concat([nil], [1]);
  A := Concat([1..2], [3]);
  A := Concat([1], [2..3]);
  A := Concat(A, [1..2]);
  A := Concat([1..2], A);
  A := Concat([1], [2..3], A);
  A := Concat([1] - [2], [3]);
  A := Concat(A, [1] * [2]);
  A := Concat(A, ([1] + [2]));
  Take(Concat([1], ['a']));
end.
