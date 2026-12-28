program VariableTypeParenthesis;

{ A variable's type whose last name a parenthesis follows, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  Variable's or a Field's Type Followed by a Parenthesis, as dcc64", its probes): the type ends at the name, "';'
  expected but '(' found" there, an AnsiString's code page too (only a type's declaration gives one), an array's element
  type's; the tokens from there skipped up to the semicolon or the next name, which starts the next declaration, its
  names read on as any are (a closing parenthesis among them skipped, the names after a semicolon its own: Y and Z of
  Integer), "Type expected" at a begin after them, its own errors reported ("';' expected but ')' found"). Each by
  dcc64's rule for errors close together. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (A, B);

var
  V: Integer (5);
  W: Integer;
  X: TE (A);
  E: array[0..1] of Integer (1, 2);
  S: AnsiString (1252);
  Q: Integer;
  N: Integer (5) = 3;
  M: Integer
    (5)
    ;
  K: Integer;
  G: Integer;
  H);
  J: Integer;

threadvar
  T: Integer (5);
  U: Integer;

procedure EnumerationName;
var
  X: TE (A);
begin
  X := 1;
end;

procedure NameBeforeBegin;
var
  X: Integer (Y);
begin
  X := 'a';
end;

procedure NameMerged;
var
  X: Integer (Y);
  Z: Integer;
begin
  Y := 'a';
  Z := 'a';
end;

procedure NameMergedOneLine;
var
  X: Integer (Y);         Z: Integer;
begin
  Y := 'a';
  Z := 'a';
end;

procedure DeclarationInside;
var
  X: Integer (5, Y: Integer);
begin
  X := 'a';
  Y := 'a';
end;

procedure DeclarationAfter;
var
  X: Integer (5) Y: Integer;
begin
  Y := 'a';
end;

procedure NamesBeforeBegin;
var
  X: Integer (A, B);
begin
  X := 'a';
end;

begin
  W := 'a';
  Q := 'b';
  K := 'c';
  H := 'd';
  U := 'e';
end.
