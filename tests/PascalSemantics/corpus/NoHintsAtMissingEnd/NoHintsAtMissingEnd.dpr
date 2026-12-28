program NoHintsAtMissingEnd;
{ A routine's block whose end is missing at an error, finalization's "'END' expected" (TO-DO-PAS "Native Pascal: E1025 for
  an asm Statement, as dcc64", its probes): dcc64 37.0 finds the error before it ends the block, so it gives the block's
  locals no hints, here no H2077 for a local assigned and never read; then the routine's "';' expected" and the program's
  "'.' expected", as FinalizationInRoutine has them. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure Q;
var
  I: Integer;
begin
  I := 1;
  finalization;
  WriteLn(2);
end;

begin
  Q;
end.
