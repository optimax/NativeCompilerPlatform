program IncludeExcludeSkips;

{ Include() and Exclude() with empty parentheses or a third argument (TO-DO-PAS "Native Pascal: A Second E2029 After
  Include() and Exclude()"): dcc64 37.0 reports E2029 "Expression expected but ')' found" at the ')', or "')' expected
  but ',' found" at the comma before the third argument, and reads on after it up to the next end, the statements before
  it unread (no E2003), which it takes as the block's: the routines after it are bound, and an end of a compound
  statement in the program's block is the program's, "'.' expected" at the semicolon after it. With one argument,
  E2035, and the statements after it are bound. }

{$APPTYPE CONSOLE}

type
  TE = (a, b, c);
  TS = set of TE;

var
  S: TS;

procedure EmptyInclude;
begin
  Include();
  WriteLn(Missing1);
end;

procedure EmptyExclude;
begin
  Exclude();
end;

procedure InIf;
begin
  if True then
    Include();
  WriteLn(Missing2);
end;

procedure ThirdArgument;
begin
  Include(S, a, b);
  WriteLn(Missing3);
end;

procedure FourthArgument;
begin
  Exclude(S, a, b, c);
end;

procedure EmptyThird;
begin
  Include(S, a, );
end;

procedure OneArgument;
begin
  Include(S);
  WriteLn(Missing4);
end;

begin
  if True then
  begin
    Exclude();
  end;
end.
