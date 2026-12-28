program ConstantNameComma;
{ A constant without a type whose name a comma follows, as dcc64 37.0 reads it in its probes: "'=' expected but ','
  found", then the name after the comma read as the constant's value, undeclared (X1, Y1 = 5 E2003 Y1 far along; X2, Y2
  close by left out), the rest of the list skipped to the "=" (X3, Y3, Z3 = 5 the E2003 of Y3 alone) and to the
  semicolon after a type and a value (X4, Y4: Integer = 5), and the next declaration read on (Z5 = 6 declared); in a
  class's const section too; and a name, a colon and a type with no value: "';' expected" at the colon left out after
  the E2003, the type's name read as the next constant's, its "'=' expected" at the semicolon given 11 columns after the
  E2003, its value then missing at the token after (the class's end, and begin), "Expression expected", and the second
  constant named Integer E2004 after the value. Written for these checks (TO-DO-PAS "Native Pascal: An Untyped
  Constant's Name Followed by a Comma or a Word, and E2004's Place, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  X1,                      Y1 = 5;

  X2, Y2 = 5;

  X3,                      Y3,                      Z3 = 5;

  X4,                      Y4: Integer = 5;

  X5,                      Y5 = 5;
  Z5 = 6;

type
  TC = class
  const
    X6,                      Y6 = 5;
  end;

  TD = class
  const
    X7,                      Y7: Integer;
  end;

const
  X8,                      Y8: Integer;

begin
  WriteLn(Z5);
end.
