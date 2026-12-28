program TypedConstantParenthesis;
{ A typed constant whose = is missing before a parenthesis after its type's last name, as dcc64 37.0 reads it in its
  probes: the type ends at the name, "'=' expected but '(' found" there, and the parenthesis starts the value, an array's,
  a record's or a scalar's, read without another error, on the type's line or the next; the declarations after it read
  on (M declared). Written for these checks (TO-DO-PAS "Native Pascal: A Typed Constant's Missing = Before a
  Parenthesis, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TR = record
    A, B: Integer;
  end;
  TE = (E1, E2);

const
  N1: array[0..1] of Integer
  (1, 2);
  N2: array[0..1] of Integer (1, 2);
  N3: Integer (5);
  N4: Integer
  (5);
  R5: TR
  (A: 1; B: 2);
  N6: Byte (1);
  N7: TE (E1);
  N8: array[0..1] of Integer
  (1,                       2);
  M = 5;

begin
  WriteLn(N4, M);
end.
