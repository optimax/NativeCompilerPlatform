program UndeclaredInConstantOperation;
{ A name no scope declares in a constant's value, as dcc64 37.0 takes it in its probes: E2003 at the name, then E2026
  "Constant expression expected" at the token after the value where the value is an operation that is no constant's on
  it (Y + 2, -Y, Abs(Y), [Y], Y = 2, Integer(Y), Sqr(Y + 1)), by its rule for errors close together (its semicolon far
  along, or on the next line), a typed constant's, an initialized variable's, an array constant's element's and a record
  constant's field's too, and after the value read from a constant's missing = (X1; then Y20 = 2) and before a dot that
  ends the value (1 + Lost.X2, at X2); none for the name alone, in parentheses, not of it, its call, SizeOf and High of
  it and an operation with a string. Written for these checks (TO-DO-PAS "Native Pascal: dcc64's Extra E2026 After E2003
  in a Constant's Value", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TR = record
    F: Integer;
  end;

var
  V1: Integer = -Y21                    ;

const
  C1 = Y1 + 2                    ;
  C2 = -Y2                    ;
  C3 = Abs(Y3)                    ;
  C4 = [Y4]                    ;
  C5 = Y5 = 2                    ;
  C6 = Integer(Y6)                    ;
  C7 = Sqr(Y7 + 1)                    ;
  C8 = Y8 + 2
  ;
  D1 = Y9                    ;
  D2 = (Y10)                    ;
  D3 = not Y11                    ;
  D4 = SizeOf(Y12 + 1)                    ;
  D5 = Y13 + 'a'                    ;
  D6 = Y14(1)                    ;
  D7 = High(Y15)                    ;
  T1: Integer = Y16 + 2                    ;
  A1: array[0..1] of Integer = (Y17 + 1                    , 2);
  R1: TR = (F: Y18 + 1                    );
  S1: set of Byte = [Y19]                    ;
  X1;
  Y20 = 2                    ;
  I1: Integer = 1 + Lost.                       X2;

begin
end.
