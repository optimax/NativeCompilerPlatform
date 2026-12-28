program ElseAfterStatement;
{ An else right after a statement that no if takes, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: H2077 for a
  Function's Call as a Statement Before a Parenthesis, as dcc64"): in a routine's block or a compound statement, as a
  closing parenthesis there, "'END' expected" at it, the tokens after it skipped up to an end, which a block takes and a
  compound statement leaves to the one around it; after a semicolon still E2153; a routine's block so ended gives no
  hints, nor a main block after an error. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

procedure P;
begin
end;

procedure InRoutine;
var
  I: Integer;
begin
  I := 1;
  P
  else
  I := 'a';
end;

procedure InCompound;
var
  I: Integer;
begin
  I := 1;
  begin
    P
    else
    I := 'b';
  end;
  I := 'c';
end;

procedure AfterSemicolon(X: Integer);
begin
  if X > 0 then
    P;
  else
    P;
  X := 'd';
end;

var
  I: Integer;

begin
  I := 1;
  P
  else
  ;
  I := 'e';
end.
