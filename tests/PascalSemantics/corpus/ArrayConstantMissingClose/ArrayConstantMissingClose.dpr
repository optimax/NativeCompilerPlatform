program ArrayConstantMissingClose;

{ A typed constant's array constant whose closing parenthesis is missing, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: An Array Constant Ending at a Name Alone or Missing Its Closing Parenthesis, as dcc64", its probes): at a
  semicolon "')' expected" there, the semicolon taken for the parenthesis, E2072 at the token after it where the
  elements are too few or too many, else the declaration's "';' expected" there; at a name "')' expected" alone, the
  name the next declaration's; E2072 at the token after the closing parenthesis, after the elements' errors.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  A1: array[0..1] of Integer = (1;
  Y1 = 1;
  A2: array[0..1] of Integer = (1, 2, 3;
  Y2 = 2;
  A3: array[0..1] of Integer = (1, 2;
  Y3 = 3;
  A4: array[0..1] of Integer = (1, 2
    ;
  Y4 = 4;
  A5: array[0..1] of Integer = (1, Lost5;
  Y5 = 5;
  A6: array[0..1] of Integer = (1 2);
  Y6 = 6;
  A7: array[0..1] of Integer =
    (
    Lost7
    ,
    Lost8
    ,
    Lost9
    )
    ;
  A8: array[0..1] of Integer =
    (
    Lost10
    )
    ;
  A9: array[0..1, 0..1] of Integer = ((1, 2), (3));
  A10: array[0..1] of Integer = (1 X10);

begin
  WriteLn(Y1, Y2, Y3, Y4, Y5, Y6);
end.
