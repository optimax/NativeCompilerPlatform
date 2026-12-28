program VariantArrayEndsAtName;

{ A typed constant's array constant of variants or files whose last element is a name alone, as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: An Array Constant Ending at a Name Alone or Missing Its Closing Parenthesis, as dcc64",
  its probes): E2071 at the name, which starts the section's next declaration, as a whole value that starts with a
  name does: the constant of that name whose = is missing takes the next declaration as its value, then its E2004;
  an element that a comma follows, or that only starts with a name, is E2071 alone. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TF = file of Integer;

const
  K = 1;
  A1: array[0..0] of Variant = (K);
  W1 = 5;
  A2: array[0..1] of Variant = (1, K);
  W2 = 5;
  A3: array[0..0, 0..0] of Variant = ((K));
  W3 = 5;
  A4: array[0..1] of Variant = (K, 1);
  W4 = 5;
  A5: array[0..0] of Variant = (K + 1);
  W5 = 5;
  A6: array[0..0] of TF = (K);
  W6 = 5;

type
  TC = class
  const
    A7: array[0..0] of OleVariant = (K);
    W7 = 5;
  end;

begin
  WriteLn(W1);
  WriteLn(W2);
  WriteLn(W3);
  WriteLn(W4, W5);
  WriteLn(W6);
  WriteLn(TC.W7);
end.
