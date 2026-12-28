program RoutineAsStatementHeading;

{ Routines read as statements of the routine before them, whose if's skip after a System routine's extra argument took
  the next routine's block as its statement, their headings read as anonymous methods' as dcc64 37.0 reads them
  (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005
  or E2124, as dcc64", its probes): E2070 at the name (a function's E2023 without its result), then "Declaration
  expected" at the token after it, a semicolon, a parenthesis or a colon, where it is more than 10 columns after the
  name's error, and the tokens from there skipped up to the block, a directive among them. The program's block a
  statement of the first routine too: its end. E2671, the end of file's "'END' expected" and "';' expected". Written for
  these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string;

procedure Probe;
begin
  if Length(S,          I          ) = 0 then I := 2;
  I := 'a';
end;

procedure Second;
var
  J: Integer;
begin
  J := 'c';
end;

procedure Short;
begin
  I := 'b';
end;

procedure LongerName;
begin
  I := 'b';
end;

procedure LongerNames;
begin
  I := 'b';
end;

procedure LongerNamesP(A: Integer);
begin
  I := 'b';
end;

function LongerFunction: Integer;
begin
  I := 'b';
end;

procedure LongerNamesQ    (A: Integer);
begin
  I := 'b';
end;

procedure LongerNamesR; stdcall;
begin
  I := 'b';
end;

begin
  I := 'z';
end.
