program VariantValueStartsDeclaration;
{ A typed constant or an initialized variable of a variant or a file whose value starts with a name, as dcc64 37.0
  reads it: E2071 at that name, which starts the section's next declaration, a constant's (N = 3 declares N, M: Word =
  4 a typed M) or a variable's; K; is a constant without its =, "'=' expected but ';' found" at its semicolon, its
  value read from the token after it, so that the next declaration's name is undeclared, K redeclared after it, and
  "';' expected but ':' found" at the next declaration's colon; K + 1, Copy('a', 1) and K.L nothing more, their errors
  within 10 columns of the E2071; a value that starts with no name, the next declaration read as before. Among
  variables K; X: Integer = 5 two names initialized (E2196) (TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of
  a Variant's Constant", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  K = 3;

  V1: Variant = K;

  X1: Byte = 5;

  V2: Variant = Lost1;

  X2 = 6;

  F1: Text = K;

  X3 = 7;

  V3: Variant = NewConstantN = 3;

  V4: OleVariant = NewConstantM: Word = 4;

  V5: Variant = K + 1;

  V6: Variant = Copy('a', 1);

  V7: Variant = K.L;

  V8: Variant = SomeLongNameHereXYZ;

  X4 = 8;

  V9: Variant = 5;

  X5: Integer = Lost2;

var
  G1: Variant = K;

  G2: Integer = 9;

procedure P;
const
  L1: Variant = K;

  L2 = 10;
begin
end;

begin
  WriteLn(NewConstantN, NewConstantM);
  P;
end.
