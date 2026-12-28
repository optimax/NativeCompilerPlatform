program ListJoinErrors;

{ Bracketed lists joined where a dynamic array is expected, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Two
  Bracketed Lists Joined Into a Dynamic Array", its probes): - and * of lists E2015, beside an array too; an element of
  another type E2010 naming the array's element type and its own, the first list's or a later one's; a range anywhere,
  lists in parentheses and Exit's join a set, E2010 naming 'Set', or E2008 beside an array or compared with one; the same
  for a typed constant's, an inline variable's and an argument's join. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;

const
  C1: TInts = [1] - [2];
  C2: TInts = [1..2] + [3];
  C3: TInts = [1] + ['a'];

var
  A: TArray<Integer>;
  B: TInts;
  SA: array[0..1] of Integer;
  I: Integer;
  C: Char;

procedure Show(const X: TInts);
begin
end;

function F: TInts;
begin
  Exit([1] + [2]);
end;

begin
  A := [1, 2] - [2];
  A := [1, 2] * [2];
  A := [1] + ['a'];
  A := ['a'] + [1];
  A := [1..3] + [5];
  if A = [1] + [2] then WriteLn;
  A := [1] + [2] - [3];
  A := [1] + [2] * [3];
  SA := [1] + [2];
  A := [C] + [I];
  A := [1] + [nil];
  B := ([1] + [2]);
  B := [1] + ([2] + [3]);
  B := [1] - [2] + B;
  B := ['a'] - [1];
  B := B + ([1] + [2]);
  B := [1..2] - [3];
  Show([1] - [2]);
  Show([1] + ['a']);
  Show([1..2] + [3]);
  var Y: TInts := [1] - [2];
end.
