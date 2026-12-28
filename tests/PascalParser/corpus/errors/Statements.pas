unit Corpus.Errors.Statements;
{ Broken statements, one error in each routine (TO-DO-PAS "Aster: The Parser Corpus and Checks"). Written for these
  checks: each error gives one diagnostic, and the routine after it parses as it would without it. }

interface

implementation

procedure MissingSemicolon;
begin
  WriteLn('one')
  WriteLn('two');
end;

procedure MissingThen(X: Integer);
begin
  if X > 0
    WriteLn('positive');
end;

procedure SemicolonBeforeElse(X: Integer);
begin
  if X > 0 then
    WriteLn('positive');
  else
    WriteLn('not positive');
end;

procedure UnbalancedParentheses(X: Integer);
begin
  X := (X + 1 * 2;
  X := X + 1);
end;

procedure MissingOperand(X: Integer);
begin
  X := X + ;
  X := * 2;
end;

procedure BrokenLoops(X: Integer);
begin
  while X > 0
    Dec(X);
  for X := 1 10 do
    WriteLn(X);
  repeat
    Dec(X);
end;

procedure BrokenTry;
begin
  try
    WriteLn('try');
  end;
end;

procedure Fine;
begin
  WriteLn('fine');
end;

end.
