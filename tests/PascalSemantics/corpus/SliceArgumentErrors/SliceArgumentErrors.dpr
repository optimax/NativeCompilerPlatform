program SliceArgumentErrors;

{ Slice's arguments given to an open array parameter, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: E2193 for
  Slice()"; the corpus's SliceErrors for the rest): an array that is no static array E2016 (a dynamic array's, a
  string's, an Integer's), a count no Int64 takes E2010 'Int64' and its type, A's elements of another type than the
  parameter's E2010 naming both arrays, given to an array of const E2010 'array of TVarRec', an argument in error alone. }

{$APPTYPE CONSOLE}

type
  TA = array[0..4] of Integer;

var
  A: TA;
  B: array[1..3] of Byte;
  D: array of Integer;
  S: string;
  I: Integer;

procedure Take(const X: array of Integer);
begin
end;

procedure TakeConst(const X: array of const);
begin
end;

begin
  Take(Slice(D, 2));
  Take(Slice(S, 2));
  Take(Slice(I, 2));
  Take(Slice(A, 'x'));
  Take(Slice(A, 2.5));
  Take(Slice(A, 'ab'));
  Take(Slice(B, 2));
  TakeConst(Slice(A, 2));
  Take(Slice(Nope1, 2));
  Take(Slice(A, Nope2));
  WriteLn(Missing);
end.
