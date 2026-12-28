program RunErrorArguments;

{ RunError's argument as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: RunError Without an Argument"): a Byte's, so
  that an integer constant beyond it is W1012 and a variable of any integer type is taken; a character, a real or a
  Boolean E2008; an argument in error alone; a second argument E2029 "')' expected but ',' found" at the comma, after
  which dcc64 reads on up to the next end. }

{$APPTYPE CONSOLE}

var
  I: Integer;
  B: Byte;
  L: Int64;

procedure Codes;
begin
  RunError(1000);
  RunError(-1);
  RunError(255);
  RunError(0);
  RunError(I);
  RunError(B);
  RunError(L);
  RunError;
end;

procedure Wrong;
begin
  RunError('a');
  RunError(5.0);
  RunError(True);
  RunError(Nope);
  WriteLn(Missing1);
end;

procedure Second;
begin
  RunError(1, 2);
  WriteLn(Missing2);
end;

begin
  WriteLn(Missing3);
end.
