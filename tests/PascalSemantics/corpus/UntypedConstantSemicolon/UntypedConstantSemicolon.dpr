program UntypedConstantSemicolon;
{ A constant without a type whose name a semicolon follows, as dcc64 37.0 reads it: "'=' expected but ';' found" at
  the semicolon, its value read from the token after it, so that the next declaration's name is undeclared (E2003),
  "';' expected but ':' found" at a typed one's colon where no error stands within 10 columns before it, and a name
  declared before redeclared after its value's errors (E2004); a typed constant's semicolon ends it. A constant's
  value in parentheses is an expression, a comma in it "')' expected but ',' found"; and before begin, "Expression
  expected but 'BEGIN' found" (TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of a Variant's Constant", its
  probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  K = 3;

  Typed: Integer;

  X3: Integer = 6;

  NewName;

  X1: Byte = 5;

  K;
  X2 = 5;

  NewName2 = (1,                    2);

  NewName3 = ('a',                    1);

  NewName4;

begin
  WriteLn(X3);
end.
