program ConstantValueDotCut;
{ A dot after a name no scope declares in a constant's, a typed constant's or an initialized variable's value, as dcc64
  37.0 reads it: the name's E2003, the value ended at the dot, the closing token of what the value is in wanted at the
  name after the dot (';', ']' of a set or an index, ')' of a parenthesis, a call, an array or a record constant), and
  that name the section's next declaration: X2 = 6 declares X2, X11: Integer = 11 a variable X11, X1; takes the next
  declaration as its value (E2003 for J1), as after a constant's = missing; an array constant so ended has no E2072;
  each error within 10 columns of another left out. Written for these checks (TO-DO-PAS "Native Pascal: A Dot After an
  Undeclared Name in a Constant's Value, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TR = record
    A, B: Integer;
  end;

const
  I1: Integer = Lost1.                         X1;
  J1 = 1;

  I2: Integer = Lost2.X2 = 2;

  S3: set of Byte = [1, Lost3.                    X3];
  J3 = 3;

  R4: TR = (A: Lost4.                         X4; B: 2);

  A5: array[0..1] of Integer = (Lost5.                    X5, 5);

  I6: Integer = Abs(Lost6.                        X6) + 1;

  C7 = Lost7.                      X7 = 7;

  S8 = 'abc';
  C8: Char = S8[Lost8.                      X8];
  J8 = 8;

  I9: Integer = (Lost9).                      X9 = 9;

  T10: TMissing10 = 1;
  I10: Integer = T10.                      X10 = 10;

  A15: array[0..1] of Integer = ((Lost15.                    X15), 2);

  I16: Integer = Lost16.X16 + 1;

  A17: TArray<Integer> = [Lost17.X17];
  J17 = 17;

var
  V11: Integer = Lost11.                      X11: Integer = 11;

type
  TC = class
  const
    I14 = Lost14.                      X14 = 14;
  public
    F: Integer;
  end;

procedure P;
const
  L13: Integer = Lost13.                      X13 = 13;
begin
  WriteLn(X13);
end;

begin
  WriteLn(X2, X7, X9, X10, X11, X16, TC.X14);
  P;
end.
