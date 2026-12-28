program ConstructorNamedAfterVariable;

{$APPTYPE CONSOLE}

{ A constructor's or a destructor's heading outside a type whose name, not qualified, its scope declares as a variable or
  a constant (TO-DO-PAS "Native Pascal: E2037's Place for a Constructor's Heading Named After a Variable, as dcc64", its
  probes), each on dcc64 37.0's line: E2037 at the token after its name, on the next line where that token is there (its
  semicolon, its parameters), its body bound (Q := 'a' E2010). }

var
  Create: Integer;
  Done: Integer;

const
  Make = 5;

constructor Create;
var
  Q: Integer;
begin
  Q := 'a';
end;

constructor Create
  ;
begin
end;

destructor Done
  (X: Integer);
begin
end;

constructor Make
  ;
begin
end;

begin
end.
